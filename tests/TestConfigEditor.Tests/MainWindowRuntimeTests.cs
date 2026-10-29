using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using TestConfigEditor.Models;
using TestConfigEditor.Services;
using TestConfigEditor.ViewModels;

namespace TestConfigEditor.Tests;

public sealed class MainWindowRuntimeTests
{
    [Fact]
    public void MainWindowCanBeConstructedOnStaThread()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var app = new App(); app.InitializeComponent();
                var config = new TestConfig();
                var top = new TestItem { TopTestItem = "Top" };
                var sub = new SubTestItem { Name = "Sub" };
                sub.Enable.Add(new EnableItem { ChannelName = "Channel", IsEnabled = true });
                sub.Parameters.Add(new ParamCfgItem
                {
                    Name = new FlexibleText("CurrLev"), SetVal = new FlexibleText("2.5"),
                    Low = new FlexibleText("1.5"), High = new FlexibleText("1.5"),
                    Unit = new FlexibleText("A"), Comment = new FlexibleText(string.Empty)
                });
                for (var index = 0; index < 40; index++)
                {
                    sub.Parameters.Add(new ParamCfgItem
                    {
                        Name = new FlexibleText($"Param{index}"), SetVal = new FlexibleText("1"),
                        Low = new FlexibleText("0"), High = new FlexibleText("2"),
                        Unit = new FlexibleText("A"), Comment = new FlexibleText(string.Empty)
                    });
                }
                sub.Limits.Add(new LimitItem
                {
                    Name = new FlexibleText("Limit"), CompType = new FlexibleText("GELE"),
                    Low = new FlexibleText("0"), High = new FlexibleText("2"),
                    Unit = new FlexibleText("A"), Comment = new FlexibleText(string.Empty)
                });
                top.SubTestItems.Add(sub); config.TestItems.Add(top);
                var validation = new ValidationService();
                var dialogs = new FakeDialogs();
                var viewModel = new MainWindowViewModel("C:\\Temp\\SequenceParamCFG.json", config,
                    new JsonConfigService(validation), validation, new FileService(), new UndoService(), dialogs);
                var window = new MainWindow(viewModel);
                Assert.Equal(1400, window.Width); Assert.Equal(900, window.Height);
                AssertCustomerModeColumns(window, "ParameterGrid");
                AssertCustomerModeColumns(window, "LimitGrid");
                dialogs.EditModeChoice = new(true, false);
                viewModel.OpenEditModeCommand.Execute(null);
                AssertUnitColumnIsEditable(window, "ParameterGrid");
                AssertUnitColumnIsEditable(window, "LimitGrid");
                dialogs.EditModeChoice = new(false, false);
                viewModel.OpenEditModeCommand.Execute(null);
                AssertCustomerModeColumns(window, "ParameterGrid");
                AssertCustomerModeColumns(window, "LimitGrid");
                window.Show();
                window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Assert.True(window.IsVisible);
                var detailScroller = Assert.IsType<ScrollViewer>(window.FindName("DetailScroller"));
                var parameterGrid = Assert.IsType<DataGrid>(window.FindName("ParameterGrid"));
                Assert.True(detailScroller.ScrollableHeight > 0);
                var wheelEvent = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, -120)
                {
                    RoutedEvent = UIElement.PreviewMouseWheelEvent
                };
                parameterGrid.RaiseEvent(wheelEvent);
                window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Assert.True(wheelEvent.Handled);
                Assert.True(detailScroller.VerticalOffset > 0);
                var limitGrid = Assert.IsType<DataGrid>(window.FindName("LimitGrid"));
                limitGrid.SelectedIndex = 0;
                limitGrid.CurrentCell = new DataGridCellInfo(limitGrid.Items[0], limitGrid.Columns[1]);
                limitGrid.Focus();
                Assert.True(limitGrid.BeginEdit());
                limitGrid.UpdateLayout();
                var comboBox = Assert.IsType<ComboBox>(FindVisualDescendant<ComboBox>(limitGrid));
                comboBox.IsDropDownOpen = true;
                window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                var offsetBeforeComboWheel = detailScroller.VerticalOffset;
                var comboWheelEvent = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, -120)
                {
                    RoutedEvent = UIElement.PreviewMouseWheelEvent
                };
                comboBox.RaiseEvent(comboWheelEvent);
                window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Assert.Equal(offsetBeforeComboWheel, detailScroller.VerticalOffset);
                comboBox.IsDropDownOpen = false;
                Assert.True(limitGrid.CommitEdit());
                var unitColumn = Assert.Single(limitGrid.Columns, column => Equals(column.Header, "Unit"));
                limitGrid.CurrentCell = new DataGridCellInfo(limitGrid.Items[0], unitColumn);
                Assert.True(limitGrid.BeginEdit());
                limitGrid.UpdateLayout();
                var unitComboBox = Assert.IsType<ComboBox>(FindVisualDescendant<ComboBox>(limitGrid, combo => combo.IsEditable));
                var prefixComboBox = Assert.IsType<ComboBox>(FindVisualDescendant<ComboBox>(limitGrid,
                    combo => ReferenceEquals(combo.ItemsSource, UnitCatalog.PrefixOptions)));
                Assert.Contains("Hz", unitComboBox.Items.Cast<string>());
                Assert.Equal(8, prefixComboBox.Items.Count);
                unitComboBox.Text = "Hz";
                Assert.NotNull(unitComboBox.GetBindingExpression(ComboBox.TextProperty));
                unitComboBox.GetBindingExpression(ComboBox.TextProperty)!.UpdateSource();
                window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                prefixComboBox.SelectedValue = "m";
                prefixComboBox.GetBindingExpression(ComboBox.SelectedValueProperty)!.UpdateSource();
                window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Assert.Equal("m", prefixComboBox.SelectedValue);
                Assert.Equal("m", viewModel.LimitRows[0].UnitPrefix);
                Assert.Equal("mHz", viewModel.LimitRows[0].Unit);
                viewModel.ValidateCommand.Execute(null);
                window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Assert.Contains(viewModel.Errors, error => error.Field == "SetVal");
                viewModel.DisableAllCommand.Execute(null);
                window.Close();
                window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Assert.False(window.IsVisible);
                app.Shutdown();
            }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
        if (failure is not null) throw failure;
    }

    private static void AssertCustomerModeColumns(MainWindow window, string gridName)
    {
        var grid = Assert.IsType<DataGrid>(window.FindName(gridName));
        var unitColumn = Assert.Single(grid.Columns, column => Equals(column.Header, "Unit"));
        Assert.False(unitColumn.IsReadOnly);
        var nameColumn = Assert.Single(grid.Columns, column => Equals(column.Header, "Name"));
        Assert.True(nameColumn.IsReadOnly);
    }

    private static void AssertUnitColumnIsEditable(MainWindow window, string gridName)
    {
        var grid = Assert.IsType<DataGrid>(window.FindName(gridName));
        var unitColumn = Assert.Single(grid.Columns, column => Equals(column.Header, "Unit"));
        Assert.False(unitColumn.IsReadOnly);
        var nameColumn = Assert.Single(grid.Columns, column => Equals(column.Header, "Name"));
        Assert.False(nameColumn.IsReadOnly);
    }

    private static T? FindVisualDescendant<T>(DependencyObject parent, Func<T, bool>? predicate = null) where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is T match && (predicate is null || predicate(match))) return match;
            if (FindVisualDescendant(child, predicate) is { } descendant) return descendant;
        }
        return null;
    }

    private sealed class FakeDialogs : IDialogService
    {
        public EditModeChoice? EditModeChoice { get; set; }
        public EditModeChoice? ConfigureEditMode(bool enableFullEdit, bool rememberNextStartup) => EditModeChoice;
        public UnsavedChoice ConfirmUnsaved() => UnsavedChoice.Discard;
        public string? PickJsonFile(string? initialDirectory = null) => null;
        public Task<PickedConfig?> PickConfigAsync(string? currentPath = null) => Task.FromResult<PickedConfig?>(null);
        public void ShowError(string title, string message) { }
        public void ShowInfo(string title, string message) { }
    }
}
