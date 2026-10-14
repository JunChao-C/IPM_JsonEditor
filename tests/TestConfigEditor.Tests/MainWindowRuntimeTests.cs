using System.Threading;
using System.Windows.Controls;
using System.Windows.Threading;
using TestConfigEditor.Models;
using TestConfigEditor.Services;
using TestConfigEditor.ViewModels;
using TestConfigEditor.Views;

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
                top.SubTestItems.Add(sub); config.TestItems.Add(top);
                var validation = new ValidationService();
                var viewModel = new MainWindowViewModel("C:\\Temp\\SequenceParamCFG.json", config,
                    new JsonConfigService(validation), validation, new FileService(), new UndoService(), new FakeDialogs());
                var window = new MainWindow(viewModel);
                Assert.Equal(1400, window.Width); Assert.Equal(900, window.Height);
                AssertUnitColumnIsReadOnly(window, "ParameterGrid");
                AssertUnitColumnIsReadOnly(window, "LimitGrid");
                var addDialog = new SubItemDialog(new SubItemDialogViewModel([sub], sub));
                Assert.Equal("新增子测试项", Assert.IsType<SubItemDialogViewModel>(addDialog.DataContext).Title);
                Assert.True(Assert.IsType<ComboBox>(addDialog.FindName("TemplateComboBox")).IsEnabled);
                window.Show();
                window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
                Assert.True(window.IsVisible);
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

    private sealed class FakeDialogs : IDialogService
    {
        public bool Confirm(string title, string message) => true;
        public UnsavedChoice ConfirmUnsaved() => UnsavedChoice.Discard;
        public string? PickJsonFile(string? initialDirectory = null) => null;
        public Task<PickedConfig?> PickConfigAsync(string? currentPath = null) => Task.FromResult<PickedConfig?>(null);
        public (SubTestItem Template, string Name)? RequestNewSubItem(IReadOnlyList<SubTestItem> templates, SubTestItem? initialTemplate) => null;
        public void ShowError(string title, string message) { }
        public void ShowInfo(string title, string message) { }
    }
}
