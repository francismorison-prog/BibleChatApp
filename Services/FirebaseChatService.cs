using System.Net.Http.Json;
using System.Text.Json;
using BibleChatApp.Models;

namespace BibleChatApp.Services;

public class FirebaseChatService
{
	private const string DatabaseBaseUrl = "https://biblechatapp-7062e-default-rtdb.europe-west1.firebasedatabase.app/";

	private readonly HttpClient _httpClient;
	private readonly FirebaseAuthService _authService;

	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNameCaseInsensitive = true
	};

	public FirebaseChatService(HttpClient httpClient, FirebaseAuthService authService)
	{
		_httpClient = httpClient;
		_authService = authService;
	}

	private async Task<string> BuildAuthUrlAsync(string path)
	{
		var token = await _authService.GetValidIdTokenAsync();
		var url = $"{DatabaseBaseUrl}{path}.json";
		if (!string.IsNullOrWhiteSpace(token))
		{
			url += $"?auth={Uri.EscapeDataString(token)}";
		}
		return url;
	}

	public async Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(string roomId, CancellationToken cancellationToken = default)
	{
		var url = await BuildAuthUrlAsync($"rooms/{Uri.EscapeDataString(roomId)}/messages");
		using var response = await _httpClient.GetAsync(url, cancellationToken);
		response.EnsureSuccessStatusCode();

		var json = await response.Content.ReadAsStringAsync(cancellationToken);
		if (string.IsNullOrWhiteSpace(json) || json.Trim() == "null")
		{
			return Array.Empty<ChatMessage>();
		}

		var rawDict = JsonSerializer.Deserialize<Dictionary<string, ChatMessage>>(json, JsonOptions);
		if (rawDict is null || rawDict.Count == 0)
		{
			return Array.Empty<ChatMessage>();
		}

		var messages = new List<ChatMessage>(rawDict.Count);
		foreach (var kvp in rawDict)
		{
			if (kvp.Value is null)
			{
				continue;
			}

			kvp.Value.Id = kvp.Key;
			messages.Add(kvp.Value);
		}

		messages.Sort((a, b) => a.TimestampUtc.CompareTo(b.TimestampUtc));
		return messages;
	}

	public async Task<string?> SendMessageAsync(string roomId, ChatMessage message, CancellationToken cancellationToken = default)
	{
		var url = await BuildAuthUrlAsync($"rooms/{Uri.EscapeDataString(roomId)}/messages");
		using var response = await _httpClient.PostAsJsonAsync(url, message, JsonOptions, cancellationToken);
		response.EnsureSuccessStatusCode();

		var result = await response.Content.ReadFromJsonAsync<FirebasePostResponse>(JsonOptions, cancellationToken);
		return result?.Name;
	}


	public async Task<bool> IsUserBlockedAsync(string uid)
	{
		var url = await BuildAuthUrlAsync($"blockedUsers/{Uri.EscapeDataString(uid)}");
		using var response = await _httpClient.GetAsync(url);
		if (!response.IsSuccessStatusCode) return false; // Default to not blocked if error
		var json = await response.Content.ReadAsStringAsync();
		return json != "null" && !string.IsNullOrWhiteSpace(json);
	}

	public async Task SetUserBlockedAsync(string targetUid, string targetName, bool isBlocked)
	{
		var url = await BuildAuthUrlAsync($"blockedUsers/{Uri.EscapeDataString(targetUid)}");
		if (isBlocked)
		{
			await _httpClient.PutAsJsonAsync(url, new { name = targetName, blockedAt = DateTime.UtcNow });
		}
		else
		{
			await _httpClient.DeleteAsync(url);
		}
	}

	private sealed class FirebasePostResponse
	{
		public string? Name { get; set; }
	}
}

