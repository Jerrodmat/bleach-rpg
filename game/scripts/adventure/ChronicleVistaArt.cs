using Godot;

namespace Adventure;

internal static class MoonOssuaryArchArt
{
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("moon-ossuary-arches");
}

public partial class WorldArt
{
    // Original game landmarks alongside the nine optional chronicle sites.
    // The LAST quadrant is reserved before the old generator runs: all other
    // lots/dunes keep their deterministic random draws. The wide intersection
    // at the discovery coordinate and both roads are left untouched.
    bool ChronicleVista(int realm,Vector2I key,int sx,int sz)
    {
        if(sx!=1 || sz!=1)return false;
        string? id=(realm,key.X,key.Y) switch
        {
            (0,-3,-1)=>"RelaySpire", (0,3,-1)=>"SteelwaterGantry", (0,-1,3)=>"EchoShrine",
            (1,-3,0)=>"CrimsonBell", (1,3,0)=>"LanternBastion", (1,0,-3)=>"CloudPagoda",
            (2,-3,1)=>"Glasswood", (2,3,1)=>"BrokenIvoryGate", (2,0,3)=>"MoonOssuary",
            _=>null
        };
        if(id==null)return false;
        float offset=realm==2?38:35;
        Vector3 center=new(key.X*BlockSize+offset,0,key.Y*BlockSize+offset);
        Vector3 face=new Vector3(-1,0,-1).Normalized();
        Basis orientation=new(Vector3.Up.Cross(face),Vector3.Up,face);
        using var art=new VistaPainter(_solid,id,center,orientation);
        art.Box(new(0,.065f,0),new(31,.13f,29),realm switch
        {0=>"777a7f",1=>"b9aa94",_=>"b5bdcf"},true);
        switch(id)
        {
            case "RelaySpire": RelayVista(art);break;
            case "SteelwaterGantry": GantryVista(art);break;
            case "EchoShrine": ShrineVista(art);break;
            case "CrimsonBell": BellVista(art);break;
            case "LanternBastion": LanternVista(art);break;
            case "CloudPagoda": PagodaVista(art);break;
            case "Glasswood": GlasswoodVista(art);break;
            case "BrokenIvoryGate": IvoryVista(art);break;
            case "MoonOssuary": OssuaryVista(art);break;
        }
        art.Finish();
        if(id=="SteelwaterGantry"&&SteelwaterGalleryArt.Enabled)
            SteelwaterGallery(_solid,center,orientation);
        return true;
    }

    // Baked geometry: one shadow-casting mesh and one small luminous accent
    // mesh per site. All collision shapes are direct siblings of the owned
    // streamed StaticBody. No scene assets, images, shaders or paid resources.
    private sealed partial class VistaPainter:IDisposable
    {
        readonly StaticBody3D owner;
        readonly string id;
        readonly Vector3 center;
        readonly Basis orientation;
        readonly SurfaceTool opaque=new(), luminous=new();
        int solids,lit;
        internal VistaPainter(StaticBody3D owner,string id,Vector3 center,Basis orientation)
        {
            this.owner=owner;this.id=id;this.center=center;this.orientation=orientation;
            opaque.Begin(Mesh.PrimitiveType.Triangles);luminous.Begin(Mesh.PrimitiveType.Triangles);
        }

        void Tri(Vector3 a,Vector3 b,Vector3 c,Color color,bool glow=false)
        {
            var cross=(b-a).Cross(c-a);
            if(cross.LengthSquared()<.000001f)return;
            var s=glow?luminous:opaque;
            var n=cross.Normalized();
            s.SetNormal(n);s.SetColor(color);s.AddVertex(a);
            s.AddVertex(b);s.AddVertex(c);
            if(glow)lit++;
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,bool glow=false)
        {Tri(a,b,c,color,glow);Tri(a,c,d,color,glow);}

