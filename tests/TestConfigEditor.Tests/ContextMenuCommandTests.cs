using TestConfigEditor.Models;
using TestConfigEditor.Services;
using TestConfigEditor.ViewModels;

namespace TestConfigEditor.Tests;

public sealed class ContextMenuCommandTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SubItemDialogViewModelCanBeCreatedForEveryMenuMode(bool isCopy)
    {
        var template = new SubTestItem { Name = "A" };

        var viewModel = new SubItemDialogViewModel([template], isCopy ? template : null, isCopy);

        Assert.Same(template, viewModel.SelectedTemplate);
        Assert.False(viewModel.ConfirmCommand.CanExecute(null));
        viewModel.Name = "B";
        Assert.True(viewModel.ConfirmCommand.CanExecute(null));
    }

    [Fact]
    public void AddCopyAndDeleteCommandsUpdateTheSelectedTopItem()
    {
        var dialogs = new FakeDialogs();
        var (viewModel, top) = CreateViewModel(dialogs);

        dialogs.NextName = "Added";
        viewModel.TreeNodes[0].AddCommand.Execute(null);
        Assert.Equal(["Original", "Added"], top.SubTestItems.Select(x => x.Name));

        dialogs.NextName = "Copied";
        viewModel.TreeNodes[0].Children[0].CopyCommand.Execute(null);
        Assert.Equal(["Original", "Copied", "Added"], top.SubTestItems.Select(x => x.Name));

        viewModel.TreeNodes[0].Children[1].DeleteCommand.Execute(null);
        Assert.Equal(["Original", "Added"], top.SubTestItems.Select(x => x.Name));
    }

    private static (MainWindowViewModel ViewModel, TestItem Top) CreateViewModel(FakeDialogs dialogs)
    {
        var config = new TestConfig();
        var top = new TestItem { TopTestItem = "Top" };
        var original = new SubTestItem { Name = "Original" };
        original.Enable.Add(new EnableItem { ChannelName = "Channel", IsEnabled = true });
        top.SubTestItems.Add(original);
        config.TestItems.Add(top);
        var validation = new ValidationService();
        var viewModel = new MainWindowViewModel("C:\\Temp\\SequenceParamCFG.json", config,
            new JsonConfigService(validation), validation, new FileService(), new UndoService(), dialogs);
        return (viewModel, top);
    }

    private sealed class FakeDialogs : IDialogService
    {
        public string NextName { get; set; } = string.Empty;
        public bool Confirm(string title, string message) => true;
        public UnsavedChoice ConfirmUnsaved() => UnsavedChoice.Discard;
        public string? PickJsonFile(string? initialDirectory = null) => null;
        public Task<PickedConfig?> PickConfigAsync(string? currentPath = null) => Task.FromResult<PickedConfig?>(null);
        public (SubTestItem Template, string Name)? RequestNewSubItem(IReadOnlyList<SubTestItem> templates, SubTestItem? initialTemplate, bool isCopy) =>
            (initialTemplate ?? templates[0], NextName);
        public void ShowError(string title, string message) { }
        public void ShowInfo(string title, string message) { }
    }
}
