using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using SecretNote.App.ViewModels;

namespace SecretNote.App;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _vm = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;
        _vm.PickFileRequested += PickFileAsync;
        _vm.FullScreenRequested += ToggleFullScreen;
        _vm.RedrawRequested += () => InkSurface.InvalidateVisual();
    }

    private async Task<string?> PickFileAsync()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "打开文档",
            AllowMultiple = false,
        });
        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }

    private void ToggleFullScreen()
    {
        WindowState = WindowState == WindowState.FullScreen
            ? WindowState.Normal
            : WindowState.FullScreen;
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        // 支持命令行/拖拽打开文档：dotnet run -- <文件路径> [--ink-demo]
        var args = Environment.GetCommandLineArgs();
        var docPath = args.Skip(1).FirstOrDefault(a => !a.StartsWith("--") && File.Exists(a));
        if (docPath is not null)
        {
            var demo = args.Contains("--ink-demo");
            _ = OpenInitialAsync(docPath, demo);
        }
    }

    private async Task OpenInitialAsync(string path, bool demoInk)
    {
        await _vm.OpenDocumentAsync(path);
        if (demoInk) _vm.AddDemoInk();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // 全屏时按 Esc 退出。
        if (e.Key == Key.Escape && WindowState == WindowState.FullScreen)
        {
            WindowState = WindowState.Normal;
            e.Handled = true;
            return;
        }
        base.OnKeyDown(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _vm.PickFileRequested -= PickFileAsync;
        _vm.FullScreenRequested -= ToggleFullScreen;
        base.OnClosed(e);
    }
}
