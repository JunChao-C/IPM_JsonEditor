using TestConfigEditor.Models;

namespace TestConfigEditor.Services;

public sealed class FileService
{
    public const string ConfigFileName = "SequenceParamCFG.json";
    public const string ProjectRoot = @"D:\PrjFolder\Prj_Config";

    public string NormalizePath(string path) => Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    public string ConfigPath(string directory) => Path.Combine(directory, ConfigFileName);
    public bool ConfigExists(string directory) => File.Exists(ConfigPath(directory));

    public IReadOnlyList<string> GetProjectDirectories()
    {
        return GetConfigurationDirectories(ProjectRoot);
    }

    public IReadOnlyList<string> GetProjectRoots(string root = ProjectRoot)
    {
        if (!Directory.Exists(root)) return [];
        return Directory.EnumerateDirectories(root)
            .OrderBy(Path.GetFileName, NaturalStringComparer.Instance).ToArray();
    }

    public IReadOnlyList<string> GetChildDirectories(string projectDirectory)
    {
        if (!Directory.Exists(projectDirectory)) return [];
        return Directory.EnumerateDirectories(projectDirectory)
            .Where(x => !string.Equals(Path.GetFileName(x), "FamilyCFG", StringComparison.OrdinalIgnoreCase))
            .OrderBy(Path.GetFileName, NaturalStringComparer.Instance).ToArray();
    }

    public IReadOnlyList<string> GetConfigurationDirectories(string root)
    {
        if (!Directory.Exists(root)) return [];
        return GetProjectRoots(root).SelectMany(GetChildDirectories).ToArray();
    }

    public async Task SafeSaveAsync(string path, TestConfig config, JsonConfigService json, CancellationToken cancellationToken = default)
    {
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath) ?? throw new IOException("配置路径没有有效目录");
        var temporary = Path.Combine(directory, $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
                await json.WriteToStreamAsync(config, stream, cancellationToken);
            if (File.Exists(fullPath)) File.Replace(temporary, fullPath, null, true);
            else File.Move(temporary, fullPath);
        }
        finally
        {
            try { if (File.Exists(temporary)) File.Delete(temporary); } catch { }
        }
    }
}

public sealed class NaturalStringComparer : IComparer<string?>
{
    public static NaturalStringComparer Instance { get; } = new();
    public int Compare(string? x, string? y) => StrCmpLogicalW(x ?? string.Empty, y ?? string.Empty);
    [System.Runtime.InteropServices.DllImport("shlwapi.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int StrCmpLogicalW(string x, string y);
}
