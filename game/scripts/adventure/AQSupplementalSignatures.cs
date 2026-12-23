using Godot;

namespace Adventure;

/// <summary>Third Arrancar/Quincy art wave. Authored identities use distinct
/// silhouettes and local timing, but never change mechanics or own hit tests.</summary>
internal static class AQSupplementalSignatures
{
    internal static readonly string[] ArrancarKeys=
        ["Rain Shark","Sky Panther","Windmill","Wing Sickle","Chimera Heart","Exile Box"];
    internal static readonly string[] QuincyKeys=
        ["Nerve Tree","Dose Measure","Ring Hero","Halo Engine","Blue Veins","Hollow Medal"];
    internal static bool Has(int form,string? key)=>form switch
    {
        5=>key is "Rain Shark" or "Sky Panther" or "Windmill" or "Wing Sickle" or "Chimera Heart" or "Exile Box",
        2=>key is "Nerve Tree" or "Dose Measure" or "Ring Hero" or "Halo Engine" or "Blue Veins" or "Hollow Medal",
        _=>false
    };

    static readonly Color Ink=AQInk.Ink, White=AQInk.White;
    static readonly Color Ice=new("76e9ff"), Wave=new("268bb9"), Deep=new("153d68");
    static readonly Color Bone=new("efdfbe"), Gold=new("e4c16e"), Violet=new("b6a0ed"), Plum=new("552c69");
    static readonly Color Ruby=new("cb3c57"), Oxblood=new("5c2036"), Reishi=new("6e94ed"), Steel=new("283d78");

    static void WaterDrop(AQInk.Drawing a,Vector3 heel,Vector3 tip,float width,float born)
    {
        // Long, angular convex drop: navy underside, clear cyan sides and
        // bright narrow crown. Different from Tiburon's wide moving sheet.
        var c=heel.Lerp(tip,.37f);
        var l=c+a.P(-width,0,0);var r=c+a.P(width,0,0);
        var crest=c+a.P(0,width*.56f,0);
        a.Tri(heel,l,tip,Deep,born,.65f);
        a.Tri(heel,tip,r,Wave,born,.65f);
        a.Tri(heel,crest,tip,Ice,born,.60f);
        a.Brush(l,tip,width*.10f,0,Deep,White,born+.02f,.64f);
    }

    static void BoneDart(AQInk.Drawing a,Vector3 heel,Vector3 tip,float w,float born)
    {
        // Thick, swept ivory spike with three faces, no ordinary bow arrow fletching.
        var neck=heel.Lerp(tip,.54f);
        var l=neck+a.P(-w,0,0);var r=neck+a.P(w,0,0);
        var crest=neck+a.P(0,w*.72f,0);
        a.Tri(heel,l,tip,new Color("827f8f"),born,.66f);
        a.Tri(heel,r,tip,Bone,born,.66f);
        a.Tri(heel,crest,r,White,born,.57f);
        a.Tri(crest,tip,r,Gold,born,.60f);
        a.Ribbon(crest,tip,w*.07f,0,White,born,.60f);
    }

    static void Feather(AQInk.Drawing a,Vector3 root,Vector3 tip,float side,float scale,float born)
    {
        // Closed, thin curved knife-feather with a hard pale blade edge.
        var elbow=root.Lerp(tip,.42f)+a.P(side*scale*.56f,scale*.25f,0);
        var tipBase=root.Lerp(tip,.79f)+a.P(side*scale*.31f,0,0);
        var rear=elbow+a.P(side*scale*.24f,-scale*.18f,0);
        a.Quad(root,elbow,tip,rear,Plum,born,.67f);
        a.Tri(elbow,tipBase,tip,Bone,born,.63f);
        a.Tri(rear,tip,tipBase,White,born,.61f);
        a.Brush(elbow,tipBase,.035f*scale,.02f*scale,Ink,Violet,born,.74f);
        a.Brush(tipBase,tip,.02f*scale,0,Ink,White,born,.73f);
    }

