using TestConfigEditor.Commands;
using TestConfigEditor.Models;
namespace TestConfigEditor.ViewModels;
public sealed class SubItemDialogViewModel : ViewModelBase
{
    private SubTestItem? _selectedTemplate; private string _name = string.Empty;
    public SubItemDialogViewModel(IReadOnlyList<SubTestItem> templates, SubTestItem? initial, bool isCopy)
    {
        Templates = templates; IsCopy = isCopy; _selectedTemplate = initial ?? templates.FirstOrDefault();
        ConfirmCommand = new RelayCommand(_ => Accepted?.Invoke(this, EventArgs.Empty), _ => SelectedTemplate is not null && !string.IsNullOrWhiteSpace(Name));
        CancelCommand = new RelayCommand(_ => Cancelled?.Invoke(this, EventArgs.Empty));
    }
    public IReadOnlyList<SubTestItem> Templates { get; } public bool IsCopy { get; } public string Title => IsCopy ? "复制子测试项" : "新增子测试项";
    public SubTestItem? SelectedTemplate { get => _selectedTemplate; set { if (Set(ref _selectedTemplate, value)) ConfirmCommand.RaiseCanExecuteChanged(); } }
    public string Name { get => _name; set { if (Set(ref _name, value)) ConfirmCommand.RaiseCanExecuteChanged(); } }
    public RelayCommand ConfirmCommand { get; } public RelayCommand CancelCommand { get; }
    public event EventHandler? Accepted; public event EventHandler? Cancelled;
}
