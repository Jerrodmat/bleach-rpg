namespace Adventure;

// The payload owns the visuals and physics for one block. Rendering and
// disposal both stay on the caller's thread, including on realm changes.
internal sealed class DistrictStreamer<T>(Func<DistrictCell,T> build, Action<T> retire)
{
    const int Near = 1, Preload = 2, Retain = 3;
    readonly Dictionary<DistrictCell,T> blocks = new();
    readonly List<DistrictCell> expired = new();
    DistrictCell? current;
    bool settled;

    public void Step(float x, float z, float vx, float vz)
    {
        if (!float.IsFinite(x) || !float.IsFinite(z)) return;
        var center = WorldLayout.CellAt(x, z);
        if (center != current)
        {
            // Evict even if a fast traveler never finishes preloading a ring.
            // Keep a one-cell margin to avoid rebuilding at every seam crossing.
            expired.Clear();
            foreach (var cell in blocks.Keys)
                if (Math.Abs(cell.X-center.X)>Retain || Math.Abs(cell.Z-center.Z)>Retain)
                    expired.Add(cell);
            foreach (var cell in expired)
            {
                retire(blocks[cell]);
                blocks.Remove(cell);
            }

            // Synchronous on spawn or teleport. On a normal walk all these
            // blocks have already been prefetched from the previous center.
            bool added = false;
            for (int dx=-Near; dx<=Near; dx++)
            for (int dz=-Near; dz<=Near; dz++)
            {
                var cell = new DistrictCell(center.X+dx, center.Z+dz);
                if (!cell.Streamable || blocks.ContainsKey(cell)) continue;
                blocks.Add(cell, build(cell));
                added = true;
            }
            current = center;
            settled = false;
            if (added) return;
        }
        if (settled) return;

        // Spend at most one build per tick on the outer ring. Velocity only
        // changes priority, never ownership of the floor beneath the player.
        float lookX = Math.Clamp(x, -WorldLayout.Limit, WorldLayout.Limit) + Lead(vx);
        float lookZ = Math.Clamp(z, -WorldLayout.Limit, WorldLayout.Limit) + Lead(vz);
        float best = float.PositiveInfinity;
        DistrictCell next = default;
        for (int dx=-Preload; dx<=Preload; dx++)
        for (int dz=-Preload; dz<=Preload; dz++)
        {
            if (Math.Abs(dx)<=Near && Math.Abs(dz)<=Near) continue;
            var cell = new DistrictCell(center.X+dx, center.Z+dz);
            if (!cell.Streamable || blocks.ContainsKey(cell)) continue;
            float u = cell.CenterX-lookX, v = cell.CenterZ-lookZ;
            float score = u*u + v*v;
            if (score >= best) continue;
            next = cell;
            best = score;
        }
        if (next == default) settled = true;
        else blocks.Add(next, build(next));
    }

    static float Lead(float speed) => float.IsFinite(speed) ? Math.Clamp(speed, -100, 100) * .4f : 0;
}
