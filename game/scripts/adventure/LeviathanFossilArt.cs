using Godot;
namespace Adventure;

// Original eroded fossil silhouette for the existing Leviathan Ribs.
// This is a cosmetic adaptation of the game's rain-song setting. No
// newly invented canon creature, light, interaction, collision or reward.
internal static class LeviathanFossilArt
{
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("leviathan-fossil");
    static readonly Dictionary<(string Bone,string Ice,string Dusk),ArrayMesh> Meshes=[];
    static StandardMaterial3D? finish;

    internal sealed class Builder:IDisposable
    {
        readonly (string Bone,string Ice,string Dusk) key;
        readonly Color bone,ice,dusk;
        readonly SurfaceTool? t;
        internal Builder(string boneTint,string iceTint,string duskTint)
        {
            key=(boneTint,iceTint,duskTint);
            bone=new Color(boneTint);ice=new Color(iceTint);dusk=new Color(duskTint);
            if(!Meshes.ContainsKey(key))
            {
                t=new SurfaceTool();
                t.Begin(Godot.Mesh.PrimitiveType.Triangles);
            }
        }
        void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 outward,Color col,Vector2 tag)
        {
            if(t==null)return;
            var cross=(b-a).Cross(c-a);if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(outward)>0){(b,c)=(c,b);cross=-cross;}
            t.SetNormal(-cross.Normalized());t.SetColor(col.SrgbToLinear());t.SetUV2(tag);
            t.AddVertex(a);t.AddVertex(b);t.AddVertex(c);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color col,Vector2 tag)
        {Tri(a,b,c,n,col,tag);Tri(a,c,d,n,col,tag);}
        internal void Fracture(Vector3 center,Vector3 tangent,Vector3[] originalRim,int id)
        {
            if(t==null)return;
            // The outer ring is the exact old uncapped rib perimeter.
            // A small jagged ivory lip, then inward dark cortex and
            // recessed cavity. The hole is smaller than a character's
            // body and the old physical rib cylinders are unchanged.
            int n=originalRim.Length;
            Vector3 P(int row,int i)
            {
                Vector3 radial=originalRim[i]-center;
                if(row==0)return originalRim[i];
                if(row==1)return center+radial*(.77f+.065f*Mathf.Sin(i*2.71f+id))-tangent*(.022f+.018f*(i%3));
                if(row==2)return center+radial*.61f-tangent*(.17f+.024f*Mathf.Cos(i*1.7f));
                return center+radial*.43f-tangent*(.42f+.024f*Mathf.Sin(i*1.6f));
            }
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n;
                var radial=(originalRim[i]+originalRim[j])*.5f-center;
                Quad(P(0,i),P(0,j),P(1,j),P(1,i),tangent,
                    bone.Lerp(ice,.12f+.08f*(i%3)),new(0,id));
                Quad(P(1,i),P(1,j),P(2,j),P(2,i),tangent-radial*.35f,
                    ice.Lerp(dusk,.14f+.08f*(i%3)),new(1,id));
                Quad(P(2,i),P(2,j),P(3,j),P(3,i),-radial+tangent*.15f,
                    dusk.Lerp(ice,.16f+.07f*(i%3)),new(2,id));
                Tri(center-tangent*.47f,P(3,i),P(3,j),tangent,dusk.Darkened(.32f),new(3,id));
            }
        }
        void Vertebra(float z,int id)
        {
            // All pieces fit within the original half-buried 3.6 x 1.53m
            // body and .26m visible crown. The spinal path stays low and
            // remains non-solid exactly as the old decorative spheres.
            const int n=12;
            var center=new Vector3(38,0,z);
            (float Y,float X,float Z,Color C)[] rings=[
                (-.91f,1.12f,.58f,dusk),(-.48f,1.8f,.765f,ice),(-.06f,1.56f,.72f,bone),
                (.15f,1.26f,.58f,bone),(.26f,.81f,.39f,bone),(.17f,.47f,.24f,ice)];
            Vector3 P(int row,int k)
            {
                float angle=k*Mathf.Tau/n;var a=rings[row];
                float ridge=1-.065f*(.5f+.5f*Mathf.Cos(angle*4+id*.23f));
                return center+new Vector3(Mathf.Cos(angle)*a.X*ridge,a.Y,Mathf.Sin(angle)*a.Z*ridge);
            }
            for(int row=0;row<rings.Length-1;row++)
            for(int k=0;k<n;k++)
            {
                int j=(k+1)%n;Vector3 radial=(P(row,k)+P(row,j))*.5f-center;radial.Y=0;
                var outward=row>=3?Vector3.Up+radial*.12f:radial;
                var col=rings[row].C.Lerp(ice,.08f+.12f*(k%3));
                Quad(P(row,k),P(row,j),P(row+1,j),P(row+1,k),outward,col,new(4,id));
            }
            for(int k=0;k<n;k++)
            {
                int j=(k+1)%n;
                Tri(center+Vector3.Up*rings[0].Y,P(0,k),P(0,j),Vector3.Down,dusk,new(4,id));
                Tri(center+Vector3.Up*rings[^1].Y,P(rings.Length-1,k),P(rings.Length-1,j),Vector3.Up,
                    ice.Darkened(.06f),new(4,id));
            }
        }
        void NeuralSpine(float z,int id)
        {
            // Same eight old small teeth, aligned to their old exact
            // root and .83m tip, now tapered bone rather than prism.
            Vector3 root=new(38,0,z),middle=new(38,.42f,z-.18f),tip=new(38,.83f,z-.4f);
            var axis=(tip-root).Normalized();
            var up=axis.Cross(Vector3.Right).Normalized();
            var side=axis.Cross(up).Normalized();
            Vector3 P(Vector3 c,float r,int k)=>c+(up*Mathf.Cos(k*Mathf.Tau/6)+side*Mathf.Sin(k*Mathf.Tau/6))*r;
            for(int k=0;k<6;k++)
            {
                int j=(k+1)%6;
                var a=P(root,.235f,k);var b=P(root,.235f,j);
                var c=P(middle,.155f,j);var d=P(middle,.155f,k);
                var n=(a+b)*.5f-root;
                Tri(root,a,b,-axis,ice,new(5,id));
                Quad(a,b,c,d,n,k%2==0?bone:ice,new(5,id));
                Tri(d,c,tip,n,bone,new(5,id));
            }
        }
        internal void Spine()
        {
            if(t==null)return;
            for(int j=0;j<12;j++)
            {
                float z=-70-j*1.77f;Vertebra(z,j);
                if(j%3!=0)NeuralSpine(z,j);
            }
        }
        internal void Mount(StaticBody3D owner)
        {
            if(!Meshes.TryGetValue(key,out var mesh))
            {
                mesh=t!.Commit();Meshes.Add(key,mesh);
            }
            finish??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=false,Roughness=.93f};
            owner.AddChild(new MeshInstance3D{Name="LeviathanFossilResonators",Mesh=mesh,MaterialOverride=finish});
        }
        public void Dispose()=>t?.Dispose();
    }
}
