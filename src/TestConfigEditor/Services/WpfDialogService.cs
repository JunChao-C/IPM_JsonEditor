using System.Windows;
using TestConfigEditor.ViewModels;
using TestConfigEditor.Views;
using Microsoft.Win32;
namespace TestConfigEditor.Services;
public sealed class WpfDialogService(FileService files, JsonConfigService json) : IDialogService
{
    public void ShowError(string title, string message) => MessageBox.Show(CurrentOwner(), message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    public void ShowInfo(string title, string message) => MessageBox.Show(CurrentOwner(), message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    public string? PickJsonFile(string? initialDirectory = null)
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择测试配置文件",
            Filter = "测试配置文件 (SequenceParamCFG.json)|SequenceParamCFG.json|JSON 文件 (*.json)|*.json|所有文件 (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false,
            InitialDirectory = Directory.Exists(initialDirectory) ? initialDirectory : FileService.ProjectRoot
        };
        return dialog.ShowDialog(CurrentOwner()) == true ? dialog.FileName : null;
    }
    public UnsavedChoice ConfirmUnsaved() => MessageBox.Show(CurrentOwner(), "当前配置有未保存的修改。是否先保存？", "未保存的修改", MessageBoxButton.YesNoCancel, MessageBoxImage.Warning) switch
    { MessageBoxResult.Yes => UnsavedChoice.Save, MessageBoxResult.No => UnsavedChoice.Discard, _ => UnsavedChoice.Cancel };
    public EditModeChoice? ConfigureEditMode(bool enableFullEdit, bool rememberNextStartup)
    {
        var window = new EditModeSettingsWindow(enableFullEdit, rememberNextStartup);
        if (CurrentOwner() is { } owner) window.Owner = owner;
        return window.ShowDialog() == true ? new(window.EnableFullEdit, window.RememberNextStartup) : null;
    }
    public TemplateNameResult? PickTemplateAndName(string title, string itemName, IReadOnlyList<TemplateOption> templates)
    {
        var window = new TemplateNameWindow(title, itemName, templates);
        if (CurrentOwner() is { } owner) window.Owner = owner;
        return window.ShowDialog() == true && window.SelectedTemplate is { } template
            ? new(template.Value, window.NewName) : null;
    }
    public NameInputResult? PromptName(string title, string label, string? initialValue = null, bool includeInitialState = false, bool initialEnabled = false)
    {
        var window = new NameInputWindow(title, label, initialValue, includeInitialState, initialEnabled);
        if (CurrentOwner() is { } owner) window.Owner = owner;
        return window.ShowDialog() == true ? new(window.InputName, window.InitialEnabled) : null;
    }
    public bool ConfirmDelete(string itemType, string name) => MessageBox.Show(CurrentOwner(),
        $"确定删除{itemType}“{name}”吗？此操作可以通过 Ctrl+Z 撤销。", "确认删除",
        MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
    public Task<PickedConfig?> PickConfigAsync(string? currentPath = null)
    {
        var vm = new ConfigSelectViewModel(files, json, this, currentPath); var window = new ConfigSelectWindow(vm); if (CurrentOwner() is { } owner) window.Owner = owner;
        vm.SelectPath(currentPath); PickedConfig? result = null;
        vm.ConfigAccepted += (_, value) => { result = value; window.DialogResult = true; };
        vm.ErrorRaised += (_, message) => ShowError("配置加载失败", message); window.ShowDialog(); return Task.FromResult(result);
    }
    private static Window? CurrentOwner() => Application.Current?.Windows.OfType<Window>().FirstOrDefault(x => x.IsActive);
}
