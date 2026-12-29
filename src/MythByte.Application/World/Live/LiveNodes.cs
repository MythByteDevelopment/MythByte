using System.Text.Json;
using System.Text.Json.Nodes;
using MythByte.Shared.Localization;
using MythByte.Shared.Maps;
using MythByte.Shared.World;
using MythByte.Shared.World.Live;

namespace MythByte.Application.World.Live;

public sealed class LiveNodes : ILiveContent
{
    public const string NodesField = "nodes";

    private readonly JsonObject _root;
    private readonly LastEdits<string> _nodeEdits = new();
    private readonly LastEdits<string> _fieldEdits = new();

    private LiveNodes(JsonObject root) => _root = root;

    public static LiveNodes Read(string content)
    {
        try
        {
            if (JsonNode.Parse(content) is JsonObject root && root[NodesField] is null or JsonObject)
                return new LiveNodes(root);
        }
        catch (JsonException)
        {
            throw TextErrors.Invalid(WorldDocumentMessages.ContentInvalid);
        }

        throw TextErrors.Invalid(WorldDocumentMessages.ContentInvalid);
    }

    public LiveBatch Apply(LiveBatch batch, int sequence, Guid editorId)
    {
        if (!LiveBatchRules.IsValid(batch)
            || batch.TileEdits.Count > 0 || batch.ObjectEdits.Count > 0 || batch.PropertyEdits.Count > 0
            || batch.FieldEdits.Any(e => e.Name == NodesField))
            throw TextErrors.Invalid(WorldDocumentMessages.EditInvalid);

        var nodeEdits = batch.NodeEdits.Where(e => _nodeEdits.Accepts(e.Id, e.IsUndo, batch.SeenSequence, editorId)).ToList();
        foreach (var edit in nodeEdits)
        {
            Set(Nodes(), edit.Id, edit.Node);
            _nodeEdits.Set(edit.Id, sequence, editorId);
        }

        var fieldEdits = batch.FieldEdits.Where(e => _fieldEdits.Accepts(e.Name, e.IsUndo, batch.SeenSequence, editorId)).ToList();
        foreach (var edit in fieldEdits)
        {
            Set(_root, edit.Name, edit.Value);
            _fieldEdits.Set(edit.Name, sequence, editorId);
        }

        return batch with { NodeEdits = nodeEdits, FieldEdits = fieldEdits };
    }

    public string Write() => TiledJsonWriter.Write(_root);

    private JsonObject Nodes()
    {
        if (_root[NodesField] is JsonObject nodes)
            return nodes;

        nodes = [];
        _root[NodesField] = nodes;
        return nodes;
    }

    private static void Set(JsonObject owner, string name, JsonElement? value)
    {
        if (value is { } element)
            owner[name] = JsonSerializer.SerializeToNode(element);
        else
            owner.Remove(name);
    }
}
