using System.Text.Json;
using LlmQuest.Model;

namespace LlmQuest.Data;

public static class ShopLoader
{
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNameCaseInsensitive = true,
		ReadCommentHandling = JsonCommentHandling.Skip,
		AllowTrailingCommas = true,
	};

	public static Shop Parse(string json)
	{
		ArgumentNullException.ThrowIfNull(json);

		Shop? shop;
		try
		{
			shop = JsonSerializer.Deserialize<Shop>(json, JsonOptions);
		}
		catch (JsonException ex)
		{
			throw new InvalidDataException($"Invalid shop JSON: {ex.Message}", ex);
		}

		if (shop is null)
		{
			throw new InvalidDataException("Shop JSON is empty.");
		}

		Validate(shop);
		return shop;
	}

	public static Shop LoadFile(string path)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			throw new ArgumentException("Path must not be empty.", nameof(path));
		}

		try
		{
			return Parse(File.ReadAllText(path));
		}
		catch (InvalidDataException ex)
		{
			throw new InvalidDataException($"Shop file '{path}' is invalid: {ex.Message}", ex);
		}
	}

	public static IReadOnlyList<Shop> LoadDirectory(string directory)
	{
		if (string.IsNullOrWhiteSpace(directory))
		{
			throw new ArgumentException("Directory must not be empty.", nameof(directory));
		}

		if (!Directory.Exists(directory))
		{
			throw new DirectoryNotFoundException($"Shops directory not found: '{directory}'.");
		}

		var shops = new List<Shop>();
		var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (var path in Directory.EnumerateFiles(directory, "*.json").OrderBy(p => p, StringComparer.OrdinalIgnoreCase))
		{
			var shop = LoadFile(path);
			if (!ids.Add(shop.Id))
			{
				throw new InvalidDataException($"Shop file '{path}' has duplicate id '{shop.Id}'.");
			}

			shops.Add(shop);
		}

		return shops;
	}

	private static void Validate(Shop shop)
	{
		var missingFields = new List<string>();
		if (string.IsNullOrWhiteSpace(shop.Id))
		{
			missingFields.Add("id");
		}

		if (string.IsNullOrWhiteSpace(shop.Name))
		{
			missingFields.Add("name");
		}

		if (string.IsNullOrWhiteSpace(shop.Description))
		{
			missingFields.Add("description");
		}

		if (missingFields.Count > 0)
		{
			throw new InvalidDataException($"Shop is missing required field(s): {string.Join(", ", missingFields)}.");
		}

		if (shop.Stock is null)
		{
			throw new InvalidDataException($"Shop '{shop.Id}' has invalid 'stock' (expected an array).");
		}

		if (shop.Stock.Count == 0)
		{
			throw new InvalidDataException($"Shop '{shop.Id}' 'stock' must contain at least one entry.");
		}

		var itemIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		for (var i = 0; i < shop.Stock.Count; i++)
		{
			var entry = shop.Stock[i];
			if (entry is null)
			{
				throw new InvalidDataException($"Shop '{shop.Id}' contains a null stock entry at index {i}.");
			}

			if (string.IsNullOrWhiteSpace(entry.ItemId))
			{
				throw new InvalidDataException($"Shop '{shop.Id}' stock entry {i} is missing required field 'itemId'.");
			}

			if (entry.BuyPrice < 1)
			{
				throw new InvalidDataException($"Shop '{shop.Id}' stock entry '{entry.ItemId}' buyPrice must be at least 1.");
			}

			if (entry.SellPrice < 0)
			{
				throw new InvalidDataException($"Shop '{shop.Id}' stock entry '{entry.ItemId}' sellPrice must be non-negative.");
			}

			if (entry.SellPrice > entry.BuyPrice)
			{
				throw new InvalidDataException($"Shop '{shop.Id}' stock entry '{entry.ItemId}' sellPrice must not exceed buyPrice.");
			}

			if (!itemIds.Add(entry.ItemId))
			{
				throw new InvalidDataException($"Shop '{shop.Id}' has duplicate stock item '{entry.ItemId}'.");
			}
		}
	}
}
