namespace MythByte.Shared.Maps;

public static class MapObjectTypes
{
    public const string Npc = "npc";
    public const string Door = "door";
    public const string Transition = "transition";
    public const string Sign = "sign";
    public const string HealingCenter = "healing_center";
    public const string Shop = "shop";
    public const string Spawn = "spawn";
    public const string Sprite = "sprite";

    public const string NpcProperty = "npc";
    public const string TargetMapProperty = "targetMap";
    public const string TargetXProperty = "targetX";
    public const string TargetYProperty = "targetY";
    public const string TextProperty = "text";
    public const string ShopProperty = "shop";
    public const string SpriteProperty = "sprite";

    public static readonly IReadOnlyList<string> All = [Npc, Door, Transition, Sign, HealingCenter, Shop, Spawn, Sprite];

    public static IReadOnlyDictionary<string, string> DefaultProperties(string type) => type switch
    {
        Npc => new Dictionary<string, string> { [NpcProperty] = string.Empty },
        Door or Transition => new Dictionary<string, string> { [TargetMapProperty] = string.Empty, [TargetXProperty] = "0", [TargetYProperty] = "0" },
        Sign => new Dictionary<string, string> { [TextProperty] = string.Empty },
        Shop => new Dictionary<string, string> { [ShopProperty] = string.Empty },
        Sprite => new Dictionary<string, string> { [SpriteProperty] = string.Empty },
        _ => new Dictionary<string, string>()
    };
}
