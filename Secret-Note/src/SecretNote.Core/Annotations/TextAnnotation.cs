namespace SecretNote.Core.Annotations;

/// <summary>文本批注（在文档上插入文字）。</summary>
public sealed class TextAnnotation : Annotation
{
    public TextAnnotation() => Kind = AnnotationKind.Text;

    public string Text { get; set; } = string.Empty;
    public double X { get; set; }
    public double Y { get; set; }
    public double FontSize { get; set; } = 12.0;
    public uint ColorArgb { get; set; } = 0xFF242B34;

    public override (double MinX, double MinY, double MaxX, double MaxY) GetBounds()
        => (X, Y, X, Y); // 精确包围盒由渲染层按文本度量计算，此处仅登记锚点。
}
