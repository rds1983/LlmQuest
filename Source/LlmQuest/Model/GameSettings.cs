namespace LlmQuest.Model;

public sealed class GameSettings
{
	public const int CurrentVersion = 1;

	public const int MinVolume = 0;

	public const int MaxVolume = 100;

	public const int VolumeStep = 10;

	public const int DefaultMusicVolume = 70;

	public const int DefaultSfxVolume = 80;

	public int Version { get; init; }

	public bool Fullscreen { get; init; }

	public int MusicVolume { get; init; } = DefaultMusicVolume;

	public int SfxVolume { get; init; } = DefaultSfxVolume;

	public static GameSettings CreateDefault()
	{
		return new GameSettings
		{
			Version = CurrentVersion,
			Fullscreen = false,
			MusicVolume = DefaultMusicVolume,
			SfxVolume = DefaultSfxVolume,
		};
	}
}
