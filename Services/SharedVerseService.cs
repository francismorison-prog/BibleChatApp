using BibleChatApp.Models;

namespace BibleChatApp.Services;

public class SharedVerseService
{
	public BibleApiResponse? CurrentVerse { get; private set; }

	public event Action<BibleApiResponse>? VerseShared;

	public void ShareVerse(BibleApiResponse verse)
	{
		CurrentVerse = verse;
		VerseShared?.Invoke(verse);
	}

	public void ClearVerse()
	{
		CurrentVerse = null;
	}
}
