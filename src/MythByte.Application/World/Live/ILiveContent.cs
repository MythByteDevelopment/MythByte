using MythByte.Shared.World.Live;

namespace MythByte.Application.World.Live;

public interface ILiveContent
{
    LiveApplied Apply(LiveBatch batch, int sequence, Guid editorId);
    string Write();
}
