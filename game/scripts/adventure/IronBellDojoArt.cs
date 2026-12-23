using Godot;

namespace Adventure;

// Original Japanese-style cast bell and matte exercise seal for the existing
// Iron Bell Dojo. Render only: this does not trigger rings, sounds, combat
// tells or learned passives. All old physical shapes remain in WorldArt.
internal static class IronBellDojoArt
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-iron-bell");
    static ArrayMesh? bell,seal;
    static StandardMaterial3D? structuralPaint,inkPaint;
    const float Rear=-17.8f;
    static readonly Color Bronze=new("465557"), Patina=new("628074"), Brass=new("af7840"),
        Iron=new("1c2a36"), Wood=new("552f39"), Lacquer=new("99272b"), Dark=new("283336");

    sealed class Builder:IDisposable
    {
        readonly SurfaceTool tool=new();
        internal Builder()=>tool.Begin(Mesh.PrimitiveType.Triangles);
        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 outward,Color color,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(outward)>0){(b,c)=(c,b);cross=-cross;}
            tool.SetNormal(-cross.Normalized());tool.SetColor(color);tool.SetUV2(tag);
            tool.AddVertex(a);tool.AddVertex(b);tool.AddVertex(c);
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outward,Color color,Vector2 tag)
        {Tri(a,b,c,outward,color,tag);Tri(a,c,d,outward,color,tag);}
        internal void ClosedRound(Vector3 at,Vector3 axis,int sides,(float Y,float R,Color C)[] rings,Vector2 tag)
        {
            var u=axis.Cross(Mathf.Abs(axis.Z)>.99f?Vector3.Right:Vector3.Back).Normalized();
            var v=u.Cross(axis).Normalized();
            Vector3 Radial(int k)=>u*Mathf.Cos(k*Mathf.Tau/sides)+v*Mathf.Sin(k*Mathf.Tau/sides);
            Vector3 P(int row,int k)=>at+axis*rings[row].Y+Radial(k)*rings[row].R;
            for(int row=0;row<rings.Length-1;row++)
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;
                Quad(P(row,k),P(row,j),P(row+1,j),P(row+1,k),Radial(k)+Radial(j),
                    k%3==0?rings[row].C.Lightened(.10f):rings[row].C,tag);
            }
            int last=rings.Length-1;
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;
                Tri(at+axis*rings[0].Y,P(0,k),P(0,j),-axis,rings[0].C.Darkened(.16f),tag);
                Tri(at+axis*rings[last].Y,P(last,k),P(last,j),axis,rings[last].C.Lightened(.08f),tag);
            }
        }
        internal ArrayMesh Bake()=>tool.Commit();
        public void Dispose()=>tool.Dispose();
    }

    // Distinct tapered bronze shell, lower flare and real open mouth.
    // Actual original old decorated lower ring reached radius 2.965m;
    // crown was 9.1m. Original collider is not enlarged or made hollow.
    static void Bell(Builder b)
    {
        const int sides=32;
        (float Y,float R,Color C)[] outer=[
            (2.51f,2.84f,Iron),(2.52f,2.965f,Brass),(2.67f,2.965f,Patina),
            (2.78f,2.90f,Bronze),(3.05f,2.89f,Bronze),(3.12f,2.73f,Iron),
            (3.32f,2.675f,Patina),(3.47f,2.675f,Patina),(3.56f,2.57f,Bronze),
            (5.89f,2.57f,Bronze),(5.95f,2.675f,Brass),(6.10f,2.675f,Brass),
            (6.18f,2.53f,Iron),(6.29f,2.675f,Patina),(6.44f,2.675f,Patina),
            (6.52f,2.50f,Bronze),(6.79f,2.47f,Bronze),(7.26f,2.38f,Bronze),
            (7.73f,2.28f,Patina),(8.08f,2.14f,Bronze),(8.19f,2.03f,Patina),
            (8.34f,1.95f,Bronze),(8.55f,1.90f,Bronze),(8.98f,1.25f,Patina),(9.1f,.62f,Brass)];
        (float Y,float R)[] inner=[(2.51f,2.52f),(2.78f,2.50f),(3.2f,2.42f),
            (5.9f,2.23f),(7.7f,1.89f),(8.65f,.82f)];
        Vector3 Radial(int k)=>new(Mathf.Cos(k*Mathf.Tau/sides),0,-Mathf.Sin(k*Mathf.Tau/sides));
        Vector3 P(float y,float r,int k)=>new Vector3(0,y,Rear)+Radial(k)*r;
        var tag=new Vector2(0,0);
        for(int row=0;row<outer.Length-1;row++)
        for(int k=0;k<sides;k++)
        {
            int j=(k+1)%sides;
            var a=outer[row];var c=outer[row+1];
            Color tint=a.C.Lerp(a.C.Darkened(.15f),.5f+.5f*Mathf.Sin((k+.5f)*1.19f));
            b.Quad(P(a.Y,a.R,k),P(a.Y,a.R,j),P(c.Y,c.R,j),P(c.Y,c.R,k),Radial(k)+Radial(j),tint,tag);
        }
        for(int row=0;row<inner.Length-1;row++)
        for(int k=0;k<sides;k++)
        {
            int j=(k+1)%sides;var a=inner[row];var c=inner[row+1];
            b.Quad(P(a.Y,a.R,k),P(a.Y,a.R,j),P(c.Y,c.R,j),P(c.Y,c.R,k),
                -(Radial(k)+Radial(j)),Dark.Darkened(row*.05f),tag);
        }
        for(int k=0;k<sides;k++)
        {
            int j=(k+1)%sides;var t=outer[^1];var i=inner[^1];
            b.Quad(P(2.51f,2.84f,k),P(2.51f,2.84f,j),P(2.51f,2.52f,j),P(2.51f,2.52f,k),
                Vector3.Down,Iron,tag);
            b.Tri(new(0,t.Y,Rear),P(t.Y,t.R,k),P(t.Y,t.R,j),Vector3.Up,Brass,tag);
            b.Tri(new(0,i.Y,Rear),P(i.Y,i.R,k),P(i.Y,i.R,j),Vector3.Down,Dark,tag);
        }
        // Existing hung bronze support joins the crown to ceiling beam
        // (underside y9.92), without changing that actual solid beam.
        b.ClosedRound(new(0,0,Rear),Vector3.Up,12,[
            (8.73f,.54f,Brass),(9.05f,.54f,Brass),(9.16f,.43f,Bronze),
            (9.74f,.35f,Iron),(10.04f,.48f,Brass),(10.18f,.48f,Brass)],new(1,0));

        // The original bosses were hidden inside the large cylinder. All
        // 63 old groups now have actual attached domed protrusions on the
        // tapered body at the same heights and seven sector centers.
        for(int sector=0;sector<7;sector++)
        for(int row=0;row<3;row++)
        for(int col=-1;col<=1;col++)
        {
            float y=6.79f+row*.47f;
            float radius=row switch{0=>2.47f,1=>2.38f,_=>2.28f};
            float angle=(sector+.5f)*Mathf.Tau/7+Mathf.Atan2(col*.52f,radius);
            var outward=new Vector3(Mathf.Cos(angle),0,-Mathf.Sin(angle));
            var tangent=new Vector3(-outward.Z,0,outward.X);
            var at=new Vector3(0,y,Rear)+outward*radius;
            var id=new Vector2(2,sector*9+row*3+col+1);
            Vector3 Pnt(float depth,float r,int k)=>at+outward*depth+
                (tangent*Mathf.Cos(k*Mathf.Tau/6)+Vector3.Up*Mathf.Sin(k*Mathf.Tau/6))*r;
            for(int k=0;k<6;k++)
            {
                int j=(k+1)%6;
                Vector3 n=(Pnt(0,1,k)+Pnt(0,1,j))*.5f-at;
                b.Quad(Pnt(-.07f,.13f,k),Pnt(-.07f,.13f,j),Pnt(.06f,.145f,j),Pnt(.06f,.145f,k),n,Brass,id);
                b.Tri(Pnt(.06f,.145f,k),Pnt(.06f,.145f,j),at+outward*.18f,n+outward,Brass.Lightened(.18f),id);
                b.Tri(at-outward*.07f,Pnt(-.07f,.13f,k),Pnt(-.07f,.13f,j),-outward,Bronze,id);
            }
        }
        // Authentic external timber striker: the old rope endpoints
        // at x +/-3.23 are still attached to this same axis. No interior
        // clapper or sound activation is introduced.
        b.ClosedRound(new(0,4.25f,-14.53f),Vector3.Right,12,[
            (-4.28f,.32f,Wood),(-4.05f,.35f,Brass),(-3.84f,.35f,Brass),(-3.79f,.32f,Wood),
            (3.79f,.32f,Wood),(3.84f,.35f,Brass),(4.05f,.35f,Brass),(4.28f,.32f,Wood)],new(3,0));
    }

    static void ExerciseSeal(Builder b)
    {
        // Actual old stamped top height=.027+.004=.031m. Annular
        // strips keep original radii/width/color, dark matte and flush.
        Vector3 P(float r,int i)=>new(Mathf.Sin(i*Mathf.Tau/64)*r,.031f,Mathf.Cos(i*Mathf.Tau/64)*r);
        void Ring(float radius,float width,Color color,int id)
        {
            for(int i=0;i<64;i++)
            {
                int j=(i+1)%64;
                b.Quad(P(radius-width*.5f,i),P(radius+width*.5f,i),P(radius+width*.5f,j),P(radius-width*.5f,j),
                    Vector3.Up,color,new(id,i));
            }
        }
        Ring(11.9f,.27f,Iron,4);Ring(11.16f,.28f,Lacquer,5);Ring(4.24f,.16f,Lacquer,6);
        for(int i=0;i<64;i+=4)
        {
            var spin=new Basis(Vector3.Up,i*Mathf.Tau/64);
            var c=spin*new Vector3(0,.031f,10.43f);
            float d=i%16==0?1.13f:.55f;
            Vector3 Q(int x,int z)=>c+spin*new Vector3(x*.12f,0,z*d*.5f);
            b.Quad(Q(-1,-1),Q(1,-1),Q(1,1),Q(-1,1),Vector3.Up,Iron,new(7,i));
        }
    }

    internal static void Mount(StaticBody3D owner,Transform3D world)
    {
        if(bell==null||seal==null)
        {
            using var a=new Builder();using var b=new Builder();Bell(a);ExerciseSeal(b);
            bell=a.Bake();seal=b.Bake();
        }
        structuralPaint??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.86f};
        inkPaint??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=1};
        owner.AddChild(new MeshInstance3D{Name="IronBellDojoSculpt",Transform=world,Mesh=bell,MaterialOverride=structuralPaint});
        owner.AddChild(new MeshInstance3D{Name="IronBellDojoSeal",Transform=world,Mesh=seal,MaterialOverride=inkPaint,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }
}
