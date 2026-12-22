using Avalonia;
using Avalonia.iOS;

namespace SecretNote.Platform.iOS;

public static class Program
{
    public static void Main(string[] args)
        => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<SecretNote.App.App>()
            .UseiOS();
}
