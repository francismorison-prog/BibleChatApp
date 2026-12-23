using BibleChatApp.Services;
using System.Diagnostics;

namespace BibleChatApp;

public partial class App : Application
{
	private readonly FirebaseAuthService _authService;

	public App(FirebaseAuthService authService)
	{
		InitializeComponent();
		_authService = authService;
		AppDomain.CurrentDomain.UnhandledException += (s, e) => LogException((Exception)e.ExceptionObject);
		TaskScheduler.UnobservedTaskException += (s, e) => LogException(e.Exception);
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		Page rootPage;
		if (_authService.IsSignedIn)
		{
			rootPage = new AppShell();
		}
		else
		{
			rootPage = new NavigationPage(new WelcomePage());
		}
		return new Window(rootPage);
	}

    private void LogException(Exception ex)
    {
        try
        {
            var path = Path.Combine(FileSystem.AppDataDirectory, "crash_log.txt");
            File.AppendAllText(path, $"{DateTime.Now}: {ex.Message}{Environment.NewLine}{ex.StackTrace}{Environment.NewLine}");
        }
        catch { }
    }
}

