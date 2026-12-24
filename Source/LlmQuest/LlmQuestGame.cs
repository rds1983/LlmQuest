using AssetManagementBase;
using LlmQuest.Audio;
using LlmQuest.Data;
using LlmQuest.Model;
using LlmQuest.Rendering;
using LlmQuest.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Myra;
using Myra.Graphics2D.UI;
using Myra.Graphics2D.UI.Styles;

namespace LlmQuest;

public class LlmQuestGame : Game
{
	public const int WindowWidth = 1280;
	public const int WindowHeight = 720;

	private const string HeroTexturePath = "Images/hero.png";
	private const string TitleMusicPath = "Music/title.wav";
	private const string StartingLocationId = "village-square";
	private const float WalkAreaBottom = 660f;

	private readonly GraphicsDeviceManager _graphics;
	private readonly GameFlow _flow = new();
	private readonly TextWriter? _audioLog;
	private const float TransitionDuration = 0.25f;
	private float _transitionAlpha;
	private string? _loadError;
	private AudioManager? _audio;
	private AssetManager _assets = null!;
	private SpriteBatch _spriteBatch = null!;
	private Desktop _desktop = null!;
	private GameHud _hud = null!;
	private DialogueScreen? _dialogueScreen;
	private SaveNameScreen? _saveNameScreen;
	private SaveSelectScreen? _saveSelectScreen;
	private ConfirmScreen? _confirmScreen;
	private Action? _confirmCancelAction;
	private SettingsScreen? _settingsScreen;
	private JournalScreen? _journalScreen;
	private CharacterCreationScreen? _characterCreationScreen;
	private CombatScreen? _combatScreen;
	private SpellScreen? _spellScreen;
	private CharacterSheetScreen? _characterSheetScreen;
	private ShopScreen? _shopScreen;
	private SettingsStore _settingsStore = null!;
	private GameSettings _settings = null!;
	private SaveStore _saveStore = null!;
	private AdventureState _state = null!;
	private LocationCatalog _catalog = null!;
	private Dictionary<string, Texture2D> _backgrounds = null!;
	private Location _location = null!;
	private Quest _quest = null!;
	private Dictionary<string, Item> _items = null!;
	private Dictionary<string, Dialogue> _dialogues = null!;
	private Dictionary<string, Quest> _quests = null!;
	private Dictionary<string, Archetype> _archetypes = null!;
	private Dictionary<string, Monster> _monsters = null!;
	private Dictionary<string, Spell> _spells = null!;
	private Dictionary<string, Shop> _shops = null!;
	private InteractionEngine _interactions = null!;
	private Dictionary<string, Texture2D> _itemIcons = null!;
	private Texture2D _background = null!;
	private Texture2D _hero = null!;
	private Texture2D _pixel = null!;
	private PlayerMovement _movement = null!;
	private Hotspot? _hoveredHotspot;
	private Hotspot? _pendingArrivalHotspot;
	private bool _flipHero;
	private MouseState _previousMouseState;
	private KeyboardState _previousKeyboardState;

	public LlmQuestGame(TextWriter? audioLog = null)
	{
		_audioLog = audioLog;
		_settingsStore = new SettingsStore(Path.Combine(AppContext.BaseDirectory, "settings.json"));
		_settings = _settingsStore.Load();

		var displayMode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
		var initialWidth = _settings.Fullscreen ? displayMode.Width : WindowWidth;
		var initialHeight = _settings.Fullscreen ? displayMode.Height : WindowHeight;

		_graphics = new GraphicsDeviceManager(this)
		{
			PreferredBackBufferWidth = initialWidth,
			PreferredBackBufferHeight = initialHeight,
			HardwareModeSwitch = false,
			IsFullScreen = _settings.Fullscreen,
		};

		Window.Title = GameInfo.Title;
		Window.AllowUserResizing = true;
		Window.ClientSizeChanged += OnClientSizeChanged;

		IsMouseVisible = true;
	}

