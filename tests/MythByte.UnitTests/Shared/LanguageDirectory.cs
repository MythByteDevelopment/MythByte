using System.Text.Json;

namespace MythByte.UnitTests.Shared;

public sealed class LanguageDirectory : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"mythbyte-languages-{Guid.NewGuid():N}");

    public LanguageDirectory()
    {
        Directory.CreateDirectory(Path);
    }

    public LanguageDirectory WithFile(string name, params (string Key, string Text)[] texts) =>
        WithJson(name, JsonSerializer.Serialize(new { schemaVersion = 1, texts = texts.ToDictionary(t => t.Key, t => t.Text) }));

    public LanguageDirectory WithJson(string name, string json)
    {
        var path = System.IO.Path.Combine(Path, name);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllText(path, json);

        return this;
    }

    public void Dispose()
    {
        if (Directory.Exists(Path))
            Directory.Delete(Path, true);
    }
}
