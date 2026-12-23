using System.Collections.ObjectModel;
using BibleChatApp.Models;
using BibleChatApp.Services;

namespace BibleChatApp;

public partial class ChatPage : ContentPage
{
	private readonly SharedVerseService _sharedVerseService;
	private readonly FirebaseChatService _firebaseChatService;
	private readonly FirebaseAuthService _authService;
	private readonly Dictionary<string, Button> _roomButtons = new();
	private readonly HashSet<string> _knownMessageIds = new();

	private ChatRoom _currentRoom = ChatRoom.DefaultRooms[0];
	private BibleApiResponse? _pinnedVerse;
	private CancellationTokenSource? _pollingCts;
	private bool _isSending;

	public ObservableCollection<ChatMessage> Messages { get; } = new();

	public ChatPage(SharedVerseService sharedVerseService, FirebaseChatService firebaseChatService, FirebaseAuthService authService)
	{
		InitializeComponent();
		_sharedVerseService = sharedVerseService;
		_firebaseChatService = firebaseChatService;
		_authService = authService;
		BindingContext = this;

		BuildRoomButtons();
		UpdateAccountUi();

		_sharedVerseService.VerseShared += OnVerseShared;
	}

	protected override async void OnAppearing()
	{
		base.OnAppearing();
		UpdateAccountUi();

		if (_sharedVerseService.CurrentVerse is not null)
		{
			SetPinnedVerse(_sharedVerseService.CurrentVerse);
		}

		await SwitchRoomAsync(_currentRoom, forceReload: true);
		StartPolling();
	}

	protected override void OnDisappearing()
	{
		base.OnDisappearing();
		StopPolling();
	}

	private void UpdateAccountUi()
	{
		if (_authService.IsSignedIn)
		{
			AccountNameLabel.Text = _authService.CurrentDisplayName;
			AccountEmailLabel.Text = _authService.CurrentEmail;
			AuthActionButton.Text = "Sign Out";
			AdminManageUsersButton.IsVisible = _authService.CurrentEmail == "francis.morison@gmail.com";
		}
		else
		{
			AccountNameLabel.Text = "Signed in as Guest";
			AccountEmailLabel.Text = "Not signed in";
			AuthActionButton.Text = "Sign In";
			AdminManageUsersButton.IsVisible = false;
		}
	}

	private void OnAuthActionClicked(object? sender, EventArgs e)
	{
		if (_authService.IsSignedIn)
		{
			_authService.SignOut();
		}

		if (Application.Current?.Windows.Count > 0)
		{
			var loginPage = Handler?.MauiContext?.Services?.GetService<LoginPage>() ?? new LoginPage(_authService);
			Application.Current.Windows[0].Page = new NavigationPage(loginPage);
		}
	}

	private string GetCurrentDisplayName()
	{
		if (_authService.IsSignedIn && !string.IsNullOrWhiteSpace(_authService.CurrentDisplayName))
		{
			return _authService.CurrentDisplayName;
		}
		return "Guest";
	}


	private void BuildRoomButtons()
	{
		RoomsContainer.Children.Clear();
		_roomButtons.Clear();

		foreach (var room in ChatRoom.DefaultRooms)
		{
			var button = new Button
			{
				Text = room.Name,
				FontSize = 13,
				Padding = new Thickness(14, 6),
				HeightRequest = 36,
				CornerRadius = 18
			};

			button.Clicked += async (_, _) => await SwitchRoomAsync(room, forceReload: false);
			_roomButtons[room.Id] = button;
			RoomsContainer.Children.Add(button);
		}

		UpdateRoomButtonStyles();
	}

