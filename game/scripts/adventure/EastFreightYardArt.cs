using Godot;

namespace Adventure;

// Original industrial art for the existing East Freight Yard combat field.
// Old physical containers, rails, carriers, main beam/deck, cabin, hoist,
// warehouse, lamps and quests stay in WorldArt and use the same RNG.
internal static class EastFreightYardArt
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-east-freight-yard");
    static ArrayMesh? gantry,skins;
    static StandardMaterial3D? framePaint,skinPaint;
    static readonly Color Dark=new("242338"), Zinc=new("95a0a4"), Ivory=new("e8dac1");

    sealed class Surface:IDisposable
    {
        readonly SurfaceTool tool=new();
        internal Surface()=>tool.Begin(Mesh.PrimitiveType.Triangles);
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
        internal void Box(Vector3 at,Vector3 size,Color c,Vector2 tag)
        {
            var e=size*.5f;
            Vector3 P(int x,int y,int z)=>at+e*new Vector3(x,y,z);
            var a=P(-1,-1,-1);var b=P(1,-1,-1);var k=P(1,1,-1);var d=P(-1,1,-1);
            var f=P(-1,-1,1);var g=P(1,-1,1);var h=P(1,1,1);var i=P(-1,1,1);
            Quad(a,b,k,d,Vector3.Forward,c,tag);Quad(f,g,h,i,Vector3.Back,c,tag);
            Quad(a,f,i,d,Vector3.Left,c.Darkened(.10f),tag);Quad(b,g,h,k,Vector3.Right,c.Darkened(.10f),tag);
            Quad(d,k,h,i,Vector3.Up,c.Lightened(.08f),tag);Quad(a,b,g,f,Vector3.Down,c.Darkened(.16f),tag);
        }
        internal void Bar(Vector3 a,Vector3 b,float width,float depth,Color color,Vector2 tag)
        {
            var axis=(b-a).Normalized();
            var u=axis.Cross(Mathf.Abs(axis.Z)>.99f?Vector3.Right:Vector3.Back).Normalized();
            var v=u.Cross(axis).Normalized();
            float w=width*.5f,d=depth*.5f,e=Mathf.Min(w,d)*.23f;
            Vector2[] q=[new(-w+e,-d),new(w-e,-d),new(w,-d+e),new(w,d-e),
                new(w-e,d),new(-w+e,d),new(-w,d-e),new(-w,-d+e)];
            Vector3 Radial(int k)=>u*q[k].X+v*q[k].Y;
            for(int k=0;k<8;k++)
            {
                int j=(k+1)%8;
                Quad(a+Radial(k),a+Radial(j),b+Radial(j),b+Radial(k),Radial(k)+Radial(j),
                    k%2==0?color:color.Darkened(.18f),tag);
                Tri(a,a+Radial(k),a+Radial(j),-axis,color.Darkened(.16f),tag);
                Tri(b,b+Radial(k),b+Radial(j),axis,color.Lightened(.08f),tag);
            }
        }
        internal void Disc(Vector3 a,Vector3 b,float r,Color color,Vector2 tag)
        {
            const int sides=12;
            var axis=(b-a).Normalized();
            Vector3 R(int k)=>new(0,r*Mathf.Cos(k*Mathf.Tau/sides),r*Mathf.Sin(k*Mathf.Tau/sides));
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;Quad(a+R(k),a+R(j),b+R(j),b+R(k),R(k)+R(j),color,tag);
                Tri(a,a+R(k),a+R(j),-axis,color.Darkened(.16f),tag);
                Tri(b,b+R(k),b+R(j),axis,k%3==0?color.Lightened(.12f):color,tag);
            }
        }
        internal ArrayMesh Bake()=>tool.Commit();
        public void Dispose()=>tool.Dispose();
    }

    internal sealed class Builder:IDisposable
    {
        readonly Surface crane=new(),steel=new();
        readonly bool build=gantry==null||skins==null;
        static int CarId(int side,int j)=>(side<0?0:2)+(j<0?0:1);
        static int ContainerId(int side,int row,int level)=>(side<0?0:16)+(row+1)*3+level;

        internal void Container(Vector3 center,int side,int row,int level,string pigment)
        {
            if(!build)return;
            int id=ContainerId(side,row,level);var tag=new Vector2(0,id);var paint=new Color(pigment);
            // The actual old 13m body and both shadowed corner bands
            // remain literal render/physics. Corrugations are physical
            // shallow facets inside their original +/-2.34m trim span.
            foreach(int face in new[]{-1,1})
            for(int rib=-9;rib<=9;rib++)
            {
                float z=rib*.64f;
                float[] offset=[-.32f,-.085f,-.045f,.045f,.085f,.32f];
                float[] depth=[2.255f,2.255f,2.327f,2.327f,2.255f,2.255f];
                Vector3 P(int k,int y)=>center+new Vector3(face*depth[k],y*1.38f,z+offset[k]);
                for(int k=0;k<5;k++)
                    steel.Quad(P(k,-1),P(k+1,-1),P(k+1,1),P(k,1),Vector3.Right*face,
                        k switch{1=>paint.Darkened(.24f),2=>paint.Lightened(.10f),3=>paint.Darkened(.09f),_=>paint},tag);
            }
            // Closed end panels and hardware remain inside the original
            // body/end-rod envelope. No accessible container interior.
            var end=new Vector2(1,id);
            void End(float x,float y,float w,float h,float z,int front,Color color)
            {
                Vector3 P(int a,int b)=>center+new Vector3(x+a*w*.5f,y+b*h*.5f,z);
                steel.Quad(P(-1,-1),P(1,-1),P(1,1),P(-1,1),Vector3.Back*front,color,end);
            }
            for(int door=-1;door<=1;door+=2)
            {
                End(door*1.06f,0,2.06f,2.70f,6.513f,1,paint.Darkened(.13f));
                steel.Box(center+new Vector3(door*.99f,0,6.54f),new(.077f,2.81f,.074f),Zinc,end);
                foreach(int h in new[]{-1,1})
                    steel.Box(center+new Vector3(door*1.98f,h*.78f,6.542f),new(.17f,.18f,.062f),Dark,end);
                steel.Box(center+new Vector3(door*.69f,-.28f,6.542f),new(.65f,.12f,.062f),Zinc,end);
                End(door*1.06f,0,2.06f,2.70f,-6.513f,-1,paint.Darkened(.07f));
            }
            End(0,0,.082f,2.70f,6.519f,1,Dark);
            End(0,0,.082f,2.70f,-6.519f,-1,Dark);

            // Original interior-facing placard location, now a seated
            // pale enamel plate with two non-branded horizontal marks.
            var mark=new Vector2(2,id);
            steel.Box(center+new Vector3(-side*2.365f,.45f,4.8f),new(.09f,.53f,.82f),Ivory,mark);
            foreach(float y in new[]{.38f,.53f})
            {
                Vector3 P(int a,int b)=>center+new Vector3(-side*2.411f,y+b*.038f,4.8f+a*.26f);
                steel.Quad(P(-1,-1),P(1,-1),P(1,1),P(-1,1),Vector3.Left*side,Dark,mark);
            }
        }

        internal void Leg(int s,int j,string oxide,string frame,string rail)
        {
            if(!build)return;
            var tag=new Vector2(3,CarId(s,j));
            // Original centerlines: closed dimensional box-section
            // steel with bevel highlights instead of round cylinders.
            crane.Bar(new(s*16,.8f,-3+5*j),new(s*16,13,-3+1.2f*j),1.16f,1.16f,new Color(oxide),tag);
            crane.Bar(new(s*16,2,-3+4.58f*j),new(s*16,10.5f,-3-2*j),.32f,.32f,new Color(frame),tag);
            crane.Bar(new(s*16,1,-3+j*.33f),new(s*16,13,-3+j*.33f),.065f,.065f,new Color(rail),tag);
        }

        internal void Carrier(int s,int j,string ink,string zinc)
        {
            if(!build)return;
            var at=new Vector3(16*s,2,-3+j*4.65f);var tag=new Vector2(4,CarId(s,j));
            var dark=new Color(ink);var silver=new Color(zinc);
            // Existing solid carrier box remains. Bands stop slightly
            // inside its original decorative width; wheel/axle relief
            // joins its faces and never creates a new contact surface.
            for(int n=0;n<4;n++)crane.Box(new(at.X,1.35f+n*.48f,at.Z),new(1.54f,.16f,1.34f),dark,tag);
            foreach(int face in new[]{-1,1})
            {
                Vector3 P(float x)=>new(at.X+face*x,1.29f,at.Z);
                crane.Disc(P(.752f),P(.775f),.43f,dark,tag);
                crane.Disc(P(.768f),P(.78f),.16f,silver,tag);
            }
        }

        internal void Truss(int s,string oxide,string frame)
        {
            if(!build)return;
            float z=-3+s*1.32f;var red=new Color(oxide);var joint=new Color(frame);
            crane.Bar(new(-18.5f,13,z),new(18.5f,13,z),.73f,.59f,red,new(5,s));
            crane.Bar(new(-18.5f,15.5f,z),new(18.5f,15.5f,z),.42f,.61f,red,new(5,s));
            for(int k=-9;k<9;k++)
            {
                float a=k%2==0?13:15.5f,b=k%2==0?15.5f:13;
                crane.Bar(new(k*2,a,z),new(k*2+2,b,z),.21f,.21f,red,new(6,s*100+k+9));
            }
            // Each old brace junction gets visibly exposed, attached
            // dark gusset plates. Their back intersects the beam face;
            // the outer pigment projects just 20mm, not a new obstacle.
            for(int k=-9;k<=9;k++)
            {
                float y=k%2==0?13:15.5f,half=k%2==0?.295f:.305f;
                foreach(int face in new[]{-1,1})
                    crane.Box(new(k*2,y,z+face*(half-.005f)),new(.48f,.40f,.05f),joint,new(7,s*100+k+9));
            }
        }

        internal void Mount(StaticBody3D owner,Transform3D world)
        {
            if(build){gantry=crane.Bake();skins=steel.Bake();}
            framePaint??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.91f};
            skinPaint??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.96f};
            owner.AddChild(new MeshInstance3D{Name="EastFreightGantrySculpt",Mesh=gantry,Transform=world,MaterialOverride=framePaint});
            owner.AddChild(new MeshInstance3D{Name="EastFreightContainerSkins",Mesh=skins,Transform=world,MaterialOverride=skinPaint,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=136,VisibilityRangeEndMargin=10});
        }
        public void Dispose(){crane.Dispose();steel.Dispose();}
    }
}
