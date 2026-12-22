using Avalonia;
using Avalonia.iOS;
using Foundation;
using UIKit;

namespace SecretNote.Platform.iOS;

[Register("AppDelegate")]
public class AppDelegate : AvaloniaAppDelegate<SecretNote.App.App>
{
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
        => base.CustomizeAppBuilder(builder).WithInterFont();
}
