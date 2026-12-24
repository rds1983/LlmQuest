namespace LlmQuest.Model;

public sealed class LocationEncounter
{
	public EncounterTrigger? Trigger { get; init; }

	public int Chance { get; init; }

	public List<EncounterEntry> Monsters { get; init; } = new();
}
