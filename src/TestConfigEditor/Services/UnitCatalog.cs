using System.Globalization;
using System.Text.RegularExpressions;

namespace TestConfigEditor.Services;

public static class UnitCatalog
{
    private sealed record BaseUnit(string DisplayName, string JsonName);
    private readonly record struct Prefix(string Symbol, decimal Factor);
    public readonly record struct PrefixOption(string DisplayName, string Symbol);
    public readonly record struct DisplayUnit(string DisplayName, string JsonName, decimal Factor,
        string PrefixSymbol, string BaseDisplayName);

    private static readonly BaseUnit[] BaseUnits =
    [
        new("A", "A"), new("V", "V"), new("W", "W"), new("\u03A9", "Ohm"),
        new("H", "H"), new("F", "F"), new("Hz", "Hz")
    ];

    private static readonly Prefix[] Prefixes =
    [
        new("p", 0.000000000001m), new("n", 0.000000001m), new("\u00B5", 0.000001m),
        new("m", 0.001m), new(string.Empty, 1m), new("k", 1000m),
        new("M", 1000000m), new("G", 1000000000m)
    ];

    private static readonly Regex DecimalTextRegex = new(@"^-?\d+(?:\.\d+)?$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static IReadOnlyList<PrefixOption> PrefixOptions { get; } =
    [
        new("p", "p"), new("n", "n"), new("\u00B5", "\u00B5"), new("m", "m"),
        new("—", string.Empty), new("k", "k"), new("M", "M"), new("G", "G")
    ];

    public static IReadOnlyList<string> BaseOptions { get; } =
        BaseUnits.Select(unit => unit.DisplayName).ToArray();

    public static bool IsJsonBaseUnit(string? value) =>
        BaseUnits.Any(unit => string.Equals(unit.JsonName, value, StringComparison.Ordinal));

    public static string? SelectDisplayUnit(string? jsonUnit, string? referenceValue)
    {
        var unit = BaseUnits.FirstOrDefault(candidate =>
            string.Equals(candidate.JsonName, jsonUnit, StringComparison.Ordinal));
        if (unit is null) return jsonUnit;
        var prefix = SelectPrefix(referenceValue);
        return prefix.Symbol + unit.DisplayName;
    }

    public static bool TryGetDisplayUnit(string? value, out DisplayUnit unit)
    {
        var normalized = NormalizeMicroPrefix(value);
        foreach (var baseUnit in BaseUnits)
        foreach (var prefix in Prefixes)
        {
            var displayName = prefix.Symbol + baseUnit.DisplayName;
            if (!string.Equals(displayName, normalized, StringComparison.Ordinal)) continue;
            unit = new(displayName, baseUnit.JsonName, prefix.Factor, prefix.Symbol, baseUnit.DisplayName);
            return true;
        }
        unit = default;
        return false;
    }

    public static bool TryComposeDisplayUnit(string? prefixSymbol, string? baseValue, out DisplayUnit unit)
    {
        var normalizedPrefix = NormalizeMicroPrefix(prefixSymbol) ?? string.Empty;
        var baseUnit = BaseUnits.FirstOrDefault(candidate =>
            string.Equals(candidate.DisplayName, baseValue, StringComparison.Ordinal) ||
            string.Equals(candidate.JsonName, baseValue, StringComparison.Ordinal));
        if (baseUnit is null || !Prefixes.Any(prefix => prefix.Symbol == normalizedPrefix))
        {
            unit = default;
            return false;
        }
        return TryGetDisplayUnit(normalizedPrefix + baseUnit.DisplayName, out unit);
    }

    public static string? ToDisplayValue(string? baseValue, string? displayUnit, bool conversionEnabled)
    {
        if (!conversionEnabled || !TryGetDisplayUnit(displayUnit, out var unit) ||
            !TryParseNumber(baseValue, out var number)) return baseValue;
        try { return Format(number / unit.Factor); }
        catch (OverflowException) { return baseValue; }
    }

    public static string? ToBaseValue(string? displayValue, string? displayUnit, bool conversionEnabled)
    {
        if (!conversionEnabled || !TryGetDisplayUnit(displayUnit, out var unit) ||
            !TryParseNumber(displayValue, out var number)) return displayValue;
        try { return Format(number * unit.Factor); }
        catch (OverflowException) { return displayValue; }
    }

    private static Prefix SelectPrefix(string? referenceValue)
    {
        if (!TryParseNumber(referenceValue, out var number) || number == 0) return Prefixes[4];
        var absolute = number == decimal.MinValue ? decimal.MaxValue : Math.Abs(number);
        foreach (var prefix in Prefixes)
        {
            var displayed = absolute / prefix.Factor;
            if (displayed >= 1m && displayed < 1000m) return prefix;
        }
        return absolute < Prefixes[0].Factor ? Prefixes[0] : Prefixes[^1];
    }

    private static bool TryParseNumber(string? value, out decimal number)
    {
        number = default;
        return !string.IsNullOrEmpty(value) && DecimalTextRegex.IsMatch(value) &&
            decimal.TryParse(value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out number);
    }

    private static string Format(decimal value) =>
        value.ToString("0.############################", CultureInfo.InvariantCulture);

    private static string? NormalizeMicroPrefix(string? value)
    {
        if (string.IsNullOrEmpty(value)) return value;
        if (value[0] is 'u' or '\u03BC') return "\u00B5" + value[1..];
        return value;
    }
}
