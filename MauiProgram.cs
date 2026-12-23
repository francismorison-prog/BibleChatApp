using BibleChatApp.Services;
using Microsoft.Extensions.Logging;

namespace BibleChatApp;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		builder.Services.AddSingleton<HttpClient>();
		builder.Services.AddSingleton<BibleApiService>();
		builder.Services.AddSingleton<SharedVerseService>();
		builder.Services.AddSingleton<FirebaseAuthService>();
		builder.Services.AddSingleton<FirebaseChatService>();

		builder.Services.AddTransient<App>();
		builder.Services.AddTransient<HomePage>();
		builder.Services.AddTransient<MainPage>();
		builder.Services.AddTransient<ChatPage>();
		builder.Services.AddTransient<LoginPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}

