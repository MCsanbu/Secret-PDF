namespace SecretNote.Core.Drawing;

/// <summary>单个笔迹采样点（页面坐标，原点为页面左上角，单位 pt）。</summary>
public readonly record struct StrokePoint(
    double X,
    double Y,
    double Pressure,
    double TiltX,
    double TiltY,
    long TimestampMs)
{
    /// <summary>无压感输入时使用的默认压力。</summary>
    public const double DefaultPressure = 0.5;

    public static StrokePoint Create(double x, double y, double pressure = DefaultPressure, double tiltX = 0, double tiltY = 0)
        => new(x, y, NormalizePressure(pressure), tiltX, tiltY, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());

    private static double NormalizePressure(double p)
        => double.IsFinite(p) ? Math.Clamp(p, 0.0, 1.0) : DefaultPressure;
}
