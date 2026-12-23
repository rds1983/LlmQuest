using System.Globalization;
using LlmQuest.Audio;
using LlmQuest.Model;

namespace LlmQuest.Tests.Audio;

public class AudioManagerTests
{
	private sealed class FakeAudioBackend : IAudioBackend
	{
		public List<string> Calls { get; } = new();

		public bool Disposed { get; private set; }

		public void PlayMusic(string musicPath, float volume)
		{
			Calls.Add(FormatCall("play", musicPath, volume));
		}

		public void SetMusicVolume(float volume)
		{
			Calls.Add(FormatCall("volume", string.Empty, volume));
		}

		public void StopMusic()
		{
			Calls.Add("stop");
		}

		public void PlaySound(string soundPath, float volume)
		{
			Calls.Add(FormatCall("sfx", soundPath, volume));
		}

		public void Dispose()
		{
			Disposed = true;
		}

		private static string FormatCall(string kind, string target, float volume)
		{
			var formatted = volume.ToString("0.00", CultureInfo.InvariantCulture);
			return target.Length == 0 ? $"{kind}|{formatted}" : $"{kind}|{target}|{formatted}";
		}
	}

	private static GameSettings MakeSettings(int musicVolume = 70, int sfxVolume = 80)
	{
		return new GameSettings
		{
			Version = GameSettings.CurrentVersion,
			Fullscreen = false,
			MusicVolume = musicVolume,
			SfxVolume = sfxVolume,
		};
	}

	[Fact]
	public void Constructor_NullArguments_ThrowArgumentNullException()
	{
		Assert.Throws<ArgumentNullException>(() => new AudioManager(null!, MakeSettings()));
		Assert.Throws<ArgumentNullException>(() => new AudioManager(new FakeAudioBackend(), null!));
	}

	[Theory]
	[InlineData(0, 0f)]
	[InlineData(50, 0.5f)]
	[InlineData(100, 1f)]
	[InlineData(-10, 0f)]
	[InlineData(150, 1f)]
	public void ToScale_ClampsVolumePercent(int percent, float expected)
	{
		Assert.Equal(expected, AudioManager.ToScale(percent));
	}

	[Fact]
	public void GetSoundPath_MapsSoundId()
	{
		Assert.Equal("Sounds/pickup.wav", AudioManager.GetSoundPath(" pickup "));
		Assert.Throws<ArgumentException>(() => AudioManager.GetSoundPath(" "));
	}

	[Fact]
	public void PlayMusic_StartsSameAndDifferentMusicWithoutReplayingCurrentTrack()
	{
		var backend = new FakeAudioBackend();
		var manager = new AudioManager(backend, MakeSettings());

		manager.PlayMusic("Music/village-square.wav");
		Assert.Equal("Music/village-square.wav", manager.CurrentMusic);
		Assert.Equal(0.7f, manager.MusicVolume);
		Assert.Equal(new[] { "play|Music/village-square.wav|0.70" }, backend.Calls);

		manager.PlayMusic("Music/village-square.wav");
		Assert.Equal(new[] { "play|Music/village-square.wav|0.70", "volume|0.70" }, backend.Calls);

		manager.PlayMusic("Music/forest-path.wav");
		Assert.Equal("Music/forest-path.wav", manager.CurrentMusic);
		Assert.Equal("play|Music/forest-path.wav|0.70", backend.Calls[^1]);
	}

	[Fact]
	public void PlayMusic_EmptyOrNull_StopsCurrentMusic()
	{
		var backend = new FakeAudioBackend();
		var manager = new AudioManager(backend, MakeSettings());
		manager.PlayMusic("Music/title.wav");

		manager.PlayMusic(null);

		Assert.Null(manager.CurrentMusic);
		Assert.Equal("stop", backend.Calls[^1]);

		manager.PlayMusic(" ");
		Assert.Equal(2, backend.Calls.Count);
	}

	[Fact]
	public void StopMusic_StopsOnceAndIsIdempotent()
	{
		var backend = new FakeAudioBackend();
		var manager = new AudioManager(backend, MakeSettings());
		manager.PlayMusic("Music/title.wav");

		manager.StopMusic();
		manager.StopMusic();

		Assert.Null(manager.CurrentMusic);
		Assert.Equal(new[] { "play|Music/title.wav|0.70", "stop" }, backend.Calls);
	}

	[Fact]
	public void ApplySettings_UpdatesLiveMusicVolumeAndFutureSoundVolume()
	{
		var backend = new FakeAudioBackend();
		var manager = new AudioManager(backend, MakeSettings(musicVolume: 70, sfxVolume: 80));
		manager.PlayMusic("Music/title.wav");

		manager.ApplySettings(MakeSettings(musicVolume: 40, sfxVolume: 25));

		Assert.Equal(0.4f, manager.MusicVolume);
		Assert.Equal(0.25f, manager.SfxVolume);
		Assert.Equal("volume|0.40", backend.Calls[^1]);

		manager.PlaySound("pickup");
		Assert.Equal("sfx|Sounds/pickup.wav|0.25", backend.Calls[^1]);
	}

	[Fact]
	public void PlaySound_MapsSoundIdAndUsesSfxVolume()
	{
		var backend = new FakeAudioBackend();
		var manager = new AudioManager(backend, MakeSettings(sfxVolume: 80));

		manager.PlaySound("door-unlock");
		manager.PlaySound(" ");

		Assert.Equal(new[] { "sfx|Sounds/door-unlock.wav|0.80" }, backend.Calls);
	}

	[Fact]
	public void Dispose_ClearsMusicAndDisposesBackend()
	{
		var backend = new FakeAudioBackend();
		var manager = new AudioManager(backend, MakeSettings());
		manager.PlayMusic("Music/title.wav");

		manager.Dispose();

		Assert.Null(manager.CurrentMusic);
		Assert.True(backend.Disposed);
	}

	[Fact]
	public void ApplySettings_NullSettings_ThrowsArgumentNullException()
	{
		var manager = new AudioManager(new FakeAudioBackend(), MakeSettings());

		Assert.Throws<ArgumentNullException>(() => manager.ApplySettings(null!));
	}
}
