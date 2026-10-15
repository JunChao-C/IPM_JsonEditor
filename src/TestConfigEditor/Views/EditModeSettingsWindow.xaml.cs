using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;

namespace TestConfigEditor.Views;

public partial class EditModeSettingsWindow : Window, INotifyPropertyChanged
{
    private bool _enableFullEdit;
    private bool _rememberNextStartup;

    public EditModeSettingsWindow(bool enableFullEdit, bool rememberNextStartup)
    {
        _enableFullEdit = enableFullEdit;
        _rememberNextStartup = enableFullEdit && rememberNextStartup;
        InitializeComponent();
        DataContext = this;
    }

    public bool EnableFullEdit
    {
        get => _enableFullEdit;
        set
        {
            if (_enableFullEdit == value) return;
            _enableFullEdit = value;
            if (!value) RememberNextStartup = false;
            OnPropertyChanged();
        }
    }

    public bool RememberNextStartup
    {
        get => _rememberNextStartup;
        set { if (_rememberNextStartup != value) { _rememberNextStartup = value; OnPropertyChanged(); } }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
    private void Apply_OnClick(object sender, RoutedEventArgs e) => DialogResult = true;
}
