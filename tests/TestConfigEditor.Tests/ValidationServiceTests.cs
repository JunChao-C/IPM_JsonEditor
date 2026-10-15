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

    [Fact]
    public void RejectsDuplicateParamAndLimitNamesWithinCurrentSubItem()
    {
        var config = ConfigWithParam("2", "1", "3");
        var sub = config.TestItems[0].SubTestItems[0];
        sub.Parameters.Add(new ParamCfgItem
        {
            Name = new FlexibleText(" param "), SetVal = new FlexibleText("2"), Low = new FlexibleText("1"),
            High = new FlexibleText("3"), Unit = new FlexibleText("V"), Comment = new FlexibleText(null)
        });
        sub.Limits.Add(new LimitItem
        {
            Name = new FlexibleText("Limit"), CompType = new FlexibleText("GELE"), Low = new FlexibleText("1"),
            High = new FlexibleText("3"), Unit = new FlexibleText("V"), Comment = new FlexibleText(null)
        });
        sub.Limits.Add(ModelCloneService.Clone(sub.Limits[0]));

        var errors = _service.Validate(config);

        Assert.Contains(errors, x => x.Section == "ParamCFG" && x.Field == "Name" && x.Message.Contains("重复"));
        Assert.Contains(errors, x => x.Section == "Limits" && x.Field == "Name" && x.Message.Contains("重复"));
    }

    [Theory]
    [InlineData("1.5", "1.5", "1.5")]
    [InlineData("2", "1", "3")]
    [InlineData("-2", "-3", "-1")]
    public void AcceptsParamSetValInsideInclusiveRange(string setVal, string low, string high)
    {
        var errors = _service.Validate(ConfigWithParam(setVal, low, high));

        Assert.DoesNotContain(errors, x => x.Section == "ParamCFG");
    }

    [Theory]
    [InlineData("2.5", "1.5", "1.5")]
    [InlineData("0", "1", "2")]
    public void RejectsParamSetValOutsideRange(string setVal, string low, string high)
    {
        var errors = _service.Validate(ConfigWithParam(setVal, low, high));

        Assert.Contains(errors, x => x.Field == "SetVal" && x.Message.Contains("Low ≤ SetVal ≤ High"));
    }

    [Fact]
    public void RejectsParamHighBelowLow()
    {
        var errors = _service.Validate(ConfigWithParam("2", "3", "1"));

        Assert.Contains(errors, x => x.Field == "High" && x.Message == "High 不能小于 Low");
    }

    private static TestConfig ConfigWithParam(string setVal, string low, string high)
    {
        var config = new TestConfig();
        var top = new TestItem { TopTestItem = "Top" };
        var sub = MinimalSub("Sub");
        sub.Parameters.Add(new ParamCfgItem
        {
            Name = new FlexibleText("Param"), SetVal = new FlexibleText(setVal),
            Low = new FlexibleText(low), High = new FlexibleText(high),
            Unit = new FlexibleText("V"), Comment = new FlexibleText(string.Empty)
        });
        top.SubTestItems.Add(sub);
        config.TestItems.Add(top);
        return config;
    }

    private static SubTestItem MinimalSub(string name)
    {
        var item = new SubTestItem { Name = name }; item.Enable.Add(new EnableItem { ChannelName = "Channel" }); return item;
    }
}
