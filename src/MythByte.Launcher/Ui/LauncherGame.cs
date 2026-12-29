using Microsoft.Extensions.Options;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MythByte.Client.Input;
using MythByte.Client.Rendering;
using MythByte.Client.Rendering.Fonts;
using MythByte.Launcher.Options;
using MythByte.Launcher.Updates;

namespace MythByte.Launcher.Ui;

public class LauncherGame : Game
{
    private readonly IInputService _input;
    private readonly ITextureCache _textures;
    private readonly IGameFonts _fonts;
    private readonly ILauncherSession _session;
    private readonly LauncherScreen _screen;
    private SpriteBatch? _spriteBatch;
    private VirtualScreen? _virtualScreen;
    private Canvas? _canvas;
    private ButtonState _previousMouseButton;
    private bool _gamePadConnected;

    public LauncherGame(IOptions<LauncherOptions> options, IInputService input, ITextureCache textures, IGameFonts fonts, ILauncherSession session, LauncherScreen screen)
    {
        _input = input;
        _textures = textures;
        _fonts = fonts;
        _session = session;
        _screen = screen;

        _ = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = options.Value.WindowWidth,
            PreferredBackBufferHeight = options.Value.WindowHeight,
            SynchronizeWithVerticalRetrace = true
        };

        IsMouseVisible = true;
        Window.Title = "MythByte Launcher";
        _screen.CloseRequested += Exit;
    }

    protected override void Initialize()
    {
        base.Initialize();
        _session.Start();
    }

    protected override void LoadContent()
    {
        _textures.Initialize(GraphicsDevice);
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _virtualScreen = new VirtualScreen(GraphicsDevice);
        _canvas = new Canvas(_spriteBatch, GraphicsDevice, _textures, _fonts);
    }

    protected override void Update(GameTime gameTime)
    {
        var gamePad = GamePad.GetState(PlayerIndex.One);
        if (gamePad.IsConnected && !_gamePadConnected)
        {
            var capabilities = GamePad.GetCapabilities(PlayerIndex.One);
            _input.SetController(capabilities.DisplayName, capabilities.Identifier);
        }

        _gamePadConnected = gamePad.IsConnected;
        _input.Update(Keyboard.GetState(), gamePad);
        _screen.Update(_input, ReadClick());

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (_spriteBatch is null || _virtualScreen is null || _canvas is null)
            return;

        _virtualScreen.Begin();
        GraphicsDevice.Clear(Palette.Background);
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _screen.Draw(_canvas);
        _spriteBatch.End();
        _virtualScreen.End();

        GraphicsDevice.Clear(Color.Black);
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _spriteBatch.Draw(_virtualScreen.Target, Destination(), Color.White);
        _spriteBatch.End();

        base.Draw(gameTime);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _screen.CloseRequested -= Exit;
            _canvas?.Dispose();
            _virtualScreen?.Dispose();
            _spriteBatch?.Dispose();
        }

        base.Dispose(disposing);
    }

    private Point? ReadClick()
    {
        var mouse = Mouse.GetState();
        var clicked = IsActive && mouse.LeftButton == ButtonState.Pressed && _previousMouseButton == ButtonState.Released;
        _previousMouseButton = mouse.LeftButton;

        var destination = Destination();
        if (!clicked || !destination.Contains(mouse.Position))
            return null;

        return new Point(
            (mouse.X - destination.X) * VirtualScreen.Width / destination.Width,
            (mouse.Y - destination.Y) * VirtualScreen.Height / destination.Height);
    }

    private Rectangle Destination()
    {
        var parameters = GraphicsDevice.PresentationParameters;
        return Letterbox.Fit(parameters.BackBufferWidth, parameters.BackBufferHeight, VirtualScreen.Width, VirtualScreen.Height);
    }
}
