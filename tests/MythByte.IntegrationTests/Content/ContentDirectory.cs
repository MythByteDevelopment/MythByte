namespace MythByte.IntegrationTests.Content;

public sealed class ContentDirectory : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"mythbyte-content-{Guid.NewGuid():N}");

    public ContentDirectory()
    {
        Directory.CreateDirectory(Path);
    }

    public ContentDirectory WithFile(string name, string json)
    {
        File.WriteAllText(System.IO.Path.Combine(Path, name), json);
        return this;
    }

    public ContentDirectory WithSkills(params string[] items) =>
        WithFile("skills.json", $$"""{ "schemaVersion": 1, "items": [{{string.Join(",", items)}}] }""");

    public static string Skill(string key = "attack", string effect = "Damage", int power = 20, int priority = 0) =>
        $$"""{ "key": "{{key}}", "nameKey": "skill.attack.name", "descriptionKey": "skill.attack.description", "effect": "{{effect}}", "power": {{power}}, "priority": {{priority}}, "isBasic": true }""";

    public void Dispose()
    {
        if (Directory.Exists(Path))
            Directory.Delete(Path, true);
    }
}
