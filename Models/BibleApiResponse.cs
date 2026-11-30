using System.Text.Json.Serialization;

namespace BibleChatApp.Models;

public class BibleVerseItem
{
	[JsonPropertyName("book_id")]
	public string BookId { get; set; } = string.Empty;

	[JsonPropertyName("book_name")]
	public string BookName { get; set; } = string.Empty;

	[JsonPropertyName("chapter")]
	public int Chapter { get; set; }

	[JsonPropertyName("verse")]
	public int Verse { get; set; }

	[JsonPropertyName("text")]
	public string Text { get; set; } = string.Empty;

	[JsonIgnore]
	public string Reference => $"{BookName} {Chapter}:{Verse}";

	[JsonIgnore]
	public bool IsSelected { get; set; }
}

public class BibleApiResponse
{
	[JsonPropertyName("reference")]
	public string Reference { get; set; } = string.Empty;

	[JsonPropertyName("text")]
	public string Text { get; set; } = string.Empty;

	[JsonPropertyName("translation_id")]
	public string TranslationId { get; set; } = string.Empty;

	[JsonPropertyName("translation_name")]
	public string TranslationName { get; set; } = string.Empty;

	[JsonPropertyName("verses")]
	public List<BibleVerseItem> Verses { get; set; } = new();

	[JsonPropertyName("error")]
	public string? Error { get; set; }
}

