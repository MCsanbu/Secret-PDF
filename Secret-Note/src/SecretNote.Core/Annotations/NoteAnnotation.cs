namespace SecretNote.Core.Annotations;

/// <summary>便签批注（在文档空白处双击创建，可关联 .tnote 临时笔记）。</summary>
public sealed class NoteAnnotation : Annotation
{
    public NoteAnnotation() => Kind = AnnotationKind.Note;

    public double X { get; set; }
    public double Y { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? TNoteId { get; set; }

    public override (double MinX, double MinY, double MaxX, double MaxY) GetBounds()
        => (X, Y, X, Y);
}
