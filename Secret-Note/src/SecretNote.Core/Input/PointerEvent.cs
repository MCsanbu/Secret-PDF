namespace SecretNote.Core.Input;

/// <summary>输入来源类型。必须区分手指、鼠标与触控笔。</summary>
public enum PointerKind
{
    Mouse = 0,
    Touch = 1,
    Pen = 2,
}

/// <summary>指针事件的阶段。</summary>
public enum PointerPhase
{
    Down = 0,
    Move = 1,
    Up = 2,
    Hover = 3,
}

/// <summary>平台无关的指针输入事件。</summary>
public readonly record struct PointerEvent(
    PointerKind Kind,
    PointerPhase Phase,
    double X,
    double Y,
    double Pressure,
    double TiltX,
    double TiltY,
    long TimestampMs)
{
    public bool IsPen => Kind == PointerKind.Pen;
    public bool IsTouch => Kind == PointerKind.Touch;
    public bool IsMouse => Kind == PointerKind.Mouse;
}
