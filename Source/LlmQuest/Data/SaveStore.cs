using System.Text;
using LlmQuest.Model;

namespace LlmQuest.Data;

public sealed class SaveStore
{
	public const int MaxNameLength = 60;

	private const string Extension = ".json";
	private const string InvalidNameCharacters = "<>:\"/\\|?*";

	private readonly string _directory;

	public SaveStore(string directory)
	{
		if (string.IsNullOrWhiteSpace(directory))
		{
			throw new ArgumentException("Directory must not be empty.", nameof(directory));
		}

		_directory = directory;
	}

	public string SaveDirectory => _directory;

	public static string NormalizeName(string? name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return string.Empty;
		}

		return string.Join(' ', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
	}

	public static bool TryValidateName(string? name, out string? error)
	{
		var normalized = NormalizeName(name);
		if (normalized.Length == 0)
		{
			error = "Save name is required.";
			return false;
		}

		if (normalized.Length > MaxNameLength)
		{
			error = $"Save name must be at most {MaxNameLength} characters.";
			return false;
		}

		if (normalized is "." or ".." || normalized.EndsWith('.'))
		{
			error = "Save name cannot be empty or end with a period.";
			return false;
		}

		if (normalized.Any(character => character < 32 || InvalidNameCharacters.Contains(character)))
		{
			error = "Save name contains invalid characters.";
			return false;
		}

		error = null;
		return true;
	}

	public string NextAvailableName()
	{
		var existing = new HashSet<string>(ListSlots().Select(slot => slot.Name), StringComparer.OrdinalIgnoreCase);
		for (var i = 1; ; i++)
		{
			var candidate = $"Save {i}";
			if (!existing.Contains(candidate))
			{
				return candidate;
			}
		}
	}

	public bool Exists(string name)
	{
		var normalized = NormalizeName(name);
		if (!TryValidateName(normalized, out _))
		{
			return false;
		}

		return File.Exists(GetFilePath(normalized));
	}

	public void Save(string name, SaveGame save)
	{
		ArgumentNullException.ThrowIfNull(save);

		var normalized = NormalizeName(name);
		if (!TryValidateName(normalized, out var error))
		{
			throw new ArgumentException(error, nameof(name));
		}

		var json = SaveCodec.Serialize(save);
		Directory.CreateDirectory(_directory);
		var path = GetFilePath(normalized);
		var tempPath = path + ".tmp";
		try
		{
			File.WriteAllText(tempPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			File.Move(tempPath, path, overwrite: true);
		}
		finally
		{
			if (File.Exists(tempPath))
			{
				File.Delete(tempPath);
			}
		}
	}

	public bool Delete(string name)
	{
		var normalized = NormalizeName(name);
		if (!TryValidateName(normalized, out _))
		{
			return false;
		}

		var path = GetFilePath(normalized);
		if (!File.Exists(path))
		{
			return false;
		}

		File.Delete(path);
		return true;
	}

	public bool TryLoad(string name, out SaveGame? save, out string? error)
	{
		save = null;

		var normalized = NormalizeName(name);
		if (!TryValidateName(normalized, out error))
		{
			return false;
		}

		var path = GetFilePath(normalized);
		if (!File.Exists(path))
		{
			error = $"Save '{normalized}' was not found.";
			return false;
		}

		try
		{
			save = SaveCodec.Deserialize(File.ReadAllText(path));
			error = null;
			return true;
		}
		catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
		{
			error = ex.Message;
			return false;
		}
	}

	public SaveGame Load(string name)
	{
		if (!TryLoad(name, out var save, out var error))
		{
			throw new InvalidDataException(error ?? $"Unable to load save '{name}'.");
		}

		return save!;
	}

	public IReadOnlyList<SaveSlot> ListSlots()
	{
		var slots = new List<SaveSlot>();
		if (!Directory.Exists(_directory))
		{
			return slots;
		}

		foreach (var path in Directory.EnumerateFiles(_directory, "*.json").OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
		{
			var name = Path.GetFileNameWithoutExtension(path);
			SaveGame? save = null;
			string? error = null;
			try
			{
				save = SaveCodec.Deserialize(File.ReadAllText(path));
			}
			catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
			{
				error = ex.Message;
			}

			slots.Add(new SaveSlot(name, save?.SavedAt, save, error));
		}

		return slots
			.OrderByDescending(slot => slot.IsReadable)
			.ThenByDescending(slot => slot.SavedAt ?? DateTimeOffset.MinValue)
			.ThenBy(slot => slot.Name, StringComparer.OrdinalIgnoreCase)
			.ToList();
	}

	public SaveSlot? GetLatestReadable()
	{
		return ListSlots().FirstOrDefault(slot => slot.IsReadable);
	}

	private string GetFilePath(string normalizedName)
	{
		return Path.Combine(_directory, normalizedName + Extension);
	}
}
