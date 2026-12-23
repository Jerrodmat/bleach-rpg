namespace Adventure;

// Cells are centered on the street grid. The hand-built crossing at (0,0)
// belongs to the world for its whole lifetime, independently of streaming.
internal readonly record struct DistrictCell(int X, int Z)
{
    public int CenterX => X * WorldLayout.BlockSize;
    public int CenterZ => Z * WorldLayout.BlockSize;
    public bool Streamable => this != default &&
        Math.Abs(X) <= WorldLayout.Edge && Math.Abs(Z) <= WorldLayout.Edge;
}

internal static class WorldLayout
{
    public const int BlockSize = 128;
    public const int Limit = 1024;
    public const int Edge = Limit / BlockSize;
    public const int RiverColumn = 2;
    public const int RailColumn = 0;

    // Half-open intervals keep the negative and positive seams consistent.
    static int Index(float meters) =>
        (int)Math.Floor(Math.Clamp(meters, -Limit, Limit) / (double)BlockSize + .5);

    public static DistrictCell CellAt(float x, float z) => new(Index(x), Index(z));
}
