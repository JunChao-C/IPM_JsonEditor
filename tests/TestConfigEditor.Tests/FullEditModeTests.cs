using System.Text.Json.Nodes;
using TestConfigEditor.Models;
using TestConfigEditor.Services;
using TestConfigEditor.ViewModels;

namespace TestConfigEditor.Tests;

public sealed class FullEditModeTests
{
    [Fact]
    public void CustomerModeKeepsStructuralCommandsAndNamesLockedButAllowsUnitEdits()
    {
        var config = Config();
        var vm = Create(config, new FakeDialogs(), new MemoryEditorSettingsStore());

        Assert.False(vm.IsFullEditEnabled);
        Assert.False(vm.AddTopItemCommand.CanExecute(null));
        Assert.False(vm.AddSubItemCommand.CanExecute(null));
        vm.ParameterRows[0].Name = "Changed";
        vm.ParameterRows[0].Unit = "mA";
        vm.ParameterRows[0].SetVal = "1";
        vm.LimitRows[0].Name = "ChangedLimit";
        vm.LimitRows[0].Unit = "mV";
        vm.LimitRows[0].Low = "1";
        vm.EnableRows[0].ChannelName = "ChangedChannel";

        var sub = config.TestItems[0].SubTestItems[0];
        Assert.Equal("Param", sub.Parameters[0].Name.Value);
        Assert.Equal("A", sub.Parameters[0].Unit.Value);
        Assert.Equal("0.001", sub.Parameters[0].SetVal.Value);
        Assert.Equal("mA", vm.ParameterRows[0].Unit);
        Assert.Equal("Limit", sub.Limits[0].Name.Value);
        Assert.Equal("V", sub.Limits[0].Unit.Value);
        Assert.Equal("0.001", sub.Limits[0].Low.Value);
        Assert.Equal("mV", vm.LimitRows[0].Unit);
        Assert.Equal("Channel", sub.Enable[0].ChannelName);
    }

    [Fact]
    public void EditModeChoiceIsPersistedOnlyWhenRequested()
    {
        var dialogs = new FakeDialogs { EditModeChoice = new(true, true) };
        var settings = new MemoryEditorSettingsStore();
        var vm = Create(Config(), dialogs, settings);

        vm.OpenEditModeCommand.Execute(null);

        Assert.True(vm.IsFullEditEnabled);
        Assert.True(settings.RememberFullEdit);
        dialogs.EditModeChoice = new(false, true);
        vm.OpenEditModeCommand.Execute(null);
        Assert.False(vm.IsFullEditEnabled);
        Assert.False(settings.RememberFullEdit);
    }

    [Fact]
    public void NewTopAndSubItemsAreIndependentDeepCopiesAndUndoable()
    {
        var config = Config();
        var dialogs = new FakeDialogs();
        dialogs.TemplateNames["新增主项"] = "TopCopy";
        dialogs.TemplateNames["新增子项"] = "SubCopy";
        var vm = Create(config, dialogs, new MemoryEditorSettingsStore(true));

        vm.AddTopItemCommand.Execute(null);
        var topCopy = Assert.Single(config.TestItems, x => x.TopTestItem == "TopCopy");
        Assert.NotSame(config.TestItems[0].SubTestItems[0], topCopy.SubTestItems[0]);
        topCopy.SubTestItems[0].Parameters[0].SetVal.Value = "9";
        Assert.Equal("2", config.TestItems[0].SubTestItems[0].Parameters[0].SetVal.Value);
        vm.UndoCommand.Execute(null);
        Assert.Single(config.TestItems);

        vm.AddSubItemCommand.Execute(null);
        var subCopy = Assert.Single(config.TestItems[0].SubTestItems, x => x.Name == "SubCopy");
        Assert.NotSame(config.TestItems[0].SubTestItems[0].Limits[0], subCopy.Limits[0]);
        vm.UndoCommand.Execute(null);
        Assert.Single(config.TestItems[0].SubTestItems);
    }

