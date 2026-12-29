using Microsoft.Xna.Framework;

namespace MythByte.MapEditor.Ui;

public class ChoiceDialog(string title, IReadOnlyList<string> lines, params (string Text, Action Run)[] choices) : IDialog
{
    private const int Width = 900;
    private const int LineHeight = 24;

    public bool Update(UiContext ui, Point windowSize)
    {
        var content = DialogFrame.Begin(ui, windowSize, title, Width, 190 + lines.Count * LineHeight);
        for (var i = 0; i < lines.Count; i++)
            ui.Label(lines[i], content.X, content.Y + i * LineHeight, maxWidth: content.Width);

        for (var i = 0; i < choices.Length; i++)
        {
            if (!ui.Button(choices[i].Text, DialogFrame.ButtonArea(content, i, choices.Length + 1), i == 0))
                continue;

            choices[i].Run();
            return true;
        }

        return ui.Button("Cancel", DialogFrame.ButtonArea(content, choices.Length, choices.Length + 1)) || DialogFrame.Cancelled(ui);
    }
}
