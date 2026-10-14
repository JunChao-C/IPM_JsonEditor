using TestConfigEditor.Models;
using TestConfigEditor.Services;
namespace TestConfigEditor.Tests;
public sealed class SaveAndUndoTests
{
    [Fact]
    public async Task SafeSaveReplacesFileWithFormattedJson()
    {
        using var file = new TestFile("old"); var validation = new ValidationService(); var json = new JsonConfigService(validation); var config = ValidConfig();
        await new FileService().SafeSaveAsync(file.Path, config, json);
        var saved = await File.ReadAllTextAsync(file.Path); Assert.Contains(Environment.NewLine, saved); Assert.Contains("\"TestItemCFG\"", saved); Assert.DoesNotContain("old", saved);
    }

    [Fact]
    public void UndoCoversFieldAndEnableChanges()
    {
        var undo = new UndoService(); var field = "old"; var enabled = false;
        undo.Execute(new DelegateUndoAction(() => field = "new", () => field = "old"));
        undo.Execute(new DelegateUndoAction(() => enabled = true, () => enabled = false));
        Assert.True(enabled); Assert.True(undo.Undo()); Assert.False(enabled); Assert.True(undo.Undo()); Assert.Equal("old", field);
    }

    [Fact]
    public void UndoCoversAddCopyAndDeleteSubItems()
    {
        var undo = new UndoService(); var top = new TestItem(); var source = new SubTestItem { Name = "A" }; top.SubTestItems.Add(source);
        var added = source.DeepClone("B"); undo.Execute(new DelegateUndoAction(() => top.SubTestItems.Add(added), () => top.SubTestItems.Remove(added))); Assert.Equal(2, top.SubTestItems.Count); undo.Undo(); Assert.Single(top.SubTestItems);
        var copied = source.DeepClone("Copy"); undo.Execute(new DelegateUndoAction(() => top.SubTestItems.Insert(1, copied), () => top.SubTestItems.Remove(copied))); undo.Undo(); Assert.Single(top.SubTestItems);
        undo.Execute(new DelegateUndoAction(() => top.SubTestItems.Remove(source), () => top.SubTestItems.Insert(0, source))); Assert.Empty(top.SubTestItems); undo.Undo(); Assert.Same(source, top.SubTestItems[0]);
    }

    [Fact]
    public void ClearDropsUndoHistoryAfterSuccessfulSavePoint()
    {
        var undo = new UndoService(); undo.Execute(new DelegateUndoAction(() => { }, () => { })); undo.Clear(); Assert.False(undo.CanUndo); Assert.Equal(0, undo.Count);
    }

    private static TestConfig ValidConfig()
    {
        var config = new TestConfig(); var top = new TestItem { TopTestItem = "Top" }; var sub = new SubTestItem { Name = "Sub" }; sub.Enable.Add(new EnableItem { ChannelName = "C", IsEnabled = true }); top.SubTestItems.Add(sub); config.TestItems.Add(top); return config;
    }
}
