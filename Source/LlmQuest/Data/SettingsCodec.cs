using System.Text.Json;
using LlmQuest.Model;

namespace LlmQuest.Data;

public static class SettingsCodec
{
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
		PropertyNameCaseInsensitive = true,
		ReadCommentHandling = JsonCommentHandling.Skip,
		AllowTrailingCommas = true,
		WriteIndented = true,
	};

	public static string Serialize(GameSettings settings)
	{
		ArgumentNullException.ThrowIfNull(settings);
		SettingsValidator.Validate(settings);
		return JsonSerializer.Serialize(settings, JsonOptions);
	}

	public static GameSettings Deserialize(string json)
	{
		ArgumentNullException.ThrowIfNull(json);

		GameSettings? settings;
		try
		{
			settings = JsonSerializer.Deserialize<GameSettings>(json, JsonOptions);
		}
		catch (JsonException ex)
		{
			throw new InvalidDataException($"Invalid settings JSON: {ex.Message}", ex);
		}
		catch (NotSupportedException ex)
		{
			throw new InvalidDataException($"Invalid settings JSON: {ex.Message}", ex);
		}

		if (settings is null)
		{
			throw new InvalidDataException("Settings JSON is empty.");
		}

		SettingsValidator.Validate(settings);
		return settings;
	}
}
