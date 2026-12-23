using Godot;

namespace Adventure;

/// <summary>Original signatures for the next Arrancar/Quincy cohort. Only
/// presentation: no status, targeting, projectiles, summons or time changes.
/// Released form and all cast footprints are still owned by the Expedition.</summary>
internal static class AQSecondarySignatures
{
    internal static bool Has(int form,string? key)=>(form switch
    {
        5=>key is "Eight Ribbons" or "Glass Hunger" or "Anger Engine" or
            "Briar Queen" or "Skull Orchard" or "Fire Eater",
        2=>key is "Dread Briar" or "Cinder Finger" or "Closed Cell" or
            "Bent Arrow" or "Blood Marionette" or "Giant Heart",
        _=>false
    }) || AQSupplementalSignatures.Has(form,key) || AQLineageSignatures.Has(form,key) || AQClassicSignatures.Has(form,key) || AQFinalSignatures.Has(form,key);
    internal static readonly string[] ArrancarKeys=
        ["Eight Ribbons","Glass Hunger","Anger Engine","Briar Queen","Skull Orchard","Fire Eater",
        .. AQSupplementalSignatures.ArrancarKeys,.. AQLineageSignatures.ArrancarKeys,.. AQClassicSignatures.ArrancarKeys,.. AQFinalSignatures.ArrancarKeys];
    internal static readonly string[] QuincyKeys=
        ["Dread Briar","Cinder Finger","Closed Cell","Bent Arrow","Blood Marionette","Giant Heart",
        .. AQSupplementalSignatures.QuincyKeys,.. AQLineageSignatures.QuincyKeys,.. AQClassicSignatures.QuincyKeys,.. AQFinalSignatures.QuincyKeys];

    static readonly Color Ink=AQInk.Ink,White=AQInk.White;
    static readonly Color Lilac=new("b786de"), Violet=new("59376c"), Rose=new("fb81b5"), Briar=new("407052");
    static readonly Color Bone=new("d2cbb2"), Gold=new("e9c67d"), Flame=new("ff7437"), Cinder=new("842033");
    static readonly Color Cyan=new("79dcff"), Steel=new("294d89"), Red=new("c32e4c"), Blood=new("4b152d");

    static void Gem(AQInk.Drawing a,Vector3 c,float w,float h,Color tone,float born=-.04f,float end=.78f)
    {
        var top=c+a.P(0,h,0); var left=c+a.P(-w,0,0);
        var right=c+a.P(w,0,0); var bottom=c+a.P(0,-h,0);
        a.Tri(top,left,bottom,AQInk.Alpha(Ink,.88f),born,end);
        a.Tri(top,bottom,right,tone,born,end);
        a.Brush(top,right,.018f,.026f,Ink,White,born,end);
        a.Brush(left,bottom,.018f,0,Ink,tone,born,end);
    }

    // A faceted rose petal with a pointed silhouette, never a solid opaque disk.
    static void Petal(AQInk.Drawing a,Vector3 c,float r,float angle,Color tone,float born)
    {
        var p=a.RingPoint(c,r,angle);
        var stem=a.RingPoint(c,r*.18f,angle);
        var left=a.RingPoint(c,r*.70f,angle-.31f);
        var right=a.RingPoint(c,r*.70f,angle+.31f);
        a.Quad(stem,left,p,right,AQInk.Alpha(tone,.80f),born,.81f);
        a.Brush(stem,p,.023f,0,Ink,White,born,.67f);
        a.Ribbon(left,p,.016f,0,White,born,.73f);
    }

