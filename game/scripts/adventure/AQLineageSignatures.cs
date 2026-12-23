using Godot;

namespace Adventure;

/// <summary>Fourth Arrancar/Quincy presentation wave. Only the authored
/// school identities and the existing attack/release outcomes are represented.</summary>
internal static class AQLineageSignatures
{
    internal static readonly string[] ArrancarKeys=
        ["Saber Cat","White Stag","Gold Pride","River Coil","Lava Horn","Tusk Wall"];
    internal static readonly string[] QuincyKeys=
        ["Red Artery","Glass Capsule","Puppet Frame","Iron Letter","Heart Halo","Absent Star"];
    internal static bool Has(int form,string? key)=>form switch
    {
        5=>key is "Saber Cat" or "White Stag" or "Gold Pride" or "River Coil" or "Lava Horn" or "Tusk Wall",
        2=>key is "Red Artery" or "Glass Capsule" or "Puppet Frame" or "Iron Letter" or "Heart Halo" or "Absent Star",
        _=>false
    };
    static readonly Color Ink=AQInk.Ink,White=AQInk.White;
    static readonly Color Bone=new("f5dfbf"),Gold=new("dcb65d"),Amber=new("d98b40"),Rust=new("5a332d");
    static readonly Color Green=new("6cc8a1"),Jade=new("285d4d"),Ivory=new("e8f5cb");
    static readonly Color Aqua=new("7de6eb"),Steel=new("294c87"),Ice=new("b7dcfa"),Silver=new("9eafd3");
    static readonly Color Crimson=new("e64760"),Maroon=new("672037"),Pink=new("ff91c4"),Magenta=new("9a386a");

    // Hard ivory curved blade, with a pale sharp edge and dark underside.
    // Use an actual curved mesh profile instead of stacking generic claw decals.
    static void Tusk(AQInk.Drawing a,Vector3 start,Vector3 mid,Vector3 end,float width,int sign,float born)
    {
        const int n=12;
        Vector3 At(float t)=>start*(1-t)*(1-t)+mid*(2*t*(1-t))+end*t*t;
        Vector3 Point(float t,float s)
        {
            float taper=width*Mathf.Pow(Mathf.Max(0,1-t),.74f);
            return At(t)+a.P(taper*s*sign,taper*.16f,0);
        }
        for(int i=0;i<n;i++)
        {
            float x=i/(float)n,y=(i+1)/(float)n;
            a.Quad(Point(x,-.42f),Point(x,.70f),Point(y,.70f),Point(y,-.42f),Rust,born,.62f);
            a.Quad(Point(x,-.31f),Point(x,.55f),Point(y,.55f),Point(y,-.31f),Bone,born,.65f);
            a.Quad(Point(x,.37f),Point(x,.55f),Point(y,.55f),Point(y,.37f),White,born+.03f,.71f);
        }
    }

    static void Antler(AQInk.Drawing a,Vector3 root,Vector3 tip,float sign,float size,bool large,float born)
    {
        var e=root.Lerp(tip,.38f)+a.P(sign*.16f*size,.21f*size,0);
        var k=root.Lerp(tip,.70f)+a.P(sign*.25f*size,.15f*size,0);
        a.Brush(root,e,.076f*size,.065f*size,Jade,Ivory,born,.64f);
        a.Brush(e,k,.065f*size,.038f*size,Jade,Bone,born+.02f,.68f);
        a.Brush(k,tip,.038f*size,0,Jade,White,born+.04f,.72f);
        // Distinct bifurcations grow forward and outward, never hit tests.
        var p=e+a.P(sign*.34f*size,.44f*size,0);
        var q=k+a.P(sign*.22f*size,.35f*size,.04f);
        a.Brush(e,p,.046f*size,0,Jade,Green,born+.035f,.69f);
        a.Brush(k,q,.031f*size,0,Jade,White,born+.055f,.74f);
        if(large)
            a.Brush(p,p+a.P(sign*.17f*size,.25f*size,0),.025f*size,0,Jade,Ivory,born+.07f,.74f);
    }

