using Godot;

namespace Adventure;

/// <summary>Final AQ presentation cohort: all remaining roster identities.
/// Some school names/attacks are game-original adaptations; never add canon
/// power claims, new statuses, collision, copying or attack behavior here.</summary>
internal static class AQFinalSignatures
{
    internal static readonly string[] ArrancarKeys=
        ["Brass Bull","Split Jaw","Spike Tail","Iron Tumble","Split Teeth","Cannon Arm",
        "Leaping Whale","Cricket Wings","Poison Legs","Beast Tusks"];
    internal static readonly string[] QuincyKeys=
        ["Unsaid Word","Clockwork Eye","Wind Pistol","Stolen Face","Stolen Memory"];
    internal static bool Has(int form,string? key)=>form switch
    {
        5=>key is "Brass Bull" or "Split Jaw" or "Spike Tail" or "Iron Tumble" or
            "Split Teeth" or "Cannon Arm" or "Leaping Whale" or "Cricket Wings" or "Poison Legs" or "Beast Tusks",
        2=>key is "Unsaid Word" or "Clockwork Eye" or "Wind Pistol" or "Stolen Face" or "Stolen Memory",
        _=>false
    };
    static readonly Color Ink=AQInk.Ink,White=AQInk.White;
    static readonly Color Bone=new("f1dfc0"),Ivory=new("fff2d7"),Gold=new("dfb26c"),Bronze=new("956648"),Rust=new("553432");
    static readonly Color Ice=new("a9e1fc"),Cyan=new("40c5dd"),Deep=new("284a7c"),Steel=new("7085a0");
    static readonly Color Violet=new("9e82d3"),Plum=new("4a365e"),Red=new("d55660");
    static readonly Color Jade=new("459e86"),Leaf=new("9cda9a"),Pine=new("254d43");

    // Tapered bent horn with three distinct facets. Not a projectile or collider.
    static void Horn(AQInk.Drawing a,Vector3 start,Vector3 mid,Vector3 tip,float width,float born,Color hue,Color bright)
    {
        a.Brush(start,mid,width,width*.64f,Rust,hue,born,.64f);
        a.Brush(mid,tip,width*.64f,0,Ink,bright,born+.025f,.70f);
        a.Ribbon(start+a.P(0,.038f,0),mid+a.P(0,.039f,0),
            width*.23f,width*.15f,bright,born,.58f);
    }

    static void CutJaw(AQInk.Drawing a,Vector3 hinge,Vector3 point,float bend,float width,float born)
    {
        // Hollow scissor silhouette: pointed metal jaws, not crab pincers.
        var middle=hinge.Lerp(point,.52f)+a.P(bend,.08f,0);
        var bevel=middle+a.P(bend*.67f,-.15f,0);
        a.Quad(hinge,middle,point,bevel,Rust,born,.64f);
        a.Tri(middle,bevel,point,Bone,born,.65f);
        a.Brush(hinge,middle,width,width*.74f,Ink,Gold,born,.67f);
        a.Brush(middle,point,width*.74f,0,Ink,White,born,.70f);
    }

    static void ToothBurst(AQInk.Drawing a,Vector3 c,float s,float angle,float born)
    {
        var left=a.RingPoint(c,s,angle-.34f);
        var right=a.RingPoint(c,s,angle+.34f);
        var hollow=a.RingPoint(c,s*.34f,angle);
        var cusp=a.RingPoint(c,s*.89f,angle);
        a.Tri(left,right,hollow,Plum,born,.78f);
        a.Tri(left,cusp,hollow,Bone,born,.65f);
        a.Tri(right,hollow,cusp,Gold,born,.65f);
        a.Ribbon(left,right,.024f,.024f,White,born,.70f);
    }

