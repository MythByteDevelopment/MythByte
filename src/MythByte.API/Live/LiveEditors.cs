using Microsoft.AspNetCore.SignalR;
using MythByte.Application.World.Live;
using MythByte.Shared.World.Live;

namespace MythByte.API.Live;

public class LiveEditors(IHubContext<WorldHub, ILiveEditor> hub) : ILiveEditors
{
    public ILiveEditor Of(IReadOnlyList<string> connectionIds) => hub.Clients.Clients(connectionIds);
}
