using System.Text.Json;

namespace TestConfigEditor.Services;

public interface IEditorSettingsStore
{
    bool LoadRememberFullEdit();
    void SaveRememberFullEdit(bool value);
}

public sealed class EditorSettingsStore : IEditorSettingsStore
{
    private readonly string _path;

    public EditorSettingsStore(string? path = null)
    {
        _path = path ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "IPM", "TestConfigEditor", "settings.json");
    }

    public bool LoadRememberFullEdit()
    {
        try
        {
            if (!File.Exists(_path)) return false;
            var settings = JsonSerializer.Deserialize<EditorSettings>(File.ReadAllText(_path));
            return settings?.RememberFullEdit == true;
        }
        catch
        {
            return false;
        }
    }

    public void SaveRememberFullEdit(bool value)
    {
        var directory = Path.GetDirectoryName(_path)!;
        Directory.CreateDirectory(directory);
        var json = JsonSerializer.Serialize(new EditorSettings { RememberFullEdit = value }, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_path, json);
    }

    private sealed class EditorSettings
    {
        public bool RememberFullEdit { get; set; }
    }
}

public sealed class MemoryEditorSettingsStore(bool rememberFullEdit = false) : IEditorSettingsStore
{
    public bool RememberFullEdit { get; private set; } = rememberFullEdit;
    public bool LoadRememberFullEdit() => RememberFullEdit;
    public void SaveRememberFullEdit(bool value) => RememberFullEdit = value;
}
