using System.Windows;
using TestConfigEditor.Services;

namespace TestConfigEditor.Views;

public partial class TemplateNameWindow : Window
{
    public TemplateNameWindow(string title, string itemLabel, IReadOnlyList<TemplateOption> templates)
    {
        DialogTitle = title;
        ItemLabel = itemLabel;
        Templates = templates;
        SelectedTemplate = templates.FirstOrDefault();
        InitializeComponent();
        DataContext = this;
    }

    public string DialogTitle { get; }
    public string ItemLabel { get; }
    public IReadOnlyList<TemplateOption> Templates { get; }
    public TemplateOption? SelectedTemplate { get; set; }
    public string NewName { get; set; } = string.Empty;

    private void Ok_OnClick(object sender, RoutedEventArgs e)
    {
        if (SelectedTemplate is null) { MessageBox.Show(this, "请选择模板。", "提示", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        if (string.IsNullOrWhiteSpace(NewName)) { MessageBox.Show(this, "名称不能为空。", "提示", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        NewName = NewName.Trim();
        DialogResult = true;
    }
}
