using AssetManagementBase;
using Microsoft.Xna.Framework.Audio;

namespace LlmQuest.Audio;

public sealed class MonoGameAudioBackend : IAudioBackend
{
	private readonly AssetManager _assets;
	private readonly TextWriter? _log;
	private SoundEffectInstance? _musicInstance;
	private string? _currentMusicPath;
	private float _musicVolume = 1f;

	public MonoGameAudioBackend(AssetManager assets, TextWriter? log = null)
	{
		ArgumentNullException.ThrowIfNull(assets);
		_assets = assets;
		_log = log;
	}

	public void PlayMusic(string musicPath, float volume)
	{
		volume = Math.Clamp(volume, 0f, 1f);
		if (_musicInstance is not null && string.Equals(_currentMusicPath, musicPath, StringComparison.OrdinalIgnoreCase))
		{
			SetMusicVolume(volume);
			return;
		}

		StopMusic();
		var effect = LoadEffect(musicPath);
		if (effect is null)
		{
			_musicVolume = volume;
			return;
		}

		_musicInstance = effect.CreateInstance();
		_musicInstance.IsLooped = true;
		_musicInstance.Volume = volume;
		_musicVolume = volume;
		_musicInstance.Play();
		_currentMusicPath = musicPath;
		_log?.WriteLine($"music play {musicPath} volume={volume:0.00}");
	}

	public void SetMusicVolume(float volume)
	{
		_musicVolume = Math.Clamp(volume, 0f, 1f);
		if (_musicInstance is not null)
		{
			_musicInstance.Volume = _musicVolume;
		}

		_log?.WriteLine($"music volume {_musicVolume:0.00}");
	}

	public void StopMusic()
	{
		var wasPlaying = _musicInstance is not null || _currentMusicPath is not null;
		if (_musicInstance is not null)
		{
			_musicInstance.Stop();
			_musicInstance.Dispose();
			_musicInstance = null;
		}

		_currentMusicPath = null;
		if (wasPlaying)
		{
			_log?.WriteLine("music stop");
		}
	}

	public void PlaySound(string soundPath, float volume)
	{
		var effect = LoadEffect(soundPath);
		if (effect is null)
		{
			return;
		}

		var clamped = Math.Clamp(volume, 0f, 1f);
		effect.Play(clamped, 0f, 0f);
		_log?.WriteLine($"sfx {soundPath} volume={clamped:0.00}");
	}

	public void Dispose()
	{
		StopMusic();
	}

	private SoundEffect? LoadEffect(string relativePath)
	{
		try
		{
			return _assets.LoadSoundEffect(relativePath);
		}
		catch (Exception)
		{
			return null;
		}
	}
}
