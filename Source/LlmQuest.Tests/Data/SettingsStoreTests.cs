using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class SettingsStoreTests : IDisposable
{
	private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"LlmQuestSettingsTests-{Guid.NewGuid():N}");

	public SettingsStoreTests()
	{
		Directory.CreateDirectory(_tempDirectory);
	}

	public void Dispose()
	{
		if (Directory.Exists(_tempDirectory))
		{
			Directory.Delete(_tempDirectory, recursive: true);
		}
	}

	private string SettingsPath => Path.Combine(_tempDirectory, "settings.json");

	private static GameSettings MakeSettings(bool fullscreen = false, int music = 35, int sfx = 90)
	{
		return new GameSettings
		{
			Version = GameSettings.CurrentVersion,
			Fullscreen = fullscreen,
			MusicVolume = music,
			SfxVolume = sfx,
		};
	}

	[Fact]
	public void Constructor_EmptyPath_ThrowsArgumentException()
	{
		Assert.Throws<ArgumentException>(() => new SettingsStore(string.Empty));
	}

	[Fact]
	public void Load_MissingFile_ReturnsDefaults()
	{
		var store = new SettingsStore(SettingsPath);

		var settings = store.Load();

		Assert.Equal(GameSettings.CurrentVersion, settings.Version);
		Assert.False(settings.Fullscreen);
		Assert.Equal(GameSettings.DefaultMusicVolume, settings.MusicVolume);
		Assert.Equal(GameSettings.DefaultSfxVolume, settings.SfxVolume);
		Assert.False(store.TryLoad(out _, out var error));
		Assert.Contains("not found", error);
	}

	[Fact]
	public void SaveThenLoad_RoundTripsAndCreatesParentDirectory()
	{
		var path = Path.Combine(_tempDirectory, "nested", "settings.json");
		var store = new SettingsStore(path);
		var settings = MakeSettings(fullscreen: true, music: 0, sfx: 100);

		store.Save(settings);

		Assert.True(File.Exists(path));
		Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(path)!, "*.tmp"));
		Assert.True(store.TryLoad(out var loaded, out var error));
		Assert.Null(error);
		Assert.True(loaded.Fullscreen);
		Assert.Equal(0, loaded.MusicVolume);
		Assert.Equal(100, loaded.SfxVolume);
		Assert.Equal(loaded.Version, store.Load().Version);
	}

	[Fact]
	public void Save_OverwritesExistingSettings()
	{
		var store = new SettingsStore(SettingsPath);

		store.Save(MakeSettings(fullscreen: false, music: 70, sfx: 80));
		store.Save(MakeSettings(fullscreen: true, music: 40, sfx: 20));

		var loaded = store.Load();
		Assert.True(loaded.Fullscreen);
		Assert.Equal(40, loaded.MusicVolume);
		Assert.Equal(20, loaded.SfxVolume);
	}

	[Fact]
	public void Save_InvalidSettings_ThrowsAndWritesNothing()
	{
		var path = Path.Combine(_tempDirectory, "invalid", "settings.json");
		var store = new SettingsStore(path);
		var invalid = new GameSettings
		{
			Version = GameSettings.CurrentVersion,
			MusicVolume = -1,
		};

		Assert.Throws<InvalidDataException>(() => store.Save(invalid));
		Assert.False(Directory.Exists(Path.GetDirectoryName(path)!));
	}

	[Fact]
	public void Load_CorruptFile_FallsBackToDefaults()
	{
		File.WriteAllText(SettingsPath, "{");
		var store = new SettingsStore(SettingsPath);

		var loaded = store.Load();

		Assert.Equal(GameSettings.DefaultMusicVolume, loaded.MusicVolume);
		Assert.Equal(GameSettings.DefaultSfxVolume, loaded.SfxVolume);
		Assert.False(store.TryLoad(out _, out var error));
		Assert.Contains("Invalid settings JSON", error);
	}

	[Fact]
	public void Load_UnsupportedVersion_FallsBackToDefaults()
	{
		File.WriteAllText(SettingsPath, """{"version":2,"fullscreen":true,"musicVolume":10,"sfxVolume":20}""");
		var store = new SettingsStore(SettingsPath);

		var loaded = store.Load();

		Assert.False(loaded.Fullscreen);
		Assert.Equal(GameSettings.DefaultMusicVolume, loaded.MusicVolume);
		Assert.Equal(GameSettings.DefaultSfxVolume, loaded.SfxVolume);
		Assert.False(store.TryLoad(out _, out var error));
		Assert.Contains("version", error);
	}

	[Fact]
	public void Save_LeavesNoTempFile()
	{
		var store = new SettingsStore(SettingsPath);

		store.Save(MakeSettings());

		Assert.Empty(Directory.GetFiles(_tempDirectory, "*.tmp"));
	}
}
