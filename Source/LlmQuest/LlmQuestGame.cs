using AssetManagementBase;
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
    private const string StartingLocationId = "village-square";
    private const float WalkAreaBottom = 660f;

    private readonly GraphicsDeviceManager _graphics;
    private readonly GameFlow _flow = new();
    private AssetManager _assets = null!;
    private SpriteBatch _spriteBatch = null!;
    private Desktop _desktop = null!;
    private GameHud _hud = null!;
    private DialogueScreen? _dialogueScreen;
    private AdventureState _state = null!;
    private LocationCatalog _catalog = null!;
    private Dictionary<string, Texture2D> _backgrounds = null!;
    private Location _location = null!;
    private Quest _quest = null!;
    private Dictionary<string, Item> _items = null!;
    private Dictionary<string, Dialogue> _dialogues = null!;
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

    public LlmQuestGame()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = WindowWidth,
            PreferredBackBufferHeight = WindowHeight,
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

        var assetsRoot = Path.Combine(AppContext.BaseDirectory, "Assets", "Binary");
        _assets = AssetManager.CreateFileAssetManager(assetsRoot);
        MyraAssets.DefaultAssetManager = _assets;
        Stylesheet.Current = _assets.LoadStylesheet("UI/styles.xmms");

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

        GameDataValidator.Validate(locations, items, quests, dialogues);
        _quest = quests[0];
        _interactions = new InteractionEngine(_items, goToLocation: TravelToLocation, startDialogue: StartDialogue);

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
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _movement = new PlayerMovement(_location.GetStartPosition(_background.Width, _background.Height));

        _state = new AdventureState();

        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _desktop = new Desktop();
        _hud = new GameHud(_state, _itemIcons);
        ShowTitle();
    }

    protected override void Update(GameTime gameTime)
    {
        if (_flow.Mode == GameMode.Playing && _dialogueScreen is null)
        {
            var elapsedSeconds = gameTime.ElapsedGameTime.TotalSeconds;
            if (_movement.Update(elapsedSeconds) && _pendingArrivalHotspot is not null)
            {
                var arrivedHotspot = _pendingArrivalHotspot;
                _pendingArrivalHotspot = null;
                ExecuteInteraction(arrivedHotspot, Verb.Walk, selectedItem: null);
            }

            if (_flow.Mode == GameMode.Playing && _dialogueScreen is null)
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
        _previousKeyboardState = keyboardState;

        if (escapePressed)
        {
            if (_dialogueScreen is not null)
            {
                CloseDialogue();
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

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);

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
        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _desktop.Dispose();
        _spriteBatch.Dispose();
        _pixel.Dispose();
        _hero.Dispose();
        foreach (var background in _backgrounds.Values)
        {
            background.Dispose();
        }
        foreach (var icon in _itemIcons.Values)
        {
            icon.Dispose();
        }
        _assets.Unload();
        base.UnloadContent();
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

    private void ShowTitle()
    {
        _desktop.Root = new TitleScreen(StartNewGame, Exit);
    }

    private void StartNewGame()
    {
        if (!_flow.StartNewGame())
        {
            return;
        }

        _state.Reset();
        _location = _catalog.Get(StartingLocationId);
        _background = _backgrounds[_location.Id];
        _state.Say(_location.Name);
        _movement = new PlayerMovement(_location.GetStartPosition(_background.Width, _background.Height));
        _hoveredHotspot = null;
        _pendingArrivalHotspot = null;
        _flipHero = false;
        _previousMouseState = default;
        _hud.SetHoverName(null);
        _desktop.Root = _hud;
    }

    private void ReturnToTitle()
    {
        if (!_flow.ReturnToTitle())
        {
            return;
        }

        _hoveredHotspot = null;
        _pendingArrivalHotspot = null;
        _hud.SetHoverName(null);
        _desktop.Root = new TitleScreen(StartNewGame, Exit);
    }

    private void ShowVictory()
    {
        _hoveredHotspot = null;
        _pendingArrivalHotspot = null;
        _hud.SetHoverName(null);
        _desktop.Root = new VictoryScreen(_quest, StartNewGame, Exit);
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
