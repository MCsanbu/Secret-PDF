using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using SecretNote.Core.Annotations;
using SecretNote.Core.Commands;
using SecretNote.Core.Documents;
using SecretNote.Core.Drawing;

namespace SecretNote.App.Controls;

/// <summary>
/// 手写画布：显示文档页面，并在其上绘制手写笔迹与图形。
/// 区分鼠标 / 触控 / 触控笔输入，压力决定笔迹粗细；通过会话的撤销/重做历史记录操作。
/// </summary>
public sealed class InkCanvas : Control
{
    private StrokeAnnotation? _inProgress;
    private ShapeAnnotation? _shapePreview;
    private double _startX, _startY, _lastX, _lastY;

    public InkCanvas()
    {
        ClipToBounds = true;
    }

    // ---------- 可绑定状态（DirectProperty 以支持 XAML 绑定与变更通知） ----------

    private DocumentSession? _session;
    public static readonly DirectProperty<InkCanvas, DocumentSession?> SessionProperty =
        AvaloniaProperty.RegisterDirect<InkCanvas, DocumentSession?>(nameof(Session), o => o._session, (o, v) => { o._session = v; o.InvalidateVisual(); });
    public DocumentSession? Session { get => _session; set => SetAndRaise(SessionProperty, ref _session, value); }

    private int _pageIndex;
    public static readonly DirectProperty<InkCanvas, int> PageIndexProperty =
        AvaloniaProperty.RegisterDirect<InkCanvas, int>(nameof(PageIndex), o => o._pageIndex, (o, v) => { o._pageIndex = v; o.InvalidateVisual(); });
    public int PageIndex { get => _pageIndex; set => SetAndRaise(PageIndexProperty, ref _pageIndex, value); }

    private IImage? _pageImage;
    public static readonly DirectProperty<InkCanvas, IImage?> PageImageProperty =
        AvaloniaProperty.RegisterDirect<InkCanvas, IImage?>(nameof(PageImage), o => o._pageImage, (o, v) => { o._pageImage = v; o.InvalidateVisual(); });
    public IImage? PageImage { get => _pageImage; set => SetAndRaise(PageImageProperty, ref _pageImage, value); }

    private double _pageDisplayWidth = 1;
    public static readonly DirectProperty<InkCanvas, double> PageDisplayWidthProperty =
        AvaloniaProperty.RegisterDirect<InkCanvas, double>(nameof(PageDisplayWidth), o => o._pageDisplayWidth, (o, v) => { o._pageDisplayWidth = v; o.InvalidateVisual(); });
    public double PageDisplayWidth { get => _pageDisplayWidth; set => SetAndRaise(PageDisplayWidthProperty, ref _pageDisplayWidth, value); }

    private double _pageDisplayHeight = 1;
    public static readonly DirectProperty<InkCanvas, double> PageDisplayHeightProperty =
        AvaloniaProperty.RegisterDirect<InkCanvas, double>(nameof(PageDisplayHeight), o => o._pageDisplayHeight, (o, v) => { o._pageDisplayHeight = v; o.InvalidateVisual(); });
    public double PageDisplayHeight { get => _pageDisplayHeight; set => SetAndRaise(PageDisplayHeightProperty, ref _pageDisplayHeight, value); }

    private double _pagePointWidth = 1;
    public static readonly DirectProperty<InkCanvas, double> PagePointWidthProperty =
        AvaloniaProperty.RegisterDirect<InkCanvas, double>(nameof(PagePointWidth), o => o._pagePointWidth, (o, v) => { o._pagePointWidth = v; o.InvalidateVisual(); });
    public double PagePointWidth { get => _pagePointWidth; set => SetAndRaise(PagePointWidthProperty, ref _pagePointWidth, value); }

    private double _pagePointHeight = 1;
    public static readonly DirectProperty<InkCanvas, double> PagePointHeightProperty =
        AvaloniaProperty.RegisterDirect<InkCanvas, double>(nameof(PagePointHeight), o => o._pagePointHeight, (o, v) => { o._pagePointHeight = v; o.InvalidateVisual(); });
    public double PagePointHeight { get => _pagePointHeight; set => SetAndRaise(PagePointHeightProperty, ref _pagePointHeight, value); }

    private ToolType _currentTool = ToolType.Pen;
    public static readonly DirectProperty<InkCanvas, ToolType> CurrentToolProperty =
        AvaloniaProperty.RegisterDirect<InkCanvas, ToolType>(nameof(CurrentTool), o => o._currentTool, (o, v) => { o._currentTool = v; o.InvalidateVisual(); });
    public ToolType CurrentTool { get => _currentTool; set => SetAndRaise(CurrentToolProperty, ref _currentTool, value); }

    private PenParameters _pen = new();
    public static readonly DirectProperty<InkCanvas, PenParameters> PenProperty =
        AvaloniaProperty.RegisterDirect<InkCanvas, PenParameters>(nameof(Pen), o => o._pen, (o, v) => { o._pen = v; o.InvalidateVisual(); });
    public PenParameters Pen { get => _pen; set => SetAndRaise(PenProperty, ref _pen, value); }

