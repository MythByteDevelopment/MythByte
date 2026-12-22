using Microsoft.Xna.Framework;

namespace MythByte.MapEditor.Rendering;

public static class EditorColors
{
    public static readonly Color Collision = new Color(170, 52, 44) * 0.45f;
    public static readonly Color Encounter = new Color(74, 102, 160) * 0.45f;
    public static readonly Color GridLine = new Color(0, 0, 0) * 0.3f;
    public static readonly Color Selection = new Color(216, 203, 168) * 0.3f;
    public static readonly Color ObjectFill = new Color(74, 102, 160) * 0.35f;
    public static readonly Color ObjectLine = new(120, 150, 200);
    public static readonly Color Spawn = new(196, 160, 70);
    public static readonly Color Error = new(214, 92, 78);
}
