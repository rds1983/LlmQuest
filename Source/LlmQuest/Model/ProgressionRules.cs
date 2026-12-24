namespace LlmQuest.Model;

public static class ProgressionRules
{
	public const int XpStep = 50;

	public const int PointsPerLevel = 2;

	public const int MinStat = 1;

	public const int MaxStat = 20;

	public static int ExperienceForLevel(int level)
	{
		if (level < 1)
		{
			throw new ArgumentOutOfRangeException(nameof(level), "Level must be at least 1.");
		}

		return XpStep * (level - 1) * level / 2;
	}

	public static int LevelForExperience(int totalExperience)
	{
		if (totalExperience < 0)
		{
			throw new ArgumentOutOfRangeException(nameof(totalExperience), "Experience must be non-negative.");
		}

		var level = 1;
		while (totalExperience >= ExperienceForLevel(level + 1))
		{
			level++;
		}

		return level;
	}

	public static int ExperienceIntoLevel(int totalExperience)
	{
		var level = LevelForExperience(totalExperience);
		return totalExperience - ExperienceForLevel(level);
	}

	public static int ExperienceToNextLevel(int totalExperience)
	{
		var level = LevelForExperience(totalExperience);
		return ExperienceForLevel(level + 1) - totalExperience;
	}
}
