using BibleChatApp.Services;

namespace BibleChatApp;

public partial class HomePage : ContentPage
{
    private readonly FirebaseAuthService _authService;
    private readonly BibleApiService _bibleApi;

    public HomePage(FirebaseAuthService authService, BibleApiService bibleApi)
    {
        InitializeComponent();
        _authService = authService;
        _bibleApi = bibleApi;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        WelcomeLabel.Text = $"Welcome back, {_authService.CurrentDisplayName ?? "Friend"}";
        await LoadDailyVerse();
    }

    private async Task LoadDailyVerse()
    {
        try {
            var firebase = Handler?.MauiContext?.Services?.GetService<FirebaseChatService>() ?? new FirebaseChatService(new HttpClient(), _authService);
            var verse = await firebase.GetOrCreateTodayVerseAsync(_bibleApi);
            
            if (verse != null)
            {
                var text = $"{verse.Reference} ({verse.Translation}):\n{verse.VerseText}";
                if (!string.IsNullOrWhiteSpace(verse.DevotionalNote))
                {
                    text += $"\n\nDevotional Note: {verse.DevotionalNote}";
                }
                if (!string.IsNullOrWhiteSpace(verse.SetBy) && verse.SetBy != "System")
                {
                    text += $"\n(Set by Admin: {verse.SetBy})";
                }
                DailyVerseLabel.Text = text;
            }
            else
            {
                DailyVerseLabel.Text = "Could not load daily verse.";
            }
        } catch {
            DailyVerseLabel.Text = "Could not load daily verse.";
        }
    }

    private async void OnReadBibleClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//BibleTab");
    private async void OnReadMessagesClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//ChatTab");
    private void OnShareDailyVerseClicked(object? sender, EventArgs e) => Share.Default.RequestAsync(new ShareTextRequest { Text = DailyVerseLabel.Text, Title = "Daily Verse" });

    protected override bool OnBackButtonPressed()
    {
        Task.Run(async () =>
        {
            bool exit = await DisplayAlert("Exit Bible Chat", "Are you sure you want to exit the app?", "Exit", "Stay");
            if (exit) Application.Current?.Quit();
        });
        return true;
    }
}