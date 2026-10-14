using TestConfigEditor.Services;

namespace TestConfigEditor.Tests;

public sealed class FileServiceTests
{
    [Fact]
    public void EnumeratesSecondLevelDirectoriesAndExcludesFamilyCfg()
    {
        var root = Path.Combine(Path.GetTempPath(), $"projects-{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "Project10", "Sub2"));
            Directory.CreateDirectory(Path.Combine(root, "Project2", "Sub10"));
            Directory.CreateDirectory(Path.Combine(root, "Project2", "Sub2"));
            Directory.CreateDirectory(Path.Combine(root, "Project2", "FamilyCFG"));
            Directory.CreateDirectory(Path.Combine(root, "Project10", "familycfg"));

            var relative = new FileService().GetConfigurationDirectories(root)
                .Select(x => Path.GetRelativePath(root, x)).ToArray();

            Assert.Equal([Path.Combine("Project2", "Sub2"), Path.Combine("Project2", "Sub10"), Path.Combine("Project10", "Sub2")], relative);
            Assert.DoesNotContain(relative, x => x.Contains("FamilyCFG", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
}
