using Microsoft.Xna.Framework;
using MythByte.Client.Rendering;

namespace MythByte.Client.World;

public interface IWorldScene
{
    string MapName { get; }
    Point PlayerTile { get; }
    void Draw(ICanvas canvas);
}
