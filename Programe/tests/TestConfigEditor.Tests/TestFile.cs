using System.Text;
namespace TestConfigEditor.Tests;
internal sealed class TestFile : IDisposable
{
    public TestFile(string content) { Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"config-{Guid.NewGuid():N}.json"); File.WriteAllText(Path, content, new UTF8Encoding(false)); }
    public string Path { get; }
    public void Dispose() { try { File.Delete(Path); } catch { } }
}
