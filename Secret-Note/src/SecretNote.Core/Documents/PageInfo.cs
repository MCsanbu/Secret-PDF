namespace SecretNote.Core.Documents;

/// <summary>页面几何信息。尺寸单位为 PDF 点（1/72 英寸）。</summary>
public readonly record struct PageInfo(int Index, double Width, double Height)
{
    public double AspectRatio => Height <= 0 ? 1.0 : Width / Height;
}
