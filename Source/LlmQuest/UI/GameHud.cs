using LlmQuest.Model;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.TextureAtlases;
using Myra.Graphics2D.UI;

namespace LlmQuest.UI;

public partial class GameHud
{
	private static readonly Color DefaultTextColor = new(0xF0, 0xEA, 0xD6);
	private static readonly Color SelectedTextColor = Color.Gold;
	private static readonly SolidBrush SelectedSlotBorder = new("#FFD700");
	private static readonly SolidBrush EmptySlotBorder = new("#00000000");

	private readonly AdventureState _state;
	private readonly IReadOnlyDictionary<string, Texture2D> _itemIcons;
	private readonly Dictionary<Verb, Label> _verbLabels;
	private readonly List<Button> _inventorySlots;

	public GameHud(
		AdventureState state,
		IReadOnlyDictionary<string, Texture2D> itemIcons,
		Action? onSave = null,
		Action? onJournal = null,
		Action? onSpells = null,
		Action? onSheet = null)
	{
		ArgumentNullException.ThrowIfNull(state);
		ArgumentNullException.ThrowIfNull(itemIcons);
		_state = state;
		_itemIcons = itemIcons;
		BuildUI();
		foreach (var button in new[]
		{
			_buttonWalk, _buttonLook, _buttonTake, _buttonUse, _buttonTalk,
			_buttonSave, _buttonJournal, _buttonSheet, _buttonSpells,
		})
		{
			button.MouseCursor = MouseCursorType.Hand;
		}
		_buttonWalk.Tooltip = "Walk to a hotspot";
		_buttonLook.Tooltip = "Examine a hotspot";
		_buttonTake.Tooltip = "Take something from a hotspot";
		_buttonUse.Tooltip = "Use a hotspot";
		_buttonTalk.Tooltip = "Talk to a hotspot";
		_buttonSave.Tooltip = "Save game";
		_buttonJournal.Tooltip = "Open quest journal";
		_buttonSheet.Tooltip = "Open character sheet";
		_buttonSpells.Tooltip = "Cast an exploration spell";
		_buttonSave.Click += (_, _) => onSave?.Invoke();
		_buttonJournal.Click += (_, _) => onJournal?.Invoke();
		_buttonSpells.Click += (_, _) => onSpells?.Invoke();
		_buttonSheet.Click += (_, _) => onSheet?.Invoke();

		_verbLabels = new Dictionary<Verb, Label>
		{
			[Verb.Walk] = GetLabel(_buttonWalk),
			[Verb.Look] = GetLabel(_buttonLook),
			[Verb.Take] = GetLabel(_buttonTake),
			[Verb.Use] = GetLabel(_buttonUse),
			[Verb.Talk] = GetLabel(_buttonTalk),
		};

		_buttonWalk.Click += (_, _) => _state.SelectVerb(Verb.Walk);
		_buttonLook.Click += (_, _) => _state.SelectVerb(Verb.Look);
		_buttonTake.Click += (_, _) => _state.SelectVerb(Verb.Take);
		_buttonUse.Click += (_, _) => _state.SelectVerb(Verb.Use);
		_buttonTalk.Click += (_, _) => _state.SelectVerb(Verb.Talk);

		_inventorySlots = new List<Button>();
		foreach (var widget in _panelInventory.Widgets)
		{
			if (widget is Button button)
			{
				button.MouseCursor = MouseCursorType.Hand;
				var slotIndex = _inventorySlots.Count;
				button.Click += (_, _) =>
				{
					if (slotIndex < _state.Inventory.Count)
					{
						_state.SelectItem(_state.Inventory[slotIndex]);
					}
				};
				_inventorySlots.Add(button);
			}
		}

		_state.Changed += (_, _) => Refresh();
		Refresh();
	}

	public void SetHoverName(string? hotspotName)
	{
		_labelHover.Text = hotspotName ?? string.Empty;
	}

	public bool IsPointOverHud(Point point)
	{
		return _panelBottom.ContainsGlobalPoint(point)
			|| (_panelCharacter.Visible && _panelCharacter.ContainsGlobalPoint(point));
	}

	private void Refresh()
	{
		foreach (var pair in _verbLabels)
		{
			pair.Value.TextColor = _state.SelectedVerb == pair.Key ? SelectedTextColor : DefaultTextColor;
		}

		_labelNarration.Text = _state.NarrationText;
		RefreshInventory();
		RefreshCharacter();
	}

	private void RefreshCharacter()
	{
		var character = _state.Character;
		_panelCharacter.Visible = character is not null;
		if (character is null)
		{
			return;
		}

		_labelCharacterName.Text = $"{character.Name} the {FormatArchetype(character.ArchetypeId)}";
		_labelResources.Text = $"HP {_state.Health}/{_state.MaxHealth}    MP {_state.Mana}/{_state.MaxMana}";
		_labelRewards.Text = $"Lv {_state.Level}    XP {_state.Experience}    Coins {_state.Coins}"
			+ (_state.UnspentPoints > 0 ? $"    Points {_state.UnspentPoints}" : string.Empty);
		_labelAttributes.Text = $"STR {character.Attributes.Strength}  AGI {character.Attributes.Agility}  INT {character.Attributes.Intelligence}  VIT {character.Attributes.Vitality}  CHA {character.Attributes.Charisma}";
		_labelSkills.Text = $"Combat {character.Skills.Combat}  Magic {character.Skills.Magic}  Stealth {character.Skills.Stealth}  Lockpicking {character.Skills.Lockpicking}";
		_buttonSpells.Enabled = _state.Spells.Any(spell => spell.ExplorationEffects.Count > 0 && _state.Mana >= spell.ManaCost);
	}

	private static string FormatArchetype(string archetypeId)
	{
		if (string.IsNullOrWhiteSpace(archetypeId))
		{
			return "Adventurer";
		}

		var trimmed = archetypeId.Trim();
		return char.ToUpperInvariant(trimmed[0]) + trimmed[1..];
	}

	private void RefreshInventory()
	{
		for (var i = 0; i < _inventorySlots.Count; i++)
		{
			var slot = _inventorySlots[i];
			if (i < _state.Inventory.Count)
			{
				var item = _state.Inventory[i];
				var isSelected = _state.SelectedItem is not null
					&& string.Equals(_state.SelectedItem.Id, item.Id, StringComparison.OrdinalIgnoreCase);
				slot.Content = CreateItemContent(item);
				slot.Tooltip = item.Name;
				slot.Border = isSelected ? SelectedSlotBorder : EmptySlotBorder;
				slot.BorderThickness = isSelected ? new Thickness(2) : new Thickness(0);
			}
			else
			{
				slot.Content = null;
				slot.Tooltip = "Empty inventory slot";
				slot.Border = EmptySlotBorder;
				slot.BorderThickness = new Thickness(0);
			}
		}
	}

	private Widget? CreateItemContent(Item item)
	{
		if (_itemIcons.TryGetValue(item.Id, out var texture))
		{
			return new Image
			{
				Renderable = new TextureRegion(texture, texture.Bounds),
			};
		}

		var fallback = string.IsNullOrWhiteSpace(item.Name) ? "?" : item.Name[..1];
		return new Label { Text = fallback };
	}

	private static Label GetLabel(Button button)
	{
		return button.Content as Label
			?? throw new InvalidOperationException($"Button '{button.Id}' does not have a label.");
	}
}
