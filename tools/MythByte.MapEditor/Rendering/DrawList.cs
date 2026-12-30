using Microsoft.Xna.Framework;

namespace MythByte.MapEditor.Rendering;

public class DrawList : IEditorCanvas
{
    private readonly List<Command> _commands = [];

    public int Width { get; private set; }
    public int Height { get; private set; }
    public IEnumerable<string> Texts => _commands.Where(c => c.Kind == CommandKind.Text).Select(c => c.Value);
    public IEnumerable<string> Sprites => _commands.Where(c => c.Kind == CommandKind.Sprite).Select(c => c.Value);

    public void Reset(int width, int height)
    {
        Width = width;
        Height = height;
        _commands.Clear();
    }

    public void Fill(Rectangle area, Color color) => _commands.Add(new Command(CommandKind.Fill, string.Empty, default, area, 0, color));

    public void Sprite(string texturePath, Rectangle source, Rectangle destination) =>
        _commands.Add(new Command(CommandKind.Sprite, texturePath, source, destination, 0, Color.White));

    public void Text(string text, Vector2 position, int scale, Color color) =>
        _commands.Add(new Command(CommandKind.Text, text, default, new Rectangle((int)position.X, (int)position.Y, 0, 0), scale, color));

    public void TextCentered(string text, int y, int scale, Color color) =>
        Text(text, new Vector2((Width - EditorFont.MeasureWidth(text, scale)) / 2, y), scale, color);

    public void TitleCentered(string text, int y, int scale, Color color) => TextCentered(text, y, scale, color);

    public int MeasureText(string text, int scale) => EditorFont.MeasureWidth(text, scale);

    public int TextHeight(int scale) => EditorFont.MeasureHeight(scale);

    public void Icon(string icon, Rectangle area, Color color) => _commands.Add(new Command(CommandKind.Icon, icon, default, area, 0, color));

    public void Replay(IEditorCanvas canvas)
    {
        foreach (var command in _commands)
        {
            switch (command.Kind)
            {
                case CommandKind.Fill:
                    canvas.Fill(command.Destination, command.Color);
                    break;
                case CommandKind.Sprite:
                    canvas.Sprite(command.Value, command.Source, command.Destination);
                    break;
                case CommandKind.Text:
                    canvas.Text(command.Value, command.Destination.Location.ToVector2(), command.Scale, command.Color);
                    break;
                case CommandKind.Icon:
                    canvas.Icon(command.Value, command.Destination, command.Color);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(canvas), command.Kind, null);
            }
        }
    }

    private enum CommandKind
    {
        Fill,
        Sprite,
        Text,
        Icon
    }

    private readonly record struct Command(CommandKind Kind, string Value, Rectangle Source, Rectangle Destination, int Scale, Color Color);
}
