namespace SecretNote.Core.Commands;

/// <summary>
/// 命令式撤销/重做管理器。以命令记录（而非整幅快照）实现，容量可配置，默认至少 100 步。
/// 不同文档各自持有独立实例，历史互不影响。
/// </summary>
public sealed class UndoRedoManager
{
    private readonly LinkedList<IUndoableCommand> _undo = new();
    private readonly Stack<IUndoableCommand> _redo = new();

    public int Capacity { get; }
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public int UndoCount => _undo.Count;
    public int RedoCount => _redo.Count;

    public UndoRedoManager(int capacity = 100)
    {
        Capacity = Math.Max(1, capacity);
    }

    /// <summary>执行一条命令并记录到撤销栈。</summary>
    public void Execute(IUndoableCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        command.Execute();
        _redo.Clear();
        _undo.AddLast(command);
        while (_undo.Count > Capacity) _undo.RemoveFirst();
    }

    public bool Undo()
    {
        if (_undo.Last is not { } node) return false;
        _undo.RemoveLast();
        node.Value.Undo();
        _redo.Push(node.Value);
        return true;
    }

    public bool Redo()
    {
        if (!_redo.TryPop(out var cmd)) return false;
        cmd.Execute();
        _undo.AddLast(cmd);
        while (_undo.Count > Capacity) _undo.RemoveFirst();
        return true;
    }

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
    }
}
