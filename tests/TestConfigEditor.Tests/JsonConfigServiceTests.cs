using System.Text.Json.Nodes;
using TestConfigEditor.Services;

namespace TestConfigEditor.Tests;
public sealed class JsonConfigServiceTests
{
    private readonly ValidationService _validation = new();
    private JsonConfigService Service => new(_validation);
    private const string Valid = """
    {"TestItemCFG":[{"TopTestItem":"Top","SubTestItemCFG":[{"SubTestItem":"Sub","Enable":[{"CH1":true}],"ParamCFG":[{"Name":"P","SetVal":"1.00","Low":"-2","High":"3.5","Unit":"V","Comment":"ok"}],"Limits":[{"Name":"L","CompType":"GELE","Low":"0","High":"5","Unit":null,"Comment":""}]}]}]}
    """;

    [Fact]
    public async Task LoadsValidStringNumericConfiguration()
    {
        using var file = new TestFile(Valid); var result = await Service.LoadAsync(file.Path);
        Assert.True(result.Success); Assert.Empty(result.Errors);
        Assert.Equal("1.00", result.Config!.TestItems[0].SubTestItems[0].Parameters[0].SetVal.Value);
    }

    [Fact]
    public async Task LoadsProvidedDebugConfiguration()
    {
        var root = AppContext.BaseDirectory;
        string? path = null;
        while (path is null)
        {
            path = new[]
            {
                System.IO.Path.Combine(root, "Userfile_In", "SequenceParamCFG.json"),
                System.IO.Path.Combine(root, "SequenceParamCFG.json")
            }.FirstOrDefault(File.Exists);
            if (path is null) root = Directory.GetParent(root)?.FullName ?? throw new DirectoryNotFoundException();
        }
        var result = await Service.LoadAsync(path);
        Assert.True(result.Success); Assert.Equal(3, result.Config!.TestItems.Count);
    }

    [Fact]
    public async Task LoadsAvailableConfigurationsFromConfiguredRoot()
    {
        if (!Directory.Exists(FileService.ProjectRoot)) return;
        var files = new FileService();
        foreach (var directory in files.GetProjectDirectories().Where(files.ConfigExists))
        {
            var path = files.ConfigPath(directory);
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
        using var emptyRows = new TestFile("{\"TestItemCFG\":[{\"TopTestItem\":\"A\",\"SubTestItemCFG\":[{\"SubTestItem\":\"S\",\"Enable\":[{\"C\":true}],\"ParamCFG\":[],\"Limits\":[]}]}]}");
        Assert.True((await Service.LoadAsync(emptyRows.Path)).Success);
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
