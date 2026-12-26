using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Options;
using MythByte.Client.Options;
using MythByte.Networking.Transport;
using MythByte.Shared.Network;
using MythByte.Shared.Versioning;

namespace MythByte.Client.Connections;

public class GameConnection : IGameConnection
{
    private readonly IClientTransport _transport;
    private readonly ClientOptions _options;
    private readonly string _version = AppVersion.Of(typeof(GameConnection).Assembly);
    private Task<IPAddress[]>? _lookup;

    public GameConnection(IClientTransport transport, IOptions<ClientOptions> options)
    {
        _transport = transport;
        _options = options.Value;
        _transport.Connected += OnConnected;
        _transport.Disconnected += OnDisconnected;
    }

    public GameConnectionStatus Status { get; private set; }
    public ConnectRejected? Rejection { get; private set; }

    public void Connect()
    {
        Disconnect();
        Status = GameConnectionStatus.Connecting;
        _lookup = Dns.GetHostAddressesAsync(_options.GameServerHost);
    }

    public void Poll()
    {
        if (_lookup is { IsCompleted: true } lookup)
        {
            _lookup = null;
            ConnectTo(lookup);
        }

        _transport.Poll();
    }

    public void Disconnect()
    {
        _lookup = null;
        _transport.Disconnect();
        Rejection = null;
        Status = GameConnectionStatus.Disconnected;
    }

    private void ConnectTo(Task<IPAddress[]> lookup)
    {
        var address = lookup.IsCompletedSuccessfully
            ? lookup.Result.OrderBy(candidate => candidate.AddressFamily == AddressFamily.InterNetwork ? 0 : 1).FirstOrDefault()
            : null;

        if (address is null)
        {
            _ = lookup.Exception;
            Status = GameConnectionStatus.Disconnected;
            return;
        }

        _transport.Connect(address.ToString(), _options.GameServerPort, new ConnectRequest(Protocol.Version, _version), _options.DisconnectTimeoutMilliseconds);
    }

    private void OnConnected() => Status = GameConnectionStatus.Connected;

    private void OnDisconnected(DisconnectCause cause, ConnectRejected? rejection)
    {
        Rejection = rejection;
        Status = cause == DisconnectCause.Rejected && rejection is not null ? GameConnectionStatus.Rejected : GameConnectionStatus.Disconnected;
    }
}