        void Shape(Shape3D shape,Vector3 local,Basis basis)
        {
            owner.AddChild(new CollisionShape3D
            {
                Name=$"Vista_{id}_Solid_{solids++}",Shape=shape,
                Transform=new(orientation*basis,center+orientation*local)
            });
        }
        internal void Box(Vector3 at,Vector3 size,string ink,bool solid=false,Basis? tilt=null,bool glow=false)
        {
            var basis=tilt??Basis.Identity;
            var c=new Color(ink);
            var half=size*.5f;
            Vector3 P(int x,int y,int z)=>at+basis*new Vector3(half.X*x,half.Y*y,half.Z*z);
            var a=P(-1,-1,-1);var b=P(1,-1,-1);var d=P(-1,1,-1);var e=P(1,1,-1);
            var f=P(-1,-1,1);var g=P(1,-1,1);var h=P(-1,1,1);var i=P(1,1,1);
            Quad(a,d,e,b,c.Darkened(.18f),glow);Quad(f,g,i,h,c,glow);
            Quad(a,f,h,d,c.Darkened(.10f),glow);Quad(b,e,i,g,c.Lightened(.05f),glow);
            Quad(d,h,i,e,c.Lightened(.10f),glow);Quad(a,b,g,f,c.Darkened(.22f),glow);
            if(solid)Shape(new BoxShape3D{Size=size},at,basis);
        }
        // A window is a luminous outward pane on an existing opaque wall.
        // Keep its exterior face/tint and avoid the five hidden box faces.
        internal void GlowPanel(Vector3 at,float width,float height,int face,string ink)
        {
            var x=Vector3.Right*width*.5f;var y=Vector3.Up*height*.5f;
            var color=new Color(ink);
            if(face>0)Quad(at-x-y,at+x-y,at+x+y,at-x+y,color,true);
            else Quad(at-x-y,at-x+y,at+x+y,at+x-y,color.Darkened(.18f),true);
        }
        internal void Bar(Vector3 a,Vector3 b,float width,string ink,bool solid=false,bool glow=false)
        {
            var v=b-a;float length=v.Length();
            if(length<.01f)return;
            var y=v/length;
            var x=y.Cross(Mathf.Abs(y.Z)>.95f?Vector3.Right:Vector3.Back).Normalized();
            var z=x.Cross(y).Normalized();
            Box((a+b)*.5f,new(width,length,width),ink,solid,new Basis(x,y,z),glow);
        }
        internal void Roof(Vector3 at,float w,float d,float rise,string ink,bool solid=true)
        {
            Vector3 Corner(int i,float scale,float height)=>at+new Vector3(
                (i==0||i==3?-1:1)*w*.5f*scale,height,
                (i<2?-1:1)*d*.5f*scale);
            var low=Enumerable.Range(0,4).Select(i=>Corner(i,1,0)).ToArray();
            var top=Enumerable.Range(0,4).Select(i=>Corner(i,.36f,rise)).ToArray();
            var c=new Color(ink);
            for(int i=0;i<4;i++)
            {
                int j=(i+1)%4;
                Quad(low[i],top[i],top[j],low[j],c.Lightened(.035f*i));
                Bar(low[i]+Vector3.Up*.08f,top[i]+Vector3.Up*.08f,.20f,"3b4057");
            }
            Quad(top[0],top[3],top[2],top[1],c.Lightened(.12f));
            Quad(low[0],low[1],low[2],low[3],c.Darkened(.25f));
            if(solid)Shape(new ConvexPolygonShape3D{Points=low.Concat(top).ToArray()},Vector3.Zero,Basis.Identity);
        }

        // Closed faceted taper. Convex hull uses the same real surface vertices,
        // not a misleading broad box on the traversable crystal silhouettes.
        internal void Taper(Vector3 a,Vector3 b,float radiusA,float radiusB,string ink,bool solid=false,int sides=6,bool draw=true)
        {
            var axis=(b-a).Normalized();
            var x=axis.Cross(Mathf.Abs(axis.Z)>.95f?Vector3.Right:Vector3.Back).Normalized();
            var z=x.Cross(axis).Normalized();
            Vector3 Pin(int i,float radius,Vector3 at)=>at+radius*(x*Mathf.Cos(Mathf.Tau*i/sides)+z*Mathf.Sin(Mathf.Tau*i/sides));
            var low=Enumerable.Range(0,sides).Select(i=>Pin(i,radiusA,a)).ToArray();
            var top=Enumerable.Range(0,sides).Select(i=>Pin(i,radiusB,b)).ToArray();
            var c=new Color(ink);
            if(draw)for(int i=0;i<sides;i++)
            {
                int j=(i+1)%sides;
                Quad(low[i],top[i],top[j],low[j],i%3==0?c.Darkened(.23f):i%3==1?c:c.Lightened(.26f));
                Tri(a,low[j],low[i],c.Darkened(.15f));Tri(b,top[i],top[j],c.Lightened(.14f));
            }
            if(solid)Shape(new ConvexPolygonShape3D{Points=low.Concat(top).ToArray()},Vector3.Zero,Basis.Identity);
        }
        // One connected, weather-worn rib surface through the actual old
        // articulated centerline. Original individual convex shapes are
        // still created separately by Taper with draw=false; no new hull.
        internal void OssuaryRib(Vector3[] centers,int steps,int arch,int side)
        {
            const int around=10;
            int spans=(centers.Length-1)*2;
            (float A,float B) Radii(int segment)=>segment==steps?
                (1.55f-.08f*steps,.06f):(1.78f-.10f*segment,1.60f-.10f*segment);
            Vector3 Axis(int row)
            {
                int i=row/2;
                if(row%2==1)return (centers[i+1]-centers[i]).Normalized();
                if(i==0)return (centers[1]-centers[0]).Normalized();
                if(i==centers.Length-1)return (centers[i]-centers[i-1]).Normalized();
                // Joint bisector bridges the actual old ring centers; the
                // broken upward tip retains its separate abrupt direction.
                return ((centers[i]-centers[i-1]).Normalized()+(centers[i+1]-centers[i]).Normalized()).Normalized();
            }
            Vector3 C(int row)=>row%2==0?centers[row/2]:(centers[row/2]+centers[row/2+1])*.5f;
            float Radius(int row)
            {
                int i=row/2;
                if(row%2==1){var r=Radii(i);return (r.A+r.B)*.5f;}
                if(i==0)return Radii(0).A;
                if(i==centers.Length-1)return Radii(i-1).B;
                return (Radii(i-1).B+Radii(i).A)*.5f;
            }
            Vector3 P(int row,int k)
            {
                var axis=Axis(row);
                var x=axis.Cross(Mathf.Abs(axis.Z)>.95f?Vector3.Right:Vector3.Back).Normalized();
                var z=x.Cross(axis).Normalized();
                int index=k%around;
                float a=Mathf.Tau*index/around;
                // Ten sample points retain the old broad pentagonal
                // footprint, with two recessed longitudinal marrow flutes
                // and subtle alternating wear. Never inflate the solid.
                float profile=index%2==0?.99f:.804f;
                if(index is 3 or 7)profile*=.84f+.04f*Mathf.Sin(row*.82f+arch+side);
                if(row%2==1&&row<spans-1)profile*=.965f+.025f*Mathf.Cos(row*.9f+arch);
                return C(row)+Radius(row)*profile*(x*Mathf.Cos(a)+z*Mathf.Sin(a));
            }
            Color Pigment(int row,int k)
            {
                var warm=new Color("e5dccd");var moon=new Color("a7b6cd");
                var marrow=new Color("696775");var sand=new Color("a29597");
                float age=Mathf.Clamp(row/5f,0,1);
                var tone=sand.Lerp(warm,age);
                tone=tone.Lerp(moon,k%2==0?.13f:.32f);
                if(k is 2 or 3 or 6 or 7)tone=tone.Lerp(marrow,.28f+.12f*Mathf.Sin(row*.76f+arch));
                if(row%4==0&&row<spans-2)tone=tone.Lerp(sand,.22f);
                if(row>=spans-2)tone=tone.Lerp(new Color("b4a9b1"),.47f);
                return tone;
            }
            for(int row=0;row<spans;row++)
            for(int k=0;k<around;k++)
                Quad(P(row,k),P(row+1,k),P(row+1,k+1),P(row,k+1),Pigment(row,k));
            for(int k=0;k<around;k++)
            {
                Tri(C(0),P(0,k+1),P(0,k),Pigment(0,k).Darkened(.18f));
                Tri(C(spans),P(spans,k),P(spans,k+1),Pigment(spans,k).Lightened(.10f));
            }
        }

