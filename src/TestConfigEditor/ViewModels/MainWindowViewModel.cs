using System.Collections.ObjectModel;
using System.ComponentModel;
using TestConfigEditor.Commands;
using TestConfigEditor.Models;
using TestConfigEditor.Services;

namespace TestConfigEditor.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly JsonConfigService _json;
    private readonly ValidationService _validation;
    private readonly FileService _files;
    private readonly UndoService _undo;
    private readonly IDialogService _dialogs;
    private TestConfig _config;
    private string _currentPath;
    private TreeNodeViewModel? _selectedNode;
    private bool _isDirty;
    private DateTime? _lastSavedAt;
    private string _statusText = "就绪";
    private ParamRowViewModel? _selectedParameter;
    private LimitRowViewModel? _selectedLimit;

    public MainWindowViewModel(string path, TestConfig config, JsonConfigService json, ValidationService validation,
        FileService files, UndoService undo, IDialogService dialogs)
    {
        _currentPath = path; _config = config; _json = json; _validation = validation; _files = files; _undo = undo; _dialogs = dialogs;
        SaveCommand = new AsyncRelayCommand(async () => await SaveAsync());
        OpenCommand = new AsyncRelayCommand(OpenAsync);
        ReloadCommand = new AsyncRelayCommand(ReloadAsync);
        ValidateCommand = new RelayCommand(_ => ValidateAll());
        UndoCommand = new RelayCommand(_ => Undo(), _ => _undo.CanUndo);
        LocateErrorCommand = new RelayCommand(x => { if (x is ValidationError error) Locate(error); });
        EnableAllCommand = new RelayCommand(_ => SetAllEnableStates(true), _ => AllEnableItems().Any(x => !x.IsEnabled));
        DisableAllCommand = new RelayCommand(_ => SetAllEnableStates(false), _ => AllEnableItems().Any(x => x.IsEnabled));
        _undo.StateChanged += (_, _) => UndoCommand.RaiseCanExecuteChanged();
        RebuildTree();
        SetErrors(_validation.Validate(_config));
    }

    public ObservableCollection<TreeNodeViewModel> TreeNodes { get; } = [];
    public ObservableCollection<EnableRowViewModel> EnableRows { get; } = [];
    public ObservableCollection<ParamRowViewModel> ParameterRows { get; } = [];
    public ObservableCollection<LimitRowViewModel> LimitRows { get; } = [];
    public ObservableCollection<EnabledTreeNodeViewModel> EnabledTreeNodes { get; } = [];
    public ObservableCollection<ValidationError> Errors { get; } = [];
    public IReadOnlyList<CompTypeOption> CompTypeOptions => CompTypeCatalog.Options;

    public TreeNodeViewModel? SelectedNode
    {
        get => _selectedNode;
        set
        {
            if (ReferenceEquals(_selectedNode, value)) return;
            if (_selectedNode is not null) _selectedNode.IsSelected = false;
            if (Set(ref _selectedNode, value)) { if (value is not null) value.IsSelected = true; SelectNode(value); }
        }
    }
    public ParamRowViewModel? SelectedParameter { get => _selectedParameter; set => Set(ref _selectedParameter, value); }
    public LimitRowViewModel? SelectedLimit { get => _selectedLimit; set => Set(ref _selectedLimit, value); }
    public string CurrentPath { get => _currentPath; private set { if (Set(ref _currentPath, value)) OnPropertyChanged(nameof(WindowTitle)); } }
    public string SelectionPath => SelectedNode?.SubItem is null ? SelectedNode?.TestItem.TopTestItem ?? string.Empty : $"{SelectedNode.TestItem.TopTestItem} / {SelectedNode.SubItem.Name}";
    public string WindowTitle => $"测试配置编辑器 - {System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(CurrentPath))}{(IsDirty ? " *" : string.Empty)}";
    public bool HasSelection => SelectedNode?.SubItem is not null;
    public bool HasErrors => Errors.Count > 0;
    public int EnabledSubItemCount => _config.TestItems.Sum(top => top.SubTestItems.Count(sub => sub.Enable.Any(x => x.IsEnabled)));
    public bool IsDirty { get => _isDirty; private set { if (Set(ref _isDirty, value)) OnPropertyChanged(nameof(WindowTitle)); } }
    public DateTime? LastSavedAt { get => _lastSavedAt; private set { if (Set(ref _lastSavedAt, value)) OnPropertyChanged(nameof(LastSavedText)); } }
    public string LastSavedText => LastSavedAt is null ? "尚未保存" : $"最近保存：{LastSavedAt:yyyy-MM-dd HH:mm:ss}";
    public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }

    public AsyncRelayCommand SaveCommand { get; }
    public AsyncRelayCommand OpenCommand { get; }
    public AsyncRelayCommand ReloadCommand { get; }
    public RelayCommand ValidateCommand { get; }
    public RelayCommand UndoCommand { get; }
    public RelayCommand LocateErrorCommand { get; }
    public RelayCommand EnableAllCommand { get; }
    public RelayCommand DisableAllCommand { get; }
    public event EventHandler<ValidationError>? ErrorNavigationRequested;
    public event EventHandler? SelectionChanged;

    public async Task<bool> CanCloseAsync()
    {
        if (!IsDirty) return true;
        var choice = _dialogs.ConfirmUnsaved();
        if (choice == UnsavedChoice.Cancel) return false;
        return choice == UnsavedChoice.Discard || await SaveAsync();
    }

    internal void Change(Action redo, Action undo, Action notify)
    {
        _undo.Execute(new DelegateUndoAction(() => { redo(); notify(); }, () => { undo(); notify(); }));
        IsDirty = true; StatusText = "有未保存的修改";
    }

    internal string? NumericError(FlexibleText value) => _validation.ValidateNumeric(value);

    internal void AddSubItem(TestItem top, SubTestItem? initial)
    {
        if (top.SubTestItems.Count == 0) return;
        var result = _dialogs.RequestNewSubItem(top.SubTestItems, initial, false);
        if (result is null || !ValidateNewName(top, result.Value.Name)) return;
        var created = result.Value.Template.DeepClone(result.Value.Name.Trim());
        var index = top.SubTestItems.IndexOf(result.Value.Template) + 1;
        Change(
            () => { top.SubTestItems.Insert(index, created); RebuildTree(created); },
            () => { top.SubTestItems.Remove(created); RebuildTree(initial); },
            () => { });
    }

    internal void CopySubItem(TestItem top, SubTestItem source)
    {
        var result = _dialogs.RequestNewSubItem(top.SubTestItems, source, true);
        if (result is null || !ValidateNewName(top, result.Value.Name)) return;
        var created = source.DeepClone(result.Value.Name.Trim());
        var index = top.SubTestItems.IndexOf(source) + 1;
        Change(
            () => { top.SubTestItems.Insert(index, created); RebuildTree(created); },
            () => { top.SubTestItems.Remove(created); RebuildTree(source); },
            () => { });
    }

    internal void DeleteSubItem(TestItem top, SubTestItem source)
    {
        if (!_dialogs.Confirm("确认删除", $"确定删除子测试项“{source.Name}”吗？")) return;
        var index = top.SubTestItems.IndexOf(source);
        Change(
            () => { top.SubTestItems.Remove(source); RebuildTree(top.SubTestItems.ElementAtOrDefault(Math.Min(index, top.SubTestItems.Count - 1))); },
            () => { top.SubTestItems.Insert(index, source); RebuildTree(source); },
            () => { });
    }

    private bool ValidateNewName(TestItem top, string name)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0) { _dialogs.ShowError("名称无效", "子测试项名称不能为空或纯空白。"); return false; }
        if (top.SubTestItems.Any(x => string.Equals(x.Name?.Trim(), trimmed, StringComparison.OrdinalIgnoreCase)))
        { _dialogs.ShowError("名称重复", $"同一顶层项目中已存在“{trimmed}”。"); return false; }
        return true;
    }

    private async Task<bool> SaveAsync()
    {
        var errors = ValidateAll();
        if (errors.Count > 0) { StatusText = $"保存已阻止：存在 {errors.Count} 个错误"; return false; }
        try
        {
            await _files.SafeSaveAsync(CurrentPath, _config, _json);
            _undo.Clear(); IsDirty = false; LastSavedAt = DateTime.Now; StatusText = "保存成功"; return true;
        }
        catch (Exception ex)
        {
            StatusText = "保存失败"; _dialogs.ShowError("保存失败", ex.Message); return false;
        }
    }

    private IReadOnlyList<ValidationError> ValidateAll()
    {
        var errors = _validation.Validate(_config); SetErrors(errors);
        StatusText = errors.Count == 0 ? "配置校验通过" : $"发现 {errors.Count} 个错误";
        return errors;
    }

    private async Task OpenAsync()
    {
        var picked = await _dialogs.PickConfigAsync(CurrentPath);
        if (picked is null) return;
        if (picked.IsAlreadyOpen || string.Equals(_files.NormalizePath(picked.Path), _files.NormalizePath(CurrentPath), StringComparison.OrdinalIgnoreCase))
        { _dialogs.ShowInfo("提示", "该配置当前已经打开，未重新加载。"); return; }
        if (!await ConfirmDiscardOrSaveAsync()) return;
        LoadDocument(picked.Path, picked.Config!);
    }

    private async Task ReloadAsync()
    {
        if (!await ConfirmDiscardOrSaveAsync()) return;
        var result = await _json.LoadAsync(CurrentPath);
        if (!result.Success) { _dialogs.ShowError("重新加载失败", string.Join(Environment.NewLine, result.Errors.Select(x => x.Message))); return; }
        LoadDocument(CurrentPath, result.Config!);
    }

    private async Task<bool> ConfirmDiscardOrSaveAsync()
    {
        if (!IsDirty) return true;
        var choice = _dialogs.ConfirmUnsaved();
        return choice == UnsavedChoice.Discard || (choice == UnsavedChoice.Save && await SaveAsync());
    }

    private void LoadDocument(string path, TestConfig config)
    {
        _config = config; CurrentPath = path; _undo.Clear(); IsDirty = false; LastSavedAt = null;
        RebuildTree(); SetErrors(_validation.Validate(config)); StatusText = "配置已加载";
    }

    private void RebuildTree(SubTestItem? select = null)
    {
        TreeNodes.Clear();
        foreach (var top in _config.TestItems)
        {
            var root = TreeNodeViewModel.CreateRoot(this, top);
            foreach (var sub in top.SubTestItems) root.Children.Add(TreeNodeViewModel.CreateChild(this, top, sub));
            TreeNodes.Add(root);
        }
        RefreshEnabledTree();
        SelectedNode = select is null ? TreeNodes.SelectMany(x => x.Children).FirstOrDefault() ?? TreeNodes.FirstOrDefault()
            : TreeNodes.SelectMany(x => x.Children).FirstOrDefault(x => ReferenceEquals(x.SubItem, select));
    }

    private void SelectNode(TreeNodeViewModel? node)
    {
        EnableRows.Clear(); ParameterRows.Clear(); LimitRows.Clear();
        var sub = node?.SubItem;
        if (sub is not null)
        {
            foreach (var item in sub.Enable) EnableRows.Add(new(this, item, NotifyEnableStatesChanged));
            foreach (var item in sub.Parameters) ParameterRows.Add(new(this, item));
            foreach (var item in sub.Limits) LimitRows.Add(new(this, item));
        }
        UpdateEnabledTreeSelection();
        OnPropertyChanged(nameof(SelectionPath)); OnPropertyChanged(nameof(HasSelection)); SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private IEnumerable<EnableItem> AllEnableItems() =>
        _config.TestItems.SelectMany(x => x.SubTestItems).SelectMany(x => x.Enable);

    private void SetAllEnableStates(bool enabled)
    {
        var snapshot = AllEnableItems().Select(x => (Item: x, OldValue: x.IsEnabled)).ToArray();
        if (!snapshot.Any(x => x.OldValue != enabled)) return;
        Change(
            () => { foreach (var entry in snapshot) entry.Item.IsEnabled = enabled; NotifyEnableStatesChanged(); },
            () => { foreach (var entry in snapshot) entry.Item.IsEnabled = entry.OldValue; NotifyEnableStatesChanged(); },
            () => { });
    }

    private void NotifyEnableStatesChanged()
    {
        foreach (var row in EnableRows) row.Refresh();
        RefreshEnabledTree();
        EnableAllCommand.RaiseCanExecuteChanged();
        DisableAllCommand.RaiseCanExecuteChanged();
    }

    private void RefreshEnabledTree()
    {
        var expanded = FlattenEnabledNodes(EnabledTreeNodes).ToDictionary(x => x.Key, x => x.IsExpanded, StringComparer.Ordinal);
        EnabledTreeNodes.Clear();
        for (var ti = 0; ti < _config.TestItems.Count; ti++)
        {
            var top = _config.TestItems[ti];
            var topNode = new EnabledTreeNodeViewModel($"top:{ti}", top.TopTestItem ?? "(未命名)", expanded.GetValueOrDefault($"top:{ti}", true));
            for (var si = 0; si < top.SubTestItems.Count; si++)
            {
                var sub = top.SubTestItems[si];
                var enabledChannels = sub.Enable.Select((item, index) => (item, index)).Where(x => x.item.IsEnabled).ToArray();
                if (enabledChannels.Length == 0) continue;
                var subKey = $"sub:{ti}:{si}";
                var subNode = new EnabledTreeNodeViewModel(subKey, sub.Name ?? "(未命名)", expanded.GetValueOrDefault(subKey, false), sub);
                foreach (var (channel, index) in enabledChannels)
                    subNode.Children.Add(new EnabledTreeNodeViewModel($"channel:{ti}:{si}:{index}", channel.ChannelName ?? "(未命名通道)", false));
                topNode.Children.Add(subNode);
            }
            if (topNode.Children.Count > 0) EnabledTreeNodes.Add(topNode);
        }
        OnPropertyChanged(nameof(EnabledSubItemCount));
        UpdateEnabledTreeSelection();
    }

    private static IEnumerable<EnabledTreeNodeViewModel> FlattenEnabledNodes(IEnumerable<EnabledTreeNodeViewModel> roots)
    {
        foreach (var node in roots)
        {
            yield return node;
            foreach (var child in FlattenEnabledNodes(node.Children)) yield return child;
        }
    }

    private void UpdateEnabledTreeSelection()
    {
        var selectedSub = SelectedNode?.SubItem;
        foreach (var node in FlattenEnabledNodes(EnabledTreeNodes)) node.IsSelected = ReferenceEquals(node.SubItem, selectedSub);
    }

    private void Undo()
    {
        if (!_undo.Undo()) return;
        IsDirty = _undo.Count > 0; StatusText = IsDirty ? "已撤销一步" : "已撤销全部未保存修改";
        NotifyEnableStatesChanged(); ValidateAll();
    }

    private void SetErrors(IEnumerable<ValidationError> errors)
    {
        Errors.Clear(); foreach (var error in errors) Errors.Add(error); OnPropertyChanged(nameof(HasErrors));
    }

    private void Locate(ValidationError error)
    {
        if (error.TopIndex >= 0 && error.TopIndex < TreeNodes.Count)
        {
            var root = TreeNodes[error.TopIndex]; root.IsExpanded = true;
            SelectedNode = error.SubIndex >= 0 && error.SubIndex < root.Children.Count ? root.Children[error.SubIndex] : root;
        }
        if (error.Section == "ParamCFG" && error.RowIndex >= 0 && error.RowIndex < ParameterRows.Count) SelectedParameter = ParameterRows[error.RowIndex];
        if (error.Section == "Limits" && error.RowIndex >= 0 && error.RowIndex < LimitRows.Count) SelectedLimit = LimitRows[error.RowIndex];
        ErrorNavigationRequested?.Invoke(this, error);
    }
}

