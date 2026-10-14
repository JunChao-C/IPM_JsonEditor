using TestConfigEditor.Models;
using TestConfigEditor.Services;
using TestConfigEditor.ViewModels;

namespace TestConfigEditor.Tests;

public sealed class EnabledTreeTests
{
    [Fact]
    public void ShowsWholeFileEnabledSubItemsWithChannelsNestedAndSupportsGlobalUndo()
    {
        var config = new TestConfig();
        var top1 = new TestItem { TopTestItem = "Top1" };
        var sub1 = Sub("Sub1", ("C1", true), ("C2", false));
        var sub2 = Sub("Sub2", ("C3", false));
        top1.SubTestItems.Add(sub1); top1.SubTestItems.Add(sub2); config.TestItems.Add(top1);
        var top2 = new TestItem { TopTestItem = "Top2" };
        top2.SubTestItems.Add(Sub("Sub3", ("C4", true))); config.TestItems.Add(top2);
        var validation = new ValidationService();
        var vm = new MainWindowViewModel("C:\\Temp\\SequenceParamCFG.json", config, new JsonConfigService(validation), validation,
            new FileService(), new UndoService(), new FakeDialogs());

        Assert.Equal(2, vm.EnabledSubItemCount);
        Assert.Equal(2, vm.EnabledTreeNodes.Count);
        Assert.Single(vm.EnabledTreeNodes[0].Children);
        Assert.Equal("Sub1", vm.EnabledTreeNodes[0].Children[0].Header);
        Assert.False(vm.EnabledTreeNodes[0].Children[0].IsExpanded);
        Assert.Single(vm.EnabledTreeNodes[0].Children[0].Children);
        Assert.Equal("C1", vm.EnabledTreeNodes[0].Children[0].Children[0].Header);

        vm.EnableAllCommand.Execute(null);
        Assert.All(config.TestItems.SelectMany(x => x.SubTestItems).SelectMany(x => x.Enable), x => Assert.True(x.IsEnabled));
        Assert.Equal(3, vm.EnabledSubItemCount);
        Assert.Equal(2, vm.EnabledTreeNodes[0].Children.Count);
        Assert.Equal(2, vm.EnabledTreeNodes[0].Children[0].Children.Count);

        vm.UndoCommand.Execute(null);
        Assert.False(sub1.Enable[1].IsEnabled);
        Assert.False(sub2.Enable[0].IsEnabled);
        Assert.Equal(2, vm.EnabledSubItemCount);

        vm.DisableAllCommand.Execute(null);
        Assert.Empty(vm.EnabledTreeNodes);
        Assert.Equal(0, vm.EnabledSubItemCount);
        vm.UndoCommand.Execute(null);
        Assert.Equal(2, vm.EnabledSubItemCount);
    }

    private static SubTestItem Sub(string name, params (string Name, bool Enabled)[] channels)
    {
        var sub = new SubTestItem { Name = name };
        foreach (var channel in channels) sub.Enable.Add(new EnableItem { ChannelName = channel.Name, IsEnabled = channel.Enabled });
        return sub;
    }

    private sealed class FakeDialogs : IDialogService
    {
        public bool Confirm(string title, string message) => true;
        public UnsavedChoice ConfirmUnsaved() => UnsavedChoice.Discard;
        public string? PickJsonFile(string? initialDirectory = null) => null;
        public Task<PickedConfig?> PickConfigAsync(string? currentPath = null) => Task.FromResult<PickedConfig?>(null);
        public (SubTestItem Template, string Name)? RequestNewSubItem(IReadOnlyList<SubTestItem> templates, SubTestItem? initialTemplate, bool isCopy) => null;
        public void ShowError(string title, string message) { }
        public void ShowInfo(string title, string message) { }
    }
}
