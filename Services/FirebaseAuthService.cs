using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace BibleChatApp.Services;

public class FirebaseAuthService
{
	private const string ApiKey = "AIzaSyBoIVkvkqkzPuUUyBdt7HnaowlWn0syHHY";

	private const string IdTokenKey = "firebase_id_token";
	private const string RefreshTokenKey = "firebase_refresh_token";
	private const string EmailKey = "firebase_email";
	private const string DisplayNameKey = "firebase_display_name";
	private const string LocalIdKey = "firebase_local_id";


	private readonly HttpClient _httpClient;

	public bool IsSignedIn => !string.IsNullOrWhiteSpace(Preferences.Default.Get(IdTokenKey, string.Empty));
	public string CurrentEmail => Preferences.Default.Get(EmailKey, string.Empty);
	public string CurrentUserId => Preferences.Default.Get(LocalIdKey, string.Empty);

	public string CurrentDisplayName => Preferences.Default.Get(DisplayNameKey, "Guest");

	public FirebaseAuthService(HttpClient httpClient)
	{
		_httpClient = httpClient;
	}

	public async Task<bool> SignUpAsync(string email, string password, string displayName)
	{
		var url = $"https://identitytoolkit.googleapis.com/v1/accounts:signUp?key={ApiKey}";
		var payload = new { email, password, returnSecureToken = true };

		using var response = await _httpClient.PostAsJsonAsync(url, payload);
		if (!response.IsSuccessStatusCode)
		{
			var errorBody = await response.Content.ReadAsStringAsync();
			throw new HttpRequestException($"Sign up failed: {errorBody}");
		}

		var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
		if (result is null || string.IsNullOrWhiteSpace(result.IdToken))
		{
			throw new InvalidOperationException("Invalid authentication response.");
		}

		SaveSession(result.IdToken, result.RefreshToken ?? string.Empty, email, string.IsNullOrWhiteSpace(displayName) ? "Guest" : displayName, result.LocalId ?? string.Empty);

		// Optionally update display name in Firebase Auth profile
		await UpdateProfileAsync(result.IdToken, displayName);

		return true;
	}

	public async Task<bool> SignInAsync(string email, string password)
	{
		var url = $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={ApiKey}";
		var payload = new { email, password, returnSecureToken = true };

		using var response = await _httpClient.PostAsJsonAsync(url, payload);
		if (!response.IsSuccessStatusCode)
		{
			var errorBody = await response.Content.ReadAsStringAsync();
			throw new HttpRequestException($"Sign in failed: {errorBody}");
		}

		var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
		if (result is null || string.IsNullOrWhiteSpace(result.IdToken))
		{
			throw new InvalidOperationException("Invalid authentication response.");
		}

		var name = !string.IsNullOrWhiteSpace(result.DisplayName) ? result.DisplayName : email.Split('@')[0];
		SaveSession(result.IdToken, result.RefreshToken ?? string.Empty, email, name, result.LocalId ?? string.Empty);
		return true;
	}

	public void SignOut()
	{
		Preferences.Default.Remove(IdTokenKey);
		Preferences.Default.Remove(LocalIdKey);

		Preferences.Default.Remove(RefreshTokenKey);
		Preferences.Default.Remove(EmailKey);
		Preferences.Default.Remove(DisplayNameKey);
	}

	public async Task<string?> GetValidIdTokenAsync()
	{
		var idToken = Preferences.Default.Get(IdTokenKey, string.Empty);
		if (string.IsNullOrWhiteSpace(idToken))
		{
			return null;
		}

		// If token is expired or about to expire, attempt refresh
		var refreshToken = Preferences.Default.Get(RefreshTokenKey, string.Empty);
		if (!string.IsNullOrWhiteSpace(refreshToken))
		{
			try
			{
				var refreshedToken = await RefreshIdTokenAsync(refreshToken);
				if (!string.IsNullOrWhiteSpace(refreshedToken))
				{
					Preferences.Default.Set(IdTokenKey, refreshedToken);
					return refreshedToken;
				}
			}
			catch
			{
				// Fall back to existing token or return null
			}
		}

		return idToken;
	}

	private async Task<string?> RefreshIdTokenAsync(string refreshToken)
	{
		var url = $"https://securetoken.googleapis.com/v1/token?key={ApiKey}";
		var payload = new Dictionary<string, string>
		{
			{ "grant_type", "refresh_token" },
			{ "refresh_token", refreshToken }
		};

		using var response = await _httpClient.PostAsync(url, new FormUrlEncodedContent(payload));
		if (!response.IsSuccessStatusCode)
		{
			return null;
		}

		var result = await response.Content.ReadFromJsonAsync<RefreshResponse>();
		return result?.IdToken;
	}

	private async Task UpdateProfileAsync(string idToken, string displayName)
	{
		try
		{
			var url = $"https://identitytoolkit.googleapis.com/v1/accounts:update?key={ApiKey}";
			var payload = new { idToken, displayName, returnSecureToken = false };
			await _httpClient.PostAsJsonAsync(url, payload);
			Preferences.Default.Set(DisplayNameKey, displayName);
		}
		catch
		{
			// Non-critical if profile update fails
		}
	}


	public async Task SendPasswordResetEmailAsync(string email)
	{
		var url = $"https://identitytoolkit.googleapis.com/v1/accounts:sendOobCode?key={ApiKey}";
		var payload = new { requestType = "PASSWORD_RESET", email };

		using var response = await _httpClient.PostAsJsonAsync(url, payload);
		if (!response.IsSuccessStatusCode)
		{
			var errorBody = await response.Content.ReadAsStringAsync();
			throw new HttpRequestException($"Password reset failed: {errorBody}");
		}
	}

	private void SaveSession(string idToken, string refreshToken, string email, string displayName, string localId)
	{
		Preferences.Default.Set(IdTokenKey, idToken);
		Preferences.Default.Set(RefreshTokenKey, refreshToken ?? string.Empty);
		Preferences.Default.Set(EmailKey, email);
		Preferences.Default.Set(DisplayNameKey, displayName);
		Preferences.Default.Set(LocalIdKey, localId);
	}

	private sealed class AuthResponse
	{
		[JsonPropertyName("idToken")]
		public string? IdToken { get; set; }

		[JsonPropertyName("refreshToken")]
		public string? RefreshToken { get; set; }

		[JsonPropertyName("email")]
		public string? Email { get; set; }

		[JsonPropertyName("displayName")]
		public string? DisplayName { get; set; }

		[JsonPropertyName("localId")]
		public string? LocalId { get; set; }

	}

		[JsonPropertyName("localId")]
		public string? LocalId { get; set; }


	private sealed class RefreshResponse
	{
		[JsonPropertyName("id_token")]
		public string? IdToken { get; set; }
	}
}
