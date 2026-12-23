using MythByte.Client.Input;

namespace MythByte.Client.Ui;

public readonly record struct ButtonPrompt(string Key, GameAction Action, string Label);
