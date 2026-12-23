namespace LlmQuest.Model;

public static class CharacterResources
{
	public const int HealthPerVitality = 5;

	public const int ManaPerIntelligence = 3;

	public static int MaxHealth(CharacterAttributes attributes)
	{
		ArgumentNullException.ThrowIfNull(attributes);
		return attributes.Vitality * HealthPerVitality;
	}

	public static int MaxMana(CharacterAttributes attributes)
	{
		ArgumentNullException.ThrowIfNull(attributes);
		return attributes.Intelligence * ManaPerIntelligence;
	}
}
