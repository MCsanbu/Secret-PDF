using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Avalonia.Media;
using SecretNote.App.Services;
using SecretNote.Core.Annotations;
using SecretNote.Core.Commands;
using SecretNote.Core.Documents;
using SecretNote.Core.Drawing;

namespace SecretNote.App.ViewModels;

/// <summary>
/// 主窗口视图模型：文档状态、工具状态、缩放与撤销/重做。
/// 仅持有状态与命令，文件对话框等平台交互通过事件委托给视图层。
/// </summary>
public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    /// <summary>PDF/Office 渲染质量因子（相对显示缩放的额外倍率，用于文字清晰度）。</summary>
    private const double RenderQuality = 1.5;

    private readonly LibreOfficeAdapter _libreOffice = LibreOfficeAdapter.Detect();
    private DocumentSession? _current;
    private ToolType _currentTool = ToolType.Pen;
    private ShapeType _currentShape = ShapeType.Line;
    private double _zoomPercent = 100.0;
    private int _pageIndex = 0;
    private string _statusText = "就绪";
    private IImage? _currentImage;
    private double _imageWidth;
    private double _imageHeight;
    private double _eraserSize = 28;
    private CancellationTokenSource? _renderCts;

    public MainWindowViewModel()
    {
        DocumentManager = new DocumentManager();
        DocumentManager.RegisterAdapter(new ImageDocumentAdapter());
        DocumentManager.RegisterAdapter(new PdfDocumentAdapter());
        DocumentManager.RegisterAdapter(new OfficeDocumentAdapter(_libreOffice));

        OpenCommand = new RelayCommand(async () => await RequestOpenAsync());
        UndoCommand = new RelayCommand(() => { Current?.History.Undo(); RedrawRequested?.Invoke(); }, () => Current?.History.CanUndo == true);
        RedoCommand = new RelayCommand(() => { Current?.History.Redo(); RedrawRequested?.Invoke(); }, () => Current?.History.CanRedo == true);
        SaveAnnotationsCommand = new RelayCommand(async () => await SaveAnnotationsAsync(), () => Current is not null);
        ZoomInCommand = new RelayCommand(() => ZoomBy(1.25));
        ZoomOutCommand = new RelayCommand(() => ZoomBy(1.0 / 1.25));
        ZoomActualCommand = new RelayCommand(() => SetZoom(100));
        ZoomFitCommand = new RelayCommand(() => SetZoom(100));
        SetToolCommand = new RelayCommand<ToolType?>(t => { if (t is { } tool) CurrentTool = tool; });
        SetShapeCommand = new RelayCommand<ShapeType?>(s => { if (s is { } shape) CurrentShape = shape; });
        PreviousPageCommand = new RelayCommand(() => PageIndex = Math.Max(0, PageIndex - 1));
        NextPageCommand = new RelayCommand(() => PageIndex = Math.Min(PageCount - 1, PageIndex + 1));
        NotifyCommand = new RelayCommand<string?>(f => StatusText = string.IsNullOrEmpty(f)
            ? "该功能尚未实现。"
            : $"功能「{f}」尚未实现或需要额外依赖。");
        FullScreenCommand = new RelayCommand(() => FullScreenRequested?.Invoke());
        SetColorCommand = new RelayCommand<string?>(hex =>
        {
            if (hex is not null && TryParseColor(hex, out var argb)) ActivePen.ColorArgb = argb;
        });
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>请求选择文件（由视图层弹系统对话框并回传路径）。</summary>
    public event Func<Task<string?>>? PickFileRequested;

    /// <summary>请求切换全屏（由视图层处理窗口状态）。</summary>
    public event Action? FullScreenRequested;

    /// <summary>批注/页面内容变化后请求重绘画布（撤销、重做等）。</summary>
    public event Action? RedrawRequested;

    public DocumentManager DocumentManager { get; }

    public DocumentSession? Current
    {
        get => _current;
        private set
        {
            if (_current == value) return;
            _current = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DocumentTitle));
            OnPropertyChanged(nameof(PageCount));
            OnPropertyChanged(nameof(PagePointWidth));
            OnPropertyChanged(nameof(PagePointHeight));
            RefreshCommandStates();
        }
    }

    public string DocumentTitle => Current?.Info.Title ?? "（未打开文档）";

    public int PageCount => Current?.PageCount ?? 1;

    public int PageIndex
    {
        get => _pageIndex;
        set
        {
            if (_pageIndex == value) return;
            _pageIndex = Math.Clamp(value, 0, PageCount - 1);
            OnPropertyChanged();
            OnPropertyChanged(nameof(PageInfoText));
            OnPropertyChanged(nameof(PagePointWidth));
            OnPropertyChanged(nameof(PagePointHeight));
            _ = RenderCurrentPageAsync();
        }
    }

    /// <summary>当前页宽度（PDF/Office 为 pt，图片为像素）。</summary>
    public double PagePointWidth
        => Current is { Pages.Count: > 0 } ? Current.Pages[Math.Clamp(PageIndex, 0, Current.Pages.Count - 1)].Width : 0;

    /// <summary>当前页高度（PDF/Office 为 pt，图片为像素）。</summary>
    public double PagePointHeight
        => Current is { Pages.Count: > 0 } ? Current.Pages[Math.Clamp(PageIndex, 0, Current.Pages.Count - 1)].Height : 0;

    public ToolType CurrentTool
    {
        get => _currentTool;
        set
        {
            if (_currentTool == value) return;
            _currentTool = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ActivePen));
            OnPropertyChanged(nameof(IsEraser));
            OnPropertyChanged(nameof(ToolText));
            OnPropertyChanged(nameof(IsPenSelected));
            OnPropertyChanged(nameof(IsPencilSelected));
            OnPropertyChanged(nameof(IsHighlighterSelected));
            OnPropertyChanged(nameof(IsEraserSelected));
            OnPropertyChanged(nameof(IsShapeSelected));
            OnPropertyChanged(nameof(IsPanSelected));
        }
    }

    public bool IsPenSelected => CurrentTool == ToolType.Pen;
    public bool IsPencilSelected => CurrentTool == ToolType.Pencil;
    public bool IsHighlighterSelected => CurrentTool == ToolType.Highlighter;
    public bool IsEraserSelected => CurrentTool == ToolType.Eraser;
    public bool IsShapeSelected => CurrentTool == ToolType.Shape;
    public bool IsPanSelected => CurrentTool == ToolType.Pan;

    public ShapeType CurrentShape
    {
        get => _currentShape;
        set { if (_currentShape != value) { _currentShape = value; OnPropertyChanged(); } }
    }

    public bool IsEraser => CurrentTool == ToolType.Eraser;

    public PenParameters PenParams { get; } = new() { ColorArgb = 0xFF242B34, Thickness = 3 };
    public PenParameters PencilParams { get; } = new() { Thickness = 2 };
    public PenParameters HighlighterParams { get; } = new() { ColorArgb = 0xFFF2D73A, Thickness = 10, Opacity = 0.4 };

    /// <summary>当前工具对应的笔参数（各工具独立保存，切换互不覆盖）。</summary>
    public PenParameters ActivePen => CurrentTool switch
    {
        ToolType.Pencil => PencilParams,
        ToolType.Highlighter => HighlighterParams,
        _ => PenParams,
    };

    public double EraserSize
    {
        get => _eraserSize;
        set { if (Math.Abs(_eraserSize - value) > 0.001) { _eraserSize = Math.Clamp(value, 6, 500); OnPropertyChanged(); OnPropertyChanged(nameof(ToolText)); } }
    }

    public double ZoomPercent
    {
        get => _zoomPercent;
        private set
        {
            var clamped = Math.Clamp(value, CoordinateTransform.MinZoom * 100, CoordinateTransform.MaxZoom * 100);
            if (Math.Abs(_zoomPercent - clamped) < 0.001) return;
            _zoomPercent = clamped;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ZoomText));
            UpdateImageDisplaySize();
            if (Current is { } c && c.Info.Kind != DocumentKind.Image)
                _ = RenderCurrentPageAsync();
        }
    }

    public string ZoomText => $"{ZoomPercent:0.#}%";
    public string PageInfoText => $"{PageIndex + 1} / {PageCount}";
    public string ToolText => IsEraser ? $"橡皮擦 · {EraserSize:0} px" : $"{ToolLabel(CurrentTool)} · {ActivePen.Thickness:0.#} pt";

    public string StatusText
    {
        get => _statusText;
        private set { if (_statusText != value) { _statusText = value; OnPropertyChanged(); } }
    }

    public bool LibreOfficeAvailable => _libreOffice.IsAvailable;

    public IImage? CurrentImage
    {
        get => _currentImage;
        private set { if (_currentImage != value) { _currentImage = value; OnPropertyChanged(); } }
    }

    public double ImageDisplayWidth
    {
        get => _imageWidth;
        private set { if (_imageWidth != value) { _imageWidth = value; OnPropertyChanged(); } }
    }

    public double ImageDisplayHeight
    {
        get => _imageHeight;
        private set { if (_imageHeight != value) { _imageHeight = value; OnPropertyChanged(); } }
    }

    public ICommand OpenCommand { get; }
    public ICommand UndoCommand { get; }
    public ICommand RedoCommand { get; }
    public ICommand SaveAnnotationsCommand { get; }
    public ICommand ZoomInCommand { get; }
    public ICommand ZoomOutCommand { get; }
    public ICommand ZoomActualCommand { get; }
    public ICommand ZoomFitCommand { get; }
    public ICommand SetToolCommand { get; }
    public ICommand SetShapeCommand { get; }
    public ICommand PreviousPageCommand { get; }
    public ICommand NextPageCommand { get; }
    public ICommand NotifyCommand { get; }
    public ICommand FullScreenCommand { get; }
    public ICommand SetColorCommand { get; }

    private async Task RequestOpenAsync()
    {
        if (PickFileRequested is null) return;
        var path = await PickFileRequested();
        if (string.IsNullOrEmpty(path)) return;
        await OpenDocumentAsync(path);
    }

    public async Task OpenDocumentAsync(string path)
    {
        try
        {
            var session = await DocumentManager.OpenAsync(path);
            Current = session;
            PageIndex = 0;

            // 恢复批注侧车文件。
            var sidecar = AnnotationStore.DefaultPathFor(path);
            if (File.Exists(sidecar))
            {
                var layer = await AnnotationStore.LoadAsync(sidecar);
                foreach (var a in layer.Items) session.Annotations.Add(a);
                StatusText = $"已打开 {session.Info.Title}，恢复批注 {layer.Count} 条。";
            }
            else
            {
                StatusText = $"已打开 {session.Info.Title}。";
            }

            await RenderCurrentPageAsync();
        }
        catch (Exception ex)
        {
            StatusText = $"打开失败：{ex.Message}";
        }
    }

    private async Task RenderCurrentPageAsync()
    {
        if (Current is null || Current.Pages.Count == 0) { CurrentImage = null; return; }

        var pageIndex = Math.Clamp(PageIndex, 0, Current.Pages.Count - 1);
        var path = Current.Info.FilePath;
        var zoom = ZoomPercent / 100.0;

        _renderCts?.Cancel();
        var cts = _renderCts = new CancellationTokenSource();

        try
        {
            if (Current.Info.Kind == DocumentKind.Image)
            {
                var bmp = new Avalonia.Media.Imaging.Bitmap(path);
                if (cts.IsCancellationRequested) return;
                CurrentImage = bmp;
            }
            else
            {
                var adapter = DocumentManager.FindAdapter(path);
                if (adapter is null) { CurrentImage = null; return; }
                var page = await adapter.RenderPageAsync(path, pageIndex, zoom * RenderQuality, cts.Token).ConfigureAwait(false);
                if (cts.IsCancellationRequested) return;
                CurrentImage = BitmapFactory.FromBgra(page);
            }
            UpdateImageDisplaySize();
        }
        catch (OperationCanceledException) { /* 被更新的一次渲染取代 */ }
        catch (Exception ex)
        {
            StatusText = $"渲染失败：{ex.Message}";
        }
    }

    private void UpdateImageDisplaySize()
    {
        if (Current is null || Current.Pages.Count == 0) { ImageDisplayWidth = 0; ImageDisplayHeight = 0; return; }
        var page = Current.Pages[Math.Clamp(PageIndex, 0, Current.Pages.Count - 1)];
        var scale = ZoomPercent / 100.0;
        ImageDisplayWidth = page.Width * scale;
        ImageDisplayHeight = page.Height * scale;
    }

    private void SetZoom(double percent) => ZoomPercent = percent;

    private void ZoomBy(double factor) => ZoomPercent *= factor;

    private async Task SaveAnnotationsAsync()
    {
        if (Current is null) return;
        try
        {
            var sidecar = AnnotationStore.DefaultPathFor(Current.Info.FilePath);
            await AnnotationStore.SaveAsync(sidecar, Current.Annotations, Current.Info);
            StatusText = $"批注已保存：{sidecar}";
        }
        catch (Exception ex)
        {
            StatusText = $"保存批注失败：{ex.Message}";
        }
    }

    private void RefreshCommandStates()
    {
        (UndoCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (RedoCommand as RelayCommand)?.RaiseCanExecuteChanged();
        (SaveAnnotationsCommand as RelayCommand)?.RaiseCanExecuteChanged();
    }

    private static string ToolLabel(ToolType tool) => tool switch
    {
        ToolType.Pen => "钢笔",
        ToolType.Pencil => "铅笔",
        ToolType.Highlighter => "荧光笔",
        ToolType.Eraser => "橡皮擦",
        ToolType.Shape => "图形",
        ToolType.LassoSelect => "自由选择",
        ToolType.Pan => "平移",
        _ => tool.ToString(),
    };

    private static bool TryParseColor(string hex, out uint argb)
    {
        argb = 0;
        if (string.IsNullOrWhiteSpace(hex)) return false;
        var s = hex.Trim().TrimStart('#');
        try
        {
            if (s.Length == 6) { argb = 0xFF000000 | uint.Parse(s, System.Globalization.NumberStyles.HexNumber); return true; }
            if (s.Length == 8) { argb = uint.Parse(s, System.Globalization.NumberStyles.HexNumber); return true; }
        }
        catch (FormatException) { /* fallthrough */ }
        return false;
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    /// <summary>添加演示笔迹（钢笔 / 荧光笔 / 矩形），用于无头环境验证手写画布渲染。</summary>
    public void AddDemoInk()
    {
        if (Current is null || Current.Pages.Count == 0) return;

        var pen = new PenParameters { ColorArgb = 0xFFD63A3A, Thickness = 3 };
        var wave = new StrokeAnnotation { PageIndex = 0, Tool = ToolType.Pen, Pen = pen };
        for (double x = 100; x <= 400; x += 12)
            wave.Points.Add(StrokePoint.Create(x, 200 + 60 * Math.Sin(x / 40.0), 0.6));
        Current.History.Execute(new AddAnnotationCommand(Current.Annotations, wave));

        var hl = new PenParameters { ColorArgb = 0xFFF2D73A, Thickness = 12, Opacity = 0.4 };
        var mark = new StrokeAnnotation { PageIndex = 0, Tool = ToolType.Highlighter, Pen = hl };
        for (double x = 100; x <= 400; x += 12)
            mark.Points.Add(StrokePoint.Create(x, 320, 0.5));
        Current.History.Execute(new AddAnnotationCommand(Current.Annotations, mark));

        var rect = new ShapeAnnotation
        {
            PageIndex = 0,
            Shape = ShapeType.Rectangle,
            Pen = new PenParameters { ColorArgb = 0xFF2F6FDB, Thickness = 3 },
            StartX = 100, StartY = 380, EndX = 300, EndY = 520,
        };
        Current.History.Execute(new AddAnnotationCommand(Current.Annotations, rect));

        RedrawRequested?.Invoke();
    }
}
