using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.IO;
using TestConfigEditor.Models;

namespace TestConfigEditor.Services;

public sealed class JsonConfigService
{
    private readonly ValidationService _validator;
    public JsonConfigService(ValidationService validator) => _validator = validator;

    public async Task<LoadResult> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var stream = File.OpenRead(path);
            var root = await JsonNode.ParseAsync(stream, cancellationToken: cancellationToken) as JsonObject;
            if (root is null) return Fatal("JSON 顶层必须是对象");
            if (root["TestItemCFG"] is not JsonArray items) return Fatal("TestItemCFG 必须是数组", "TestItemCFG");

            var structuralErrors = ValidateStructure(items);
            if (structuralErrors.Count > 0) return new(null, structuralErrors, true);

            var config = new TestConfig();
            CopyUnknown(root, config, "TestItemCFG");
            foreach (var node in items)
            {
                if (node is not JsonObject itemObject) return Fatal("TestItemCFG 中的项目必须是对象", "TestItemCFG");
                config.TestItems.Add(ParseTestItem(itemObject));
            }
            var errors = _validator.Validate(config);
            return new(config, errors, errors.Any(_validator.IsFatalOnLoad));
        }
        catch (JsonException ex) { return Fatal($"JSON 格式错误：{ex.Message}"); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return Fatal($"读取失败：{ex.Message}"); }
    }

    public string Serialize(TestConfig config)
    {
        var root = new JsonObject();
        var testItems = new JsonArray();
        foreach (var item in config.TestItems) testItems.Add(WriteTestItem(item));
        root["TestItemCFG"] = testItems;
        AppendUnknown(root, config.UnknownFields, "TestItemCFG");
        return root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine;
    }

    public async Task WriteToStreamAsync(TestConfig config, Stream stream, CancellationToken cancellationToken = default)
    {
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false), 4096, leaveOpen: true);
        await writer.WriteAsync(Serialize(config).AsMemory(), cancellationToken);
        await writer.FlushAsync(cancellationToken);
    }

    private static TestItem ParseTestItem(JsonObject obj)
    {
        var item = new TestItem();
        (item.TopTestItem, item.TopTestItemTypeValid) = ReadRequiredString(obj["TopTestItem"]);
        if (obj["SubTestItemCFG"] is JsonArray children)
            foreach (var child in children) if (child is JsonObject childObj) item.SubTestItems.Add(ParseSubItem(childObj));
        else if (obj.ContainsKey("SubTestItemCFG")) item.UnknownFields["__InvalidSubTestItemCFG"] = obj["SubTestItemCFG"]?.DeepClone();
        CopyUnknown(obj, item, "TopTestItem", "SubTestItemCFG");
        return item;
    }

    private static SubTestItem ParseSubItem(JsonObject obj)
    {
        var item = new SubTestItem();
        (item.Name, item.NameTypeValid) = ReadRequiredString(obj["SubTestItem"]);
        if (obj["Enable"] is JsonArray enable)
            foreach (var node in enable) if (node is JsonObject eo) item.Enable.Add(ParseEnable(eo));
        if (obj["ParamCFG"] is JsonArray parameters)
            foreach (var node in parameters) if (node is JsonObject po) item.Parameters.Add(ParseParam(po));
        if (obj["Limits"] is JsonArray limits)
            foreach (var node in limits) if (node is JsonObject lo) item.Limits.Add(ParseLimit(lo));
        CopyUnknown(obj, item, "SubTestItem", "Enable", "ParamCFG", "Limits");
        return item;
    }

    private static EnableItem ParseEnable(JsonObject obj)
    {
        var result = new EnableItem();
        var first = obj.FirstOrDefault();
        if (!string.IsNullOrEmpty(first.Key))
        {
            result.ChannelName = first.Key;
            if (first.Value is JsonValue value && value.TryGetValue<bool>(out var enabled)) result.IsEnabled = enabled;
            else result.BooleanTypeValid = false;
            foreach (var pair in obj.Skip(1)) result.UnknownFields[pair.Key] = pair.Value?.DeepClone();
        }
        else result.ChannelNameValid = false;
        return result;
    }

    private static ParamCfgItem ParseParam(JsonObject obj)
    {
        var item = new ParamCfgItem
        {
            Name = ReadOptionalText(obj, "Name"), SetVal = ReadRequiredText(obj, "SetVal"),
            Low = ReadRequiredText(obj, "Low"), High = ReadRequiredText(obj, "High"),
            Unit = ReadOptionalText(obj, "Unit"), Comment = ReadOptionalText(obj, "Comment")
        };
        CopyUnknown(obj, item, "Name", "SetVal", "Low", "High", "Unit", "Comment"); return item;
    }

    private static LimitItem ParseLimit(JsonObject obj)
    {
        var item = new LimitItem
        {
            Name = ReadOptionalText(obj, "Name"), CompType = ReadRequiredText(obj, "CompType"),
            Low = ReadRequiredText(obj, "Low"), High = ReadRequiredText(obj, "High"),
            Unit = ReadOptionalText(obj, "Unit"), Comment = ReadOptionalText(obj, "Comment")
        };
        CopyUnknown(obj, item, "Name", "CompType", "Low", "High", "Unit", "Comment"); return item;
    }

    private static JsonObject WriteTestItem(TestItem item)
    {
        var obj = new JsonObject { ["TopTestItem"] = item.TopTestItem };
        var array = new JsonArray(); foreach (var sub in item.SubTestItems) array.Add(WriteSubItem(sub));
        obj["SubTestItemCFG"] = array; AppendUnknown(obj, item.UnknownFields, "TopTestItem", "SubTestItemCFG"); return obj;
    }

    private static JsonObject WriteSubItem(SubTestItem item)
    {
        var obj = new JsonObject { ["SubTestItem"] = item.Name };
        var enable = new JsonArray(); foreach (var e in item.Enable) enable.Add(WriteEnable(e)); obj["Enable"] = enable;
        var parameters = new JsonArray(); foreach (var p in item.Parameters) parameters.Add(WriteParam(p)); obj["ParamCFG"] = parameters;
        var limits = new JsonArray(); foreach (var l in item.Limits) limits.Add(WriteLimit(l)); obj["Limits"] = limits;
        AppendUnknown(obj, item.UnknownFields, "SubTestItem", "Enable", "ParamCFG", "Limits"); return obj;
    }

    private static JsonObject WriteEnable(EnableItem item)
    {
        var obj = new JsonObject(); if (!string.IsNullOrEmpty(item.ChannelName)) obj[item.ChannelName] = item.IsEnabled;
        AppendUnknown(obj, item.UnknownFields, item.ChannelName ?? string.Empty); return obj;
    }

    private static JsonObject WriteParam(ParamCfgItem p)
    {
        var obj = new JsonObject { ["Name"] = TextNode(p.Name), ["SetVal"] = TextNode(p.SetVal), ["Low"] = TextNode(p.Low), ["High"] = TextNode(p.High), ["Unit"] = TextNode(p.Unit), ["Comment"] = TextNode(p.Comment, normalizeLines: true) };
        AppendUnknown(obj, p.UnknownFields, "Name", "SetVal", "Low", "High", "Unit", "Comment"); return obj;
    }

    private static JsonObject WriteLimit(LimitItem l)
    {
        var obj = new JsonObject { ["Name"] = TextNode(l.Name), ["CompType"] = TextNode(l.CompType), ["Low"] = TextNode(l.Low), ["High"] = TextNode(l.High), ["Unit"] = TextNode(l.Unit), ["Comment"] = TextNode(l.Comment, normalizeLines: true) };
        AppendUnknown(obj, l.UnknownFields, "Name", "CompType", "Low", "High", "Unit", "Comment"); return obj;
    }

    private static JsonNode? TextNode(FlexibleText value, bool normalizeLines = false)
    {
        if (value.Value is null) return null;
        var text = normalizeLines ? value.Value.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ') : value.Value;
        return JsonValue.Create(text);
    }

    private static FlexibleText ReadRequiredText(JsonObject obj, string name) => ReadText(obj, name, false);
    private static FlexibleText ReadOptionalText(JsonObject obj, string name) => ReadText(obj, name, true);
    private static FlexibleText ReadText(JsonObject obj, string name, bool allowNull)
    {
        if (!obj.TryGetPropertyValue(name, out var node)) return new(null, allowNull);
        if (node is null) return new(null, allowNull);
        return node is JsonValue value && value.TryGetValue<string>(out var text) ? new(text) : new(node.ToJsonString(), false);
    }

    private static (string?, bool) ReadRequiredString(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? (text, true) : (node?.ToJsonString(), false);

    private static void CopyUnknown(JsonObject source, ExtensibleModel target, params string[] known)
    {
        var names = known.ToHashSet(StringComparer.Ordinal);
        foreach (var pair in source) if (!names.Contains(pair.Key)) target.UnknownFields[pair.Key] = pair.Value?.DeepClone();
    }

    private static void AppendUnknown(JsonObject target, IReadOnlyDictionary<string, JsonNode?> unknown, params string[] known)
    {
        var names = known.ToHashSet(StringComparer.Ordinal);
        foreach (var pair in unknown) if (!pair.Key.StartsWith("__", StringComparison.Ordinal) && !names.Contains(pair.Key)) target[pair.Key] = pair.Value?.DeepClone();
    }

    private static LoadResult Fatal(string message, string? field = null) => new(null, [new ValidationError(message, Field: field)], true);

    private static List<ValidationError> ValidateStructure(JsonArray items)
    {
        var errors = new List<ValidationError>();
        for (var ti = 0; ti < items.Count; ti++)
        {
            if (items[ti] is not JsonObject top) { errors.Add(new("测试项目必须是对象", ti, Field: "TestItemCFG")); continue; }
            if (top["SubTestItemCFG"] is not JsonArray children) { errors.Add(new("SubTestItemCFG 必须是数组", ti, Field: "SubTestItemCFG")); continue; }
            for (var si = 0; si < children.Count; si++)
            {
                if (children[si] is not JsonObject sub) { errors.Add(new("子测试项必须是对象", ti, si, Field: "SubTestItem")); continue; }
                if (sub["Enable"] is not JsonArray enable) errors.Add(new("Enable 必须是数组", ti, si, "Enable", Field: "Enable"));
                else for (var ei = 0; ei < enable.Count; ei++) if (enable[ei] is not JsonObject) errors.Add(new("Enable 通道必须是对象", ti, si, "Enable", ei, "Enable"));
                if (sub["ParamCFG"] is not JsonArray parameters) errors.Add(new("ParamCFG 必须是数组", ti, si, "ParamCFG", Field: "ParamCFG"));
                else for (var pi = 0; pi < parameters.Count; pi++) if (parameters[pi] is not JsonObject) errors.Add(new("ParamCFG 记录必须是对象", ti, si, "ParamCFG", pi));
                if (sub["Limits"] is not JsonArray limits) errors.Add(new("Limits 必须是数组", ti, si, "Limits", Field: "Limits"));
                else for (var li = 0; li < limits.Count; li++) if (limits[li] is not JsonObject) errors.Add(new("Limits 记录必须是对象", ti, si, "Limits", li));
            }
        }
        return errors;
    }
}
