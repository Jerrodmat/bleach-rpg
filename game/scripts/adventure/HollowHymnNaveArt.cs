using Godot;
namespace Adventure;

// Original, non-solid suspended bone sanctuary for the existing Hollow
// Hymn Dread encounter. Outside the true radius11, no color-coded hazard,
// added light/collider/raid state or changes to the actual warning owner.
internal static class HollowHymnNaveArt
{
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("hollow-hymn-nave");
    static readonly Dictionary<bool,ArrayMesh> cache=[];
    static StandardMaterial3D? finish;
    sealed class Builder:IDisposable
    {
        readonly SurfaceTool t=new();
        readonly Color pale,bone,shadow,cut;
        internal Builder(bool bonePalette)
        {
            pale=new Color(bonePalette?"d6cec0":"c4d0eb");
            bone=new Color(bonePalette?"aaa2a1":"9ca9c3");
            shadow=new Color(bonePalette?"69616b":"626e89");
            cut=new Color(bonePalette?"443d49":"414c67");
            t.Begin(Godot.Mesh.PrimitiveType.Triangles);
        }
        void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 n,Color col,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(n)>0){(b,c)=(c,b);cross=-cross;}
            t.SetNormal(-cross.Normalized());t.SetColor(col.SrgbToLinear());t.SetUV2(tag);
            t.AddVertex(a);t.AddVertex(b);t.AddVertex(c);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color col,Vector2 tag)
        {Tri(a,b,c,n,col,tag);Tri(a,c,d,n,col,tag);}
        internal ArrayMesh Bake()
        {
            // Four diagonal pairs framing the arena, no cardinal entry
            // gates, solid floors or arches across the actual warning area.
            for(int i=0;i<4;i++)
            {
                float a=(i+.5f)*Mathf.Pi*.5f;
                var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var across=new Vector3(-radial.Z,0,radial.X);
                foreach(int s in new[]{-1,1})
                {
                    int id=i*2+(s>0?1:0);
                    Rib(radial,across,s,id);
                    Crest(radial,across,s,id);
                }
            }
            return t.Commit();
        }
        void Rib(Vector3 radial,Vector3 across,int s,int id)
        {
            // Large upward sweeping fragments, split at both ends and
            // visibly suspended off the ground, never a physical doorway
            // or climbable arch. Each side silhouette is individually curved.
            (float R,float U,float Y,float W,float D)[] rows=[
                (12.54f,1.62f,2.90f,.37f,.34f),
                (12.58f,1.85f,4.08f,.49f,.41f),
                (12.66f,1.90f,5.55f,.55f,.43f),
                (12.60f,1.53f,7.14f,.45f,.38f),
                (12.51f,.93f,8.82f,.34f,.30f),
                (12.44f,.49f,9.69f,.19f,.17f),
                (12.38f,.27f,10.38f,.075f,.07f)];
            Vector3 C(int r)=>radial*rows[r].R+across*(s*rows[r].U)+Vector3.Up*rows[r].Y;
            const int sides=10;
            Vector3 P(int r,int k)
            {
                var axis=(C(Math.Min(r+1,rows.Length-1))-C(Math.Max(r-1,0))).Normalized();
                var u=axis.Cross(radial).Normalized();var v=axis.Cross(u).Normalized();
                float a=k*Mathf.Tau/sides;
                float weather=1-.055f*(.5f+.5f*Mathf.Cos(k*2.17f+r*.55f+id*.39f));
                return C(r)+(u*(Mathf.Cos(a)*rows[r].W)+v*(Mathf.Sin(a)*rows[r].D))*weather;
            }
            for(int r=0;r<rows.Length-1;r++)
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;
                var a=P(r,k);var b=P(r,j);var c=P(r+1,j);var d=P(r+1,k);
                var n=(a+b+c+d)*.25f-(C(r)+C(r+1))*.5f;
                Color tone=k%5==0?shadow:k%3==0?pale:bone;
                if(r==0)tone=tone.Lerp(cut,.24f);
                Quad(a,b,c,d,n,tone,new(0,id));
            }
            int last=rows.Length-1;
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;
                Tri(C(0),P(0,k),P(0,j),C(0)-C(1),cut,new(1,id));
                Tri(C(last),P(last,k),P(last,j),C(last)-C(last-1),shadow,new(1,id));
            }
        }
        void Crest(Vector3 radial,Vector3 across,int s,int id)
        {
            // Two fractured anatomical cheek/brow plates per group. The
            // asymmetric almond aperture is a real hole in both skins,
            // not a texture or an active mask creature / boss target.
            Vector2[] outer=[new(.08f,8.15f),new(.48f,8.65f),new(1.02f,8.25f),new(1.10f,7.45f),
                new(.84f,6.55f),new(.48f,6.18f),new(.19f,6.55f),new(.05f,7.42f)];
            Vector2[] inner=[new(.26f,7.60f),new(.47f,7.76f),new(.77f,7.62f),new(.84f,7.43f),
                new(.68f,7.28f),new(.48f,7.18f),new(.30f,7.29f),new(.20f,7.43f)];
            Vector3 P(bool hole,int k,bool rear=false)
            {
                var p=hole?inner[k]:outer[k];
                float r=rear?12.57f:hole?12.28f:12.31f+.075f*(k%3==0?1:0);
                return radial*r+across*(s*p.X)+Vector3.Up*p.Y;
            }
            var center=radial*12.4f+across*(s*.5f)+Vector3.Up*7.45f;
            for(int k=0;k<8;k++)
            {
                int j=(k+1)%8;
                Quad(P(false,k),P(false,j),P(true,j),P(true,k),-radial,k%3==0?pale:bone,new(2,id));
                Quad(P(false,k,true),P(false,j,true),P(true,j,true),P(true,k,true),radial,shadow,new(3,id));
                Vector3 n=(P(false,k)+P(false,j))*.5f-center;n-=radial*n.Dot(radial);
                Quad(P(false,k),P(false,j),P(false,j,true),P(false,k,true),n,cut,new(4,id));
                Vector3 inward=center-(P(true,k)+P(true,j))*.5f;inward-=radial*inward.Dot(radial);
                Quad(P(true,k),P(true,j),P(true,j,true),P(true,k,true),inward,shadow,new(5,id));
            }
        }
        public void Dispose()=>t.Dispose();
    }
    internal static MeshInstance3D Mount(Node3D arena,Vector3 site)
    {
        bool bone=WorldArt.HuecoBoneArt;
        if(!cache.TryGetValue(bone,out var mesh))
        {
            using var b=new Builder(bone);mesh=b.Bake();cache.Add(bone,mesh);
        }
        finish??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=false,Roughness=.94f};
        var n=new MeshInstance3D{Name="HollowHymnNave",Position=site,Mesh=mesh,MaterialOverride=finish,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=120};
        arena.AddChild(n);return n;
    }
}
