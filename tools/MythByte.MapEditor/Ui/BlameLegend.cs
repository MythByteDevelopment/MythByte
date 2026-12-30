using Microsoft.Xna.Framework;
using MythByte.MapEditor.History;
using MythByte.MapEditor.Rendering;

namespace MythByte.MapEditor.Ui;

public static class BlameLegend
{
    private const int Width = 220;
    private const int Margin = 10;
    private const int Swatch = 12;

    public static void Draw(UiContext ui, Rectangle viewport, BlameMap blame)
    {
        if (blame.People.Count == 0)
            return;

        var area = new Rectangle(viewport.X + Margin, viewport.Y + Margin, Width, blame.People.Count * UiContext.RowHeight + 8);
        ui.Panel(area);
        for (var i = 0; i < blame.People.Count; i++)
        {
            var y = area.Y + 4 + i * UiContext.RowHeight;
            ui.Canvas.Fill(new Rectangle(area.X + 8, y + (UiContext.RowHeight - Swatch) / 2, Swatch, Swatch), Theme.Person(i));
            ui.Label(blame.People[i].Name, area.X + 28, y + 6, maxWidth: Width - 36);
        }
    }
}
