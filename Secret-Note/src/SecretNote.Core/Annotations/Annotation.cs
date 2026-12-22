using System.Text.Json.Serialization;
using SecretNote.Core.Drawing;

namespace SecretNote.Core.Annotations;

/// <summary>批注类型（用于多态序列化判别）。</summary>
public enum AnnotationKind
{
    Stroke = 0,
    Shape = 1,
    Text = 2,
    Note = 3,
}

/// <summary>
/// 批注基类。所有批注均相对页面坐标存储，与屏幕缩放/平移无关。
/// 使用 System.Text.Json 多态序列化，版本化字段见 <see cref="AnnotationDocument"/>。
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(StrokeAnnotation), "stroke")]
[JsonDerivedType(typeof(ShapeAnnotation), "shape")]
[JsonDerivedType(typeof(TextAnnotation), "text")]
[JsonDerivedType(typeof(NoteAnnotation), "note")]
public abstract class Annotation
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public int PageIndex { get; set; }

    /// <summary>批注类型（由派生类构造函数设定；不参与序列化，避免与多态判别字段冲突）。</summary>
    [JsonIgnore]
    public AnnotationKind Kind { get; protected set; }

    /// <summary>批注包围盒（页面坐标），用于空间索引。</summary>
    public abstract (double MinX, double MinY, double MaxX, double MaxY) GetBounds();
}