        internal void Gem(Vector3 at,Vector3 size,string ink)
        {
            var c=new Color(ink);
            Vector3 P(int i)=>at+new Vector3(Mathf.Cos(Mathf.Tau*i/8)*size.X*.5f,0,Mathf.Sin(Mathf.Tau*i/8)*size.Z*.5f);
            for(int i=0;i<8;i++)
            {
                Tri(at+Vector3.Up*size.Y*.5f,P(i),P(i+1),c.Lightened(.06f*(i%3)));
                Tri(at-Vector3.Up*size.Y*.5f,P(i+1),P(i),c.Darkened(.12f+.04f*(i%2)));
            }
        }
        // Thin fractured reishi markings are visibly non-solid: no new
        // physics or interaction targets. Use the existing luminous batch.
        internal void SpiritArc(Vector3 center,Vector3 x,Vector3 y,float radius,float start,float sweep,
            int count,float width,string edge,string light)
        {
            x=x.Normalized();y=y.Normalized();var normal=x.Cross(y).Normalized();
            var dark=new Color(edge);var hot=new Color(light);
            Vector3 P(float t,float lane,float lift=0)
            {
                float angle=start+sweep*t;
                float taper=.21f+.79f*Mathf.Sin(Mathf.Pi*t);
                float r=radius+.16f*Mathf.Sin(t*19)+width*taper*lane;
                return center+(x*Mathf.Cos(angle)+y*Mathf.Sin(angle))*r+normal*lift;
            }
            for(int i=0;i<count;i++)
            {
                float t=i/(float)count,k=(i+1f)/count;
                Quad(P(t,-1),P(t,1),P(k,1),P(k,-1),dark,true);
                Quad(P(t,-.25f,.025f),P(t,.36f,.025f),P(k,.36f,.025f),P(k,-.25f,.025f),hot,true);
            }
        }
        internal void SpiritStroke(Vector3 a,Vector3 b,float width,string ink,Vector3 normal=default)
        {
            if(normal==default)normal=Vector3.Back;
            var side=(b-a).Cross(normal).Normalized()*width*.5f;
            if(side.LengthSquared()<.000001f)return;
            Quad(a-side,a+side,b+side,b-side,new Color(ink),true);
        }
        internal void SealSlip(Vector3 at,float w,float h,float turn,string paper)
        {
            var x=new Vector3(Mathf.Cos(turn),Mathf.Sin(turn),0);
            var y=new Vector3(-Mathf.Sin(turn),Mathf.Cos(turn),0);
            Vector3 P(float u,float v,float z=0)=>at+x*u*w+y*v*h+Vector3.Back*z;
            var pale=new Color(paper);
            // Torn paper, then original abstract seal strokes (not text).
            Quad(P(-.5f,.50f),P(.5f,.50f),P(.46f,-.27f),P(-.48f,-.27f),pale,true);
            Tri(P(-.48f,-.27f),P(-.23f,-.50f),P(.07f,-.27f),pale,true);
            Tri(P(.07f,-.27f),P(.32f,-.45f),P(.46f,-.27f),pale,true);
            SpiritStroke(P(-.28f,.24f,.022f),P(.27f,.21f,.022f),.10f*w,"25283d");
            SpiritStroke(P(.08f,.34f,.024f),P(-.10f,-.14f,.024f),.10f*w,"25283d");
            SpiritStroke(P(-.29f,-.02f,.026f),P(.24f,-.11f,.026f),.08f*w,"9f3f46");
        }
        internal void TornBanner(Vector3 top,float w,float h,int side)
        {
            // Fabric stays decorative and is visibly hung from the old
            // roof; it never creates an invisible wall or extends a route.
            const int rows=8;
            Vector3 P(float t,float u)
            {
                float sway=side*.42f*Mathf.Sin(t*5.1f)+.17f*Mathf.Sin(t*11);
                return top+new Vector3(sway+w*u*(1-.16f*t),-h*t,.43f*Mathf.Sin(t*7.4f)+.24f*t);
            }
            for(int i=0;i<rows;i++)
            {
                float s=i/(float)rows,t=(i+1f)/rows;
                Quad(P(s,-.5f),P(s,0),P(t,0),P(t,-.5f),new Color("742a42"));
                Quad(P(s,0),P(s,.5f),P(t,.5f),P(t,0),new Color("a53847"));
                foreach(float k in new[]{-.47f,.47f})
                    Quad(P(s,k-.022f)+Vector3.Back*.015f,P(s,k+.022f)+Vector3.Back*.015f,
                        P(t,k+.022f)+Vector3.Back*.015f,P(t,k-.022f)+Vector3.Back*.015f,new Color("d8a05f"));
            }
            Tri(P(1,-.5f),P(1,-.04f),P(1.11f,-.35f),new Color("742a42"));
            Tri(P(1,.06f),P(1,.5f),P(1.08f,.36f),new Color("a53847"));
            // Crest uses a monumental broken ring rather than an invented
            // textual division insignia. It is part of this local art.
            SpiritArc(top+new Vector3(side*.18f,-h*.36f,.57f),Vector3.Right,Vector3.Up,w*.30f,
                .30f,4.8f,10,.13f,"573a48","efc180");
        }
        internal void SpiritPetal(Vector3 at,float w,float length,float turn)
        {
            var x=new Vector3(Mathf.Cos(turn),Mathf.Sin(turn),0);
            var y=new Vector3(-Mathf.Sin(turn),Mathf.Cos(turn),0);
            var crest=at+Vector3.Back*.14f;
            Tri(at+y*length*.5f,at-x*w*.5f,crest,new Color("f5c3da"),true);
            Tri(at-x*w*.5f,at-y*length*.5f,crest,new Color("bc5d93"),true);
            Tri(at-y*length*.5f,at+x*w*.5f,crest,new Color("e78ebc"),true);
            Tri(at+x*w*.5f,at+y*length*.5f,crest,new Color("ffe6ed"),true);
        }
        internal void Finish()
        {
            MeshInstance3D Add(string name,ArrayMesh mesh,StandardMaterial3D paint)
            {
                var node=new MeshInstance3D
                {
                    Name=name,Mesh=mesh,Transform=new(orientation,center),MaterialOverride=paint
                };
                owner.AddChild(node);return node;
            }
            Add("ChronicleVista_"+id,opaque.Commit(),new StandardMaterial3D
            {Roughness=.88f,CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true});
            if(lit==0)return;
            var glow=Add("ChronicleVistaGlow_"+id,luminous.Commit(),new StandardMaterial3D
            {ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true});
            glow.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        }
        public void Dispose(){opaque.Dispose();luminous.Dispose();}
    }

