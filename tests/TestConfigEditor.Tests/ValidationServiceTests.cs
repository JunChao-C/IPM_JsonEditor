using TestConfigEditor.Models;
using TestConfigEditor.Services;
namespace TestConfigEditor.Tests;
public sealed class ValidationServiceTests
{
    private readonly ValidationService _service = new();
    [Theory]
    [InlineData("12")][InlineData("12.5")][InlineData("-5")][InlineData("0.000")]
    public void AcceptsPlainDecimalStrings(string value) => Assert.Null(_service.ValidateNumeric(new FlexibleText(value)));
    [Theory]
    [InlineData("")][InlineData(" ")][InlineData("1e-3")][InlineData("2.5E+6")][InlineData("abc")][InlineData(" 1")]
    public void RejectsInvalidNumericStrings(string value) => Assert.NotNull(_service.ValidateNumeric(new FlexibleText(value)));
    [Fact]
    public void RejectsJsonNonStringNumericValue() => Assert.NotNull(_service.ValidateNumeric(new FlexibleText("12.5", false)));
    [Theory]
    [InlineData("EQ")][InlineData("NE")][InlineData("GT")][InlineData("LT")][InlineData("GE")][InlineData("LE")]
    [InlineData("GTLT")][InlineData("GTLE")][InlineData("GELT")][InlineData("GELE")][InlineData("LTGT")][InlineData("LTGE")][InlineData("LEGT")][InlineData("LEGE")]
    public void AcceptsEveryCompType(string code) => Assert.True(CompTypeCatalog.IsValid(code));

    [Fact]
    public void RejectsTrimmedCaseInsensitiveDuplicateNames()
    {
        var config = new TestConfig(); config.TestItems.Add(new TestItem { TopTestItem = "TestA" }); config.TestItems.Add(new TestItem { TopTestItem = " testa " });
        Assert.Contains(_service.Validate(config), x => x.Message.Contains("重复"));
    }

    [Fact]
    public void RejectsDuplicateSubAndEnableNames()
    {
        var config = new TestConfig(); var top = new TestItem { TopTestItem = "Top" }; config.TestItems.Add(top);
        var first = MinimalSub("Sub"); first.Enable.Add(new EnableItem { ChannelName = " c " }); top.SubTestItems.Add(first);
        var second = MinimalSub(" sub "); top.SubTestItems.Add(second);
        Assert.Contains(_service.Validate(config), x => x.Field == "SubTestItem" && x.Message.Contains("重复"));
        first.Enable.Add(new EnableItem { ChannelName = "C" }); Assert.Contains(_service.Validate(config), x => x.Field == "ChannelName" && x.Message.Contains("重复"));
    }

    private static SubTestItem MinimalSub(string name)
    {
        var item = new SubTestItem { Name = name }; item.Enable.Add(new EnableItem { ChannelName = "Channel" }); return item;
    }
}
