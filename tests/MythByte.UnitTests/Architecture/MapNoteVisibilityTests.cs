using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using MythByte.Application.World.Notes;
using MythByte.Client.Rendering;
using MythByte.GameServer;
using MythByte.MapEditor.Notes;
using MythByte.Networking.Packets;

namespace MythByte.UnitTests.Architecture;

public class MapNoteVisibilityTests
{
    public static TheoryData<Type> GameParts => [typeof(TextWrap), typeof(MythByte.GameServer.Dependencies), typeof(PacketDelivery)];

    [Theory]
    [MemberData(nameof(GameParts))]
    public void ClientAndGameServer_Code_NeverUsesMapNotes(Type part)
    {
        Assert.Empty(MapNoteTypesUsedBy(part.Assembly));
    }

    [Fact]
    public void MapNoteTypesUsedBy_MapEditor_FindsThem()
    {
        Assert.Contains("MapNoteResponse", MapNoteTypesUsedBy(typeof(NoteBoard).Assembly));
        Assert.Contains("IMapNoteRepository", MapNoteTypesUsedBy(typeof(MapNoteService).Assembly));
    }

    private static List<string> MapNoteTypesUsedBy(Assembly assembly)
    {
        using var file = new PEReader(File.OpenRead(assembly.Location));
        var metadata = file.GetMetadataReader();

        return metadata.TypeReferences
            .Select(handle => metadata.GetString(metadata.GetTypeReference(handle).Name))
            .Concat(metadata.TypeDefinitions.Select(handle => metadata.GetString(metadata.GetTypeDefinition(handle).Name)))
            .Where(name => name.Contains("MapNote", StringComparison.Ordinal))
            .ToList();
    }
}