    // KARAKURA: contemporary civic scars rendered against a warm human city.
    // The small foreground terraces let the exaggerated industrial skyline
    // climb out of the normal street grid without occupying the road.
    static void RelayVista(VistaPainter p)
    {
        p.Box(new(0,.48f,-4),new(16,.82f,15),"42434d",true);
        Vector3 Leg(int s,int t,int row)=>new(s*(6.8f-.58f*row),.89f+row*3.6f,-4+t*(6.1f-.54f*row));
        for(int s=-1;s<=1;s+=2)
        for(int t=-1;t<=1;t+=2)
        {
            p.Box(Leg(s,t,0),new(2.15f,1.12f,2.15f),"9c9ca6",true);
            for(int i=0;i<9;i++)
            {
                string ink=i%3==2?"f4ecdc":"be4237";
                p.Bar(Leg(s,t,i),Leg(s,t,i+1),.59f,ink,true);
                p.Bar(Leg(s,t,i),Leg(-s,t,i+1),.22f,ink);
                p.Bar(Leg(s,t,i),Leg(s,-t,i+1),.23f,ink);
                p.Bar(Leg(s,t,i),Leg(-s,t,i),.27f,"42454f");
            }
        }
        p.Box(new(0,34,-4),new(5.6f,1.8f,5.6f),"272c40",true);
        p.Box(new(0,35.04f,-4),new(6.1f,.18f,6.1f),"e1b26b");
        p.Bar(new(0,35,-4),new(0,42,-4),.55f,"e9e3da",true);
        p.Box(new(0,42.4f,-4),new(.84f,.8f,.84f),"ff6640",false,glow:true);
        // A damaged human radio relay caught in an enormous broken reishi
        // halo. Distinct cyan-white facets and torn talismans silhouette
        // the existing utilitarian tower; the blue fractures are not solid.
        var anomaly=new Vector3(0,23.4f,-3.5f);
        p.SpiritArc(anomaly,Vector3.Right,Vector3.Up,12.55f,-.35f,1.79f,12,.64f,"152238","99f5ff");
        p.SpiritArc(anomaly,Vector3.Right,Vector3.Up,12.55f,1.76f,1.78f,10,.55f,"1d2a42","49d4f6");
        p.SpiritArc(anomaly,Vector3.Right,Vector3.Up,12.55f,3.82f,1.27f,7,.73f,"16213b","e0f9ff");
        p.SpiritArc(anomaly+new Vector3(0,-1.9f,.3f),new Vector3(.88f,0,.47f),Vector3.Up,9.2f,.46f,3.45f,9,.28f,"2f4766","fdc4de");
        for(int i=0;i<5;i++)
        {
            float angle=-.60f+i*1.13f;
            p.SealSlip(anomaly+new Vector3(Mathf.Cos(angle)*11.1f,Mathf.Sin(angle)*11.1f,2.0f),.91f,2.31f,angle-.35f,"f2e7c9");
        }
        p.SpiritArc(new(0,.155f,7.1f),Vector3.Right,Vector3.Forward,4.35f,.18f,2.55f,10,.12f,"263a55","8de8f8");
        p.SpiritArc(new(0,.155f,7.1f),Vector3.Right,Vector3.Forward,4.35f,3.31f,2.45f,9,.10f,"263a55","8de8f8");
        for(int s=-1;s<=1;s+=2)
        {
            p.Box(new(s*4.9f,.40f,5.8f),new(4.2f,.65f,1.5f),"282f3d",true);
            p.Box(new(s*4.9f,1.02f,5.2f),new(4.2f,.38f,.23f),"ac6646");
            p.Box(new(s*10.6f,3.4f,4.1f),new(4.3f,6.65f,6.1f),"d2c2ab",true);
            p.Box(new(s*10.6f,6.75f,4.1f),new(4.8f,.32f,6.65f),"283749",true);
            p.Box(new(s*10.6f,4.95f,7.20f),new(3.2f,.26f,.08f),"ffcf87",glow:true);
        }
    }

