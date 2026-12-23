using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Adventure;

/// <summary>Legacy layout, one save per origin.</summary>
public sealed class JourneyArchive(string directory)
{
    string Legacy => Path.Combine(directory, "journey-v1.json");
    string Prologue => Path.Combine(directory, "prologue.json");
    string Index => Path.Combine(directory, "active-origin.txt");
    string Slot(int route) => Path.Combine(directory, $"journey-origin-{route}.json");

    public Journey Resume()
    {
        try
        {
            if (File.Exists(Index) && int.TryParse(File.ReadAllText(Index), out int route)
                && route >= 1 && route <= Journey.RouteCount && Read(route) is {} active)
                return active;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        var legacy = Journey.Load(Legacy);
        if (legacy.Route > 0) return Read(legacy.Route) ?? new Journey();
        return File.Exists(Prologue) ? Journey.Load(Prologue) : legacy;
    }

    // Null means the slot exists but is unreadable. Never replace it with a new game.
    public Journey? Read(int route)
    {
        if (route < 1 || route > Journey.RouteCount) return null;
        if (File.Exists(Slot(route)))
        {
            var saved = Journey.Load(Slot(route));
            return saved.Route == route ? saved : null;
        }
        var previous = Journey.Load(Legacy);
        if (previous.Route == route) return previous;
        var fresh = new Journey();
        if (previous.Route == 0 && !File.Exists(Index))
            fresh = File.Exists(Prologue) ? Journey.Load(Prologue) : previous;
        fresh.Choose(route);
        return fresh;
    }

    public bool Save(Journey current)
    {
        if (current.Route == 0) return current.Save(Prologue);
        if (!current.Save(Slot(current.Route))) return false;
        try
        {
            string id = current.Route.ToString();
            if (File.Exists(Index) && File.ReadAllText(Index) == id) return true;
            File.WriteAllText(Index + ".tmp", id);
            File.Move(Index + ".tmp", Index, true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}

/// <summary>
/// One atomic file per character. The appearance type lives in the renderer,
/// while the archive and journey can be tested without booting Godot.
/// </summary>
internal sealed class CharacterArchive<T>(string directory, Func<T?, T?> validateAppearance) where T : class
{
    private string Folder => Path.Combine(directory, "characters");
    private static readonly JsonSerializerOptions Settings = new() { IgnoreReadOnlyProperties = true };
    private sealed record FileData(int Version, Journey Journey, T Wardrobe);
    public sealed record Slot(string Path, Journey Journey, T Wardrobe, DateTime Modified, bool Legacy = false);
    public int Unreadable { get; private set; }

    public List<Slot> List(Func<T> legacyAppearance)
    {
        Unreadable = 0;
        var slots = new List<Slot>();
        try
        {
            if (Directory.Exists(Folder))
                foreach (string file in Directory.EnumerateFiles(Folder, "*.json"))
                    Read(file);

            // An imported origin always gets the same destination. Browsing and
            // cancelling never writes anything, and old files stay untouched.
            string oldPath = Path.Combine(directory, "journey-v1.json");
            var old = Journey.Load(oldPath);
            for (int route = 1; route <= Journey.RouteCount; route++)
            {
                string dest = Path.Combine(Folder, $"origin-{route}.json");
                if (File.Exists(dest)) continue;
                string source = Path.Combine(directory, $"journey-origin-{route}.json");
                if (!File.Exists(source))
                {
                    if (old.Route != route) continue;
                    source = oldPath;
                }
                var journey = Journey.Load(source);
                if (journey.Route != route) { Unreadable++; continue; }
                slots.Add(new(dest, journey, legacyAppearance(), File.GetLastWriteTime(source), true));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Unreadable++; }
        slots.Sort((a, b) => b.Modified.CompareTo(a.Modified));
        return slots;

        void Read(string path)
        {
            try
            {
                var data = JsonSerializer.Deserialize<FileData>(File.ReadAllText(path), Settings);
                if (data?.Version == 1 && Journey.ValidateSave(data.Journey) is { Route: > 0 } journey
                    && validateAppearance(data.Wardrobe) is {} wardrobe)
                {
                    slots.Add(new(path, journey, wardrobe, File.GetLastWriteTime(path)));
                    return;
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { }
            Unreadable++;
        }
    }

    public string? Create(Journey journey, T wardrobe)
    {
        // Player names can change, be duplicated or be reserved Windows filenames.
        string path = Path.Combine(Folder, $"{Guid.NewGuid():N}.json");
        return Write(path, journey, wardrobe, false) ? path : null;
    }

    public bool Write(string path, Journey journey, T wardrobe, bool overwrite = true)
    {
        if (journey.Route == 0 || journey.IsTestRun) return false;
        string temp = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(temp, JsonSerializer.Serialize(new FileData(1, journey, wardrobe), Settings));
            File.Move(temp, path, overwrite);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return false;
        }
    }
}
