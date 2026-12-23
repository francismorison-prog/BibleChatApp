using System.Collections.ObjectModel;
using BibleChatApp.Models;
using BibleChatApp.Services;

using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace BibleChatApp;

public partial class MainPage : ContentPage
{
	private const string DefaultRef = "John 3:16";
	private readonly BibleApiService _api;
	private readonly SharedVerseService _shared;
	private readonly FirebaseAuthService _authService;
	private readonly FirebaseChatService _firebaseChatService;

	private BibleApiResponse? _current;
	private readonly List<BibleVerseItem> _selectedVerses = new();
	private bool _loaded;
	private DateTime _lastScrolledUtc = DateTime.MinValue;


	public ObservableCollection<BibleVerseItem> Verses { get; } = new();

	public MainPage(BibleApiService api, SharedVerseService shared, FirebaseAuthService authService, FirebaseChatService firebaseChatService)
	{
		InitializeComponent();
		_api = api;
		_shared = shared;
		_authService = authService;
		_firebaseChatService = firebaseChatService;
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
		_selectedVerses.Clear();
		UpdateSelectionUi();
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
		if ((DateTime.UtcNow - _lastScrolledUtc).TotalMilliseconds < 350) return;
		if (e.Parameter is not BibleVerseItem item) return;
		int tappedVerse = item.Verse;
		if (_selectedVerses.Count == 0) { item.IsSelected = true; _selectedVerses.Add(item); }
		else
		{
			if (_selectedVerses.Contains(item))
			{
				int min = _selectedVerses.Min(v => v.Verse);
				int max = _selectedVerses.Max(v => v.Verse);
				if (tappedVerse == min || tappedVerse == max) { item.IsSelected = false; _selectedVerses.Remove(item); }
			}
			else
			{
				int min = _selectedVerses.Min(v => v.Verse);
				int max = _selectedVerses.Max(v => v.Verse);
				if (tappedVerse == min - 1 || tappedVerse == max + 1) { item.IsSelected = true; _selectedVerses.Add(item); }
				else
				{
					foreach (var v in _selectedVerses) v.IsSelected = false;
					_selectedVerses.Clear();
					item.IsSelected = true;
					_selectedVerses.Add(item);
				}
			}
		}
		UpdateSelectionUi();
	}

	private async Task ShareToWhatsApp(BibleVerseItem item)
	{
		string formatted = $"{item.Reference}: {item.Text}";
		
		string action = await DisplayActionSheet("Share to WhatsApp", "Cancel", null, "Share a Message", "Share to Your Status");
		
		if (action == "Share a Message")
		{
			try { await Launcher.Default.OpenAsync($"whatsapp://send?text={Uri.EscapeDataString(formatted)}"); }
			catch { await Share.Default.RequestAsync(new ShareTextRequest { Text = formatted, Title = "Share Verse" }); }
		}
		else if (action == "Share to Your Status")
		{
			await Clipboard.Default.SetTextAsync(formatted);
			await DisplayAlert("Copied!", "Copied! Opening WhatsApp — tap Updates > My Status and paste.", "OK");
			try { await Launcher.Default.OpenAsync("whatsapp://"); }
			catch { await Share.Default.RequestAsync(new ShareTextRequest { Text = formatted, Title = "Share to Status" }); }
		}
	}

    private async void OnShareToWhatsAppClicked(object? sender, EventArgs e)
    {
        if (_selectedVerses.Count == 0)
        {
            await DisplayAlert("Nothing selected", "Please select a passage to share on WhatsApp.", "OK");
            return;
        }

        var item = _selectedVerses[0];
        await ShareToWhatsApp(item);
    }


	private void OnClearSelectionClicked(object? sender, EventArgs e)
	{
		foreach (var v in _selectedVerses)
		{
			v.IsSelected = false;
		}
		_selectedVerses.Clear();
		UpdateSelectionUi();
	}

