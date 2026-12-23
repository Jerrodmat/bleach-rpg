using Godot;

namespace Adventure;

/// <summary>Original timed presentation for 27 existing Fullbring school keys.
/// No damage, enemy state, collision, input, cooldown or save mutations.</summary>
internal static partial class FullbringSignatureEffects
{
    internal static readonly string[] Keys = ["Giant Cuff","Skull Glove","Flower Pins","Four Petals",
        "Cross Pendant","Empty Pendant","Folded Page","Storm Boots","Pocket Room","Arcade Pad",
        "Brass Watch","Lucky Charm","Worn Badge","Black Badge"
        ,"Loose Laces","Rubber Band","Coal Ring","Silver Beads","Scale Belt","Bottle Caps","Folding Fan","Marked Cards"
        ,"Storm Locket","Seed Earrings","Whale Brooch","Mantis Pin","Blood Vial"];
    internal static bool Has(string? key) => key is "Giant Cuff" or "Skull Glove" or "Flower Pins" or "Four Petals"
        or "Cross Pendant" or "Empty Pendant" or "Folded Page" or "Storm Boots" or "Pocket Room"
        or "Arcade Pad" or "Brass Watch" or "Lucky Charm" or "Worn Badge" or "Black Badge"
        or "Loose Laces" or "Rubber Band" or "Coal Ring" or "Silver Beads"
        or "Scale Belt" or "Bottle Caps" or "Folding Fan" or "Marked Cards"
        or "Storm Locket" or "Seed Earrings" or "Whale Brooch" or "Mantis Pin" or "Blood Vial";
    static readonly Color Ink=new("171420"), Paper=new("fff6e3"), Iron=new("424452"), Gold=new("e6a934"),
        Amber=new("ffd878"), Blood=new("982d3a"), Coral=new("ff6858"), Rose=new("ff9cbc"), Lime=new("65f3bc"),
        Ice=new("a5ebff"), Mud=new("ae7854");
    static readonly Shader Timed=new(){Code="""
        shader_type spatial;
        render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
        uniform float phase=0.0;
        uniform vec3 facing=vec3(0.0,0.0,1.0);
        varying float visibility;
        void vertex(){
            float t=clamp((phase-UV.x)/max(.035,UV.y-UV.x),0.0,1.0);
            visibility=smoothstep(0.0,.085,t)*(1.0-smoothstep(.56,1.0,t));
            VERTEX+=facing*UV2.x*(smoothstep(.18,.94,t)-1.0);
            VERTEX.y+=UV2.y*smoothstep(.36,1.0,t);
        }
        void fragment(){
            ALBEDO=COLOR.rgb;
            EMISSION=COLOR.rgb*.095;
            ALPHA=COLOR.a*visibility;
        }
        """};
    // x caster-right, y world-up, z aim direction, relative to caster. Real
    // target relative height preserved. One mesh and tween, no particle nodes.
    sealed class Art : IDisposable
    {
        readonly SurfaceTool tool=new(); readonly Vector3 right,view;
        public readonly Vector3 Forward;
        public Art(Vector3 delta,Vector3 forward,Vector3 cameraForward)
        {
            Forward=new(delta.X,0,delta.Z);
            if(Forward.LengthSquared()<.0001f)Forward=new(forward.X,0,forward.Z);
            if(Forward.LengthSquared()<.0001f)Forward=Vector3.Forward;
            Forward=Forward.Normalized();right=Forward.Cross(Vector3.Up).Normalized();
            view=cameraForward.LengthSquared()>.0001f?cameraForward.Normalized():Vector3.Back;
            tool.Begin(Mesh.PrimitiveType.Triangles);
        }
        public Vector3 P(float x,float y,float z)=>right*x+Vector3.Up*y+Forward*z;
        public Vector3 Ground(float a,float r,float z=0,float y=-1.02f)=>P(Mathf.Cos(a)*r,y,z+Mathf.Sin(a)*r);
        void V(Vector3 p,Color c,float born,float end,float drift,float lift)
        {tool.SetColor(c.SrgbToLinear());tool.SetUV(new(born,end));tool.SetUV2(new(drift,lift));tool.AddVertex(p);}
        public void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint,float born=0,float end=1,float drift=0,float lift=0)
        {V(a,tint,born,end,drift,lift);V(b,tint,born,end,drift,lift);V(c,tint,born,end,drift,lift);}
        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,float born=0,float end=1,float drift=0,float lift=0)
        {Tri(a,b,c,tint,born,end,drift,lift);Tri(a,c,d,tint,born,end,drift,lift);}
        public void Line(Vector3 a,Vector3 b,float wa,float wb,Color c,float born=0,float end=1,float drift=0,float lift=0,bool floor=false)
        {
            if(a.DistanceSquaredTo(b)<.0000001f)return;
            var side=(floor?Vector3.Up:view).Cross(b-a).Normalized();if(side.LengthSquared()<.001f)side=right;
            Quad(a-side*wa,a+side*wa,b+side*wb,b-side*wb,c,born,end,drift,lift);
        }
        public void Brush(Vector3 a,Vector3 b,float wa,float wb,Color tint,float born=0,float end=1,float drift=0,float lift=0,bool floor=false)
        {
            Line(a,b,wa*1.30f,wb*1.30f,Ink,born,end,drift,lift,floor);
            Vector3 n=(floor?Vector3.Up:view)*.014f;
            Line(a+n,b+n,wa,wb,tint,born,end,drift,lift,floor);
        }
        public void Diamond(float x,float y,float z,float w,float h,Color c,float born,float end=.97f,float drift=0,float lift=0)
        {
            var center=P(x,y,z);var top=P(x,y+h,z);var bottom=P(x,y-h,z);var r=P(x+w,y,z);var l=P(x-w,y,z);var n=view*.015f;
            Quad(l,top,r,bottom,Ink,born,end,drift,lift);
            Tri(l+n,top+n,center+n,c.Lightened(.34f),born,end,drift,lift);
            Tri(r+n,bottom+n,center+n,c,born,end,drift,lift);
        }
        public void Ring(float z,float y,float r,float width,Color c,float born,float end,bool floor=true,int count=40,float gap=0,float cx=0)
        {
            for(int n=0;n<count;n++)
            {
                float a=n*Mathf.Tau/count,b=(n+1-gap)*Mathf.Tau/count;
                Vector3 Pt(float p)=>floor?Ground(p,r,z,y):P(cx+Mathf.Cos(p)*r,y+Mathf.Sin(p)*r,z);
                Line(Pt(a),Pt(b),width,width,c,born,end,floor:floor);
            }
        }
        public void Box(float x,float y,float z,float w,float h,float d,Color c,float born,float end)
        {
            var q=new[]{P(x-w,y-h,z-d),P(x+w,y-h,z-d),P(x+w,y+h,z-d),P(x-w,y+h,z-d),
                P(x-w,y-h,z+d),P(x+w,y-h,z+d),P(x+w,y+h,z+d),P(x-w,y+h,z+d)};
            for(int i=0;i<4;i++){int j=(i+1)%4;Brush(q[i],q[j],.025f,.025f,c,born,end);
                Brush(q[i+4],q[j+4],.025f,.025f,c,born,end);Brush(q[i],q[i+4],.022f,.022f,c,born,end);}
            Quad(q[0],q[3],q[7],q[4],new Color(c,.085f),born,end);
            Quad(q[1],q[5],q[6],q[2],new Color(c,.085f),born,end);
        }
        public void Panel(float x,float y,float z,float w,float h,Color c,float born,float end)
        {
            var a=P(x-w,y-h,z);var b=P(x+w,y-h,z);var d=P(x-w,y+h,z);var e=P(x+w,y+h,z);
            Quad(a,b,e,d,new Color(c,.18f),born,end);
            Line(a,b,.022f,.022f,c,born,end);Line(b,e,.022f,.022f,c,born,end);
            Line(e,d,.022f,.022f,c,born,end);Line(d,a,.022f,.022f,c,born,end);
        }
        public ArrayMesh Bake()=>tool.Commit();
        public void Dispose()=>tool.Dispose();
    }

    internal static void Draw(Node3D parent,string name,Vector3 from,Vector3 to,Vector3 forward,
        Vector3 cameraForward,float radius,int id,bool empowered,float castRange=0)
    {
        if(!Has(name)||id is not (0 or 11 or 12))return;
        if(name=="Pocket Room" && id is 11 or 12 && from.DistanceSquaredTo(to)>.01f)
        {
            // Direct gallery callers can use the authored school range; live
            // casts pass the actual admitted art range in AbilityEffects.
            if(castRange<=0)
            {
                var doll=SchoolCatalog.Routes[4].Single(s=>s.Name==name);
                castRange=id==11?doll.Starter.Range:doll.Finale.Range;
            }
            DollhouseArt.Draw(parent,from,to,forward,castRange,id,empowered);return;
        }
        bool release=id==0,finale=id==12,radial=radius>0&&!release;
        Vector3 delta=to-from;
        bool contact=!release&&delta.LengthSquared()>.01f;
        float reach=contact?Mathf.Clamp(new Vector2(delta.X,delta.Z).Length(),.05f,24f):0f;
        float aimY=contact?Mathf.Clamp(delta.Y,-12f,12f):0f;
        float z=radial||release?0:reach,y=radial||release?0:aimY;
        float scale=release?1.12f:radial?Mathf.Clamp(radius*.35f,.85f,2.15f):finale?1.24f:1f;
        if(empowered)scale*=1.12f;
        using var a=new Art(delta,forward,cameraForward);
        var target=a.P(0,y,z);
        float T(int n)=>(n*71%101)/101f;
        void Trace(Color c,float w=.04f,float born=.15f) {if(contact&&!radial)a.Brush(a.P(0,0,0),target,w,.008f,c,born,.84f);}
        void Flecks(Color c,int count,float span,float born=.37f)
        {
            for(int i=0;i<count;i++){float p=i*2.399963f;var end=a.P(Mathf.Cos(p)*span*(.27f+.6f*T(i+1)),y+(T(i+4)-.25f)*span,z+Mathf.Sin(p)*span*.48f);
                a.Line(target,end,.025f+.022f*T(i+2),0,c,born+T(i)*.07f,.91f,0,.12f+T(i)*.30f);}
        }
        void Ring(Color c,float size=1f,float born=.33f) => a.Ring(z,-1.02f+y,radial?Mathf.Min(radius,3.2f*size):size,.028f,c,born,.91f,true,40,.24f);
        void Petal(float cx,float cy,float cz,float angle,float size,Color c,float born,float end)
        {
            var o=a.P(cx,cy,cz);var tip=a.P(cx+Mathf.Cos(angle)*size,cy+Mathf.Sin(angle)*size,cz);
            var p=a.P(cx+Mathf.Cos(angle)*size*.50f-Mathf.Sin(angle)*size*.21f,cy+Mathf.Sin(angle)*size*.50f+Mathf.Cos(angle)*size*.21f,cz);
            var q=a.P(cx+Mathf.Cos(angle)*size*.50f+Mathf.Sin(angle)*size*.21f,cy+Mathf.Sin(angle)*size*.50f-Mathf.Cos(angle)*size*.21f,cz);
            a.Tri(o,p,tip,c.Lightened(.18f),born,end);a.Tri(o,tip,q,c,born,end);
            a.Line(o.Lerp(tip,.46f),tip,.018f,0,Paper,born+.03f,end);
        }
        void Armor(float cx,float cy,float cz,float s,bool left)
        {
            var l=a.P(cx-s*.39f,cy-s*.58f,cz);var r=a.P(cx+s*.39f,cy-s*.58f,cz);
            var tr=a.P(cx+s*.52f,cy+s*.20f,cz+.17f);var k=a.P(cx,cy+s*.61f,cz+.21f);var tl=a.P(cx-s*.52f,cy+s*.20f,cz+.17f);var m=a.P(cx,cy-s*.06f,cz+.22f);
            a.Tri(l,r,m,Ink,.025f,.83f,.12f);a.Tri(r,tr,m,left?Iron:Blood,.025f,.83f,.12f);
            a.Tri(tr,k,m,Ink,.025f,.83f,.12f);a.Tri(k,tl,m,left?Paper:Coral,.025f,.83f,.12f);a.Tri(tl,l,m,Ink,.025f,.83f,.12f);
            a.Brush(l,tl,.055f,.055f,left?Paper:Coral,.025f,.91f);a.Brush(r,tr,.055f,.055f,left?Paper:Coral,.025f,.91f);
            for(int i=0;i<4;i++)a.Diamond(cx+(i-1.5f)*s*.23f,cy+s*.27f,cz+.23f,s*.103f,s*.20f,left?Paper:Coral,.025f+.055f*i,.85f,.12f);
        }
        void CrossSlash(float cx,float cy,float cz,float span,float tilt,float born,float end,Color c)
        {
            Vector3 P(float s,float h)=>a.P(cx+Mathf.Cos(tilt)*s-Mathf.Sin(tilt)*h,cy+Mathf.Sin(tilt)*s+Mathf.Cos(tilt)*h,cz);
            a.Brush(P(-span*.63f,0),P(span,0),span*.08f,0,c,born,end);
            a.Brush(P(-span*.31f,-span*.35f),P(-span*.31f,span*.35f),.075f,.028f,Paper,born,end);
            a.Diamond(cx,cy,cz,span*.15f,span*.15f,Amber,born+.04f,end);
        }
        switch(name)
        {
            case "Giant Cuff": case "Skull Glove":
            {
                bool left=name=="Skull Glove"||finale;
                Armor(release?(left?-.70f:.70f):0,y,z,scale,left);Trace(left?Paper:Coral,.055f);
                if(!release)
                {
                    for(int i=0;i<4;i++){float t=i*Mathf.Pi/2+Mathf.Pi*.25f;a.Brush(target,a.P(Mathf.Cos(t)*scale,y+Mathf.Sin(t)*scale,z),.09f,0,left?Paper:Coral,.28f,.74f);}
                    if(left){a.Ring(z,y,scale*.62f,.034f,Paper,.21f,.78f,false,24,.18f);a.Diamond(-.21f,y+.09f,z,.08f,.06f,Paper,.30f,.76f);a.Diamond(.21f,y+.09f,z,.08f,.06f,Paper,.30f,.76f);}
                    Flecks(left?Paper:Gold,finale?13:8,scale);Ring(left?Paper:Gold,scale*1.17f);
                }
                break;
            }
            case "Flower Pins": case "Four Petals":
            {
                bool counter=name=="Four Petals";
                if(finale&&!counter)
                {
                    for(int i=0;i<6;i++){float t=i*Mathf.Tau/6,x=Mathf.Cos(t)*scale*.85f,w=Mathf.Sin(t)*scale*.85f;
                        Petal(x,.04f,w,t,.65f,Amber,.07f+.045f*i,.98f);a.Diamond(x,.42f,w,.065f,.18f,Paper,.24f+.035f*i,.99f,0,.42f);}
                    a.Ring(0,-.99f,radial?Mathf.Min(radius,2.5f*scale):1.35f*scale,.033f,Amber,.13f,.91f,true,48,.21f);
                    if(contact&&!radial){Trace(Amber,.045f,.22f);Flecks(Amber,7,scale*.68f,.40f);}
                }
                else
                {
                    float near=release?.78f:counter&&finale?z:Mathf.Min(1.15f,Mathf.Max(.65f,reach*.32f)),cy=counter&&finale?y:0f,s=scale*.99f;
                    var p=a.P(-s,cy-.50f,near);var q=a.P(s,cy-.50f,near);var t=a.P(0,cy+s,near);
                    a.Tri(p,q,t,new Color(Amber,.15f),.03f,.79f);a.Brush(p,q,.035f,.035f,Gold,.03f,.91f);a.Brush(q,t,.035f,.035f,Gold,.08f,.91f);a.Brush(t,p,.035f,.035f,Gold,.13f,.91f);
                    for(int i=0;i<6;i++)Petal(0,cy+.15f,near-.03f,i*Mathf.Tau/6,s*.71f,i%2==0?Amber:Paper,.12f+i*.027f,.93f);
                    if(contact&&!radial){for(int i=0;i<(counter?4:2);i++){float offset=(i-(counter?1.5f:.5f))*.31f;a.Brush(a.P(offset,0,near),a.P(offset*.2f,y,z),.035f,.007f,Amber,.27f+i*.025f,.84f);}Flecks(Amber,counter?9:6,scale*.68f,.40f);}
                }
                break;
            }
            case "Cross Pendant": case "Empty Pendant":
                CrossSlash(0,release?0:y,z,1.28f*scale,-.87f,.045f,.88f,Coral);Trace(Blood,.08f);
                if(finale||name=="Empty Pendant")CrossSlash(0,y,z+.06f,scale*1.15f,.86f,.16f,.93f,Amber);
                if(!release){Flecks(Coral,finale?12:7,scale);Ring(Gold,1.04f*scale);}break;
            case "Folded Page":
                DrawBookOfTheEnd(a,release,finale,empowered,y,z,scale,contact);
                break;
            case "Storm Boots":
            {
                float s=scale,cy=release?-.72f:y-.57f;
                var toe=a.P(.49f*s,cy-.13f,z+.31f*s);var heel=a.P(-.47f*s,cy-.12f,z-.10f*s);
                var ankle=a.P(-.36f*s,cy+.57f*s,z-.18f*s);var vamp=a.P(.06f*s,cy+.22f*s,z+.13f*s);
                a.Quad(heel,toe,vamp,ankle,Ink,.02f,.77f,.18f);a.Brush(heel,toe,.052f,.050f,Gold,.08f,.87f);a.Brush(ankle,vamp,.039f,.029f,Mud,.08f,.83f);
                if(contact&&!radial)for(int i=0;i<3;i++)a.Brush(a.P((i-1)*.19f,-.58f,0),a.P((i-1)*.11f,cy,z),.065f,.017f,Mud,.055f+.037f*i,.77f);
                for(int i=0;i<(finale?18:8);i++){float t=i*2.399963f,q=.25f+T(i)*s;a.Diamond(Mathf.Cos(t)*q,y-.80f+T(i+2)*.29f,z+Mathf.Sin(t)*q,.055f+T(i+1)*.06f,.10f,Mud,.25f+T(i)*.14f,.97f,0,.33f+T(i+3)*.31f);}
                if(finale)Ring(Mud,1.46f*s,.27f);break;
            }
            case "Pocket Room":
            {
                float s=scale*(finale?1.25f:.82f),cy=y+.03f;
                a.Box(0,cy,z,s*.92f,s*.88f,s*.74f,Rose,.07f,finale?.50f:.78f);
                if(finale)a.Box(0,cy,z,s*.66f,s*.74f,s*.56f,Paper,.39f,.97f);
                var roof=a.P(0,cy+s*1.27f,z-s*.74f);
                a.Brush(a.P(-s*.92f,cy+s*.88f,z-s*.74f),roof,.035f,.035f,Rose,.14f,.92f);
                a.Brush(roof,a.P(s*.92f,cy+s*.88f,z-s*.74f),.035f,.035f,Rose,.18f,.92f);
                a.Diamond(0,cy+.13f,z-s*.74f,s*.16f,s*.20f,Gold,.19f,.94f);
                a.Line(a.P(0,cy+.03f,z-s*.74f),a.P(0,cy-.28f,z-s*.74f),.035f,.015f,Gold,.26f,.94f);Trace(Rose,.028f,.03f);break;
            }
            case "Arcade Pad":
            {
                float s=scale*(finale?1.18f:.83f);
                for(int row=0;row<=4;row++){float t=Mathf.Lerp(-s,s,row/4f);
                    a.Line(a.P(t,y-1.01f,z-s),a.P(t,y-1.01f,z+s),.014f,.014f,Lime,.08f+row*.032f,.91f,floor:true);
                    a.Line(a.P(-s,y-1.01f,z+t),a.P(s,y-1.01f,z+t),.014f,.014f,Lime,.08f+row*.032f,.91f,floor:true);}
                for(int i=0;i<(finale?8:5);i++)a.Panel((i%3-1)*s*.62f,y+(i/3)*s*.43f-.42f,z-.28f-(i%2)*.37f,s*.20f,s*.16f,i%3==0?Paper:Lime,.105f+i*.05f,.93f);
                if(contact&&!radial){var p=a.P(0,0,0);var q=a.P(-.36f,y*.35f,z*.43f);var r=a.P(-.36f,y*.71f,z*.8f);a.Line(p,q,.035f,.035f,Lime,.04f,.68f);a.Line(q,r,.035f,.035f,Lime,.16f,.76f);a.Line(r,target,.035f,.015f,Paper,.24f,.85f);}
                if(finale)a.Box(0,y,z,s,.89f*s,s*.64f,Lime,.30f,.98f);break;
            }
            case "Brass Watch":
            {
                float s=scale*.85f;a.Ring(z,y,s,.038f,Gold,.03f,.92f,false,48);a.Ring(z,y,s*.83f,.015f,Paper,.07f,.92f,false,48);
                for(int i=0;i<12;i++){float p=i*Mathf.Tau/12;a.Line(a.P(Mathf.Cos(p)*s*.80f,y+Mathf.Sin(p)*s*.80f,z),a.P(Mathf.Cos(p)*s*.96f,y+Mathf.Sin(p)*s*.96f,z),i%3==0?.035f:.017f,.015f,Amber,.05f,.92f);}
                for(int i=0;i<3;i++){float hand=Mathf.Pi*.5f-i*(finale?1.32f:.50f),b=.03f+.12f*i;a.Brush(target,a.P(Mathf.Cos(hand)*s*.63f,y+Mathf.Sin(hand)*s*.63f,z),.032f,.012f,Paper,b,Mathf.Min(.92f,b+.35f));}
                a.Diamond(0,y,z,.08f,.08f,Gold,.03f,.92f);if(finale)Ring(Gold,1.12f*scale,.29f);else Trace(Gold,.026f,.11f);break;
            }
            case "Lucky Charm":
            {
                int count=release||finale?3:1;
                for(int i=0;i<count;i++)
                {
                    float x=(i-(count-1)*.5f)*scale*.49f,cy=y+.13f,s=scale*.24f,born=.035f+i*.06f;
                    a.Ring(z,cy,s,.041f,finale?Amber:Gold,born,.90f,false,32,0,x);
                    a.Ring(z,cy,s*.68f,.022f,Iron,born,.86f,false,32,0,x);
                    if(finale||release){var p=a.P(x-s*.39f,cy+.25f*s,z+.026f);var q=a.P(x+s*.43f,cy+.25f*s,z+.026f);
                        a.Line(p,q,.025f,.025f,Paper,.18f+i*.05f,.88f);a.Line(q,a.P(x-s*.13f,cy-.43f*s,z+.026f),.025f,.016f,Paper,.21f+i*.05f,.88f);}
                    else a.Diamond(x,cy,z+.026f,s*.34f,s*.43f,Paper,.19f,.87f);
                }
                if(finale||release)a.Brush(a.P(-scale*.75f,y-.17f,z),a.P(scale*.75f,y-.17f,z),.085f,.085f,Gold,.09f,.91f);
                Trace(Amber,finale?.13f:.038f,.20f);
                if(!release&&contact){for(int i=0;i<4;i++){float t=i*Mathf.Tau/4+Mathf.Pi/4f;a.Brush(target,a.P(Mathf.Cos(t)*scale,y+Mathf.Sin(t)*scale,z),.06f,0,Paper,.32f,.85f);}Flecks(Gold,finale?12:6,scale*.65f,.38f);}
                break;
            }
            case "Worn Badge":
            {
                // Incomplete badge awakening: the object is still the focal point, with
                // one armored forearm and short, asymmetric energy-blade traces.
                Color edge=Ice;float s=scale*.94f;
                var p=a.P(-s*.38f,y+s*.45f,z);var q=a.P(s*.38f,y+s*.45f,z);var r=a.P(s*.36f,y-s*.20f,z);var t=a.P(0,y-s*.55f,z);var u=a.P(-s*.36f,y-s*.20f,z);
                a.Tri(p,q,t,Ink,.04f,.86f);a.Tri(p,t,u,Iron,.04f,.86f);a.Tri(q,r,t,Ink,.04f,.86f);
                Vector3[] rim=[p,q,r,t,u,p];for(int i=0;i<5;i++)a.Brush(rim[i],rim[i+1],.028f,.028f,edge,.04f,.86f);
                a.Diamond(0,y+.05f*s,z+.02f,s*.19f,s*.13f,Paper,.08f,.86f);
                for(int i=0;i<(finale?3:2);i++){float w=scale*(.60f+.19f*i);
                    var start=a.P(w,y-.33f*s,z-.12f);var mid=a.P(w*.62f,y+.08f*s,z+.13f);var tip=a.P(w*.20f,y+.88f*s,z+.30f);
                    a.Brush(start,mid,.07f,.13f,edge,.10f+i*.05f,.87f);a.Brush(mid,tip,.13f,0,edge,.16f+i*.05f,.95f);}
                // One-sided forearm guard; separate from Chad's broad knuckles.
                a.Quad(a.P(.53f*s,y-.47f*s,z+.18f),a.P(.83f*s,y-.35f*s,z+.20f),
                    a.P(.76f*s,y+.03f*s,z+.22f),a.P(.54f*s,y-.04f*s,z+.20f),Paper,.095f,.82f,.10f);
                Trace(edge,.065f,.16f);if(!release){Flecks(edge,finale?12:6,scale,.36f);Ring(edge,scale*1.08f);}break;
            }
            case "Black Badge":
            {
                // Completed Fullbring: narrow white/black chest shell, split shoulder
                // and leg plates, then a long tapered black/white blade. This is an
                // ephemeral armor/weapon impression, not an outfit or race mutation.
                float s=scale;float cz=z+.08f;
                Vector3 B(float x,float h,float d=0)=>a.P(x*s,y+h*s,cz+d*s);
                // Angular black undersuit silhouette, pale breastplate and central seam.
                a.Quad(B(-.48f,.48f),B(.48f,.48f),B(.28f,-.38f,.05f),B(-.28f,-.38f,.05f),Ink,.035f,.83f,.13f);
                a.Quad(B(-.42f,.36f,.08f),B(-.06f,.17f,.12f),B(-.08f,-.25f,.13f),B(-.27f,-.12f,.11f),Paper,.085f,.88f,.09f);
                a.Quad(B(.42f,.36f,.08f),B(.06f,.17f,.12f),B(.08f,-.25f,.13f),B(.27f,-.12f,.11f),Paper,.085f,.88f,.09f);
                a.Brush(B(0,.30f,.16f),B(0,-.36f,.16f),.024f,.016f,Iron,.11f,.91f);
                for(int side=-1;side<=1;side+=2)
                {
                    float f=side;
                    // Segmented pauldrons and tapering outer leg plates assemble in
                    // two separate beats. Both sides remain visually legible.
                    a.Tri(B(f*.31f,.52f,.08f),B(f*.74f,.42f,.04f),B(f*.55f,.08f,.13f),Paper,.055f,.85f,.11f);
                    a.Brush(B(f*.31f,.52f,.095f),B(f*.74f,.42f,.055f),.033f,.038f,Iron,.055f,.87f);
                    a.Quad(B(f*.29f,-.34f,.07f),B(f*.47f,-.54f,.07f),B(f*.34f,-.88f,.13f),B(f*.15f,-.63f,.13f),Paper,.15f,.89f,.05f);
                    a.Brush(B(f*.47f,-.54f,.10f),B(f*.34f,-.88f,.16f),.024f,.016f,Iron,.17f,.90f);
                }
                // Completed short-to-long sword silhouette, angled away from body.
                var hilt=B(.62f,-.14f,.22f);var shoulder=B(.99f,.24f,.25f);var tip=B(1.39f,1.02f,.32f);
                a.Brush(B(.47f,-.30f,.20f),hilt,.048f,.048f,Iron,.15f,.88f);
                a.Brush(hilt,shoulder,.064f,.115f,Paper,.17f,.87f);
                a.Brush(shoulder,tip,.115f,0,Paper,.19f,.92f);
                a.Brush(B(.46f,.01f,.23f),B(.87f,-.18f,.23f),.045f,.022f,Ink,.17f,.88f);
                if(!release)
                {
                    Trace(Paper,.075f,.17f);
                    if(finale)a.Brush(B(-1.15f,-.48f,.12f),B(1.13f,.74f,.22f),.14f,0,Paper,.32f,.82f);
                    Flecks(Paper,finale?14:7,scale,.37f);Ring(Paper,scale*1.08f);
                }
                break;
            }
            case "Storm Locket": case "Seed Earrings": case "Whale Brooch":
            case "Mantis Pin": case "Blood Vial":
                DrawFinalDolls(a,name,release,finale,radial,contact,reach,y,z,scale,radius);
                break;
            default:
                DrawSupplemental(a,name,release,finale,radial,contact,reach,y,z,scale,radius);
                break;
        }
        var material=new ShaderMaterial{Shader=Timed};material.SetShaderParameter("phase",0f);material.SetShaderParameter("facing",a.Forward);
        var fx=new MeshInstance3D{Name="FullbringSignature_"+name.Replace(" ",""),Position=from+Vector3.Up*1.10f,
            Mesh=a.Bake(),MaterialOverride=material,ExtraCullMargin=3,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        parent.AddChild(fx);
        var tween=fx.CreateTween().SetProcessMode(Tween.TweenProcessMode.Idle);
        tween.TweenMethod(Callable.From<float>(p=>material.SetShaderParameter("phase",p)),0f,1f,release?.84f:finale?.67f:.49f);
        tween.TweenCallback(Callable.From(fx.QueueFree));
    }
}
