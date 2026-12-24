namespace LlmQuest.Model;

public enum CombatOutcome
{
	Ongoing,
	Victory,
	Defeat,
	Fled,
}

public sealed class CombatEncounter
{
	private readonly AdventureState _state;
	private readonly Func<int, int> _roll;
	private readonly SkillCheckResolver _skillChecks;
	private readonly List<string> _log = new();

	public CombatEncounter(Monster monster, AdventureState state, Func<int, int>? roll = null)
	{
		ArgumentNullException.ThrowIfNull(monster);
		ArgumentNullException.ThrowIfNull(state);
		if (state.Character is null)
		{
			throw new InvalidOperationException("Combat requires a character.");
		}

		Monster = monster;
		_state = state;
		_roll = roll ?? DefaultRoll;
		_skillChecks = new SkillCheckResolver(_roll);
		MonsterHealth = monster.MaxHealth;
		_log.Add($"{monster.Name} appears!");
	}

	public Monster Monster { get; }

	public int MonsterHealth { get; private set; }

	public int MonsterMaxHealth => Monster.MaxHealth;

	public CombatOutcome Outcome { get; private set; } = CombatOutcome.Ongoing;

	public bool IsFinished => Outcome != CombatOutcome.Ongoing;

	public IReadOnlyList<string> Log => _log;

	public int PlayerHealth => _state.Health;

	public int PlayerMaxHealth => _state.MaxHealth;

	public int PlayerMana => _state.Mana;

	public int PlayerMaxMana => _state.MaxMana;

	public string PlayerName => _state.Character?.Name ?? string.Empty;

	public bool CanCastSpell => !IsFinished && _state.Mana >= CombatRules.SpellManaCost;

	public bool CanUseItem => !IsFinished && _state.Health < _state.MaxHealth && FindUsableItem() is not null;

	public Item? FindUsableItem()
	{
		return _state.Inventory.FirstOrDefault(item => item.CombatHeal > 0);
	}

	public bool Attack()
	{
		if (IsFinished)
		{
			return false;
		}

		var character = RequireCharacter();
		var damage = CombatRules.PlayerAttackDamage(character, Monster, Roll(CombatRules.AttackDieSides));
		DamageMonster(damage, $"You strike {Monster.Name} for {damage} damage.");
		if (MonsterHealth == 0)
		{
			Win();
			return true;
		}

		MonsterTurn();
		return true;
	}

	public bool CastSpell()
	{
		if (IsFinished)
		{
			return false;
		}

		var character = RequireCharacter();
		if (!_state.SpendMana(CombatRules.SpellManaCost))
		{
			return false;
		}

		var damage = CombatRules.SpellDamage(character, Monster, Roll(CombatRules.SpellDieSides));
		DamageMonster(damage, $"Your spell strikes {Monster.Name} for {damage} damage.");
		if (MonsterHealth == 0)
		{
			Win();
			return true;
		}

		MonsterTurn();
		return true;
	}

	public bool UseItem()
	{
		if (IsFinished)
		{
			return false;
		}

		var item = FindUsableItem();
		if (item is null)
		{
			return false;
		}

		return UseItemCore(item);
	}

	public bool UseItem(string itemId)
	{
		if (IsFinished || string.IsNullOrWhiteSpace(itemId))
		{
			return false;
		}

		var item = _state.Inventory.FirstOrDefault(inventoryItem =>
			string.Equals(inventoryItem.Id, itemId, StringComparison.OrdinalIgnoreCase));
		if (item is null || item.CombatHeal <= 0)
		{
			return false;
		}

		return UseItemCore(item);
	}

	public bool TryFlee()
	{
		if (IsFinished)
		{
			return false;
		}

		var character = RequireCharacter();
		var check = _skillChecks.Resolve(
			character,
			SkillKind.Stealth,
			CombatRules.FleeDifficulty(Monster),
			modifier: character.Attributes.Agility);
		if (check.Success)
		{
			Outcome = CombatOutcome.Fled;
			_log.Add($"You escape from {Monster.Name}!");
			return true;
		}

		_log.Add("You fail to get away!");
		MonsterTurn();
		return true;
	}

	private bool UseItemCore(Item item)
	{
		if (_state.Health >= _state.MaxHealth)
		{
			return false;
		}

		if (!_state.RemoveItem(item.Id))
		{
			return false;
		}

		var before = _state.Health;
		_state.Heal(item.CombatHeal);
		var healed = _state.Health - before;
		_log.Add($"You use {item.Name} and recover {healed} health.");
		MonsterTurn();
		return true;
	}

	private void DamageMonster(int damage, string message)
	{
		MonsterHealth = Math.Max(0, MonsterHealth - damage);
		_log.Add(message);
	}

	private void MonsterTurn()
	{
		if (IsFinished)
		{
			return;
		}

		var character = RequireCharacter();
		var damage = CombatRules.MonsterDamage(Monster, character, Roll(CombatRules.MonsterDieSides));
		var before = _state.Health;
		_state.ApplyDamage(damage);
		var dealt = before - _state.Health;
		_log.Add($"{Monster.Name} hits you for {dealt} damage.");
		if (_state.Health == 0)
		{
			Outcome = CombatOutcome.Defeat;
			_log.Add("You have been defeated.");
		}
	}

	private void Win()
	{
		Outcome = CombatOutcome.Victory;
		_log.Add($"{Monster.Name} is defeated!");
		_state.AddExperience(Monster.RewardXp);
		_state.AddCoins(Monster.RewardCoins);
		_log.Add($"You gain {Monster.RewardXp} XP and {Monster.RewardCoins} coins.");
	}

	private Character RequireCharacter()
	{
		return _state.Character ?? throw new InvalidOperationException("Combat requires a character.");
	}

	private int Roll(int sides)
	{
		var roll = _roll(sides);
		if (roll < 1 || roll > sides)
		{
			throw new InvalidOperationException($"Roll must be between 1 and {sides}, got {roll}.");
		}

		return roll;
	}

	private static int DefaultRoll(int sides)
	{
		return Random.Shared.Next(1, sides + 1);
	}
}