    static void Plate(AQInk.Drawing a,Vector3 c,float w,float h,Color dark,Color tone,Color bright,float born)
    {
        Vector3 P(float x,float y)=>c+a.P(x*w,y*h,0);
        a.Quad(P(-.72f,-.50f),P(.72f,-.50f),P(1,.23f),P(-1,.23f),dark,born,.64f);
        a.Quad(P(-1,.23f),P(1,.23f),P(.63f,.74f),P(-.63f,.74f),tone,born,.63f);
        a.Tri(P(-.72f,-.50f),P(0,.21f),P(.72f,-.50f),tone,born,.64f);
        a.Brush(P(-.63f,.74f),P(.63f,.74f),.034f,.034f,Ink,bright,born,.70f);
        a.Brush(P(-.72f,-.50f),P(0,.21f),.018f,.022f,Ink,bright,born+.03f,.71f);
        a.Brush(P(0,.21f),P(.72f,-.50f),.022f,.018f,Ink,tone,born+.03f,.72f);
    }

    static void Vial(AQInk.Drawing a,Vector3 c,float s,float born)
    {
        Vector3 P(float x,float y)=>c+a.P(x*s,y*s,0);
        var shade=new Color("395b78");
        a.Quad(P(-.25f,-.62f),P(.25f,-.62f),P(.31f,.34f),P(-.31f,.34f),
            AQInk.Alpha(Aqua,.53f),born,.76f);
        a.Quad(P(-.19f,.34f),P(.19f,.34f),P(.19f,.59f),P(-.19f,.59f),Silver,born,.70f);
        a.Brush(P(-.25f,-.62f),P(-.31f,.34f),.028f,.028f,shade,White,born,.77f);
        a.Brush(P(.25f,-.62f),P(.31f,.34f),.026f,.027f,shade,Ice,born,.77f);
        a.Brush(P(-.25f,-.62f),P(.25f,-.62f),.024f,.024f,shade,Silver,born,.76f);
        for(int i=0;i<3;i++)
        {
            float y=-.34f+i*.22f;
            a.Ribbon(P(-.13f,y),P(.13f,y),.014f,.014f,White,born+.025f,.70f);
        }
    }

