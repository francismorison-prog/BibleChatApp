using System.Net.Http.Json;
using BibleChatApp.Models;

namespace BibleChatApp.Services;

public class BibleApiService
{
	private readonly HttpClient _httpClient;

	public BibleApiService(HttpClient httpClient)
	{
		_httpClient = httpClient;
		_httpClient.BaseAddress ??= new Uri("https://bible-api.com/");
	}

	public async Task<BibleApiResponse> GetVerseAsync(string reference, string translationCode = "web", CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(reference))
		{
			throw new ArgumentException("Please enter a Bible verse reference.", nameof(reference));
		}

		var cleanRef = reference.Trim();
		var translation = string.IsNullOrWhiteSpace(translationCode) ? "web" : translationCode.Trim().ToLowerInvariant();

		var url = $"{Uri.EscapeDataString(cleanRef)}?translation={Uri.EscapeDataString(translation)}";
		using var response = await _httpClient.GetAsync(url, cancellationToken);

		BibleApiResponse? data = null;
		try
		{
			data = await response.Content.ReadFromJsonAsync<BibleApiResponse>(cancellationToken: cancellationToken);
		}
		catch
		{
			// Ignore JSON parse errors if response failed
		}

		if (!response.IsSuccessStatusCode)
		{
			var apiError = data?.Error;
			throw new HttpRequestException(
				string.IsNullOrWhiteSpace(apiError)
					? $"Could not find \"{cleanRef}\" (HTTP {(int)response.StatusCode})."
					: apiError);
		}

		if (data is null || !string.IsNullOrWhiteSpace(data.Error))
		{
			throw new InvalidOperationException(data?.Error ?? "No verse data returned.");
		}

		data.Text = data.Text.Trim();
		if (data.Verses is not null)
		{
			foreach (var v in data.Verses)
			{
				v.Text = v.Text.Trim();
			}
		}

		return data;
	}
}

