using System.Text.Json.Nodes;
using TestConfigEditor.Models;

namespace TestConfigEditor.Services;

public static class ModelCloneService
{
    public static TestItem Clone(TestItem source)
    {
        var clone = new TestItem { TopTestItem = source.TopTestItem, TopTestItemTypeValid = source.TopTestItemTypeValid };
        CopyUnknown(source, clone);
        foreach (var item in source.SubTestItems) clone.SubTestItems.Add(Clone(item));
        return clone;
    }

    public static SubTestItem Clone(SubTestItem source)
    {
        var clone = new SubTestItem { Name = source.Name, NameTypeValid = source.NameTypeValid };
        CopyUnknown(source, clone);
        foreach (var item in source.Enable) clone.Enable.Add(Clone(item));
        foreach (var item in source.Parameters) clone.Parameters.Add(Clone(item));
        foreach (var item in source.Limits) clone.Limits.Add(Clone(item));
        return clone;
    }

    public static EnableItem Clone(EnableItem source)
    {
        var clone = new EnableItem
        {
            ChannelName = source.ChannelName,
            ChannelNameValid = source.ChannelNameValid,
            IsEnabled = source.IsEnabled,
            BooleanTypeValid = source.BooleanTypeValid
        };
        CopyUnknown(source, clone);
        return clone;
    }

    public static ParamCfgItem Clone(ParamCfgItem source)
    {
        var clone = new ParamCfgItem
        {
            Name = Clone(source.Name), SetVal = Clone(source.SetVal), Low = Clone(source.Low),
            High = Clone(source.High), Unit = Clone(source.Unit), Comment = Clone(source.Comment)
        };
        CopyUnknown(source, clone);
        return clone;
    }

    public static LimitItem Clone(LimitItem source)
    {
        var clone = new LimitItem
        {
            Name = Clone(source.Name), CompType = Clone(source.CompType), Low = Clone(source.Low),
            High = Clone(source.High), Unit = Clone(source.Unit), Comment = Clone(source.Comment)
        };
        CopyUnknown(source, clone);
        return clone;
    }

    private static FlexibleText Clone(FlexibleText source) => new(source.Value, source.HasValidJsonType);

    private static void CopyUnknown(ExtensibleModel source, ExtensibleModel target)
    {
        foreach (var pair in source.UnknownFields) target.UnknownFields[pair.Key] = pair.Value?.DeepClone();
    }
}