    private ShapeType _currentShape = ShapeType.Line;
    public static readonly DirectProperty<InkCanvas, ShapeType> CurrentShapeProperty =
        AvaloniaProperty.RegisterDirect<InkCanvas, ShapeType>(nameof(CurrentShape), o => o._currentShape, (o, v) => { o._currentShape = v; o.InvalidateVisual(); });
    public ShapeType CurrentShape { get => _currentShape; set => SetAndRaise(CurrentShapeProperty, ref _currentShape, value); }

    private double _eraserSize = 28;
    public static readonly DirectProperty<InkCanvas, double> EraserSizeProperty =
        AvaloniaProperty.RegisterDirect<InkCanvas, double>(nameof(EraserSize), o => o._eraserSize, (o, v) => { o._eraserSize = v; o.InvalidateVisual(); });
    public double EraserSize { get => _eraserSize; set => SetAndRaise(EraserSizeProperty, ref _eraserSize, value); }

    // ---------- 坐标映射 ----------

    private double ScaleX => PagePointWidth > 0 ? PageDisplayWidth / PagePointWidth : 1;
    private double ScaleY => PagePointHeight > 0 ? PageDisplayHeight / PagePointHeight : 1;

    private (double X, double Y) ToPage(Point p) => (p.X / ScaleX, p.Y / ScaleY);
    private Point ToControl(double px, double py) => new(px * ScaleX, py * ScaleY);

    // ---------- 渲染 ----------

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        // 1. 页面背景图。
        if (PageImage is not null)
        {
            context.DrawImage(PageImage, new Rect(0, 0, PageDisplayWidth, PageDisplayHeight));
        }

        // 2. 已提交的笔迹与图形。
        if (Session is not null)
        {
            foreach (var a in Session.Annotations.OnPage(PageIndex))
            {
                switch (a)
                {
                    case StrokeAnnotation stroke:
                        DrawStroke(context, stroke);
                        break;
                    case ShapeAnnotation shape:
                        DrawShape(context, shape);
                        break;
                }
            }
        }

