using LlmQuest.Data;

namespace LlmQuest.Tests.Data;

public class ShopLoaderTests : IDisposable
{
	private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"LlmQuestShopTests-{Guid.NewGuid():N}");

	public ShopLoaderTests()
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

	private const string ValidShopJson =
		"""{"id":"market","name":"Market","description":"Wares.","stock":[{"itemId":"healing-herb","buyPrice":8,"sellPrice":3},{"itemId":"trail-ration","buyPrice":5,"sellPrice":2}]}""";

	[Fact]
	public void Parse_ValidJson_ReturnsShop()
	{
		var shop = ShopLoader.Parse(ValidShopJson);

		Assert.Equal("market", shop.Id);
		Assert.Equal("Market", shop.Name);
		Assert.Equal("Wares.", shop.Description);
		Assert.Equal(2, shop.Stock.Count);
		Assert.Equal("healing-herb", shop.Stock[0].ItemId);
		Assert.Equal(8, shop.Stock[0].BuyPrice);
		Assert.Equal(3, shop.Stock[0].SellPrice);
		Assert.Equal("trail-ration", shop.Stock[1].ItemId);
	}

	[Fact]
	public void Parse_AllowsCaseInsensitiveNamesCommentsAndTrailingCommas()
	{
		var shop = ShopLoader.Parse(
			"""
			{
			  // shop data
			  "ID": "market",
			  "Name": "Market",
			  "Description": "Wares.",
			  "Stock": [
				{ "ItemId": "healing-herb", "BuyPrice": 8, "SellPrice": 0 },
			  ],
			}
			""");

		Assert.Equal("market", shop.Id);
		Assert.Equal(0, shop.Stock[0].SellPrice);
	}

	[Theory]
	[InlineData("""{"name":"Market","description":"Wares.","stock":[{"itemId":"a","buyPrice":1,"sellPrice":0}]}""", "id")]
	[InlineData("""{"id":"market","description":"Wares.","stock":[{"itemId":"a","buyPrice":1,"sellPrice":0}]}""", "name")]
	[InlineData("""{"id":"market","name":"Market","stock":[{"itemId":"a","buyPrice":1,"sellPrice":0}]}""", "description")]
	public void Parse_MissingRequiredField_ThrowsInvalidDataException(string json, string field)
	{
		var ex = Assert.Throws<InvalidDataException>(() => ShopLoader.Parse(json));

		Assert.Contains(field, ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Theory]
	[InlineData("""{"id":"s","name":"S","description":"D","stock":null}""", "stock")]
	[InlineData("""{"id":"s","name":"S","description":"D","stock":[]}""", "at least one")]
	[InlineData("""{"id":"s","name":"S","description":"D","stock":[null]}""", "null stock entry")]
	[InlineData("""{"id":"s","name":"S","description":"D","stock":[{"buyPrice":1,"sellPrice":0}]}""", "itemId")]
	[InlineData("""{"id":"s","name":"S","description":"D","stock":[{"itemId":"a","buyPrice":0,"sellPrice":0}]}""", "buyPrice")]
	[InlineData("""{"id":"s","name":"S","description":"D","stock":[{"itemId":"a","buyPrice":1,"sellPrice":-1}]}""", "sellPrice")]
	[InlineData("""{"id":"s","name":"S","description":"D","stock":[{"itemId":"a","buyPrice":2,"sellPrice":3}]}""", "exceed")]
	[InlineData("""{"id":"s","name":"S","description":"D","stock":[{"itemId":"a","buyPrice":5,"sellPrice":2},{"itemId":"A","buyPrice":5,"sellPrice":2}]}""", "duplicate")]
	public void Parse_InvalidStock_ThrowsInvalidDataException(string json, string expected)
	{
		var ex = Assert.Throws<InvalidDataException>(() => ShopLoader.Parse(json));

		Assert.Contains(expected, ex.Message, StringComparison.OrdinalIgnoreCase);
	}

	[Fact]
	public void Parse_MalformedOrEmptyJson_ThrowsInvalidDataException()
	{
		Assert.Throws<InvalidDataException>(() => ShopLoader.Parse("{"));
		Assert.Throws<InvalidDataException>(() => ShopLoader.Parse("null"));
	}

	[Fact]
	public void LoadDirectory_LoadsInOrderAndRejectsDuplicates()
	{
		File.WriteAllText(Path.Combine(_tempDirectory, "b.json"), ValidShopJson.Replace("\"market\"", "\"second\""));
		File.WriteAllText(Path.Combine(_tempDirectory, "a.json"), ValidShopJson.Replace("\"market\"", "\"first\""));

		var shops = ShopLoader.LoadDirectory(_tempDirectory);

		Assert.Equal(new[] { "first", "second" }, shops.Select(shop => shop.Id).ToArray());

		File.WriteAllText(Path.Combine(_tempDirectory, "c.json"), ValidShopJson.Replace("\"market\"", "\"FIRST\""));

		Assert.Throws<InvalidDataException>(() => ShopLoader.LoadDirectory(_tempDirectory));
	}

	[Fact]
	public void LoadDirectory_MissingDirectory_ThrowsDirectoryNotFoundException()
	{
		Assert.Throws<DirectoryNotFoundException>(() =>
			ShopLoader.LoadDirectory(Path.Combine(_tempDirectory, "missing")));
	}

	[Fact]
	public void ShippedShops_LoadWithExpectedStock()
	{
		var directory = Path.Combine(AppContext.BaseDirectory, "TestData", "GameJson", "Shops");

		var shop = ShopLoader.LoadDirectory(directory).Single(s => s.Id == "village-market");

		var herb = shop.Stock.Single(e => e.ItemId == "healing-herb");
		Assert.Equal(8, herb.BuyPrice);
		Assert.Equal(3, herb.SellPrice);
		var ration = shop.Stock.Single(e => e.ItemId == "trail-ration");
		Assert.Equal(5, ration.BuyPrice);
		Assert.Equal(2, ration.SellPrice);
		var charm = shop.Stock.Single(e => e.ItemId == "lucky-charm");
		Assert.Equal(20, charm.BuyPrice);
		Assert.Equal(8, charm.SellPrice);
	}
}