    static void GantryVista(VistaPainter p)
    {
        p.Box(new(0,.50f,-5),new(26,.84f,16),"545765",true);
        for(int s=-1;s<=1;s+=2)
        {
            p.Box(new(s*10,8,-6),new(2.4f,16,7.2f),"6f737f",true);
            p.Box(new(s*10,15.9f,-6),new(3.2f,1,8.1f),"c69643",true);
            p.Bar(new(s*10,15.8f,-6),new(s*5.1f,31.4f,-6),1.18f,"cf9a3f",true);
            p.Bar(new(s*10,15.7f,-9),new(s*5.1f,31.4f,-9),.76f,"404958",true);
            for(int n=0;n<4;n++)
                p.Bar(new(s*(9.5f-n),17+3.45f*n,-9),new(s*(8.5f-n),20.4f+3.45f*n,-6),.32f,"323946");
        }
        p.Box(new(0,31.6f,-7.5f),new(14.9f,1.3f,5.5f),"c08d38",true);
        p.Bar(new(0,31,-7.5f),new(0,37,-7.5f),.47f,"c6c6cf",true);
        p.Box(new(0,37.4f,-7.5f),new(.75f,.78f,.75f),"ffa151",glow:true);
        for(int k=-1;k<=1;k++)
        {
            float x=k*5.7f;
            p.Taper(new(x,.84f,-6),new(x,8.7f,-6),2.35f,2.3f,"8396a8",true,10);
            p.Taper(new(x,8.7f,-6),new(x,10.9f,-6),2.3f,.75f,"b9c5ca",true,10);
            p.Bar(new(x,11,-6),new(x,12.9f,-6),.55f,"3b4c5b",true);
        }
        p.Box(new(0,13.1f,-6),new(14.6f,.7f,.7f),"568e9e",true);
        for(int n=-2;n<=2;n++)
        {
            p.Box(new(n*5.3f,.71f,7.1f),new(3.6f,1.12f,3.1f),n%2==0?"974944":"536975",true);
            p.Box(new(n*5.3f,1.36f,7.1f),new(3.7f,.18f,3.2f),"dcc1a4");
        }
    }

    static void SakuraVista(VistaPainter p,Vector3 root,float scale)
    {
        p.Bar(root,root+new Vector3(.6f,7,0)*scale,.85f*scale,"68494d",true);
        for(int k=0;k<6;k++)
        {
            float a=Mathf.Tau*k/6;
            var offset=new Vector3(Mathf.Cos(a)*3.3f,1.5f+1.1f*Mathf.Sin(k*2),Mathf.Sin(a)*3.3f)*scale;
            var crown=root+Vector3.Up*6.2f*scale+offset;
            p.Bar(root+Vector3.Up*4.3f*scale,crown,.45f*scale,"785159");
            p.Gem(crown,new Vector3(5.6f,3.4f,5.8f)*scale,k%2==0?"e69ebb":"b35f8c");
            p.Gem(crown+Vector3.Up*1.15f*scale,new Vector3(3.7f,2.3f,3.8f)*scale,"ffd4dc");
        }
    }