	private void UpdateRoomButtonStyles()
	{
		var primaryColor = Application.Current?.Resources.TryGetValue("Primary", out var p) == true && p is Color pc
			? pc
			: Colors.MediumPurple;
		var secondaryColor = Application.Current?.Resources.TryGetValue("Secondary", out var s) == true && s is Color sc
			? sc
			: Colors.Lavender;
		var tertiaryColor = Application.Current?.Resources.TryGetValue("Tertiary", out var t) == true && t is Color tc
			? tc
			: Colors.DarkSlateBlue;

		foreach (var room in ChatRoom.DefaultRooms)
		{
			if (!_roomButtons.TryGetValue(room.Id, out var btn))
			{
				continue;
			}

			var isSelected = room.Id == _currentRoom.Id;
			btn.BackgroundColor = isSelected ? primaryColor : secondaryColor;
			btn.TextColor = isSelected ? Colors.White : tertiaryColor;
			btn.FontAttributes = isSelected ? FontAttributes.Bold : FontAttributes.None;
		}
	}

	private async Task SwitchRoomAsync(ChatRoom room, bool forceReload)
	{
		if (!forceReload && room.Id == _currentRoom.Id && Messages.Count > 0)
		{
			return;
		}

		_currentRoom = room;
		UpdateRoomButtonStyles();

		Messages.Clear();
		_knownMessageIds.Clear();

		LoadingMessagesIndicator.IsVisible = true;
		LoadingMessagesIndicator.IsRunning = true;

		try
		{
			await PollRoomMessagesAsync(_currentRoom.Id, CancellationToken.None);
		}
		finally
		{
			LoadingMessagesIndicator.IsRunning = false;
			LoadingMessagesIndicator.IsVisible = false;
		}
	}

