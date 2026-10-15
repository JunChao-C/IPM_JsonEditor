using System.Collections.ObjectModel;
using TestConfigEditor.Commands;
using TestConfigEditor.Models;
using TestConfigEditor.Services;

namespace TestConfigEditor.ViewModels;

public class DirectoryChoice
{
    public DirectoryChoice(string path) => Path = path;
    public string Name => System.IO.Path.GetFileName(Path);
    public string Path { get; }
}

public sealed class SubDirectoryChoice : DirectoryChoice
{
    public SubDirectoryChoice(string path, bool configExists) : base(path) => ConfigExists = configExists;
    public bool ConfigExists { get; }
    public string ExistenceText => ConfigExists ? "已找到配置文件" : "缺少配置文件";
}

public sealed class ConfigSelectViewModel : ViewModelBase
{
    private readonly FileService _files;
    private readonly JsonConfigService _json;
    private readonly IDialogService _dialogs;
    private readonly string? _currentOpenPath;
    private DirectoryChoice? _selectedProject;
    private SubDirectoryChoice? _selectedSubDirectory;
    private bool _busy;

    public ConfigSelectViewModel(FileService files, JsonConfigService json, IDialogService dialogs, string? currentOpenPath = null)
    {
        _files = files; _json = json; _dialogs = dialogs; _currentOpenPath = currentOpenPath;
        OpenCommand = new AsyncRelayCommand(OpenSelectedAsync, () => SelectedSubDirectory is not null && !_busy);
        SelectFileCommand = new AsyncRelayCommand(OpenSelectedFileAsync, () => !_busy);
        RefreshCommand = new RelayCommand(_ => Refresh());
        Refresh();
    }

    public ObservableCollection<DirectoryChoice> Projects { get; } = [];
    public ObservableCollection<SubDirectoryChoice> SubDirectories { get; } = [];
    public DirectoryChoice? SelectedProject
    {
        get => _selectedProject;
        set { if (Set(ref _selectedProject, value)) LoadSubDirectories(); }
    }
    public SubDirectoryChoice? SelectedSubDirectory
    {
        get => _selectedSubDirectory;
        set { if (Set(ref _selectedSubDirectory, value)) { NotifySelection(); OpenCommand.RaiseCanExecuteChanged(); } }
    }
    public string SelectedPath => SelectedSubDirectory?.Path ?? string.Empty;
    public string ExistenceText => SelectedSubDirectory is null ? "请选择子项目录" : SelectedSubDirectory.ConfigExists ? "已找到 SequenceParamCFG.json" : "未找到 SequenceParamCFG.json";
    public string RootPath => FileService.ProjectRoot;
    public AsyncRelayCommand OpenCommand { get; }
    public AsyncRelayCommand SelectFileCommand { get; }
    public RelayCommand RefreshCommand { get; }
    public event EventHandler<PickedConfig>? ConfigAccepted;
    public event EventHandler<string>? ErrorRaised;

    public void SelectPath(string? configPath)
    {
        if (string.IsNullOrWhiteSpace(configPath)) return;
        var subPath = System.IO.Path.GetDirectoryName(configPath);
        var projectPath = subPath is null ? null : Directory.GetParent(subPath)?.FullName;
        SelectedProject = Projects.FirstOrDefault(x => string.Equals(x.Path, projectPath, StringComparison.OrdinalIgnoreCase));
        SelectedSubDirectory = SubDirectories.FirstOrDefault(x => string.Equals(x.Path, subPath, StringComparison.OrdinalIgnoreCase));
    }

    private void Refresh()
    {
        var previousProject = SelectedProject?.Path;
        Projects.Clear();
        foreach (var path in _files.GetProjectRoots()) Projects.Add(new(path));
        SelectedProject = Projects.FirstOrDefault(x => string.Equals(x.Path, previousProject, StringComparison.OrdinalIgnoreCase)) ?? Projects.FirstOrDefault();
        if (Projects.Count == 0 && !Directory.Exists(FileService.ProjectRoot)) ErrorRaised?.Invoke(this, $"根目录不存在：{FileService.ProjectRoot}");
    }

    private void LoadSubDirectories()
    {
        SubDirectories.Clear();
        if (SelectedProject is not null)
            foreach (var path in _files.GetChildDirectories(SelectedProject.Path)) SubDirectories.Add(new(path, _files.ConfigExists(path)));
        SelectedSubDirectory = SubDirectories.FirstOrDefault();
        NotifySelection(); OpenCommand.RaiseCanExecuteChanged();
    }

    private async Task OpenSelectedAsync()
    {
        if (SelectedSubDirectory is null) return;
        if (!SelectedSubDirectory.ConfigExists) { ErrorRaised?.Invoke(this, "未找到 SequenceParamCFG.json"); return; }
        await LoadPathAsync(_files.ConfigPath(SelectedSubDirectory.Path));
    }

    private async Task OpenSelectedFileAsync()
    {
        var path = _dialogs.PickJsonFile(System.IO.Path.GetDirectoryName(_currentOpenPath) ?? FileService.ProjectRoot);
        if (!string.IsNullOrWhiteSpace(path)) await LoadPathAsync(path);
    }

    private async Task LoadPathAsync(string path)
    {
        if (!string.IsNullOrWhiteSpace(_currentOpenPath) && string.Equals(_files.NormalizePath(path), _files.NormalizePath(_currentOpenPath), StringComparison.OrdinalIgnoreCase))
        { ConfigAccepted?.Invoke(this, new PickedConfig(path, null, true)); return; }
        _busy = true; OpenCommand.RaiseCanExecuteChanged(); SelectFileCommand.RaiseCanExecuteChanged();
        try
        {
            var result = await _json.LoadAsync(path);
            if (!result.Success)
            {
                ErrorRaised?.Invoke(this, string.Join(Environment.NewLine, result.Errors.Select(x => $"{x.Location}：{x.Message}")));
                return;
            }
            ConfigAccepted?.Invoke(this, new PickedConfig(path, result.Config!));
        }
        finally { _busy = false; OpenCommand.RaiseCanExecuteChanged(); SelectFileCommand.RaiseCanExecuteChanged(); }
    }

    private void NotifySelection() { OnPropertyChanged(nameof(SelectedPath)); OnPropertyChanged(nameof(ExistenceText)); }
}
