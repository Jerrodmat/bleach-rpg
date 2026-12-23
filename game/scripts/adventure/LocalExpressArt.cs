using Godot;
namespace Adventure;

// Original four-car commuter train sculpt. The existing AnimatableBody,
// collider, windows, lamps, timetable and movement support stay authoritative.
internal static class LocalExpressArt
{
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("karakura-express-sculpt");
    static ArrayMesh? mesh;
    static StandardMaterial3D? paint;
    sealed class Builder:IDisposable
    {
        readonly SurfaceTool t=new();
        readonly Color silver=new("d5dfe3"),silverShade=new("b5c1c8"),roof=new("9eacb4"),steel=new("798991"),
            charcoal=new("222635"),rubber=new("292534"),wheel=new("46525e"),teal=new("088b87"),
            gold=new("ffb021"),glass=new("20354d"),blue=new("43647b"),reflection=new("769ba8");
        internal Builder(){t.Begin(Godot.Mesh.PrimitiveType.Triangles);}
        void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 n,Color col,Vector2 tag)
        {
            var cross=(b-a).Cross(c-a);if(cross.LengthSquared()<1e-10f)return;
            if(cross.Dot(n)>0){(b,c)=(c,b);cross=-cross;}
            t.SetNormal(-cross.Normalized());t.SetColor(col.SrgbToLinear());t.SetUV2(tag);
            t.AddVertex(a);t.AddVertex(b);t.AddVertex(c);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,Color col,Vector2 tag)
        {Tri(a,b,c,n,col,tag);Tri(a,c,d,n,col,tag);}
        void Box(Vector3 p,Vector3 size,Color col,Vector2 tag,float bevel=.07f)
        {
            // Closed octagonal section around the vertical axis. Bevels are
            // inside the original rectangular visual equipment envelope.
            float w=size.X*.5f,d=size.Z*.5f,h=size.Y*.5f;
            float r=Mathf.Min(bevel,Mathf.Min(w,d)*.48f);
            Vector2[] ring=[new(-w+r,-d),new(w-r,-d),new(w,-d+r),new(w,d-r),
                new(w-r,d),new(-w+r,d),new(-w,d-r),new(-w,-d+r)];
            Vector3 P(int i,int y)=>p+new Vector3(ring[i].X,y*h,ring[i].Y);
            for(int i=0;i<8;i++)
            {
                int j=(i+1)%8;
                var n=(P(i,1)+P(j,1))*.5f-p-Vector3.Up*h;
                Quad(P(i,-1),P(j,-1),P(j,1),P(i,1),n,col.Darkened(i%2==0?.05f:.17f),tag);
                Tri(p+Vector3.Up*h,P(i,1),P(j,1),Vector3.Up,col.Lightened(.10f),tag);
                Tri(p+Vector3.Down*h,P(i,-1),P(j,-1),Vector3.Down,col.Darkened(.2f),tag);
            }
        }
        void Shell(int car,float z)
        {
            // Broad truly flat roof at old collision top3.525, side window
            // envelope x1.59, matching original belt heights and slight
            // bevels at body corners. Keep four real carriage divisions.
            Vector2[] half=[new(1.12f,.53f),new(1.47f,.63f),new(1.59f,.85f),
                new(1.615f,.87f),new(1.615f,1.21f),new(1.59f,1.23f),
                new(1.615f,1.25f),new(1.615f,1.33f),new(1.59f,1.35f),
                new(1.59f,3.11f),new(1.525f,3.42f),new(1.50f,3.525f)];
            var ring=half.Concat(half.Reverse().Select(p=>new Vector2(-p.X,p.Y))).ToArray();
            float[] length=[-6.86f,-6.60f,6.60f,6.86f];
            Vector3 P(int row,int j)
            {
                var p=ring[j];float shrink=row is 0 or 3?.97f:1;
                // Preserve the actual roof top height even at beveled ends.
                return new(p.X*shrink,p.Y,z+length[row]);
            }
            Color Tone(int j)
            {
                float height=(ring[j].Y+ring[(j+1)%ring.Length].Y)*.5f;
                return height>.86f&&height<1.22f?teal:height>1.24f&&height<1.34f?gold:
                    height>3.40f?roof:height<.72f?silverShade:silver;
            }
            for(int row=0;row<3;row++)
            for(int j=0;j<ring.Length;j++)
            {
                int k=(j+1)%ring.Length;
                var a=P(row,j);var b=P(row,k);var c=P(row+1,k);var d=P(row+1,j);
                var n=new Vector3((a.X+b.X+c.X+d.X)*.25f,(a.Y+b.Y+c.Y+d.Y)*.25f-2,0);
                Quad(a,b,c,d,n,Tone(j),new(0,car));
            }
            for(int j=0;j<ring.Length;j++)
            {
                int k=(j+1)%ring.Length;
                Tri(new(0,2,z-6.86f),P(0,j),P(0,k),Vector3.Forward,silverShade,new(1,car));
                Tri(new(0,2,z+6.86f),P(3,j),P(3,k),Vector3.Back,silverShade,new(1,car));
            }
        }
        void Wheel(Vector3 center,int car)
        {
            // Rail gauge x +/- .81 and the original bogie envelope.
            // Wheels are visual only; no track, body or collision change.
            const int sides=12;const float r=.29f,w=.095f;
            Vector3 P(int k,int sign)
            {
                float a=k*Mathf.Tau/sides;
                return center+new Vector3(sign*w,r*Mathf.Cos(a),r*Mathf.Sin(a));
            }
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;var n=(P(k,-1)+P(j,1))*.5f-center;
                Quad(P(k,-1),P(j,-1),P(j,1),P(k,1),n,rubber,new(5,car));
                Tri(center+Vector3.Left*w,P(k,-1),P(j,-1),Vector3.Left,wheel,new(5,car));
                Tri(center+Vector3.Right*w,P(k,1),P(j,1),Vector3.Right,wheel,new(5,car));
            }
        }
        void End(int car,float z,int sign,bool cab)
        {
            // Only the two true outside ends are driving cabs. Between the
            // cars, narrow gangway panels remain visibly separate. All
            // original GlowBox lamps stay at their actual original points.
            float face=z+sign*6.86f;
            Vector3 P(Vector2 p,float depth)=>new(p.X,p.Y,face+sign*depth);
            var toward=Vector3.Back*sign;
            Vector2[] outer=cab?[new(-1.43f,1.79f),new(1.43f,1.79f),new(1.44f,2.55f),
                new(1.23f,3.11f),new(.98f,3.19f),new(-.98f,3.19f),new(-1.23f,3.11f),new(-1.44f,2.55f)]:
                [new(-.83f,1.65f),new(.83f,1.65f),new(.85f,2.50f),new(.65f,2.93f),
                new(.46f,3.01f),new(-.46f,3.01f),new(-.65f,2.93f),new(-.85f,2.50f)];
            Vector2 C=new(0,cab?2.48f:2.33f);
            Vector2 I(int i)=>C+(outer[i]-C)*.84f;
            for(int i=0;i<8;i++)
            {
                int j=(i+1)%8;
                var tag=new Vector2(cab?6:8,car);
                Quad(P(outer[i],.055f),P(outer[j],.055f),P(I(j),.025f),P(I(i),.025f),
                    toward,i%3==0?roof:charcoal,tag);
                Tri(P(C,.025f),P(I(i),.025f),P(I(j),.025f),toward,cab?glass:charcoal,
                    new(cab?7:8,car));
            }
            if(cab)
            {
                // Double windscreen split and shallow angled reflection;
                // not emissive, not a new light, never intersects roof.
                Quad(P(new(-.034f,1.92f),.03f),P(new(.034f,1.92f),.03f),P(new(.034f,3.04f),.03f),
                    P(new(-.034f,3.04f),.03f),toward,steel,new(7,car));
                foreach(int s in new[]{-1,1})
                    Quad(P(new(s*.18f,2.83f),.03f),P(new(s*.93f,2.92f),.03f),
                        P(new(s*1.06f,2.76f),.03f),P(new(s*.18f,2.70f),.03f),toward,reflection,new(7,car));
            }
            else
            {
                // Real recessed-looking connection face, same car gaps.
                for(int i=-2;i<=2;i++)
                    Quad(P(new(-.62f,2.29f+i*.19f),.03f),P(new(.62f,2.29f+i*.19f),.03f),
                        P(new(.62f,2.34f+i*.19f),.03f),P(new(-.62f,2.34f+i*.19f),.03f),toward,wheel,new(8,car));
            }
            // Original upper amber strip and original single active lamp's
            // dark housing (the actual glowing part is intentionally old).
            Box(new(0,2.95f,face+sign*.07f),new(1.45f,.13f,.045f),new Color("ffb04f"),new(9,car),.035f);
            Box(new(sign*1.10f,1.48f,face+sign*.045f),new(.58f,.31f,.05f),charcoal,new(9,car),.045f);
        }
        internal ArrayMesh Bake()
        {
            for(int car=0;car<4;car++)
            {
                float z=14*(car-1.5f);
                Shell(car,z);
                Box(new(0,.47f,z),new(2.90f,.52f,13.86f),charcoal,new(2,car),.17f);
                Box(new(0,3.64f,z),new(2,.35f,5.6f),steel,new(3,car),.26f);
                for(int k=-5;k<=5;k++)
                {
                    float at=z+k*.45f;
                    Quad(new(-.79f,3.816f,at-.05f),new(.79f,3.816f,at-.05f),
                        new(.79f,3.816f,at+.05f),new(-.79f,3.816f,at+.05f),Vector3.Up,roof,new(10,car));
                }
                foreach(int s in new[]{-1,1})
                {
                    float bogie=z+4*s;
                    Box(new(0,.45f,bogie),new(2.55f,.22f,2.80f),rubber,new(4,car),.18f);
                    foreach(int axle in new[]{-1,1})
                    foreach(int wheelSide in new[]{-1,1})
                        Wheel(new(.81f*wheelSide,.36f,bogie+axle*.79f),car);
                    End(car,z,s,car==0&&s<0||car==3&&s>0);
                }
            }
            return t.Commit();
        }
        public void Dispose()=>t.Dispose();
    }
    internal static MeshInstance3D Mount(AnimatableBody3D owner)
    {
        if(mesh==null){using var b=new Builder();mesh=b.Bake();}
        paint??=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=false,Roughness=.82f};
        var n=new MeshInstance3D{Name="LocalExpressCarriages",Mesh=mesh,MaterialOverride=paint};
        owner.AddChild(n);return n;
    }
}
