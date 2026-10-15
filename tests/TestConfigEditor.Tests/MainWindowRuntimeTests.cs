using System.Threading;
using System.Windows.Controls;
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
                top.SubTestItems.Add(sub); config.TestItems.Add(top);
                var validation = new ValidationService();
                var dialogs = new FakeDialogs();
                var viewModel = new MainWindowViewModel("C:\\Temp\\SequenceParamCFG.json", config,
                    new JsonConfigService(validation), validation, new FileService(), new UndoService(), dialogs);
                var window = new MainWindow(viewModel);
                Assert.Equal(1400, window.Width); Assert.Equal(900, window.Height);
                AssertUnitColumnIsReadOnly(window, "ParameterGrid");
                AssertUnitColumnIsReadOnly(window, "LimitGrid");
                dialogs.EditModeChoice = new(true, false);
                viewModel.OpenEditModeCommand.Execute(null);
                AssertUnitColumnIsEditable(window, "ParameterGrid");
                AssertUnitColumnIsEditable(window, "LimitGrid");
                dialogs.EditModeChoice = new(false, false);
                viewModel.OpenEditModeCommand.Execute(null);
                AssertUnitColumnIsReadOnly(window, "ParameterGrid");
                AssertUnitColumnIsReadOnly(window, "LimitGrid");
                window.Show();
                window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Assert.True(window.IsVisible);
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

    private static void AssertUnitColumnIsReadOnly(MainWindow window, string gridName)
    {
        var grid = Assert.IsType<DataGrid>(window.FindName(gridName));
        var unitColumn = Assert.Single(grid.Columns, column => Equals(column.Header, "Unit"));
        Assert.True(unitColumn.IsReadOnly);
    }

    private static void AssertUnitColumnIsEditable(MainWindow window, string gridName)
    {
        var grid = Assert.IsType<DataGrid>(window.FindName(gridName));
        var unitColumn = Assert.Single(grid.Columns, column => Equals(column.Header, "Unit"));
        Assert.False(unitColumn.IsReadOnly);
        var nameColumn = Assert.Single(grid.Columns, column => Equals(column.Header, "Name"));
        Assert.False(nameColumn.IsReadOnly);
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
