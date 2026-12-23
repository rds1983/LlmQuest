using System.Text;
using LlmQuest.Model;

namespace LlmQuest.Data;

public sealed class SettingsStore
{
	private readonly string _filePath;

	public SettingsStore(string filePath)
	{
		if (string.IsNullOrWhiteSpace(filePath))
		{
			throw new ArgumentException("Settings path must not be empty.", nameof(filePath));
		}

		_filePath = filePath;
	}

	public string FilePath => _filePath;

	public GameSettings Load()
	{
		return TryLoad(out var settings, out _) ? settings : GameSettings.CreateDefault();
	}

	public bool TryLoad(out GameSettings settings, out string? error)
	{
		settings = GameSettings.CreateDefault();
		if (!File.Exists(_filePath))
		{
			error = $"Settings file '{_filePath}' was not found.";
			return false;
		}

		try
		{
			settings = SettingsCodec.Deserialize(File.ReadAllText(_filePath));
			error = null;
			return true;
		}
		catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
		{
			error = ex.Message;
			return false;
		}
	}

	public void Save(GameSettings settings)
	{
		ArgumentNullException.ThrowIfNull(settings);

		var json = SettingsCodec.Serialize(settings);
		var directory = Path.GetDirectoryName(_filePath);
		if (!string.IsNullOrEmpty(directory))
		{
			Directory.CreateDirectory(directory);
		}

		var tempPath = _filePath + ".tmp";
		try
		{
			File.WriteAllText(tempPath, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			File.Move(tempPath, _filePath, overwrite: true);
		}
		finally
		{
			if (File.Exists(tempPath))
			{
				File.Delete(tempPath);
			}
		}
	}
}
