using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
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
        viewModel.PropertyChanged += ViewModel_OnPropertyChanged;
        UpdateFullEditColumns();
        Closing += OnClosing;
    }
    private void ViewModel_OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.IsFullEditEnabled)) UpdateFullEditColumns();
    }
    private void UpdateFullEditColumns()
    {
        var readOnly = !_viewModel.IsFullEditEnabled;
        ParameterNameColumn.IsReadOnly = readOnly;
        ParameterUnitColumn.IsReadOnly = readOnly;
        LimitNameColumn.IsReadOnly = readOnly;
        LimitUnitColumn.IsReadOnly = readOnly;
    }
    private void ProjectTree_OnSelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e) { if (e.NewValue is TreeNodeViewModel node) _viewModel.SelectedNode = node; }
    private void ProjectTree_OnPreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source) return;
        // Select the actual nested node before WPF evaluates context-menu commands.
        if (FindAncestor<TreeViewItem>(source) is not { } item) return;
        item.IsSelected = true;
        item.Focus();
    }
    private static T? FindAncestor<T>(DependencyObject source) where T : DependencyObject
    {
        DependencyObject? current = source;
        while (current is not null)
        {
            if (current is T match) return match;
            current = current switch
            {
                Visual or Visual3D => VisualTreeHelper.GetParent(current),
                FrameworkContentElement content => content.Parent,
                _ => LogicalTreeHelper.GetParent(current)
            };
        }
        return null;
    }
    private void DataGrid_OnPreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is not DataGrid grid || e.OriginalSource is not DependencyObject source) return;
        if (ItemsControl.ContainerFromElement(grid, source) is not DataGridRow row) return;
        row.IsSelected = true;
        grid.SelectedItem = row.Item;
        grid.CurrentItem = row.Item;
    }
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
