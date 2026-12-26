using System.Text.Json;
using System.Text.Json.Serialization;

namespace AstraShesha.Core;

public sealed record AstraDefinition(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("sanskrit")] string Sanskrit,
    [property: JsonPropertyName("tier")] int Tier,
    [property: JsonPropertyName("category")] string Category,
    [property: JsonPropertyName("sequence")] int[] Sequence,
    [property: JsonPropertyName("tapasyaCost")] int TapasyaCost,
    [property: JsonPropertyName("power")] double Power,
    [property: JsonPropertyName("stabilityImpact")] double StabilityImpact,
    [property: JsonPropertyName("element")] string Element,
    [property: JsonPropertyName("counteredBy")] string[] CounteredBy,
    [property: JsonPropertyName("counters")] string[] Counters,
    [property: JsonPropertyName("colorHex")] string ColorHex,
    [property: JsonPropertyName("summary")] string Summary
);

public sealed record AyudhaDefinition(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("origin")] string Origin,
    [property: JsonPropertyName("role")] string Role,
    [property: JsonPropertyName("colorHex")] string ColorHex,
    [property: JsonPropertyName("cooldownSeconds")] double CooldownSeconds,
    [property: JsonPropertyName("summary")] string Summary
);

public sealed record AstraRegistryData(
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("syllables")] Dictionary<string, string> Syllables,
    [property: JsonPropertyName("mantraWindowSeconds")] double MantraWindowSeconds,
    [property: JsonPropertyName("astras")] List<AstraDefinition> Astras,
    [property: JsonPropertyName("ayudhas")] List<AyudhaDefinition> Ayudhas
);

/// <summary>
/// Single source of truth loader backed by data/astra_registry.json.
/// </summary>
public sealed class AstraRegistry
{
    public string Version { get; }
    public double MantraWindowSeconds { get; }
    public IReadOnlyDictionary<int, string> Syllables { get; }
    public IReadOnlyList<AstraDefinition> Astras { get; }
    public IReadOnlyList<AyudhaDefinition> Ayudhas { get; }
    private readonly Dictionary<string, AstraDefinition> _byId;
    private readonly Dictionary<string, AyudhaDefinition> _ayudhasById;

    public AstraRegistry(AstraRegistryData data)
    {
        Version = data.Version;
        MantraWindowSeconds = data.MantraWindowSeconds;
        Syllables = data.Syllables.ToDictionary(kv => int.Parse(kv.Key), kv => kv.Value);
        Astras = data.Astras;
        Ayudhas = data.Ayudhas;
        _byId = data.Astras.ToDictionary(a => a.Id, StringComparer.OrdinalIgnoreCase);
        _ayudhasById = data.Ayudhas.ToDictionary(a => a.Id, StringComparer.OrdinalIgnoreCase);
    }

    public static AstraRegistry LoadFromFile(string path)
    {
        var json = File.ReadAllText(path);
        return LoadFromJson(json);
    }

    public static AstraRegistry LoadFromJson(string json)
    {
        var data = JsonSerializer.Deserialize<AstraRegistryData>(json)
                   ?? throw new InvalidDataException("Failed to deserialize astra_registry.json");
        return new AstraRegistry(data);
    }

    public AstraDefinition? GetAstra(string id) =>
        _byId.TryGetValue(id, out var a) ? a : null;

    public AyudhaDefinition? GetAyudha(string id) =>
        _ayudhasById.TryGetValue(id, out var a) ? a : null;

    public bool IsCounter(string attackerId, string defenderId)
    {
        var attacker = GetAstra(attackerId);
        return attacker is not null && attacker.Counters.Contains(defenderId, StringComparer.OrdinalIgnoreCase);
    }
}
