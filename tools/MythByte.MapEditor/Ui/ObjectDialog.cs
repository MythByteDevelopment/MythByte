using System.Globalization;
using Microsoft.Xna.Framework;
using MythByte.MapEditor.Content;
using MythByte.MapEditor.Editing;
using MythByte.Shared.Maps;
using MythByte.Shared.World;

namespace MythByte.MapEditor.Ui;

public class ObjectDialog(EditorSession session, Action<IDialog> open) : IDialog
{
    private const int FieldHeight = 30;
    private const int LabelWidth = 150;

    private readonly ScrollState _propertyScroll = new();

    public bool Update(UiContext ui, Point windowSize)
    {
        if (session.SelectedObject is not { } selected)
            return true;

        var wasTyping = ui.HasFocus;
        var content = DialogFrame.Begin(ui, windowSize, $"{selected.Type.Replace('_', ' ')} #{selected.Id}", 720, 600);
        DrawProperties(ui, selected, new Rectangle(content.X, content.Y, content.Width, content.Height - DialogFrame.ButtonHeight - 12));

        if (ui.Button("Delete", DialogFrame.ButtonArea(content, 0, 2)))
        {
            session.DeleteSelectedObject();
            return true;
        }

        return ui.Button("OK", DialogFrame.ButtonArea(content, 1, 2), true) || (!wasTyping && (DialogFrame.Cancelled(ui) || DialogFrame.Confirmed(ui)));
    }

    private void DrawProperties(UiContext ui, MapObject selected, Rectangle area)
    {
        var y = area.Y;
        var prefix = $"object.{selected.Id}.";

        if (Field(ui, prefix + "name", "Name", selected.Name, area, y, prefix + "x") is { } name)
            session.UpdateSelectedObject(o => o with { Name = name });
        y += FieldHeight + 6;

        NumberField(ui, prefix + "x", "X (tiles)", selected.X / MapSize.X, area, y, prefix + "y", 0, (o, v) => o with { X = v * MapSize.X });
        y += FieldHeight + 6;
        NumberField(ui, prefix + "y", "Y (tiles)", selected.Y / MapSize.Y, area, y, prefix + "width", 0, (o, v) => o with { Y = v * MapSize.Y });
        y += FieldHeight + 6;
        NumberField(ui, prefix + "width", "Width", selected.Width / MapSize.X, area, y, prefix + "height", 0, (o, v) => o with { Width = v * MapSize.X });
        y += FieldHeight + 6;
        NumberField(ui, prefix + "height", "Height", selected.Height / MapSize.Y, area, y, null, 0, (o, v) => o with { Height = v * MapSize.Y });
        y += FieldHeight + 14;

        ui.Label("Properties", area.X, y + 8);
        if (ui.Button("Add property", new Rectangle(area.Right - 180, y, 180, FieldHeight)))
            open(new NameDialog("Add property", "Property name", AddProperty));
        y += FieldHeight + 6;

        var defaults = MapObjectTypes.DefaultProperties(selected.Type);
        var keys = selected.Properties.Keys.OrderBy(k => defaults.ContainsKey(k) ? 0 : 1).ThenBy(k => k, StringComparer.Ordinal).ToList();
        var list = new Rectangle(area.X, y, area.Width, Math.Max(FieldHeight + 6, area.Bottom - y));

        foreach (var (index, rowArea) in _propertyScroll.Rows(ui, list, keys.Count, FieldHeight + 6))
        {
            var key = keys[index];
            var removable = !defaults.ContainsKey(key);
            var fieldArea = new Rectangle(rowArea.X, rowArea.Y, rowArea.Width - (removable ? 36 : 0), rowArea.Height);

            if (Field(ui, prefix + "property." + key, key, selected.Properties[key], fieldArea, rowArea.Y, null) is { } value)
                session.UpdateSelectedObject(o => o with { Properties = With(o.Properties, key, value) });

            if (removable && ui.Button("X", new Rectangle(rowArea.Right - 30, rowArea.Y, 28, FieldHeight)))
                session.UpdateSelectedObject(o => o with { Properties = o.Properties.Where(p => p.Key != key).ToDictionary(p => p.Key, p => p.Value) });
        }
    }

    private Point MapSize => new(session.Document!.Map.TileWidth, session.Document.Map.TileHeight);

    private static string? Field(UiContext ui, string id, string label, string value, Rectangle area, int y, string? next)
    {
        ui.Label(label, area.X, y + 8, maxWidth: LabelWidth - 8);
        return ui.TextInput(id, value, new Rectangle(area.X + LabelWidth, y, area.Width - LabelWidth, FieldHeight), next);
    }

    private void NumberField(UiContext ui, string id, string label, double value, Rectangle area, int y, string? next, double minimum, Func<MapObject, double, MapObject> change)
    {
        if (Field(ui, id, label, value.ToString("0.###", CultureInfo.InvariantCulture), area, y, next) is not { } text)
            return;

        if (double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) && number >= minimum && number <= WorldDocumentRules.MaxMapSize)
            session.UpdateSelectedObject(o => change(o, number));
        else
            session.Report($"{label} must be a number from 0 to {WorldDocumentRules.MaxMapSize}.", true);
    }

    private void AddProperty(string name)
    {
        if (name.Length == 0)
            throw new ArgumentException("Give the property a name.");

        if (session.SelectedObject?.Properties.ContainsKey(name) ?? true)
            throw new ArgumentException($"This object already has a property '{name}'.");

        session.UpdateSelectedObject(o => o with { Properties = With(o.Properties, name, string.Empty) });
    }

    private static Dictionary<string, string> With(IReadOnlyDictionary<string, string> properties, string name, string value) =>
        new(properties) { [name] = value };
}
