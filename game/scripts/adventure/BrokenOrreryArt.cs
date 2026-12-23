using Godot;

namespace Adventure;

// Original dimensional ruins around the real Broken Orrery. The existing
// animated rings, eclipse, gold inlays, floor, light and quest remain in
// WorldArt; this mesh changes only the old visible stone/crown primitives.
internal static class BrokenOrreryArt
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-broken-orrery");
    static ArrayMesh? stone;
    static StandardMaterial3D? legacy;

    internal sealed class Builder:IDisposable
    {
        readonly SurfaceTool tool=new();
        readonly bool build=stone==null;
        internal Builder()=>tool.Begin(Mesh.PrimitiveType.Triangles);
        void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 outward,Color color,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(outward)>0){(b,c)=(c,b);cross=-cross;}
            tool.SetNormal(-cross.Normalized());tool.SetColor(color.SrgbToLinear());tool.SetUV2(tag);
            tool.AddVertex(a);tool.AddVertex(b);tool.AddVertex(c);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color color,Vector2 tag)
        {Tri(a,b,c,n,color,tag);Tri(a,c,d,n,color,tag);}
        static int Id(int side,int i)=>(side<0?0:10)+i;

        internal void Column(Vector3 basePoint,float h,int side,int i,string ivory,string ice,string dusk,string voidInk,string brass)
        {
            if(!build)return;
            var light=new Color(ivory);var baseTint=new Color(ice);var dark=new Color(dusk);var ink=new Color(voidInk);
            var edge=new Color(brass);var tag=new Vector2(0,Id(side,i));
            float lo=Mathf.Max(1.34f,h*.155f),hi=h*.785f;
            (float Y,float W,float N,Color C,bool Slot)[] rings=[
                (0,4.40f,.010f,ink,false),(.20f,4.40f,.010f,baseTint,false),
                (1.24f,4.40f,.010f,baseTint,false),(1.26f,4.40f,.010f,baseTint,false),
                (1.29f,3.16f,.010f,light,false),(lo,3.16f,.010f,light,true),
                (lo+.06f,3.16f,.16f,light,true),(hi-.06f,3.16f,.16f,light,true),
                (hi,3.16f,.010f,light,false),(h-.98f,3.16f,.010f,light,false),
                (h-.95f,3.36f,.010f,ink,false),(h-.41f,3.36f,.010f,ink,false),
                (h-.38f,3.16f,.010f,light,false),(h,3.16f,.010f,light,false)];
            Vector3 P(int row,int k)
            {
                var a=rings[row];float w=a.W*.5f,d=w,cut=a.W>4?.25f:.16f;
                // Actual negative relief: both broad faces turn inward
                // into their narrow meridian slot. Existing gold GlowBox
                // passes through the same exact slot center as before.
                Vector2[] q=[new(-w+cut,-d),new(-.33f,-d),new(-.27f,-d+a.N),new(.27f,-d+a.N),
                    new(.33f,-d),new(w-cut,-d),new(w,-d+cut),new(w,d-cut),new(w-cut,d),
                    new(.33f,d),new(.27f,d-a.N),new(-.27f,d-a.N),new(-.33f,d),
                    new(-w+cut,d),new(-w,d-cut),new(-w,-d+cut)];
                return basePoint+new Vector3(q[k].X,a.Y,q[k].Y);
            }
            for(int row=0;row<rings.Length-1;row++)
            for(int k=0;k<16;k++)
            {
                int j=(k+1)%16;var a=P(row,k);var b=P(row,j);var c=P(row+1,j);var d=P(row+1,k);
                var n=(a+b+c+d)*.25f-basePoint;
                n.Y=0;
                var tint=rings[row].Slot&&(k is 2 or 10)?dark:
                    rings[row].Slot&&(k is 1 or 3 or 9 or 11)?edge.Lerp(baseTint,.55f):
                    k is 5 or 7 or 13 or 15?rings[row].C.Darkened(.14f):rings[row].C;
                Quad(a,b,c,d,n,tint,tag);
            }
            int last=rings.Length-1;
            for(int k=0;k<16;k++)
            {
                int j=(k+1)%16;
                Tri(basePoint,P(0,k),P(0,j),Vector3.Down,ink,tag);
                Tri(basePoint+Vector3.Up*h,P(last,k),P(last,j),Vector3.Up,light,tag);
            }
        }

        static Vector3 Ring(Vector3 center,Vector3 size,int k)
        {
            float x=size.X*.5f,z=size.Z*.5f,cut=Mathf.Min(x,z)*.20f;
            Vector2[] p=[new(-x+cut,-z),new(x-cut,-z),new(x,-z+cut),new(x,z-cut),
                new(x-cut,z),new(-x+cut,z),new(-x,z-cut),new(-x,-z+cut)];
            return center+new Vector3(p[k].X,0,p[k].Y);
        }
        void Beveled(Vector3 center,Basis turn,Vector3 size,Color tint,Vector2 tag)
        {
            Vector3 P(int row,int k)=>center+turn*Ring(Vector3.Up*(size.Y*(row==0?-.5f:.5f)),size,k);
            for(int k=0;k<8;k++)
            {
                int j=(k+1)%8;var a=P(0,k);var b=P(0,j);var c=P(1,j);var d=P(1,k);
                var n=(a+b+c+d)*.25f-center;
                Quad(a,b,c,d,n,k%2==0?tint:tint.Darkened(.17f),tag);
                Tri(center-turn.Y*size.Y*.5f,a,b,-turn.Y,tint.Darkened(.19f),tag);
                Tri(center+turn.Y*size.Y*.5f,d,c,turn.Y,tint.Lightened(.11f),tag);
            }
        }

        internal void Crown(Vector3 basePoint,float h,int side,string ivory,string brass)
        {
            if(!build)return;
            // Same old angled spire endpoints and top collar, with real
            // faceted spear mineral instead of a single primitive cone.
            var tip=basePoint+new Vector3(1.3f*side,h+7,0);
            var root=basePoint+Vector3.Up*h;
            var axis=(tip-root).Normalized();
            var x=axis.Cross(Vector3.Back).Normalized();var z=x.Cross(axis).Normalized();
            var col=new Color(ivory);var tag=new Vector2(1,Id(side,0));
            (float T,float R)[] rings=[(0,1.485f),(.18f,1.27f),(.65f,.76f),(.90f,.19f)];
            Vector3 R(int k)=>x*Mathf.Cos(k*Mathf.Tau/6)+z*Mathf.Sin(k*Mathf.Tau/6);
            Vector3 P(int row,int k)=>root.Lerp(tip,rings[row].T)+R(k)*rings[row].R;
            for(int row=0;row<rings.Length-1;row++)
            for(int k=0;k<6;k++)
            {
                int j=(k+1)%6;Quad(P(row,k),P(row,j),P(row+1,j),P(row+1,k),R(k)+R(j),
                    k%3==0?col.Darkened(.23f):col.Lightened(.07f),tag);
            }
            for(int k=0;k<6;k++)
            {
                int j=(k+1)%6;
                Tri(root,P(0,k),P(0,j),-axis,col.Darkened(.18f),tag);
                Tri(P(3,k),P(3,j),tip,R(k)+R(j)+axis*.25f,col,tag);
            }
            Beveled(basePoint+Vector3.Up*(h+1),Basis.Identity,new(3.61f,.28f,3.61f),
                new Color(brass),new(3,Id(side,0)));
        }

        internal void Fragment(Vector3 center,Vector3 size,Basis turn,int side,int i,int index,string color,string dusk)
        {
            if(!build)return;
            var tag=new Vector2(2,Id(side,i)*3+index);
            var tint=new Color(color);var fracture=new Color(dusk);
            // Eight bevel edges, asymmetrical broken termini and true
            // diagonal facets in the old tilted primitive's own envelope.
            // Deterministic indexing only: no RNG or floating simulation.
            Vector3 P(int row,int k)
            {
                var p=Ring(Vector3.Zero,size,k);
                float y=size.Y*.5f*(.77f+.19f*Mathf.Sin(k*2.13f+i+side*.74f+index*1.19f+row*2.17f));
                return center+turn*(p+Vector3.Up*(row==0?-y:y));
            }
            for(int k=0;k<8;k++)
            {
                int j=(k+1)%8;var a=P(0,k);var b=P(0,j);var c=P(1,j);var d=P(1,k);
                var n=(a+b+c+d)*.25f-center;
                Quad(a,b,c,d,n,k%3==0?tint.Lerp(fracture,.27f):tint,tag);
                Tri(center-turn.Y*size.Y*.33f,a,b,-turn.Y,fracture.Lerp(tint,.32f),tag);
                Tri(center+turn.Y*size.Y*.32f,d,c,turn.Y,k%2==0?tint:tint.Darkened(.16f),tag);
            }
        }

        internal void Crosspiece(string ivory,string dusk,string brass)
        {
            if(!build)return;
            var center=new Vector3(0,23.57f,19.63f);
            var tag=new Vector2(4,0);var light=new Color(ivory);var ink=new Color(dusk);var gold=new Color(brass);
            var turn=new Basis(Vector3.Back,-Mathf.Pi*.5f);
            (float Y,float W,float D,Color C)[] rings=[
                (-4,1.74f,2.54f,ink),(-3.83f,1.74f,2.54f,gold),
                (-3.72f,1.64f,2.44f,light),(3.72f,1.64f,2.44f,light),
                (3.83f,1.74f,2.54f,gold),(4,1.74f,2.54f,ink)];
            Vector3 P(int row,int k)=>center+turn*Ring(Vector3.Up*rings[row].Y,new(rings[row].W,0,rings[row].D),k);
            for(int row=0;row<rings.Length-1;row++)
            for(int k=0;k<8;k++)
            {
                int j=(k+1)%8;var a=P(row,k);var b=P(row,j);var c=P(row+1,j);var d=P(row+1,k);
                Quad(a,b,c,d,new(0,(a.Y+b.Y+c.Y+d.Y)*.25f-center.Y,(a.Z+b.Z+c.Z+d.Z)*.25f-center.Z),
                    k%2==0?rings[row].C:rings[row].C.Darkened(.14f),tag);
            }
            for(int k=0;k<8;k++)
            {
                int j=(k+1)%8;Tri(center-turn.Y*4,P(0,k),P(0,j),-turn.Y,ink,tag);
                Tri(center+turn.Y*4,P(rings.Length-1,k),P(rings.Length-1,j),turn.Y,ink,tag);
            }
        }

        internal void Mount(StaticBody3D owner,Vector3 center,Material? bone)
        {
            if(build)stone=tool.Commit();
            legacy??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=false,Roughness=.93f};
            owner.AddChild(new MeshInstance3D{Name="BrokenOrreryObservatory",Position=center,Mesh=stone,MaterialOverride=bone??legacy});
        }
        public void Dispose()=>tool.Dispose();
    }
}
