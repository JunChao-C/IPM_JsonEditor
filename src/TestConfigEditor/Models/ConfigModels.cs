using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;

namespace TestConfigEditor.Models;

public abstract class ObservableModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        return true;
    }
}

public sealed class FlexibleText : ObservableModel
{
    private string? _value;
    private bool _hasValidJsonType;

    public FlexibleText(string? value, bool hasValidJsonType = true)
    {
        _value = value;
        _hasValidJsonType = hasValidJsonType;
    }

    public string? Value
    {
        get => _value;
        set { if (Set(ref _value, value)) HasValidJsonType = true; }
    }

    public bool HasValidJsonType { get => _hasValidJsonType; set => Set(ref _hasValidJsonType, value); }
    public FlexibleText Clone() => new(Value, HasValidJsonType);
}

public abstract class ExtensibleModel
{
    public Dictionary<string, JsonNode?> UnknownFields { get; } = new(StringComparer.Ordinal);
    protected void CloneUnknownTo(ExtensibleModel target)
    {
        foreach (var pair in UnknownFields) target.UnknownFields[pair.Key] = pair.Value?.DeepClone();
    }
}

public sealed class TestConfig : ExtensibleModel
{
    public ObservableCollection<TestItem> TestItems { get; } = [];
}

public sealed class TestItem : ExtensibleModel
{
    public string? TopTestItem { get; set; }
    public bool TopTestItemTypeValid { get; set; } = true;
    public ObservableCollection<SubTestItem> SubTestItems { get; } = [];
}

public sealed class SubTestItem : ExtensibleModel
{
    public string? Name { get; set; }
    public bool NameTypeValid { get; set; } = true;
    public ObservableCollection<EnableItem> Enable { get; } = [];
    public ObservableCollection<ParamCfgItem> Parameters { get; } = [];
    public ObservableCollection<LimitItem> Limits { get; } = [];

    public SubTestItem DeepClone(string newName)
    {
        var copy = new SubTestItem { Name = newName, NameTypeValid = true };
        foreach (var item in Enable) copy.Enable.Add(item.Clone());
        foreach (var item in Parameters) copy.Parameters.Add(item.Clone());
        foreach (var item in Limits) copy.Limits.Add(item.Clone());
        CloneUnknownTo(copy);
        return copy;
    }
}

public sealed class EnableItem : ExtensibleModel
{
    public string? ChannelName { get; set; }
    public bool ChannelNameValid { get; set; } = true;
    public bool IsEnabled { get; set; }
    public bool BooleanTypeValid { get; set; } = true;
    public EnableItem Clone()
    {
        var copy = new EnableItem { ChannelName = ChannelName, ChannelNameValid = ChannelNameValid, IsEnabled = IsEnabled, BooleanTypeValid = BooleanTypeValid };
        CloneUnknownTo(copy); return copy;
    }
}

public sealed class ParamCfgItem : ExtensibleModel
{
    public FlexibleText Name { get; set; } = new(null);
    public FlexibleText SetVal { get; set; } = new(null);
    public FlexibleText Low { get; set; } = new(null);
    public FlexibleText High { get; set; } = new(null);
    public FlexibleText Unit { get; set; } = new(null);
    public FlexibleText Comment { get; set; } = new(null);
    public ParamCfgItem Clone()
    {
        var copy = new ParamCfgItem { Name = Name.Clone(), SetVal = SetVal.Clone(), Low = Low.Clone(), High = High.Clone(), Unit = Unit.Clone(), Comment = Comment.Clone() };
        CloneUnknownTo(copy); return copy;
    }
}

public sealed class LimitItem : ExtensibleModel
{
    public FlexibleText Name { get; set; } = new(null);
    public FlexibleText CompType { get; set; } = new(null);
    public FlexibleText Low { get; set; } = new(null);
    public FlexibleText High { get; set; } = new(null);
    public FlexibleText Unit { get; set; } = new(null);
    public FlexibleText Comment { get; set; } = new(null);
    public LimitItem Clone()
    {
        var copy = new LimitItem { Name = Name.Clone(), CompType = CompType.Clone(), Low = Low.Clone(), High = High.Clone(), Unit = Unit.Clone(), Comment = Comment.Clone() };
        CloneUnknownTo(copy); return copy;
    }
}