public sealed class EnabledTreeNodeViewModel : ViewModelBase
{
    private bool _isExpanded;
    private bool _isSelected;
    public EnabledTreeNodeViewModel(string key, string header, bool isExpanded, SubTestItem? subItem = null)
    { Key = key; Header = header; _isExpanded = isExpanded; SubItem = subItem; }
    public string Key { get; }
    public string Header { get; }
    public SubTestItem? SubItem { get; }
    public bool IsExpanded { get => _isExpanded; set => Set(ref _isExpanded, value); }
    public bool IsSelected { get => _isSelected; set => Set(ref _isSelected, value); }
    public ObservableCollection<EnabledTreeNodeViewModel> Children { get; } = [];
}

public sealed class TreeNodeViewModel : ViewModelBase
{
    private bool _isExpanded = true; private bool _isSelected;
    private TreeNodeViewModel(MainWindowViewModel owner, TestItem top, SubTestItem? sub)
    {
        TestItem = top; SubItem = sub;
        AddCommand = new RelayCommand(_ => owner.AddSubItem(top, sub), _ => top.SubTestItems.Count > 0);
        CopyCommand = new RelayCommand(_ => { if (sub is not null) owner.CopySubItem(top, sub); }, _ => sub is not null);
        DeleteCommand = new RelayCommand(_ => { if (sub is not null) owner.DeleteSubItem(top, sub); }, _ => sub is not null);
    }
    public static TreeNodeViewModel CreateRoot(MainWindowViewModel owner, TestItem top) => new(owner, top, null);
    public static TreeNodeViewModel CreateChild(MainWindowViewModel owner, TestItem top, SubTestItem sub) => new(owner, top, sub);
    public TestItem TestItem { get; }
    public SubTestItem? SubItem { get; }
    public string Header => SubItem?.Name ?? TestItem.TopTestItem ?? "(未命名)";
    public bool IsRoot => SubItem is null;
    public bool IsExpanded { get => _isExpanded; set => Set(ref _isExpanded, value); }
    public bool IsSelected { get => _isSelected; set => Set(ref _isSelected, value); }
    public ObservableCollection<TreeNodeViewModel> Children { get; } = [];
    public RelayCommand AddCommand { get; }
    public RelayCommand CopyCommand { get; }
    public RelayCommand DeleteCommand { get; }
}

