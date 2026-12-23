using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class SettingsCodecTests
{
	[Fact]
	public void CreateDefault_ReturnsExpectedDefaults()
	{
		var settings = GameSettings.CreateDefault();

		Assert.Equal(GameSettings.CurrentVersion, settings.Version);
		Assert.False(settings.Fullscreen);
		Assert.Equal(GameSettings.DefaultMusicVolume, settings.MusicVolume);
		Assert.Equal(GameSettings.DefaultSfxVolume, settings.SfxVolume);
	}

	[Fact]
	public void SerializeThenDeserialize_RoundTripsAllFields()
	{
		var settings = new GameSettings
		{
			Version = GameSettings.CurrentVersion,
			Fullscreen = true,
			MusicVolume = 35,
			SfxVolume = 90,
		};

		var loaded = SettingsCodec.Deserialize(SettingsCodec.Serialize(settings));

		Assert.Equal(GameSettings.CurrentVersion, loaded.Version);
		Assert.True(loaded.Fullscreen);
		Assert.Equal(35, loaded.MusicVolume);
		Assert.Equal(90, loaded.SfxVolume);
	}

	[Fact]
	public void Serialize_WritesVersionedCamelCaseJson()
	{
		var json = SettingsCodec.Serialize(new GameSettings
		{
			Version = GameSettings.CurrentVersion,
			Fullscreen = true,
			MusicVolume = 35,
			SfxVolume = 90,
		});

		Assert.Contains("\"version\": 1", json);
		Assert.Contains("\"fullscreen\": true", json);
		Assert.Contains("\"musicVolume\": 35", json);
		Assert.Contains("\"sfxVolume\": 90", json);
	}

	[Fact]
	public void Validate_NullSettings_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() => SettingsValidator.Validate(null));
	}

	[Fact]
	public void Deserialize_MissingVolumes_UsesDefaults()
	{
		var loaded = SettingsCodec.Deserialize("""{"version":1}""");

		Assert.False(loaded.Fullscreen);
		Assert.Equal(GameSettings.DefaultMusicVolume, loaded.MusicVolume);
		Assert.Equal(GameSettings.DefaultSfxVolume, loaded.SfxVolume);
	}

	[Fact]
	public void Deserialize_MalformedJson_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() => SettingsCodec.Deserialize("{"));
	}

	[Fact]
	public void Deserialize_NullJson_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() => SettingsCodec.Deserialize("null"));
	}

	[Theory]
	[InlineData("""{"fullscreen":false,"musicVolume":70,"sfxVolume":80}""", "version")]
	[InlineData("""{"version":2,"fullscreen":false,"musicVolume":70,"sfxVolume":80}""", "version")]
	[InlineData("""{"version":1,"fullscreen":false,"musicVolume":-1,"sfxVolume":80}""", "volume")]
	[InlineData("""{"version":1,"fullscreen":false,"musicVolume":101,"sfxVolume":80}""", "volume")]
	[InlineData("""{"version":1,"fullscreen":false,"musicVolume":70,"sfxVolume":-1}""", "volume")]
	[InlineData("""{"version":1,"fullscreen":false,"musicVolume":70,"sfxVolume":101}""", "volume")]
	[InlineData("""{"version":1,"fullscreen":"loud","musicVolume":70,"sfxVolume":80}""", "Invalid settings JSON")]
	public void Deserialize_InvalidSettings_ThrowsInvalidDataException(string json, string expectedFragment)
	{
		var ex = Assert.Throws<InvalidDataException>(() => SettingsCodec.Deserialize(json));

		Assert.Contains(expectedFragment, ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void Serialize_InvalidSettings_ThrowsInvalidDataException()
	{
		var settings = new GameSettings
		{
			Version = GameSettings.CurrentVersion,
			Fullscreen = false,
			MusicVolume = 101,
			SfxVolume = 80,
		};

		Assert.Throws<InvalidDataException>(() => SettingsCodec.Serialize(settings));
	}

	[Fact]
	public void Validate_VolumeBounds_AllowsZeroAndHundred()
	{
		SettingsValidator.Validate(new GameSettings
		{
			Version = GameSettings.CurrentVersion,
			MusicVolume = GameSettings.MinVolume,
			SfxVolume = GameSettings.MaxVolume,
		});
	}
}
