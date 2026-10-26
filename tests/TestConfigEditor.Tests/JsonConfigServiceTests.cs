using System.Text.Json.Nodes;
using TestConfigEditor.Services;

namespace TestConfigEditor.Tests;
public sealed class JsonConfigServiceTests
{
    private readonly ValidationService _validation = new();
    private JsonConfigService Service => new(_validation);
    private const string Valid = """
    {"TestItemCFG":[{"TopTestItem":"Top","SubTestItemCFG":[{"SubTestItem":"Sub","Enable":[{"Name":"CH1","Val":true}],"ParamCFG":[{"Name":"P","SetVal":"1.00","Low":"-2","High":"3.5","Unit":"V","Comment":"ok"}],"Limits":[{"Name":"L","CompType":"GELE","Low":"0","High":"5","Unit":null,"Comment":""}]}]}]}
    """;

    [Fact]
    public async Task LoadsValidStringNumericConfiguration()
    {
        using var file = new TestFile(Valid); var result = await Service.LoadAsync(file.Path);
        Assert.True(result.Success); Assert.Empty(result.Errors);
        Assert.Equal("1.00", result.Config!.TestItems[0].SubTestItems[0].Parameters[0].SetVal.Value);
        Assert.Equal("CH1", result.Config.TestItems[0].SubTestItems[0].Enable[0].ChannelName);
        Assert.True(result.Config.TestItems[0].SubTestItems[0].Enable[0].IsEnabled);
    }

    [Fact]
    public async Task LoadsAvailableNewSchemaConfigurationsFromConfiguredRoot()
    {
        if (!Directory.Exists(FileService.ProjectRoot)) return;
        var files = new FileService();
        foreach (var directory in files.GetProjectDirectories().Where(files.ConfigExists))
        {
            var path = files.ConfigPath(directory);
            if (!(await File.ReadAllTextAsync(path)).Contains("\"Val\"", StringComparison.Ordinal)) continue;
            var result = await Service.LoadAsync(path);
            Assert.True(result.Success, $"{path}: {string.Join(" | ", result.Errors.Select(x => x.Message))}");
        }
    }

    [Fact]
    public async Task EmptyTestItemsIsFatal()
    {
        using var file = new TestFile("{\"TestItemCFG\":[]}"); var result = await Service.LoadAsync(file.Path);
        Assert.False(result.Success); Assert.Contains(result.Errors, x => x.Message == "该文件没有测试项");
    }

    [Fact]
    public async Task EmptySubItemsParametersAndLimitsAreAllowed()
    {
        using var emptySub = new TestFile("{\"TestItemCFG\":[{\"TopTestItem\":\"A\",\"SubTestItemCFG\":[]}]}");
        Assert.True((await Service.LoadAsync(emptySub.Path)).Success);
        using var emptyRows = new TestFile("{\"TestItemCFG\":[{\"TopTestItem\":\"A\",\"SubTestItemCFG\":[{\"SubTestItem\":\"S\",\"Enable\":[{\"Name\":\"C\",\"Val\":true}],\"ParamCFG\":[],\"Limits\":[]}]}]}");
        Assert.True((await Service.LoadAsync(emptyRows.Path)).Success);
    }

    [Fact]
    public async Task SavesEnableUsingNameAndStringVal()
    {
        using var file = new TestFile(Valid); var result = await Service.LoadAsync(file.Path);
        var saved = JsonNode.Parse(Service.Serialize(result.Config!))!;
        var enable = saved["TestItemCFG"]![0]!["SubTestItemCFG"]![0]!["Enable"]![0]!.AsObject();
        Assert.Equal("CH1", enable["Name"]!.GetValue<string>());
        Assert.True(enable["Val"]!.GetValue<bool>());
        Assert.Equal(2, enable.Count);
    }

    [Theory]
    [InlineData("{\"CH1\":true}")]
    [InlineData("{\"Name\":\"CH1\",\"Val\":\"true\"}")]
    [InlineData("{\"Name\":\"CH1\",\"Val\":\"1\"}")]
    [InlineData("{\"Name\":\"CH1\",\"Val\":1}")]
    public async Task RejectsUnsupportedEnableShapes(string enable)
    {
        var text = Valid.Replace("{\"Name\":\"CH1\",\"Val\":true}", enable, StringComparison.Ordinal);
        using var file = new TestFile(text); var result = await Service.LoadAsync(file.Path);
        Assert.False(result.Success);
        Assert.Contains(result.Errors, x => x.Section == "Enable");
    }

    [Fact]
    public async Task EmptyEnableIsFatal()
    {
        using var file = new TestFile("{\"TestItemCFG\":[{\"TopTestItem\":\"A\",\"SubTestItemCFG\":[{\"SubTestItem\":\"S\",\"Enable\":[],\"ParamCFG\":[],\"Limits\":[]}]}]}");
        var result = await Service.LoadAsync(file.Path); Assert.False(result.Success); Assert.Contains(result.Errors, x => x.Field == "Enable");
    }

    [Fact]
    public async Task PreservesUnknownFieldsAfterKnownFields()
    {
        var text = Valid.Replace("{\"TestItemCFG\":", "{\"RootExtra\":7,\"TestItemCFG\":").Replace("\"TopTestItem\":\"Top\"", "\"TopExtra\":true,\"TopTestItem\":\"Top\"");
        using var file = new TestFile(text); var result = await Service.LoadAsync(file.Path); Assert.True(result.Success);
        var saved = Service.Serialize(result.Config!); var root = JsonNode.Parse(saved)!.AsObject();
        Assert.Equal(7, root["RootExtra"]!.GetValue<int>()); Assert.True(root["TestItemCFG"]![0]!["TopExtra"]!.GetValue<bool>());
        Assert.True(saved.IndexOf("TestItemCFG", StringComparison.Ordinal) < saved.IndexOf("RootExtra", StringComparison.Ordinal));
        Assert.True(saved.IndexOf("SubTestItemCFG", StringComparison.Ordinal) < saved.IndexOf("TopExtra", StringComparison.Ordinal));
    }

    [Fact]
    public async Task InvalidOptionalFieldTypeLoadsButBlocksValidation()
    {
        using var file = new TestFile(Valid.Replace("\"Unit\":\"V\"", "\"Unit\":12")); var result = await Service.LoadAsync(file.Path);
        Assert.True(result.Success); Assert.Contains(result.Errors, x => x.Field == "Unit");
    }

    [Fact]
    public async Task CommentNewlinesBecomeSpacesOnSave()
    {
        using var file = new TestFile(Valid); var result = await Service.LoadAsync(file.Path);
        result.Config!.TestItems[0].SubTestItems[0].Parameters[0].Comment.Value = " a\r\n b ";
        Assert.Contains("\"Comment\": \" a  b \"", Service.Serialize(result.Config));
    }
}
