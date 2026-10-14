using System.Windows;
using TestConfigEditor.ViewModels;
namespace TestConfigEditor.Views;
public partial class SubItemDialog : Window
{
    public SubItemDialog(SubItemDialogViewModel vm) { InitializeComponent(); DataContext = vm; vm.Accepted += (_, _) => DialogResult = true; vm.Cancelled += (_, _) => DialogResult = false; }
}