    static void ShrineVista(VistaPainter p)
    {
        p.Box(new(0,.39f,-6),new(21,.62f,14),"a69d98",true);
        for(int s=-1;s<=1;s+=2)
        {
            p.Bar(new(s*7.6f,.1f,1.7f),new(s*7.1f,19.8f,1.7f),1.6f,"cf4538",true);
            p.Box(new(s*7.5f,1.05f,1.7f),new(2.0f,1.9f,2.0f),"262d42",true);
            p.Bar(new(s*7.1f,19.7f,1.7f),new(s*11.2f,20.9f,1.7f),1.15f,"263345",true);
            p.Box(new(s*9.9f,4.1f,7.1f),new(1.34f,7.8f,1.34f),"9b9489",true);
            p.Box(new(s*9.9f,7.7f,7.1f),new(2.2f,1.55f,2.2f),"3c4252");
            p.Box(new(s*9.9f,7.7f,8.25f),new(1.48f,.79f,.09f),"ffc890",glow:true);
            SakuraVista(p,new(s*10.4f,.12f,-8),.92f);
        }
        p.Box(new(0,18.7f,1.7f),new(18.8f,.9f,1.3f),"db4d3c",true);
        p.Box(new(0,20,1.7f),new(19.0f,.64f,1.5f),"263345",true);
        p.Box(new(0,19.05f,2.48f),new(2.5f,2.8f,.35f),"c9a05d");
        // A second ceremonial red echo floats above the real outer gate,
        // broken at its corners so it reads as a spirit outline, not a new doorway.
        p.SpiritStroke(new(-10.9f,24.0f,1.4f),new(-4.2f,23.0f,1.4f),.52f,"7e284a");
        p.SpiritStroke(new(-3.6f,23.0f,1.4f),new(5.3f,23.0f,1.4f),.48f,"e66e92");
        p.SpiritStroke(new(5.9f,23.15f,1.4f),new(11.4f,24.2f,1.4f),.52f,"b83b59");
        p.SpiritStroke(new(-7.9f,22.9f,1.4f),new(-7.6f,16.9f,1.4f),.48f,"d64c66");
        p.SpiritStroke(new(7.9f,23.2f,1.4f),new(7.5f,16.9f,1.4f),.48f,"d64c66");
        p.SpiritStroke(new(-4.8f,21.55f,1.5f),new(4.9f,21.55f,1.5f),.18f,"ffd5c9");
        Vector3 Cord(int i)=>new(-7f+14f*i/10,16.9f+1.5f*Mathf.Pow((i-5)/5f,2),2.45f);
        for(int i=0;i<10;i++)p.Bar(Cord(i),Cord(i+1),.36f,"c99764");
        for(int i=1;i<10;i+=2)
            p.SealSlip(Cord(i)-Vector3.Up*.98f,.68f,1.75f,.14f*Mathf.Sin(i),"fff0d7");
        // The old small garden is now dwarfed by an enormous pink canopy
        // of asymmetric layered boughs over the negative space of the gate.
        for(int s=-1;s<=1;s+=2)
        {
            var crownRoot=new Vector3(s*10.4f,6.5f,-8);
            var high=new Vector3(s*9.8f,15.2f+(s>0?2.1f:0),-8.7f);
            p.Bar(crownRoot,high,.78f,"744853");
            for(int k=0;k<5;k++)
            {
                var tip=high+new Vector3(-s*(1.10f+1.52f*k),2.15f+3.9f*Mathf.Sin((k+1)*.61f),2.3f*Mathf.Cos(k*1.45f));
                p.Bar(crownRoot.Lerp(high,.62f+.07f*k),tip,.40f,"754857");
                p.Gem(tip,new(5.8f,3.7f,5.2f),k%2==0?"d887a9":"f4b5cc");
                p.Gem(tip+new Vector3(-s*.65f,1.3f,.39f),new(4.3f,2.7f,4.0f),"ffdae3");
                p.Gem(tip+new Vector3(s*.95f,-.55f,-.25f),new(3.1f,1.9f,3.7f),"a85480");
            }
        }
        for(int i=0;i<14;i++)
            p.SpiritPetal(new(-10.0f+i*1.43f,17.0f+5.0f*Mathf.Sin(i*.22f),2.8f+.36f*Mathf.Sin(i)),.38f+.16f*(i%3),.88f+.20f*(i%4),i*.43f);
        p.Box(new(0,5.3f,-8),new(12.3f,9.6f,7.8f),"cdb9a4",true);
        p.Box(new(0,9.9f,-8),new(13.6f,.42f,9.2f),"483b49");
        p.Roof(new(0,10.1f,-8),15.6f,11.4f,4.1f,"3c4658");
        p.Box(new(0,5.1f,-3.99f),new(3.6f,6.3f,.23f),"5b3b3d");
        p.Box(new(0,7.5f,-3.79f),new(3.1f,.20f,.08f),"f6d19a",glow:true);
    }

    // SOUL SOCIETY: high contrast white plaster, vermilion, ink roofs and
    // burnished gold. Monumental motifs feel ceremonial, not sci-fi.
    static void BellVista(VistaPainter p)
    {
        p.Box(new(0,.65f,-4),new(22,1.13f,18),"777984",true);
        p.Box(new(0,1.38f,-4),new(18,.38f,14),"d5c39d",true);
        for(int s=-1;s<=1;s+=2)
        for(int t=-1;t<=1;t+=2)
        {
            float x=s*6.3f,z=-4+t*5.0f;
            p.Bar(new(x,1.6f,z),new(x,24.0f,z),1.42f,"a63b31",true);
            p.Box(new(x,2.02f,z),new(2.0f,.85f,2.0f),"303243",true);
            p.Box(new(x,22.85f,z),new(2.5f,.69f,2.5f),"cba05a");
            p.Bar(new(x,22,z),new(x-s*2.8f,24,z-t*2.8f),.48f,"58333d");
        }
        p.Box(new(0,23.9f,-4),new(15.2f,.60f,12.5f),"9a493d",true);
        p.Roof(new(0,24.25f,-4),19.3f,16.6f,5f,"323d5c");
        p.Box(new(0,29.5f,-4),new(7.6f,5.0f,6.5f),"eee0c6",true);
        p.Roof(new(0,32.15f,-4),10.4f,9.8f,3.9f,"353653");
        p.Bar(new(0,36,-4),new(0,40,-4),.62f,"e9bc73",true);
        // The suspended bell is a huge flared bronze silhouette behind open posts.
        p.Taper(new(0,18.8f,-4),new(0,12.2f,-4),2.5f,4.05f,"ab8050",true,10);
        p.Taper(new(0,12.2f,-4),new(0,11.6f,-4),4.05f,4.35f,"d4aa67",true,10);
        p.Bar(new(0,22,-4),new(0,18.8f,-4),.46f,"6a4a3e",true);
        p.Bar(new(0,11.6f,-4),new(0,9.4f,-4),.53f,"59424d");
        // Giant torn ceremonial swathes and a broken warm seal halo make
        // the bell a supernatural place instead of a plain civic prop.
        for(int s=-1;s<=1;s+=2)
        {
            p.TornBanner(new(s*8.45f,23.8f,1.1f),3.35f,14.7f,s);
            p.SealSlip(new(s*8.4f,10.5f,2.0f),.79f,2.3f,s*.19f,"f2dcc4");
            p.SealSlip(new(s*4.1f,19.3f,2.9f),.88f,2.75f,-s*.25f,"fff0d7");
        }
        var seal=new Vector3(0,14.8f,1.8f);
        p.SpiritArc(seal,Vector3.Right,Vector3.Up,8.75f,.14f,1.96f,12,.46f,"652f43","ffce84");
        p.SpiritArc(seal,Vector3.Right,Vector3.Up,8.75f,2.46f,1.38f,9,.50f,"633744","fff0c2");
        p.SpiritArc(seal,Vector3.Right,Vector3.Up,8.75f,4.31f,1.75f,11,.48f,"602f44","e7a558");
        p.SpiritArc(new(0,.155f,7.0f),Vector3.Right,Vector3.Forward,4.0f,.16f,2.52f,7,.13f,"6f4450","e9c48b");
        p.SpiritArc(new(0,.155f,7.0f),Vector3.Right,Vector3.Forward,4.0f,3.28f,2.52f,7,.13f,"6f4450","e9c48b");
        for(int s=-1;s<=1;s+=2)
        {
            p.Box(new(s*8.9f,.98f,7.4f),new(3.2f,1.75f,2.6f),"9f9692",true);
            p.Box(new(s*8.9f,2.2f,7.4f),new(2.4f,.8f,2.2f),"433849");
            p.Box(new(s*8.9f,2.18f,8.52f),new(1.75f,.5f,.08f),"ffc37a",glow:true);
        }
    }

