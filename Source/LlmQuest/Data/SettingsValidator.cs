using LlmQuest.Model;

namespace LlmQuest.Data;

public static class SettingsValidator
{
	public static void Validate(GameSettings? settings)
	{
		if (settings is null)
		{
			throw new InvalidDataException("Settings data is null.");
		}

		if (settings.Version != GameSettings.CurrentVersion)
		{
			throw new InvalidDataException(
				$"Unsupported settings version {settings.Version}; expected {GameSettings.CurrentVersion}.");
		}

		if (settings.MusicVolume < GameSettings.MinVolume || settings.MusicVolume > GameSettings.MaxVolume)
		{
			throw new InvalidDataException(
				$"Music volume must be between {GameSettings.MinVolume} and {GameSettings.MaxVolume}.");
		}

		if (settings.SfxVolume < GameSettings.MinVolume || settings.SfxVolume > GameSettings.MaxVolume)
		{
			throw new InvalidDataException(
				$"SFX volume must be between {GameSettings.MinVolume} and {GameSettings.MaxVolume}.");
		}
	}
}
