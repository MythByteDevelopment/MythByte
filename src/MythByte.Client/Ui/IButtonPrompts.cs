using MythByte.Client.Rendering;

namespace MythByte.Client.Ui;

public interface IButtonPrompts
{
    void Draw(ICanvas canvas, IReadOnlyList<ButtonPrompt> prompts, int x, int y, int scale);
    void DrawCentered(ICanvas canvas, IReadOnlyList<ButtonPrompt> prompts, int y, int scale);
}