    static void LanternVista(VistaPainter p)
    {
        for(int s=-1;s<=1;s+=2)
        {
            p.Box(new(s*10.2f,8,-7),new(6.0f,15.8f,11.5f),"e9dfc9",true);
            p.Box(new(s*10.2f,12.8f,-7),new(6.5f,2.7f,12),"ad4430");
            p.Roof(new(s*10.2f,16,-7),9.0f,14.2f,4.1f,"303852");
            p.Bar(new(s*9.8f,0,4),new(s*9.8f,19.6f,4),1.18f,"994136",true);
            p.Box(new(s*9.8f,1.2f,4),new(2,2,2),"34374a",true);
            p.Box(new(s*9.8f,17.5f,5.1f),new(2.5f,4.4f,.42f),s<0?"643b66":"3b6972");
            p.Box(new(s*9.8f,17.5f,5.36f),new(.33f,3.8f,.08f),"efbe78",glow:true);
        }
        p.Box(new(0,19.4f,4),new(22.7f,1.2f,2.2f),"b63c32",true);
        p.Roof(new(0,20.1f,4),25.6f,5.6f,3.4f,"283653");
        for(int n=-4;n<=4;n++)
        {
            float x=n*2.0f,y=12.1f+n*n*.18f;
            p.Bar(new(x-1,y+.1f,3.5f),new(x+1,y+.1f,3.5f),.085f,"564044");
            p.Gem(new(x,y-.67f,3.5f),new(1.12f,1.88f,1.12f),n%2==0?"f8bd70":"bc473e");
            p.Box(new(x,y-.66f,4.09f),new(.66f,1.15f,.08f),"ffe4a6",glow:true);
        }
        for(int s=-1;s<=1;s+=2)SakuraVista(p,new(s*9.2f,.12f,-13.2f),.63f);
    }

    static void PagodaVista(VistaPainter p)
    {
        p.Box(new(0,.61f,-5),new(23,1.05f,18),"84818b",true);
        for(int floor=0;floor<5;floor++)
        {
            float y=1.2f+floor*7,w=14.4f-floor*1.7f,d=11.4f-floor*1.2f;
            p.Box(new(0,y+2.13f,-5),new(w,4.26f,d),"f1e4ce",true);
            p.Box(new(0,y+.35f,-5),new(w+.48f,.71f,d+.48f),"50434b");
            for(int s=-1;s<=1;s+=2)
            {
                p.Box(new(s*(w*.5f-.31f),y+2.15f,-5),new(.7f,4.3f,d+.46f),"9f3c35");
                p.Box(new(0,y+2.4f,-5+s*d*.5f),new(w*.58f,1.2f,.1f),"3a445a");
                for(int k=-1;k<=1;k++)
                    p.GlowPanel(new(k*w*.18f,y+2.38f,-5+s*(d*.5f+.12f)),w*.12f,1.03f,s,"efc38d");
            }
            p.Box(new(0,y+4.36f,-5),new(w+2,.37f,d+2),"845448");
            p.Roof(new(0,y+4.6f,-5),w+4,d+4,2.25f,"293550");
        }
        p.Bar(new(0,36.5f,-5),new(0,43.2f,-5),.55f,"d0a969",true);
        for(int n=0;n<5;n++)p.Taper(new(0,36.8f+n*1.13f,-5),new(0,37.25f+n*1.13f,-5),
            1.37f-n*.17f,.95f-n*.14f,"dca85d");
        for(int s=-1;s<=1;s+=2)
        {
            p.Box(new(s*4.2f,.48f,8.6f),new(3.9f,.84f,2.5f),"a29493",true);
            p.Gem(new(s*4.2f,2.1f,8.6f),new(2.4f,2.1f,2.4f),"c8b594");
        }
    }