public abstract class EditableRowViewModel(MainWindowViewModel owner) : ViewModelBase, IDataErrorInfo
{
    protected MainWindowViewModel Owner { get; } = owner;
    public string Error => string.Empty;
    public abstract string this[string columnName] { get; }
    protected void ChangeText(FlexibleText field, string? value, string propertyName)
    {
        if (field.Value == value && field.HasValidJsonType) return;
        var old = field.Value; var oldType = field.HasValidJsonType;
        Owner.Change(() => { field.Value = value; }, () => { field.Value = old; field.HasValidJsonType = oldType; }, () => OnPropertyChanged(propertyName));
    }
}

public sealed class EnableRowViewModel(MainWindowViewModel owner, EnableItem model, Action changed) : EditableRowViewModel(owner)
{
    public string ChannelName => model.ChannelName ?? string.Empty;
    public bool IsEnabled
    {
        get => model.IsEnabled;
        set { if (model.IsEnabled != value) { var old = model.IsEnabled; Owner.Change(() => model.IsEnabled = value, () => model.IsEnabled = old, () => { OnPropertyChanged(); changed(); }); } }
    }
    public override string this[string columnName] => columnName == nameof(IsEnabled) && !model.BooleanTypeValid ? "必须是布尔值" : string.Empty;
    public void Refresh() => OnPropertyChanged(nameof(IsEnabled));
}

