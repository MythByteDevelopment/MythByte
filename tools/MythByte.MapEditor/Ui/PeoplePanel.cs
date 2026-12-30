using Microsoft.Xna.Framework;
using MythByte.MapEditor.Live;
using MythByte.MapEditor.Rendering;

namespace MythByte.MapEditor.Ui;

public static class PeoplePanel
{
    private const int Width = 250;
    private const int Margin = 10;
    private const int Swatch = 12;

    public static Rectangle Area(Rectangle viewport, int people) =>
        new(viewport.Right - Width - Margin - 12, viewport.Y + Margin, Width, people * UiContext.RowHeight + 8);

    public static void Draw(UiContext ui, Rectangle viewport, LiveSession live)
    {
        var people = live.People.ToList();
        if (people.Count == 0)
            return;

        var area = Area(viewport, people.Count);
        ui.Panel(area);
        for (var i = 0; i < people.Count; i++)
        {
            var person = people[i];
            var y = area.Y + 4 + i * UiContext.RowHeight;
            var name = person.EditorId == live.EditorId ? $"{person.Name} (you)" : person.Name;
            var layer = person.Cursor.Layer;
            var layerWidth = EditorFont.MeasureWidth(layer, UiContext.TextScale);
            ui.Canvas.Fill(new Rectangle(area.X + 8, y + (UiContext.RowHeight - Swatch) / 2, Swatch, Swatch), Theme.Person(person.Color));
            ui.Label(name, area.X + 28, y + 6, maxWidth: Width - layerWidth - 48);
            ui.Label(layer, area.Right - layerWidth - 8, y + 6, Theme.TextMuted);
        }
    }
}
