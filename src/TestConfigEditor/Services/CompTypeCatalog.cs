namespace TestConfigEditor.Services;

public sealed record CompTypeOption(string Code, string DisplayName);

public static class CompTypeCatalog
{
    public static IReadOnlyList<CompTypeOption> Options { get; } =
    [
        new("EQ", "等于"), new("NE", "不等于"), new("GT", "大于"), new("LT", "小于"),
        new("GE", "大于等于"), new("LE", "小于等于"), new("GTLT", "大于 / 小于"),
        new("GTLE", "大于 / 小于等于"), new("GELT", "大于等于 / 小于"),
        new("GELE", "大于等于 / 小于等于"), new("LTGT", "小于 / 大于"),
        new("LTGE", "小于 / 大于等于"), new("LEGT", "小于等于 / 大于"),
        new("LEGE", "小于等于 / 大于等于")
    ];

    public static bool IsValid(string? code) => Options.Any(x => string.Equals(x.Code, code, StringComparison.Ordinal));
}
