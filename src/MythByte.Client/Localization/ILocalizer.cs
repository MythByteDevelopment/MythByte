using MythByte.Shared.Localization;

namespace MythByte.Client.Localization;

public interface ILocalizer
{
    string Language { get; }
    string Get(string key, params (string Name, object Value)[] arguments);
    string Get(TextMessage message, string? fallback = null);
}