        // 3. 进行中的笔迹与图形预览。
        if (_inProgress is not null) DrawStroke(context, _inProgress);
        if (_shapePreview is not null) DrawShape(context, _shapePreview);
    }

    private void DrawStroke(DrawingContext context, StrokeAnnotation stroke)
    {
        if (stroke.Points.Count == 0) return;
        var ribbon = InkGeometry.BuildRibbon(stroke.Points, stroke.Pen.Thickness, stroke.Pen.PressureEnabled);
        if (ribbon.Count < 3) return;

        var geom = new StreamGeometry();
        using (var ctx = geom.Open())
        {
            ctx.BeginFigure(ToControl(ribbon[0].X, ribbon[0].Y), isFilled: true);
            for (int i = 1; i < ribbon.Count; i++)
                ctx.LineTo(ToControl(ribbon[i].X, ribbon[i].Y));
            ctx.EndFigure(isClosed: true);
        }

        var brush = new SolidColorBrush(ToColor(stroke.Pen.ColorArgb), stroke.Pen.Opacity);
        context.DrawGeometry(brush, null, geom);
    }

    private void DrawShape(DrawingContext context, ShapeAnnotation shape)
    {
        var color = ToColor(shape.Pen.ColorArgb);
        var brush = new SolidColorBrush(color, shape.Pen.Opacity);
        var pen = new Pen(brush, shape.Pen.Thickness);
        var s = ToControl(shape.StartX, shape.StartY);
        var e = ToControl(shape.EndX, shape.EndY);

        switch (shape.Shape)
        {
            case ShapeType.Line:
                context.DrawLine(pen, s, e);
                break;
            case ShapeType.Rectangle:
                context.DrawRectangle(null, pen, new Rect(s, e));
                break;
            case ShapeType.Ellipse:
                var c = new Point((s.X + e.X) / 2, (s.Y + e.Y) / 2);
                context.DrawEllipse(null, pen, c, Math.Abs(e.X - s.X) / 2, Math.Abs(e.Y - s.Y) / 2);
                break;
            case ShapeType.Arrow:
                DrawArrow(context, pen, s, e);
                break;
        }
    }

    private static void DrawArrow(DrawingContext context, IPen pen, Point s, Point e)
    {
        context.DrawLine(pen, s, e);
        double dx = e.X - s.X;
        double dy = e.Y - s.Y;
        var len = Math.Sqrt(dx * dx + dy * dy);
        if (len < 1e-6) return;
        double ux = dx / len;
        double uy = dy / len;
        const double head = 12;
        double bx = e.X - ux * head;
        double by = e.Y - uy * head;
        double nx = -uy;
        double ny = ux;
        context.DrawLine(pen, e, new Point(bx + nx * head * 0.6, by + ny * head * 0.6));
        context.DrawLine(pen, e, new Point(bx - nx * head * 0.6, by - ny * head * 0.6));
    }

    private static Color ToColor(uint argb) => Color.FromArgb(
        (byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);

    // ---------- 指针输入 ----------

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var p = e.GetPosition(this);
        var (px, py) = ToPage(p);
        _lastX = _startX = px;
        _lastY = _startY = py;

        switch (CurrentTool)
        {
            case ToolType.Pen:
            case ToolType.Pencil:
            case ToolType.Highlighter:
                _inProgress = new StrokeAnnotation
                {
                    PageIndex = PageIndex,
                    Tool = CurrentTool,
                    Pen = Pen.Clone(),
                };
                _inProgress.Points.Add(MakePoint(e, px, py));
                e.Pointer.Capture(this);
                e.Handled = true;
                break;

            case ToolType.Shape:
                _shapePreview = new ShapeAnnotation
                {
                    PageIndex = PageIndex,
                    Shape = CurrentShape,
                    Pen = Pen.Clone(),
                    StartX = px, StartY = py, EndX = px, EndY = py,
                };
                e.Pointer.Capture(this);
                e.Handled = true;
                break;

            case ToolType.Eraser:
                EraseAt(px, py);
                e.Pointer.Capture(this);
                e.Handled = true;
                break;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var p = e.GetPosition(this);
        var (px, py) = ToPage(p);

        if (_inProgress is not null)
        {
            // 采样：距离阈值避免过密点。
            double dx = px - _lastX;
            double dy = py - _lastY;
            if (dx * dx + dy * dy >= 0.5 * 0.5)
            {
                _inProgress.Points.Add(MakePoint(e, px, py));
                _lastX = px; _lastY = py;
                InvalidateVisual();
            }
        }
        else if (_shapePreview is not null)
        {
            _shapePreview.EndX = px;
            _shapePreview.EndY = py;
            InvalidateVisual();
        }
        else if (CurrentTool == ToolType.Eraser)
        {
            EraseAt(px, py);
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        e.Pointer.Capture(null);

        if (_inProgress is not null)
        {
            var stroke = _inProgress;
            _inProgress = null;
            if (stroke.Points.Count > 0 && Session is not null)
                Session.History.Execute(new AddAnnotationCommand(Session.Annotations, stroke));
            InvalidateVisual();
        }
        else if (_shapePreview is not null)
        {
            var shape = _shapePreview;
            _shapePreview = null;
            if (Session is not null && Math.Abs(shape.EndX - shape.StartX) + Math.Abs(shape.EndY - shape.StartY) > 0.5)
                Session.History.Execute(new AddAnnotationCommand(Session.Annotations, shape));
            InvalidateVisual();
        }
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _inProgress = null;
        _shapePreview = null;
        InvalidateVisual();
    }

    private StrokePoint MakePoint(PointerEventArgs e, double px, double py)
    {
        var props = e.GetCurrentPoint(this).Properties;
        var isPen = e.Pointer.Type == PointerType.Pen;
        var pressure = isPen ? props.Pressure : StrokePoint.DefaultPressure;
        var tiltX = isPen ? (double)props.XTilt : 0;
        var tiltY = isPen ? (double)props.YTilt : 0;
        return StrokePoint.Create(px, py, pressure, tiltX, tiltY);
    }

    private void EraseAt(double px, double py)
    {
        if (Session is null) return;
        var r = EraserSize / 2.0 / Math.Min(ScaleX, ScaleY); // 屏幕尺寸换算为页面坐标
        var toRemove = new List<Annotation>();
        foreach (var a in Session.Annotations.OnPage(PageIndex))
        {
            var (minX, minY, maxX, maxY) = a.GetBounds();
            if (px < minX - r || px > maxX + r || py < minY - r || py > maxY + r) continue;
            if (a is StrokeAnnotation sa && StrokeNearPoint(sa, px, py, r))
                toRemove.Add(a);
            else if (a is ShapeAnnotation)
                toRemove.Add(a);
        }

        foreach (var a in toRemove)
        {
            Session.History.Execute(new RemoveAnnotationCommand(Session.Annotations, a));
        }
        if (toRemove.Count > 0) InvalidateVisual();
    }

    private static bool StrokeNearPoint(StrokeAnnotation stroke, double px, double py, double r)
    {
        for (int i = 0; i < stroke.Points.Count - 1; i++)
        {
            var a = stroke.Points[i];
            var b = stroke.Points[i + 1];
            if (DistanceToSegment(px, py, a.X, a.Y, b.X, b.Y) <= r) return true;
        }
        return stroke.Points.Count == 1 &&
               Math.Abs(stroke.Points[0].X - px) <= r && Math.Abs(stroke.Points[0].Y - py) <= r;
    }

    private static double DistanceToSegment(double px, double py, double ax, double ay, double bx, double by)
    {
        double dx = bx - ax;
        double dy = by - ay;
        var lenSq = dx * dx + dy * dy;
        var t = lenSq < 1e-9 ? 0 : Math.Clamp(((px - ax) * dx + (py - ay) * dy) / lenSq, 0, 1);
        double cx = ax + t * dx;
        double cy = ay + t * dy;
        return Math.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
    }
}