    static void Prism(AQInk.Drawing a,Vector3 c,float w,float h,float tilt,float born,Color hue)
    {
        // Unequal glass faces: oblique carried-memory shard rather than an eye.
        var p=c+a.P(-w,-h,0);var q=c+a.P(w,-h*.64f,tilt);
        var t=c+a.P(w*.55f,h,0);var u=c+a.P(-w*.65f,h*.72f,-tilt);
        a.Tri(p,q,t,AQInk.Alpha(hue,.66f),born,.77f);
        a.Tri(p,t,u,AQInk.Alpha(Deep,.75f),born,.76f);
        a.Ribbon(p,q,.020f,.020f,White,born,.65f);
        a.Ribbon(q,t,.020f,.020f,hue,born,.69f);
        a.Ribbon(t,u,.020f,.020f,White,born,.68f);
        a.Ribbon(u,p,.020f,.020f,hue,born,.71f);
        a.Ribbon(p,t,.015f,.012f,Ice,born+.04f,.73f);
    }

    static void ProfileContour(AQInk.Drawing a,Vector3 c,float s,int side,float born)
    {
        // Split reflection profiles, cropped and open; not a cloned character.
        Vector3 P(float x,float y)=>c+a.P(side*x*s,y*s,0);
        Vector3[] path=[P(-.34f,.57f),P(.05f,.55f),P(.24f,.36f),P(.27f,.09f),
            P(.39f,-.06f),P(.22f,-.13f),P(.20f,-.37f),P(-.12f,-.48f),P(-.30f,-.24f)];
        for(int i=1;i<path.Length;i++)
            a.Brush(path[i-1],path[i],.031f*s,.031f*s,Deep,i%2==0?Ice:White,born,.75f);
        a.Brush(P(.06f,.17f),P(.22f,.17f),.025f*s,.016f*s,Deep,Cyan,born+.05f,.70f);
    }

