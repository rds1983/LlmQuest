using LlmQuest.Data;
using LlmQuest.Model;

namespace LlmQuest.Tests.Data;

public class LocationCatalogTests
{
    private static Location MakeLocation(string id)
    {
        return new Location
        {
            Id = id,
            Name = id,
            Background = "Images/placeholder.png",
        };
    }

    private static Hotspot MakeHotspot(string id, params InteractionRule[] rules)
    {
        return new Hotspot
        {
            Id = id,
            Name = id,
            X = 0,
            Y = 0,
            Width = 10,
            Height = 10,
            Interactions = rules.ToList(),
        };
    }

    [Fact]
    public void Constructor_CatalogsLocationsByIdCaseInsensitively()
    {
        var village = MakeLocation("village-square");
        var forest = MakeLocation("forest-path");

        var catalog = new LocationCatalog(new[] { village, forest });

        Assert.Equal(2, catalog.Count);
        Assert.Same(village, catalog.Get("VILLAGE-SQUARE"));
        Assert.True(catalog.TryGet("Forest-Path", out var found));
        Assert.Same(forest, found);
        Assert.True(catalog.Contains("forest-path"));
    }

    [Fact]
    public void Constructor_DuplicateIds_ThrowsInvalidDataException()
    {
        var locations = new[] { MakeLocation("dup"), MakeLocation("DUP") };

        var ex = Assert.Throws<InvalidDataException>(() => new LocationCatalog(locations));

        Assert.Contains("dup", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Constructor_EmptyId_ThrowsInvalidDataException()
    {
        Assert.Throws<InvalidDataException>(() => new LocationCatalog(new[] { MakeLocation(" ") }));
    }

    [Fact]
    public void Constructor_NullEntry_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new LocationCatalog(new Location[] { null! }));
    }

    [Fact]
    public void Get_MissingLocation_ThrowsKeyNotFoundException()
    {
        var catalog = new LocationCatalog(new[] { MakeLocation("village") });

        Assert.Throws<KeyNotFoundException>(() => catalog.Get("missing"));
    }

    [Fact]
    public void TryGet_MissingLocation_ReturnsFalse()
    {
        var catalog = new LocationCatalog(new[] { MakeLocation("village") });

        Assert.False(catalog.TryGet("missing", out _));
    }

    [Fact]
    public void ShippedLocations_LoadIntoCatalogAndAllExitsResolve()
    {
        var locationsDirectory = Path.Combine(AppContext.BaseDirectory, "TestData", "GameJson", "Locations");
        var locations = LocationLoader.LoadDirectory(locationsDirectory);
        var catalog = new LocationCatalog(locations);

        Assert.True(catalog.Count >= 3);
        Assert.True(catalog.Contains("village-square"));
        Assert.True(catalog.Contains("forest-path"));
        Assert.True(catalog.Contains("cottage-interior"));

        foreach (var location in catalog.Locations)
        {
            foreach (var hotspot in location.Hotspots)
            {
                foreach (var rule in hotspot.Interactions)
                {
                    foreach (var effect in rule.Effects)
                    {
                        if (effect.Type == EffectKind.GoToLocation)
                        {
                            Assert.True(
                                catalog.Contains(effect.LocationId!),
                                $"{location.Id}/{hotspot.Id} references unknown location '{effect.LocationId}'.");
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void ExitResolution_WithRuleEngine_ResolvesTargetAndPreservesState()
    {
        var trailRule = new InteractionRule
        {
            Conditions = new List<RuleCondition>
            {
                new() { Type = ConditionKind.Verb, Verb = Verb.Walk },
            },
            Effects = new List<RuleEffect>
            {
                new() { Type = EffectKind.GoToLocation, LocationId = "forest-path" },
            },
        };
        var village = new Location
        {
            Id = "village-square",
            Name = "Village Square",
            Background = "Images/village.png",
            Hotspots = new List<Hotspot> { MakeHotspot("trailhead", trailRule) },
        };
        var forest = MakeLocation("forest-path");
        var catalog = new LocationCatalog(new[] { village, forest });

        var key = new Item { Id = "brass-key", Name = "Brass Key" };
        var items = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase) { ["brass-key"] = key };
        var state = new AdventureState();
        state.SetFlag("cottage-unlocked");
        state.AddItem(key);

        Location? destination = null;
        var engine = new InteractionEngine(
            items,
            goToLocation: id =>
            {
                Assert.True(catalog.TryGet(id, out var target));
                destination = target;
            });

        var executed = engine.TryExecute(village.Hotspots[0].Interactions, state, Verb.Walk, null);

        Assert.True(executed);
        Assert.Same(forest, destination);
        Assert.True(state.HasFlag("cottage-unlocked"));
        Assert.True(state.HasItem("brass-key"));
    }
}
