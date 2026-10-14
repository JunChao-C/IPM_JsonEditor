using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using TestConfigEditor.Models;
using TestConfigEditor.ViewModels;

namespace TestConfigEditor;
public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel; private bool _allowClose; private bool _closePromptActive;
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
        if (_allowClose || !_viewModel.IsDirty) return;
        e.Cancel = true;
        if (_closePromptActive) return;
        _closePromptActive = true;
        try
        {
            if (!await _viewModel.CanCloseAsync()) return;
            _allowClose = true;
            await Dispatcher.InvokeAsync(() =>
            {
                if (IsLoaded && IsVisible && !Dispatcher.HasShutdownStarted) Close();
            });
        }
        finally { _closePromptActive = false; }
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
