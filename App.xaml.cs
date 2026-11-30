using BibleChatApp.Services;

namespace BibleChatApp;

public partial class App : Application
{
	private readonly FirebaseAuthService _authService;

	public App(FirebaseAuthService authService)
	{
		InitializeComponent();
		_authService = authService;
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
			var loginPage = Handler?.MauiContext?.Services?.GetService<LoginPage>() ?? new LoginPage(_authService);
			rootPage = new NavigationPage(loginPage);
		}

		return new Window(rootPage);
	}
}
