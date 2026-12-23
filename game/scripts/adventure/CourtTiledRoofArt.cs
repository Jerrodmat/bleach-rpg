using Godot;

namespace Adventure;

// Original dimensional eave-to-ridge tile surfaces, only the 20 ordinary
// hall roofs arranged around the game's permanent central Court of Souls.
// Existing horns, finials, gothic-less timber silhouettes, ridge/cornice,
// eight-point hulls and all story/road geometry stay authored in WorldArt.
internal static partial class CourtTiledRoofArt
{
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("court-tiled-roofs");
    static readonly Dictionary<(float W,float D,float Rise),ArrayMesh> tiles=[];
    static StandardMaterial3D? paint;
    static readonly Color Slate=new("40516c"),Ink=new("293349"),Rim=new("6b7990");
    const int Rows=10;
    internal static int Across(float length)=>Math.Max(6,Mathf.RoundToInt(length/.78f))*3;
    internal static int TriangleCount(float w,float d)=>4*(Across(w)+Across(d))*(Rows+1);

    // The four faces share exact corner positions at every course height.
    // Along the real collision plane (.14m below the eave to the existing
    // top), clay has <= 4cm geometric relief. The highest and lowest
    // points, cap, and entire roof footprint remain exactly the old hull.
    static Vector3 Point(float w,float d,float rise,int face,int i,int row)
    {
        int n=Across(face%2==0?w:d);
        float u=(float)i/n,t=(float)row/Rows,h=Mathf.Lerp(.5f,.21f,t);
        float y=Mathf.Lerp(-.14f,rise,t);
        float rib=Mathf.Pow(Mathf.Sin(Mathf.Pi*(i%3)/3),2);
        // Keep the actual sloped support accurately readable from both
        // sides, while the ceramic profile casts a real small shadow.
        y+=.052f*rib*Mathf.Sin(t*Mathf.Pi)*(row%2==0?.86f:1);
        float x=Mathf.Lerp(-w,w,u)*h,z=Mathf.Lerp(-d,d,u)*h;
        return face switch {0=>new(x,y,-d*h),1=>new(w*h,y,z),2=>new(-x,y,d*h),_=>new(-w*h,y,-z)};
    }
    static Color Glaze(int face,int i,int row)
    {
        int tile=i/3;
        uint h=unchecked((uint)(face*2357+tile*13649+row*67));
        h=(h^(h>>16))*0x7feb352du;h=(h^(h>>15))*0x846ca68bu;h^=h>>16;
        float tone=(h&255)/255f;
        float rib=i%3==1?.62f:.24f;
        var c=Slate.Lerp(Rim,rib*.38f+tone*.14f);
        // Muted lap line, not noisy high-contrast pinstriping.
        if(row%2==0)c=c.Lerp(Ink,.21f);
        return c.Darkened((face%2)*.03f);
    }
    sealed class Surface:IDisposable
    {
        readonly SurfaceTool t=new();
        internal Surface()=>t.Begin(Mesh.PrimitiveType.Triangles);
        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 outward,Color color,Vector2 tag)
        {
            var n=(b-a).Cross(c-a);
            if(n.LengthSquared()<1e-10f)return;
            if(n.Dot(outward)>0){(b,c)=(c,b);n=-n;}
            t.SetNormal(-n.Normalized());t.SetColor(color);t.SetUV2(tag);
            t.AddVertex(a);t.AddVertex(b);t.AddVertex(c);
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outward,Color color,Vector2 tag)
        {Tri(a,b,c,outward,color,tag);Tri(a,c,d,outward,color,tag);}
        internal ArrayMesh Bake()=>t.Commit();
        public void Dispose()=>t.Dispose();
    }
    static ArrayMesh Shape((float W,float D,float Rise) key)
    {
        if(tiles.TryGetValue(key,out var mesh))return mesh;
        var (w,d,rise)=key;
        using var s=new Surface();
        for(int face=0;face<4;face++)
        {
            int n=Across(face%2==0?w:d);
            Vector3 P(int i,int row)=>Point(w,d,rise,face,i,row);
            Vector3 outward=face switch {0=>Vector3.Forward,1=>Vector3.Right,2=>Vector3.Back,_=>Vector3.Left};
            for(int row=0;row<Rows;row++)
            for(int i=0;i<n;i++)
                s.Quad(P(i,row),P(i+1,row),P(i+1,row+1),P(i,row+1),outward+Vector3.Up,
                    Glaze(face,i,row),new Vector2(face,row));
            // Close both top (beneath the old ridge cap) and bottom.
            // Triangular fans include every tile edge to avoid T junctions.
            for(int i=0;i<n;i++)
            {
                s.Tri(new(0,-.14f,0),P(i,0),P(i+1,0),Vector3.Down,Ink,new(4,0));
                s.Tri(new(0,rise,0),P(i,Rows),P(i+1,Rows),Vector3.Up,Slate,new(4,1));
            }
        }
        mesh=s.Bake();tiles.Add(key,mesh);return mesh;
    }
    static partial void SubmittedForQa(MultiMesh batch,int index,Transform3D pose);

    internal static void Mount(StaticBody3D owner,Dictionary<(float W,float D,float Rise),List<Transform3D>> groups)
    {
        paint??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.62f};
        int group=0;
        foreach(var (key,poses) in groups)
        {
            var batch=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
                Mesh=Shape(key),InstanceCount=poses.Count};
            for(int i=0;i<poses.Count;i++)
            {
                batch.SetInstanceTransform(i,poses[i]);
                SubmittedForQa(batch,i,poses[i]);
            }
            owner.AddChild(new MultiMeshInstance3D{Name="CourtTiledRoofBatch"+group++,
                Multimesh=batch,MaterialOverride=paint});
        }
    }
}