    static void Heart(AQInk.Drawing a,Vector3 c,float s,float born)
    {
        // Open, geometrically mirrored outline; game-original visual cue only.
        Vector3 At(float t)
        {
            float sin=Mathf.Sin(t);
            float x=sin*sin*sin;
            float y=(13*Mathf.Cos(t)-5*Mathf.Cos(2*t)-2*Mathf.Cos(3*t)-Mathf.Cos(4*t))/17f;
            return c+a.P(x*s,y*s,0);
        }
        for(int i=0;i<22;i++)
        {
            float x=i*Mathf.Tau/22,y=(i+1)*Mathf.Tau/22;
            var p=At(x);var q=At(y);
            a.Brush(p,q,.035f,.035f,Magenta,Pink,born,.74f);
        }
        a.Ribbon(c+a.P(-.27f*s,.47f*s,0),c+a.P(-.42f*s,.33f*s,0),
            .035f,.022f,White,born+.02f,.65f);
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
        float duration=release?.87f:finale?.86f:.61f;
        switch(name)
        {
            case "Saber Cat":
            {
                // Tigre Estoque: paired long saber fangs rather than Pantera
                // claws. The existing alternate form title is not a new move.
                int n=release||finale?4:2;
                for(int i=0;i<n;i++)
                {
                    int sign=i%2==0?1:-1;
                    float row=i/2*.26f;
                    var root=release?a.P(sign*(.91f-row),.71f,0):
                        a.P(sign*(.65f-row),.72f-row,0);
                    var tip=release?a.P(sign*(.29f+row),-1.16f+row*.43f,-.16f):
                        hit+a.P(-sign*.12f,-.31f+row*.55f,0);
                    var bend=root.Lerp(tip,.57f)+a.P(sign*(.45f+row),.09f,0);
                    Tusk(a,root,bend,tip,finale?.19f:.15f,sign,-.04f+i*.013f);
                    if(!release)
                        a.Brush(root,bend,.026f,.038f,Rust,Gold,.035f+i*.011f,.66f);
                }
                if(finale)a.Burst(hit,1.05f,Gold,9,.07f,.78f);
                break;
            }
            case "White Stag":
            {
                // Cierva / catalog Sierva: white branching antler silhouettes
                // and forward fork sweeps, not bone darts.
                int pairs=release||finale?3:1;
                for(int i=0;i<pairs;i++)
                    for(int k=-1;k<=1;k+=2)
                    {
                        float s=1f-.13f*i;
                        var root=a.P(k*(.17f+.17f*i),-.18f+.08f*i,0);
                        var tip=release?a.P(k*(.71f+.24f*i),.84f+.19f*i,-.14f):
                            hit+a.P(k*(.32f+.23f*i),.38f+.18f*i,0);
                        Antler(a,root,tip,k,s,finale||release,-.04f+i*.02f);
                    }
                if(!release)a.Burst(hit,finale?1.17f:.52f,Ivory,finale?8:4);
                break;
            }
            case "Gold Pride":
            {
                // Leona: angular golden mane with a lion-mask center and
                // short heavy strike imprint; unlike the wolf-salvo effect.
                float r=release?1.41f:finale?1.51f:.83f;
                int n=release||finale?14:8;
                for(int i=0;i<n;i++)
                {
                    float angle=i*Mathf.Tau/n;
                    var p=a.RingPoint(c,r*.56f,angle-.095f);
                    var q=a.RingPoint(c,r*.56f,angle+.095f);
                    var tip=a.RingPoint(c,r*(.86f+.16f*AQInk.Seed(i+2)),angle+.06f);
                    a.Tri(p,q,tip,Amber,-.04f+i*.008f,.70f);
                    a.Ribbon(p,tip,.031f,0,Gold,-.04f+i*.008f,.73f);
                }
                Vector3 P(float x,float y)=>c+a.P(x*r,y*r,0);
                a.Quad(P(-.46f,.20f),P(.46f,.20f),P(.31f,-.36f),P(-.31f,-.36f),AQInk.Alpha(Rust,.82f),-.04f,.62f);
                a.Quad(P(-.28f,-.30f),P(.28f,-.30f),P(.16f,-.51f),P(-.16f,-.51f),Bone,.01f,.58f);
                for(int k=-1;k<=1;k+=2)
                {
                    a.Tri(P(k*.44f,.22f),P(k*.12f,.11f),P(k*.26f,-.03f),White,.015f,.64f);
                    a.Tri(P(k*.38f,.13f),P(k*.44f,.46f),P(k*.15f,.28f),Gold,-.04f,.68f);
                }
                if(!release)a.Brush(Vector3.Zero,c,.079f,.024f,Rust,Gold,-.04f,.53f);
                break;
            }
            case "River Coil":
            {
                // Anaconda: continuously wound serpent ribbon. This is an
                // art silhouette of tightening, not an actual restraining field.
                int n=release?36:finale?44:28;
                float r=release?1.38f:finale?1.10f:.68f;
                Vector3 Path(float t)
                {
                    float angle=t*Mathf.Tau*(finale?2.65f:release?2.2f:1.65f);
                    if(release)return a.FloorPoint(a.P(0,-.79f+1.73f*t,0),r*(.91f-.40f*t),angle);
                    if(finale)return a.FloorPoint(c+a.P(0,-.78f+1.64f*t,0),r*(1.05f-.45f*t),angle);
                    return a.RingPoint(a.Along(length*t),r*Mathf.Sin(t*Mathf.Pi*.88f),angle);
                }
                var last=Path(0);
                for(int i=1;i<=n;i++)
                {
                    float t=i/(float)n;
                    var next=Path(t);
                    float w=.10f+.045f*Mathf.Sin(t*Mathf.Pi);
                    a.Brush(last,next,w,w,Jade,Green,-.04f+.10f*t,.79f);
                    if(i%3==0)
                        a.Ribbon(last+a.P(0,.052f,0),next+a.P(0,.052f,0),.027f,.023f,White,.02f+.08f*t,.75f);
                    last=next;
                }
                // Angular serpent head and bifurcated tongue, not a spawned pet.
                var nose=last+a.P(0,.23f,0);
                a.Tri(last+a.P(-.19f,.09f,0),nose,last+a.P(.19f,.09f,0),Ivory,.09f,.82f);
                a.Brush(last,nose,.035f,.023f,Jade,White,.09f,.82f);
                if(finale)a.Brush(Vector3.Zero,hit,.046f,.028f,Jade,Green,-.04f,.49f);
                break;
            }
            case "Lava Horn":
            {
                // Volcanica: black molten facets split by incandescent seams.
                // No solid floor hazard, fire status, or damage over time.
                int n=release?7:finale?10:4;
                var hot=new Color("ff782c");
                for(int i=0;i<n;i++)
                {
                    float x=(i-(n-1)*.5f)*.26f;
                    var p=release?a.FloorPoint(a.P(0,-.40f,0),1.13f,i*Mathf.Tau/n):
                        a.P(x,.16f*Mathf.Sin(i),length*(.34f+.54f*AQInk.Seed(i+8)));
                    var q=release?p+a.P(.16f,.88f,.11f):
                        p.Lerp(hit,.35f)+a.P(0,.38f+.18f*AQInk.Seed(i+2),0);
                    var l=p+a.P(-.30f,-.24f,0);
                    var r=p+a.P(.27f,-.22f,.05f);
                    a.Quad(l,r,q,p+a.P(-.17f,.19f,0),AQInk.Alpha(Rust,.89f),-.04f+i*.01f,.68f);
                    a.Tri(l,q,p+a.P(-.09f,.05f,0),new Color("b44029"),-.04f+i*.01f,.68f);
                    a.Brush(l,p,.050f,.041f,Ink,hot,.02f+i*.01f,.70f);
                    a.Brush(p,q,.041f,0,Ink,Gold,.025f+i*.01f,.75f);
                }
                if(!release)a.Burst(hit,finale?1.5f:.72f,hot,finale?12:6,.04f,.75f);
                break;
            }
            case "Tusk Wall":
            {
                // Mamut: two curved ivory tusks in front of heavy faceted
                // plates. No collider or extra ward in this presentation.
                float s=release?1.2f:finale?1.52f:.81f;
                for(int k=-1;k<=1;k+=2)
                {
                    var root=c+a.P(k*.78f*s,-.59f*s,0);
                    var bend=c+a.P(k*1.13f*s,-.12f*s,0);
                    var tip=c+a.P(k*.32f*s,.84f*s,0);
                    Tusk(a,root,bend,tip,.26f*s,k,-.04f);
                    Plate(a,c+a.P(k*.38f*s,-.18f*s,-.08f),.32f*s,.47f*s,Rust,Bone,White,.015f);
                }
                if(radial)
                    for(int i=0;i<10;i++)
                    {
                        float angle=i*Mathf.Tau/10;
                        var p=a.FloorPoint(a.P(0,-.84f,0),reach*.44f,angle);
                        var q=a.FloorPoint(a.P(0,-.84f,0),reach*.84f,angle+.08f);
                        a.Brush(p,q,.055f,0,Rust,Bone,.03f+i*.010f,.74f);
                    }
                else if(finale||release)
                    a.Ring(c,s*.89f,.028f,Gold,.025f,.73f,count:18);
                break;
            }
            case "Red Artery":
            {
                // Blut Arterie: pointed accelerating segmented pressure
                // streaks, not the Blut Vene chest shell recolored.
                int n=release?5:finale?7:3;
                for(int i=0;i<n;i++)
                {
                    float x=(i-(n-1)*.5f)*.18f;
                    var root=a.P(x,-.23f+Mathf.Abs(x)*.25f,0);
                    var p=release?a.P(x*1.8f,.69f,-.18f):a.P(x*.66f,.18f,length*.52f);
                    var tip=release?a.P(x*2.1f,1.26f,-.22f):hit+a.P(x*.15f,.02f,0);
                    var head=root.Lerp(p,.36f);
                    a.Brush(root,head,.032f,.069f,Maroon,Crimson,-.04f+i*.012f,.53f);
                    a.Brush(head,p,.069f,.034f,Maroon,White,-.04f+i*.012f,.56f);
                    a.Brush(p,tip,.045f,0,Maroon,Crimson,.02f+i*.012f,.66f);
                    var d=p.Lerp(tip,.42f);
                    a.Tri(d,d+a.P(.12f,.07f,.03f),d+a.P(-.06f,-.06f,.10f),Pink,.06f,.72f);
                }
                if(finale)a.Burst(hit,1.04f,Crimson,9,.035f,.76f);
                break;
            }
            case "Glass Capsule":
            {
                // Ginto: small hovering silver vial shapes and a silver
                // reishi lattice at contact. No real chemicals or prison.
                int n=release||finale?5:3;
                float r=release?1.03f:finale?.91f:.56f;
                var center=release?Vector3.Zero:hit;
                for(int i=0;i<n;i++)
                {
                    var p=a.RingPoint(center,r,i*Mathf.Tau/n);
                    Vial(a,p,finale?.63f:.53f,-.04f+i*.026f);
                    if(!release)
                    {
                        var q=a.RingPoint(center,r,(i+1)*Mathf.Tau/n);
                        a.Brush(p,q,.030f,.030f,Steel,Aqua,.08f+i*.012f,.78f);
                    }
                }
                if(!release)a.Brush(Vector3.Zero,hit,.048f,.020f,Steel,White,-.04f,.51f);
                if(finale)a.Ring(center,r*.71f,.036f,Silver,.05f,.77f,count:24);
                break;
            }
            case "Puppet Frame":
            {
                // Ransotengai: light strings form a self-mounted joint frame;
                // unlike Zombie strings, this cue is anchored to the caster.
                float s=release?1.24f:finale?1.12f:.76f;
                var root=a.P(0,.85f*s,0);
                var chest=a.P(0,.13f,0);
                var pelvis=a.P(0,-.32f,0);
                a.Brush(root,chest,.019f,.030f,Steel,White,-.04f,.76f);
                a.Brush(chest,pelvis,.030f,.019f,Steel,Ice,.04f,.75f);
                for(int k=-1;k<=1;k+=2)
                {
                    var shoulder=a.P(k*.44f*s,.29f,0);
                    var wrist=a.P(k*.80f*s,-.16f,0);
                    var hip=a.P(k*.22f*s,-.68f,0);
                    var ankle=a.P(k*.41f*s,-.96f,0);
                    foreach(var p in new[]{shoulder,wrist,hip,ankle})
                    {
                        a.Brush(root,p,.018f,.014f,Steel,White,-.04f,.74f);
                        a.Ring(p,.10f,.021f,Aqua,.035f,.72f,count:12);
                    }
                    a.Brush(shoulder,wrist,.029f,.019f,Steel,Ice,.025f,.75f);
                    a.Brush(hip,ankle,.029f,.019f,Steel,Ice,.025f,.75f);
                    if(!release)
                        a.Brush(wrist,hit,.044f,0,Steel,White,.05f,.66f);
                }
                if(finale)a.Burst(hit,.77f,Aqua,8,.04f,.74f);
                break;
            }
            case "Iron Letter":
            {
                // The Iron: straight interlocking metallic knuckle plates,
                // not actual hardening/armor or the curved Mamut tusks.
                float s=release?1.0f:finale?1.1f:.72f;
                var center=release?Vector3.Zero:hit;
                int n=release||finale?5:3;
                for(int i=0;i<n;i++)
                {
                    float x=(i-(n-1)*.5f)*.31f*s;
                    var p=center+a.P(x,.27f+.08f*(i%2),0);
                    Plate(a,p,.21f*s,.63f*s,Steel,Silver,White,-.04f+i*.012f);
                    if(finale||release)
                        Plate(a,p+a.P(-x*.22f,-.43f*s,-.08f),.24f*s,.35f*s,Ink,Ice,Silver,.04f+i*.010f);
                }
                if(!release)
                {
                    a.Brush(Vector3.Zero,hit,.10f,.034f,Steel,White,-.04f,.47f);
                    a.Burst(hit,finale?1.28f:.74f,Silver,finale?10:5,.04f,.74f);
                }
                break;
            }
            case "Heart Halo":
            {
                // The Love: mirrored pink heart-shaped reishi outlines. Pure
                // fiction visual only, no attraction, mind control or debuff.
                int n=release?5:finale?7:3;
                var center=release?Vector3.Zero:hit;
                for(int i=0;i<n;i++)
                {
                    float x=(i-(n-1)*.5f)/(n-1);
                    var p=center+a.P(x*(finale?1.51f:1.09f),.10f+.17f*Mathf.Sin(i),0);
                    Heart(a,p,finale?.29f:.25f,-.04f+i*.018f);
                    if(!release)
                        a.Brush(a.P(x*.31f,0,0),p,.021f,0,Magenta,Pink,-.04f+i*.01f,.60f);
                }
                if(release||finale)Heart(a,center,.81f,.025f);
                break;
            }
            case "Absent Star":
            {
                // Vanishing Point: hard broken-frame cuts around an empty
                // center. Art evokes missing presence, never actual invisibility.
                int n=release?7:finale?9:4;
                float r=release?1.35f:finale?1.43f:.69f;
                for(int i=0;i<n;i++)
                {
                    float angle=(i+.5f)*Mathf.Tau/n;
                    var p=a.RingPoint(c,r,angle-.17f);
                    var q=a.RingPoint(c,r,angle+.17f);
                    var inner=c+(p-c)*.78f;
                    // Separate slivers never enclose the blank central space.
                    a.Brush(p,q,.046f,.046f,Steel,White,-.04f+i*.013f,.54f+i*.014f);
                    a.Brush(p,inner,.046f,0,Steel,Ice,-.04f+i*.013f,.57f+i*.014f);
                    var drift=p+a.P(.12f,-.14f,.12f);
                    a.Tri(drift,drift+a.P(.15f,.09f,0),drift+a.P(.19f,-.04f,0),Ice,
                        .10f+i*.009f,.83f);
                }
                if(!release)
                {
                    // Interrupted motion trace; do not make an opaque clone.
                    for(int i=0;i<4;i++)
                    {
                        float x=(i+.12f)/4f,y=(i+.61f)/4f;
                        var p=a.Along(x*length)+a.P(.12f*(i%2==0?1:-1),.17f,0);
                        var q=a.Along(y*length)+a.P(.12f*(i%2==0?1:-1),.17f,0);
                        a.Brush(p,q,.032f,0,Steel,Ice,-.04f+i*.022f,.50f+i*.04f);
                    }
                }
                break;
            }
        }
        a.Play(parent,"AQLineage_"+name.Replace(" ","")+"_"+id,from+Vector3.Up*1.10f,
            c,Vector3.Zero,duration,peak?.16f:.12f);
    }
}
