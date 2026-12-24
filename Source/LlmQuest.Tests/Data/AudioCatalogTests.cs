using LlmQuest.Data;

namespace LlmQuest.Tests.Data;

public class AudioCatalogTests : IDisposable
{
	private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"LlmQuestAudioTests-{Guid.NewGuid():N}");

	public AudioCatalogTests()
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

	[Fact]
	public void Constructor_NormalizesMusicPathsAndSoundIds()
	{
		var catalog = new AudioCatalog(
			new[] { " Music/village-square.wav ", "Music\\forest-path.wav" },
			new[] { " pickup ", "door-unlock" });

		Assert.True(catalog.HasMusic("music/VILLAGE-SQUARE.wav"));
		Assert.True(catalog.HasMusic("Music\\forest-path.wav"));
		Assert.True(catalog.HasSound("PICKUP"));
		Assert.True(catalog.HasSound("door-unlock"));
		Assert.False(catalog.HasMusic("Music/missing.wav"));
		Assert.False(catalog.HasSound("missing"));
		Assert.False(catalog.HasMusic(" "));
		Assert.False(catalog.HasMusic(null));
		Assert.False(catalog.HasSound(null));
		Assert.Contains("Music/forest-path.wav", catalog.MusicPaths);
		Assert.Contains("pickup", catalog.SoundIds);
	}

	[Fact]
	public void Constructor_EmptyEntries_ThrowArgumentException()
	{
		Assert.Throws<ArgumentException>(() => new AudioCatalog(new[] { " " }, Array.Empty<string>()));
		Assert.Throws<ArgumentException>(() => new AudioCatalog(Array.Empty<string>(), new[] { "" }));
	}

	[Fact]
	public void Scan_FindsMusicAndSoundWavFilesAndIgnoresOtherFiles()
	{
		var musicDirectory = Path.Combine(_tempDirectory, "Music");
		var soundsDirectory = Path.Combine(_tempDirectory, "Sounds");
		Directory.CreateDirectory(musicDirectory);
		Directory.CreateDirectory(soundsDirectory);
		File.WriteAllBytes(Path.Combine(musicDirectory, "village.wav"), new byte[] { 1 });
		File.WriteAllBytes(Path.Combine(musicDirectory, "forest.wav"), new byte[] { 2 });
		File.WriteAllText(Path.Combine(musicDirectory, "notes.txt"), "ignore");
		File.WriteAllBytes(Path.Combine(soundsDirectory, "pickup.wav"), new byte[] { 3 });
		File.WriteAllBytes(Path.Combine(soundsDirectory, "fire-pop.wav"), new byte[] { 4 });

		var catalog = AudioCatalog.Scan(_tempDirectory);

		Assert.Equal(
			new[] { "Music/forest.wav", "Music/village.wav" },
			catalog.MusicPaths.OrderBy(path => path).ToArray());
		Assert.Equal(
			new[] { "fire-pop", "pickup" },
			catalog.SoundIds.OrderBy(id => id).ToArray());
	}

	[Fact]
	public void Scan_MissingFolders_ReturnsEmptyCatalog()
	{
		var catalog = AudioCatalog.Scan(_tempDirectory);

		Assert.Empty(catalog.MusicPaths);
		Assert.Empty(catalog.SoundIds);
	}

	[Fact]
	public void Scan_EmptyRoot_ThrowsArgumentException()
	{
		Assert.Throws<ArgumentException>(() => AudioCatalog.Scan(" "));
	}

	[Fact]
	public void ShippedAudioAssets_SatisfyShippedDataReferences()
	{
		var testData = Path.Combine(AppContext.BaseDirectory, "TestData");
		var catalog = AudioCatalog.Scan(Path.Combine(testData, "Audio"));

		Assert.Contains("Music/title.wav", catalog.MusicPaths);
		Assert.Contains("Music/village-square.wav", catalog.MusicPaths);
		Assert.Contains("Music/forest-path.wav", catalog.MusicPaths);
		Assert.Contains("Music/cottage-interior.wav", catalog.MusicPaths);
		Assert.Contains("pickup", catalog.SoundIds);
		Assert.Contains("door-unlock", catalog.SoundIds);
		Assert.Contains("fire-pop", catalog.SoundIds);
		Assert.Contains("coin", catalog.SoundIds);

		var jsonRoot = Path.Combine(testData, "GameJson");
		var locations = LocationLoader.LoadDirectory(Path.Combine(jsonRoot, "Locations"));
		var items = ItemLoader.LoadDirectory(Path.Combine(jsonRoot, "Items"));
		var quests = QuestLoader.LoadDirectory(Path.Combine(jsonRoot, "Quests"));
		var dialogues = DialogueLoader.LoadDirectory(Path.Combine(jsonRoot, "Dialogues"));

		GameDataValidator.Validate(locations, items, quests, dialogues, catalog);
	}
}
