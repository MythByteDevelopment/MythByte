using Microsoft.Xna.Framework;

namespace MythByte.MapEditor.Ui;

public class RowsDialog(string title, IReadOnlyList<string> rows, string emptyText, Action<int> choose, params (string Text, Action Run)[] choices) : IDialog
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
            if (!ui.Row(rows[index], area, false))
                continue;

            choose(index);
            return true;
        }

        for (var i = 0; i < choices.Length; i++)
        {
            if (!ui.Button(choices[i].Text, DialogFrame.ButtonArea(content, i, choices.Length + 1)))
                continue;

            choices[i].Run();
            return true;
        }

        return ui.Button("Close", DialogFrame.ButtonArea(content, choices.Length, choices.Length + 1)) || DialogFrame.Cancelled(ui);
    }
}