    internal static void Draw(Node3D parent,int form,string name,Vector3 from,Vector3 to,
        Vector3 forward,Vector3 cameraForward,float radius,int id,bool peak)
    {
        if(id is not (0 or 11 or 12)||!Has(form,name))return;
        bool release=id==0,finale=id==12,radial=radius>0&&!release;
        var span=to-from;
        var direction=release||span.LengthSquared()<.001f?forward:span;
        float length=release?0:Mathf.Clamp(span.Length(),.45f,20f);
        float reach=radial?Mathf.Clamp(radius,1f,6.5f):length;
        using var a=new AQInk.Drawing(direction,cameraForward);
        var hit=a.Along(length);
        var c=release||radial?Vector3.Zero:hit;
        float duration=release?.86f:finale?.85f:.61f;

        switch(name)
        {
            case "Brass Bull":
            {
                // Del Toro: wide lateral horns atop a blunt wedge of a brow;
                // contrasting with Mamut's upward tusks and Verruga's snout.
                float s=release?1.27f:finale?1.26f:.74f;
                Vector3 P(float x,float y)=>c+a.P(x*s,y*s,0);
                a.Quad(P(-.52f,.34f),P(.52f,.34f),P(.29f,-.37f),P(-.29f,-.37f),
                    AQInk.Alpha(Bronze,.82f),-.04f,.64f);
                a.Tri(P(-.52f,.34f),P(0,.60f),P(.52f,.34f),Gold,-.04f,.63f);
                a.Quad(P(-.25f,-.36f),P(.25f,-.36f),P(.36f,-.15f),P(-.36f,-.15f),Rust,.01f,.69f);
                for(int k=-1;k<=1;k+=2)
                {
                    Horn(a,P(k*.29f,.37f),P(k*.85f,.48f),P(k*1.14f,.80f),.19f*s,-.04f,Gold,Ivory);
                    a.Tri(P(k*.44f,.15f),P(k*.11f,.10f),P(k*.28f,-.05f),White,.025f,.64f);
                    if(finale)a.Brush(a.P(k*.31f,.09f,0),P(k*.74f,.42f),.060f,0,Rust,Gold,-.04f,.60f);
                }
                if(finale)a.Burst(hit,1.39f,Gold,9,.05f,.74f);
                break;
            }
            case "Split Jaw":
            {
                // Tijereta: crossed thin shearing blades around open hinges,
                // not the thick Pinza Aguda crustacean claw.
                int n=release||finale?4:2;
                for(int i=0;i<n;i++)
                {
                    float k=i%2==0?1:-1;float row=i/2*.18f;
                    var hinge=release?a.P(k*(.36f+row),-.27f,0):
                        a.P(k*(.58f+row),-.18f,0);
                    var tip=release?a.P(-k*(.76f+row),.87f-row*.36f,-.15f):
                        hit+a.P(-k*(.37f+row),.25f-row*.76f,0);
                    CutJaw(a,hinge,tip,k*.27f,finale?.068f:.048f,-.04f+i*.016f);
                    a.Ring(hinge,.115f,.028f,Gold,.015f,.56f,count:10);
                }
                break;
            }
            case "Spike Tail":
            {
                // Erizo: segmented spine-tail contour and a three-pronged
                // finale extension. No actual penetrating spikes spawned.
                int n=release?14:finale?18:12;
                float r=release?1.36f:finale?.86f:.48f;
                Vector3 At(float u)=>release?a.FloorPoint(a.P(0,-.42f+u*.85f,0),r*u,u*3.6f):
                    a.P(Mathf.Sin(u*Mathf.Pi)*r,.24f*Mathf.Sin(u*Mathf.Tau),length*u);
                var last=At(0);
                for(int i=1;i<=n;i++)
                {
                    float u=i/(float)n;
                    var next=At(u);float w=.11f*(1-.55f*u);
                    a.Brush(last,next,w,w*.91f,Rust,Bone,-.04f+.08f*u,.66f);
                    if(i%2==0)
                    {
                        var tip=next+a.P((i%4==0?-.29f:.29f)*(1-u*.5f),.33f*(1-u*.4f),.01f);
                        a.Brush(next,tip,.055f,0,Ink,Ivory,-.02f+.08f*u,.72f);
                    }
                    last=next;
                }
                if(finale)
                    for(int k=-1;k<=1;k++)
                        a.Brush(hit+a.P(k*.12f,0,-.33f),hit+a.P(k*.35f,.21f,.13f),.063f,0,Rust,White,.04f,.76f);
                break;
            }
            case "Iron Tumble":
            {
                // Jabali: staggered armored rolling bands of bone facets;
                // not the separate boar-shaped Verruga punch imprint.
                int bands=release?3:finale?3:2;
                float size=release?1.05f:radial?Mathf.Min(reach*.50f,1.6f):1.32f;
                for(int i=0;i<bands;i++)
                {
                    float r=size*(.65f+.20f*i);
                    var center=c+a.P(0,.07f*i,.14f*i);
                    for(int j=0;j<16;j++)
                    {
                        float angle=(j+.5f*i)*Mathf.Tau/16;
                        var p=a.RingPoint(center,r,angle);var q=a.RingPoint(center,r,angle+.34f);
                        var inner=center+(p-center)*.79f;var inner2=center+(q-center)*.79f;
                        a.Quad(p,q,inner2,inner,i%2==0?Bronze:Rust,-.04f+i*.023f,.64f);
                        a.Ribbon(p,q,.025f,.025f,Bone,-.04f+i*.023f,.71f);
                        if(j%4==0)
                            a.Tri(p,q,a.RingPoint(center,r*1.16f,angle+.17f),Ivory,.025f,.71f);
                    }
                }
                if(radial)
                    for(int i=0;i<8;i++)
                    {
                        float angle=i*Mathf.Tau/8;
                        a.Brush(a.FloorPoint(a.P(0,-.86f,0),reach*.54f,angle),
                            a.FloorPoint(a.P(0,-.86f,0),reach*.86f,angle+.05f),
                            .038f,0,Rust,Gold,.06f,.73f);
                    }
                break;
            }
            case "Split Teeth":
            {
                // Dientes: separated repeated jagged bite glyphs; unlike
                // Glass Hunger's mask absorption or Gorge's single large mouth.
                int n=release||finale?7:3;
                for(int i=0;i<n;i++)
                {
                    float angle=i*Mathf.Tau/n;
                    var center=radial?a.FloorPoint(a.P(0,-.13f,0),reach*.70f,angle):
                        a.RingPoint(c,release?.95f:finale?1.13f:.49f,angle);
                    ToothBurst(a,center,finale?.54f:.39f,angle,-.04f+i*.018f);
                    ToothBurst(a,center,finale?.47f:.31f,angle+Mathf.Pi,.02f+i*.014f);
                    if(finale)a.Brush(center,c,.026f,0,Plum,Violet,.07f+i*.013f,.79f);
                }
                if(!release&&!radial)a.Brush(Vector3.Zero,c,.052f,.016f,Plum,Gold);
                break;
            }
            case "Cannon Arm":
            {
                // Existing Gerifalte display title / Patros descriptor differs
                // in this game. Treat this elbow-cannon style as original
                // reishi geometry; no claim about a canonical release weapon.
                int n=release?5:finale?7:3;
                for(int i=0;i<n;i++)
                {
                    float angle=i*Mathf.Tau/n;
                    var inlet=a.RingPoint(Vector3.Zero,release?.46f:.33f,angle);
                    var rim=a.RingPoint(Vector3.Zero,release?1.05f:finale?.61f:.47f,angle);
                    var end=release?rim+a.P(0,.22f,-.29f):hit+a.P(.10f*Mathf.Cos(angle),.10f*Mathf.Sin(angle),0);
                    var throat=inlet.Lerp(end,.22f);
                    a.Tri(inlet,rim,throat,Steel,-.04f+i*.012f,.55f);
                    a.Brush(rim,throat,.072f,.035f,Deep,Ice,-.04f+i*.012f,.57f);
                    a.Brush(throat,end,.048f,0,Ink,White,.015f+i*.012f,.67f);
                }
                if(!release)
                {
                    float w=finale?.46f:.22f;
                    var middle=a.Along(length*.43f);
                    a.Quad(Vector3.Zero,middle+a.P(-w,0,0),hit,middle+a.P(w,0,0),Cyan,-.04f,.47f);
                    a.Ribbon(Vector3.Zero,hit,.065f,.014f,White,-.04f,.43f);
                    a.Burst(hit,finale?1.64f:.83f,Cyan,finale?11:6,.035f,.74f);
                }
                break;
            }
            case "Leaping Whale":
            {
                // Calderon: paired broad flukes and upward breach columns,
                // never a summoned creature or a Flood Shark crest.
                float s=release?1.27f:finale?1.46f:.78f;
                Vector3 P(float x,float y,float z=0)=>c+a.P(x*s,y*s,z*s);
                for(int k=-1;k<=1;k+=2)
                {
                    var root=P(k*.08f,-.49f);
                    var inner=P(k*.29f,.16f);
                    var shoulder=P(k*.67f,.37f);
                    var tip=P(k*1.16f,.59f);
                    var edge=P(k*.81f,-.15f,.14f);
                    a.Quad(root,inner,shoulder,edge,Deep,-.04f,.65f);
                    a.Tri(shoulder,tip,edge,Cyan,-.04f,.64f);
                    a.Tri(inner,shoulder,edge,Steel,-.04f,.64f);
                    a.Brush(root,inner,.035f,.059f,Deep,Ice,.03f,.71f);
                    a.Brush(shoulder,tip,.035f,0,Deep,White,.03f,.72f);
                }
                if(!release)
                    for(int i=0;i<(finale?7:3);i++)
                    {
                        float x=(i-(finale?3:1))*.22f*s;
                        var heel=P(x,-.73f);
                        var rise=P(x*.8f,.16f+.12f*AQInk.Seed(i+8));
                        var tip=P(x*1.24f,.91f+.17f*AQInk.Seed(i+7));
                        Horn(a,heel,rise,tip,.051f,.025f+i*.014f,Ice,White);
                    }
                break;
            }
            case "Cricket Wings":
            {
                // Grillar Grillo: thin veined resonant wing facets; the
                // finisher draws an oscillating, visibly segmented sound spear.
                int n=release?5:finale?4:3;
                for(int k=-1;k<=1;k+=2)
                    for(int i=0;i<n;i++)
                    {
                        float u=i/(float)(n-1);
                        var root=c+a.P(k*.12f,-.11f+.12f*i,0);
                        var elbow=c+a.P(k*(.64f+.14f*u),.34f-.20f*u,0);
                        var tip=c+a.P(k*(1.00f+.26f*u),.72f-.84f*u,.05f);
                        a.Tri(root,elbow,tip,AQInk.Alpha(Jade,.56f),-.04f+i*.010f,.67f);
                        a.Ribbon(root,elbow,.025f,.021f,Leaf,-.04f,.71f);
                        a.Ribbon(elbow,tip,.021f,0,White,-.04f,.71f);
                        a.Ribbon(root,tip,.016f,.014f,Leaf,.035f,.76f);
                    }
                if(!release)
                {
                    var last=Vector3.Zero;
                    int samples=finale?22:12;
                    for(int i=1;i<=samples;i++)
                    {
                        float u=i/(float)samples;
                        var p=a.P(.15f*Mathf.Sin(u*Mathf.Tau*(finale?5:3)),.07f*Mathf.Cos(u*Mathf.Tau*3),length*u);
                        a.Brush(last,p,.039f,i==samples?0:.039f,Pine,Leaf,-.04f+.10f*u,.72f);
                        last=p;
                    }
                }
                break;
            }
            case "Poison Legs":
            {
                // Escolopendra: a centipede's repeated jointed appendage
                // brushwork, not a poison status/debuff or copied leg attack.
                int n=release?8:finale?10:4;
                for(int i=0;i<n;i++)
                {
                    int sign=i%2==0?1:-1;float u=(i+.5f)/n;
                    var joint=release?a.FloorPoint(a.P(0,-.53f+u*.55f,0),.39f,u*Mathf.Tau):
                        a.Along(length*u);
                    var knee=joint+a.P(sign*(.35f+.19f*u),.26f,.10f);
                    var hook=joint+a.P(sign*(.71f+.24f*u),-.16f,.18f);
                    a.Brush(joint,knee,.06f,.088f,Pine,Jade,-.04f+i*.012f,.66f);
                    a.Brush(knee,hook,.088f,0,Ink,Leaf,.02f+i*.012f,.75f);
                    a.Ribbon(knee,hook,.019f,0,White,.05f+i*.010f,.71f);
                }
                if(!release)a.Brush(Vector3.Zero,hit,.048f,.020f,Pine,Jade,-.04f,.51f);
                break;
            }
            case "Beast Tusks":
            {
                // Verruga: boar-like snout wedge and wide curved cheek tusks.
                // Not a real growth transformation or physical impact collider.
                float s=release?1.20f:finale?1.39f:.82f;
                Vector3 P(float x,float y,float z=0)=>c+a.P(x*s,y*s,z*s);
                a.Quad(P(-.52f,.38f),P(.52f,.38f),P(.31f,-.26f),P(-.31f,-.26f),
                    Bronze,-.04f,.64f);
                a.Quad(P(-.27f,-.12f,-.08f),P(.27f,-.12f,-.08f),P(.36f,.14f,-.08f),P(-.36f,.14f,-.08f),Rust,
                    -.04f,.64f);
                a.Brush(P(-.28f,.14f,-.10f),P(.28f,.14f,-.10f),.026f,.026f,Ink,Gold,.025f,.69f);
                for(int k=-1;k<=1;k+=2)
                {
                    a.Tri(P(k*.35f,.38f),P(k*.66f,.70f),P(k*.55f,.20f),Bone,-.04f,.66f);
                    a.Tri(P(k*.35f,.29f),P(k*.12f,.20f),P(k*.27f,.15f),White,.025f,.65f);
                    Horn(a,P(k*.24f,-.19f),P(k*.61f,-.33f),P(k*.80f,.28f),.17f*s,-.04f,Bone,White);
                    a.Ribbon(P(k*.11f,.02f,-.12f),P(k*.21f,.02f,-.12f),.027f,.027f,Ink,.035f,.69f);
                }
                if(radial)
                    for(int i=0;i<11;i++)
                    {
                        float angle=i*Mathf.Tau/11;
                        var p=a.FloorPoint(a.P(0,-.85f,0),reach*.42f,angle);
                        var q=a.FloorPoint(a.P(0,-.85f,0),reach*.83f,angle+.07f);
                        a.Brush(p,q,.062f,0,Rust,Gold,.04f+i*.012f,.73f);
                    }
                if(!release&&!radial)a.Burst(hit,1.05f,Bone,8,.04f,.73f);
                break;
            }
            case "Unsaid Word":
            {
                // The Question: game-original open query-hook and detached
                // diamond motif. No inferred canonical attack or mind control.
                float s=release?1.11f:finale?1.13f:.71f;
                var center=release?Vector3.Zero:hit;
                int n=release||finale?3:1;
                for(int i=0;i<n;i++)
                {
                    float x=(i-(n-1)*.5f)*.82f*s;
                    var p=center+a.P(x,.17f,0);
                    Vector3 At(float angle)=>p+a.P(s*.35f*Mathf.Cos(angle),s*.37f*Mathf.Sin(angle),0);
                    const int samples=16;
                    for(int j=0;j<samples;j++)
                    {
                        float start=-.13f+(j/(float)samples)*Mathf.Pi*1.52f;
                        float end=-.13f+((j+1f)/samples)*Mathf.Pi*1.52f;
                        a.Brush(At(start),At(end),.033f,.033f,Plum,Violet,-.04f+i*.018f,.72f);
                    }
                    var tip=p+a.P(0,-.36f*s,0);
                    a.Brush(At(-.13f),tip,.033f,.029f,Plum,White,.04f,.76f);
                    Prism(a,tip+a.P(0,-.18f*s,0),.064f*s,.071f*s,.03f,.10f,Ice);
                }
                if(!release)a.Brush(Vector3.Zero,hit,.042f,.016f,Plum,White,-.04f,.51f);
                break;
            }
            case "Clockwork Eye":
            {
                // Schrift K is not given an invented canonical power here:
                // the game's sensor-tendril attacks get a clockwork iris art.
                float r=release?1.17f:finale?1.02f:.70f;
                var center=release?Vector3.Zero:hit;
                int n=release||finale?9:6;
                for(int i=0;i<n;i++)
                {
                    float angle=i*Mathf.Tau/n;
                    var heel=a.RingPoint(center,r,angle);
                    var lip=a.RingPoint(center,r*.68f,angle+.35f);
                    var point=a.RingPoint(center,r*.21f,angle+.64f);
                    a.Tri(heel,lip,point,Steel,-.04f+i*.009f,.66f);
                    a.Ribbon(heel,lip,.029f,.029f,Gold,-.04f,.69f);
                    a.Brush(lip,point,.035f,0,Ink,Ice,.025f,.73f);
                    if(!release&&finale)
                        a.Brush(a.P(.12f*Mathf.Cos(angle),.12f*Mathf.Sin(angle),0),point,
                            .026f,0,Deep,Cyan,.035f+i*.009f,.72f);
                }
                a.Ring(center,r*.94f,.031f,Ice,.01f,.72f,count:24);
                a.Ring(center,r*.14f,.029f,White,.03f,.65f,count:12);
                break;
            }
            case "Wind Pistol":
            {
                // Schrift N's undisclosed power is not named or simulated.
                // Existing game shot arts: stylized reishi flash and thin energy
                // lanes, no realistic firearms or mechanical weapon details.
                int n=release?6:finale?8:3;
                var center=release?Vector3.Zero:hit;
                for(int i=0;i<n;i++)
                {
                    float angle=i*Mathf.Tau/n;
                    var p=release?a.RingPoint(center,.21f,angle):a.P(.19f*Mathf.Cos(angle),.19f*Mathf.Sin(angle),0);
                    var q=release?a.RingPoint(center,1.25f,angle)+a.Along(-.21f):
                        hit+a.P(.16f*Mathf.Cos(angle),.16f*Mathf.Sin(angle),0);
                    var spine=p.Lerp(q,.52f)+a.P(.055f*(i%2==0?1:-1),.09f,0);
                    a.Brush(p,spine,.031f,.047f,Deep,Cyan,-.04f+i*.011f,.54f);
                    a.Brush(spine,q,.047f,0,Deep,White,-.04f+i*.011f,.61f);
                    a.Ribbon(p,q,.012f,0,Ice,.055f+i*.010f,.71f);
                }
                if(finale)a.Burst(hit,.90f,Ice,7,.035f,.68f);
                break;
            }
            case "Stolen Face":
            {
                // The Yourself (Loyd): mirrored split face profiles and
                // matching crossed edge traces. Never copy an opponent model,
                // ability, stats or damage.
                float s=release?1.35f:finale?1.27f:.73f;
                var center=release?Vector3.Zero:hit;
                foreach(int k in new[]{-1,1})
                {
                    ProfileContour(a,center+a.P(k*.26f*s,0,0),s,k,-.04f);
                    if(finale)
                        a.Brush(center+a.P(k*.83f*s,.56f*s,0),center+a.P(-k*.36f*s,-.55f*s,0),
                            .058f,.019f,Deep,White,.035f,.75f);
                }
                if(!release)a.Brush(Vector3.Zero,hit,.043f,.019f,Deep,Cyan,-.04f,.50f);
                break;
            }
            case "Stolen Memory":
            {
                // The Yourself (Royd): successive offset memory-fragment
                // panels with a linking echo. Not actual mind reading/replay,
                // and visibly different from Loyd's paired face silhouettes.
                int n=release?4:finale?6:3;
                var center=release?Vector3.Zero:hit;
                for(int i=0;i<n;i++)
                {
                    float u=i/(float)(n-1);
                    var p=center+a.P((u-.5f)*1.86f,.28f*Mathf.Sin(u*Mathf.Pi)-.17f,.18f*(i%2));
                    Prism(a,p,.25f+.05f*u,.40f+.07f*u,.07f,-.04f+i*.024f,
                        i%2==0?Violet:Ice);
                    if(i>0)
                    {
                        var previous=center+a.P(((i-1)/(float)(n-1)-.5f)*1.86f,
                            .28f*Mathf.Sin((i-1)/(float)(n-1)*Mathf.Pi)-.17f,.18f*((i-1)%2));
                        a.Brush(previous,p,.020f,.020f,Deep,White,.035f+i*.012f,.79f);
                    }
                }
                if(!release)
                {
                    var bend=a.P(.26f,.17f,length*.48f);
                    a.Brush(Vector3.Zero,bend,.036f,.029f,Deep,Violet,-.04f,.61f);
                    a.Brush(bend,hit,.029f,0,Deep,White,.035f,.72f);
                }
                break;
            }
        }

        a.Play(parent,"AQFinal_"+name.Replace(" ","")+"_"+id,from+Vector3.Up*1.10f,
            c,Vector3.Zero,duration,peak?.16f:.12f);
    }
}
