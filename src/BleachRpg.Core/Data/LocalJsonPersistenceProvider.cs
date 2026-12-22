using System.Text.Json;
using BleachRpg.Core.Netcode;

namespace BleachRpg.Core.Data;

/// <summary>
/// Atomic local JSON persistence provider for Offline Solo Mode &amp; Local Loopback caching.
/// Uses monotonic save_version protection so stale saves never overwrite newer cloud/VPS snapshots.
/// </summary>
public sealed class LocalJsonPersistenceProvider : IPersistenceProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _saveDirectory;

    public LocalJsonPersistenceProvider(string saveDirectory)
    {
        _saveDirectory = saveDirectory;
        Directory.CreateDirectory(_saveDirectory);
    }

    public async Task<CharacterSaveSnapshot?> LoadCharacterAsync(string characterId, CancellationToken ct = default)
    {
        string path = GetCharacterPath(characterId);
        if (!File.Exists(path)) return null;

        string json = await File.ReadAllTextAsync(path, ct);
        return JsonSerializer.Deserialize<CharacterSaveSnapshot>(json, JsonOptions);
    }

    public async Task<bool> SaveCharacterAsync(CharacterSaveSnapshot snapshot, CancellationToken ct = default)
    {
        string path = GetCharacterPath(snapshot.CharacterId);
        if (File.Exists(path))
        {
            CharacterSaveSnapshot? existing = await LoadCharacterAsync(snapshot.CharacterId, ct);
            if (existing is not null && snapshot.SaveVersion < existing.SaveVersion)
                return false; // Reject stale write
        }

        string tempPath = path + ".tmp";
        string json = JsonSerializer.Serialize(snapshot, JsonOptions);
        await File.WriteAllTextAsync(tempPath, json, ct);
        File.Move(tempPath, path, overwrite: true);
        return true;
    }

    private string GetCharacterPath(string characterId)
    {
        string safe = string.Concat(characterId.Select(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_'));
        return Path.Combine(_saveDirectory, $"{safe}.json");
    }
}
