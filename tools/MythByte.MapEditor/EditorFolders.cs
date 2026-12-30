namespace MythByte.MapEditor;

public static class EditorFolders
{
    public static string User { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create),
        "MythByte",
        "map-editor");

    public static string Downloads { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "Downloads");

    public static string Drafts => Path.Combine(User, "drafts");
    public static string Stamps => Path.Combine(User, "stamps");
    public static string Update => Path.Combine(User, "update");
}
