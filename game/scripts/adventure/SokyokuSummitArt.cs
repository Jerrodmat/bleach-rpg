using Godot;

namespace Adventure;

// Original ceremonial reconstruction of the game summit. The manga/anime
// distinguish the scaffold and Sōkyoku halberd; no release/phoenix mechanic
// or canonical story alteration is implied by this environment mesh.
internal static class SokyokuSummitArt
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-sokyoku-summit");
    static ArrayMesh? summit;
    static StandardMaterial3D? finish;
    static readonly Color Timber=new("796452"), Grain=new("4d3d38"), Ink=new("242b36"),
        Rust=new("864b34"), Bronze=new("bd914d"), Gold=new("d6ae71"), Paper=new("f6edda"),
        Steel=new("d9e2e4"), Edge=new("fff7e3"), Spine=new("707b89");

    sealed class Builder:IDisposable
    {
        readonly SurfaceTool tool=new();
        internal Builder()=>tool.Begin(Mesh.PrimitiveType.Triangles);
        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 outward,Color tint,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(outward)>0){(b,c)=(c,b);cross=-cross;}
            tool.SetNormal(-cross.Normalized());tool.SetColor(tint);tool.SetUV2(tag);
            tool.AddVertex(a);tool.AddVertex(b);tool.AddVertex(c);
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outward,Color tint,Vector2 tag)
        {Tri(a,b,c,outward,tint,tag);Tri(a,c,d,outward,tint,tag);}
        // Eight-sided chamfered courses; axis local Y permits vertical
        // timber, crosspiece and shaft without a separate mesh or material.
        internal void Courses(Vector3 origin,Basis basis,(float Y,float W,float D,Color C)[] rings,float bevel,Vector2 tag)
        {
            Vector3 Point(int row,int k)
            {
                var a=rings[row];float w=a.W*.5f,d=a.D*.5f,e=Mathf.Min(bevel,Mathf.Min(w,d)*.42f);
                Vector2[] p=[new(-w+e,-d),new(w-e,-d),new(w,-d+e),new(w,d-e),
                    new(w-e,d),new(-w+e,d),new(-w,d-e),new(-w,-d+e)];
                return new(p[k].X,a.Y,p[k].Y);
            }
            Vector3 P(Vector3 p)=>origin+basis*p;
            for(int row=0;row<rings.Length-1;row++)
            for(int k=0;k<8;k++)
            {
                int j=(k+1)%8;var a=Point(row,k);var b=Point(row,j);var c=Point(row+1,j);var d=Point(row+1,k);
                var n=(a+b+c+d)*.25f-new Vector3(0,(a.Y+b.Y+c.Y+d.Y)*.25f,0);
                Quad(P(a),P(b),P(c),P(d),basis*n,k%2==0?rings[row].C:rings[row].C.Darkened(.11f),tag);
            }
            int last=rings.Length-1;
            for(int k=0;k<8;k++)
            {
                int j=(k+1)%8;
                Tri(P(new(0,rings[0].Y,0)),P(Point(0,k)),P(Point(0,j)),-basis.Y,rings[0].C.Darkened(.17f),tag);
                Tri(P(new(0,rings[last].Y,0)),P(Point(last,k)),P(Point(last,j)),basis.Y,rings[last].C.Lightened(.12f),tag);
            }
        }
        internal ArrayMesh Bake()=>tool.Commit();
        public void Dispose()=>tool.Dispose();
    }

    static void Pylon(Builder m,int side)
    {
        float x=6*side;var tag=new Vector2(0,side);
        // The original post hull is 1.92 x 26 x 2.21 m. Its existing
        // plinth/bronze/collar bounds carry the larger sculpted courses.
        m.Courses(new(x,0,-5),Basis.Identity,[
            (18,2.55f,2.74f,Ink),(19.76f,2.55f,2.74f,Ink),(20,2.39f,2.62f,Bronze),
            (20.38f,2.39f,2.62f,Bronze),(20.48f,1.92f,2.21f,Timber),
            (37.15f,1.92f,2.21f,Timber),(37.20f,2.49f,2.74f,Grain),
            (38.00f,2.49f,2.74f,Grain),(38.06f,2.78f,2.72f,Ink),
            (39.88f,2.78f,2.76f,Rust),(40.10f,1.92f,2.21f,Timber),
            (41.60f,1.92f,2.21f,Timber),(41.68f,2.01f,2.32f,Ink),
            (42.60f,2.01f,2.32f,Ink),(42.72f,1.92f,2.21f,Timber),
            (43.80f,1.92f,2.21f,Timber),(43.835f,2.07f,2.36f,Bronze),
            (44.165f,2.07f,2.36f,Gold)],.14f,tag);
        // Two restrained ink grooves on broad faces and two real narrow
        // metal pin heads in the existing crossbeam joint footprint.
        foreach(int front in new[]{-1,1})
        {
            float z=-5+front*1.109f;
            foreach(int s in new[]{-1,1})
            {
                float a=x+s*.61f;
                m.Quad(new(a-.028f,20.65f,z),new(a+.028f,20.65f,z),
                    new(a+.028f,36.96f,z),new(a-.028f,36.96f,z),Vector3.Back*front,Grain,new(1,side));
            }
            // Closed bronze pin seats in the existing collar and reaches
            // the old through-pin endpoints (-6.51/-3.49), not a floating disk.
            m.Courses(new(x,39,-5),new Basis(Vector3.Right,front*Mathf.Pi*.5f),
                [(1.30f,.64f,.64f,Bronze),(1.43f,.72f,.72f,Bronze),
                    (1.505f,.64f,.64f,Gold)],.10f,new(2,side));
        }
    }

    static void BeamAndPaper(Builder m)
    {
        // Existing collider exactly spans x -9..9 and 38.15..39.85.
        // Scaled bevels and dark sunk bands remain in that frame.
        var orient=new Basis(Vector3.Back,-Mathf.Pi*.5f);
        m.Courses(new(0,39,-5),orient,[
            (-9,1.70f,2.30f,Ink),(-8.76f,1.70f,2.30f,Bronze),
            (-8.56f,1.59f,2.20f,Timber),(8.56f,1.59f,2.20f,Timber),
            (8.76f,1.70f,2.30f,Bronze),(9,1.70f,2.30f,Ink)],.16f,new(3,0));
        m.Quad(new(-7.5f,38.895f,-3.895f),new(7.5f,38.895f,-3.895f),
            new(7.5f,39.105f,-3.895f),new(-7.5f,39.105f,-3.895f),Vector3.Back,Ink,new(4,0));
        // Nine signed paper strips were already hanging here. Create
        // folded double-sided geometry, not new paper across the summit.
        for(int i=-4;i<=4;i++)
        {
            float x=1.6f*i;var tag=new Vector2(5,i);
            float drift=i%2==0?.065f:-.065f;
            Vector3[] centers=[new(x,39.01f,-3.89f),new(x+drift,38.58f,-3.62f),
                new(x-drift,38.05f,-3.73f),new(x+drift,37.07f,-3.63f)];
            Vector3 P(int row,int side,float back)=>centers[row]+new Vector3(side*(row==3?.165f:.205f),0,back);
            for(int row=0;row<3;row++)
            {
                m.Quad(P(row,-1,.015f),P(row,1,.015f),P(row+1,1,.015f),P(row+1,-1,.015f),
                    Vector3.Back,row==2?Paper.Darkened(.1f):Paper,tag);
                m.Quad(P(row,-1,-.015f),P(row,1,-.015f),P(row+1,1,-.015f),P(row+1,-1,-.015f),
                    Vector3.Forward,Paper.Darkened(.22f),tag);
                foreach(int side in new[]{-1,1})
                    m.Quad(P(row,side,-.015f),P(row,side,.015f),P(row+1,side,.015f),P(row+1,side,-.015f),
                        Vector3.Right*side,Paper.Darkened(.24f),tag);
            }
            m.Quad(P(0,-1,-.015f),P(0,1,-.015f),P(0,1,.015f),P(0,-1,.015f),Vector3.Up,Paper,tag);
            m.Quad(P(3,-1,-.015f),P(3,1,-.015f),P(3,1,.015f),P(3,-1,.015f),Vector3.Down,Paper,tag);
        }
    }

    static void Halberd(Builder m)
    {
        // Original visual-only separate pole: y18..47 at local z=5.
        // Preserve its axis and physical status; no new blocking/stats.
        m.Courses(new(0,0,5),Basis.Identity,[
            (18,.49f,.49f,Ink),(43.90f,.49f,.49f,Ink),(44,.82f,.82f,Bronze),
            (44.26f,.82f,.82f,Gold),(44.42f,.63f,.63f,Ink),
            (46.62f,.63f,.63f,Bronze),(46.78f,.82f,.82f,Gold),
            (47,.82f,.82f,Bronze)],.10f,new(6,0));
        // The former inverted primitive cone occupied 46.8..52.8m, width
        // 2.81 and depth 1.32. This is actual continuous faceted steel with
        // a wide spear shoulder, bright two edges and dark central ridge.
        (float y,float w,float d)[] rings=[(46.8f,.32f,.28f),(47.35f,.46f,.40f),
            (48.24f,2.8f,1.24f),(49.45f,2.34f,1.16f),(51.38f,1.22f,.72f),(52.72f,.10f,.10f)];
        Vector3 P(int row,int k)
        {
            var (y,w,d)=rings[row];float x=w*.5f,z=d*.5f;
            Vector2[] p=[new(-x,0),new(-x*.45f,-z*.76f),new(0,-z),new(x*.45f,-z*.76f),
                new(x,0),new(x*.45f,z*.76f),new(0,z),new(-x*.45f,z*.76f)];
            return new(p[k].X,y,5+p[k].Y);
        }
        var tag=new Vector2(7,0);
        Color Face(int k)=>k is 0 or 3 or 4 or 7?Edge:k is 1 or 5?Steel:Spine.Lightened(.29f);
        for(int row=0;row<rings.Length-1;row++)
        for(int k=0;k<8;k++)
        {
            int j=(k+1)%8;var a=P(row,k);var b=P(row,j);var c=P(row+1,j);var d=P(row+1,k);
            var n=(a+b+c+d)*.25f-new Vector3(0,(a.Y+b.Y+c.Y+d.Y)*.25f,5);
            m.Quad(a,b,c,d,n,Face(k),tag);
        }
        for(int k=0;k<8;k++)
        {
            int j=(k+1)%8;
            m.Tri(new(0,46.8f,5),P(0,k),P(0,j),Vector3.Down,Spine,tag);
            var a=P(rings.Length-1,k);var b=P(rings.Length-1,j);
            m.Tri(a,b,new(0,52.8f,5),(a+b)*.5f-new Vector3(0,a.Y,5)+Vector3.Up*.1f,Face(k),tag);
        }
    }

    internal static void Mount(StaticBody3D owner,Transform3D transform)
    {
        if(summit==null)
        {
            using var b=new Builder();
            Pylon(b,-1);Pylon(b,1);BeamAndPaper(b);Halberd(b);
            summit=b.Bake();
        }
        finish??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.84f};
        owner.AddChild(new MeshInstance3D{Name="SokyokuSummitSculpt",Transform=transform,Mesh=summit,MaterialOverride=finish});
    }
}
