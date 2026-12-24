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

	public IReadOnlyList<Spell> KnownSpells => _state.Spells;

	public int PlayerHealth => _state.Health;

	public int PlayerMaxHealth => _state.MaxHealth;

	public int PlayerMana => _state.Mana;

	public int PlayerMaxMana => _state.MaxMana;

	public string PlayerName => _state.Character?.Name ?? string.Empty;

	public int PlayerGuard { get; private set; }

	public bool CanCastAnySpell => !IsFinished && KnownSpells.Any(CanCastSpell);

	public bool CanUseItem => !IsFinished && _state.Health < _state.MaxHealth && FindUsableItem() is not null;

	public bool CanCastSpell(Spell spell)
	{
		if (spell is null || IsFinished || spell.CombatEffect is null)
		{
			return false;
		}

		return _state.HasSpell(spell.Id) && _state.Mana >= spell.ManaCost;
	}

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

	public bool CastSpell(string spellId)
	{
		if (IsFinished || string.IsNullOrWhiteSpace(spellId))
		{
			return false;
		}

		var spell = _state.Spells.FirstOrDefault(knownSpell =>
			string.Equals(knownSpell.Id, spellId, StringComparison.OrdinalIgnoreCase));
		return spell is not null && CastSpell(spell);
	}

	public bool CastSpell(Spell spell)
	{
		ArgumentNullException.ThrowIfNull(spell);
		if (!CanCastSpell(spell))
		{
			return false;
		}

		if (!_state.SpendMana(spell.ManaCost))
		{
			return false;
		}

		var character = RequireCharacter();
		switch (spell.CombatEffect)
		{
			case SpellCombatEffect.Damage:
				var damage = CombatRules.SpellDamage(character, Monster, spell.CombatPower, Roll(CombatRules.SpellDieSides));
				DamageMonster(damage, $"Your {spell.Name} spell strikes {Monster.Name} for {damage} damage.");
				if (MonsterHealth == 0)
				{
					Win();
					return true;
				}

				MonsterTurn();
				return true;

			case SpellCombatEffect.Heal:
				var beforeHeal = _state.Health;
				_state.Heal(spell.CombatPower);
				var healed = _state.Health - beforeHeal;
				_log.Add($"Your {spell.Name} spell restores {healed} health.");
				MonsterTurn();
				return true;

			case SpellCombatEffect.Defend:
				PlayerGuard = Math.Max(PlayerGuard, spell.CombatPower);
				_log.Add($"Your {spell.Name} spell raises a protective ward.");
				MonsterTurn();
				return true;

			default:
				return false;
		}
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
		var absorbed = Math.Min(PlayerGuard, damage);
		var remaining = damage - absorbed;
		PlayerGuard = 0;
		var before = _state.Health;
		_state.ApplyDamage(remaining);
		var dealt = before - _state.Health;
		if (absorbed > 0)
		{
			_log.Add($"Your ward absorbs {absorbed} damage.");
		}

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
		var previousLevel = _state.Level;
		_state.AddExperience(Monster.RewardXp);
		_state.AddCoins(Monster.RewardCoins);
		if (!string.IsNullOrWhiteSpace(Monster.VictoryFlag))
		{
			_state.SetFlag(Monster.VictoryFlag);
		}

		_log.Add($"You gain {Monster.RewardXp} XP and {Monster.RewardCoins} coins.");
		if (_state.Level > previousLevel)
		{
			_log.Add($"You reached level {_state.Level}! Unspent points: {_state.UnspentPoints}.");
		}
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
