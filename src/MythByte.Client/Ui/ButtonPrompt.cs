using MythByte.Client.Input;

namespace MythByte.Client.Ui;

public readonly record struct ButtonPrompt(string KeyText, GameAction Action, string LabelText);
