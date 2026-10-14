namespace TestConfigEditor.Services;

public interface IUndoableAction { void Execute(); void Undo(); }

public sealed class DelegateUndoAction(Action execute, Action undo) : IUndoableAction
{
    public void Execute() => execute();
    public void Undo() => undo();
}

public sealed class UndoService
{
    private readonly Stack<IUndoableAction> _history = new();
    public bool CanUndo => _history.Count > 0;
    public int Count => _history.Count;
    public event EventHandler? StateChanged;

    public void Execute(IUndoableAction action)
    {
        action.Execute(); _history.Push(action); StateChanged?.Invoke(this, EventArgs.Empty);
    }
    public bool Undo()
    {
        if (!_history.TryPop(out var action)) return false;
        action.Undo(); StateChanged?.Invoke(this, EventArgs.Empty); return true;
    }
    public void Clear() { _history.Clear(); StateChanged?.Invoke(this, EventArgs.Empty); }
}
