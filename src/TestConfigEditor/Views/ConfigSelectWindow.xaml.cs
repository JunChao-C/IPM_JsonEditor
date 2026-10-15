using System.Windows;
using TestConfigEditor.ViewModels;
namespace TestConfigEditor.Views;
public partial class ConfigSelectWindow : Window { public ConfigSelectWindow(ConfigSelectViewModel vm) { InitializeComponent(); DataContext = vm; } }
