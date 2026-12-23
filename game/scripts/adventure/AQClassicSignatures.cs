using Godot;

namespace Adventure;

/// <summary>Fifth AQ school-art wave. The graphic motifs are original
/// interpretations of the game's existing skills, not additional mechanics or
/// claims of canonical named attacks/forms.</summary>
internal static class AQClassicSignatures
{
    internal static readonly string[] ArrancarKeys=
        ["Steel Skin","Echo Step","Pulse Hunter","Sun Fists","Gold Eagle","Red Claw"];
    internal static readonly string[] QuincyKeys=
        ["Sky Runner","Heavy Arms","Great Voice","Gorge","Kill Tally","Blind Seam"];
    internal static bool Has(int form,string? key)=>form switch
    {
        5=>key is "Steel Skin" or "Echo Step" or "Pulse Hunter" or "Sun Fists" or "Gold Eagle" or "Red Claw",
        2=>key is "Sky Runner" or "Heavy Arms" or "Great Voice" or "Gorge" or "Kill Tally" or "Blind Seam",
        _=>false
    };
    static readonly Color Ink=AQInk.Ink, White=AQInk.White;
    static readonly Color Ivory=new("f5e5ce"),Gold=new("e4bf76"),Ash=new("655f72"),Steel=new("34436a");
    static readonly Color Ice=new("9be9ff"),Cyan=new("35b6da"),Blue=new("26649c");
    static readonly Color Flame=new("ffb148"),Rust=new("794231"),Scarlet=new("e74b51"),Maroon=new("672e45");
    static readonly Color Violet=new("a08edb"),Plum=new("43385d");

    // Distinct angular carapace with a beveled outline and interior diagonal.
    static void HexPlate(AQInk.Drawing a,Vector3 c,float r,float born)
    {
        for(int i=0;i<6;i++)
        {
            float x=(i+.5f)*Mathf.Tau/6,y=x+Mathf.Tau/6;
            var p=a.RingPoint(c,r,x);var q=a.RingPoint(c,r,y);
            var u=c+(p-c)*.78f;var v=c+(q-c)*.78f;
            a.Quad(p,q,v,u,Ink,born,.71f);
            a.Tri(u,v,c+a.P(.04f,.04f,.04f),i%2==0?Ash:Steel,born,.64f);
            a.Ribbon(u,v,.021f,.019f,i%2==0?Ivory:SilverTint(),born,.71f);
        }
    }
    static Color SilverTint()=>new("a5bbd2");

    static void Bolt(AQInk.Drawing a,Vector3 from,Vector3 to,float w,float born,Color tone)
    {
        // Compact Bala-like pointed diamond shot, not the wide Cero beam.
        var mid=from.Lerp(to,.48f);
        var l=mid+a.P(-w,0,0);var r=mid+a.P(w,0,0);
        var crown=mid+a.P(0,w*.42f,0);
        a.Tri(from,l,to,Maroon,born,.58f);
        a.Tri(from,to,r,tone,born,.57f);
        a.Tri(from,crown,to,White,born,.44f);
        a.Ribbon(from,mid,.025f,0,Gold,born,.50f);
    }

    static void SpeedCut(AQInk.Drawing a,Vector3 first,Vector3 last,float width,Color tone,float born)
    {
        // A tapered black/ivory brush with an angled residual wake.
        var mid=first.Lerp(last,.63f)+a.P(0,.11f,0);
        a.Brush(first,mid,width*.11f,width,Ink,tone,born,.56f);
        a.Brush(mid,last,width,0,Ink,White,born,.62f);
        a.Ribbon(first+a.P(.08f,-.07f,0),last+a.P(.04f,-.10f,0),
            .022f,0,tone,born+.06f,.74f);
    }

    static void CrownFeather(AQInk.Drawing a,Vector3 shoulder,Vector3 outer,Vector3 tip,float w,float born)
    {
        var ridge=shoulder.Lerp(outer,.63f)+a.P(0,w*.29f,.03f);
        var rear=outer+a.P(0,-w*.62f,.03f);
        a.Quad(shoulder,ridge,tip,rear,Gold,born,.67f);
        a.Tri(ridge,outer,tip,Ivory,born,.61f);
        a.Brush(shoulder,ridge,.026f,.038f,Rust,White,born,.62f);
        a.Brush(ridge,tip,.038f,0,Rust,Gold,born,.64f);
    }