    [Fact]
    public void CurrentSubItemTemplatesCanAddAndDeleteAllRowTypesWithUndo()
    {
        var config = Config();
        var dialogs = new FakeDialogs { ConfirmDeleteResult = true };
        dialogs.TemplateNames["新增 ParamCFG"] = "ParamCopy";
        dialogs.TemplateNames["新增 Limits"] = "LimitCopy";
        dialogs.PromptNames["新增 Enable 通道"] = new("ChannelCopy", true);
        var vm = Create(config, dialogs, new MemoryEditorSettingsStore(true));
        var sub = config.TestItems[0].SubTestItems[0];

        vm.AddParameterCommand.Execute(null);
        Assert.Equal(2, sub.Parameters.Count);
        Assert.Equal("ParamCopy", sub.Parameters[1].Name.Value);
        Assert.NotSame(sub.Parameters[0].SetVal, sub.Parameters[1].SetVal);
        vm.SelectedParameter = vm.ParameterRows[1];
        vm.DeleteParameterCommand.Execute(null);
        Assert.Single(sub.Parameters);
        vm.UndoCommand.Execute(null);
        Assert.Equal(2, sub.Parameters.Count);

        vm.AddLimitCommand.Execute(null);
        Assert.Equal(2, sub.Limits.Count);
        Assert.Equal("LimitCopy", sub.Limits[1].Name.Value);
        vm.SelectedLimit = vm.LimitRows[1];
        vm.DeleteLimitCommand.Execute(null);
        Assert.Single(sub.Limits);
        vm.UndoCommand.Execute(null);
        Assert.Equal(2, sub.Limits.Count);

        vm.AddEnableCommand.Execute(null);
        Assert.Equal(2, sub.Enable.Count);
        Assert.True(sub.Enable[1].IsEnabled);
        var channelRow = vm.EnableRows[1];
        vm.DeleteEnableCommand.Execute(channelRow);
        Assert.Single(sub.Enable);
        vm.UndoCommand.Execute(null);
        Assert.Equal(2, sub.Enable.Count);
    }

    [Fact]
    public void FullModeEditsEveryProtectedFieldAndUndoRestoresIt()
    {
        var config = Config();
        var vm = Create(config, new FakeDialogs(), new MemoryEditorSettingsStore(true));
        var sub = config.TestItems[0].SubTestItems[0];

        vm.EnableRows[0].ChannelName = "NewChannel";
        vm.ParameterRows[0].Name = "NewParam";
        vm.ParameterRows[0].Unit = "mV";
        vm.LimitRows[0].Name = "NewLimit";
        vm.LimitRows[0].Unit = "mV";

        Assert.Equal("NewChannel", sub.Enable[0].ChannelName);
        Assert.Equal("NewParam", sub.Parameters[0].Name.Value);
        Assert.Equal("V", sub.Parameters[0].Unit.Value);
        Assert.Equal("mV", vm.ParameterRows[0].Unit);
        Assert.Equal("NewLimit", sub.Limits[0].Name.Value);
        Assert.Equal("V", sub.Limits[0].Unit.Value);
        Assert.Equal("mV", vm.LimitRows[0].Unit);
        for (var index = 0; index < 5; index++) vm.UndoCommand.Execute(null);
        Assert.Equal("Channel", sub.Enable[0].ChannelName);
        Assert.Equal("Param", sub.Parameters[0].Name.Value);
        Assert.Equal("A", sub.Parameters[0].Unit.Value);
        Assert.Equal("Limit", sub.Limits[0].Name.Value);
        Assert.Equal("A", sub.Limits[0].Unit.Value);
    }

