using LlmQuest.Model;

namespace LlmQuest.Data;

public sealed class LocationCatalog
{
    private readonly Dictionary<string, Location> _locations;

    public LocationCatalog(IEnumerable<Location> locations)
    {
        ArgumentNullException.ThrowIfNull(locations);

        _locations = new Dictionary<string, Location>(StringComparer.OrdinalIgnoreCase);
        foreach (var location in locations)
        {
            if (location is null)
            {
                throw new ArgumentException("Locations must not contain null entries.", nameof(locations));
            }

            if (string.IsNullOrWhiteSpace(location.Id))
            {
                throw new InvalidDataException("Location id must not be empty.");
            }

            if (!_locations.TryAdd(location.Id, location))
            {
                throw new InvalidDataException($"Duplicate location id '{location.Id}'.");
            }
        }
    }

    public int Count => _locations.Count;

    public IReadOnlyCollection<Location> Locations => _locations.Values;

    public bool Contains(string locationId)
    {
        return TryGet(locationId, out _);
    }

    public bool TryGet(string locationId, out Location location)
    {
        ArgumentNullException.ThrowIfNull(locationId);
        return _locations.TryGetValue(locationId, out location!);
    }

    public Location Get(string locationId)
    {
        ArgumentNullException.ThrowIfNull(locationId);
        if (!_locations.TryGetValue(locationId, out var location))
        {
            throw new KeyNotFoundException($"Location '{locationId}' was not found.");
        }

        return location;
    }
}