    // HUECO MUNDO: giant negative-space desert relics in ivory / moonlit
    // blue, with darker cuts revealing how sand erased their earlier shapes.
    static void GlasswoodVista(VistaPainter p)
    {
        for(int i=0;i<3;i++)
        {
            float x=(i-1)*7.1f,z=-5+(i%2==0?-3:0),h=i==1?39:29+i*2;
            var basePoint=new Vector3(x,.15f,z);
            var shoulder=new Vector3(x+(i-1)*.7f,h*.60f,z-1);
            var tip=new Vector3(x+(i-1)*1.2f,h,z-2);
            p.Taper(basePoint,shoulder,3.55f,1.76f,"b4c9e6",true,7);
            p.Taper(shoulder,tip,1.76f,.045f,"e3edfa",true,7);
            for(int k=0;k<4;k++)
            {
                float side=k%2==0?-1:1;
                var branch=basePoint.Lerp(shoulder,.60f+.09f*k);
                var end=branch+new Vector3(side*(3.2f+.46f*k),5.4f+1.7f*k,(k%2==0?1:-1)*1.1f);
                p.Taper(branch,end,1.02f,.035f,"ccdcef",true,5);
                p.Bar(branch.Lerp(end,.45f),end,.17f,"8bebf8",glow:true);
            }
        }
        for(int n=0;n<13;n++)
        {
            float x=-12+n*2.0f,z=7+.8f*Mathf.Sin(n*2.4f);
            float h=1.6f+2.1f*Mathf.Abs(Mathf.Sin(n*1.8f));
            p.Taper(new(x,.08f,z),new(x+.36f,h,z-.52f),.79f,.035f,"8faacb",true,5);
        }
        p.Box(new(0,.23f,3.9f),new(10,.20f,4.2f),"596889",true);
        for(int n=-3;n<=3;n++)
            p.Box(new(n*1.3f,.36f,3.9f),new(.48f,.08f,3.6f),"91dfef",glow:true);
    }

    static void IvoryVista(VistaPainter p)
    {
        for(int s=-1;s<=1;s+=2)
        {
            float x=s*8.3f,h=s<0?35:27;
            p.Taper(new(x,.16f,-5),new(x,h*.77f,-5),4.15f,3.2f,"e6e5e4",true,6);
            p.Taper(new(x,h*.77f,-5),new(x+s*1.3f,h,-6),3.2f,.7f,"b6c0d3",true,6);
            p.Box(new(x,h*.58f,-.76f),new(1.12f,h*.38f,.24f),"27334f");
            p.Box(new(x,h*.58f,-.55f),new(.24f,h*.32f,.10f),"9edff4",glow:true);
            p.Box(new(x*.81f,3.6f,5),new(3.6f,6.9f,3.6f),"d6dce7",true,new Basis(Vector3.Back,s*.23f));
            p.Taper(new(x*1.36f,.1f,3.7f),new(x*1.36f,9.4f,2.1f),1.48f,.15f,"8b9bb8",true,5);
        }
        // Broken elevated bridge leaves an empty passage beneath it.
        p.Bar(new(-8.3f,26.5f,-5),new(-1.8f,24.8f,-5),4.1f,"d5dae3",true);
        p.Bar(new(8.3f,22.3f,-5),new(3.8f,19.6f,-5),3.7f,"a3b2cf",true);
        p.Taper(new(-1.6f,.1f,-8.5f),new(2.8f,3.8f,-7.7f),2.7f,.26f,"a5b3d0",true,6);
        for(int n=-4;n<=4;n++)
            p.Box(new(n*2.2f,.20f,8.4f),new(1.73f,.14f,1.73f),n%2==0?"78849c":"b9c7d9");
    }

    static void OssuaryVista(VistaPainter p)
    {
        bool sculpt=MoonOssuaryArchArt.Enabled;
        for(int i=0;i<5;i++)
        {
            float z=-11.5f+i*4.3f, h=28.5f-i*2.2f, span=9.8f-i*.48f;
            for(int s=-1;s<=1;s+=2)
            {
                int steps=(i%2==0&&s==1)?5:8;
                Vector3 Point(int k)
                {
                    float a=(Mathf.Pi*.50f)*k/8;
                    return new(s*(span*Mathf.Cos(a)+.31f*Mathf.Sin(k)),.3f+h*Mathf.Sin(a),z+.58f*Mathf.Sin(a));
                }
                for(int k=0;k<steps;k++)
                {
                    var a=Point(k);var b=Point(k+1);
                    p.Taper(a,b,1.78f-.10f*k,1.60f-.10f*k,k%3==0?"9d9eaf":"e4d9c9",true,5,!sculpt);
                }
                var tip=Point(steps)+Vector3.Up*1.58f;
                p.Taper(Point(steps),tip,1.55f-.08f*steps,.06f,"c2b2b3",true,5,!sculpt);
                if(sculpt)p.OssuaryRib(Enumerable.Range(0,steps+1).Select(Point).Append(tip).ToArray(),steps,i,s);
            }
        }
        // Low fragmented jaw stones frame the foreground, never substitute
        // for the real road or a new battle collision volume.
        for(int s=-1;s<=1;s+=2)
        for(int j=0;j<5;j++)
        {
            var a=new Vector3(s*(7.5f+j*.85f),.1f,8.7f+j*.40f);
            p.Taper(a,a+new Vector3(-s*.41f,3.4f-j*.41f,-.50f),.84f,.04f,"d9cabf",true,5);
            p.Box(a+new Vector3(0,.12f,-.41f),new(.92f,.19f,.26f),"e6a07b",glow:true);
        }
    }
}
