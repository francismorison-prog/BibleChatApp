using BibleChatApp.Services;

namespace BibleChatApp;

public partial class LoginPage : ContentPage
{
	private readonly FirebaseAuthService _authService;
	private bool _isSignUpMode;

	public LoginPage(FirebaseAuthService authService)
	{
		InitializeComponent();
		_authService = authService;
	}

	private void OnToggleModeClicked(object? sender, EventArgs e)
	{
		_isSignUpMode = !_isSignUpMode;
		ErrorBanner.IsVisible = false;

		if (_isSignUpMode)
		{
			TitleLabel.Text = "Create Account";
			SubtitleLabel.Text = "Sign up to participate in community chat rooms.";
			DisplayNameContainer.IsVisible = true;
			SubmitButton.Text = "Sign Up";
			ToggleModeButton.Text = "Already have an account? Sign In";
		}
		else
		{
			TitleLabel.Text = "Welcome to Bible Chat";
			SubtitleLabel.Text = "Sign in to join fellowship rooms and share verses.";
			DisplayNameContainer.IsVisible = false;
			SubmitButton.Text = "Sign In";
			ToggleModeButton.Text = "Don't have an account? Sign Up";
		}
	}

	private async void OnSubmitClicked(object? sender, EventArgs e)
	{
		var email = EmailEntry.Text?.Trim() ?? string.Empty;
		var password = PasswordEntry.Text ?? string.Empty;
		var displayName = DisplayNameEntry.Text?.Trim() ?? string.Empty;

		if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
		{
			ShowError("Please enter both email and password.");
			return;
		}

		if (_isSignUpMode && string.IsNullOrWhiteSpace(displayName))
		{
			ShowError("Please enter a display name for sign up.");
			return;
		}

		SetLoading(true);
		ErrorBanner.IsVisible = false;

		try
		{
			if (_isSignUpMode)
			{
				await _authService.SignUpAsync(email, password, displayName);
			}
			else
			{
				await _authService.SignInAsync(email, password);
			}

			try
			{
				MainThread.BeginInvokeOnMainThread(() =>
				{
					if (Application.Current?.Windows.Count > 0)
					{
						Application.Current.Windows[0].Page = new AppShell();
					}
				});
			}
			catch (Exception ex)
			{
				MainThread.BeginInvokeOnMainThread(async () => await DisplayAlert("Navigation Error", $"Failed to load app: {ex.Message}", "OK"));
			}

		}
		catch (Exception ex)
		{
			ShowError(ParseFirebaseError(ex.Message));
		}
		finally
		{
			SetLoading(false);
		}
	}

	private static string ParseFirebaseError(string rawMessage)
	{
		if (string.IsNullOrWhiteSpace(rawMessage))
		{
			return "An unexpected error occurred.";
		}

		try
		{
			using var doc = System.Text.Json.JsonDocument.Parse(rawMessage);
			if (doc.RootElement.TryGetProperty("error", out var errorProp) &&
				errorProp.TryGetProperty("message", out var messageProp))
			{
				var code = messageProp.GetString();
				return code switch
				{
					"EMAIL_EXISTS" => "Email already in use.",
					"OPERATION_NOT_ALLOWED" => "Password sign-in is disabled.",
					"TOO_MANY_ATTEMPTS_TRY_LATER" => "Too many attempts. Try again later.",
					"EMAIL_NOT_FOUND" => "No account found with this email.",
					"INVALID_PASSWORD" => "Invalid password.",
					"USER_DISABLED" => "This user account has been disabled.",
					"WEAK_PASSWORD" => "Password should be at least 6 characters.",
					"INVALID_EMAIL" => "The email address is badly formatted.",
					"INVALID_LOGIN_CREDENTIALS" => "Invalid email or password.",
					_ => code ?? rawMessage
				};
			}
		}
		catch
		{
			// Not JSON or parse failed
		}

		return rawMessage;
	}



	private async void OnForgotPasswordClicked(object? sender, EventArgs e)
	{
		var email = EmailEntry.Text?.Trim() ?? string.Empty;
		if (string.IsNullOrWhiteSpace(email))
		{
			ShowError("Please enter your email address above to reset your password.");
			return;
		}

		SetLoading(true);
		try
		{
			await _authService.SendPasswordResetEmailAsync(email);
			await DisplayAlert("Password Reset", "Password reset email sent! Check your inbox (and spam folder) to set a new password.", "OK");
		}
		catch (Exception ex)
		{
			ShowError(ParseFirebaseError(ex.Message));
		}
		finally
		{
			SetLoading(false);
		}
	}

	private void SetLoading(bool isLoading)
	{
		LoadingIndicator.IsVisible = isLoading;
		LoadingIndicator.IsRunning = isLoading;
		SubmitButton.IsEnabled = !isLoading;
		ToggleModeButton.IsEnabled = !isLoading;
	}

	private void ShowError(string message)
	{
		ErrorLabel.Text = message;
		ErrorBanner.IsVisible = true;
	}
}
