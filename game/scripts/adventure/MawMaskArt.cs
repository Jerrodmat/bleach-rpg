using Godot;

namespace Adventure;

// Original ruined Hollow mask for Maw Basin, not a depiction of a named
// canonical character. Actual old collision boxes, glow slits/embers,
// kites, field quest/foes, drift and terrain remain in WorldArt.
internal static class MawMaskArt
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-maw-mask");
    static ArrayMesh? mask;
    static StandardMaterial3D? legacy;

    internal sealed class Builder:IDisposable
    {
        readonly SurfaceTool tool=new();
        readonly bool build=mask==null;
        internal Builder()=>tool.Begin(Mesh.PrimitiveType.Triangles);
        void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 n,Color color,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(n)>0){(b,c)=(c,b);cross=-cross;}
            tool.SetNormal(-cross.Normalized());tool.SetColor(color.SrgbToLinear());tool.SetUV2(tag);
            tool.AddVertex(a);tool.AddVertex(b);tool.AddVertex(c);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color color,Vector2 tag)
        {Tri(a,b,c,n,color,tag);Tri(a,c,d,n,color,tag);}

        void Plate(Vector3[] lip,Vector3 front,float back,Color color,Color fracture,Vector2 tag)
        {
            // Real angular relief faces; dark sockets have closed recessed
            // backs, never a new visual/physical opening through the mask.
            Vector3 Rear(Vector3 p)=>new(p.X,p.Y,back);
            var backCenter=Rear(front);
            for(int k=0;k<lip.Length;k++)
            {
                int j=(k+1)%lip.Length;var a=lip[k];var b=lip[j];
                Color tint=k%4==1?color.Lerp(fracture,.17f):k%4==2?color.Darkened(.11f):color;
                Tri(front,a,b,Vector3.Forward,tint,tag);
                Quad(a,b,Rear(b),Rear(a),new((a.X+b.X)*.5f-front.X,(a.Y+b.Y)*.5f-front.Y,0),
                    color.Lerp(fracture,k%3==0?.32f:.13f),tag);
                Tri(backCenter,Rear(a),Rear(b),Vector3.Back,color.Darkened(.19f),tag);
            }
        }

        internal void Face(string bone,string rust,string ink)
        {
            if(!build)return;
            var ivory=new Color(bone);var fault=new Color(rust);var dark=new Color(ink);
            // Outer skull shell follows the old giant oval extent
            // (27 x 23 x 11) but its front is now an angular dark backing
            // below the actual bone plates, its far surface real pale bone.
            const int sides=16;
            (float Z,float Scale)[] rings=[(16.2f,.93f),(19,1),(22.8f,.72f),(24.5f,.18f)];
            Vector3 P(int row,int k)
            {
                float a=k*Mathf.Tau/sides;var r=rings[row];
                return new(Mathf.Cos(a)*13.5f*r.Scale,13+Mathf.Sin(a)*11.5f*r.Scale,r.Z);
            }
            var tag=new Vector2(0,0);
            for(int row=0;row<rings.Length-1;row++)
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;var a=P(row,k);var b=P(row,j);var c=P(row+1,j);var d=P(row+1,k);
                var n=(a+b+c+d)*.25f-new Vector3(0,13,(a.Z+b.Z+c.Z+d.Z)*.25f);
                Quad(a,b,c,d,n,k%3==0?ivory.Darkened(.18f):ivory,tag);
            }
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;
                Tri(new(0,13,16.2f),P(0,k),P(0,j),Vector3.Forward,dark,tag);
                Tri(new(0,13,24.5f),P(3,k),P(3,j),Vector3.Back,ivory.Darkened(.09f),tag);
            }

            Plate([new(-6.9f,21.8f,14.7f),new(-4.4f,24.1f,15.2f),new(0,24.5f,15.3f),
                new(4.9f,23.55f,15.1f),new(7.2f,21.4f,14.4f),new(4.2f,19.65f,13.8f),
                new(.9f,19.1f,13.75f),new(-4.4f,19.6f,14.15f)],
                new(0,22.05f,13.65f),16.8f,ivory,fault,new(1,0));
            Plate([new(-1.8f,19.1f,13.5f),new(1.6f,19.1f,13.5f),new(2.3f,15.0f,12.9f),
                new(1.2f,10.8f,12.25f),new(-1.2f,10.8f,12.25f),new(-2.3f,15.0f,12.9f)],
                new(0,14.9f,11.9f),16.7f,ivory,fault,new(1,1));
            // Lower rim and actual dark backed maw. The original body and
            // lower collision boxes remain precisely where they were.
            Plate([new(-9,.3f,13.35f),new(-7,1.2f,13.3f),new(-2,1.25f,13.25f),
                new(2,1.1f,13.25f),new(7,1.25f,13.3f),new(9,.3f,13.55f),
                new(6,-.7f,14.1f),new(-6,-.7f,14.1f)],
                new(0,.22f,13.20f),16.2f,fault,ivory,new(1,2));
            Plate([new(-8.4f,3,15.5f),new(-7,9.0f,15.65f),new(-3,10.75f,15.65f),
                new(3,10.75f,15.65f),new(7,9.0f,15.65f),new(8.4f,3,15.5f),
                new(5,.7f,15.5f),new(-5,.7f,15.5f)],
                new(0,5.4f,15.3f),18.2f,dark,dark,new(1,3));
        }

        internal void Cheek(int side,string bone,string rust,string ink)
        {
            if(!build)return;
            var ivory=new Color(bone);var fault=new Color(rust);var dark=new Color(ink);
            Vector3 V(float x,float y,float z)=>new(side*x,y,z);
            void FacePlate(Vector3[] points,Vector3 at,float depth,Color c,Color shade,int id)
                =>Plate(points,at,depth,c,shade,new(2,10*side+id));
            // The original exact red slit box at z=11.47 remains in
            // front of these recessed dark socket faces. Its angled
            // bounds are not covered by the brow or lower cheek plate.
            FacePlate([V(.9f,15.2f,13.35f),V(2.5f,17.4f,13.35f),V(6.8f,19,13.75f),
                V(10.2f,18.4f,14),V(10.5f,16.1f,13.9f),V(6.8f,14.3f,13.2f),
                V(3.1f,13.5f,13.2f),V(.9f,14.2f,13.1f)],
                V(5,16.3f,12.55f),16.6f,dark,dark,0);
            FacePlate([V(.8f,19.4f,14.15f),V(4.2f,21,14.0f),V(8.5f,22,14.55f),
                V(11.5f,19.4f,14.7f),V(10.6f,18.2f,13.2f),V(7.3f,18.15f,12.9f),
                V(3,16.8f,12.65f),V(1.1f,16.7f,13.3f)],
                V(6,19.45f,12.1f),17.1f,ivory,fault,1);
            FacePlate([V(2.1f,12.5f,13.35f),V(7,14.3f,12.9f),V(10.8f,15.7f,13.2f),
                V(13.7f,13.5f,14.3f),V(14.9f,7,15.4f),V(12.9f,2.5f,15.0f),
                V(9.0f,4.1f,13.35f),V(6.1f,9,12.85f)],
                V(9,9.5f,12.75f),18.0f,ivory,fault,2);
            FacePlate([V(12,16.3f,16.1f),V(14.8f,17.4f,16.7f),V(16.2f,12.2f,17.0f),
                V(15.4f,5,16.8f),V(12.4f,1.2f,16.0f),V(11.1f,8.5f,15.0f)],
                V(13.5f,10.5f,14.5f),20.2f,ivory,fault,3);
            // Closed dark seat for the actual old glowing slit, joined
            // into the recessed eye socket rather than floating in air.
            var eyeBasis=new Basis(Vector3.Back,side*.37f);
            var eye=new Vector3(side*5.3f,15.97f,11.54f);
            Vector3 S(float x,float y)=>eye+eyeBasis*new Vector3(x,y,0);
            Plate([S(-3.42f,-.27f),S(-3.22f,-.40f),S(3.22f,-.40f),S(3.42f,-.27f),
                S(3.42f,.27f),S(3.22f,.40f),S(-3.22f,.40f),S(-3.42f,.27f)],
                eye-Vector3.Back*.01f,13.2f,dark,dark,new(2,10*side+4));
        }

        internal void Spike(Vector3 root,Vector3 tip,float width,string color,Vector2 tag)
        {
            if(!build)return;
            var axis=(tip-root).Normalized();
            var x=axis.Cross(Mathf.Abs(axis.Z)>.99f?Vector3.Right:Vector3.Back).Normalized();
            var z=x.Cross(axis).Normalized();var tint=new Color(color);
            (float T,float R)[] rings=[(0,.5f),(.2f,.41f),(.65f,.24f),(.90f,.08f)];
            Vector3 R(int k)=>x*Mathf.Cos(k*Mathf.Tau/6)+z*Mathf.Sin(k*Mathf.Tau/6);
            Vector3 P(int row,int k)=>root.Lerp(tip,rings[row].T)+R(k)*(width*rings[row].R);
            for(int row=0;row<rings.Length-1;row++)
            for(int k=0;k<6;k++)
            {
                int j=(k+1)%6;Quad(P(row,k),P(row,j),P(row+1,j),P(row+1,k),R(k)+R(j),
                    k%3==0?tint.Darkened(.22f):tint,tag);
            }
            for(int k=0;k<6;k++)
            {
                int j=(k+1)%6;
                Tri(root,P(0,k),P(0,j),-axis,tint.Darkened(.22f),tag);
                Tri(P(3,k),P(3,j),tip,R(k)+R(j)+axis*.3f,tint.Lightened(.08f),tag);
            }
        }

        internal void Horn(int side,int end,Func<float,Vector3> centerline,string bone,string rust,string dusk)
        {
            if(!build)return;
            var ivory=new Color(bone);var fault=new Color(rust);var seam=new Color(dusk);
            const int sides=8;
            float total=end*.1f;
            var rings=new List<(float T,float R,Color C)>();
            for(int j=0;j<end;j++)
            {
                float r=(5.95f-.46f*j)*.5f;
                // Same old collar width (+.2m diameter), now continuous
                // with the actual horn rather than overlapping cylinders.
                rings.Add((j*.1f,r+.08f,seam));
                rings.Add((j*.1f+.023f,r-.015f,j%3==0?fault:ivory));
            }
            rings.Add((total,(5.95f-.46f*(end-1))*.5f,ivory));
            Vector3 Tangent(float t)=>(centerline(Mathf.Min(total,t+.005f))-centerline(Mathf.Max(0,t-.005f))).Normalized();
            Vector3 Radial(int row,int k)
            {
                var axis=Tangent(rings[row].T);
                var u=axis.Cross(Vector3.Back).Normalized();var v=u.Cross(axis).Normalized();
                return u*Mathf.Cos(k*Mathf.Tau/sides)+v*Mathf.Sin(k*Mathf.Tau/sides);
            }
            Vector3 P(int row,int k)=>centerline(rings[row].T)+Radial(row,k)*rings[row].R;
            var tag=new Vector2(4,side);
            for(int row=0;row<rings.Count-1;row++)
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;
                var color=k%3==0?rings[row].C.Darkened(.20f):rings[row].C;
                Quad(P(row,k),P(row,j),P(row+1,j),P(row+1,k),Radial(row,k)+Radial(row,j),color,tag);
            }
            int last=rings.Count-1;
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;
                Tri(centerline(0),P(0,k),P(0,j),-Tangent(0),seam,tag);
                Tri(centerline(total),P(last,k),P(last,j),Tangent(total),ivory,tag);
            }
        }

        internal void Mount(StaticBody3D owner,Vector3 center,Material? bone)
        {
            if(build)mask=tool.Commit();
            legacy??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=false,Roughness=.94f};
            owner.AddChild(new MeshInstance3D{Name="MawBasinSculptedMask",Position=center,Mesh=mask,MaterialOverride=bone??legacy});
        }
        public void Dispose()=>tool.Dispose();
    }
}