    [Fact]
    public void BaseJsonValuesAreDisplayedWithEngineeringUnitsAndSerializedInBaseUnits()
    {
        var config = Config();
        var sub = config.TestItems[0].SubTestItems[0];
        sub.Parameters[0].SetVal.Value = "0.001";
        sub.Parameters[0].Low.Value = "0.0005";
        sub.Parameters[0].High.Value = "0.002";
        sub.Parameters[0].Unit.Value = "A";
        sub.Limits[0].Low.Value = "1000";
        sub.Limits[0].High.Value = "2000";
        sub.Limits[0].Unit.Value = "Hz";
        var vm = Create(config, new FakeDialogs(), new MemoryEditorSettingsStore());

        Assert.Equal("mA", vm.ParameterRows[0].Unit);
        Assert.Equal("1", vm.ParameterRows[0].SetVal);
        Assert.Equal("0.5", vm.ParameterRows[0].Low);
        Assert.Equal("2", vm.ParameterRows[0].High);
        Assert.Equal("kHz", vm.LimitRows[0].Unit);
        Assert.Equal("1", vm.LimitRows[0].Low);
        Assert.Equal("2", vm.LimitRows[0].High);

        vm.ParameterRows[0].SetVal = "1.5";
        vm.LimitRows[0].High = "3";
        var json = new JsonConfigService(new ValidationService()).Serialize(config);
        Assert.Contains("\"SetVal\": \"0.0015\"", json);
        Assert.Contains("\"Unit\": \"A\"", json);
        Assert.Contains("\"High\": \"3000\"", json);
        Assert.Contains("\"Unit\": \"Hz\"", json);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("custom")]
    public void EmptyAndUnknownUnitsRemainUnconvertedAndEditable(string? originalUnit)
    {
        var config = Config();
        var parameter = config.TestItems[0].SubTestItems[0].Parameters[0];
        parameter.SetVal.Value = "0.001";
        parameter.Unit.Value = originalUnit;
        var vm = Create(config, new FakeDialogs(), new MemoryEditorSettingsStore());

        Assert.Equal(originalUnit, vm.ParameterRows[0].Unit);
        Assert.Equal("0.001", vm.ParameterRows[0].SetVal);
        vm.ParameterRows[0].Unit = "legacy-unit";
        vm.ParameterRows[0].SetVal = "2";
        Assert.Equal("legacy-unit", parameter.Unit.Value);
        Assert.Equal("2", parameter.SetVal.Value);
    }

    [Fact]
    public void RenameAndDeleteTopAndSubItemsAreConfirmedAndUndoable()
    {
        var config = Config();
        var dialogs = new FakeDialogs { ConfirmDeleteResult = true };
        dialogs.PromptNames["重命名主项"] = new("TopRenamed");
        dialogs.PromptNames["重命名子项"] = new("SubRenamed");
        var vm = Create(config, dialogs, new MemoryEditorSettingsStore(true));

        vm.RenameTopItemCommand.Execute(null);
        Assert.Equal("TopRenamed", config.TestItems[0].TopTestItem);
        vm.RenameSubItemCommand.Execute(null);
        Assert.Equal("SubRenamed", config.TestItems[0].SubTestItems[0].Name);
        vm.DeleteSubItemCommand.Execute(null);
        Assert.Empty(config.TestItems[0].SubTestItems);
        vm.UndoCommand.Execute(null);
        Assert.Single(config.TestItems[0].SubTestItems);
        vm.DeleteTopItemCommand.Execute(null);
        Assert.Empty(config.TestItems);
        vm.UndoCommand.Execute(null);
        Assert.Single(config.TestItems);
    }

    [Fact]
    public void DuplicateTemplateNameIsRejectedBeforeChangingDocument()
    {
        var config = Config();
        var dialogs = new FakeDialogs();
        dialogs.TemplateNames["新增 ParamCFG"] = " param ";
        var vm = Create(config, dialogs, new MemoryEditorSettingsStore(true));

        vm.AddParameterCommand.Execute(null);

        Assert.Single(config.TestItems[0].SubTestItems[0].Parameters);
        Assert.Contains(dialogs.Errors, x => x.Title == "名称重复");
        Assert.False(vm.IsDirty);
    }

