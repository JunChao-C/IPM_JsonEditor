using System.Collections.ObjectModel;
using TestConfigEditor.Commands;
using TestConfigEditor.Models;
using TestConfigEditor.Services;

namespace TestConfigEditor.ViewModels;

public sealed class ProjectDirectoryItem
{
    public ProjectDirectoryItem(string path, bool exists) { Path = path; ConfigExists = exists; }
    public string Name => System.IO.Path.GetRelativePath(FileService.ProjectRoot, Path);
    public string Path { get; }
    public bool ConfigExists { get; }
    public string ExistenceText => ConfigExists ? "已找到 SequenceParamCFG.json" : "未找到 SequenceParamCFG.json";
}

public sealed class ConfigSelectViewModel : ViewModelBase
{
    private readonly FileService _files;
    private readonly JsonConfigService _json;
    private ProjectDirectoryItem? _selected;
    private bool _busy;
    private readonly string? _currentOpenPath;

    public ConfigSelectViewModel(FileService files, JsonConfigService json, string? currentOpenPath = null)
    {
        _files = files; _json = json; _currentOpenPath = currentOpenPath;
        OpenCommand = new AsyncRelayCommand(OpenAsync, () => SelectedItem is not null && !_busy);
        RefreshCommand = new RelayCommand(_ => Refresh());
        Refresh();
    }

    public ObservableCollection<ProjectDirectoryItem> Directories { get; } = [];
    public ProjectDirectoryItem? SelectedItem
    {
        get => _selected;
        set { if (Set(ref _selected, value)) { OnPropertyChanged(nameof(SelectedPath)); OnPropertyChanged(nameof(ExistenceText)); OpenCommand.RaiseCanExecuteChanged(); } }
    }
    public string SelectedPath => SelectedItem?.Path ?? string.Empty;
    public string ExistenceText => SelectedItem?.ExistenceText ?? "请选择项目文件夹";
    public string RootPath => FileService.ProjectRoot;
    public AsyncRelayCommand OpenCommand { get; }
    public RelayCommand RefreshCommand { get; }
    public event EventHandler<PickedConfig>? ConfigAccepted;
    public event EventHandler<string>? ErrorRaised;

    public void SelectPath(string? configPath)
    {
        if (string.IsNullOrWhiteSpace(configPath)) return;
        var directory = System.IO.Path.GetDirectoryName(configPath);
        SelectedItem = Directories.FirstOrDefault(x => string.Equals(x.Path, directory, StringComparison.OrdinalIgnoreCase));
    }

    private void Refresh()
    {
        Directories.Clear();
        foreach (var path in _files.GetProjectDirectories()) Directories.Add(new(path, _files.ConfigExists(path)));
        if (Directories.Count == 0 && !Directory.Exists(FileService.ProjectRoot)) ErrorRaised?.Invoke(this, $"根目录不存在：{FileService.ProjectRoot}");
    }

    private async Task OpenAsync()
    {
        if (SelectedItem is null) return;
        if (!SelectedItem.ConfigExists) { ErrorRaised?.Invoke(this, "未找到 SequenceParamCFG.json"); return; }
        _busy = true; OpenCommand.RaiseCanExecuteChanged();
        try
        {
            var path = _files.ConfigPath(SelectedItem.Path);
            if (!string.IsNullOrWhiteSpace(_currentOpenPath) && string.Equals(_files.NormalizePath(path), _files.NormalizePath(_currentOpenPath), StringComparison.OrdinalIgnoreCase))
            {
                ConfigAccepted?.Invoke(this, new PickedConfig(path, null, true));
                return;
            }
            var result = await _json.LoadAsync(path);
            if (!result.Success)
            {
                ErrorRaised?.Invoke(this, string.Join(Environment.NewLine, result.Errors.Select(x => $"{x.Location}：{x.Message}")));
                return;
            }
            ConfigAccepted?.Invoke(this, new PickedConfig(path, result.Config!));
        }
        finally { _busy = false; OpenCommand.RaiseCanExecuteChanged(); }
    }
}