	protected override void LoadContent()
	{
		base.LoadContent();

		MyraEnvironment.Game = this;
		MyraEnvironment.DefaultMouseCursorType = MouseCursorType.Arrow;
		MyraEnvironment.SetMouseCursorFromWidget = true;

		var assetsRoot = Path.Combine(AppContext.BaseDirectory, "Assets", "Binary");
		var audioCatalog = AudioCatalog.Scan(assetsRoot);
		_assets = AssetManager.CreateFileAssetManager(assetsRoot);
		MyraAssets.DefaultAssetManager = _assets;
		Stylesheet.Current = _assets.LoadStylesheet("UI/styles.xmms");
		_audio = new AudioManager(new MonoGameAudioBackend(_assets, _audioLog), _settings);

		_pixel = new Texture2D(GraphicsDevice, 1, 1);
		_pixel.SetData(new[] { Color.White });
		_spriteBatch = new SpriteBatch(GraphicsDevice);
		_desktop = new Desktop();

		try
		{
		var locationsDirectory = Path.Combine(AppContext.BaseDirectory, "Assets", "Json", "Locations");
		var locations = LocationLoader.LoadDirectory(locationsDirectory);
		if (locations.Count == 0)
		{
			throw new InvalidOperationException($"No locations found in '{locationsDirectory}'.");
		}

		_catalog = new LocationCatalog(locations);

		var itemsDirectory = Path.Combine(AppContext.BaseDirectory, "Assets", "Json", "Items");
		var items = ItemLoader.LoadDirectory(itemsDirectory);
		_items = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase);
		foreach (var item in items)
		{
			_items[item.Id] = item;
		}

		var questsDirectory = Path.Combine(AppContext.BaseDirectory, "Assets", "Json", "Quests");
		var quests = QuestLoader.LoadDirectory(questsDirectory);
		if (quests.Count == 0)
		{
			throw new InvalidOperationException($"No quests found in '{questsDirectory}'.");
		}

		var dialoguesDirectory = Path.Combine(AppContext.BaseDirectory, "Assets", "Json", "Dialogues");
		var dialogues = DialogueLoader.LoadDirectory(dialoguesDirectory);
		_dialogues = new Dictionary<string, Dialogue>(StringComparer.OrdinalIgnoreCase);
		foreach (var dialogue in dialogues)
		{
			_dialogues[dialogue.Id] = dialogue;
		}

		_quests = new Dictionary<string, Quest>(StringComparer.OrdinalIgnoreCase);
		foreach (var quest in quests)
		{
			_quests[quest.Id] = quest;
		}

		var archetypesDirectory = Path.Combine(AppContext.BaseDirectory, "Assets", "Json", "Archetypes");
		var archetypes = ArchetypeLoader.LoadDirectory(archetypesDirectory);
		if (archetypes.Count == 0)
		{
			throw new InvalidOperationException($"No archetypes found in '{archetypesDirectory}'.");
		}

		_archetypes = new Dictionary<string, Archetype>(StringComparer.OrdinalIgnoreCase);
		foreach (var archetype in archetypes)
		{
			_archetypes[archetype.Id] = archetype;
		}

		var monstersDirectory = Path.Combine(AppContext.BaseDirectory, "Assets", "Json", "Monsters");
		var monsters = MonsterLoader.LoadDirectory(monstersDirectory);
		if (monsters.Count == 0)
		{
			throw new InvalidOperationException($"No monsters found in '{monstersDirectory}'.");
		}

		_monsters = new Dictionary<string, Monster>(StringComparer.OrdinalIgnoreCase);
		foreach (var monster in monsters)
		{
			_monsters[monster.Id] = monster;
		}

		var spellsDirectory = Path.Combine(AppContext.BaseDirectory, "Assets", "Json", "Spells");
		var spells = SpellLoader.LoadDirectory(spellsDirectory);
		if (spells.Count == 0)
		{
			throw new InvalidOperationException($"No spells found in '{spellsDirectory}'.");
		}

		_spells = new Dictionary<string, Spell>(StringComparer.OrdinalIgnoreCase);
		foreach (var spell in spells)
		{
			_spells[spell.Id] = spell;
		}

		var shopsDirectory = Path.Combine(AppContext.BaseDirectory, "Assets", "Json", "Shops");
		var shops = ShopLoader.LoadDirectory(shopsDirectory);
		if (shops.Count == 0)
		{
			throw new InvalidOperationException($"No shops found in '{shopsDirectory}'.");
		}

		_shops = new Dictionary<string, Shop>(StringComparer.OrdinalIgnoreCase);
		foreach (var shop in shops)
		{
			_shops[shop.Id] = shop;
		}

		GameDataValidator.Validate(locations, items, quests, dialogues, audioCatalog, monsters, spells, archetypes, shops);
		_quest = quests[0];
		_interactions = new InteractionEngine(
			_items,
			playSound: PlaySound,
			goToLocation: TravelToLocation,
			startDialogue: StartDialogue,
			startCombat: StartCombat,
			learnSpell: LearnSpell,
			openShop: ShowShopScreen);
		_saveStore = new SaveStore(Path.Combine(AppContext.BaseDirectory, "Saves"));

		_itemIcons = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
		foreach (var item in _items.Values)
		{
			if (!string.IsNullOrWhiteSpace(item.Icon))
			{
				_itemIcons[item.Id] = _assets.LoadTexture2D(GraphicsDevice, item.Icon);
			}
		}

		_backgrounds = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
		foreach (var location in locations)
		{
			_backgrounds[location.Id] = _assets.LoadTexture2D(GraphicsDevice, location.Background);
		}

		_location = _catalog.Get(StartingLocationId);
		_background = _backgrounds[_location.Id];
		_hero = _assets.LoadTexture2D(GraphicsDevice, HeroTexturePath);
		_movement = new PlayerMovement(_location.GetStartPosition(_background.Width, _background.Height));

		_state = new AdventureState();

		_hud = new GameHud(_state, _itemIcons, ShowSaveNameScreen, ShowJournalScreen, ShowSpellScreen, ShowCharacterSheet);
		ShowTitle();
		}
		catch (Exception ex)
		{
			_loadError = ex.Message;
			_desktop.Root = new ErrorScreen(ex.Message, Exit);
		}
	}

	protected override void Update(GameTime gameTime)
	{
		if (_transitionAlpha > 0f)
		{
			_transitionAlpha = Math.Max(
				0f,
				_transitionAlpha - (float)gameTime.ElapsedGameTime.TotalSeconds / TransitionDuration);
		}

		MyraEnvironment.DefaultMouseCursorType = _flow.Mode == GameMode.Playing
			&& !IsModalOpen
			&& _hoveredHotspot is not null
			? MouseCursorType.Hand
			: MouseCursorType.Arrow;

		if (_loadError is not null)
		{
			var errorKeyboard = Keyboard.GetState();
			if (errorKeyboard.IsKeyDown(Keys.Escape) && !_previousKeyboardState.IsKeyDown(Keys.Escape))
			{
				Exit();
			}

			_previousKeyboardState = errorKeyboard;
			base.Update(gameTime);
			return;
		}

		if (_flow.Mode == GameMode.Playing && !IsModalOpen)
		{
			var elapsedSeconds = gameTime.ElapsedGameTime.TotalSeconds;
			if (_movement.Update(elapsedSeconds))
			{
				var arrivedLocation = _location;
				if (_pendingArrivalHotspot is not null)
				{
					var arrivedHotspot = _pendingArrivalHotspot;
					_pendingArrivalHotspot = null;
					ExecuteInteraction(arrivedHotspot, Verb.Walk, selectedItem: null);
				}

				if (ReferenceEquals(_location, arrivedLocation))
				{
					TryTriggerEncounter(EncounterTrigger.Walk);
				}
			}

			if (_flow.Mode == GameMode.Playing && !IsModalOpen)
			{
				var mouse = Mouse.GetState();
				var mousePoint = new Point(mouse.X, mouse.Y);
				var viewport = GraphicsDevice.Viewport;
				var destination = ViewportFit.Fit(_background.Width, _background.Height, viewport.Width, viewport.Height);

				Hotspot? hovered = null;
				if (!_hud.IsPointOverHud(mousePoint)
					&& ViewportFit.TryGetContentPoint(destination, _background.Width, _background.Height, mousePoint, out var contentPoint))
				{
					hovered = _location.FindHotspotAt(contentPoint.X, contentPoint.Y);
				}

				if (hovered != _hoveredHotspot)
				{
					_hoveredHotspot = hovered;
					_hud.SetHoverName(hovered?.Name);
				}

				var leftPressed = mouse.LeftButton == ButtonState.Pressed
					&& _previousMouseState.LeftButton == ButtonState.Released;
				if (leftPressed && hovered is not null)
				{
					if (_state.SelectedItem is Item selectedItem)
					{
						ExecuteInteraction(hovered, verb: null, selectedItem);
					}
					else if (_state.SelectedVerb is Verb verb)
					{
						if (verb == Verb.Walk)
						{
							var target = new Vector2(
								hovered.X + hovered.Width / 2f,
								Math.Min(hovered.Y + hovered.Height, WalkAreaBottom));
							_flipHero = target.X < _movement.Position.X;
							_movement.MoveTo(target);
							_pendingArrivalHotspot = hovered;
						}
						else
						{
							ExecuteInteraction(hovered, verb, selectedItem: null);
						}
					}
				}

				_previousMouseState = mouse;
			}
		}

		var keyboardState = Keyboard.GetState();
		var escapePressed = keyboardState.IsKeyDown(Keys.Escape)
			&& !_previousKeyboardState.IsKeyDown(Keys.Escape);
		var journalPressed = keyboardState.IsKeyDown(Keys.J)
			&& !_previousKeyboardState.IsKeyDown(Keys.J);
		_previousKeyboardState = keyboardState;

		if (escapePressed)
		{
			if (_dialogueScreen is not null)
			{
				CloseDialogue();
			}
			else if (_combatScreen is not null)
			{
			}
			else if (_spellScreen is not null)
			{
				CloseSpellScreen();
			}
			else if (_characterSheetScreen is not null)
			{
				CloseCharacterSheet();
			}
			else if (_shopScreen is not null)
			{
				CloseShopScreen();
			}
			else if (_journalScreen is not null)
			{
				CloseJournalScreen();
			}
			else if (_confirmScreen is not null)
			{
				_confirmCancelAction?.Invoke();
			}
			else if (_saveNameScreen is not null)
			{
				CloseSaveNameScreen();
			}
			else if (_saveSelectScreen is not null)
			{
				ShowTitle();
			}
			else if (_settingsScreen is not null)
			{
				ShowTitle();
			}
			else if (_characterCreationScreen is not null)
			{
				CloseCharacterCreationScreen();
			}
			else if (_flow.Mode == GameMode.Title)
			{
				Exit();
			}
			else
			{
				ReturnToTitle();
			}
		}

		if (journalPressed && _flow.Mode == GameMode.Playing && !IsModalOpen)
		{
			ShowJournalScreen();
		}

		base.Update(gameTime);
	}

	protected override void Draw(GameTime gameTime)
	{
		GraphicsDevice.Clear(Color.Black);

		if (_loadError is not null)
		{
			_desktop.Render();
			base.Draw(gameTime);
			return;
		}

		var viewport = GraphicsDevice.Viewport;
		var destination = ViewportFit.Fit(_background.Width, _background.Height, viewport.Width, viewport.Height);

		_spriteBatch.Begin(samplerState: SamplerState.LinearClamp);
		if (destination.Width > 0 && destination.Height > 0)
		{
			_spriteBatch.Draw(_background, destination, Color.White);
		}

		if (_hoveredHotspot is not null && destination.Width > 0 && destination.Height > 0 && _flow.Mode == GameMode.Playing)
		{
			var hotspotRect = new Rectangle(_hoveredHotspot.X, _hoveredHotspot.Y, _hoveredHotspot.Width, _hoveredHotspot.Height);
			var mapped = ViewportFit.MapContentRectToViewport(destination, _background.Width, _background.Height, hotspotRect);
			_spriteBatch.Draw(_pixel, mapped, Color.Gold * 0.25f);

			const int thickness = 3;
			_spriteBatch.Draw(_pixel, new Rectangle(mapped.Left, mapped.Top, mapped.Width, thickness), Color.Gold);
			_spriteBatch.Draw(_pixel, new Rectangle(mapped.Left, mapped.Bottom - thickness, mapped.Width, thickness), Color.Gold);
			_spriteBatch.Draw(_pixel, new Rectangle(mapped.Left, mapped.Top, thickness, mapped.Height), Color.Gold);
			_spriteBatch.Draw(_pixel, new Rectangle(mapped.Right - thickness, mapped.Top, thickness, mapped.Height), Color.Gold);
		}

		if (destination.Width > 0 && destination.Height > 0 && _flow.Mode == GameMode.Playing)
		{
			var heroContentRect = new Rectangle(
				(int)MathF.Round(_movement.Position.X - _hero.Width / 2f),
				(int)MathF.Round(_movement.Position.Y - _hero.Height),
				_hero.Width,
				_hero.Height);
			var heroDestination = ViewportFit.MapContentRectToViewport(destination, _background.Width, _background.Height, heroContentRect);
			_spriteBatch.Draw(
				_hero,
				heroDestination,
				null,
				Color.White,
				0f,
				Vector2.Zero,
				_flipHero ? SpriteEffects.FlipHorizontally : SpriteEffects.None,
				0f);
		}
		_spriteBatch.End();

		_desktop.Render();
		if (_transitionAlpha > 0f)
		{
			_spriteBatch.Begin();
			_spriteBatch.Draw(_pixel, viewport.Bounds, Color.Black * _transitionAlpha);
			_spriteBatch.End();
		}
		base.Draw(gameTime);
	}

	protected override void UnloadContent()
	{
		_audio?.Dispose();
		_audio = null;
		_desktop?.Dispose();
		_spriteBatch?.Dispose();
		_pixel?.Dispose();
		_hero?.Dispose();
		if (_backgrounds is not null)
		{
			foreach (var background in _backgrounds.Values)
			{
				background.Dispose();
			}
		}

		if (_itemIcons is not null)
		{
			foreach (var icon in _itemIcons.Values)
			{
				icon.Dispose();
			}
		}

		_assets?.Unload();
		base.UnloadContent();
	}

	private void PlaySound(string soundId)
	{
		_audio?.PlaySound(soundId);
	}

	private void PlayLocationMusic(Location location)
	{
		_audio?.PlayMusic(location.Music);
	}

	private void TryTriggerEncounter(EncounterTrigger trigger)
	{
		if (_flow.Mode != GameMode.Playing || IsModalOpen)
		{
			return;
		}

		var monsterId = EncounterResolver.TryTrigger(_location, trigger, Random.Shared.Next);
		if (monsterId is not null)
		{
			StartCombat(monsterId);
		}
	}

	private void StartCombat(string monsterId)
	{
		if (_flow.Mode != GameMode.Playing || IsModalOpen)
		{
			return;
		}

		if (!_monsters.TryGetValue(monsterId, out var monster))
		{
			throw new InvalidOperationException($"Cannot start combat with unknown monster '{monsterId}'.");
		}

		_hoveredHotspot = null;
		_pendingArrivalHotspot = null;
		_hud.SetHoverName(null);
		var encounter = new CombatEncounter(monster, _state);
		_combatScreen = new CombatScreen(encounter, CloseCombatScreen, DefeatCombat);
		_desktop.Root = _combatScreen;
	}

	private void CloseCombatScreen()
	{
		if (_combatScreen is null)
		{
			return;
		}

		_combatScreen = null;
		_desktop.Root = _hud;
	}

	private void DefeatCombat()
	{
		_combatScreen = null;
		_desktop.Root = _hud;
		ReturnToTitle();
	}

	private void LearnSpell(string spellId)
	{
		if (!_spells.TryGetValue(spellId, out var spell))
		{
			throw new InvalidOperationException($"Cannot learn unknown spell '{spellId}'.");
		}

		_state.LearnSpell(spell);
	}

	private void ShowSpellScreen()
	{
		if (_flow.Mode != GameMode.Playing || IsModalOpen)
		{
			return;
		}

		_hoveredHotspot = null;
		_pendingArrivalHotspot = null;
		_hud.SetHoverName(null);
		_spellScreen = new SpellScreen(_state, CastExplorationSpell, CloseSpellScreen);
		_desktop.Root = _spellScreen;
	}

	private void CloseSpellScreen()
	{
		if (_spellScreen is null)
		{
			return;
		}

		_spellScreen = null;
		_desktop.Root = _hud;
	}

	private void ShowCharacterSheet()
	{
		if (_flow.Mode != GameMode.Playing || IsModalOpen)
		{
			return;
		}

		_hoveredHotspot = null;
		_pendingArrivalHotspot = null;
		_hud.SetHoverName(null);
		_characterSheetScreen = new CharacterSheetScreen(_state, CloseCharacterSheet);
		_desktop.Root = _characterSheetScreen;
	}

	private void CloseCharacterSheet()
	{
		if (_characterSheetScreen is null)
		{
			return;
		}

		_characterSheetScreen = null;
		_desktop.Root = _hud;
	}

	private void ShowShopScreen(string shopId)
	{
		if (_flow.Mode != GameMode.Playing || IsModalOpen)
		{
			return;
		}

		if (!_shops.TryGetValue(shopId, out var shop))
		{
			throw new InvalidOperationException($"Cannot open unknown shop '{shopId}'.");
		}

		_hoveredHotspot = null;
		_pendingArrivalHotspot = null;
		_hud.SetHoverName(null);
		_shopScreen = new ShopScreen(shop, _state, _items, CloseShopScreen, onTrade: () => PlaySound("coin"));
		_desktop.Root = _shopScreen;
	}

	private void CloseShopScreen()
	{
		if (_shopScreen is null)
		{
			return;
		}

		_shopScreen = null;
		_desktop.Root = _hud;
	}

	private void CastExplorationSpell(string spellId)
	{
		if (_flow.Mode != GameMode.Playing || _spellScreen is null)
		{
			return;
		}

		if (!_spells.TryGetValue(spellId, out var spell)
			|| !_state.HasSpell(spell.Id)
			|| spell.ExplorationEffects.Count == 0)
		{
			return;
		}

		if (!_state.SpendMana(spell.ManaCost))
		{
			return;
		}

		CloseSpellScreen();
		_interactions.Apply(spell.ExplorationEffects, _state);
		if (_state.IsQuestCompleted && _flow.Mode == GameMode.Playing)
		{
			_flow.CompleteQuest();
			ShowVictory();
		}
	}

	private void StartDialogue(string dialogueId)
	{
		if (!_dialogues.TryGetValue(dialogueId, out var dialogue))
		{
			throw new InvalidOperationException($"Cannot start unknown dialogue '{dialogueId}'.");
		}

		_hoveredHotspot = null;
		_pendingArrivalHotspot = null;
		_hud.SetHoverName(null);
		var runner = new DialogueRunner(dialogue, _state, _interactions);
		_dialogueScreen = new DialogueScreen(runner, CloseDialogue);
		_desktop.Root = _dialogueScreen;
	}

	private void CloseDialogue()
	{
		if (_dialogueScreen is null)
		{
			return;
		}

		_dialogueScreen = null;
		_desktop.Root = _hud;
		if (_state.IsQuestCompleted && _flow.Mode == GameMode.Playing)
		{
			_flow.CompleteQuest();
			ShowVictory();
		}
	}

	private void TravelToLocation(string locationId)
	{
		if (!_catalog.TryGet(locationId, out var destination))
		{
			throw new InvalidOperationException($"Cannot travel to unknown location '{locationId}'.");
		}

		_location = destination;
		_background = _backgrounds[destination.Id];
		_movement = new PlayerMovement(destination.GetStartPosition(_background.Width, _background.Height));
		_hoveredHotspot = null;
		_pendingArrivalHotspot = null;
		_flipHero = false;
		_hud.SetHoverName(null);
		PlayLocationMusic(_location);
		TryTriggerEncounter(EncounterTrigger.Enter);
		BeginTransition();
	}

	private void ExecuteInteraction(Hotspot hotspot, Verb? verb, Item? selectedItem)
	{
		var wasCompleted = _state.IsQuestCompleted;
		var matched = _interactions.TryExecute(hotspot.Interactions, _state, verb, selectedItem);
		if (!matched)
		{
			_state.Say(InteractionEngine.GetFallbackNarration(selectedItem, hotspot.Name));
		}

		if (!wasCompleted && _state.IsQuestCompleted)
		{
			_flow.CompleteQuest();
			ShowVictory();
		}
	}

	private bool IsModalOpen =>
		_dialogueScreen is not null
		|| _saveNameScreen is not null
		|| _saveSelectScreen is not null
		|| _confirmScreen is not null
		|| _settingsScreen is not null
		|| _journalScreen is not null
		|| _characterCreationScreen is not null
		|| _combatScreen is not null
		|| _spellScreen is not null
		|| _characterSheetScreen is not null
		|| _shopScreen is not null;

	private void BeginTransition()
	{
		_transitionAlpha = 1f;
	}

	private void ShowTitle()
	{
		ClearModals();
		_audio?.PlayMusic(TitleMusicPath);
		var hasSaves = _saveStore.GetLatestReadable() is not null;
		_desktop.Root = new TitleScreen(
			hasSaves,
			ContinueLatestSave,
			ShowCharacterCreationScreen,
			ShowLoadScreen,
			ShowSettingsScreen,
			Exit);
		BeginTransition();
	}

	private void ShowCharacterCreationScreen()
	{
		if ((_flow.Mode != GameMode.Title && _flow.Mode != GameMode.Victory) || IsModalOpen)
		{
			return;
		}

		var archetypes = _archetypes.Values
			.OrderBy(archetype => archetype.Name, StringComparer.OrdinalIgnoreCase)
			.ToList();
		_characterCreationScreen = new CharacterCreationScreen(
			archetypes,
			"Adventurer",
			StartNewGame,
			CloseCharacterCreationScreen);
		_desktop.Root = _characterCreationScreen;
	}

	private void CloseCharacterCreationScreen()
	{
		if (_characterCreationScreen is null)
		{
			return;
		}

		_characterCreationScreen = null;
		if (_flow.Mode == GameMode.Victory)
		{
			ShowVictory();
		}
		else
		{
			ShowTitle();
		}
	}

	private void ShowLoadScreen()
	{
		if (_flow.Mode != GameMode.Title)
		{
			return;
		}

		_confirmScreen = null;
		_confirmCancelAction = null;
		_saveNameScreen = null;
		_saveSelectScreen = new SaveSelectScreen(
			_saveStore.ListSlots(),
			ResolveLocationName,
			LoadSave,
			ShowTitle);
		_desktop.Root = _saveSelectScreen;
	}

	private void ShowSettingsScreen()
	{
		if (_flow.Mode != GameMode.Title)
		{
			return;
		}

		_confirmScreen = null;
		_confirmCancelAction = null;
		_saveNameScreen = null;
		_saveSelectScreen = null;
		_settingsScreen = new SettingsScreen(_settings, ApplySettings, ShowTitle);
		_desktop.Root = _settingsScreen;
	}

	private void ApplySettings(GameSettings settings)
	{
		_settings = settings;
		_audio?.ApplySettings(settings);
		ApplyDisplayMode(settings.Fullscreen);
		_settingsStore.Save(settings);
	}

	private void ApplyDisplayMode(bool fullscreen)
	{
		var displayMode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
		var targetWidth = fullscreen ? displayMode.Width : WindowWidth;
		var targetHeight = fullscreen ? displayMode.Height : WindowHeight;
		if (_graphics.IsFullScreen == fullscreen
			&& _graphics.PreferredBackBufferWidth == targetWidth
			&& _graphics.PreferredBackBufferHeight == targetHeight)
		{
			return;
		}

		_graphics.PreferredBackBufferWidth = targetWidth;
		_graphics.PreferredBackBufferHeight = targetHeight;
		_graphics.IsFullScreen = fullscreen;
		_graphics.ApplyChanges();
	}

	private void ContinueLatestSave()
	{
		if (_saveStore.GetLatestReadable()?.Data is not SaveGame save)
		{
			return;
		}

		try
		{
			LoadSave(save);
		}
		catch (InvalidDataException)
		{
			ShowLoadScreen();
		}
	}

	private void ShowJournalScreen()
	{
		if (_flow.Mode != GameMode.Playing || IsModalOpen)
		{
			return;
		}

		var entries = QuestLog.Build(
			_quests.Values.OrderBy(quest => quest.Name, StringComparer.OrdinalIgnoreCase),
			_state);
		_journalScreen = new JournalScreen(entries, CloseJournalScreen);
		_desktop.Root = _journalScreen;
	}

	private void CloseJournalScreen()
	{
		if (_journalScreen is null)
		{
			return;
		}

		_journalScreen = null;
		_desktop.Root = _hud;
	}

	private void ShowSaveNameScreen()
	{
		if (_flow.Mode != GameMode.Playing
			|| _dialogueScreen is not null
			|| _saveNameScreen is not null
			|| _confirmScreen is not null)
		{
			return;
		}

		_saveSelectScreen = null;
		_saveNameScreen = new SaveNameScreen(
			_saveStore.ListSlots(),
			_saveStore.NextAvailableName(),
			ResolveLocationName,
			RequestSaveName,
			CloseSaveNameScreen);
		_desktop.Root = _saveNameScreen;
	}

	private void CloseSaveNameScreen()
	{
		if (_saveNameScreen is null)
		{
			return;
		}

		_saveNameScreen = null;
		_desktop.Root = _hud;
	}

	private void RequestSaveName(string name)
	{
		if (_flow.Mode != GameMode.Playing)
		{
			return;
		}

		if (_saveStore.Exists(name))
		{
			_saveNameScreen = null;
			ShowConfirm(
				"Overwrite Save",
				$"A save named \"{name}\" already exists. Overwrite it?",
				() => CompleteSave(name),
				ShowSaveNameScreen);
			return;
		}

		CompleteSave(name);
	}

	private void ShowConfirm(string title, string message, Action onConfirm, Action onCancel)
	{
		_confirmCancelAction = () =>
		{
			_confirmScreen = null;
			_confirmCancelAction = null;
			onCancel();
		};
		_confirmScreen = new ConfirmScreen(
			title,
			message,
			() =>
			{
				_confirmScreen = null;
				_confirmCancelAction = null;
				onConfirm();
			},
			_confirmCancelAction);
		_desktop.Root = _confirmScreen;
	}

	private void CompleteSave(string name)
	{
		var save = CaptureSave();
		_saveStore.Save(name, save);
		ClearModals();
		_state.Say($"Game saved as \"{name}\".");
		_desktop.Root = _hud;
	}

	private SaveGame CaptureSave()
	{
		return new SaveGame
		{
			Version = SaveGame.CurrentVersion,
			SavedAt = DateTimeOffset.UtcNow,
			Character = _state.Character,
			Health = _state.Health,
			Mana = _state.Mana,
			Experience = _state.Experience,
			Coins = _state.Coins,
			UnspentPoints = _state.UnspentPoints,
			LocationId = _location.Id,
			HeroX = _movement.Position.X,
			HeroY = _movement.Position.Y,
			Inventory = _state.Inventory.Select(item => item.Id).ToList(),
			KnownSpells = _state.Spells.Select(spell => spell.Id).ToList(),
			Flags = _state.Flags.OrderBy(flag => flag, StringComparer.OrdinalIgnoreCase).ToList(),
			CompletedQuestId = _state.CompletedQuestId,
			Mode = _flow.Mode,
			Narration = _state.NarrationText,
			SelectedVerb = _state.SelectedVerb,
			SelectedItemId = _state.SelectedItem?.Id,
		};
	}

	private void LoadSave(SaveGame save)
	{
		SaveGameValidator.ValidateReferences(save, _catalog, _items, _quests, _archetypes.Values, _spells);
		if (!_flow.StartNewGame())
		{
			return;
		}

		SaveRestorer.ApplyState(save, _state, _items, _spells);
		_quest = save.CompletedQuestId is not null && _quests.TryGetValue(save.CompletedQuestId, out var completedQuest)
			? completedQuest
			: _quests.Values.First();
		_location = _catalog.Get(save.LocationId);
		_background = _backgrounds[_location.Id];
		_movement = new PlayerMovement(new Vector2(save.HeroX, save.HeroY));
		PlayLocationMusic(_location);
		_hoveredHotspot = null;
		_pendingArrivalHotspot = null;
		_flipHero = false;
		_previousMouseState = default;
		_hud.SetHoverName(null);
		ClearModals();

		if (save.Mode == GameMode.Victory)
		{
			_flow.CompleteQuest();
			ShowVictory();
		}
		else
		{
			_desktop.Root = _hud;
		}

		BeginTransition();
	}

	private void ClearModals()
	{
		_dialogueScreen = null;
		_saveNameScreen = null;
		_saveSelectScreen = null;
		_confirmScreen = null;
		_confirmCancelAction = null;
		_settingsScreen = null;
		_journalScreen = null;
		_characterCreationScreen = null;
		_combatScreen = null;
		_spellScreen = null;
		_characterSheetScreen = null;
		_shopScreen = null;
	}

	private string ResolveLocationName(string locationId)
	{
		return _catalog.TryGet(locationId, out var location) ? location.Name : locationId;
	}

	private void StartNewGame(Character character)
	{
		ArgumentNullException.ThrowIfNull(character);

		if (!_flow.StartNewGame())
		{
			return;
		}

		ClearModals();
		_state.Reset();
		_state.SetCharacter(character);
		if (_items.TryGetValue("healing-herb", out var herb))
		{
			_state.AddItem(herb);
		}

		if (_archetypes.TryGetValue(character.ArchetypeId, out var archetype))
		{
			foreach (var spellId in archetype.Spells)
			{
				if (_spells.TryGetValue(spellId, out var spell))
				{
					_state.LearnSpell(spell);
				}
			}
		}

		_quest = _quests.Values.First();
		_location = _catalog.Get(StartingLocationId);
		_background = _backgrounds[_location.Id];
		PlayLocationMusic(_location);
		_state.Say(_location.Name);
		_movement = new PlayerMovement(_location.GetStartPosition(_background.Width, _background.Height));
		_hoveredHotspot = null;
		_pendingArrivalHotspot = null;
		_flipHero = false;
		_previousMouseState = default;
		_hud.SetHoverName(null);
		_desktop.Root = _hud;
		TryTriggerEncounter(EncounterTrigger.Enter);
		BeginTransition();
	}

	private void ReturnToTitle()
	{
		if (!_flow.ReturnToTitle())
		{
			return;
		}

		ClearModals();
		_hoveredHotspot = null;
		_pendingArrivalHotspot = null;
		_hud.SetHoverName(null);
		ShowTitle();
	}

	private void ShowVictory()
	{
		ClearModals();
		_audio?.StopMusic();
		_hoveredHotspot = null;
		_pendingArrivalHotspot = null;
		_hud.SetHoverName(null);
		_desktop.Root = new VictoryScreen(_quest, ShowCharacterCreationScreen, Exit);
		BeginTransition();
	}

	private void OnClientSizeChanged(object? sender, EventArgs e)
	{
		if (_graphics.IsFullScreen)
		{
			return;
		}

		var bounds = Window.ClientBounds;
		if (bounds.Width <= 0 || bounds.Height <= 0)
		{
			return;
		}

		if (_graphics.PreferredBackBufferWidth == bounds.Width && _graphics.PreferredBackBufferHeight == bounds.Height)
		{
			return;
		}

		_graphics.PreferredBackBufferWidth = bounds.Width;
		_graphics.PreferredBackBufferHeight = bounds.Height;
		_graphics.ApplyChanges();
	}
}
