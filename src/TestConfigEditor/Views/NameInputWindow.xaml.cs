using System.Windows;

namespace TestConfigEditor.Views;

public partial class NameInputWindow : Window
{
    public NameInputWindow(string title, string label, string? initialValue, bool showInitialState, bool initialEnabled)
    {
        DialogTitle = title;
        FieldLabel = label;
        InputName = initialValue ?? string.Empty;
        ShowInitialState = showInitialState;
        InitialEnabled = initialEnabled;
        InitializeComponent();
        DataContext = this;
    }

    public string DialogTitle { get; }
    public string FieldLabel { get; }
    public string InputName { get; set; }
    public bool ShowInitialState { get; }
    public bool InitialEnabled { get; set; }

    private void Ok_OnClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(InputName)) { MessageBox.Show(this, "名称不能为空。", "提示", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        InputName = InputName.Trim();
        DialogResult = true;
    }
}
