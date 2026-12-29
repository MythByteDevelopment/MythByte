namespace MythByte.Shared.Maps;

public static class ServerMapFormat
{
    public const string Extension = ".tmj";

    public static string Write(TileMap map, string mapsDirectory) =>
        TiledMapWriter.Format(map.With(map.Tilesets, map.Layers, map.ObjectLayers, OlderTileset.CountProperties(map)), Path.GetFullPath(mapsDirectory));

    public static TileMap Read(string content, string name, string mapsDirectory)
    {
        try
        {
            return TiledMapReader.ParseForEditing(content, Path.Combine(mapsDirectory, name.Replace('/', '.') + Extension)).Map;
        }
        catch (FileNotFoundException exception)
        {
            throw new InvalidDataException($"Map '{name}' uses tileset '{Path.GetFileName(exception.FileName)}', which is not on this computer. Your tilesets are older than this map; update the map editor, or pull the latest version from Git and reload.", exception);
        }
    }
}