    static void Pincer(AQInk.Drawing a,Vector3 c,float s,int side,float born)
    {
        Vector3 P(float x,float y)=>c+a.P(side*x*s,y*s,0);
        var basePoint=P(.64f,-.42f);var wrist=P(.25f,-.04f);
        var crest=P(.68f,.45f);var tip=P(.06f,.36f);
        var tooth=P(.14f,.04f);var lower=P(.45f,-.28f);
        a.Quad(basePoint,wrist,crest,lower,Rust,born,.69f);
        a.Tri(wrist,crest,tip,Scarlet,born,.66f);
        a.Tri(wrist,lower,tooth,Ivory,born,.66f);
        a.Brush(crest,tip,.053f,.016f,Maroon,Gold,born,.72f);
        a.Brush(lower,tooth,.053f,0,Rust,White,born,.72f);
        a.Brush(basePoint,wrist,.043f,.095f,Ink,Scarlet,born,.67f);
    }

    static void OpenMaw(AQInk.Drawing a,Vector3 c,float w,float h,int teeth,float born)
    {
        // One crescent-like void with opposed serrated jaws. No swallowed
        // actors, graphic injury, or healing beyond the original technique.
        Vector3 P(float x,float y)=>c+a.P(x*w,y*h,0);
        a.Quad(P(-.81f,.30f),P(.81f,.30f),P(.68f,-.25f),P(-.68f,-.25f),
            AQInk.Alpha(Ink,.84f),born,.66f);
        for(int i=0;i<teeth;i++)
        {
            float x=-.78f+1.56f*i/teeth,y=-.78f+1.56f*(i+1)/teeth;
            float lift=.36f+.10f*Mathf.Sin((x+1)*Mathf.Pi*.5f);
            a.Tri(P(x,lift),P(y,lift),P((x+y)*.5f,lift-.28f),Ivory,born,.64f);
            a.Tri(P(x,-.31f),P(y,-.31f),P((x+y)*.5f,-.05f),Gold,born,.64f);
            a.Ribbon(P(x,lift+.02f),P(y,lift+.02f),.018f,.022f,White,born,.72f);
        }
        a.Brush(P(-.81f,.30f),P(-.68f,-.25f),.057f,.063f,Plum,Violet,born,.71f);
        a.Brush(P(.81f,.30f),P(.68f,-.25f),.057f,.063f,Plum,Violet,born,.71f);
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
        float duration=release?.82f:finale?.84f:.59f;

        switch(name)
        {
            case "Steel Skin":
            {
                // Hierro is hardened skin, not a named character release. A
                // broad patchwork of angled impact plates, no actual blocking.
                float r=release?1.15f:radial?Mathf.Min(reach*.48f,1.4f):1.12f;
                int n=release||finale?7:5;
                for(int i=0;i<n;i++)
                {
                    float angle=i*Mathf.Tau/n;
                    var p=radial?a.FloorPoint(a.P(0,-.32f,0),r,angle):
                        a.RingPoint(c,r,angle);
                    HexPlate(a,p,finale?.33f:.28f,-.04f+i*.014f);
                    if(radial)
                    {
                        var q=a.FloorPoint(a.P(0,-.82f,0),reach*.83f,angle+.12f);
                        a.Brush(p,q,.049f,0,Ink,Ivory,.03f+i*.012f,.75f);
                    }
                }
                if(finale||release)HexPlate(a,c,.43f,.015f);
                break;
            }
            case "Echo Step":
            {
                // Gemelos Sonido: sharp paired speed cuts, not extra actor
                // clones, an actual teleport or the Absent Star broken frame.
                int n=release?5:finale?7:3;
                for(int i=0;i<n;i++)
                {
                    float x=(i-(n-1)*.5f)*.28f;
                    var start=a.P(x,-.40f,0);
                    var end=release?a.P(x*1.55f,.45f,-.91f):
                        a.P(x*.38f,.29f-.08f*(i%2),length*(.81f+.14f*AQInk.Seed(i+1)));
                    SpeedCut(a,start,end,finale?.081f:.059f,SilverTint(),-.04f+i*.015f);
                    if(finale)
                    {
                        var ghost=start+a.P(x*.39f,.23f,.18f);
                        var vanish=end+a.P(x*.56f,-.14f,0);
                        a.Ribbon(ghost,vanish,.028f,0,Ash,.08f+i*.009f,.79f);
                    }
                }
                break;
            }
            case "Pulse Hunter":
            {
                // Pesquisa: sparse radial scan spokes, followed by compact
                // faceted Bala strokes. This does not sense or hit new targets.
                int n=release?10:finale?7:3;
                float r=release?1.31f:finale?.97f:.53f;
                var center=release?Vector3.Zero:hit;
                for(int i=0;i<n;i++)
                {
                    float angle=i*Mathf.Tau/n;
                    var p=a.RingPoint(center,r*.62f,angle);
                    var q=a.RingPoint(center,r,angle);
                    a.Brush(p,q,.029f,0,Maroon,Gold,-.04f+i*.013f,.65f);
                    if(!release)
                    {
                        var fromPoint=a.P(Mathf.Cos(angle)*.23f,Mathf.Sin(angle)*.23f,length*.28f);
                        var tip=hit+a.P(Mathf.Cos(angle)*.17f,Mathf.Sin(angle)*.17f,0);
                        Bolt(a,fromPoint,tip,finale?.13f:.09f,-.04f+i*.012f,Scarlet);
                    }
                }
                a.Ring(center,r*.48f,.034f,Gold,.025f,.70f,count:18);
                if(release||finale)a.Ring(center,r*.94f,.020f,Scarlet,.045f,.76f,count:24);
                break;
            }
            case "Sun Fists":
            {
                // Dragra: a dragon-gauntlet imprint with beak-like bone
                // scales and a sharp orange breath trace, not a summoned dragon.
                float s=release?1.33f:finale?1.25f:.67f;
                Vector3 P(float x,float y)=>c+a.P(x*s,y*s,0);
                a.Quad(P(-.45f,.20f),P(.45f,.20f),P(.31f,-.35f),P(-.31f,-.35f),Rust,-.04f,.65f);
                a.Tri(P(-.45f,.20f),P(0,.52f),P(.45f,.20f),Gold,-.04f,.63f);
                a.Tri(P(-.31f,-.35f),P(.31f,-.35f),P(0,-.61f),Ivory,-.04f,.65f);
                for(int k=-1;k<=1;k+=2)
                {
                    a.Tri(P(k*.46f,.24f),P(k*.65f,.58f),P(k*.17f,.38f),Ivory,-.04f,.66f);
                    a.Tri(P(k*.36f,.10f),P(k*.07f,.06f),P(k*.17f,-.13f),White,.02f,.69f);
                    for(int i=0;i<3;i++)
                    {
                        var p=P(k*(.23f+i*.09f),-.19f+.16f*i);
                        a.Brush(p,p+a.P(k*.12f*s,-.16f*s,0),.036f,.021f,Rust,Gold,.03f,.70f);
                    }
                }
                if(!release)
                {
                    int n=finale?5:2;
                    for(int i=0;i<n;i++)
                    {
                        float x=(i-(n-1)*.5f)*.22f;
                        var root=a.P(x,0,0);
                        var bend=root.Lerp(hit,.52f)+a.P(x*.32f,.22f,0);
                        a.Brush(root,bend,.04f,.11f,Rust,Flame,-.04f+i*.011f,.66f);
                        a.Brush(bend,hit+a.P(x*.25f,-.17f,0),.11f,0,Ink,Gold,.03f+i*.012f,.68f);
                    }
                }
                break;
            }
            case "Gold Eagle":
            {
                // Aguila: a broad bird-wing rake and pointed beak contour,
                // rather than the Golondrina's discrete feather knife casts.
                float s=release?1.21f:finale?1.05f:.74f;
                var center=release?Vector3.Zero:hit;
                int n=release||finale?6:3;
                for(int k=-1;k<=1;k+=2)
                    for(int i=0;i<n;i++)
                    {
                        float u=i/(float)(n-1);
                        var basePoint=center+a.P(k*.15f,.23f-.24f*u,0);
                        var outer=center+a.P(k*s*(.44f+.54f*u),s*(.52f-.23f*u),.02f);
                        var tip=center+a.P(k*s*(.73f+.55f*u),s*(.15f-.74f*u),.05f);
                        CrownFeather(a,basePoint,outer,tip,.22f*s,-.04f+i*.011f);
                    }
                a.Tri(center+a.P(-.27f,.25f,0),center+a.P(.27f,.25f,0),center+a.P(0,-.36f,0),Ivory,.025f,.73f);
                a.Ribbon(center+a.P(-.17f,.12f,0),center+a.P(.17f,.12f,0),.022f,.022f,Ink,.035f,.72f);
                if(!release)a.Brush(Vector3.Zero,hit,.057f,.018f,Rust,Gold,-.04f,.48f);
                break;
            }
            case "Red Claw":
            {
                // Pinza Aguda: articulated thick opposing crab pincers plus
                // the authored trident variant. No grappling collider.
                float s=release?1.02f:finale?.94f:.63f;
                for(int k=-1;k<=1;k+=2)
                    Pincer(a,c,s,k,-.04f+(k>0?.035f:0));
                if(finale)
                    for(int i=-1;i<=1;i++)
                    {
                        var p=hit+a.P(i*.24f,-.08f,0);
                        a.Brush(a.P(i*.34f,.15f,0),p,.072f,.041f,Maroon,Scarlet,-.04f,.59f);
                        a.Brush(p,p+a.P(i*.05f,.22f,.11f),.041f,0,Ink,White,.035f,.71f);
                    }
                else if(!release)a.Brush(Vector3.Zero,c,.052f,.019f,Maroon,Gold);
                break;
            }
            case "Sky Runner":
            {
                // Hirenkyaku: pale angular footholds and trailing tracks below
                // the cast path. Cosmetic flow, not new platforms or motion.
                int n=release?6:finale?13:7;
                for(int i=0;i<n;i++)
                {
                    float u=(i+.4f)/n;
                    var p=release?a.FloorPoint(a.P(0,-.88f,0),1.15f,i*Mathf.Tau/n):
                        a.P((i%2==0?-.19f:.19f),-.88f,length*u);
                    var l=p+a.P(-.28f,0,.14f);var r=p+a.P(.28f,0,.14f);
                    var tip=p+a.P(0,0,.43f);
                    a.Quad(p,l,tip,r,AQInk.Alpha(Cyan,.67f),-.04f+i*.010f,.64f);
                    a.Ribbon(l,tip,.025f,.025f,Ice,.015f+i*.010f,.72f);
                    a.Ribbon(tip,r,.025f,.025f,White,.015f+i*.010f,.72f);
                    if(!release)
                        a.Brush(p+a.Along(-Mathf.Min(.34f,length*.12f)),p,.019f,0,Steel,White,-.04f,.68f);
                }
                break;
            }
            case "Heavy Arms":
            {
                // Meninas' Power: elongated shoulder/forearm impact mass,
                // unlike Ira's four-knuckle stamp. No giant avatar or lift physics.
                float s=release?1.14f:finale?1.24f:.76f;
                var shoulder=release?a.P(-.65f,.54f,0):a.P(-.40f,.42f,0);
                var elbow=release?a.P(-.16f,.26f,0):hit.Lerp(Vector3.Zero,.37f)+a.P(-.30f,.37f,0);
                var fist=release?a.P(.65f,.62f,.04f):hit+a.P(.11f,.17f,0);
                a.Brush(shoulder,elbow,.23f*s,.31f*s,Steel,SilverTint(),-.04f,.58f);
                a.Brush(elbow,fist,.31f*s,.26f*s,Steel,Ice,-.04f,.62f);
                for(int i=0;i<3;i++)
                {
                    var p=fist+a.P(-.22f*s+.22f*s*i,-.11f*s,0);
                    var q=p+a.P(.08f*s,.26f*s,.03f);
                    a.Brush(p,q,.082f*s,.066f*s,Steel,White,-.04f+i*.012f,.64f);
                }
                if(finale)
                {
                    for(int i=0;i<7;i++)
                    {
                        float angle=i*Mathf.Tau/7;
                        var p=a.RingPoint(hit,.55f,angle);
                        var q=a.RingPoint(hit,1.34f,angle+.10f);
                        a.Brush(p,q,.061f,0,Steel,Ice,.03f+i*.012f,.74f);
                    }
                }
                break;
            }
            case "Great Voice":
            {
                // The Roar: open compression fronts visibly spread outward
                // like sound. Not a Cero beam, shock field or new knockback.
                int n=release?3:finale?5:3;
                for(int i=0;i<n;i++)
                {
                    float u=(i+1f)/n;
                    float r=release?.35f+u*1.08f:radial?.35f+reach*u*.70f:.28f+1.35f*u;
                    var p=release?Vector3.Zero:radial?a.P(0,-.82f,0):a.Along(length*u);
                    int samples=24;
                    for(int j=0;j<samples;j++)
                    {
                        float x=(j+.5f)*Mathf.Tau/samples,y=x+Mathf.Tau/samples;
                        var l=radial?a.FloorPoint(p,r,x):a.RingPoint(p,r,x);
                        var q=radial?a.FloorPoint(p,r,y):a.RingPoint(p,r,y);
                        // Deliberate alternating breaks keep it an open wave.
                        if(j%4==3)continue;
                        a.Brush(l,q,.044f,.044f,Plum,Violet,-.04f+i*.025f,.69f);
                        a.Ribbon(l+(p-l)*.11f,q+(p-q)*.11f,.018f,.018f,White,
                            .015f+i*.025f,.73f);
                    }
                }
                break;
            }
            case "Gorge":
            {
                // Liltotto's Glutton: one great opposing-jaw silhouette.
                // Not Aaroniero's multi-mask ingestion / borrowed powers.
                float w=release?1.30f:finale?1.48f:.73f;
                float h=release?1.16f:finale?1.23f:.69f;
                OpenMaw(a,c,w,h,release||finale?9:5,-.04f);
                if(radial)
                    for(int i=0;i<10;i++)
                    {
                        float t=i*Mathf.Tau/10;
                        var p=a.FloorPoint(a.P(0,-.84f,0),reach*.78f,t);
                        var q=a.FloorPoint(a.P(0,-.84f,0),reach*.35f,t);
                        a.Brush(p,q,.039f,0,Plum,Gold,.04f+i*.016f,.77f);
                    }
                if(!release&&!radial)a.Brush(Vector3.Zero,hit,.061f,.028f,Plum,Violet,-.04f,.53f);
                break;
            }
            case "Kill Tally":
            {
                // Overkill motif: tally-shaped light cuts, never a count of
                // kills actually performed, extra targets, damage or score.
                int n=release?4:finale?6:3;
                float s=release?1.20f:finale?1.12f:.78f;
                var center=release?Vector3.Zero:hit;
                for(int i=0;i<n;i++)
                {
                    float x=(i-(n-1)*.5f)*.25f*s;
                    var p=center+a.P(x-.06f,.48f*s,0);
                    var q=center+a.P(x+.11f,-.47f*s,0);
                    SpeedCut(a,p,q,.087f*s,i%2==0?Gold:Ivory,-.04f+i*.016f);
                }
                if(finale||release)
                    a.Brush(center+a.P(-.83f*s,-.12f,0),center+a.P(.83f*s,.12f,0),
                        .048f,.048f,Maroon,White,.08f,.76f);
                if(finale)a.Brush(Vector3.Zero,hit,.060f,.014f,Maroon,Gold,-.04f,.49f);
                break;
            }
            case "Blind Seam":
            {
                // Underbelly: angular reading grid with one isolated gap.
                // No actual scan through walls, energy weakness or paralysis.
                float s=release?1.35f:finale?1.31f:.76f;
                var center=release?Vector3.Zero:hit;
                int n=release||finale?5:3;
                for(int i=0;i<n;i++)
                {
                    float x=(i-(n-1)*.5f)*.32f*s;
                    // Deliberate offset gap in one of each pair of rails.
                    float gap=.08f+.08f*(i%3);
                    var p=center+a.P(x,-.61f*s,0);
                    var q=center+a.P(x,-gap*s,0);
                    var r=center+a.P(x,(gap+.09f)*s,0);
                    var t=center+a.P(x,.61f*s,0);
                    a.Brush(p,q,.035f,.026f,Steel,Ice,-.04f+i*.010f,.71f);
                    a.Brush(r,t,.026f,.035f,Steel,White,-.04f+i*.010f,.71f);
                    if(i<n-1)
                        a.Ribbon(q,q+a.P(.32f*s,-.025f,0),.016f,.016f,Violet,.04f,.72f);
                }
                // One diagonal fault focuses the pattern without replacing
                // the game's existing footprint or pointing at an actual weakness.
                a.Brush(center+a.P(-.74f*s,-.31f*s,0),center+a.P(.74f*s,.32f*s,0),
                    .048f,.028f,Plum,Gold,.05f,.77f);
                if(!release)a.Brush(Vector3.Zero,hit,.041f,0,Steel,White,-.04f,.52f);
                break;
            }
        }
        a.Play(parent,"AQClassic_"+name.Replace(" ","")+"_"+id,from+Vector3.Up*1.10f,
            c,Vector3.Zero,duration,peak?.16f:.12f);
    }
}
