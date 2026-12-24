namespace LlmQuest.Model;

public sealed class Archetype
{
	public string Id { get; init; } = string.Empty;

	public string Name { get; init; } = string.Empty;

	public string Description { get; init; } = string.Empty;

	public CharacterAttributes Attributes { get; init; } = new();

	public CharacterSkills Skills { get; init; } = new();

	public List<string> Spells { get; init; } = new();
}
