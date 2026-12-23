using Godot;

namespace Adventure;

// Original dimensional prayer pavilion at the existing West Shrine.
// Exact physical stair/courtyard, solid body/platform, slope roof hulls,
// lamp, torii and offering/quest remain in WorldArt.
internal static class WestShrineHallArt
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-west-shrine-hall");
    static ArrayMesh? hall,tiles;
    static StandardMaterial3D? material;
    static readonly Color Plaster=new("f6e8cd"), Wood=new("552f39"), Red=new("c93129"),
        Cedar=new("8c3932"), Ink=new("242338"), Tile=new("354761"), Lip=new("495470"),
        Brass=new("d8ac6f"), Gold=new("f3c76c"), Purple=new("50355e"), Shoji=new("ead9b7");

    sealed class Builder:IDisposable
    {
        readonly SurfaceTool tool=new();
        internal Builder()=>tool.Begin(Mesh.PrimitiveType.Triangles);
        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 n,Color color,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(n)>0){(b,c)=(c,b);cross=-cross;}
            tool.SetNormal(-cross.Normalized());tool.SetColor(color);tool.SetUV2(tag);
            tool.AddVertex(a);tool.AddVertex(b);tool.AddVertex(c);
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color col,Vector2 tag)
        {Tri(a,b,c,n,col,tag);Tri(a,c,d,n,col,tag);}
        internal void Box(Vector3 p,Vector3 size,Color col,Vector2 tag,Basis? turn=null)
        {
            var e=size*.5f;var basis=turn??Basis.Identity;
            Vector3 P(int x,int y,int z)=>p+basis*(e*new Vector3(x,y,z));
            var a=P(-1,-1,-1);var b=P(1,-1,-1);var c=P(1,1,-1);var d=P(-1,1,-1);
            var f=P(-1,-1,1);var g=P(1,-1,1);var h=P(1,1,1);var i=P(-1,1,1);
            Quad(a,b,c,d,-basis.Z,col,tag);Quad(f,g,h,i,basis.Z,col,tag);
            Quad(a,f,i,d,-basis.X,col.Darkened(.10f),tag);Quad(b,g,h,c,basis.X,col.Darkened(.10f),tag);
            Quad(d,c,h,i,basis.Y,col.Lightened(.07f),tag);Quad(a,b,g,f,-basis.Y,col.Darkened(.17f),tag);
        }
        internal void Front(float x,float y,float w,float h,float z,Color color,Vector2 tag)
        {
            Vector3 P(int s,int t)=>new(x+s*w*.5f,y+t*h*.5f,z);
            Quad(P(-1,-1),P(1,-1),P(1,1),P(-1,1),Vector3.Back,color,tag);
        }
        internal void BevelFrame(float x,float y,float w,float h,Vector2 tag)
        {
            Vector3[] Edge(float inset,float z)=>[
                new(x-w*.5f+inset,y-h*.5f+inset,z),new(x+w*.5f-inset,y-h*.5f+inset,z),
                new(x+w*.5f-inset,y+h*.5f-inset,z),new(x-w*.5f+inset,y+h*.5f-inset,z)];
            var a=Edge(0,-9.60f);var b=Edge(0,-9.39f);var inner=Edge(.11f,-9.48f);
            for(int k=0;k<4;k++)
            {
                int j=(k+1)%4;var normal=k switch{0=>Vector3.Down,1=>Vector3.Right,2=>Vector3.Up,_=>Vector3.Left};
                Quad(a[k],a[j],b[j],b[k],normal,Wood.Darkened(.13f),tag);
                Quad(b[k],b[j],inner[j],inner[k],Vector3.Back,k==0?Brass:Wood.Lightened(.10f),tag);
            }
        }
        internal void Post(float x,int i)
        {
            var tag=new Vector2(2,i);
            (float Y,float W,Color C)[] rings=[
                (8.95f,.36f,Ink),(9.22f,.36f,Cedar),(9.31f,.30f,Red),
                (13.63f,.30f,Red),(13.78f,.36f,Cedar),(14.055f,.36f,Ink)];
            Vector3 P(int row,int k)
            {
                var a=rings[row];float r=a.W*.5f,e=.045f,d=.18f;
                Vector2[] p=[new(-r+e,-d),new(r-e,-d),new(r,-d+e),new(r,d-e),
                    new(r-e,d),new(-r+e,d),new(-r,d-e),new(-r,-d+e)];
                return new(x+p[k].X,a.Y,-9.24f+p[k].Y);
            }
            for(int row=0;row<rings.Length-1;row++)
            for(int k=0;k<8;k++)
            {
                int j=(k+1)%8;var a=P(row,k);var b=P(row,j);var c=P(row+1,j);var d=P(row+1,k);
                var n=(a+b+c+d)*.25f-new Vector3(x,(a.Y+b.Y+c.Y+d.Y)*.25f,-9.24f);
                Quad(a,b,c,d,n,k%2==0?rings[row].C:rings[row].C.Darkened(.15f),tag);
            }
            int last=rings.Length-1;
            for(int k=0;k<8;k++)
            {
                int j=(k+1)%8;
                Tri(new(x,rings[0].Y,-9.24f),P(0,k),P(0,j),Vector3.Down,Ink,tag);
                Tri(new(x,rings[last].Y,-9.24f),P(last,k),P(last,j),Vector3.Up,Ink,tag);
            }
        }
        internal void Coin(float x,Vector2 tag)
        {
            const int n=12;
            Vector3 Center(float d)=>new(x,12.87f,d);
            Vector3 P(int k,float z)=>Center(z)+new Vector3(.215f*Mathf.Sin(k*Mathf.Tau/n),.215f*Mathf.Cos(k*Mathf.Tau/n),0);
            for(int k=0;k<n;k++)
            {
                int j=(k+1)%n;var a=P(k,-8.96f);var b=P(j,-8.96f);var c=P(j,-8.865f);var d=P(k,-8.865f);
                Quad(a,b,c,d,(a+b)*.5f-Center(-8.96f),Brass,tag);
                Tri(Center(-8.96f),a,b,Vector3.Forward,Brass.Darkened(.2f),tag);
                Tri(Center(-8.865f),d,c,Vector3.Back,k%2==0?Gold:Brass,tag);
            }
        }
        internal void Rib(int i,int side)
        {
            var n=new Vector3(0,7,3*side).Normalized();float x=i*.48f;
            var tag=new Vector2(8,side*40+i+20);
            Vector3 Center(int row)
            {
                float t=row*.25f;return new(x,17.28f-3*t,-14+side*7*t);
            }
            Vector3 P(int row,int k)
            {
                Vector2[] cross=[new(-.075f,-.052f),new(.075f,-.052f),new(.06f,.055f),new(-.06f,.055f)];
                return Center(row)+Vector3.Right*cross[k].X+n*cross[k].Y;
            }
            for(int row=0;row<4;row++)
            for(int k=0;k<4;k++)
            {
                int j=(k+1)%4;var a=P(row,k);var b=P(row,j);var c=P(row+1,j);var d=P(row+1,k);
                var outward=(a+b+c+d)*.25f-(Center(row)+Center(row+1))*.5f;
                Quad(a,b,c,d,outward,k==2?Lip.Lightened(row%2==0?.12f:.035f):Lip.Darkened(.13f),tag);
            }
            var travel=(Center(4)-Center(0)).Normalized();
            for(int k=0;k<4;k++)
            {
                int j=(k+1)%4;
                Tri(Center(0),P(0,k),P(0,j),-travel,Ink,tag);
                Tri(Center(4),P(4,k),P(4,j),travel,Ink,tag);
            }
        }
        internal void CurvedCourse(float y,float z,float width,float h,float d,float rise,Color color,Vector2 tag)
        {
            Vector3 Center(int row)
            {
                float t=-1+row*.25f;
                return new(t*width*.5f,y+rise*t*t*t*t,z);
            }
            Vector3 P(int row,int k)
            {
                Vector2[] cross=[new(-h*.5f,-d*.5f),new(h*.5f,-d*.5f),new(h*.5f,d*.5f),new(-h*.5f,d*.5f)];
                return Center(row)+new Vector3(0,cross[k].X,cross[k].Y);
            }
            for(int row=0;row<8;row++)
            for(int k=0;k<4;k++)
            {
                int j=(k+1)%4;var a=P(row,k);var b=P(row,j);var c=P(row+1,j);var e=P(row+1,k);
                Quad(a,b,c,e,(a+b+c+e)*.25f-(Center(row)+Center(row+1))*.5f,k==1?color.Lightened(.09f):color,tag);
            }
            for(int k=0;k<4;k++)
            {
                int j=(k+1)%4;
                Tri(Center(0),P(0,k),P(0,j),Vector3.Left,color,tag);
                Tri(Center(8),P(8,k),P(8,j),Vector3.Right,color,tag);
            }
        }
        internal ArrayMesh Bake()=>tool.Commit();
        public void Dispose()=>tool.Dispose();
    }

    static void Hall(Builder m)
    {
        // The old actual solid wood body/platform remain rendered. Keep
        // the complete old plaster cladding extent and closed shoji; there
        // is no false entry into the solid prayer building.
        m.Box(new(0,11.64f,-14.4f),new(13.54f,4.58f,9.34f),Plaster,new(0,0));
        m.Box(new(0,11.42f,-9.66f),new(12.64f,4.12f,.13f),Cedar,new(0,1));
        for(int bay=0;bay<6;bay++)
        {
            float x=-5.25f+bay*2.1f;var tag=new Vector2(1,bay);
            m.Box(new(x,10.77f,-9.54f),new(1.74f,2.42f,.12f),Shoji.Darkened(bay%2==0?.015f:.095f),tag);
            m.BevelFrame(x,10.77f,1.96f,2.64f,tag);
            for(int k=-1;k<=1;k++)
                m.Front(x+k*.44f,10.77f,.045f,2.40f,-9.474f,Wood,tag);
            for(int k=-1;k<=1;k++)
                m.Front(x,10.77f+k*.59f,1.73f,.047f,-9.47f,Wood,tag);
            m.Box(new(x,9.42f,-9.46f),new(1.98f,.09f,.18f),Brass,tag);
        }
        for(int i=-3;i<=3;i++)
        {
            float x=i*2.1f;var tag=new Vector2(3,i);
            m.Post(x,i);
            float width=Mathf.Abs(i)==3?.92f:1.63f;
            m.Box(new(x,12.86f,-9.02f),new(width,1.09f,.14f),Wood,tag);
            m.Front(x,12.86f,width-.10f,.94f,-8.945f,Purple,tag);
            m.Coin(x,tag);
        }
        m.Box(new(0,13.54f,-9.62f),new(13.30f,.26f,.23f),Wood,new(4,0));
        m.Box(new(0,9.22f,-9.58f),new(13.30f,.23f,.20f),Cedar,new(4,1));
        for(int side=-1;side<=1;side+=2)
        {
            float x=6.776f*side;
            void Side(float z,float y,float w,float h)
            {
                Vector3 P(int a,int b)=>new(x,y+b*h*.5f,z+a*w*.5f);
                m.Quad(P(-1,-1),P(1,-1),P(1,1),P(-1,1),Vector3.Right*side,Wood,new(5,side));
            }
            for(int i=-2;i<=2;i++)Side(-14.4f+i*1.65f,11.62f,.14f,4.48f);
            Side(-14.4f,9.61f,9.28f,.12f);Side(-14.4f,13.49f,9.28f,.12f);
        }
        for(int i=-3;i<=3;i++)
        {
            float x=i*1.94f;
            m.Quad(new(x-.067f,9.40f,-19.076f),new(x+.067f,9.40f,-19.076f),
                new(x+.067f,13.86f,-19.076f),new(x-.067f,13.86f,-19.076f),Vector3.Forward,Wood,new(6,0));
        }
        foreach(float y in new[]{9.61f,13.49f})
            m.Quad(new(-6.71f,y-.06f,-19.076f),new(6.71f,y-.06f,-19.076f),
                new(6.71f,y+.06f,-19.076f),new(-6.71f,y+.06f,-19.076f),Vector3.Forward,Wood,new(6,0));
    }

    static void Roof(Builder m)
    {
        for(int s=-1;s<=1;s+=2)
        {
            float angle=s*Mathf.Atan2(3,7);var turn=new Basis(Vector3.Right,angle);
            var center=new Vector3(0,15.5f,-14+s*3.5f);
            // The exact old pitched slab visible transform and solid slope
            // remain aligned. Dimensional clay ribs occupy the old rod
            // envelopes; all rendered surfaces share one roof mesh.
            m.Box(center,new(17,.55f,Mathf.Sqrt(58)),Tile,new(7,s),turn);
            for(int i=-17;i<=17;i++)m.Rib(i,s);
            foreach(int gable in new[]{-1,1})
                m.Box(center+Vector3.Right*(8.43f*gable)+turn.Y*.31f,
                    new(.14f,.12f,Mathf.Sqrt(58)),Ink,new(9,s),turn);
            m.CurvedCourse(13.81f,-14+s*7,17.28f,.20f,.40f,.06f,Red,new(10,s));
            m.CurvedCourse(14.11f,-14+s*7,17.66f,.26f,.44f,.10f,Ink,new(11,s));
        }
        m.CurvedCourse(17.45f,-14,17.64f,.42f,.68f,.06f,Ink,new(12,0));
    }

    internal static void Mount(StaticBody3D owner,Transform3D pose)
    {
        if(hall==null||tiles==null)
        {
            using var a=new Builder();using var b=new Builder();Hall(a);Roof(b);
            hall=a.Bake();tiles=b.Bake();
        }
        material??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.91f};
        owner.AddChild(new MeshInstance3D{Name="WestShrineHallFacade",Transform=pose,Mesh=hall,MaterialOverride=material});
        owner.AddChild(new MeshInstance3D{Name="WestShrineHallTiles",Transform=pose,Mesh=tiles,MaterialOverride=material});
    }
}
