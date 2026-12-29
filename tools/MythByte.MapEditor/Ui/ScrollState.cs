using Microsoft.Xna.Framework;
using MythByte.MapEditor.Rendering;

namespace MythByte.MapEditor.Ui;

public class ScrollState
{
    private const int WheelRows = 2;
    private const int BarWidth = 4;

    public int First { get; private set; }

    public IEnumerable<(int Index, Rectangle Area)> Rows(UiContext ui, Rectangle area, int count, int rowHeight, int wheelRows = WheelRows)
    {
        var visible = Math.Max(1, area.Height / rowHeight);
        First = Math.Clamp(First - ui.WheelOver(area) * wheelRows, 0, Math.Max(0, count - visible));

        if (count > visible)
        {
            var height = Math.Max(12, area.Height * visible / count);
            var y = area.Y + (area.Height - height) * First / (count - visible);
            ui.Canvas.Fill(new Rectangle(area.Right - BarWidth, y, BarWidth, height), Theme.ScrollBar);
        }

        return Enumerable.Range(First, Math.Min(visible, count - First))
            .Select(i => (i, new Rectangle(area.X + 1, area.Y + (i - First) * rowHeight, area.Width - BarWidth - 2, rowHeight)))
            .ToList();
    }
}
