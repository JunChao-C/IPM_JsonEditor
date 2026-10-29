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
    private readonly IEditorSettingsStore _settings;
    private TestConfig _config;
    private string _currentPath;
    private TreeNodeViewModel? _selectedNode;
    private bool _isDirty;
    private DateTime? _lastSavedAt;
    private string _statusText = "就绪";
    private ParamRowViewModel? _selectedParameter;
    private LimitRowViewModel? _selectedLimit;
    private bool _isFullEditEnabled;
    private bool _rememberFullEdit;

    public MainWindowViewModel(string path, TestConfig config, JsonConfigService json, ValidationService validation,
        FileService files, UndoService undo, IDialogService dialogs, IEditorSettingsStore? settings = null)
    {
        _currentPath = path; _config = config; _json = json; _validation = validation; _files = files; _undo = undo; _dialogs = dialogs;
        _settings = settings ?? new MemoryEditorSettingsStore();
        _rememberFullEdit = _settings.LoadRememberFullEdit();
        _isFullEditEnabled = _rememberFullEdit;
        SaveCommand = new AsyncRelayCommand(async () => await SaveAsync());
        OpenCommand = new AsyncRelayCommand(OpenAsync);
        ReloadCommand = new AsyncRelayCommand(ReloadAsync);
        ValidateCommand = new RelayCommand(_ => ValidateAll());
        UndoCommand = new RelayCommand(_ => Undo(), _ => _undo.CanUndo);
        LocateErrorCommand = new RelayCommand(x => { if (x is ValidationError error) Locate(error); });
        EnableAllCommand = new RelayCommand(_ => SetAllEnableStates(true), _ => AllEnableItems().Any(x => !x.IsEnabled));
        DisableAllCommand = new RelayCommand(_ => SetAllEnableStates(false), _ => AllEnableItems().Any(x => x.IsEnabled));
        OpenEditModeCommand = new RelayCommand(_ => OpenEditModeSettings());
        AddTopItemCommand = new RelayCommand(_ => AddTopItem(), _ => IsFullEditEnabled && _config.TestItems.Count > 0);
        DeleteTopItemCommand = new RelayCommand(_ => DeleteTopItem(), _ => IsFullEditEnabled && SelectedNode is not null);
        RenameTopItemCommand = new RelayCommand(_ => RenameTopItem(), _ => IsFullEditEnabled && SelectedNode is not null);
        AddSubItemCommand = new RelayCommand(_ => AddSubItem(), _ => IsFullEditEnabled && SelectedNode is not null && AllSubItems().Any());
        DeleteSubItemCommand = new RelayCommand(_ => DeleteSubItem(), _ => IsFullEditEnabled && SelectedNode?.SubItem is not null);
        RenameSubItemCommand = new RelayCommand(_ => RenameSubItem(), _ => IsFullEditEnabled && SelectedNode?.SubItem is not null);
        AddEnableCommand = new RelayCommand(_ => AddEnable(), _ => IsFullEditEnabled && SelectedNode?.SubItem is not null);
        DeleteEnableCommand = new RelayCommand(x => DeleteEnable(x as EnableRowViewModel), x => IsFullEditEnabled && x is EnableRowViewModel);
        AddParameterCommand = new RelayCommand(_ => AddParameter(), _ => IsFullEditEnabled && SelectedNode?.SubItem is { Parameters.Count: > 0 });
        DeleteParameterCommand = new RelayCommand(_ => DeleteParameter(), _ => IsFullEditEnabled && SelectedParameter is not null);
        AddLimitCommand = new RelayCommand(_ => AddLimit(), _ => IsFullEditEnabled && SelectedNode?.SubItem is { Limits.Count: > 0 });
        DeleteLimitCommand = new RelayCommand(_ => DeleteLimit(), _ => IsFullEditEnabled && SelectedLimit is not null);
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
    public ParamRowViewModel? SelectedParameter { get => _selectedParameter; set { if (Set(ref _selectedParameter, value)) DeleteParameterCommand.RaiseCanExecuteChanged(); } }
    public LimitRowViewModel? SelectedLimit { get => _selectedLimit; set { if (Set(ref _selectedLimit, value)) DeleteLimitCommand.RaiseCanExecuteChanged(); } }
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
    public bool IsFullEditEnabled => _isFullEditEnabled;
    public bool IsCustomerMode => !IsFullEditEnabled;
    public string EditModeText => IsFullEditEnabled ? "全编辑模式" : "客户模式";

    public AsyncRelayCommand SaveCommand { get; }
    public AsyncRelayCommand OpenCommand { get; }
    public AsyncRelayCommand ReloadCommand { get; }
    public RelayCommand ValidateCommand { get; }
    public RelayCommand UndoCommand { get; }
    public RelayCommand LocateErrorCommand { get; }
    public RelayCommand EnableAllCommand { get; }
    public RelayCommand DisableAllCommand { get; }
    public RelayCommand OpenEditModeCommand { get; }
    public RelayCommand AddTopItemCommand { get; }
    public RelayCommand DeleteTopItemCommand { get; }
    public RelayCommand RenameTopItemCommand { get; }
    public RelayCommand AddSubItemCommand { get; }
    public RelayCommand DeleteSubItemCommand { get; }
    public RelayCommand RenameSubItemCommand { get; }
    public RelayCommand AddEnableCommand { get; }
    public RelayCommand DeleteEnableCommand { get; }
    public RelayCommand AddParameterCommand { get; }
    public RelayCommand DeleteParameterCommand { get; }
    public RelayCommand AddLimitCommand { get; }
    public RelayCommand DeleteLimitCommand { get; }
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

    private void OpenEditModeSettings()
    {
        var choice = _dialogs.ConfigureEditMode(IsFullEditEnabled, _rememberFullEdit);
        if (choice is null) return;
        var remember = choice.EnableFullEdit && choice.RememberNextStartup;
        try { _settings.SaveRememberFullEdit(remember); }
        catch (Exception ex) { _dialogs.ShowError("保存设置失败", ex.Message); return; }
        _rememberFullEdit = remember;
        SetFullEditMode(choice.EnableFullEdit);
    }

    private void SetFullEditMode(bool enabled)
    {
        if (_isFullEditEnabled == enabled) return;
        _isFullEditEnabled = enabled;
        OnPropertyChanged(nameof(IsFullEditEnabled));
        OnPropertyChanged(nameof(IsCustomerMode));
        OnPropertyChanged(nameof(EditModeText));
        foreach (var row in EnableRows) row.RefreshMode();
        foreach (var row in ParameterRows) row.RefreshMode();
        foreach (var row in LimitRows) row.RefreshMode();
        RaiseEditCommandStates();
        StatusText = enabled ? "已启用全编辑模式" : "已恢复客户模式";
    }

    private void AddTopItem()
    {
        var templates = _config.TestItems.Select(x => new TemplateOption(x.TopTestItem ?? "(未命名主项)", x)).ToArray();
        var result = _dialogs.PickTemplateAndName("新增主项", "主项", templates);
        if (result?.Template is not TestItem template) return;
        if (NameExists(_config.TestItems.Select(x => x.TopTestItem), result.Name)) { DuplicateName("主项", result.Name); return; }
        var item = ModelCloneService.Clone(template); item.TopTestItem = result.Name; item.TopTestItemTypeValid = true;
        var index = _config.TestItems.Count;
        Change(() => _config.TestItems.Insert(index, item), () => _config.TestItems.Remove(item),
            () => { RebuildTree(item, item.SubTestItems.FirstOrDefault()); RaiseEditCommandStates(); });
    }

    private void DeleteTopItem()
    {
        var item = SelectedNode?.TestItem;
        if (item is null || !_dialogs.ConfirmDelete("主项", item.TopTestItem ?? "(未命名)")) return;
        var index = _config.TestItems.IndexOf(item);
        Change(() => _config.TestItems.Remove(item), () => _config.TestItems.Insert(index, item),
            () => { RebuildTree(); RaiseEditCommandStates(); });
    }

    private void RenameTopItem()
    {
        var item = SelectedNode?.TestItem;
        if (item is null) return;
        var result = _dialogs.PromptName("重命名主项", "主项名称", item.TopTestItem);
        if (result is null || string.Equals(item.TopTestItem, result.Name, StringComparison.Ordinal)) return;
        if (_config.TestItems.Any(x => !ReferenceEquals(x, item) && SameName(x.TopTestItem, result.Name))) { DuplicateName("主项", result.Name); return; }
        var old = item.TopTestItem; var oldType = item.TopTestItemTypeValid; var selectedSub = SelectedNode?.SubItem;
        Change(() => { item.TopTestItem = result.Name; item.TopTestItemTypeValid = true; },
            () => { item.TopTestItem = old; item.TopTestItemTypeValid = oldType; },
            () => RebuildTree(item, selectedSub));
    }

    private void AddSubItem()
    {
        var top = SelectedNode?.TestItem;
        if (top is null) return;
        var templates = _config.TestItems.SelectMany(parent => parent.SubTestItems.Select(sub =>
            new TemplateOption($"{parent.TopTestItem ?? "(未命名主项)"} / {sub.Name ?? "(未命名子项)"}", sub))).ToArray();
        var result = _dialogs.PickTemplateAndName("新增子项", "子项", templates);
        if (result?.Template is not SubTestItem template) return;
        if (NameExists(top.SubTestItems.Select(x => x.Name), result.Name)) { DuplicateName("子项", result.Name); return; }
        var item = ModelCloneService.Clone(template); item.Name = result.Name; item.NameTypeValid = true;
        var index = top.SubTestItems.Count;
        Change(() => top.SubTestItems.Insert(index, item), () => top.SubTestItems.Remove(item),
            () => { RebuildTree(top, item); RaiseEditCommandStates(); });
    }

    private void DeleteSubItem()
    {
        var top = SelectedNode?.TestItem; var item = SelectedNode?.SubItem;
        if (top is null || item is null || !_dialogs.ConfirmDelete("子项", item.Name ?? "(未命名)")) return;
        var index = top.SubTestItems.IndexOf(item);
        Change(() => top.SubTestItems.Remove(item), () => top.SubTestItems.Insert(index, item),
            () => { RebuildTree(top); RaiseEditCommandStates(); });
    }

    private void RenameSubItem()
    {
        var top = SelectedNode?.TestItem; var item = SelectedNode?.SubItem;
        if (top is null || item is null) return;
        var result = _dialogs.PromptName("重命名子项", "子项名称", item.Name);
        if (result is null || string.Equals(item.Name, result.Name, StringComparison.Ordinal)) return;
        if (top.SubTestItems.Any(x => !ReferenceEquals(x, item) && SameName(x.Name, result.Name))) { DuplicateName("子项", result.Name); return; }
        var old = item.Name; var oldType = item.NameTypeValid;
        Change(() => { item.Name = result.Name; item.NameTypeValid = true; },
            () => { item.Name = old; item.NameTypeValid = oldType; }, () => RebuildTree(top, item));
    }

    private void AddEnable()
    {
        var sub = SelectedNode?.SubItem;
        if (sub is null) return;
        var result = _dialogs.PromptName("新增 Enable 通道", "通道名称", includeInitialState: true);
        if (result is null) return;
        if (NameExists(sub.Enable.Select(x => x.ChannelName), result.Name)) { DuplicateName("Enable 通道", result.Name); return; }
        var item = new EnableItem { ChannelName = result.Name, IsEnabled = result.InitialEnabled };
        var index = sub.Enable.Count;
        Change(() => sub.Enable.Insert(index, item), () => sub.Enable.Remove(item),
            () => { RefreshCurrentRows(); NotifyEnableStatesChanged(); RaiseEditCommandStates(); });
    }

    private void DeleteEnable(EnableRowViewModel? row)
    {
        var sub = SelectedNode?.SubItem;
        if (sub is null || row is null || !_dialogs.ConfirmDelete("Enable 通道", row.ChannelName)) return;
        var item = row.Model; var index = sub.Enable.IndexOf(item);
        Change(() => sub.Enable.Remove(item), () => sub.Enable.Insert(index, item),
            () => { RefreshCurrentRows(); NotifyEnableStatesChanged(); RaiseEditCommandStates(); });
    }

    private void AddParameter()
    {
        var sub = SelectedNode?.SubItem;
        if (sub is null) return;
        var options = sub.Parameters.Select((item, index) => new TemplateOption(item.Name.Value ?? $"参数 {index + 1}", item)).ToArray();
        if (options.Length == 0) { _dialogs.ShowInfo("无法新增", "当前子项没有可用的 ParamCFG 模板。"); return; }
        var result = _dialogs.PickTemplateAndName("新增 ParamCFG", "ParamCFG", options);
        if (result?.Template is not ParamCfgItem template) return;
        if (NameExists(sub.Parameters.Select(x => x.Name.Value), result.Name)) { DuplicateName("ParamCFG", result.Name); return; }
        var item = ModelCloneService.Clone(template); item.Name.Value = result.Name;
        var index = sub.Parameters.Count;
        Change(() => sub.Parameters.Insert(index, item), () => sub.Parameters.Remove(item),
            () => { RefreshCurrentRows(item); RaiseEditCommandStates(); });
    }

    private void DeleteParameter()
    {
        var sub = SelectedNode?.SubItem; var row = SelectedParameter;
        if (sub is null || row is null || !_dialogs.ConfirmDelete("ParamCFG", row.Name ?? "(未命名)")) return;
        var item = row.Model; var index = sub.Parameters.IndexOf(item);
        Change(() => sub.Parameters.Remove(item), () => sub.Parameters.Insert(index, item),
            () => { RefreshCurrentRows(); RaiseEditCommandStates(); });
    }

    private void AddLimit()
    {
        var sub = SelectedNode?.SubItem;
        if (sub is null) return;
        var options = sub.Limits.Select((item, index) => new TemplateOption(item.Name.Value ?? $"Limits {index + 1}", item)).ToArray();
        if (options.Length == 0) { _dialogs.ShowInfo("无法新增", "当前子项没有可用的 Limits 模板。"); return; }
        var result = _dialogs.PickTemplateAndName("新增 Limits", "Limits", options);
        if (result?.Template is not LimitItem template) return;
        if (NameExists(sub.Limits.Select(x => x.Name.Value), result.Name)) { DuplicateName("Limits", result.Name); return; }
        var item = ModelCloneService.Clone(template); item.Name.Value = result.Name;
        var index = sub.Limits.Count;
        Change(() => sub.Limits.Insert(index, item), () => sub.Limits.Remove(item),
            () => { RefreshCurrentRows(selectLimit: item); RaiseEditCommandStates(); });
    }

    private void DeleteLimit()
    {
        var sub = SelectedNode?.SubItem; var row = SelectedLimit;
        if (sub is null || row is null || !_dialogs.ConfirmDelete("Limits", row.Name ?? "(未命名)")) return;
        var item = row.Model; var index = sub.Limits.IndexOf(item);
        Change(() => sub.Limits.Remove(item), () => sub.Limits.Insert(index, item),
            () => { RefreshCurrentRows(); RaiseEditCommandStates(); });
    }

    private void RefreshCurrentRows(ParamCfgItem? selectParameter = null, LimitItem? selectLimit = null)
    {
        var node = SelectedNode;
        SelectNode(node);
        if (selectParameter is not null) SelectedParameter = ParameterRows.FirstOrDefault(x => ReferenceEquals(x.Model, selectParameter));
        if (selectLimit is not null) SelectedLimit = LimitRows.FirstOrDefault(x => ReferenceEquals(x.Model, selectLimit));
    }

    private IEnumerable<SubTestItem> AllSubItems() => _config.TestItems.SelectMany(x => x.SubTestItems);
    private static bool NameExists(IEnumerable<string?> names, string value) => names.Any(x => SameName(x, value));
    private static bool SameName(string? left, string? right) => string.Equals(left?.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);
    private void DuplicateName(string itemType, string name) => _dialogs.ShowError("名称重复", $"{itemType}名称“{name}”已经存在。");

    private void RaiseEditCommandStates()
    {
        AddTopItemCommand.RaiseCanExecuteChanged(); DeleteTopItemCommand.RaiseCanExecuteChanged(); RenameTopItemCommand.RaiseCanExecuteChanged();
        AddSubItemCommand.RaiseCanExecuteChanged(); DeleteSubItemCommand.RaiseCanExecuteChanged(); RenameSubItemCommand.RaiseCanExecuteChanged();
        AddEnableCommand.RaiseCanExecuteChanged(); DeleteEnableCommand.RaiseCanExecuteChanged();
        AddParameterCommand.RaiseCanExecuteChanged(); DeleteParameterCommand.RaiseCanExecuteChanged();
        AddLimitCommand.RaiseCanExecuteChanged(); DeleteLimitCommand.RaiseCanExecuteChanged();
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

    private void RebuildTree(TestItem? selectTop = null, SubTestItem? selectSub = null)
    {
        TreeNodes.Clear();
        foreach (var top in _config.TestItems)
        {
            var root = TreeNodeViewModel.CreateRoot(top);
            foreach (var sub in top.SubTestItems) root.Children.Add(TreeNodeViewModel.CreateChild(top, sub));
            TreeNodes.Add(root);
        }
        RefreshEnabledTree();
        SelectedNode = selectSub is not null
            ? TreeNodes.SelectMany(x => x.Children).FirstOrDefault(x => ReferenceEquals(x.SubItem, selectSub))
            : selectTop is not null ? TreeNodes.FirstOrDefault(x => ReferenceEquals(x.TestItem, selectTop))
            : TreeNodes.SelectMany(x => x.Children).FirstOrDefault() ?? TreeNodes.FirstOrDefault();
        SelectedNode ??= TreeNodes.FirstOrDefault();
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
        RaiseEditCommandStates();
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
    private TreeNodeViewModel(TestItem top, SubTestItem? sub)
    {
        TestItem = top; SubItem = sub;
    }
    public static TreeNodeViewModel CreateRoot(TestItem top) => new(top, null);
    public static TreeNodeViewModel CreateChild(TestItem top, SubTestItem sub) => new(top, sub);
    public TestItem TestItem { get; }
    public SubTestItem? SubItem { get; }
    public string Header => SubItem?.Name ?? TestItem.TopTestItem ?? "(未命名)";
    public bool IsRoot => SubItem is null;
    public bool IsExpanded { get => _isExpanded; set => Set(ref _isExpanded, value); }
    public bool IsSelected { get => _isSelected; set => Set(ref _isSelected, value); }
    public ObservableCollection<TreeNodeViewModel> Children { get; } = [];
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
    internal EnableItem Model => model;
    public bool IsFullEditEnabled => Owner.IsFullEditEnabled;
    public string ChannelName
    {
        get => model.ChannelName ?? string.Empty;
        set
        {
            if (!Owner.IsFullEditEnabled || (model.ChannelName == value && model.ChannelNameValid)) return;
            var old = model.ChannelName; var oldType = model.ChannelNameValid;
            Owner.Change(() => { model.ChannelName = value; model.ChannelNameValid = true; },
                () => { model.ChannelName = old; model.ChannelNameValid = oldType; },
                () => { OnPropertyChanged(); changed(); });
        }
    }
    public bool IsEnabled
    {
        get => model.IsEnabled;
        set { if (model.IsEnabled != value) { var old = model.IsEnabled; Owner.Change(() => model.IsEnabled = value, () => model.IsEnabled = old, () => { OnPropertyChanged(); changed(); }); } }
    }
    public override string this[string columnName] => columnName switch
    {
        nameof(ChannelName) when !model.ChannelNameValid || string.IsNullOrWhiteSpace(model.ChannelName) => "通道名称不能为空",
        nameof(IsEnabled) when !model.BooleanTypeValid => "Val 必须是 true 或 false",
        _ => string.Empty
    };
    public void Refresh() => OnPropertyChanged(nameof(IsEnabled));
    public void RefreshMode() => OnPropertyChanged(nameof(IsFullEditEnabled));
}

public abstract class UnitAwareRowViewModel : EditableRowViewModel
{
    private readonly FlexibleText unit;
    private readonly string[] numericProperties;
    private string? displayUnit;
    private bool conversionEnabled;

    protected UnitAwareRowViewModel(MainWindowViewModel owner, FlexibleText unit, string? referenceValue,
        params string[] numericProperties) : base(owner)
    {
        this.unit = unit;
        this.numericProperties = numericProperties;
        conversionEnabled = unit.HasValidJsonType && UnitCatalog.IsJsonBaseUnit(unit.Value);
        displayUnit = conversionEnabled ? UnitCatalog.SelectDisplayUnit(unit.Value, referenceValue) : unit.Value;
    }

    public string? Unit
    {
        get => displayUnit;
        set
        {
            var recognized = UnitCatalog.TryGetDisplayUnit(value, out var selected);
            var nextDisplay = recognized ? selected.DisplayName : value;
            var nextJson = recognized ? selected.JsonName : value;
            if (unit.HasValidJsonType && string.Equals(unit.Value, nextJson, StringComparison.Ordinal))
            {
                if (conversionEnabled == recognized && string.Equals(displayUnit, nextDisplay, StringComparison.Ordinal)) return;
                displayUnit = nextDisplay;
                conversionEnabled = recognized;
                NotifyUnitAndValues();
                return;
            }

            var oldValue = unit.Value;
            var oldType = unit.HasValidJsonType;
            var oldDisplay = displayUnit;
            var oldConversion = conversionEnabled;
            Owner.Change(
                () => { unit.Value = nextJson; displayUnit = nextDisplay; conversionEnabled = recognized; },
                () => { unit.Value = oldValue; unit.HasValidJsonType = oldType; displayUnit = oldDisplay; conversionEnabled = oldConversion; },
                NotifyUnitAndValues);
        }
    }

    public string UnitPrefix
    {
        get => UnitCatalog.TryGetDisplayUnit(displayUnit, out var selected) ? selected.PrefixSymbol : string.Empty;
        set
        {
            if (!UnitCatalog.TryGetDisplayUnit(displayUnit, out var current) ||
                !UnitCatalog.TryComposeDisplayUnit(value, current.BaseDisplayName, out var selected)) return;
            Unit = selected.DisplayName;
        }
    }

    public string? UnitBase
    {
        get => UnitCatalog.TryGetDisplayUnit(displayUnit, out var selected)
            ? selected.BaseDisplayName
            : displayUnit;
        set
        {
            var prefix = UnitCatalog.TryGetDisplayUnit(displayUnit, out var current)
                ? current.PrefixSymbol
                : string.Empty;
            Unit = UnitCatalog.TryComposeDisplayUnit(prefix, value, out var selected)
                ? selected.DisplayName
                : value;
        }
    }

    public bool CanSelectUnitPrefix => UnitCatalog.TryGetDisplayUnit(displayUnit, out _);

    protected string? DisplayValue(FlexibleText field) =>
        UnitCatalog.ToDisplayValue(field.Value, displayUnit, conversionEnabled);

    protected void ChangeDisplayValue(FlexibleText field, string? value, string propertyName) =>
        ChangeText(field, UnitCatalog.ToBaseValue(value, displayUnit, conversionEnabled), propertyName);

    private void NotifyUnitAndValues()
    {
        OnPropertyChanged(nameof(Unit));
        OnPropertyChanged(nameof(UnitPrefix));
        OnPropertyChanged(nameof(UnitBase));
        OnPropertyChanged(nameof(CanSelectUnitPrefix));
        foreach (var property in numericProperties) OnPropertyChanged(property);
    }
}

public sealed class ParamRowViewModel : UnitAwareRowViewModel
{
    private readonly ParamCfgItem model;
    public ParamRowViewModel(MainWindowViewModel owner, ParamCfgItem model)
        : base(owner, model.Unit, model.SetVal.Value, nameof(SetVal), nameof(Low), nameof(High)) => this.model = model;
    internal ParamCfgItem Model => model;
    public bool IsFullEditEnabled => Owner.IsFullEditEnabled;
    public string? Name { get => model.Name.Value; set { if (Owner.IsFullEditEnabled) ChangeText(model.Name, value, nameof(Name)); } }
    public string? SetVal { get => DisplayValue(model.SetVal); set => ChangeDisplayValue(model.SetVal, value, nameof(SetVal)); }
    public string? Low { get => DisplayValue(model.Low); set => ChangeDisplayValue(model.Low, value, nameof(Low)); }
    public string? High { get => DisplayValue(model.High); set => ChangeDisplayValue(model.High, value, nameof(High)); }
    public string? Comment { get => model.Comment.Value; set => ChangeText(model.Comment, value, nameof(Comment)); }
    public override string this[string name] => name switch
    {
        nameof(SetVal) => Owner.NumericError(model.SetVal) ?? string.Empty, nameof(Low) => Owner.NumericError(model.Low) ?? string.Empty, nameof(High) => Owner.NumericError(model.High) ?? string.Empty,
        nameof(Name) when !model.Name.HasValidJsonType => "必须是字符串或 null",
        nameof(Unit) when !model.Unit.HasValidJsonType => "必须是字符串或 null", nameof(Comment) when !model.Comment.HasValidJsonType => "必须是字符串或 null", _ => string.Empty
    };
    public void RefreshMode() => OnPropertyChanged(nameof(IsFullEditEnabled));
}

public sealed class LimitRowViewModel : UnitAwareRowViewModel
{
    private readonly LimitItem model;
    public LimitRowViewModel(MainWindowViewModel owner, LimitItem model)
        : base(owner, model.Unit, LimitReference(model), nameof(Low), nameof(High)) => this.model = model;
    internal LimitItem Model => model;
    public bool IsFullEditEnabled => Owner.IsFullEditEnabled;
    public string? Name { get => model.Name.Value; set { if (Owner.IsFullEditEnabled) ChangeText(model.Name, value, nameof(Name)); } }
    public string? CompType { get => model.CompType.Value; set => ChangeText(model.CompType, value, nameof(CompType)); }
    public string? Low { get => DisplayValue(model.Low); set => ChangeDisplayValue(model.Low, value, nameof(Low)); }
    public string? High { get => DisplayValue(model.High); set => ChangeDisplayValue(model.High, value, nameof(High)); }
    public string? Comment { get => model.Comment.Value; set => ChangeText(model.Comment, value, nameof(Comment)); }
    public override string this[string name] => name switch
    {
        nameof(CompType) when !model.CompType.HasValidJsonType => "必须是字符串",
        nameof(CompType) when !CompTypeCatalog.IsValid(model.CompType.Value) => "比较类型无效",
        nameof(Low) => Owner.NumericError(model.Low) ?? string.Empty, nameof(High) => Owner.NumericError(model.High) ?? string.Empty,
        nameof(Name) when !model.Name.HasValidJsonType => "必须是字符串或 null",
        nameof(Unit) when !model.Unit.HasValidJsonType => "必须是字符串或 null", nameof(Comment) when !model.Comment.HasValidJsonType => "必须是字符串或 null", _ => string.Empty
    };
    public void RefreshMode() => OnPropertyChanged(nameof(IsFullEditEnabled));

    private static string? LimitReference(LimitItem model) =>
        decimal.TryParse(model.Low.Value,
            System.Globalization.NumberStyles.AllowLeadingSign | System.Globalization.NumberStyles.AllowDecimalPoint,
            System.Globalization.CultureInfo.InvariantCulture, out var low) && low != 0
                ? model.Low.Value
                : model.High.Value;
}
