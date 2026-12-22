namespace BleachRpg.Core.Abilities;

/// <summary>
/// Pure-Projection Layered Hotbar Stack:
/// BaseRace (0) -> ReleaseTier1 (10) -> ReleaseTier2 (20) -> Overlay (30) -> Contextual (40).
/// Never mutates hotbar arrays imperatively; expiring layers in any order guarantees zero slot corruption.
/// </summary>
public sealed class HotbarLayerStack
{
    public const string PassthroughToken = "PASSTHROUGH";

    private readonly SortedDictionary<int, TransformationLayerDefinition> _layers = new();

    public IReadOnlyCollection<TransformationLayerDefinition> ActiveLayers => _layers.Values;

    public void PushLayer(TransformationLayerDefinition layer)
    {
        _layers[(int)layer.Priority] = layer;
    }

    public bool RemoveLayer(HotbarLayerPriority priority) => _layers.Remove((int)priority);

    public bool RemoveLayerById(string layerId)
    {
        int? keyToRemove = null;
        foreach ((int priority, TransformationLayerDefinition layer) in _layers)
        {
            if (string.Equals(layer.Id, layerId, StringComparison.Ordinal))
            {
                keyToRemove = priority;
                break;
            }
        }

        return keyToRemove.HasValue && _layers.Remove(keyToRemove.Value);
    }

    public bool HasLayer(string layerId) =>
        _layers.Values.Any(l => string.Equals(l.Id, layerId, StringComparison.Ordinal));

    public TransformationLayerDefinition? GetLayer(HotbarLayerPriority priority) =>
        _layers.TryGetValue((int)priority, out TransformationLayerDefinition? layer) ? layer : null;

    /// <summary>
    /// Computes the resolved ability ID for a single slot by scanning active layers top-down.
    /// </summary>
    public string? ResolveSlot(HotbarSlotId slot)
    {
        foreach (TransformationLayerDefinition layer in _layers.Values.Reverse())
        {
            if (layer.HotbarOverrides.TryGetValue(slot, out string? abilityId)
                && !string.IsNullOrWhiteSpace(abilityId)
                && !string.Equals(abilityId, PassthroughToken, StringComparison.OrdinalIgnoreCase))
            {
                return abilityId;
            }
        }

        return null;
    }

    /// <summary>
    /// Projects the entire active hotbar deterministically from all stacked layers.
    /// </summary>
    public IReadOnlyDictionary<HotbarSlotId, string> ProjectAllSlots()
    {
        var projected = new Dictionary<HotbarSlotId, string>();
        foreach (HotbarSlotId slot in Enum.GetValues<HotbarSlotId>())
        {
            string? resolved = ResolveSlot(slot);
            if (resolved is not null)
                projected[slot] = resolved;
        }
        return projected;
    }

    /// <summary>
    /// Returns the highest-priority locomotion profile (e.g. Vollstandig 3D flight overrides Ground).
    /// </summary>
    public LocomotionProfile ResolveLocomotionProfile()
    {
        foreach (TransformationLayerDefinition layer in _layers.Values.Reverse())
        {
            if (layer.LocomotionProfile == LocomotionProfile.Flight3D)
                return LocomotionProfile.Flight3D;
        }
        return LocomotionProfile.Ground;
    }
}
