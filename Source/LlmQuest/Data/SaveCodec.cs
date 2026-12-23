using System.Text.Json;
using System.Text.Json.Serialization;
using LlmQuest.Model;

namespace LlmQuest.Data;

public static class SaveCodec
{
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
		PropertyNameCaseInsensitive = true,
		ReadCommentHandling = JsonCommentHandling.Skip,
		AllowTrailingCommas = true,
		WriteIndented = true,
		Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
	};

	public static string Serialize(SaveGame save)
	{
		ArgumentNullException.ThrowIfNull(save);
		SaveGameValidator.Validate(save);
		return JsonSerializer.Serialize(save, JsonOptions);
	}

	public static SaveGame Deserialize(string json)
	{
		ArgumentNullException.ThrowIfNull(json);

		SaveGame? save;
		try
		{
			save = JsonSerializer.Deserialize<SaveGame>(json, JsonOptions);
		}
		catch (JsonException ex)
		{
			throw new InvalidDataException($"Invalid save JSON: {ex.Message}", ex);
		}
		catch (NotSupportedException ex)
		{
			throw new InvalidDataException($"Invalid save JSON: {ex.Message}", ex);
		}

		if (save is null)
		{
			throw new InvalidDataException("Save JSON is empty.");
		}

		SaveGameValidator.Validate(save);
		return save;
	}
}