	private void StartPolling()
	{
		StopPolling();
		_pollingCts = new CancellationTokenSource();
		var token = _pollingCts.Token;

		_ = Task.Run(async () =>
		{
			using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(2500));
			try
			{
				while (await timer.WaitForNextTickAsync(token))
				{
					var roomId = _currentRoom.Id;
					await PollRoomMessagesAsync(roomId, token);
				}
			}
			catch (OperationCanceledException)
			{
				// Expected when leaving page
			}
		}, token);
	}

	private void StopPolling()
	{
		if (_pollingCts is not null)
		{
			_pollingCts.Cancel();
			_pollingCts.Dispose();
			_pollingCts = null;
		}
	}

	private async Task PollRoomMessagesAsync(string roomId, CancellationToken cancellationToken)
	{
		try
		{
			var remoteMessages = await _firebaseChatService.GetMessagesAsync(roomId, cancellationToken);

			if (roomId != _currentRoom.Id)
			{
				return;
			}

			var newMessages = remoteMessages
				.Where(m => !string.IsNullOrEmpty(m.Id) && !_knownMessageIds.Contains(m.Id))
				.ToList();

			if (newMessages.Count == 0)
			{
				return;
			}

			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				if (roomId != _currentRoom.Id)
				{
					return;
				}

				foreach (var msg in newMessages)
				{
					if (_knownMessageIds.Add(msg.Id))
					{
						Messages.Add(msg);
					}
				}

				if (Messages.Count > 0)
				{
					MessagesCollectionView.ScrollTo(Messages[^1], position: ScrollToPosition.End, animate: false);
				}
			});
		}
		catch (OperationCanceledException)
		{
			// Ignore cancellation
		}
		catch
		{
			// Keep polling silently on transient network hiccups
		}
	}

	private void OnVerseShared(BibleApiResponse verse)
	{
		MainThread.BeginInvokeOnMainThread(() => SetPinnedVerse(verse));
	}

	private void SetPinnedVerse(BibleApiResponse verse)
	{
		_pinnedVerse = verse;
		PinnedReferenceLabel.Text = verse.Reference;
		PinnedTextLabel.Text = verse.Text;
		PinnedVerseBanner.IsVisible = true;
	}

	private void ClearPinnedVerse()
	{
		_pinnedVerse = null;
		PinnedVerseBanner.IsVisible = false;
		_sharedVerseService.ClearVerse();
	}

	private void OnClearPinnedVerseClicked(object? sender, EventArgs e)
	{
		ClearPinnedVerse();
	}

	private async void OnSendPinnedVerseClicked(object? sender, EventArgs e)
	{
		if (_pinnedVerse is null)
		{
			return;
		}

		await SendMessageAsync(text: string.Empty, includePinnedVerse: true);
	}

	private async void OnSendClicked(object? sender, EventArgs e)
	{
		await SendFromEntryAsync();
	}

	private async void OnMessageCompleted(object? sender, EventArgs e)
	{
		await SendFromEntryAsync();
	}

	private async Task SendFromEntryAsync()
	{
		var text = MessageEntry.Text?.Trim() ?? string.Empty;
		if (string.IsNullOrWhiteSpace(text) && _pinnedVerse is null)
		{
			return;
		}

		await SendMessageAsync(text, includePinnedVerse: _pinnedVerse is not null);
	}

	private async Task SendMessageAsync(string text, bool includePinnedVerse)
	{
		if (_isSending)
		{
			return;
		}

		_isSending = true;
		SendButton.IsEnabled = false;
		SendPinnedVerseButton.IsEnabled = false;

		try
		{
			if (_authService.IsSignedIn)
			{
				if (await _firebaseChatService.IsUserBlockedAsync(_authService.CurrentUserId))
				{
					await DisplayAlert("Restricted", "Posting is currently restricted for your account, though you can still read scripture and chat.", "OK");
					_isSending = false;
					SendButton.IsEnabled = true;
					SendPinnedVerseButton.IsEnabled = true;
					return;
				}
			}

			var message = new ChatMessage
			{
				SenderName = GetCurrentDisplayName(),
				SenderUid = _authService.IsSignedIn ? _authService.CurrentUserId : null,
				Text = text,
				SharedVerseReference = includePinnedVerse ? _pinnedVerse?.Reference : null,
				SharedVerseText = includePinnedVerse ? _pinnedVerse?.Text : null,
				TimestampUtc = DateTime.UtcNow
			};

			var roomId = _currentRoom.Id;
			var createdId = await _firebaseChatService.SendMessageAsync(roomId, message);
			message.Id = string.IsNullOrWhiteSpace(createdId) ? Guid.NewGuid().ToString("N") : createdId;

			if (_knownMessageIds.Add(message.Id))
			{
				Messages.Add(message);
				MessagesCollectionView.ScrollTo(message, position: ScrollToPosition.End, animate: true);
			}

			if (!string.IsNullOrEmpty(text))
			{
				MessageEntry.Text = string.Empty;
			}

			if (includePinnedVerse)
			{
				ClearPinnedVerse();
			}
		}
		catch (Exception ex)
		{
			await DisplayAlert("Send Failed", $"Could not send message: {ex.Message}", "OK");
		}
		finally
		{
			_isSending = false;
			SendButton.IsEnabled = true;
			SendPinnedVerseButton.IsEnabled = true;
		}

	}

	private ChatMessage? _selectedMessage;

	private async void OnShareTestimonialToWhatsApp(object? sender, EventArgs e)
	{
		string messageToShare = string.Empty;
		bool hasPinned = _sharedVerseService.CurrentVerse != null;
		string typedText = MessageEntry.Text?.Trim() ?? string.Empty;

		if (hasPinned || !string.IsNullOrWhiteSpace(typedText))
		{
			// First: Pinned Verse + Typed Text
			if (hasPinned)
			{
				messageToShare = $"{_sharedVerseService.CurrentVerse.Reference}\n{_sharedVerseService.CurrentVerse.Text}";
				if (!string.IsNullOrWhiteSpace(typedText))
				{
					messageToShare += $"\n\n{typedText}";
				}
			}
			else
			{
				messageToShare = typedText;
			}
		}
		else if (_selectedMessage != null)
		{
			// Second: Selected Chat Message
			messageToShare = _selectedMessage.Text ?? string.Empty;
			if (_selectedMessage.HasSharedVerse)
			{
				messageToShare = $"{_selectedMessage.SharedVerseReference}\n{_selectedMessage.SharedVerseText}\n\n{messageToShare}";
			}
		}
		else
		{
			// Third: Nothing selected
			await DisplayAlert("Nothing selected", "Please select or type a message to share on WhatsApp.", "OK");
			return;
		}

		string action = await DisplayActionSheet("Share to WhatsApp", "Cancel", null, "Share a Message", "Share to Your Status");

		if (action == "Share a Message")
		{
			try { await Launcher.Default.OpenAsync($"whatsapp://send?text={Uri.EscapeDataString(messageToShare)}"); }
			catch { await Share.Default.RequestAsync(new ShareTextRequest { Text = messageToShare, Title = "Share Message" }); }
		}
		else if (action == "Share to Your Status")
		{
			await Clipboard.Default.SetTextAsync(messageToShare);
			await DisplayAlert("Copied!", "Copied! Opening WhatsApp — tap Updates > My Status and paste.", "OK");
			try { await Launcher.Default.OpenAsync("whatsapp://"); }
			catch { await Share.Default.RequestAsync(new ShareTextRequest { Text = messageToShare, Title = "Share to Status" }); }
		}
	}
	private async void OnMessageTapped(object? sender, TappedEventArgs e)
	{
		if (e.Parameter is ChatMessage message)
		{
			_selectedMessage = message;
			
			var actions = new List<string> { "Share to WhatsApp" };
			if (_authService.CurrentEmail == "francis.morison@gmail.com")
			{
				actions.Add("Delete Message");
				actions.Add(await _firebaseChatService.IsUserBlockedAsync(message.SenderUid ?? "") ? "Unblock User" : "Soft-Block User");
			}

			string action = await DisplayActionSheet("Message Options", "Cancel", null, actions.ToArray());

			if (action == "Share to WhatsApp")
			{
				var messageToShare = message.Text ?? string.Empty;
				if (message.HasSharedVerse)
				{
					messageToShare = $"{message.SharedVerseReference}\n{message.SharedVerseText}\n\n{messageToShare}";
				}
				try { await Launcher.Default.OpenAsync($"whatsapp://send?text={Uri.EscapeDataString(messageToShare)}"); }
				catch { await Share.Default.RequestAsync(new ShareTextRequest { Text = messageToShare, Title = "Share Message" }); }
			}
			else if (action == "Delete Message")
			{
				bool confirm = await DisplayAlert("Confirm", "Delete this message?", "Yes", "No");
				if (confirm)
				{
					var idToken = await _authService.GetValidIdTokenAsync();
					await _firebaseChatService.DeleteMessageAsync(_currentRoom.Id, message.Id, idToken ?? "");
					Messages.Remove(message);
				}
			}
			else if (action == "Soft-Block User" || action == "Unblock User")
			{
				bool block = action == "Soft-Block User";
				await _firebaseChatService.SetUserBlockedAsync(message.SenderUid ?? "", message.SenderName, block);
				await DisplayAlert("Success", $"User {message.SenderName} is now {(block ? "blocked" : "unblocked")}.", "OK");
			}
		}
	}


	private async void OnManageUsersClicked(object? sender, EventArgs e)
	{
		string? targetUid = await DisplayPromptAsync("Manage User", "Enter target user's UID to block/unblock:");
		if (string.IsNullOrWhiteSpace(targetUid)) return;

		string? targetName = await DisplayPromptAsync("Manage User", "Enter target user's name (for identification):");
		if (string.IsNullOrWhiteSpace(targetName)) return;

		string action = await DisplayActionSheet($"Manage {targetName} ({targetUid})", "Cancel", null, "Block", "Unblock");
		if (action == "Block")
		{
			await _firebaseChatService.SetUserBlockedAsync(targetUid, targetName, true);
			await DisplayAlert("Success", $"{targetName} is now blocked.", "OK");
		}
		else if (action == "Unblock")
		{
			await _firebaseChatService.SetUserBlockedAsync(targetUid, targetName, false);
			await DisplayAlert("Success", $"{targetName} is now unblocked.", "OK");
		}
	}
}
