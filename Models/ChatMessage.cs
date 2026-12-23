using System.Text.Json.Serialization;

namespace BibleChatApp.Models;

public class ChatMessage
{
	[JsonIgnore]
	public string Id { get; set; } = string.Empty;

	[JsonPropertyName("senderName")]
	public string SenderName { get; set; } = "Guest";


	[JsonPropertyName("senderUid")]
	public string? SenderUid { get; set; }

	[JsonPropertyName("text")]
	public string Text { get; set; } = string.Empty;

	[JsonPropertyName("sharedVerseReference")]
	public string? SharedVerseReference { get; set; }

	[JsonPropertyName("sharedVerseText")]
	public string? SharedVerseText { get; set; }

	[JsonPropertyName("timestampUtc")]
	public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;

	[JsonIgnore]
	public bool HasText => !string.IsNullOrWhiteSpace(Text);

	[JsonIgnore]
	public bool HasSharedVerse => !string.IsNullOrWhiteSpace(SharedVerseReference);

	[JsonIgnore]
	public string DisplayTime => TimestampUtc.ToLocalTime().ToString("h:mm tt");
}

