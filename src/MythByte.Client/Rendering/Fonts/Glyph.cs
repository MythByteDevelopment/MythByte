using Microsoft.Xna.Framework;

namespace MythByte.Client.Rendering.Fonts;

public sealed record Glyph(Rectangle Source, int Baseline, int Advance, bool Colored);
