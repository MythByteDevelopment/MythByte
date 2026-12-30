using Microsoft.Xna.Framework;

namespace MythByte.MapEditor.Rendering;

public static class Theme
{
    public static readonly Color Background = new(24, 25, 28);
    public static readonly Color Panel = new(33, 35, 39);
    public static readonly Color Control = new(50, 53, 59);
    public static readonly Color ControlHover = new(68, 72, 80);
    public static readonly Color Border = new(62, 66, 74);
    public static readonly Color ScrollBar = new(98, 103, 114);
    public static readonly Color Text = new(226, 228, 233);
    public static readonly Color TextMuted = new(138, 143, 154);
    public static readonly Color Accent = new(47, 107, 201);
    public static readonly Color Error = new(240, 112, 102);
    public static readonly Color Live = new(116, 196, 128);
    public static readonly Color Outline = new(255, 255, 255);

    public static readonly Color Collision = new Color(214, 64, 56) * 0.4f;
    public static readonly Color Encounter = new Color(64, 124, 224) * 0.4f;
    public static readonly Color GridLine = new Color(0, 0, 0) * 0.3f;
    public static readonly Color Selection = new Color(120, 170, 255) * 0.3f;
    public static readonly Color ObjectFill = new Color(64, 124, 224) * 0.35f;
    public static readonly Color ObjectLine = new(120, 170, 255);
    public static readonly Color Spawn = new(255, 196, 64);

    public static readonly Color Note = new(255, 226, 120);
    public static readonly Color NoteFill = new Color(255, 226, 120) * 0.18f;
    public static readonly Color NoteResolved = new(150, 156, 168);
    public static readonly Color NoteIcon = new(40, 36, 20);

    private static readonly Color[] People =
    [
        new(255, 112, 146),
        new(92, 208, 220),
        new(255, 156, 72),
        new(154, 214, 92),
        new(186, 138, 255),
        new(255, 220, 92),
        new(88, 164, 255),
        new(236, 124, 226),
        new(72, 200, 154),
        new(214, 160, 116)
    ];

    public static Color Person(int number) => People[number % People.Length];
}
