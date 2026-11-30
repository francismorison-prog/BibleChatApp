namespace BibleChatApp.Models;

public record BibleTranslation(string Code, string Name)
{
	public static IReadOnlyList<BibleTranslation> AvailableTranslations { get; } =
	[
		new("web", "WEB (World English Bible)"),
		new("kjv", "KJV (King James Version)"),
		new("asv", "ASV (American Standard Version)"),
		new("bbe", "BBE (Bible in Basic English)"),
		new("bsb", "BSB (Berean Standard Bible)"),
		new("darby", "DARBY (Darby Bible)")
	];
}

