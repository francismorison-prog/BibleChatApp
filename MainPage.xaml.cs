using System.Collections.ObjectModel;
using BibleChatApp.Models;
using BibleChatApp.Services;

namespace BibleChatApp;

public partial class MainPage : ContentPage
{
	private const string DefaultRef = "John 3:16";
	private readonly BibleApiService _api;
	private readonly SharedVerseService _shared;

	private BibleApiResponse? _current;
	private BibleVerseItem? _selectedVerse;
	private bool _loaded;

	public ObservableCollection<BibleVerseItem> Verses { get; } = new();

	public MainPage(BibleApiService api, SharedVerseService shared)
	{
		InitializeComponent();
		_api = api;
		_shared = shared;
		BindingContext = this;
		InitPickers();
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		if (!_loaded)
		{
			_loaded = true;
			VerseSearchEntry.Text = DefaultRef;
			await LoadAsync(DefaultRef);
		}
	}

	private void InitPickers()
	{
		TranslationPicker.ItemsSource = (System.Collections.IList)BibleTranslation.AvailableTranslations;
		TranslationPicker.SelectedIndex = 0;
		BookPicker.ItemsSource = (System.Collections.IList)BibleBook.AllBooks;
		BookPicker.SelectedIndex = 42;
		UpdateChapters(BibleBook.AllBooks[42].Chapters, 3);
	}

	private void UpdateChapters(int total, int sel)
	{
		var list = new List<int>(total);
		for (int i = 1; i <= total; i++) list.Add(i);
		ChapterPicker.ItemsSource = list;
		ChapterPicker.SelectedIndex = Math.Clamp(sel - 1, 0, total - 1);
	}

	private void OnBookSelectedIndexChanged(object? sender, EventArgs e)
	{
		if (BookPicker.SelectedItem is BibleBook b) UpdateChapters(b.Chapters, 1);
	}

	private async void OnTranslationSelectedIndexChanged(object? sender, EventArgs e)
	{
		if (_current?.Reference is not null) await LoadAsync(_current.Reference);
	}

	private async void OnReadChapterClicked(object? sender, EventArgs e)
	{
		if (BookPicker.SelectedItem is BibleBook b && ChapterPicker.SelectedItem is int c)
		{
			var r = $"{b.Name} {c}";
			VerseSearchEntry.Text = r;
			await LoadAsync(r);
		}
	}

	private async void OnSearchClicked(object? sender, EventArgs e) => await SearchAsync();
	private async void OnSearchCompleted(object? sender, EventArgs e) => await SearchAsync();

	private async Task SearchAsync()
	{
		var r = VerseSearchEntry.Text?.Trim();
		if (string.IsNullOrWhiteSpace(r)) { ShowError("Please enter reference."); return; }
		await LoadAsync(r);
	}

	private string GetTranslation() => (TranslationPicker.SelectedItem as BibleTranslation)?.Code ?? "web";

	private async Task LoadAsync(string reference)
	{
		SetLoading(true);
		ErrorBanner.IsVisible = false;
		_selectedVerse = null;
		try
		{
			var code = GetTranslation();
			var resp = await _api.GetVerseAsync(reference, code);
			_current = resp;
			VerseReferenceLabel.Text = resp.Reference;
			VerseTranslationLabel.Text = string.IsNullOrWhiteSpace(resp.TranslationName) ? code.ToUpperInvariant() : resp.TranslationName;

			Verses.Clear();
			if (resp.Verses is not null)
			{
				foreach (var v in resp.Verses) { v.IsSelected = false; Verses.Add(v); }
			}
			VerseCard.IsVisible = true;
			ShareToChatButton.IsEnabled = true;
			SyncBook(resp.Reference);
		}
		catch (Exception ex) { ShowError(ex.Message); }
		finally { SetLoading(false); }
	}

	private void SyncBook(string reference)
	{
		foreach (var b in BibleBook.AllBooks)
		{
			if (reference.StartsWith(b.Name, StringComparison.OrdinalIgnoreCase))
			{
				var rem = reference[b.Name.Length..].Trim();
				var colon = rem.IndexOf(':');
				var chStr = colon > 0 ? rem[..colon] : rem;
				var digits = new string(chStr.Where(char.IsDigit).ToArray());
				if (int.TryParse(digits, out var ch))
				{
					BookPicker.SelectedItem = b;
					UpdateChapters(b.Chapters, ch);
					break;
				}
			}
		}
	}

	private void OnVerseItemTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is not BibleVerseItem item) return;
		if (_selectedVerse == item) { item.IsSelected = false; _selectedVerse = null; }
		else { if (_selectedVerse is not null) _selectedVerse.IsSelected = false; _selectedVerse = item; item.IsSelected = true; }
	}

	private async void OnPrevChapterClicked(object? sender, EventArgs e)
	{
		if (BookPicker.SelectedItem is BibleBook b && ChapterPicker.SelectedItem is int c)
		{
			if (c > 1) { ChapterPicker.SelectedItem = c - 1; await LoadAsync($"{b.Name} {c - 1}"); }
			else
			{
				var idx = System.Linq.Enumerable.ToList(BibleBook.AllBooks).IndexOf(b);
				if (idx > 0)
				{
					var prev = BibleBook.AllBooks[idx - 1];
					BookPicker.SelectedItem = prev;
					UpdateChapters(prev.Chapters, prev.Chapters);
					await LoadAsync($"{prev.Name} {prev.Chapters}");
				}
			}
		}
	}

	private async void OnNextChapterClicked(object? sender, EventArgs e)
	{
		if (BookPicker.SelectedItem is BibleBook b && ChapterPicker.SelectedItem is int c)
		{
			if (c < b.Chapters) { ChapterPicker.SelectedItem = c + 1; await LoadAsync($"{b.Name} {c + 1}"); }
			else
			{
				var idx = System.Linq.Enumerable.ToList(BibleBook.AllBooks).IndexOf(b);
				if (idx < BibleBook.AllBooks.Count - 1)
				{
					var next = BibleBook.AllBooks[idx + 1];
					BookPicker.SelectedItem = next;
					UpdateChapters(next.Chapters, 1);
					await LoadAsync($"{next.Name} 1");
				}
			}
		}
	}

	private void SetLoading(bool l)
	{
		LoadingIndicator.IsVisible = l; LoadingIndicator.IsRunning = l;
		SearchButton.IsEnabled = !l; ReadChapterButton.IsEnabled = !l;
	}

	private void ShowError(string msg) { ErrorLabel.Text = msg; ErrorBanner.IsVisible = true; }

	private async void OnShareToChatClicked(object? sender, EventArgs e)
	{
		if (_current is null) return;
		var code = GetTranslation().ToUpperInvariant();
		var target = _selectedVerse is not null
			? new BibleApiResponse { Reference = $"{_selectedVerse.Reference} ({code})", Text = _selectedVerse.Text, TranslationName = _current.TranslationName }
			: new BibleApiResponse { Reference = $"{_current.Reference} ({code})", Text = _current.Text, TranslationName = _current.TranslationName };

		_shared.ShareVerse(target);
		await Shell.Current.GoToAsync("//ChatTab");
	}
}