    [Fact]
    public void CloneServiceDeepCopiesUnknownJsonFields()
    {
        var source = Config().TestItems[0];
        source.UnknownFields["Extra"] = JsonNode.Parse("{\"Nested\":[1,2]}");

        var clone = ModelCloneService.Clone(source);
        clone.UnknownFields["Extra"]!["Nested"]![0] = 99;

        Assert.Equal(1, source.UnknownFields["Extra"]!["Nested"]![0]!.GetValue<int>());
    }

    [Fact]
    public void FileSettingsStoreRoundTripsAndMalformedContentFallsBackToCustomerMode()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ipm-settings-{Guid.NewGuid():N}.json");
        try
        {
            var store = new EditorSettingsStore(path);
            Assert.False(store.LoadRememberFullEdit());
            store.SaveRememberFullEdit(true);
            Assert.True(new EditorSettingsStore(path).LoadRememberFullEdit());
            File.WriteAllText(path, "not-json");
            Assert.False(new EditorSettingsStore(path).LoadRememberFullEdit());
        }
        finally
        {
            try { File.Delete(path); } catch { }
        }
    }

    private static MainWindowViewModel Create(TestConfig config, FakeDialogs dialogs, IEditorSettingsStore settings)
    {
        var validation = new ValidationService();
        return new MainWindowViewModel("C:\\Temp\\SequenceParamCFG.json", config, new JsonConfigService(validation),
            validation, new FileService(), new UndoService(), dialogs, settings);
    }

    private static TestConfig Config()
    {
        var config = new TestConfig();
        var top = new TestItem { TopTestItem = "Top" };
        var sub = new SubTestItem { Name = "Sub" };
        sub.Enable.Add(new EnableItem { ChannelName = "Channel", IsEnabled = false });
        sub.Parameters.Add(new ParamCfgItem
        {
            Name = new FlexibleText("Param"), SetVal = new FlexibleText("2"), Low = new FlexibleText("1"),
            High = new FlexibleText("3"), Unit = new FlexibleText("A"), Comment = new FlexibleText("parameter")
        });
        sub.Limits.Add(new LimitItem
        {
            Name = new FlexibleText("Limit"), CompType = new FlexibleText("GELE"), Low = new FlexibleText("1"),
            High = new FlexibleText("3"), Unit = new FlexibleText("A"), Comment = new FlexibleText("limit")
        });
        top.SubTestItems.Add(sub); config.TestItems.Add(top);
        return config;
    }

    private sealed class FakeDialogs : IDialogService
    {
        public Dictionary<string, string> TemplateNames { get; } = [];
        public Dictionary<string, NameInputResult> PromptNames { get; } = [];
        public List<(string Title, string Message)> Errors { get; } = [];
        public EditModeChoice? EditModeChoice { get; set; }
        public bool ConfirmDeleteResult { get; set; }
        public void ShowError(string title, string message) => Errors.Add((title, message));
        public void ShowInfo(string title, string message) { }
        public string? PickJsonFile(string? initialDirectory = null) => null;
        public UnsavedChoice ConfirmUnsaved() => UnsavedChoice.Discard;
        public Task<PickedConfig?> PickConfigAsync(string? currentPath = null) => Task.FromResult<PickedConfig?>(null);
        public EditModeChoice? ConfigureEditMode(bool enableFullEdit, bool rememberNextStartup) => EditModeChoice;
        public TemplateNameResult? PickTemplateAndName(string title, string itemName, IReadOnlyList<TemplateOption> templates) =>
            TemplateNames.TryGetValue(title, out var name) && templates.Count > 0 ? new(templates[0].Value, name) : null;
        public NameInputResult? PromptName(string title, string label, string? initialValue = null,
            bool includeInitialState = false, bool initialEnabled = false) => PromptNames.GetValueOrDefault(title);
        public bool ConfirmDelete(string itemType, string name) => ConfirmDeleteResult;
    }
}
