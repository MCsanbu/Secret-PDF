using Android.App;
using Android.Content.PM;
using Avalonia.Android;

namespace SecretNote.Platform.Android;

/// <summary>
/// Android 入口 Activity。接入共享 UI 后改为 AvaloniaMainActivity&lt;App&gt;。
/// 触控笔：通过 MotionEvent 获取压力/设备类型，见 SecretNote.Core.Input 抽象。
/// </summary>
[Activity(
    Label = "Secret-Note",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity
{
}
