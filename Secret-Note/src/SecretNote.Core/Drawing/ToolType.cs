namespace SecretNote.Core.Drawing;

/// <summary>书写工具类型。</summary>
public enum ToolType
{
    /// <summary>钢笔（不透明，可压感变粗）。</summary>
    Pen = 0,
    /// <summary>铅笔（较细，无压感变粗，可倾斜）。</summary>
    Pencil = 1,
    /// <summary>荧光笔（半透明，粗，压在底层）。</summary>
    Highlighter = 2,
    /// <summary>橡皮擦。</summary>
    Eraser = 3,
    /// <summary>图形工具。</summary>
    Shape = 4,
    /// <summary>自由选择。</summary>
    LassoSelect = 5,
    /// <summary>移动/平移。</summary>
    Pan = 6,
}

/// <summary>图形工具的具体形状。</summary>
public enum ShapeType
{
    Line = 0,
    Rectangle = 1,
    Ellipse = 2,
    Arrow = 3,
}
