namespace LlmQuest.Model;

public sealed class AdventureState
{
	private readonly List<Item> _inventory = new();
	private readonly List<Spell> _spells = new();
	private readonly HashSet<string> _flags = new(StringComparer.OrdinalIgnoreCase);

	public Verb? SelectedVerb { get; private set; }

	public Item? SelectedItem { get; private set; }

	public IReadOnlyList<Item> Inventory => _inventory;

	public IReadOnlyList<Spell> Spells => _spells;

	public IReadOnlyCollection<string> Flags => _flags;

	public string NarrationText { get; private set; } = string.Empty;

	public string? CompletedQuestId { get; private set; }

	public bool IsQuestCompleted => CompletedQuestId is not null;

	public Character? Character { get; private set; }

	public int Health { get; private set; }

	public int Mana { get; private set; }

	public int Experience { get; private set; }

	public int Coins { get; private set; }

	public int UnspentPoints { get; private set; }

	public int Level => ProgressionRules.LevelForExperience(Experience);

	public int ExperienceIntoLevel => ProgressionRules.ExperienceIntoLevel(Experience);

	public int ExperienceToNextLevel => ProgressionRules.ExperienceToNextLevel(Experience);

	public int MaxHealth => Character is null ? 0 : CharacterResources.MaxHealth(Character.Attributes);

	public int MaxMana => Character is null ? 0 : CharacterResources.MaxMana(Character.Attributes);

	public event EventHandler? Changed;

	public void SelectVerb(Verb verb)
	{
		if (SelectedVerb == verb && SelectedItem is null)
		{
			return;
		}

		SelectedVerb = verb;
		SelectedItem = null;
		Changed?.Invoke(this, EventArgs.Empty);
	}

	public void SelectItem(Item item)
	{
		ArgumentNullException.ThrowIfNull(item);

		var isSameItem = SelectedItem is not null
			&& string.Equals(SelectedItem.Id, item.Id, StringComparison.OrdinalIgnoreCase);
		SelectedItem = isSameItem ? null : item;
		if (!isSameItem)
		{
			SelectedVerb = null;
		}

		Changed?.Invoke(this, EventArgs.Empty);
	}

	public bool HasItem(string itemId)
	{
		if (string.IsNullOrWhiteSpace(itemId))
		{
			return false;
		}

		return _inventory.Any(item => string.Equals(item.Id, itemId, StringComparison.OrdinalIgnoreCase));
	}

	public bool AddItem(Item item)
	{
		ArgumentNullException.ThrowIfNull(item);

		if (HasItem(item.Id))
		{
			return false;
		}

		_inventory.Add(item);
		Changed?.Invoke(this, EventArgs.Empty);
		return true;
	}

	public bool RemoveItem(string itemId)
	{
		if (string.IsNullOrWhiteSpace(itemId))
		{
			return false;
		}

		var index = _inventory.FindIndex(item => string.Equals(item.Id, itemId, StringComparison.OrdinalIgnoreCase));
		if (index < 0)
		{
			return false;
		}

		var removed = _inventory[index];
		_inventory.RemoveAt(index);
		if (SelectedItem is not null
			&& string.Equals(SelectedItem.Id, removed.Id, StringComparison.OrdinalIgnoreCase))
		{
			SelectedItem = null;
		}

		Changed?.Invoke(this, EventArgs.Empty);
		return true;
	}

	public bool HasSpell(string spellId)
	{
		if (string.IsNullOrWhiteSpace(spellId))
		{
			return false;
		}

		return _spells.Any(spell => string.Equals(spell.Id, spellId, StringComparison.OrdinalIgnoreCase));
	}

	public bool LearnSpell(Spell spell)
	{
		ArgumentNullException.ThrowIfNull(spell);
		RequireCharacter();

		if (HasSpell(spell.Id))
		{
			return false;
		}

		_spells.Add(spell);
		Changed?.Invoke(this, EventArgs.Empty);
		return true;
	}

