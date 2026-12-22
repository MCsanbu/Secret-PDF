using SecretNote.Core.Annotations;

namespace SecretNote.Core.Commands;

/// <summary>添加批注命令。</summary>
public sealed class AddAnnotationCommand : IUndoableCommand
{
    private readonly AnnotationLayer _layer;
    private readonly Annotation _annotation;

    public string Description => "添加批注";

    public AddAnnotationCommand(AnnotationLayer layer, Annotation annotation)
    {
        _layer = layer;
        _annotation = annotation;
    }

    public void Execute() => _layer.Add(_annotation);
    public void Undo() => _layer.Remove(_annotation.Id);
}

/// <summary>删除批注命令（保留对象引用，撤销时可恢复）。</summary>
public sealed class RemoveAnnotationCommand : IUndoableCommand
{
    private readonly AnnotationLayer _layer;
    private readonly Annotation _annotation;
    private bool _removed;

    public string Description => "删除批注";

    public RemoveAnnotationCommand(AnnotationLayer layer, Annotation annotation)
    {
        _layer = layer;
        _annotation = annotation;
    }

    public void Execute()
    {
        _removed = _layer.Remove(_annotation.Id);
    }

    public void Undo()
    {
        if (_removed && _layer.Find(_annotation.Id) is null)
            _layer.Add(_annotation);
    }
}