	private void UpdateSelectionUi()
	{
		var count = _selectedVerses.Count;
		SelectionCountLabel.Text = $"{count} selected";
		SelectionActionBar.IsVisible = count > 0;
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

		string referenceToShare;
		string textToShare;

		if (_selectedVerses.Count > 0)
		{
			var sorted = _selectedVerses.OrderBy(v => v.Chapter).ThenBy(v => v.Verse).ToList();
			var first = sorted[0];
			var book = first.BookName;
			var chapter = first.Chapter;

			var verseNums = sorted.Select(v => v.Verse).Distinct().OrderBy(v => v).ToList();
			var ranges = new List<string>();
			int start = verseNums[0];
			int end = start;

			for (int i = 1; i < verseNums.Count; i++)
			{
				if (verseNums[i] == end + 1)
				{
					end = verseNums[i];
				}
				else
				{
					ranges.Add(start == end ? $"{start}" : $"{start}-{end}");
					start = verseNums[i];
					end = start;
				}
			}
			ranges.Add(start == end ? $"{start}" : $"{start}-{end}");

			var versePart = string.Join(", ", ranges);
			referenceToShare = $"{book} {chapter}:{versePart} ({code})";
			textToShare = string.Join(" ", sorted.Select(v => $"[{v.Verse}] {v.Text}"));
		}
		else
		{
			referenceToShare = $"{_current.Reference} ({code})";
			textToShare = _current.Text;
		}

		var target = new BibleApiResponse
		{
			Reference = referenceToShare,
			Text = textToShare,
			TranslationName = _current.TranslationName
		};

		OnClearSelectionClicked(null, EventArgs.Empty);
		_shared.ShareVerse(target);
		await Shell.Current.GoToAsync("//ChatTab");
	}
    private void VersesCollectionView_Scrolled(object? sender, ItemsViewScrolledEventArgs e)
    {
        _lastScrolledUtc = DateTime.UtcNow;
    }

    private void OnVerseRowHandlerChanged(object? sender, EventArgs e)
    {
        if (sender is not View view) return;
#if ANDROID
        if (view.Handler?.PlatformView is Android.Views.View platformView)
        {
            platformView.LongClickable = true;
            if (platformView.Tag is LongClickWrapper wrapper)
            {
                platformView.LongClick -= wrapper.Handler;
            }
            
            EventHandler<Android.Views.View.LongClickEventArgs> handler = (s, args) =>
            {
                if ((DateTime.UtcNow - _lastScrolledUtc).TotalMilliseconds < 350)
                {
                    args.Handled = true;
                    return;
                }
                if (view.BindingContext is BibleVerseItem item)
                {
                    MainThread.BeginInvokeOnMainThread(() => ShowHoldMenu(item));
                    args.Handled = true;
                }
            };
            
            platformView.LongClick += handler;
            platformView.Tag = new LongClickWrapper(handler);
        }
#elif WINDOWS
        if (view.Handler?.PlatformView is Microsoft.UI.Xaml.FrameworkElement platformView)
        {
            if (platformView.Tag is WindowsHoldWrapper winWrapper)
            {
                platformView.RightTapped -= winWrapper.RightTappedHandler;
                platformView.Holding -= winWrapper.HoldingHandler;
            }

            Microsoft.UI.Xaml.Input.RightTappedEventHandler rightTappedHandler = (s, args) =>
            {
                if ((DateTime.UtcNow - _lastScrolledUtc).TotalMilliseconds < 350) return;
                if (view.BindingContext is BibleVerseItem item)
                {
                    MainThread.BeginInvokeOnMainThread(() => ShowHoldMenu(item));
                    args.Handled = true;
                }
            };

            Microsoft.UI.Xaml.Input.HoldingEventHandler holdingHandler = (s, args) =>
            {
                if (args.HoldingState == Microsoft.UI.Input.HoldingState.Started)
                {
                    if ((DateTime.UtcNow - _lastScrolledUtc).TotalMilliseconds < 350) return;
                    if (view.BindingContext is BibleVerseItem item)
                    {
                        MainThread.BeginInvokeOnMainThread(() => ShowHoldMenu(item));
                        args.Handled = true;
                    }
                }
            };

            platformView.RightTapped += rightTappedHandler;
            platformView.Holding += holdingHandler;
            platformView.Tag = new WindowsHoldWrapper(rightTappedHandler, holdingHandler);
        }
#endif
    }

#if ANDROID
    private class LongClickWrapper : Java.Lang.Object
    {
        public EventHandler<Android.Views.View.LongClickEventArgs> Handler { get; }
        public LongClickWrapper(EventHandler<Android.Views.View.LongClickEventArgs> handler)
        {
            Handler = handler;
        }
    }
#elif WINDOWS
    private class WindowsHoldWrapper
    {
        public Microsoft.UI.Xaml.Input.RightTappedEventHandler RightTappedHandler { get; }
        public Microsoft.UI.Xaml.Input.HoldingEventHandler HoldingHandler { get; }
        public WindowsHoldWrapper(Microsoft.UI.Xaml.Input.RightTappedEventHandler rt, Microsoft.UI.Xaml.Input.HoldingEventHandler h)
        {
            RightTappedHandler = rt;
            HoldingHandler = h;
        }
    }
#endif

