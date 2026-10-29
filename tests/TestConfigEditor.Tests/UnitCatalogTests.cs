using TestConfigEditor.Services;

namespace TestConfigEditor.Tests;

public sealed class UnitCatalogTests
{
    [Theory]
    [InlineData("A", "0.001", "mA")]
    [InlineData("V", "0.000001", "\u00B5V")]
    [InlineData("W", "1000", "kW")]
    [InlineData("Ohm", "0.001", "m\u03A9")]
    [InlineData("H", "1000000", "MH")]
    [InlineData("F", "0.000000001", "nF")]
    [InlineData("Hz", "1000000000", "GHz")]
    [InlineData("A", "0", "A")]
    public void SelectsEngineeringPrefixForEverySupportedBaseUnit(string jsonUnit, string value, string expected) =>
        Assert.Equal(expected, UnitCatalog.SelectDisplayUnit(jsonUnit, value));

    [Fact]
    public void ConvertsDisplayValuesToAndFromJsonBaseValues()
    {
        Assert.Equal("1", UnitCatalog.ToDisplayValue("0.001", "mA", true));
        Assert.Equal("0.001", UnitCatalog.ToBaseValue("1", "mA", true));
        Assert.Equal("2.5", UnitCatalog.ToDisplayValue("0.0000025", "\u00B5F", true));
        Assert.Equal("2500000", UnitCatalog.ToDisplayValue("2.5", "\u00B5F", true));
    }

    [Fact]
    public void UsesOhmForJsonAndAcceptsCommonMicroAliases()
    {
        Assert.True(UnitCatalog.TryGetDisplayUnit("m\u03A9", out var resistance));
        Assert.Equal("Ohm", resistance.JsonName);
        Assert.True(UnitCatalog.TryGetDisplayUnit("uA", out var asciiMicro));
        Assert.Equal("\u00B5A", asciiMicro.DisplayName);
        Assert.True(UnitCatalog.TryGetDisplayUnit("\u03BCHz", out var greekMicro));
        Assert.Equal("\u00B5Hz", greekMicro.DisplayName);
    }

    [Fact]
    public void OffersSeparatePrefixAndBaseUnitSelectors()
    {
        Assert.Equal(8, UnitCatalog.PrefixOptions.Count);
        Assert.Equal(7, UnitCatalog.BaseOptions.Count);
        Assert.Contains(UnitCatalog.PrefixOptions, option => option.Symbol == "m" && option.DisplayName == "m");
        Assert.Contains(UnitCatalog.PrefixOptions, option => option.Symbol == string.Empty && option.DisplayName == "—");
        Assert.Contains("\u03A9", UnitCatalog.BaseOptions);
        Assert.Contains("Hz", UnitCatalog.BaseOptions);
        Assert.True(UnitCatalog.TryComposeDisplayUnit("m", "A", out var milliamp));
        Assert.Equal("mA", milliamp.DisplayName);
        Assert.True(UnitCatalog.TryComposeDisplayUnit("\u00B5", "Ohm", out var microOhm));
        Assert.Equal("\u00B5\u03A9", microOhm.DisplayName);
    }

    [Fact]
    public void KeepsEmptyAndUnknownUnitsUnconverted()
    {
        Assert.Null(UnitCatalog.SelectDisplayUnit(null, "0.001"));
        Assert.Equal("custom", UnitCatalog.SelectDisplayUnit("custom", "0.001"));
        Assert.Equal("0.001", UnitCatalog.ToDisplayValue("0.001", "custom", false));
        Assert.False(UnitCatalog.TryComposeDisplayUnit("m", "custom", out _));
    }
}
