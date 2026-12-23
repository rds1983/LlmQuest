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

    private readonly GraphicsDeviceManager _graphics;
    private AssetManager _assets = null!;
    private SpriteBatch _spriteBatch = null!;
    private Desktop _desktop = null!;
    private AdventureState _state = null!;
    private Texture2D _background = null!;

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

        var location = locations[0];
        _background = _assets.LoadTexture2D(GraphicsDevice, location.Background);
        _state = new AdventureState();
        _state.Say(location.Name);
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _desktop = new Desktop();
        _desktop.Root = new GameHud(_state);
    }

    protected override void Update(GameTime gameTime)
    {
        if (Keyboard.GetState().IsKeyDown(Keys.Escape))
        {
            Exit();
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);

        var viewport = GraphicsDevice.Viewport;
        var destination = ViewportFit.Fit(_background.Width, _background.Height, viewport.Width, viewport.Height);
        if (destination.Width > 0 && destination.Height > 0)
        {
            _spriteBatch.Begin(samplerState: SamplerState.LinearClamp);
            _spriteBatch.Draw(_background, destination, Color.White);
            _spriteBatch.End();
        }

        _desktop.Render();
        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _desktop.Dispose();
        _spriteBatch.Dispose();
        _background.Dispose();
        _assets.Unload();
        base.UnloadContent();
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
