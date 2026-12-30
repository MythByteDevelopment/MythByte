using MythByte.Shared.World.Live;

namespace MythByte.Application.World.Live;

public interface ILiveEditors
{
    ILiveEditor Of(IReadOnlyList<string> connectionIds);
}
