namespace BibleChatApp;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();
		Routing.RegisterRoute(nameof(LoginPage), typeof(LoginPage));
		Routing.RegisterRoute(nameof(WelcomePage), typeof(WelcomePage));
	}

	protected override bool OnBackButtonPressed()
	{
		// If we are not on the Bible tab, go to it
		if (Shell.Current.CurrentItem.CurrentItem.Route != "BibleTab")
		{
			Shell.Current.GoToAsync("//BibleTab");
			return true;
		}

		// If we are on the Bible tab, confirm exit
		Task.Run(async () =>
		{
			bool exit = await DisplayAlert("Exit Bible Chat", "Are you sure you want to exit the app?", "Exit", "Stay");
			if (exit)
			{
				Application.Current?.Quit();
			}
		});
		return true;
	}

}

