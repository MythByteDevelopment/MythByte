using Microsoft.Xna.Framework;
using MythByte.MapEditor.Rendering;
using MythByte.MapEditor.Server;
using MythByte.MapEditor.Updates;

namespace MythByte.MapEditor.Ui;

public class LoginView(MapStorage storage, ServerWork work, EditorUpdater updater, Action exit)
{
    private const string NameField = "login.name";
    private const string PasswordField = "login.password";

    private string _name = string.Empty;
    private string _password = string.Empty;
    private string _message = string.Empty;
    private bool _opened;

    public void Show(string message)
    {
        _message = message;
        _password = string.Empty;
        _opened = false;
    }

    public void Update(UiContext ui, Point windowSize)
    {
        if (!_opened)
        {
            ui.Focus(_name.Length == 0 ? NameField : PasswordField, string.Empty);
            _opened = true;
        }

        var content = DialogFrame.Begin(ui, windowSize, "MythByte map editor", 520, 440);
        var update = updater.State;
        if (update.Phase == UpdatePhase.Restarting)
        {
            exit();
            return;
        }

        var busy = work.IsBusy || update.IsBusy;
        ui.Enabled = !busy;
        DrawUpdate(ui, new Rectangle(content.X, content.Y + 250, content.Width, 34), update);
        ui.Label("Log in with your MythByte account.", content.X, content.Y, Theme.TextMuted);
        ui.Label("Username or email", content.X, content.Y + 40);
        _name = ui.TextInput(NameField, _name, new Rectangle(content.X, content.Y + 62, content.Width, 34), PasswordField) ?? _name;
        ui.Label("Password", content.X, content.Y + 112);
        _password = ui.TextInput(PasswordField, _password, new Rectangle(content.X, content.Y + 134, content.Width, 34), NameField, masked: true) ?? _password;

        if (work.IsBusy)
            ui.Label(work.Label + "...", content.X, content.Y + 186, Theme.TextMuted, content.Width);
        else
            DrawMessage(ui, content);

        if (ui.Button("Exit", DialogFrame.ButtonArea(content, 0, 2), enabled: !busy))
        {
            exit();
            return;
        }

        if (!ui.Button("Log in", DialogFrame.ButtonArea(content, 1, 2), true, !busy) && (busy || !DialogFrame.Confirmed(ui)))
            return;

        LogIn();
    }

    private void DrawUpdate(UiContext ui, Rectangle area, UpdateState update)
    {
        var textY = area.Y + 10;
        var buttonArea = new Rectangle(area.Right - 110, area.Y, 110, area.Height);
        var textWidth = area.Width - 122;

        switch (update.Phase)
        {
            case UpdatePhase.None:
                ui.Label($"Version {updater.CurrentVersion}", area.X, textY, Theme.TextMuted);
                break;
            case UpdatePhase.Available:
                ui.Label($"Version {update.NewVersion} is available.", area.X, textY, maxWidth: textWidth);
                if (ui.Button("Update", buttonArea))
                    updater.Install();
                break;
            case UpdatePhase.Failed:
                ui.Label(update.Message, area.X, textY, Theme.Error, update.NewVersion is null ? area.Width : textWidth);
                if (update.NewVersion is not null && ui.Button("Try again", buttonArea))
                    updater.Install();
                break;
            case UpdatePhase.Downloading:
                ui.Label($"Downloading version {update.NewVersion}: {update.Percent}%", area.X, textY, maxWidth: area.Width);
                break;
            default:
                ui.Label($"Installing version {update.NewVersion}...", area.X, textY, maxWidth: area.Width);
                break;
        }
    }

    private void LogIn()
    {
        if (string.IsNullOrWhiteSpace(_name) || _password.Length == 0)
        {
            _message = "Fill in your username or email and your password.";
            return;
        }

        var password = _password;
        Show(string.Empty);
        storage.LogIn(_name.Trim(), password);
    }

    private void DrawMessage(UiContext ui, Rectangle content)
    {
        var rest = _message;
        for (var y = content.Y + 182; rest.Length > 0 && y < content.Y + 236; y += 20)
        {
            var fits = EditorFont.CharactersThatFit(rest, content.Width, UiContext.TextScale);
            var end = fits == rest.Length ? fits : rest.LastIndexOf(' ', fits - 1);
            end = end <= 0 ? fits : end;
            ui.Label(rest[..end], content.X, y, Theme.Error);
            rest = rest[end..].TrimStart();
        }
    }
}
