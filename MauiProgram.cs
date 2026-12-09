using Microsoft.Extensions.Logging;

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

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
