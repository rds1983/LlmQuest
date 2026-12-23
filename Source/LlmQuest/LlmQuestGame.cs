using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Myra;
using Myra.Graphics2D.UI;

namespace LlmQuest;

public class LlmQuestGame : Game
{
    public const int WindowWidth = 1280;
    public const int WindowHeight = 720;

    private readonly GraphicsDeviceManager _graphics;
    private Desktop _desktop = null!;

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
        _desktop = new Desktop();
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
        _desktop.Render();

        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _desktop.Dispose();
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
