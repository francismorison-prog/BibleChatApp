namespace BibleChatApp.Models;

public record ChatRoom(string Id, string Name)
{
	public static IReadOnlyList<ChatRoom> DefaultRooms { get; } =
	[
		new ChatRoom("general-fellowship", "General Fellowship"),
		new ChatRoom("daily-devotional", "Daily Devotional"),
		new ChatRoom("prayer-requests", "Prayer Requests"),
		new ChatRoom("scripture-study", "Scripture Study"),
		new ChatRoom("afrikaans-fellowship", "Afrikaanse Gemeenskap"),
		new ChatRoom("afrikaans-prayer", "Gebedsversoeke (AF)")
	];
}
