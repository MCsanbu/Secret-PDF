namespace SecretNote.Core.Commands;

/// <summary>可撤销命令。实现应持有足够上下文以还原状态，避免靠复制整个画布。</summary>
public interface IUndoableCommand
{
    string Description { get; }
    void Execute();
    void Undo();
}