public sealed class ParamRowViewModel(MainWindowViewModel owner, ParamCfgItem model) : EditableRowViewModel(owner)
{
    public string? Name => model.Name.Value;
    public string? SetVal { get => model.SetVal.Value; set => ChangeText(model.SetVal, value, nameof(SetVal)); }
    public string? Low { get => model.Low.Value; set => ChangeText(model.Low, value, nameof(Low)); }
    public string? High { get => model.High.Value; set => ChangeText(model.High, value, nameof(High)); }
    public string? Unit { get => model.Unit.Value; set => ChangeText(model.Unit, value, nameof(Unit)); }
    public string? Comment { get => model.Comment.Value; set => ChangeText(model.Comment, value, nameof(Comment)); }
    public override string this[string name] => name switch
    {
        nameof(SetVal) => Owner.NumericError(model.SetVal) ?? string.Empty, nameof(Low) => Owner.NumericError(model.Low) ?? string.Empty, nameof(High) => Owner.NumericError(model.High) ?? string.Empty,
        nameof(Unit) when !model.Unit.HasValidJsonType => "必须是字符串或 null", nameof(Comment) when !model.Comment.HasValidJsonType => "必须是字符串或 null", _ => string.Empty
    };
}

public sealed class LimitRowViewModel(MainWindowViewModel owner, LimitItem model) : EditableRowViewModel(owner)
{
    public string? Name => model.Name.Value;
    public string? CompType { get => model.CompType.Value; set => ChangeText(model.CompType, value, nameof(CompType)); }
    public string? Low { get => model.Low.Value; set => ChangeText(model.Low, value, nameof(Low)); }
    public string? High { get => model.High.Value; set => ChangeText(model.High, value, nameof(High)); }
    public string? Unit { get => model.Unit.Value; set => ChangeText(model.Unit, value, nameof(Unit)); }
    public string? Comment { get => model.Comment.Value; set => ChangeText(model.Comment, value, nameof(Comment)); }
    public override string this[string name] => name switch
    {
        nameof(CompType) when !model.CompType.HasValidJsonType => "必须是字符串",
        nameof(CompType) when !CompTypeCatalog.IsValid(model.CompType.Value) => "比较类型无效",
        nameof(Low) => Owner.NumericError(model.Low) ?? string.Empty, nameof(High) => Owner.NumericError(model.High) ?? string.Empty,
        nameof(Unit) when !model.Unit.HasValidJsonType => "必须是字符串或 null", nameof(Comment) when !model.Comment.HasValidJsonType => "必须是字符串或 null", _ => string.Empty
    };
}
