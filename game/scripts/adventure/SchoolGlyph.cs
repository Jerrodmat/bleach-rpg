using Godot;

namespace Adventure;

// The collection and the field use the same paths, including on a monochrome display.
internal static class SchoolGlyph
{
    static readonly Dictionary<Motif,Vector2[][]> Marks = new()
    {
        [Motif.Needle] = [
            Path(-7,-7, -2,-5, 5,8, 1,-3, -3,-7, -7,-7),
            Path(7,-7, 2,-5, -5,8, -1,-3, 3,-7, 7,-7),
            Path(-8,2, -6,5), Path(8,2, 6,5)],
        [Motif.Petal] = Repeat(5,Path(0,-2, -2.7f,-6, 0,-10, 2.7f,-6, 0,-2)),
        [Motif.Frost] = Repeat(6,Path(0,0, 0,-10),Path(-3,-7, 0,-4, 3,-7)),
        [Motif.Flame] = [
            Path(-2,9, -7,5, -8,1, -5,-5, -4,0, 0,-5, 0,-10, 6,-4, 8,2, 6,6, 2,9),
            Path(-2,9, -3,5, 2,0, 3,5, 2,9)],
        [Motif.Tide] = [
            Path(-9,4, -6,1, -3,-5, 1,-8, 6,-7, 9,-3, 5,-4, 2,-2, 2,1, 6,4, 9,4),
            Path(-7,7, -2,4, 3,7, 7,7)],
        [Motif.Storm] = [Path(5,-10, -7,1, 0,1, -5,10, 7,-2, 1,-2, 5,-10)],
        [Motif.Shadow] = [
            Path(-1,-9, -7,-5, -9,1, -5,7, 1,9, 7,6, 9,2, 3,4, -2,2, -4,-3, -1,-9),
            Path(4,-8, 4,-2), Path(1,-5, 7,-5)],
        [Motif.Fang] = Repeat(2,Path(-8,3, -8,-4, -4,-8, 4,-8, 7,-5, 3,0, 3,-5, -3,-5, -8,3)),
        [Motif.Star] = Repeat(4,Path(-2,-2, 0,-10, 2,-2),Path(4,-4, 6,-6)),
        [Motif.Chain] = Repeat(2,Path(2,0, 5,-3, 5,-7, 1,-9, -2,-8, -5,-4, -4,-1),Path(0,0, 2,-4)),
        [Motif.Glass] = [
            Path(0,-10, 8,-2, 0,10, -8,-2, 0,-10),Path(-8,-2, 8,-2),
            Path(0,-10, -3,-2, 0,10, 3,-2, 0,-10)],
        [Motif.Bell] = [
            Path(0,-10, 0,-7),Path(-9,5, -6,0, -5,-5, -2,-7, 2,-7, 5,-5, 6,0, 9,5, -9,5),
            Path(-2,6, 0,9, 2,6),Path(-3,0, -2,-3)],
        [Motif.Bone] = [
            Path(-9,-5, -5,-1, -2,-5, 0,-3, 2,-5, 5,-1, 9,-5, 7,3, 0,9, -7,3, -9,-5),
            Path(-5,2, -2,3), Path(5,2, 2,3), Path(0,4, 0,9)],
        [Motif.Wing] = [
            Path(-9,-6, -3,-3, 0,1, 3,-3, 9,-6, 7,1, 3,3, 6,3, 0,9, -6,3, -3,3, -7,1, -9,-6),
            Path(-6,-1, 0,3, 6,-1)],
        [Motif.Thorn] = [
            Path(0,10, 0,-10),Path(0,3, -6,0, -8,-6, 0,0, 8,-6, 6,0, 0,3),
            Path(-6,4, 0,8, 6,4)],
        [Motif.Rift] = Repeat(2,Path(-1,9, -7,4, -4,-1, -6,-6, 1,-10, -1,-2, 1,2, -1,9))
    };

    static Vector2[] Path(params ReadOnlySpan<float> xy)
    {
        var points = new Vector2[xy.Length/2];
        for(int i=0;i<points.Length;i++) points[i]=new Vector2(xy[2*i],xy[2*i+1])*.1f;
        return points;
    }

    static Vector2[][] Repeat(int count,params Vector2[][] paths)
    {
        var lines = new List<Vector2[]>();
        for(int i=0;i<count;i++)
            foreach(var line in paths)
                lines.Add(Array.ConvertAll(line,v=>v.Rotated(Mathf.Tau*i/count)));
        return lines.ToArray();
    }

    internal static Vector2[][] Paths(Motif motif) => Marks[motif];

    public static void Draw(CanvasItem canvas,Vector2 pos,float radius,Motif motif,Color color)
    {
        if(radius<=0) return;
        float width=Mathf.Max(1.3f,radius*.13f);
        Span<Vector2> ink=stackalloc Vector2[16];
        foreach(var stroke in Paths(motif))
        {
            for(int i=0;i<stroke.Length;i++) ink[i]=pos+stroke[i]*radius;
            canvas.DrawPolyline(ink[..stroke.Length],color,width,true);
        }
    }
}
