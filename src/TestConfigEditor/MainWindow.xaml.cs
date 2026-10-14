using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using TestConfigEditor.Models;
using TestConfigEditor.ViewModels;

namespace TestConfigEditor;
public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel; private bool _allowClose;
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent(); _viewModel = viewModel; DataContext = viewModel;
        viewModel.SelectionChanged += (_, _) => DetailScroller.ScrollToTop();
        viewModel.ErrorNavigationRequested += OnErrorNavigationRequested;
        Closing += OnClosing;
    }
    private void ProjectTree_OnSelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e) { if (e.NewValue is TreeNodeViewModel node) _viewModel.SelectedNode = node; }
    private async void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_allowClose) return; e.Cancel = true;
        if (await _viewModel.CanCloseAsync()) { _allowClose = true; Close(); }
    }
    private void OnErrorNavigationRequested(object? sender, TestConfigEditor.Models.ValidationError error)
    {
        if (error.Section == "ParamCFG" && _viewModel.SelectedParameter is { } parameter) FocusCell(ParameterGrid, parameter, error.Field);
        else if (error.Section == "Limits" && _viewModel.SelectedLimit is { } limit) FocusCell(LimitGrid, limit, error.Field == "CompType" ? "比较类型" : error.Field);
        else ProjectTree.Focus();
    }
    private static void FocusCell(DataGrid grid, object row, string? header)
    {
        var column = grid.Columns.FirstOrDefault(x => string.Equals(x.Header?.ToString(), header, StringComparison.Ordinal)) ?? grid.Columns.FirstOrDefault();
        if (column is not null) { grid.CurrentCell = new DataGridCellInfo(row, column); grid.ScrollIntoView(row, column); }
        grid.Focus();
    }
}
