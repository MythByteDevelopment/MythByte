namespace MythByte.MapEditor.Ui;

public sealed record MenuItem(string Text, string Shortcut, Action Run, bool Enabled = true, bool Active = false);
