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

	public async Task<DailyVerse?> GetTodayVerseAsync(string dateKey, string? idToken)
	{
		var url = $"{DatabaseBaseUrl}dailyVerse/{dateKey}.json";
		if (!string.IsNullOrWhiteSpace(idToken))
		{
			url += $"?auth={Uri.EscapeDataString(idToken)}";
		}
		
		using var response = await _httpClient.GetAsync(url);
		if (!response.IsSuccessStatusCode) return null;

		var json = await response.Content.ReadAsStringAsync();
		if (string.IsNullOrWhiteSpace(json) || json == "null") return null;

		return JsonSerializer.Deserialize<DailyVerse>(json, JsonOptions);
	}

	public async Task SetTodayVerseAsync(string dateKey, DailyVerse verse, string idToken)
	{
		var url = $"{DatabaseBaseUrl}dailyVerse/{dateKey}.json?auth={Uri.EscapeDataString(idToken)}";
		await _httpClient.PutAsJsonAsync(url, verse, JsonOptions);
	}

	public async Task<DailyVerse?> GetOrCreateTodayVerseAsync(BibleApiService bibleApi)
	{
		var dateKey = DateTime.UtcNow.ToString("yyyy-MM-dd");
		var idToken = await _authService.GetValidIdTokenAsync();
		var existing = await GetTodayVerseAsync(dateKey, idToken);
		if (existing != null)
		{
			return existing;
		}

		// Deterministic selection (60+ references)
		var day = DateTime.UtcNow.DayOfYear;
		var refs = new[] { 
			"John 3:16", "Philippians 4:13", "Jeremiah 29:11", "Psalm 23:1", "Romans 8:28", "Matthew 11:28", "Proverbs 3:5", "Isaiah 41:10", "1 Corinthians 13:4", "Joshua 1:9", 
			"Psalm 46:1", "Matthew 6:33", "Hebrews 11:1", "James 1:5", "Galatians 5:22", "Ephesians 2:8", "Romans 12:2", "Psalm 119:105", "Matthew 28:19", "Philippians 4:6", 
			"Colossians 3:23", "2 Timothy 1:7", "1 Peter 5:7", "Psalm 37:4", "Proverbs 18:10", "Matthew 7:7", "Luke 6:31", "John 15:13", "Romans 10:9", "1 John 4:18", 
			"Psalm 121:1", "Isaiah 40:31", "Matthew 5:16", "Romans 8:31", "Psalm 91:1", "Proverbs 16:3", "Matthew 19:26", "John 14:6", "Psalm 34:18", "Philippians 4:19", 
			"Joshua 1:8", "Psalm 1:1", "Matthew 6:34", "James 4:7", "Ephesians 6:11", "Hebrews 12:2", "Romans 5:8", "1 Peter 2:9", "Psalm 103:1", "Isaiah 54:17", 
			"John 10:10", "Matthew 5:9", "Psalm 100:5", "Proverbs 3:6", "Luke 1:37", "Romans 8:38", "Psalm 27:1", "1 Corinthians 10:13", "Philippians 2:3", "Matthew 11:29" 
		};
		var refToFetch = refs[day % refs.Length];

		try
		{
			var fetched = await bibleApi.GetVerseAsync(refToFetch, "web");
			var verse = new DailyVerse {
				DateKey = dateKey,
				Reference = fetched.Reference,
				Translation = "WEB",
				VerseText = fetched.Text,
				SetBy = "System"
			};
			await SetTodayVerseAsync(verse);
			return verse;
		}
		catch
		{
			return null;
		}
	}

	public async Task SetTodayVerseAsync(DailyVerse verse)
	{
		if (string.IsNullOrWhiteSpace(verse.DateKey))
		{
			verse.DateKey = DateTime.UtcNow.ToString("yyyy-MM-dd");
		}
		var idToken = await _authService.GetValidIdTokenAsync();
		var url = $"{DatabaseBaseUrl}dailyVerse/{verse.DateKey}.json";
		if (!string.IsNullOrWhiteSpace(idToken))
		{
			url += $"?auth={Uri.EscapeDataString(idToken)}";
		}
		await _httpClient.PutAsJsonAsync(url, verse, JsonOptions);
	}

	public async Task DeleteMessageAsync(string roomId, string messageId, string idToken)
	{
		var url = $"{DatabaseBaseUrl}rooms/{Uri.EscapeDataString(roomId)}/messages/{messageId}.json?auth={Uri.EscapeDataString(idToken)}";
		await _httpClient.DeleteAsync(url);
	}

	public async Task DeleteMessageAsync(string roomId, string messageId)
	{
		var idToken = await _authService.GetValidIdTokenAsync();
		var url = $"{DatabaseBaseUrl}rooms/{Uri.EscapeDataString(roomId)}/messages/{messageId}.json";
		if (!string.IsNullOrWhiteSpace(idToken))
		{
			url += $"?auth={Uri.EscapeDataString(idToken)}";
		}
		using var response = await _httpClient.DeleteAsync(url);
		response.EnsureSuccessStatusCode();
	}

}

