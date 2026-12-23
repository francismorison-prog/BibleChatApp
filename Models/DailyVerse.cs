using System.Text.Json.Serialization;

namespace BibleChatApp.Models;

public class DailyVerse
{
    [JsonPropertyName("dateKey")]
    public string DateKey { get; set; } = string.Empty;

    [JsonPropertyName("reference")]
    public string Reference { get; set; } = string.Empty;

    [JsonPropertyName("translation")]
    public string Translation { get; set; } = string.Empty;

    [JsonPropertyName("verseText")]
    public string VerseText { get; set; } = string.Empty;

    [JsonPropertyName("devotionalNote")]
    public string? DevotionalNote { get; set; }

    [JsonPropertyName("setBy")]
    public string? SetBy { get; set; }
}
