using Microsoft.Extensions.Options;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MythByte.Client.Input;
using MythByte.Client.Rendering;
using MythByte.MapEditor.Input;
using MythByte.MapEditor.Options;
using MythByte.MapEditor.Rendering;
using MythByte.MapEditor.Ui;

namespace MythByte.MapEditor;

public class MapEditorGame : Game
{
    private readonly IInputService _keyboard;
    private readonly MouseInput _mouse;
    private readonly EditorScreen _screen;
    private SpriteBatch? _spriteBatch;
    private EditorTextureCache? _textures;
    private EditorCanvas? _canvas;
    private bool _exitConfirmed;

    public MapEditorGame(IOptions<MapEditorOptions> options, IInputService keyboard, MouseInput mouse, EditorScreen screen)
    {
        _keyboard = keyboard;
        _mouse = mouse;
        _screen = screen;

        _ = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = options.Value.WindowWidth,
            PreferredBackBufferHeight = options.Value.WindowHeight,
            SynchronizeWithVerticalRetrace = true
        };

        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.Title = "MythByte map editor";
        Window.TextInput += OnTextInput;
        _screen.ExitConfirmed += OnExitConfirmed;
        _screen.Refreshed += LoadTextures;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        LoadTextures();
        _screen.LoadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        var mouse = Mouse.GetState();
        _keyboard.Update(IsActive ? Keyboard.GetState() : default, default);
        _mouse.Update(IsActive ? mouse : new MouseState(mouse.X, mouse.Y, mouse.ScrollWheelValue, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released));
        _screen.Update((float)gameTime.ElapsedGameTime.TotalSeconds, GraphicsDevice.Viewport.Bounds.Size);

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Theme.Background);

        if (_spriteBatch is not null && _canvas is not null)
        {
            _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
            _screen.Draw(_canvas);
            _spriteBatch.End();
        }

        base.Draw(gameTime);
    }

    protected override void OnExiting(object sender, ExitingEventArgs args)
    {
        if (!_exitConfirmed)
        {
            _screen.RequestExit();
            args.Cancel = !_exitConfirmed;
        }

        base.OnExiting(sender, args);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _screen.ExitConfirmed -= OnExitConfirmed;
            _screen.Refreshed -= LoadTextures;
            _canvas?.Dispose();
            _textures?.Dispose();
            _spriteBatch?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void LoadTextures()
    {
        _canvas?.Dispose();
        _textures?.Dispose();
        _textures = new EditorTextureCache();
        _textures.Initialize(GraphicsDevice);
        _canvas = new EditorCanvas(_spriteBatch!, GraphicsDevice, _textures);
    }

    private void OnExitConfirmed()
    {
        _exitConfirmed = true;
        Exit();
    }

    private void OnTextInput(object? sender, TextInputEventArgs e) => _keyboard.AddTypedCharacter(e.Character);
}
