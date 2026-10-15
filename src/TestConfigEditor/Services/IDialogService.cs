using TestConfigEditor.Models;

namespace TestConfigEditor.Services;

public enum UnsavedChoice { Save, Discard, Cancel }
public sealed record PickedConfig(string Path, TestConfig? Config, bool IsAlreadyOpen = false);
public sealed record EditModeChoice(bool EnableFullEdit, bool RememberNextStartup);
public sealed record TemplateOption(string DisplayName, object Value);
public sealed record TemplateNameResult(object Template, string Name);
public sealed record NameInputResult(string Name, bool InitialEnabled = false);

public interface IDialogService
{
    void ShowError(string title, string message);
    void ShowInfo(string title, string message);
    string? PickJsonFile(string? initialDirectory = null);
    UnsavedChoice ConfirmUnsaved();
    Task<PickedConfig?> PickConfigAsync(string? currentPath = null);
    EditModeChoice? ConfigureEditMode(bool enableFullEdit, bool rememberNextStartup) => null;
    TemplateNameResult? PickTemplateAndName(string title, string itemName, IReadOnlyList<TemplateOption> templates) => null;
    NameInputResult? PromptName(string title, string label, string? initialValue = null, bool includeInitialState = false, bool initialEnabled = false) => null;
    bool ConfirmDelete(string itemType, string name) => false;
}
