using Godot;

namespace Adventure;

// Original spiritual rehearsal vista. Not a canonical named Bleach realm.
// All geometry is render-only, owned by the existing Mirror Lake WorldArt.
internal static class MirrorLakeVistaArt
{
    internal static bool Enabled=!OS.GetCmdlineUserArgs().Contains("classic-mirror-lake");
    sealed class Paint:IDisposable
    {
        readonly SurfaceTool s=new();
        internal Paint()=>s.Begin(Mesh.PrimitiveType.Triangles);
        internal void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint)
        {
            var n=(b-a).Cross(c-a);if(n.LengthSquared()<1e-8f)return;
            s.SetNormal(n.Normalized());s.SetColor(tint);
            s.AddVertex(a);s.AddVertex(b);s.AddVertex(c);
        }
        internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint)
        {Tri(a,b,c,tint);Tri(a,c,d,tint);}
        internal void Box(Vector3 p,Vector3 size,Color tint)
        {
            Vector3 h=size*.5f;
            Vector3 P(float x,float y,float z)=>p+h*new Vector3(x,y,z);
            var a=P(-1,-1,-1);var b=P(1,-1,-1);var c=P(1,1,-1);var d=P(-1,1,-1);
            var e=P(-1,-1,1);var f=P(1,-1,1);var g=P(1,1,1);var h1=P(-1,1,1);
            Quad(a,d,c,b,tint.Darkened(.16f));Quad(e,f,g,h1,tint);
            Quad(a,e,h1,d,tint.Darkened(.15f));Quad(b,c,g,f,tint.Lightened(.055f));
            Quad(d,h1,g,c,tint.Lightened(.13f));Quad(a,b,f,e,tint.Darkened(.21f));
        }
        internal void Tube(Vector3[] centers,float[] radii,int sides,Color tint,bool braid=false)
        {
            int rows=centers.Length;
            var rings=new Vector3[rows,sides];
            for(int i=0;i<rows;i++)
            {
                var tangent=(centers[Math.Min(rows-1,i+1)]-centers[Math.Max(0,i-1)]).Normalized();
                var side=tangent.Cross(Mathf.Abs(tangent.Y)>.8f?Vector3.Right:Vector3.Up).Normalized();
                var up=side.Cross(tangent).Normalized();
                for(int k=0;k<sides;k++)
                {
                    float a=Mathf.Tau*k/sides;
                    rings[i,k]=centers[i]+radii[i]*(side*Mathf.Cos(a)+up*Mathf.Sin(a));
                }
            }
            for(int i=0;i<rows-1;i++)
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;
                float shade=.06f*(k%3)+(braid?.16f*((i+k)%2):0);
                var tone=tint.Darkened(shade);
                Quad(rings[i,k],rings[i,j],rings[i+1,j],rings[i+1,k],tone);
            }
            for(int k=0;k<sides;k++)
            {
                int j=(k+1)%sides;
                Tri(centers[0],rings[0,j],rings[0,k],tint.Darkened(.21f));
                Tri(centers[^1],rings[rows-1,k],rings[rows-1,j],tint.Lightened(.12f));
            }
        }
        // Continuous bevelled kasagi/shimaki section; upward sweep at both
        // tips is actual geometry rather than five stacked flat planks.
        internal void CurvedBeam(float span,float y,float z,float depth,float h,float sweep,Color tone,int spans=18)
        {
            Vector2[] section=[new(-.5f,-.32f),new(-.33f,-.5f),new(.33f,-.5f),
                new(.5f,-.32f),new(.5f,.32f),new(.33f,.5f),new(-.33f,.5f),new(-.5f,.32f)];
            int sides=section.Length;
            var rows=new Vector3[spans+1,sides];
            Vector3 Center(float t)
            {
                float v=2*t-1;
                return new(v*span*.5f,y+sweep*Mathf.Pow(Mathf.Abs(v),2.45f),z);
            }
            for(int i=0;i<=spans;i++)
            {
                float t=i/(float)spans,v=Mathf.Abs(2*t-1);
                float lean=1-.16f*Mathf.Pow(v,3);
                var c=Center(t);
                for(int j=0;j<sides;j++)rows[i,j]=c+new Vector3(0,section[j].Y*h*lean,section[j].X*depth*lean);
            }
            for(int i=0;i<spans;i++)
            for(int j=0;j<sides;j++)
            {
                int k=(j+1)%sides;
                Color c=j is 4 or 5?tone.Lightened(.085f):j is 0 or 1 or 2?tone.Darkened(.18f):tone;
                Quad(rows[i,j],rows[i,k],rows[i+1,k],rows[i+1,j],c);
            }
            for(int j=0;j<sides;j++)
            {
                int k=(j+1)%sides;
                Tri(Center(0),rows[0,k],rows[0,j],tone.Darkened(.14f));
                Tri(Center(1),rows[spans,j],rows[spans,k],tone.Darkened(.14f));
            }
        }
        internal void Disc(Vector3 center,float radius,Color color,int steps=20)
        {
            for(int i=0;i<steps;i++)
            {
                float a=i*Mathf.Tau/steps,b=(i+1)*Mathf.Tau/steps;
                Vector3 P(float t)=>center+new Vector3(Mathf.Cos(t)*radius,Mathf.Sin(t)*radius,0);
                Tri(center,P(a),P(b),color);
            }
        }
        internal ArrayMesh Bake()=>s.Commit();
        public void Dispose()=>s.Dispose();
    }

    static readonly Color Red=new("b64c4c"),Lacquer=new("77303d"),Ink=new("152638"),
        Stone=new("334752"),Brass=new("be8c57"),Paper=new("e3ddc3"),Gold=new("ffce82");
    static BaseMaterial3D Painted(bool shadowed,bool light=false)
    {
        return new StandardMaterial3D{
            ShadingMode=shadowed?BaseMaterial3D.ShadingModeEnum.PerPixel:BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled,VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
            Roughness=.83f,EmissionEnabled=light,Emission=new Color("ffc383"),
            EmissionEnergyMultiplier=light?.30f:0
        };
    }
    static void Mount(Node3D owner,Mesh mesh,string name,Material material,bool shadow,float yaw)
    {
        // Separate directional instances share the real architecture
        // resource, so the renderer can cull whole invisible quadrants.
        owner.AddChild(new MeshInstance3D{Name=name,Mesh=mesh,MaterialOverride=material,
            Rotation=Vector3.Up*yaw,
            CastShadow=shadow?GeometryInstance3D.ShadowCastingSetting.On:GeometryInstance3D.ShadowCastingSetting.Off});
    }
    internal static void Build(Node3D owner)
    {
        using var arch=new Paint();using var glow=new Paint();
        Gate(arch,glow);
        for(int side=-1;side<=1;side+=2)
        for(int k=1;k<=6;k++)Lantern(arch,glow,new(side*k*4.8f,0,-31),k);
        var architecture=arch.Bake();var lamps=glow.Bake();
        var architectureMaterial=Painted(true);var glowMaterial=Painted(false,true);var horizonMaterial=Painted(false);
        // Exact old 240m plane and origin. Shader changes only its art;
        // the one original WorldArt floor body remains authoritative.
        var water=new ShaderMaterial{Shader=GD.Load<Shader>("res://shaders/mirror_lake_water.gdshader")};
        water.SetShaderParameter("range_ring_meters",4f);
        owner.AddChild(new MeshInstance3D{Name="MirrorLakeWater",Mesh=new PlaneMesh{Size=new(240,240)},
            MaterialOverride=water,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        for(int i=0;i<4;i++)
        {
            float yaw=i*Mathf.Pi*.5f;
            Mount(owner,architecture,"MirrorLakeCeremonialArchitecture_"+i,architectureMaterial,true,yaw);
            Mount(owner,lamps,"MirrorLakeLanternLight_"+i,glowMaterial,false,yaw);
            using var horizon=new Paint();
            // Four directions of deep ink shore. Each has asymmetry in
            // contour; all are beyond actual rehearsal reset/play radius.
            Ridge(horizon,-35,-79,26,12,18,4+i*11,new Color("3b4e67"));
            Ridge(horizon,34,-84,27,14.5f,17,8+i*7,new Color("35485f"));
            Ridge(horizon,-32,-59,19,9.8f,14,1+i*9,new Color("1a344a"));
            Ridge(horizon,33,-64,22,11.3f,15,3+i*5,new Color("203b51"));
            // Outer hovering, fractured spiritual islets on either flank.
            // Deliberately beyond all walkable terrain; no invisible wall.
            FloatingInk(horizon,new(-29,13.4f,-70),i+1,new("263c51"));
            FloatingInk(horizon,new(36,16.5f,-87),i+5,new("30455d"));
            Mount(owner,horizon.Bake(),"MirrorLakeInkHorizon_"+i,horizonMaterial,false,yaw);
        }
    }

    static void Gate(Paint a,Paint g)
    {
        const float z=-33;
        foreach(int side in new[]{-1,1})
        {
            // The enormous inward-leaning posts and layered plinths. Their
            // near faces stay outside the original fight/reset circle.
            var foot=new Vector3(side*7.15f,0,z);
            a.Tube([foot+Vector3.Down*.10f,foot+Vector3.Up*.20f,foot+Vector3.Up*.58f],
                [.95f,1.12f,.82f],8,Ink);
            a.Tube([new(side*7.15f,.52f,z),new(side*7.06f,2.05f,z)],
                [.75f,.66f],8,Ink);
            a.Tube([new(side*7.06f,1.8f,z),new(side*6.89f,4.7f,z),
                new(side*6.60f,8.3f,z),new(side*6.46f,11.0f,z)],
                [.65f,.60f,.54f,.49f],10,Red);
            foreach(float y in new[]{2.01f,2.22f,8.38f,8.52f,10.3f})
            {
                float x=side*Mathf.Lerp(7.08f,6.46f,(y-1.8f)/9.2f);
                a.Tube([new(x,y-.055f,z),new(x,y+.055f,z)],[.69f-.018f*y,.69f-.018f*y],8,Brass);
            }
            // Rear gate brace: a real tapered timber, not an extra facade
            // collision. Subtle gold collars carry shrine detailing.
            a.Tube([new(side*7.94f,.15f,z-1.9f),new(side*6.71f,5.1f,z-.72f)],
                [.42f,.35f],8,Lacquer);
            a.Tube([new(side*7.98f,.02f,z-1.96f),new(side*7.89f,.42f,z-1.86f)],
                [.58f,.51f],8,Ink);
            // Decorative long recessed board reads as carved ink shadow.
            float face=z+.60f;
            a.Quad(new(side*7.03f-.13f,2.65f,face),new(side*7.03f+.13f,2.65f,face),
                new(side*6.68f+.10f,7.68f,face-.07f),new(side*6.68f-.10f,7.68f,face-.07f),Lacquer);
        }
        a.CurvedBeam(24.0f,11.13f,z,2.35f,.83f,1.36f,Ink);
        a.CurvedBeam(22.6f,10.59f,z,1.58f,.63f,1.14f,Lacquer);
        a.CurvedBeam(21.8f,10.24f,z,1.38f,.22f,1.06f,Brass,14);
        a.CurvedBeam(18.1f,8.79f,z,.92f,.55f,.11f,Red,12);
        // Brass terminal bands and red/black bevel palette at large scale.
        foreach(int side in new[]{-1,1})
        {
            a.Box(new(side*9.0f,9.0f,z),new(.21f,.54f,1.03f),Brass);
            a.Box(new(side*10.47f,11.29f,z),new(.30f,.75f,1.50f),Brass);
        }
        // Original emblem, not a text or copied Bleach insignia.
        a.Box(new(0,9.65f,z),new(1.24f,1.37f,.50f),Ink);
        foreach(int face in new[]{-1,1})
        {
            var crest=new Vector3(0,9.65f,z+face*.285f);
            a.Disc(crest,.43f,Brass,18);
            a.Disc(crest+Vector3.Back*(face*.013f),.34f,Lacquer,18);
            for(int k=0;k<4;k++)
            {
                float angle=k*Mathf.Pi*.5f;
                var v=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                var p=new Vector3(-v.Y,v.X,0);
                var c=crest+Vector3.Back*(face*.025f);
                g.Tri(c+v*.31f,c+v*.11f+p*.062f,c+v*.11f-p*.062f,Paper);
            }
        }
        // A brass-straw cord with actual depth and interleaving ridges.
        const int segments=26;
        Vector3 Rope(float t)=>new((2*t-1)*6.42f,8.44f-1.06f*Mathf.Sin(Mathf.Pi*t),z+.68f);
        var points=Enumerable.Range(0,segments+1).Select(i=>Rope(i/(float)segments)).ToArray();
        var radius=Enumerable.Range(0,segments+1).Select(i=>.155f+.072f*Mathf.Sin(Mathf.Pi*i/segments)).ToArray();
        a.Tube(points,radius,7,new Color("bba071"),true);
        for(int k=1;k<=7;k++)
        {
            float t=k/8f;var p=Rope(t)+Vector3.Down*.12f+Vector3.Back*.13f;
            float side=k%2==0?-1:1;
            a.Tube([p,p+new Vector3(.06f*side,-.22f,.005f)],[.040f,.030f],5,Brass);
            // Paper is a folded, angular, visibly airy symbolic strip.
            // No literal inscription or copied religious object.
            var b=p+Vector3.Down*.22f;float w=.19f+(k%3)*.025f;
            var mid=b+new Vector3(side*.10f,-.44f,.10f);
            var tip=mid+new Vector3(-side*.12f,-.43f,.20f);
            g.Quad(b-Vector3.Right*w,b+Vector3.Right*w,mid+Vector3.Right*w,mid-Vector3.Right*w,Paper);
            g.Quad(mid-Vector3.Right*w,mid+Vector3.Right*w,tip+Vector3.Right*w*.64f,tip-Vector3.Right*w*.64f,Paper.Darkened(.13f));
        }
    }
    static void Lantern(Paint a,Paint g,Vector3 p,int index)
    {
        // Preserve exact old lantern positions; all decorative geometry
        // outside reset radius, no collision and no actual Light3D.
        a.Tube([p,p+Vector3.Up*.16f,p+Vector3.Up*.26f],[.42f,.48f,.34f],6,Stone);
        a.Tube([p+Vector3.Up*.24f,p+Vector3.Up*1.20f],[.16f,.14f],6,Ink);
        a.Tube([p+Vector3.Up*1.13f,p+Vector3.Up*1.34f],[.31f,.36f],6,Stone);
        var baseY=p+Vector3.Up*1.34f;
        for(int k=0;k<6;k++)
        {
            float t=k*Mathf.Tau/6,u=(k+1)*Mathf.Tau/6;
            Vector3 Edge(float x,float y,float r)=>baseY+new Vector3(Mathf.Cos(x)*r,y,Mathf.Sin(x)*r);
            var v=Edge(t,0,.31f);var w=Edge(u,0,.31f);
            // Two actual joined thin bars in crossed planes. At 31m
            // these keep the hexagonal silhouette without tiny box faces.
            var up=Vector3.Up*.52f;
            a.Quad(v-Vector3.Right*.034f,v+Vector3.Right*.034f,
                v+Vector3.Right*.034f+up,v-Vector3.Right*.034f+up,Ink);
            a.Quad(v-Vector3.Back*.034f,v+Vector3.Back*.034f,
                v+Vector3.Back*.034f+up,v-Vector3.Back*.034f+up,Ink);
            var q=v.Lerp(w,.14f);var r=v.Lerp(w,.86f);
            g.Quad(q+Vector3.Up*.09f,r+Vector3.Up*.09f,r+Vector3.Up*.43f,q+Vector3.Up*.43f,
                index%3==0?new Color("efb275"):Gold);
        }
        a.Tube([p+Vector3.Up*1.87f,p+Vector3.Up*1.96f,p+Vector3.Up*2.15f,p+Vector3.Up*2.25f],
            [.43f,.46f,.21f,.10f],6,Ink);
    }
    static void Ridge(Paint p,float x,float z,float span,float height,float depth,int seed,Color ink)
    {
        // Irregular joined ridgeline with two depth faces, not billboard
        // panels. Leave the center azimuth clear for the actual moon/gate.
        const int n=12;
        Vector3 P(int i,int lane)
        {
            float t=i/(float)n,v=2*t-1;
            float bell=Mathf.Pow(Mathf.Max(.03f,Mathf.Sin(Mathf.Pi*t)),.64f);
            float jag=.50f+.34f*((i*73+seed*17)%101)/100f+.16f*Mathf.Sin(i*2.6f+seed);
            float h=height*bell*jag;
            return lane switch{
                0=>new(x+v*span*.5f,-.7f,z+depth*.53f),
                1=>new(x+v*span*.52f,h*.27f,z+depth*(.26f+.08f*Mathf.Sin(i*.91f+seed))),
                2=>new(x+v*span*.50f,h,z+depth*.04f*Mathf.Sin(i*2.6f+seed)),
                3=>new(x+v*span*.51f,h*.35f,z-depth*.33f),
                _=>new(x+v*span*.5f,-.7f,z-depth*.50f)
            };
        }
        for(int i=0;i<n;i++)
        for(int lane=0;lane<4;lane++)
        {
            Color tint=lane switch{0=>ink.Darkened(.10f),1=>ink,2=>ink.Lightened(.08f),_=>ink.Darkened(.05f)};
            // A restrained shift on adjoining facets adds a painted depth
            // layer without turning the silhouette into noisy polygons.
            if((i+lane+seed)%5==0)tint=tint.Lightened(.06f);
            p.Quad(P(i,lane),P(i+1,lane),P(i+1,lane+1),P(i,lane+1),tint);
        }
        for(int lane=0;lane<3;lane++)
        {p.Tri(P(0,lane),P(0,lane+1),P(0,4),ink);p.Tri(P(n,lane),P(n,4),P(n,lane+1),ink);}
    }
    static void FloatingInk(Paint p,Vector3 center,int seed,Color tint)
    {
        // A suspended inkstone, broken at its narrow underside.
        // Impossibly remote, silhouette only: game-original spiritual art.
        const int n=9;
        Vector3 R(int i,float y,float size)
        {
            float a=i*Mathf.Tau/n;float r=(.76f+.24f*((i*13+seed*7)%11)/10f)*size;
            return center+new Vector3(Mathf.Cos(a)*r*1.4f,y,Mathf.Sin(a)*r*.83f);
        }
        for(int i=0;i<n;i++)
        {
            int j=(i+1)%n;
            p.Quad(R(i,-.1f,2.8f),R(j,-.1f,2.8f),R(j,.64f,2.15f),R(i,.64f,2.15f),tint);
            p.Tri(center+new Vector3(.34f,1.45f,.13f),R(i,.64f,2.15f),R(j,.64f,2.15f),tint.Lightened(.08f));
            p.Tri(center+new Vector3(-.52f,-3.05f,.25f),R(j,-.1f,2.8f),R(i,-.1f,2.8f),tint.Darkened(.18f));
        }
    }
}
