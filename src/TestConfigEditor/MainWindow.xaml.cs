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
    private readonly MainWindowViewModel _viewModel; private bool _allowClose; private bool _closePromptActive; private ComboBox? _openEditorComboBox;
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
        LimitNameColumn.IsReadOnly = readOnly;
        ParameterUnitColumn.IsReadOnly = false;
        LimitUnitColumn.IsReadOnly = false;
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
    private void DetailScroller_OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not ScrollViewer scroller || e.Delta == 0 || scroller.ScrollableHeight <= 0) return;
        if (_openEditorComboBox?.IsDropDownOpen == true) return;
        _openEditorComboBox = null;
        var targetOffset = Math.Clamp(scroller.VerticalOffset - e.Delta, 0, scroller.ScrollableHeight);
        scroller.ScrollToVerticalOffset(targetOffset);
        e.Handled = true;
    }
    private void DataGrid_OnPreparingCellForEdit(object sender, DataGridPreparingCellForEditEventArgs e)
    {
        var comboBox = e.EditingElement as ComboBox ?? FindDescendant<ComboBox>(e.EditingElement);
        if (comboBox is null) return;
        comboBox.DropDownOpened -= ComboBox_OnDropDownOpened;
        comboBox.DropDownClosed -= ComboBox_OnDropDownClosed;
        comboBox.DropDownOpened += ComboBox_OnDropDownOpened;
        comboBox.DropDownClosed += ComboBox_OnDropDownClosed;
    }
    private void ComboBox_OnDropDownOpened(object? sender, EventArgs e)
    {
        if (sender is ComboBox comboBox) _openEditorComboBox = comboBox;
    }
    private void ComboBox_OnDropDownClosed(object? sender, EventArgs e)
    {
        if (sender is ComboBox { IsEditable: true } comboBox)
        {
            if (comboBox.SelectedItem is string selected) comboBox.Text = selected;
            comboBox.GetBindingExpression(ComboBox.TextProperty)?.UpdateSource();
        }
        if (ReferenceEquals(_openEditorComboBox, sender)) _openEditorComboBox = null;
    }
    private static T? FindDescendant<T>(DependencyObject source) where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(source); index++)
        {
            var child = VisualTreeHelper.GetChild(source, index);
            if (child is T match) return match;
            if (FindDescendant<T>(child) is { } descendant) return descendant;
        }
        return null;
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
    private void FocusCell(DataGrid grid, object row, string? header)
    {
        var column = grid.Columns.FirstOrDefault(x => string.Equals(x.Header?.ToString(), header, StringComparison.Ordinal)) ?? grid.Columns.FirstOrDefault();
        if (column is not null)
        {
            grid.CurrentCell = new DataGridCellInfo(row, column);
            grid.ScrollIntoView(row, column);
            grid.UpdateLayout();
            if (grid.ItemContainerGenerator.ContainerFromItem(row) is FrameworkElement target) ScrollTargetIntoDetailView(target);
        }
        grid.Focus();
    }
    private void ScrollTargetIntoDetailView(FrameworkElement target)
    {
        var position = target.TransformToAncestor(DetailScroller).Transform(new Point(0, 0));
        const double margin = 12;
        var targetTop = DetailScroller.VerticalOffset + position.Y;
        var targetBottom = targetTop + target.ActualHeight;
        var offset = DetailScroller.VerticalOffset;
        if (position.Y < margin) offset = targetTop - margin;
        else if (position.Y + target.ActualHeight > DetailScroller.ViewportHeight - margin)
            offset = targetBottom - DetailScroller.ViewportHeight + margin;
        DetailScroller.ScrollToVerticalOffset(Math.Clamp(offset, 0, DetailScroller.ScrollableHeight));
    }
}
