namespace LlmQuest.Data;

public sealed class AudioCatalog
{
	private readonly HashSet<string> _musicPaths;
	private readonly HashSet<string> _soundIds;

	public AudioCatalog(IEnumerable<string> musicPaths, IEnumerable<string> soundIds)
	{
		ArgumentNullException.ThrowIfNull(musicPaths);
		ArgumentNullException.ThrowIfNull(soundIds);

		_musicPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (var musicPath in musicPaths)
		{
			if (string.IsNullOrWhiteSpace(musicPath))
			{
				throw new ArgumentException("Music path must not be empty.", nameof(musicPaths));
			}

			_musicPaths.Add(NormalizeMusicPath(musicPath));
		}

		_soundIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (var soundId in soundIds)
		{
			if (string.IsNullOrWhiteSpace(soundId))
			{
				throw new ArgumentException("Sound id must not be empty.", nameof(soundIds));
			}

			_soundIds.Add(soundId.Trim());
		}
	}

	public IReadOnlyCollection<string> MusicPaths => _musicPaths;

	public IReadOnlyCollection<string> SoundIds => _soundIds;

	public static AudioCatalog Scan(string assetsRoot)
	{
		if (string.IsNullOrWhiteSpace(assetsRoot))
		{
			throw new ArgumentException("Assets root must not be empty.", nameof(assetsRoot));
		}

		var music = new List<string>();
		var musicDirectory = Path.Combine(assetsRoot, "Music");
		if (Directory.Exists(musicDirectory))
		{
			foreach (var path in Directory.EnumerateFiles(musicDirectory, "*.wav").OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
			{
				music.Add("Music/" + Path.GetFileName(path));
			}
		}

		var sounds = new List<string>();
		var soundsDirectory = Path.Combine(assetsRoot, "Sounds");
		if (Directory.Exists(soundsDirectory))
		{
			foreach (var path in Directory.EnumerateFiles(soundsDirectory, "*.wav").OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
			{
				sounds.Add(Path.GetFileNameWithoutExtension(path));
			}
		}

		return new AudioCatalog(music, sounds);
	}

	public bool HasMusic(string? musicPath)
	{
		return !string.IsNullOrWhiteSpace(musicPath) && _musicPaths.Contains(NormalizeMusicPath(musicPath));
	}

	public bool HasSound(string? soundId)
	{
		return !string.IsNullOrWhiteSpace(soundId) && _soundIds.Contains(soundId.Trim());
	}

	private static string NormalizeMusicPath(string musicPath)
	{
		return musicPath.Trim().Replace('\\', '/');
	}
}