    static void Star(AQInk.Drawing a,Vector3 c,float radius,float born)
    {
        // Thick angular five-point impact mark, not a filled HUD icon.
        for(int i=0;i<10;i++)
        {
            float x=Mathf.Pi*.5f+i*Mathf.Pi/5;
            float y=x+Mathf.Pi/5;
            var p=a.RingPoint(c,radius*(i%2==0?1f:.43f),x);
            var q=a.RingPoint(c,radius*(i%2==0?.43f:1f),y);
            var ip=c+(p-c)*.84f;var iq=c+(q-c)*.84f;
            a.Quad(p,q,iq,ip,Gold,born,.71f);
            a.Ribbon(ip,iq,.019f,.019f,White,born,.63f);
        }
    }

    static void Fuse(AQInk.Drawing a,Vector3 c,float r,float born,Color tone,Color edge)
    {
        // Open four-sided gauge bead, with diagonal measurement hatch.
        var l=c+a.P(-r,0,0);var t=c+a.P(0,r,0);
        var rr=c+a.P(r,0,0);var b=c+a.P(0,-r,0);
        a.Brush(l,t,.033f,.035f,edge,tone,born,.78f);
        a.Brush(t,rr,.035f,.033f,edge,tone,born,.78f);
        a.Brush(rr,b,.033f,.033f,edge,tone,born,.78f);
        a.Brush(b,l,.033f,.033f,edge,tone,born,.78f);
        a.Ribbon(c+a.P(-r*.47f,-r*.39f,0),c+a.P(r*.47f,r*.39f,0),.020f,.020f,White,born+.03f,.69f);
    }

    static void Cube(AQInk.Drawing a,Vector3 c,float s,float born,Color tone)
    {
        var corners=new Vector3[8];
        for(int i=0;i<8;i++)
            corners[i]=c+a.P((i&1)==0?-s:s,(i&2)==0?-s:s,(i&4)==0?-s:s);
        for(int i=0;i<8;i++)
            for(int bit=1;bit<=4;bit*=2)
                if((i&bit)==0)a.Brush(corners[i],corners[i|bit],.047f,.047f,Ink,tone,born,.74f);
        // Two dark crossing plane creases suggest a sealed dimensional space,
        // but preserve transparency and do not create a solid wall.
        a.Brush(corners[0],corners[7],.032f,.028f,Ink,Gold,born+.03f,.65f);
        a.Brush(corners[3],corners[4],.032f,.028f,Ink,White,born+.03f,.65f);
    }

