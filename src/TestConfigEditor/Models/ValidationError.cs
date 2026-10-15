namespace TestConfigEditor.Models;

public sealed record ValidationError(
    string Message,
    int TopIndex = -1,
    int SubIndex = -1,
    string? Section = null,
    int RowIndex = -1,
    string? Field = null)
{
    public string Location => TopIndex < 0 ? "配置" : SubIndex < 0 ? $"测试项 {TopIndex + 1}" : $"测试项 {TopIndex + 1} / 子项 {SubIndex + 1}";
}

public sealed record LoadResult(TestConfig? Config, IReadOnlyList<ValidationError> Errors, bool IsFatal)
{
    public bool Success => Config is not null && !IsFatal;
}
