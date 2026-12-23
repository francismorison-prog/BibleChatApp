using System.Text.Json.Serialization;
using System.ComponentModel;
using Microsoft.Maui.Graphics;

using System.Runtime.CompilerServices;


namespace BibleChatApp.Models;

public class BibleVerseItem : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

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

    private bool _isSelected;
    [JsonIgnore]
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected != value)
            {
                _isSelected = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(RowBackgroundColor));
                OnPropertyChanged(nameof(AccentBarVisible));
            }
        }
    }

    [JsonIgnore]
    public Color RowBackgroundColor => IsSelected ? Color.FromArgb("#DBEAFE") : Colors.Transparent;

    [JsonIgnore]
    public bool AccentBarVisible => IsSelected;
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

