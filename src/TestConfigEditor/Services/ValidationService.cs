using System.Globalization;
using System.Text.RegularExpressions;
using TestConfigEditor.Models;

namespace TestConfigEditor.Services;

public sealed partial class ValidationService
{
    [GeneratedRegex(@"^-?\d+(?:\.\d+)?$", RegexOptions.CultureInvariant)]
    private static partial Regex DecimalTextRegex();

    public IReadOnlyList<ValidationError> Validate(TestConfig config)
    {
        var errors = new List<ValidationError>();
        if (config.TestItems.Count == 0)
        {
            errors.Add(new("该文件没有测试项", Field: "TestItemCFG"));
            return errors;
        }

        ValidateUniqueNames(config.TestItems.Select(x => (x.TopTestItem, x.TopTestItemTypeValid)), "顶层测试项目名称", errors);
        for (var topIndex = 0; topIndex < config.TestItems.Count; topIndex++)
        {
            var top = config.TestItems[topIndex];
            ValidateSubItems(top, topIndex, errors);
        }
        return errors;
    }

    public bool IsFatalOnLoad(ValidationError error) =>
        error.Field is "TestItemCFG" or "TopTestItem" or "SubTestItem" or "Enable" or "ChannelName" or "EnableVal";

    public string? ValidateNumeric(FlexibleText value)
    {
        if (!value.HasValidJsonType) return "必须是 JSON 字符串";
        if (string.IsNullOrEmpty(value.Value)) return "数值不能为空";
        if (!DecimalTextRegex().IsMatch(value.Value)) return "请输入普通十进制整数或小数，不支持空格和科学计数法";
        return decimal.TryParse(value.Value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out _) ? null : "数值超出支持范围";
    }

    private static void ValidateUniqueNames(IEnumerable<(string? Name, bool TypeValid)> source, string label, List<ValidationError> errors)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var index = 0;
        foreach (var (name, typeValid) in source)
        {
            if (!typeValid || string.IsNullOrWhiteSpace(name))
                errors.Add(new($"{label}必须是非空字符串", index, Field: "TopTestItem"));
            else if (!names.Add(name.Trim()))
                errors.Add(new($"{label}重复：{name}", index, Field: "TopTestItem"));
            index++;
        }
    }

    private void ValidateSubItems(TestItem top, int ti, List<ValidationError> errors)
    {
        var subNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var si = 0; si < top.SubTestItems.Count; si++)
        {
            var sub = top.SubTestItems[si];
            if (!sub.NameTypeValid || string.IsNullOrWhiteSpace(sub.Name))
                errors.Add(new("子测试项名称必须是非空字符串", ti, si, Field: "SubTestItem"));
            else if (!subNames.Add(sub.Name.Trim()))
                errors.Add(new($"同一顶层项目内的子测试项名称重复：{sub.Name}", ti, si, Field: "SubTestItem"));

            if (sub.Enable.Count == 0) errors.Add(new("Enable 必须至少包含一个通道", ti, si, "Enable", Field: "Enable"));
            var channels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var ei = 0; ei < sub.Enable.Count; ei++)
            {
                var enable = sub.Enable[ei];
                if (!enable.ChannelNameValid || string.IsNullOrWhiteSpace(enable.ChannelName))
                    errors.Add(new("通道名称必须是非空字符串", ti, si, "Enable", ei, "ChannelName"));
                else if (!channels.Add(enable.ChannelName.Trim()))
                    errors.Add(new($"Enable 通道名称重复：{enable.ChannelName}", ti, si, "Enable", ei, "ChannelName"));
                if (!enable.BooleanTypeValid)
                    errors.Add(new("Enable 的 Val 必须是 true 或 false", ti, si, "Enable", ei, "EnableVal"));
            }

            ValidateRowNameUniqueness(sub.Parameters.Select(x => x.Name), "ParamCFG", ti, si, errors);
            ValidateRowNameUniqueness(sub.Limits.Select(x => x.Name), "Limits", ti, si, errors);
            for (var pi = 0; pi < sub.Parameters.Count; pi++) ValidateParam(sub.Parameters[pi], ti, si, pi, errors);
            for (var li = 0; li < sub.Limits.Count; li++) ValidateLimit(sub.Limits[li], ti, si, li, errors);
        }
    }

    private static void ValidateRowNameUniqueness(IEnumerable<FlexibleText> names, string section, int ti, int si, List<ValidationError> errors)
    {
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var row = 0;
        foreach (var name in names)
        {
            if (name.HasValidJsonType && !string.IsNullOrWhiteSpace(name.Value) && !used.Add(name.Value.Trim()))
                errors.Add(new($"{section} 名称重复：{name.Value}", ti, si, section, row, "Name"));
            row++;
        }
    }

    private void ValidateParam(ParamCfgItem item, int ti, int si, int row, List<ValidationError> errors)
    {
        ValidateOptionalString(item.Name, "Name", "ParamCFG", ti, si, row, errors);
        var setValValid = ValidateNumber(item.SetVal, "SetVal", "ParamCFG", ti, si, row, errors);
        var lowValid = ValidateNumber(item.Low, "Low", "ParamCFG", ti, si, row, errors);
        var highValid = ValidateNumber(item.High, "High", "ParamCFG", ti, si, row, errors);
        if (setValValid && lowValid && highValid)
        {
            var setVal = ParseNumeric(item.SetVal);
            var low = ParseNumeric(item.Low);
            var high = ParseNumeric(item.High);
            if (low > high)
                errors.Add(new("High 不能小于 Low", ti, si, "ParamCFG", row, "High"));
            else if (setVal < low || setVal > high)
                errors.Add(new("SetVal 必须满足 Low ≤ SetVal ≤ High", ti, si, "ParamCFG", row, "SetVal"));
        }
        ValidateOptionalString(item.Unit, "Unit", "ParamCFG", ti, si, row, errors);
        ValidateOptionalString(item.Comment, "Comment", "ParamCFG", ti, si, row, errors);
    }

    private void ValidateLimit(LimitItem item, int ti, int si, int row, List<ValidationError> errors)
    {
        ValidateOptionalString(item.Name, "Name", "Limits", ti, si, row, errors);
        if (!item.CompType.HasValidJsonType) errors.Add(new("CompType 必须是字符串", ti, si, "Limits", row, "CompType"));
        else if (!CompTypeCatalog.IsValid(item.CompType.Value)) errors.Add(new($"CompType 值无效：{item.CompType.Value ?? "null"}", ti, si, "Limits", row, "CompType"));
        ValidateNumber(item.Low, "Low", "Limits", ti, si, row, errors);
        ValidateNumber(item.High, "High", "Limits", ti, si, row, errors);
        ValidateOptionalString(item.Unit, "Unit", "Limits", ti, si, row, errors);
        ValidateOptionalString(item.Comment, "Comment", "Limits", ti, si, row, errors);
    }

    private bool ValidateNumber(FlexibleText value, string field, string section, int ti, int si, int row, List<ValidationError> errors)
    {
        var message = ValidateNumeric(value);
        if (message is null) return true;
        errors.Add(new($"{field}：{message}", ti, si, section, row, field));
        return false;
    }

    private static decimal ParseNumeric(FlexibleText value) => decimal.Parse(value.Value!,
        NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);

    private static void ValidateOptionalString(FlexibleText value, string field, string section, int ti, int si, int row, List<ValidationError> errors)
    {
        if (!value.HasValidJsonType) errors.Add(new($"{field} 必须是字符串或 null", ti, si, section, row, field));
    }
}
