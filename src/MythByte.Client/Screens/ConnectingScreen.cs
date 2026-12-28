using Microsoft.Extensions.Options;
using Microsoft.Xna.Framework;
using MythByte.Client.Connections;
using MythByte.Client.Input;
using MythByte.Client.Localization;
using MythByte.Client.Options;
using MythByte.Client.Rendering;
using MythByte.Shared.Network;

namespace MythByte.Client.Screens;

public class ConnectingScreen(IScreenManager screens, IScreenFactory factory, IGameConnection connection, IOptions<ClientOptions> options, ILocalizer texts) : IScreen
{
    private bool _started;
    private float _elapsed;

    public bool IsOverlay => false;

    public void Update(float elapsedSeconds, IInputService input)
    {
        if (!_started)
        {
            _started = true;
            connection.Connect();
            return;
        }

        _elapsed += elapsedSeconds;

        if (connection.Status == GameConnectionStatus.Connecting)
        {
            if (_elapsed < options.Value.ConnectTimeoutSeconds)
                return;

            connection.Disconnect();
        }

        screens.Replace(connection.Rejection is { Reason: RejectReason.OutdatedClient } rejection
            ? factory.CreateUpdate(rejection.Message)
            : factory.CreateWorld());
    }

    public void Draw(ICanvas canvas)
    {
        canvas.Fill(new Rectangle(0, 0, canvas.Width, canvas.Height), Palette.Background);
        canvas.TextCentered(texts.Get(UiTexts.ConnectingBusy), canvas.Height / 2 - PixelFont.MeasureHeight(8) / 2, 8, Palette.Parchment);
    }
}