	public bool HasFlag(string flagId)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(flagId);
		return _flags.Contains(flagId);
	}

	public bool SetFlag(string flagId, bool value = true)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(flagId);

		var changed = value ? _flags.Add(flagId) : _flags.Remove(flagId);
		if (changed)
		{
			Changed?.Invoke(this, EventArgs.Empty);
		}

		return changed;
	}

	public bool CompleteQuest(string questId)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(questId);

		if (CompletedQuestId is not null)
		{
			return false;
		}

		CompletedQuestId = questId;
		Changed?.Invoke(this, EventArgs.Empty);
		return true;
	}

	public void SetCharacter(Character character)
	{
		ArgumentNullException.ThrowIfNull(character);

		Character = character;
		Health = MaxHealth;
		Mana = MaxMana;
		Changed?.Invoke(this, EventArgs.Empty);
	}

	public bool ApplyDamage(int amount)
	{
		ValidateAmount(amount, nameof(amount));
		RequireCharacter();

		if (amount == 0)
		{
			return false;
		}

		var next = Math.Max(0, Health - amount);
		if (next == Health)
		{
			return false;
		}

		Health = next;
		Changed?.Invoke(this, EventArgs.Empty);
		return true;
	}

	public bool Heal(int amount)
	{
		ValidateAmount(amount, nameof(amount));
		RequireCharacter();

		if (amount == 0)
		{
			return false;
		}

		var next = Math.Min(MaxHealth, Health + amount);
		if (next == Health)
		{
			return false;
		}

		Health = next;
		Changed?.Invoke(this, EventArgs.Empty);
		return true;
	}

	public bool SpendMana(int amount)
	{
		ValidateAmount(amount, nameof(amount));
		RequireCharacter();

		if (amount > Mana)
		{
			return false;
		}

		if (amount == 0)
		{
			return true;
		}

		Mana -= amount;
		Changed?.Invoke(this, EventArgs.Empty);
		return true;
	}

	public bool RestoreMana(int amount)
	{
		ValidateAmount(amount, nameof(amount));
		RequireCharacter();

		if (amount == 0)
		{
			return false;
		}

		var next = Math.Min(MaxMana, Mana + amount);
		if (next == Mana)
		{
			return false;
		}

		Mana = next;
		Changed?.Invoke(this, EventArgs.Empty);
		return true;
	}

	public void SetResources(int health, int mana)
	{
		RequireCharacter();

		var clampedHealth = Math.Clamp(health, 0, MaxHealth);
		var clampedMana = Math.Clamp(mana, 0, MaxMana);
		if (clampedHealth == Health && clampedMana == Mana)
		{
			return;
		}

		Health = clampedHealth;
		Mana = clampedMana;
		Changed?.Invoke(this, EventArgs.Empty);
	}

	public void Reset()
	{
		_inventory.Clear();
		_spells.Clear();
		_flags.Clear();
		SelectedVerb = null;
		SelectedItem = null;
		NarrationText = string.Empty;
		CompletedQuestId = null;
		Character = null;
		Health = 0;
		Mana = 0;
		Experience = 0;
		Coins = 0;
		UnspentPoints = 0;
		Changed?.Invoke(this, EventArgs.Empty);
	}

	public bool AddExperience(int amount)
	{
		ValidateAmount(amount, nameof(amount));
		RequireCharacter();

		if (amount == 0)
		{
			return false;
		}

		var previousLevel = Level;
		Experience += amount;
		var gainedLevels = Level - previousLevel;
		if (gainedLevels > 0)
		{
			UnspentPoints += gainedLevels * ProgressionRules.PointsPerLevel;
		}

		Changed?.Invoke(this, EventArgs.Empty);
		return true;
	}

	public bool AddCoins(int amount)
	{
		ValidateAmount(amount, nameof(amount));
		RequireCharacter();

		if (amount == 0)
		{
			return false;
		}

		Coins += amount;
		Changed?.Invoke(this, EventArgs.Empty);
		return true;
	}

	public bool SpendCoins(int amount)
	{
		ValidateAmount(amount, nameof(amount));
		RequireCharacter();

		if (amount > Coins)
		{
			return false;
		}

		if (amount == 0)
		{
			return true;
		}

		Coins -= amount;
		Changed?.Invoke(this, EventArgs.Empty);
		return true;
	}

	public void SetUnspentPoints(int points)
	{
		if (points < 0)
		{
			throw new ArgumentOutOfRangeException(nameof(points), "Unspent points must be non-negative.");
		}

		if (UnspentPoints == points)
		{
			return;
		}

		UnspentPoints = points;
		Changed?.Invoke(this, EventArgs.Empty);
	}

	public bool SpendAttributePoint(AttributeKind kind)
	{
		RequireCharacter();
		if (UnspentPoints <= 0)
		{
			return false;
		}

		var character = Character!;
		var current = character.Attributes.Get(kind);
		if (current >= ProgressionRules.MaxStat)
		{
			return false;
		}

		var oldMaxHealth = MaxHealth;
		var oldMaxMana = MaxMana;
		character.Attributes.Set(kind, current + 1);
		var newMaxHealth = MaxHealth;
		var newMaxMana = MaxMana;
		var healthGain = newMaxHealth - oldMaxHealth;
		var manaGain = newMaxMana - oldMaxMana;
		if (healthGain > 0 && Health > 0)
		{
			Health = Math.Min(newMaxHealth, Health + healthGain);
		}

		if (manaGain > 0)
		{
			Mana = Math.Min(newMaxMana, Mana + manaGain);
		}

		UnspentPoints--;
		Changed?.Invoke(this, EventArgs.Empty);
		return true;
	}

	public bool SpendSkillPoint(SkillKind kind)
	{
		RequireCharacter();
		if (UnspentPoints <= 0)
		{
			return false;
		}

		var character = Character!;
		var current = character.Skills.Get(kind);
		if (current >= ProgressionRules.MaxStat)
		{
			return false;
		}

		character.Skills.Set(kind, current + 1);
		UnspentPoints--;
		Changed?.Invoke(this, EventArgs.Empty);
		return true;
	}

	private static void ValidateAmount(int amount, string parameterName)
	{
		if (amount < 0)
		{
			throw new ArgumentOutOfRangeException(parameterName, "Amount must be non-negative.");
		}
	}

	private void RequireCharacter()
	{
		if (Character is null)
		{
			throw new InvalidOperationException("A character is required for resource operations.");
		}
	}

	public void Say(string text)
	{
		text ??= string.Empty;
		if (NarrationText == text)
		{
			return;
		}

		NarrationText = text;
		Changed?.Invoke(this, EventArgs.Empty);
	}
}
