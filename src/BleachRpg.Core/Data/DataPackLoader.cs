using System.Text.Json;
using System.Text.Json.Serialization;
using BleachRpg.Core.Abilities;

namespace BleachRpg.Core.Data;

public sealed class BleachDataPack
{
    public Dictionary<string, AbilityDefinition> Abilities { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, TransformationLayerDefinition> Transformations { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, RaceArchetypeDefinition> Races { get; } = new(StringComparer.Ordinal);
}

/// <summary>
/// Loads externalized JSON packs from game/data/ so 100% of Bleach lore names,
/// abilities, hotbar layers, and race templates stay completely decoupled from code.
/// </summary>
public static class DataPackLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static BleachDataPack LoadFromDirectory(string dataRootDirectory)
    {
        var pack = new BleachDataPack();

        string abilitiesDir = Path.Combine(dataRootDirectory, "abilities");
        if (Directory.Exists(abilitiesDir))
        {
            foreach (string file in Directory.GetFiles(abilitiesDir, "*.json", SearchOption.AllDirectories))
            {
                List<AbilityDefinition>? items = JsonSerializer.Deserialize<List<AbilityDefinition>>(File.ReadAllText(file), JsonOptions);
                if (items is null) continue;
                foreach (AbilityDefinition item in items)
                    pack.Abilities[item.Id] = item;
            }
        }

        string transformsDir = Path.Combine(dataRootDirectory, "transformations");
        if (Directory.Exists(transformsDir))
        {
            foreach (string file in Directory.GetFiles(transformsDir, "*.json", SearchOption.AllDirectories))
            {
                List<TransformationLayerDefinition>? items = JsonSerializer.Deserialize<List<TransformationLayerDefinition>>(File.ReadAllText(file), JsonOptions);
                if (items is null) continue;
                foreach (TransformationLayerDefinition item in items)
                    pack.Transformations[item.Id] = item;
            }
        }

        string racesDir = Path.Combine(dataRootDirectory, "races");
        if (Directory.Exists(racesDir))
        {
            foreach (string file in Directory.GetFiles(racesDir, "*.json", SearchOption.AllDirectories))
            {
                List<RaceArchetypeDefinition>? items = JsonSerializer.Deserialize<List<RaceArchetypeDefinition>>(File.ReadAllText(file), JsonOptions);
                if (items is null) continue;
                foreach (RaceArchetypeDefinition item in items)
                    pack.Races[item.Id] = item;
            }
        }

        return pack;
    }
}
