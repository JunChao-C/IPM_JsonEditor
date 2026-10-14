using TestConfigEditor.Models;

namespace TestConfigEditor.Services;

public enum UnsavedChoice { Save, Discard, Cancel }
public sealed record PickedConfig(string Path, TestConfig? Config, bool IsAlreadyOpen = false);

public interface IDialogService
{
    void ShowError(string title, string message);
    void ShowInfo(string title, string message);
    string? PickJsonFile(string? initialDirectory = null);
    UnsavedChoice ConfirmUnsaved();
    Task<PickedConfig?> PickConfigAsync(string? currentPath = null);
}
