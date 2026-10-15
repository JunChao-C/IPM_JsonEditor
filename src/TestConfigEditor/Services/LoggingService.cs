namespace TestConfigEditor.Services;

public sealed class LoggingService
{
    private readonly string _path = Path.Combine(AppContext.BaseDirectory, "logs", $"{DateTime.Now:yyyyMMdd}.log");
    public bool IsAvailable { get; private set; } = true;
    public string? InitializationWarning { get; private set; }

    public void Initialize()
    {
        try { Directory.CreateDirectory(Path.GetDirectoryName(_path)!); File.AppendAllText(_path, $"{DateTime.Now:O} 应用启动{Environment.NewLine}"); }
        catch (Exception ex) { IsAvailable = false; InitializationWarning = $"日志不可用：{ex.Message}"; }
    }
    public void Error(string message)
    {
        if (!IsAvailable) return;
        try { File.AppendAllText(_path, $"{DateTime.Now:O} ERROR {message}{Environment.NewLine}"); } catch { IsAvailable = false; }
    }
}