    private async void ShowHoldMenu(BibleVerseItem item)
    {
        if (!item.IsSelected)
        {
            OnVerseItemTapped(null, new TappedEventArgs(item));
        }

        var formattedRef = item.Reference;
        var actions = new List<string> { "Share to Bible Chat", "Share to WhatsApp", "Copy Passage" };
        if (_authService.CurrentEmail == "francis.morison@gmail.com")
        {
            actions.Add("Set as Message of the Day");
        }

        var action = await DisplayActionSheet($"Selected Passage: {formattedRef}", "Cancel", null, actions.ToArray());

        if (action == "Share to Bible Chat")
        {
            OnShareToChatClicked(null, EventArgs.Empty);
        }
        else if (action == "Share to WhatsApp")
        {
            await ShareToWhatsApp(item);
        }
        else if (action == "Copy Passage")
        {
            await Clipboard.Default.SetTextAsync($"{item.Reference}: {item.Text}");
        }
        else if (action == "Set as Message of the Day")
        {
            string? devotional = await DisplayPromptAsync("Message of the Day", "Enter optional short devotional note:", initialValue: "", placeholder: "e.g. God is faithful today.");
            if (devotional == null) return; // Cancelled

            var code = GetTranslation().ToUpperInvariant();
            string referenceToSet;
            string textToSet;

            if (_selectedVerses.Count > 0)
            {
                var sorted = _selectedVerses.OrderBy(v => v.Chapter).ThenBy(v => v.Verse).ToList();
                var first = sorted[0];
                var book = first.BookName;
                var chapter = first.Chapter;

                var verseNums = sorted.Select(v => v.Verse).Distinct().OrderBy(v => v).ToList();
                var ranges = new List<string>();
                int start = verseNums[0];
                int end = start;

                for (int i = 1; i < verseNums.Count; i++)
                {
                    if (verseNums[i] == end + 1)
                    {
                        end = verseNums[i];
                    }
                    else
                    {
                        ranges.Add(start == end ? $"{start}" : $"{start}-{end}");
                        start = verseNums[i];
                        end = start;
                    }
                }
                ranges.Add(start == end ? $"{start}" : $"{start}-{end}");

                var versePart = string.Join(", ", ranges);
                referenceToSet = $"{book} {chapter}:{versePart}";
                textToSet = string.Join(" ", sorted.Select(v => $"[{v.Verse}] {v.Text}"));
            }
            else
            {
                referenceToSet = item.Reference;
                textToSet = item.Text;
            }

            var verseToSet = new DailyVerse
            {
                DateKey = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                Reference = referenceToSet,
                Translation = code,
                VerseText = textToSet,
                DevotionalNote = string.IsNullOrWhiteSpace(devotional) ? null : devotional,
                SetBy = _authService.CurrentEmail
            };

            try
            {
                await _firebaseChatService.SetTodayVerseAsync(verseToSet);
                await DisplayAlert("Success", "Message of the Day updated successfully in Firebase!", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Could not set Message of the Day: {ex.Message}", "OK");
            }
        }
    }
}



