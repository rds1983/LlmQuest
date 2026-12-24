namespace LlmQuest.Model;

public sealed class Spell
{
	public string Id { get; init; } = string.Empty;

	public string Name { get; init; } = string.Empty;

	public string Description { get; init; } = string.Empty;

	public int ManaCost { get; init; }

	public SpellCombatEffect? CombatEffect { get; init; }

	public int CombatPower { get; init; }

	public List<RuleEffect> ExplorationEffects { get; init; } = new();
}
