using System.Windows;
using TestConfigEditor.Models;
using TestConfigEditor.ViewModels;
using TestConfigEditor.Views;
using Microsoft.Win32;
namespace TestConfigEditor.Services;
public sealed class WpfDialogService(FileService files, JsonConfigService json) : IDialogService
{
    public void ShowError(string title, string message) => MessageBox.Show(CurrentOwner(), message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    public void ShowInfo(string title, string message) => MessageBox.Show(CurrentOwner(), message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    public bool Confirm(string title, string message) => MessageBox.Show(CurrentOwner(), message, title, MessageBoxButton.OKCancel, MessageBoxImage.Question) == MessageBoxResult.OK;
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
    public Task<PickedConfig?> PickConfigAsync(string? currentPath = null)
    {
        var vm = new ConfigSelectViewModel(files, json, this, currentPath); var window = new ConfigSelectWindow(vm); if (CurrentOwner() is { } owner) window.Owner = owner;
        vm.SelectPath(currentPath); PickedConfig? result = null;
        vm.ConfigAccepted += (_, value) => { result = value; window.DialogResult = true; };
        vm.ErrorRaised += (_, message) => ShowError("配置加载失败", message); window.ShowDialog(); return Task.FromResult(result);
    }
    public (SubTestItem Template, string Name)? RequestNewSubItem(IReadOnlyList<SubTestItem> templates, SubTestItem? initialTemplate, bool isCopy)
    {
        var vm = new SubItemDialogViewModel(templates, initialTemplate, isCopy); var window = new SubItemDialog(vm); if (CurrentOwner() is { } owner) window.Owner = owner;
        return window.ShowDialog() == true && vm.SelectedTemplate is not null ? (vm.SelectedTemplate, vm.Name) : null;
    }
    private static Window? CurrentOwner() => Application.Current?.Windows.OfType<Window>().FirstOrDefault(x => x.IsActive);
}