    static void Mask(AQInk.Drawing a,Vector3 c,float s,float born)
    {
        // Hard bone silhouette with two inset dark eye cuts and a narrow jaw.
        Vector3 P(float x,float y)=>c+a.P(x*s,y*s,0);
        a.Quad(P(-.5f,.22f),P(-.29f,.52f),P(.29f,.52f),P(.5f,.22f),Bone,born,.81f);
        a.Quad(P(-.5f,.22f),P(.5f,.22f),P(.30f,-.28f),P(-.30f,-.28f),Bone,born,.81f);
        a.Quad(P(-.30f,-.28f),P(.30f,-.28f),P(.19f,-.48f),P(-.19f,-.48f),Gold,born,.81f);
        for(int k=-1;k<=1;k+=2)
        {
            a.Tri(P(k*.39f,.16f),P(k*.06f,.06f),P(k*.20f,-.07f),Ink,born,.81f);
            a.Ribbon(P(k*.16f,-.30f),P(k*.16f,-.43f),.014f,.014f,Ink,born,.81f);
        }
    }

    static void Thorn(AQInk.Drawing a,Vector3 heel,Vector3 tip,float bend,Color tone,float born)
    {
        var elbow=heel.Lerp(tip,.44f)+a.P(bend,.23f,0);
        a.Brush(heel,elbow,.045f,.071f,Ink,tone,born,.70f);
        a.Brush(elbow,tip,.070f,0,Ink,tone,born+.028f,.79f);
        a.Tri(elbow,elbow+a.P(bend*.48f,-.23f,.04f),elbow.Lerp(tip,.23f),
            AQInk.Alpha(tone,.92f),born+.03f,.76f);
    }

    static void Blade(AQInk.Drawing a,Vector3 start,Vector3 tip,float width,Color tone,float born)
    {
        var shoulder=start.Lerp(tip,.23f);
        var ridge=start.Lerp(tip,.84f);
        a.Brush(start,shoulder,width*.21f,width,Ink,tone,born,.57f);
        a.Brush(shoulder,ridge,width,width*.71f,Ink,tone,born,.62f);
        a.Brush(ridge,tip,width*.71f,0,Ink,White,born,.65f);
        a.Ribbon(shoulder,tip,.10f*width,0,White,born,.54f);
    }

