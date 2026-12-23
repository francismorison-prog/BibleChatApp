using BibleChatApp.Services;

namespace BibleChatApp;

public partial class WelcomePage : ContentPage
{
    public WelcomePage()
    {
        InitializeComponent();
    }

    private async void OnSignInClicked(object? sender, EventArgs e)
    {
        try
        {
            var services = Handler?.MauiContext?.Services;
            LoginPage? loginPage = null;

            if (services != null)
            {
                loginPage = services.GetService<LoginPage>();
                if (loginPage == null)
                {
                    var authService = services.GetService<FirebaseAuthService>();
                    if (authService != null)
                    {
                        loginPage = new LoginPage(authService);
                    }
                }
            }

            if (loginPage == null)
            {
                throw new InvalidOperationException("LoginPage could not be resolved from DI.");
            }

            if (Application.Current?.Windows?.Count > 0)
            {
                Application.Current.Windows[0].Page = new NavigationPage(loginPage);
            }
            else
            {
                throw new InvalidOperationException("Application window is not available.");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", $"Failed to open sign-in page: {ex.Message}", "OK");
        }
    }
}
