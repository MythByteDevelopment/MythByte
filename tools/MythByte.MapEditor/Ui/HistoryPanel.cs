using Microsoft.Xna.Framework;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.History;
using MythByte.MapEditor.Rendering;

namespace MythByte.MapEditor.Ui;

public class HistoryPanel(EditorSession session, MapHistory history, EditorCommands commands)
{
    private const string FromField = "history.from";
    private const string ToField = "history.to";
    private const int Padding = 10;
    private const int ButtonHeight = 30;
    private const int Gap = 8;

    private readonly ScrollState _scroll = new();
    private readonly ScrollState _cellScroll = new();

    public void Update(UiContext ui, Rectangle area)
    {
        ui.Panel(area);
        var content = new Rectangle(area.X + Padding, area.Y + Padding, area.Width - Padding * 2, area.Height - Padding * 2);
        if (history.Preview is { } preview)
            DrawPreview(ui, content, preview);
        else
            DrawHistory(ui, content);
    }

    private void DrawHistory(UiContext ui, Rectangle content)
    {
        var y = content.Y;
        if (ui.Button("Colour per person", Half(content, 0, y), history.ShowBlame))
            history.ToggleBlame();
        if (ui.Button("Deleted objects", Half(content, 1, y)))
            commands.ShowDeletedObjects();
        y += ButtonHeight + Gap;

        if (history.Cell is { } cell)
        {
            ui.Label($"Tile {cell.X}, {cell.Y}", content.X, y + 8);
            if (ui.Button("Back to the list", Half(content, 1, y)))
                history.ShowList();
            y += ButtonHeight + Gap;
        }
        else
        {
            y = DrawFilters(ui, content, y);
        }

        var list = new Rectangle(content.X, y, content.Width, content.Bottom - y - ButtonHeight - Gap);
        ui.Panel(list);
        if (history.Cell is null)
            DrawChanges(ui, list);
        else
            DrawCellChanges(ui, list);

        var bottom = content.Bottom - ButtonHeight;
        if (ui.Button("Turn back selected", Half(content, 0, bottom), enabled: history.SelectedChangeId is not null && !history.IsLoading))
            commands.PreviewRevert(history.PreviewSelected);
        if (history.Cell is null && ui.Button("Turn back all in list", Half(content, 1, bottom), enabled: history.CanRevertShown && !history.IsLoading))
            commands.PreviewRevert(history.PreviewShown);
    }

    private int DrawFilters(UiContext ui, Rectangle content, int y)
    {
        if (ui.Button(history.Person?.Name ?? "Everyone", Half(content, 0, y), history.Person is not null))
            commands.ChooseHistoryPerson();
        if (ui.Button(history.Layer ?? "All layers", Half(content, 1, y), history.Layer is not null))
            commands.ChooseHistoryLayer();
        y += ButtonHeight + Gap;

        DrawDate(ui, FromField, "From", Half(content, 0, y), history.From, ToField);
        DrawDate(ui, ToField, "To", Half(content, 1, y), history.To, FromField);
        y += ButtonHeight + Gap;

        if (history.Area is { } area)
        {
            ui.Label($"Area {area.X}, {area.Y}: {area.Width} x {area.Height}", content.X, y + 8);
            if (ui.Button("Whole map", Half(content, 1, y)))
                history.FilterArea(null);
        }
        else
        {
            ui.Label("Click a tile or object, or drag over an area", content.X, y + 8, Theme.TextMuted, content.Width);
        }

        return y + ButtonHeight + Gap;
    }

    private void DrawDate(UiContext ui, string field, string label, Rectangle area, DateTime? value, string next)
    {
        const int labelWidth = 48;
        ui.Label(label, area.X, area.Y + 8);
        var input = new Rectangle(area.X + labelWidth, area.Y, area.Width - labelWidth, area.Height);
        if (ui.TextInput(field, HistoryText.Date(value), input, next) is not { } typed)
            return;

        session.Try(() =>
        {
            var date = HistoryText.ReadDate(typed, field == ToField);
            history.FilterDates(field == FromField ? date : history.From, field == ToField ? date : history.To);
        });
    }

    private void DrawChanges(UiContext ui, Rectangle list)
    {
        if (history.Changes.Count == 0)
            ui.Label(history.IsLoading ? "Loading" : "No changes found", list.X + 8, list.Y + 10, Theme.TextMuted);

        var count = history.Changes.Count + (history.HasMore ? 1 : 0);
        foreach (var (index, row) in _scroll.Rows(ui, list, count, UiContext.RowHeight))
        {
            if (index == history.Changes.Count)
            {
                if (ui.Row("Show older changes", row, false) && !history.IsLoading)
                    history.LoadMore();
                continue;
            }

            var change = history.Changes[index];
            if (ui.Row(HistoryText.Of(change), row, history.SelectedChangeId == change.Id))
                history.SelectedChangeId = change.Id;
            ShowFullText(ui, row, HistoryText.Of(change));
        }
    }

    private void DrawCellChanges(UiContext ui, Rectangle list)
    {
        if (history.CellChanges.Count == 0)
            ui.Label(history.IsLoading ? "Loading" : "Nothing is known about this tile", list.X + 8, list.Y + 10, Theme.TextMuted);

        foreach (var (index, row) in _cellScroll.Rows(ui, list, history.CellChanges.Count, UiContext.RowHeight))
        {
            var change = history.CellChanges[index];
            if (ui.Row(HistoryText.Of(change), row, history.SelectedChangeId == change.ChangeId))
                history.SelectedChangeId = change.ChangeId;
            ShowFullText(ui, row, HistoryText.Of(change));
        }
    }

    private void DrawPreview(UiContext ui, Rectangle content, RevertPreview preview)
    {
        var y = content.Y;
        ui.Label("Turn back", content.X, y, scale: 3);
        y += 40;
        ui.Label($"This turns back {HistoryText.Counts(preview.Changes.Select(c => c.Key))}.", content.X, y, maxWidth: content.Width);
        y += 24;
        ui.Label("The map shows what comes back. Nothing is changed yet.", content.X, y, Theme.TextMuted, content.Width);
        y += 34;

        if (preview.Newer > 0)
        {
            var by = preview.NewerBy.Count == 0 ? string.Empty : $" by {string.Join(", ", preview.NewerBy)}";
            ui.Label($"{HistoryText.Count(preview.Newer, "place")} changed again later{by}.", content.X, y, maxWidth: content.Width);
            y += 24;
            ui.Label(preview.Request.IncludeNewer ? "Those newer changes are lost too." : "Those stay as they are now.", content.X, y, preview.Request.IncludeNewer ? Theme.Error : Theme.Text, content.Width);
            y += 28;
            if (ui.Button("Also turn back newer changes", new Rectangle(content.X, y, content.Width, ButtonHeight), preview.Request.IncludeNewer))
                history.ToggleNewer();
        }

        var bottom = content.Bottom - ButtonHeight;
        if (ui.Button("Turn back", Half(content, 0, bottom), true, preview.Changes.Count > 0))
            session.Try(history.ApplyPreview);
        else if (ui.Button("Cancel", Half(content, 1, bottom)))
            history.CancelPreview();
    }

    private static void ShowFullText(UiContext ui, Rectangle row, string text)
    {
        if (ui.IsOver(row))
            ui.ShowTooltip(text);
    }

    private static Rectangle Half(Rectangle content, int index, int y)
    {
        var width = (content.Width - Gap) / 2;
        return new Rectangle(content.X + index * (width + Gap), y, width, ButtonHeight);
    }
}
