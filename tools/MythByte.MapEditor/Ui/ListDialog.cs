using Microsoft.Xna.Framework;

namespace MythByte.MapEditor.Ui;

public class ListDialog(string title, IReadOnlyList<string> rows, string emptyText, Action<string>? choose = null) : IDialog
{
    private readonly ScrollState _scroll = new();

    public bool Update(UiContext ui, Point windowSize)
    {
        var content = DialogFrame.Begin(ui, windowSize, title, 900, 600);
        var list = new Rectangle(content.X, content.Y, content.Width, content.Height - DialogFrame.ButtonHeight - 16);
        ui.Panel(list);

        if (rows.Count == 0)
            ui.Label(emptyText, list.X + 8, list.Y + 10, maxWidth: list.Width - 16);

        foreach (var (index, area) in _scroll.Rows(ui, list, rows.Count, UiContext.RowHeight))
        {
            if (!ui.Row(rows[index], area, false) || choose is null)
                continue;

            choose(rows[index]);
            return true;
        }

        return ui.Button(choose is null ? "Close" : "Cancel", DialogFrame.ButtonArea(content, 0, 1)) || DialogFrame.Cancelled(ui);
    }
}
