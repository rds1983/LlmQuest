using LlmQuest.Model;

namespace LlmQuest.Audio;

public sealed class AudioManager : IDisposable
{
	private readonly IAudioBackend _backend;
	private GameSettings _settings;

	public AudioManager(IAudioBackend backend, GameSettings settings)
	{
		ArgumentNullException.ThrowIfNull(backend);
		ArgumentNullException.ThrowIfNull(settings);

		_backend = backend;
		_settings = settings;
	}

	public string? CurrentMusic { get; private set; }

	public float MusicVolume => ToScale(_settings.MusicVolume);

	public float SfxVolume => ToScale(_settings.SfxVolume);

	public static float ToScale(int volumePercent)
	{
		return Math.Clamp(volumePercent, GameSettings.MinVolume, GameSettings.MaxVolume) / (float)GameSettings.MaxVolume;
	}

	public static string GetSoundPath(string soundId)
	{
		if (string.IsNullOrWhiteSpace(soundId))
		{
			throw new ArgumentException("Sound id must not be empty.", nameof(soundId));
		}

		return $"Sounds/{soundId.Trim()}.wav";
	}

	public void ApplySettings(GameSettings settings)
	{
		ArgumentNullException.ThrowIfNull(settings);
		_settings = settings;
		_backend.SetMusicVolume(MusicVolume);
	}

	public void PlayMusic(string? musicPath)
	{
		if (string.IsNullOrWhiteSpace(musicPath))
		{
			StopMusic();
			return;
		}

		if (string.Equals(CurrentMusic, musicPath, StringComparison.OrdinalIgnoreCase))
		{
			_backend.SetMusicVolume(MusicVolume);
			return;
		}

		CurrentMusic = musicPath;
		_backend.PlayMusic(musicPath, MusicVolume);
	}

	public void StopMusic()
	{
		if (CurrentMusic is null)
		{
			return;
		}

		CurrentMusic = null;
		_backend.StopMusic();
	}

	public void PlaySound(string soundId)
	{
		if (string.IsNullOrWhiteSpace(soundId))
		{
			return;
		}

		_backend.PlaySound(GetSoundPath(soundId), SfxVolume);
	}

	public void Dispose()
	{
		CurrentMusic = null;
		_backend.Dispose();
	}
}
