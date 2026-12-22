using Microsoft.Xna.Framework;
using MythByte.MapEditor.Content;
using MythByte.MapEditor.Editing;
using MythByte.Shared.Maps;

namespace MythByte.MapEditor.Ui;

public class ObjectPanel(EditorSession session, SpriteLibrary sprites)
{
    private const int SpriteRows = 5;

    private readonly ScrollState _spriteScroll = new();

    public void Update(UiContext ui, Rectangle area)
    {
        ui.Panel(area);
        var x = area.X + 10;
        var y = area.Y + 14;
        var width = area.Width - 20;

        ui.Label("Double-click the map to place or edit", x, y);
        y += 24;

        var half = (width - 8) / 2;
        for (var i = 0; i < MapObjectTypes.All.Count; i++)
        {
            var type = MapObjectTypes.All[i];
            if (ui.Button(type.Replace('_', ' '), new Rectangle(x + i % 2 * (half + 8), y + i / 2 * 34, half, 30), session.ObjectType == type))
                session.ObjectType = type;
        }

        y += (MapObjectTypes.All.Count + 1) / 2 * 34 + 10;

        if (session.ObjectType == MapObjectTypes.Sprite || session.SelectedObject?.Type == MapObjectTypes.Sprite)
            y = DrawSprites(ui, x, y, width);

        ui.Label(session.SelectedObject is { } selected ? $"Selected: {selected.Type} #{selected.Id} {selected.Name}" : "No object selected", x, y + 4, maxWidth: width);
    }

    private int DrawSprites(UiContext ui, int x, int y, int width)
    {
        ui.Label("Sprites", x, y + 4);
        var list = new Rectangle(x, y + 24, width, SpriteRows * UiContext.RowHeight);
        ui.Panel(list);

        if (sprites.Sprites.Count == 0)
            ui.Label("No PNG files in Content/Sprites yet", list.X + 8, list.Y + 8, maxWidth: list.Width - 16);

        foreach (var (index, rowArea) in _spriteScroll.Rows(ui, list, sprites.Sprites.Count, UiContext.RowHeight))
        {
            var sprite = sprites.Sprites[index];
            ui.Canvas.Sprite(sprite.Path, new Rectangle(0, 0, sprite.Width, sprite.Height), new Rectangle(rowArea.X + 4, rowArea.Y + 1, 24, 24));
            if (!ui.Row(sprite.Key, new Rectangle(rowArea.X + 32, rowArea.Y, rowArea.Width - 32, rowArea.Height), session.ObjectSprite == sprite.Key))
                continue;

            session.ObjectSprite = sprite.Key;
            if (session.SelectedObject is { Type: MapObjectTypes.Sprite } selected && selected.Sprite != sprite.Key)
            {
                session.UpdateSelectedObject(o => o with
                {
                    Width = sprite.Width,
                    Height = sprite.Height,
                    Properties = new Dictionary<string, string>(o.Properties) { [MapObjectTypes.SpriteProperty] = sprite.Key }
                });
            }
        }

        return list.Bottom + 12;
    }
}