    internal static void Draw(Node3D parent,int form,string name,Vector3 from,Vector3 to,
        Vector3 forward,Vector3 cameraForward,float radius,int id,bool peak)
    {
        if(id is not (0 or 11 or 12)||!Has(form,name))return;
        if(AQSupplementalSignatures.Has(form,name))
        {
            AQSupplementalSignatures.Draw(parent,form,name,from,to,forward,cameraForward,radius,id,peak);
            return;
        }
        if(AQLineageSignatures.Has(form,name))
        {
            AQLineageSignatures.Draw(parent,form,name,from,to,forward,cameraForward,radius,id,peak);
            return;
        }
        if(AQClassicSignatures.Has(form,name))
        {
            AQClassicSignatures.Draw(parent,form,name,from,to,forward,cameraForward,radius,id,peak);
            return;
        }
        if(AQFinalSignatures.Has(form,name))
        {
            AQFinalSignatures.Draw(parent,form,name,from,to,forward,cameraForward,radius,id,peak);
            return;
        }
        bool release=id==0,finale=id==12;
        var span=to-from;
        var direction=release||span.LengthSquared()<.001f?forward:span;
        float length=release?0:Mathf.Clamp(span.Length(),.45f,20f);
        bool radial=radius>0&&!release;
        float reach=radial?Mathf.Clamp(radius,1f,6.5f):length;
        using var a=new AQInk.Drawing(direction,cameraForward);
        var hit=a.Along(length);
        var center=release||radial?Vector3.Zero:hit;
        float duration=release?.85f:finale?.84f:.59f;
        // Only the already-authored sweep range informs a caster-centered
        // radial effect. Other area details keep their original footprint FX.
        switch(name)
        {
            case "Eight Ribbons":
            {
                // Trepadora: eight articulated tapering arm traces. The opener
                // fans toward the target; the finisher circles the actual sweep.
                int n=release||finale?8:4;
                for(int i=0;i<n;i++)
                {
                    float angle=(i+.25f)*Mathf.Tau/n;
                    float sign=i%2==0?1:-1;
                    var basePoint=a.RingPoint(Vector3.Zero,.32f,angle);
                    var last=basePoint;
                    for(int k=1;k<=7;k++)
                    {
                        float t=k/7f;
                        float wave=Mathf.Sin(t*Mathf.Pi)*sign;
                        var next=release?a.RingPoint(Vector3.Zero,.42f+t*1.43f,angle+wave*.38f)+a.Along(-.53f+t*.38f):
                            radial?a.FloorPoint(a.P(0,-.68f+.84f*Mathf.Sin(t*Mathf.Pi),0),reach*t*.83f,angle+wave*.48f):
                            a.P(Mathf.Cos(angle)*(.67f*Mathf.Sin(t*Mathf.Pi)+.18f*t),
                                Mathf.Sin(angle)*(.85f*Mathf.Sin(t*Mathf.Pi)+.16f*t),length*t);
                        a.Brush(last,next,.085f*(1-.66f*(k-1)/7f),k==7?0:.085f*(1-.66f*t),Violet,Lilac,
                            -.04f+i*.009f+k*.008f,.72f+i*.012f);
                        last=next;
                    }
                    if(!release)a.Burst(last,.36f,White,3,.08f,.79f);
                }
                break;
            }
            case "Glass Hunger":
            {
                // Glotoneria: asymmetric dark maws and drawn-in hollow masks.
                // Abstract ingestion trails, not copied imagery or extra healing.
                int n=release||finale?5:3;
                float d=release?1.25f:radial?reach*.77f:1.05f;
                for(int i=0;i<n;i++)
                {
                    float angle=i*Mathf.Tau/n;
                    var rim=radial?a.FloorPoint(a.P(0,-.36f,0),d,angle):a.RingPoint(center,d,angle);
                    var c=center+(rim-center)*.52f;
                    var start=rim+a.P(0,.26f,0);
                    var lower=c+a.P(0,-.54f,0);
                    var upper=c+a.P(0,.46f,0);
                    float s=finale?.52f:.36f;
                    a.Tri(start,upper,c+a.P(s,-.04f,0),Ink,-.04f,.66f);
                    a.Tri(start,lower,c+a.P(-s,-.04f,0),Violet,-.04f,.66f);
                    a.Brush(start,upper,.062f,.04f,Ink,Lilac,-.04f,.64f);
                    a.Brush(lower,start,.044f,.062f,Ink,Bone,-.04f,.64f);
                    Mask(a,c,s,.04f+i*.025f);
                    a.Brush(rim,center,.038f,0,Violet,White,.05f+i*.016f,.79f);
                }
                if(!release&&!radial)a.Brush(Vector3.Zero,hit,.09f,.02f,Ink,Violet);
                break;
            }
            case "Anger Engine":
            {
                // Ira motif: oversized faceted fist and split ground pressure,
                // not a beam and not a claim of gameplay size escalation.
                float s=release?1.1f:finale?1.50f:.78f;
                Vector3 c=release?Vector3.Zero:hit;
                Vector3 P(float x,float y)=>c+a.P(x*s,y*s,0);
                a.Quad(P(-.55f,-.55f),P(.55f,-.55f),P(.70f,.08f),P(-.70f,.08f),
                    AQInk.Alpha(Cinder,.86f),-.04f,.60f);
                for(int i=0;i<4;i++)
                {
                    float x=(i-1.5f)*.34f;
                    a.Quad(P(x-.15f,.03f),P(x+.15f,.03f),P(x+.14f,.44f),P(x-.13f,.54f),
                        Flame,-.04f+i*.008f,.58f);
                    a.Ribbon(P(x-.12f,.49f),P(x+.15f,.43f),.027f,.032f,Gold,-.04f,.63f);
                }
                a.Brush(P(-.55f,-.55f),P(-.70f,.08f),.052f,.05f,Ink,Gold);
                a.Brush(P(.55f,-.55f),P(.70f,.08f),.052f,.05f,Ink,Gold);
                int n=release||finale?10:5;
                for(int i=0;i<n;i++)
                {
                    float angle=i*Mathf.Tau/n;
                    var v=a.FloorPoint(c+a.P(0,-.92f,0),s*(.72f+.12f*AQInk.Seed(i)),angle);
                    var w=a.FloorPoint(c+a.P(0,-.92f,0),s*(1.60f+.39f*AQInk.Seed(i+3)),angle+.14f);
                    var m=v.Lerp(w,.45f)+a.P(.13f,.12f,0);
                    a.Brush(v,m,.05f,.075f,Ink,Flame,.015f,.64f);
                    a.Brush(m,w,.075f,0,Ink,Gold,.035f,.74f);
                }
                if(!release)a.Burst(c,s*1.2f,Flame,9,.01f,.67f);
                break;
            }
            case "Briar Queen":
            {
                // Reina de Rosas: crossed thorned stalks and a rose rosette.
                // The rose itself is an original graphic, not a named ability.
                var c=release?Vector3.Zero:hit;
                float s=release?1.45f:finale?1.68f:.91f;
                int n=release||finale?9:5;
                for(int i=0;i<n;i++)
                {
                    float angle=i*Mathf.Tau/n;
                    Petal(a,c,s,angle,Rose,-.04f+i*.013f);
                    if(finale||release)Petal(a,c,s*.61f,angle+.32f,new Color("cf366e"),.02f+i*.012f);
                    var stem=release?a.P(0,-.95f,0):a.P(0,-.69f,0);
                    var edge=a.RingPoint(c,s*.91f,angle);
                    Thorn(a,stem,edge,(i%2==0?.49f:-.49f),Briar,-.04f+i*.011f);
                }
                break;
            }
            case "Skull Orchard":
            {
                // Arbol-inspired branching bone and calavera emblems, never
                // a real summon or a new damage-producing entity.
                int n=release||finale?7:3;
                float d=release?1.3f:radial?reach*.80f:.76f;
                for(int i=0;i<n;i++)
                {
                    float angle=i*Mathf.Tau/n;
                    var basePoint=radial?a.FloorPoint(a.P(0,-.87f,0),d*.54f,angle):
                        a.RingPoint(center,d*.46f,angle)+a.P(0,-.68f,0);
                    var end=radial?a.FloorPoint(a.P(0,.33f,0),d,angle):
                        a.RingPoint(center,d,angle)+a.P(0,.24f,0);
                    var node=basePoint.Lerp(end,.48f)+a.P((i%2==0?.13f:-.13f),.31f,0);
                    a.Brush(basePoint,node,.10f,.062f,Ink,Bone,-.04f+i*.015f,.67f);
                    a.Brush(node,end,.062f,.025f,Ink,Gold,.02f+i*.012f,.76f);
                    Mask(a,end,finale?.49f:.36f,.05f+i*.018f);
                }
                if(!release&&!radial)a.Brush(Vector3.Zero,hit,.052f,.023f,Ink,Bone);
                break;
            }
            case "Fire Eater":
            {
                // Extinguir: inward squeezed embers at source, followed by
                // serrated flame tongues moving to the authored target.
                int n=release||finale?9:5;
                for(int i=0;i<n;i++)
                {
                    float angle=i*Mathf.Tau/n;
                    var rim=a.RingPoint(Vector3.Zero,release?1.4f:.72f,angle);
                    a.Brush(rim,rim*.18f,.047f,.01f,Cinder,Gold,-.04f,.34f,AQInk.Motion.Compression);
                    var tail=release?rim:a.P(Mathf.Cos(angle)*.52f,Mathf.Sin(angle)*.52f,0);
                    var tip=release?a.RingPoint(Vector3.Zero,1.8f,angle)+a.Along(-.29f):
                        hit+a.P(Mathf.Cos(angle)*.19f,Mathf.Sin(angle)*.19f,0);
                    var bend=tail.Lerp(tip,.61f)+a.P(Mathf.Sin(angle)*.31f,.28f,0);
                    a.Brush(tail,bend,.035f,.13f,Cinder,Flame,.02f+i*.010f,.64f);
                    a.Brush(bend,tip,.13f,0,Ink,Gold,.035f+i*.010f,.70f);
                }
                break;
            }
            case "Dread Briar":
            {
                // Fear imagery: hooked black thorns and fine cold tear strokes.
                // This is visual pressure, not any change to enemy psychology.
                int n=release||finale?9:3;
                float s=release?1.5f:finale?1.22f:.56f;
                for(int i=0;i<n;i++)
                {
                    float angle=i*Mathf.Tau/n;
                    var tip=a.RingPoint(center,s*.31f,angle);
                    var tail=release?a.RingPoint(center,s,angle):
                        a.P(Mathf.Cos(angle)*s*.70f,Mathf.Sin(angle)*s*.70f,0);
                    Thorn(a,tail,tip,(i%2==0?.22f:-.22f),new Color("75548f"),-.04f+i*.012f);
                    var tear=a.RingPoint(center,s*.89f,angle);
                    a.Brush(tear,tear+a.P(0,-.39f,0),.026f,0,Ink,Lilac,.04f+i*.013f,.81f);
                }
                Gem(a,center,.21f,.52f,Violet,.02f);
                break;
            }
            case "Cinder Finger":
            {
                // Bazz-B: one finger jet versus five long, separately tapered
                // burner traces. No cylinders, damage multipliers or new shots.
                int n=release||finale?5:1;
                float d=release?1.53f:length;
                for(int i=0;i<n;i++)
                {
                    float x=(i-(n-1)*.5f)*(release?.45f:.30f);
                    var tail=a.P(x,-.22f,0);
                    var tip=release?a.P(x*1.6f,1.30f,-.25f):a.P(x*.27f,.06f,d);
                    var knee=tail.Lerp(tip,.33f)+a.P((i%2==0?.13f:-.13f),.13f,0);
                    a.Brush(tail,knee,.115f,.17f,Cinder,Flame,-.04f+i*.012f,.54f);
                    a.Brush(knee,tip,.17f,0,Cinder,Gold,-.04f+i*.012f,.65f);
                    a.Ribbon(knee,tip,.049f,0,White,.015f+i*.012f,.50f);
                    for(int k=0;k<3;k++)
                    {
                        var p=tail.Lerp(tip,(k+1)/4f)+a.P(.13f,.11f,0);
                        a.Tri(p,p+a.P(.14f,.12f,.07f),p+a.P(.19f,-.09f,.13f),Flame,.03f+i*.010f,.74f);
                    }
                }
                if(!release)a.Burst(hit,finale?1.45f:.66f,Flame,finale?9:5,.04f,.72f);
                break;
            }
            case "Closed Cell":
            {
                // Jail: a sparse faceted prison with precisely delineated
                // light bars and no solid opacity or actual trapping volume.
                int n=release||finale?8:4;
                float r=release?1.20f:radial?reach*.82f:.83f;
                float h=release||finale?1.65f:1.15f;
                var c=release||radial?a.P(0,-.90f,0):center+a.P(0,-.85f,0);
                for(int i=0;i<n;i++)
                {
                    float angle=(i+.5f)*Mathf.Tau/n;
                    var basePoint=a.FloorPoint(c,r,angle);
                    var next=a.FloorPoint(c,r,angle+Mathf.Tau/n);
                    var top=basePoint+a.P(0,h,0);var topNext=next+a.P(0,h,0);
                    a.Brush(basePoint,top,.045f,.058f,Steel,Cyan,-.04f+i*.009f,.74f);
                    a.Brush(basePoint,next,.024f,.024f,Steel,Cyan,.02f,.69f);
                    a.Brush(top,topNext,.035f,.035f,Steel,White,.04f,.71f);
                    a.Brush(top,c+a.P(0,h+.48f,0),.023f,0,Steel,Cyan,.06f,.78f);
                }
                if(!release&&!radial)a.Arrow(0,0,0,length,.055f,Steel,White);
                break;
            }
            case "Bent Arrow":
            {
                // Wind Schrift: interrupted lines curl around the target axis
                // and reunite. Cosmetic refraction, no redirect of real hits.
                int n=release||finale?4:2;
                for(int i=0;i<n;i++)
                {
                    float sign=i%2==0?1:-1;
                    float offset=.40f+.19f*(i/2);
                    var last=a.P(sign*offset,0,0);
                    for(int k=1;k<=14;k++)
                    {
                        float t=k/14f;
                        var next=release?a.P(sign*(offset+Mathf.Sin(t*Mathf.Pi)*.72f),t*1.2f-.4f,-.37f):
                            a.P(sign*(offset+Mathf.Sin(t*Mathf.Pi)*.80f)*(1-t),
                                .32f*Mathf.Sin(t*Mathf.Pi*2+i),length*t);
                        a.Brush(last,next,.039f,k==14?0:.038f,Steel,i%2==0?White:Cyan,
                            -.04f+k*.010f,.76f);
                        last=next;
                    }
                }
                break;
            }
            case "Blood Marionette":
            {
                // Zombie: red spirit-tether glyphs and hollow silhouettes, no
                // wounds, graphic fluids, resurrection or ally spawn.
                int n=release||finale?7:3;
                float r=release?1.3f:radial?reach*.85f:.94f;
                for(int i=0;i<n;i++)
                {
                    float angle=i*Mathf.Tau/n;
                    var c=radial?a.FloorPoint(a.P(0,-.25f,0),r,angle):
                        a.RingPoint(center,r,angle);
                    var anchor=a.P(Mathf.Cos(angle)*.27f,.78f,0);
                    var knot=anchor.Lerp(c,.52f)+a.P(0,.35f,0);
                    a.Brush(anchor,knot,.033f,.021f,Blood,Red,-.04f+i*.014f,.71f);
                    a.Brush(knot,c,.021f,.015f,Blood,Red,.04f+i*.013f,.81f);
                    Gem(a,c,.17f,.27f,Red,.06f+i*.018f,.79f);
                    // Angular shoulders and a hollow head form a puppet mark.
                    a.Brush(c+a.P(-.35f,-.38f,0),c+a.P(0,-.19f,0),.023f,.03f,Blood,White,.07f,.78f);
                    a.Brush(c+a.P(.35f,-.38f,0),c+a.P(0,-.19f,0),.023f,.03f,Blood,White,.07f,.78f);
                }
                break;
            }
            case "Giant Heart":
            {
                // Miracle's growth motif: an expanding winged helm/cross and
                // oversized sword imprint. No new body size or bonus damage.
                float r=release?1.45f:finale?1.74f:1.04f;
                var c=(release||radial?Vector3.Zero:hit)+a.P(0,.14f,0);
                Gem(a,c,r*.30f,r*.56f,Gold,-.04f,.77f);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    for(int i=0;i<(finale||release?5:3);i++)
                    {
                        float x=(.28f+.14f*i)*r;
                        var basePoint=c+a.P(sign*x,.19f*r,0);
                        var tip=c+a.P(sign*r*(.70f+.115f*i),r*(.56f+.16f*i),-.06f);
                        a.Brush(basePoint,tip,.090f,0,Steel,White,-.04f+i*.010f,.73f);
                    }
                }
                Blade(a,c+a.P(0,-.76f*r,0),c+a.P(0,1.34f*r,0),.12f*r,Gold,-.04f);
                a.Brush(c+a.P(-.31f*r,-.35f*r,0),c+a.P(.31f*r,-.35f*r,0),
                    .065f*r,.065f*r,Steel,White,-.04f,.72f);
                if(radial)
                    for(int i=0;i<8;i++)
                    {
                        float angle=i*Mathf.Tau/8;
                        var p=a.FloorPoint(a.P(0,-.92f,0),reach*.39f,angle);
                        var q=a.FloorPoint(a.P(0,-.92f,0),reach*.81f,angle);
                        a.Brush(p,q,.042f,0,Steel,Gold,.02f+i*.012f,.71f);
                    }
                break;
            }
        }

        // No custom damage clock or secondary particle nodes. Activate only
        // from existing release/cast hooks and leave every impact footprint in place.
        a.Play(parent,"AQSecondary_"+name.Replace(" ","")+"_"+id,from+Vector3.Up*1.10f,
            center,Vector3.Zero,duration,peak?.16f:.12f);
    }
}