    internal static void Draw(Node3D parent,int form,string name,Vector3 from,Vector3 to,
        Vector3 forward,Vector3 cameraForward,float radius,int id,bool peak)
    {
        if(id is not (0 or 11 or 12)||!Has(form,name))return;
        if(name=="Rain Shark" && id is (11 or 12))
        {
            var school=SchoolCatalog.Routes[5].First(x=>x.Name==name);
            RainSharkWaterArt.Draw(parent,from,to,forward,id,id==11?school.Starter.Range:school.Finale.Range,peak);
            return;
        }
        bool release=id==0,finale=id==12,radial=radius>0&&!release;
        var span=to-from;
        var axis=release||span.LengthSquared()<.001f?forward:span;
        float length=release?0:Mathf.Clamp(span.Length(),.45f,20f);
        float reach=radial?Mathf.Clamp(radius,1f,6.5f):length;
        using var a=new AQInk.Drawing(axis,cameraForward);
        var hit=a.Along(length);
        var c=release||radial?Vector3.Zero:hit;
        float duration=release?.85f:finale?.88f:.62f;

        switch(name)
        {
            case "Rain Shark":
            {
                // La Gota variant: separate faceted descending water drops
                // rather than the Flood Shark crest. No extra projectile hits.
                int n=release?6:finale?9:3;
                for(int i=0;i<n;i++)
                {
                    float x=(i-(n-1)*.5f)/(n-1);
                    var start=release?a.P(x*2.7f,.86f,0):
                        a.P(x*1.45f,.56f+.28f*AQInk.Seed(i+4),0);
                    var end=release?a.P(x*1.55f,-1.02f,.29f):
                        hit+a.P(x*(finale?1.65f:.46f),-.12f,.13f*AQInk.Seed(i+3));
                    var heel=start.Lerp(end,release?.12f:.18f);
                    WaterDrop(a,heel,end,finale?.18f:.14f,-.04f+i*.012f);
                    if(!release)
                    {
                        var p=end+a.P(0,-.34f,0);
                        a.Ribbon(p,end+a.P(.24f,.15f,.16f),.046f,0,Ice,.05f+i*.009f,.79f);
                        a.Ribbon(p,end+a.P(-.24f,.18f,-.12f),.046f,0,White,.05f+i*.009f,.80f);
                    }
                }
                if(finale)a.Shards(hit,1.34f,Ice,12,.075f,.81f);
                break;
            }
            case "Sky Panther":
            {
                // Pantera's bone-dart variant. No blue claw ribbons, and no
                // change to the existing Fork/Point splash behavior.
                int n=release?6:finale?9:3;
                for(int i=0;i<n;i++)
                {
                    float angle=(i+.5f)*Mathf.Tau/n;
                    var origin=a.RingPoint(Vector3.Zero,finale?.83f:.54f,angle);
                    var end=release?a.RingPoint(Vector3.Zero,1.48f,angle)+a.Along(-.31f):
                        hit+a.P(.18f*Mathf.Cos(angle),.18f*Mathf.Sin(angle),0);
                    var heel=origin.Lerp(end,release?.05f:.26f);
                    BoneDart(a,heel,end,finale?.20f:.14f,-.04f+i*.009f);
                    if(!release)a.Ribbon(origin,heel,.022f,.036f,Ice,-.04f+i*.01f,.54f);
                }
                if(!release)a.Burst(hit,finale?1.33f:.63f,White,finale?9:4,.045f,.77f);
                break;
            }
            case "Windmill":
            {
                // Giralda: two curved wind blades twist up into a local
                // vortex. The authored sweep's radius bounds the outer turns.
                int blades=release||finale?3:2;
                float r=release?1.42f:radial?reach*.82f:.98f;
                float h=release?1.62f:finale?1.84f:.78f;
                for(int j=0;j<blades;j++)
                {
                    float offset=j*Mathf.Tau/blades;
                    var last=c+a.P(0,-.82f,0);
                    const int n=22;
                    for(int i=1;i<=n;i++)
                    {
                        float t=i/(float)n;
                        float angle=offset+t*Mathf.Tau*(finale?1.28f:.83f);
                        float rad=r*(.26f+.74f*Mathf.Sin(t*Mathf.Pi*.72f));
                        var next=a.FloorPoint(c+a.P(0,-.82f+h*t,0),rad,angle);
                        a.Brush(last,next,.080f,i==n?0:.068f,Deep,Ice,-.04f+.11f*t,.72f);
                        var trailing=next+a.P(0,-.17f,0);
                        a.Ribbon(last+a.P(0,-.17f,0),trailing,.022f,.018f,White,.02f+.12f*t,.78f);
                        last=next;
                    }
                }
                break;
            }
            case "Wing Sickle":
            {
                // Golondrina: metallic cutting feather trails follow a
                // scythe-shaped flight path, not a row of arrows.
                int n=release?8:finale?5:2;
                for(int i=0;i<n;i++)
                {
                    float sign=i%2==0?1f:-1f;
                    float row=(i/2)*.16f;
                    var start=a.P(sign*(.28f+row),.32f+row,0);
                    var end=release?a.P(sign*(1.14f+row),-.47f-row*.4f,-.31f):
                        hit+a.P(sign*(.12f+row),-.19f,0);
                    Feather(a,start,end,sign,finale?1.12f:.79f,-.04f+i*.013f);
                    var trail=start.Lerp(end,.43f)+a.P(sign*.49f,.19f,0);
                    a.Brush(start,trail,.025f,.044f,Plum,Violet,.03f+i*.009f,.62f);
                    a.Brush(trail,end,.044f,0,Plum,White,.035f+i*.009f,.71f);
                }
                break;
            }
            case "Chimera Heart":
            {
                // Quimera Parca/Ayon motif: a broad horned shadow with three
                // destructive arcs. This brief imprint is not a summoned actor.
                float s=release?1.38f:finale?1.74f:.91f;
                Vector3 P(float x,float y)=>c+a.P(x*s,y*s,0);
                a.Quad(P(-.65f,-.62f),P(.65f,-.62f),P(.42f,.48f),P(-.42f,.48f),
                    AQInk.Alpha(Oxblood,.64f),-.04f,.51f);
                for(int k=-1;k<=1;k+=2)
                {
                    a.Quad(P(k*.24f,.45f),P(k*.59f,.39f),P(k*.82f,.83f),P(k*.40f,.66f),
                        Bone,-.04f,.62f);
                    a.Tri(P(k*.40f,.66f),P(k*.82f,.83f),P(k*.72f,1.02f),White,-.04f,.61f);
                    a.Tri(P(k*.35f,.16f),P(k*.08f,.12f),P(k*.26f,-.05f),Gold,.015f,.58f);
                }
                int n=release||finale?7:3;
                for(int i=0;i<n;i++)
                {
                    float angle=i*Mathf.Tau/n;
                    var tail=radial?a.FloorPoint(a.P(0,-.74f,0),reach*.11f,angle):P(-.33f,-.32f);
                    var end=radial?a.FloorPoint(a.P(0,-.57f,0),reach*.84f,angle+.19f):
                        a.RingPoint(c,s*.92f,angle);
                    var hinge=tail.Lerp(end,.57f)+a.P(0,.46f,0);
                    a.Brush(tail,hinge,.11f,.15f,Oxblood,Ruby,.03f+i*.011f,.62f);
                    a.Brush(hinge,end,.15f,0,Ink,Bone,.04f+i*.011f,.73f);
                }
                if(finale)a.Burst(c,1.37f,Ruby,10,.06f,.74f);
                break;
            }
            case "Exile Box":
            {
                // Caja de Negacion: nested open cubic silhouettes,
                // unlike the Jail's vertical bars. A seal graphic, not a prison.
                float s=release?1.07f:finale?.95f:.72f;
                Cube(a,c,s,-.04f,Violet);
                Cube(a,c,s*.63f,.035f,White);
                if(release||finale)
                {
                    Cube(a,c,s*1.17f,.08f,Gold);
                    for(int i=0;i<8;i++)
                    {
                        var p=c+a.P((i&1)==0?-s:s,(i&2)==0?-s:s,(i&4)==0?-s:s)*1.31f;
                        a.Brush(p,c,.028f,0,Ink,Gold,.09f+i*.006f,.80f);
                    }
                }
                if(!release)a.Brush(Vector3.Zero,hit,.055f,.023f,Ink,Violet);
                break;
            }
            case "Nerve Tree":
            {
                // Compulsory: a left-hand-like branching spectral imprint
                // with forked tendrils. No actual nerve or movement control.
                int n=release||finale?5:3;
                for(int i=0;i<n;i++)
                {
                    float x=(i-(n-1)*.5f)*.27f;
                    var origin=release?a.P(x,-.58f,0):a.P(x,.25f,0);
                    var middle=release?a.P(x*1.24f,.10f,-.24f):a.P(x*1.72f,.19f,length*.42f);
                    var tip=release?a.P(x*1.61f,.80f+.12f*Mathf.Sin(i),-.24f):
                        hit+a.P(x*1.48f,.22f*Mathf.Sin(i),0);
                    a.Brush(origin,middle,.076f,.055f,Plum,Violet,-.04f+i*.012f,.74f);
                    a.Brush(middle,tip,.055f,.020f,Plum,White,.01f+i*.012f,.82f);
                    for(int j=0;j<(finale?3:2);j++)
                    {
                        var p=middle.Lerp(tip,(j+1)/4f);
                        var q=p+a.P((j%2==0?-.25f:.25f),.22f+.11f*j,.08f);
                        a.Brush(p,q,.020f,.014f,Plum,Violet,.06f+i*.009f,.80f);
                        a.Brush(q,q+a.P((j%2==0?-.23f:.23f),.11f,.07f),.014f,0,Plum,White,.085f+i*.009f,.84f);
                    }
                }
                break;
            }
            case "Dose Measure":
            {
                // Deathdealing: graded diamond beads and measurement ticks.
                // This meter-like art does not simulate poison or exposure.
                int n=release?5:finale?7:3;
                var tone=new Color("b0cb80");var edge=new Color("344b32");
                float spanWidth=release?1.7f:finale?1.25f:.72f;
                var origin=release?a.P(0,-.10f,0):hit;
                for(int i=0;i<n;i++)
                {
                    float x=(i-(n-1)*.5f)/(n-1);
                    var p=origin+a.P(x*spanWidth,.16f+.23f*(i%3),0);
                    float s=.16f+.10f*(i/(float)n);
                    Fuse(a,p,s,-.04f+i*.02f,tone,edge);
                    a.Brush(p+a.P(0,-.30f,0),p+a.P(0,-.43f-.09f*(i%3),0),
                        .021f,.019f,edge,White,.03f,.76f);
                }
                a.Brush(origin+a.P(-spanWidth,-.44f,0),origin+a.P(spanWidth,-.44f,0),
                    .038f,.038f,edge,tone,-.04f,.75f);
                if(!release)
                {
                    var bend=a.P(.14f,.30f,length*.48f);
                    a.Brush(Vector3.Zero,bend,.038f,.054f,edge,tone);
                    a.Brush(bend,hit,.054f,0,edge,White,.03f,.69f);
                }
                break;
            }
            case "Ring Hero":
            {
                // Superstar: chunky five-point strike stamp plus outward
                // action ink speed lines, comic-like but not an on-screen cut-in.
                float s=release?1.49f:finale?1.58f:.91f;
                var center=release||radial?a.P(0,.12f,0):hit;
                Star(a,center,s,-.04f);
                if(release||finale)Star(a,center+a.P(0,.07f,.05f),s*.57f,.045f);
                a.Ring(center,s*.78f,.034f,Gold,.03f,.68f,count:20);
                int n=finale?13:8;
                for(int i=0;i<n;i++)
                {
                    float angle=i*Mathf.Tau/n;
                    var p=radial?a.FloorPoint(a.P(0,-.84f,0),reach*.44f,angle):
                        a.RingPoint(center,s*.92f,angle);
                    var q=radial?a.FloorPoint(a.P(0,-.84f,0),reach*.84f,angle):
                        a.RingPoint(center,s*(1.26f+.18f*AQInk.Seed(i)),angle+.07f);
                    a.Brush(p,q,.056f,0,Oxblood,White,.015f+i*.008f,.74f);
                }
                break;
            }
            case "Halo Engine":
            {
                // Sklaverei's gathered reishi: paired wing banks and a
                // dominant upper halo compress luminous facets toward center.
                int n=release||finale?6:4;
                float scale=release?1.27f:finale?1.05f:.89f;
                var center=a.P(0,.48f,0);
                a.Ring(center,scale*.52f,.054f,White,-.04f,.55f,count:30);
                for(int sign=-1;sign<=1;sign+=2)
                    for(int i=0;i<n;i++)
                    {
                        float u=i/(float)(n-1);
                        var root=center+a.P(sign*scale*.23f,-.31f*u,0);
                        var tip=center+a.P(sign*scale*(.88f+.52f*u),scale*(.55f-1.02f*u),-.19f);
                        var shoulder=root.Lerp(tip,.45f)+a.P(0,.16f,0);
                        a.Tri(root,shoulder,tip,i%2==0?Reishi:Ice,-.04f+i*.013f,.58f);
                        a.Brush(root,shoulder,.064f,.079f,Steel,CyanTone(),-.04f,.65f);
                        a.Brush(shoulder,tip,.079f,0,Steel,White,.03f,.68f);
                        if(radial)
                        {
                            var p=a.FloorPoint(a.P(0,-.84f,0),reach*.81f,(i+.5f)*Mathf.Pi/n*sign);
                            a.Brush(p,center,.032f,0,Steel,Ice,.02f+i*.011f,.74f,AQInk.Motion.Compression);
                        }
                        else if(!release)
                            a.Brush(tip,hit,.047f,0,Steel,Ice,.04f+i*.011f,.70f);
                    }
                break;
            }
            case "Blue Veins":
            {
                // Blut Vene: dense blue branching vein paths outlined inside
                // a chest-like lattice. No new absorption/guard logic.
                float s=release?1.22f:finale?1.54f:.93f;
                var center=release||radial?Vector3.Zero:hit;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var start=center+a.P(0,.68f*s,0);
                    var shoulder=center+a.P(sign*.61f*s,.49f*s,0);
                    var elbow=center+a.P(sign*.79f*s,-.08f*s,0);
                    var hip=center+a.P(sign*.28f*s,-.66f*s,0);
                    a.Brush(start,shoulder,.045f,.060f,Steel,CyanTone(),-.04f,.70f);
                    a.Brush(shoulder,elbow,.060f,.050f,Steel,Ice,-.04f,.72f);
                    a.Brush(elbow,hip,.050f,.035f,Steel,White,-.04f,.74f);
                    var trunk=shoulder.Lerp(hip,.57f);
                    a.Brush(start,trunk,.031f,.048f,Steel,White,.02f,.77f);
                    a.Brush(trunk,hip,.048f,0,Steel,Ice,.05f,.81f);
                    for(int i=0;i<4;i++)
                    {
                        float u=(i+1)/5f;
                        var p=start.Lerp(hip,u);
                        var q=p+a.P(sign*s*(.27f+.06f*i),-.12f*s,0);
                        a.Brush(p,q,.024f,0,Steel,Ice,.035f+i*.02f,.78f);
                    }
                }
                if(radial)
                    for(int i=0;i<12;i++)
                    {
                        float angle=i*Mathf.Tau/12;
                        var p=a.FloorPoint(a.P(0,-.86f,0),reach*.29f,angle);
                        var q=a.FloorPoint(a.P(0,-.86f,0),reach*.82f,angle+.06f);
                        a.Brush(p,q,.028f,0,Steel,Ice,.035f+i*.009f,.76f);
                    }
                break;
            }
            case "Hollow Medal":
            {
                // Medallion motif: black hexagonal crest, four angular catch
                // chains and returning light. No release theft or nullification.
                var center=release?Vector3.Zero:hit;
                float r=release?1.07f:finale?1.22f:.83f;
                a.Ring(center,r,.075f,Ink,-.04f,.68f,count:6);
                a.Ring(center,r*.87f,.043f,White,-.04f,.72f,count:6);
                for(int i=0;i<6;i++)
                {
                    float angle=i*Mathf.Tau/6;
                    var outer=a.RingPoint(center,r*.72f,angle);
                    var inner=a.RingPoint(center,r*.32f,angle+.20f);
                    a.Brush(outer,inner,.047f,.028f,Ink,Reishi,-.04f+i*.018f,.74f);
                }
                for(int i=0;i<4;i++)
                {
                    float angle=i*Mathf.Pi*.5f+Mathf.Pi/4;
                    var p=a.RingPoint(center,r*1.41f,angle);
                    var q=a.RingPoint(center,r*.70f,angle);
                    a.Brush(p,q,.036f,.04f,Ink,White,.03f+i*.016f,.74f);
                    var mid=p.Lerp(q,.52f);
                    Fuse(a,mid,.10f,.065f,Reishi,Ink);
                }
                if(finale)
                {
                    a.Brush(Vector3.Zero,hit,.11f,.054f,Ink,Reishi,-.04f,.51f);
                    a.Ribbon(Vector3.Zero,hit,.041f,.022f,White,-.04f,.44f);
                }
                break;
            }
        }
        a.Play(parent,"AQSupplemental_"+name.Replace(" ","")+"_"+id,from+Vector3.Up*1.10f,
            c,Vector3.Zero,duration,peak?.16f:.12f);
    }

    static Color CyanTone()=>new("69bdf4");
}
