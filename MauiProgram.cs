using Microsoft.Extensions.Logging;
using Microsoft.Maui.LifecycleEvents;

namespace BayrakAvi;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				// Pixelify Sans (OFL), cut to two static weights from the variable font
				fonts.AddFont("PixelifySans-Medium.ttf", "Body");
				fonts.AddFont("PixelifySans-Bold.ttf", "Display");   // titles, numbers, buttons
			});

#if WINDOWS
		// The taskbar and the title bar show the window's icon. An app run from its folder (not installed
		// from the Store) has to set it itself. logo.ico: Platforms/Windows/logo.ico, from Resources/AppIcon/appicon.png.
		builder.ConfigureLifecycleEvents(events => events.AddWindows(windows => windows
			.OnLaunching((app, _) => WinUI.WinAccent.Apply(app.Resources, Services.ColorTheme.Current))
			.OnWindowCreated(window =>
			{
				string icon = Path.Combine(AppContext.BaseDirectory, "logo.ico");
				if (File.Exists(icon)) window.AppWindow.SetIcon(icon);
			})));
#endif

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
