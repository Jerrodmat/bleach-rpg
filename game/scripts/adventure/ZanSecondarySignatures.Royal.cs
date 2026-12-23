using Godot;
using System;

namespace Adventure;

/// <summary>Original presentation for twelve further manga Soul Reaper route keys.
/// No new attacks, collision bodies, release titles, or status logic.</summary>
internal static partial class ZanSecondarySignatures
{
    static bool HasRoyal(string? name)=>name is
        "Violet Plume" or "Sacred Mirror" or "Spiral Pool" or "Scorched Moon" or
        "Black Zenith" or "Storm Cat" or "Bare Steel" or "Golden Baths" or
        "Spirit Orchard" or "Red Salve" or "Iron Globe" or "Sawtooth";

    static void DrawRoyal(Node3D parent,string name,Frame f,Frame floor,
        Vector3 root,Vector3 target,Vector3 view,float reach,float spread,float duration,
        bool activation,bool peak,bool finale)
    {
        switch(name)
        {
            case "Violet Plume": Peacock(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            case "Sacred Mirror": Sacred(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            case "Spiral Pool": Trident(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Scorched Moon": Engetsu(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            case "Black Zenith": Zenith(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            case "Storm Cat": Raiju(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Bare Steel": Sayafushi(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            case "Golden Baths": Baths(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Spirit Orchard": LifeTree(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Red Salve": Salve(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            case "Iron Globe": Flail(parent,f,floor,target,view,spread,duration,activation,peak,finale);break;
            case "Sawtooth": Serration(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            default:
                DrawManga(parent,name,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);
                break;
        }
    }

    // Yumichika: true Shikai's light-draining vines and flowers, rather than
    // claiming a revealed Bankai or adding any new resource transfer.
    static void Peacock(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color green=new("76b6a0"),dark=new("315867"),violet=new("9781d9"),blue=new("8ee9ee");
        using var stems=new Art(f,view);
        int n=peak?7:5;float len=activation?1.9f:reach;
        for(int i=0;i<n;i++)
        {
            float a=i*Tau/n;
            Vector3 P(float t)=>f.P(Mathf.Cos(a+t*2.6f)*(.09f+.41f*Mathf.Sin(t*Mathf.Pi)),.13f+Mathf.Sin(a+t*2.6f)*.27f*Mathf.Sin(t*Mathf.Pi),len*t);
            for(int j=0;j<36;j++)
            {
                float t=j/36f,u=(j+1)/36f,b=.025f+t*.14f;
                stems.Ribbon(P(t),P(u),.024f,.018f,dark,b,.90f);
                stems.Ribbon(P(t)+f.U*.013f,P(u)+f.U*.013f,.008f,.006f,green,b+.018f,.91f);
                if(j%8==1)
                {
                    Vector3 k=P(t),d=f.P(Mathf.Cos(a)*.13f,Mathf.Sin(a)*.13f,.13f);
                    stems.Tri(k,k+d+f.R*.052f,k+d-f.R*.063f,A(green,.86f),b+.02f,.91f);
                }
            }
        }
        Show(parent,stems,root,duration);
        using var blooms=new Art(f,view);
        for(int i=0;i<n;i++)
        {
            float ang=i*Tau/n;
            Vector3 c=f.P(Mathf.Cos(ang)*.48f,Mathf.Sin(ang)*.52f,.05f);
            float s=finale?.24f:.18f;
            // Pointed five-petal crowning flowers around each vine tip.
            for(int j=0;j<5;j++)
            {
                float a=j*Tau/5+ang;
                Vector3 d=f.R*Mathf.Cos(a)+f.U*Mathf.Sin(a),side=f.F.Cross(d);
                blooms.Tri(c+d*s,c+d*s*.16f+side*s*.25f,c+d*s*.16f-side*s*.25f,A(violet,.90f),.22f+i*.032f,.92f,2);
                blooms.Ribbon(c,c+d*s,.012f,.002f,blue,.26f+i*.03f,.92f,2);
            }
            if(finale)blooms.Ribbon(c,c*.26f,.016f,.004f,A(blue,.83f),.50f+i*.018f,.94f,2);
        }
        Show(parent,blooms,target,duration);
    }

    // Nanao's sacred reflecting implement. No additional blocking/reflecting
    // projectile logic; only visual refraction and the existing ward remains.
    static void Sacred(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color silver=new("e9edf2"),gold=new("d3b875"),shade=new("5d6686"),cyan=new("c1e9ef");
        using var blade=new Art(f,view);
        Vector3 c=f.P(0,.23f,.12f),x=f.R*.23f,y=f.U*.59f,z=f.F*.03f;
        blade.Quad(c-x-y,c+x-y,c+x+y,c-x+y,shade,.025f,.89f);
        blade.Quad(c-x*.86f-y*.86f+z,c+x*.86f-y*.86f+z,c+x*.86f+y*.86f+z,c-x*.86f+y*.86f+z,silver,.045f,.91f);
        blade.Tri(c-x*.86f-y*.86f+z,c+x*.86f+y*.86f+z,c-x*.86f+y*.86f+z,A(cyan,.93f),.055f,.92f);
        // Four small finials per long edge read as an ornate mirror sword,
        // not Aizen's shattered illusion field.
        for(int s=-1;s<=1;s+=2)
        for(int j=0;j<4;j++)
        {
            Vector3 p=c+f.P(s*.27f,-.45f+j*.30f,.01f);
            blade.Tri(p+f.R*s*.09f,p-f.U*.06f,p+f.U*.06f,gold,.07f+j*.013f,.92f);
        }
        blade.Ribbon(c-y,c-y-f.U*.27f,.053f,.042f,gold,.025f,.85f);
        if(!activation)
        {
            float len=reach;
            for(int i=0;i<(finale?8:4);i++)
            {
                float angle=i*Tau/(finale?8:4);
                Vector3 s=c+f.P(Mathf.Cos(angle)*.18f,Mathf.Sin(angle)*.28f,.04f);
                Vector3 p=f.P(Mathf.Cos(angle)*.12f,Mathf.Sin(angle)*.12f,len);
                Vector3 kink=s.Lerp(p,.54f)+f.R*Mathf.Cos(angle)*.25f;
                blade.Ribbon(s,kink,.015f,.009f,A(gold,.85f),.12f+i*.025f,.87f);
                blade.Ribbon(kink,p,.014f,.004f,A(i%2==0?silver:cyan,.92f),.19f+i*.025f,.91f);
            }
        }
        Show(parent,blade,root,duration);
        using var halo=new Art(f,view);
        AngularRing(halo,Vector3.Zero,f.R,f.U,peak?.77f:.62f,.032f,A(gold,.88f),.26f,.92f,8,0,Mathf.Pi/8);
        if(!activation)Sparks(halo,Vector3.Zero,finale?.80f:.50f,silver,peak,.43f);
        Show(parent,halo,target,duration);
    }

    // Kaien: distinct three-pronged trident and fluid rotating wave, no ice.
    static void Trident(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color steel=new("d9e3e5"),blue=new("397eaf"),foam=new("a4dfdf"),ink=new("344966");
        using var a=new Art(f,view);
        float size=peak?1.17f:1f,len=activation?2.25f:finale?2.4f:Mathf.Min(reach,6.5f);
        Vector3 end=f.P(0,.04f,len*.79f);
        a.Ribbon(f.P(0,.04f,.07f),end,.049f,.047f,ink,.03f,.84f,0);
        for(int side=-1;side<=1;side++)
        {
            Vector3 p=end+f.R*side*.09f*size,tip=f.P(side*.21f*size,.04f,len);
            Vector3 bend=p.Lerp(tip,.54f)+f.R*side*.11f;
            a.Ribbon(p,bend,.035f,.032f,steel,.06f,.84f);
            a.Blade(bend,tip,f.R,.061f,foam,steel,.08f,.88f);
        }
        if(!finale)
        {
            // Unbroken corkscrew wake behind the tip.
            Vector3 P(float t)=>f.P(Mathf.Sin(t*Tau*2)*.22f*size,.04f+Mathf.Cos(t*Tau*2)*.20f*size,len*t);
            for(int i=0;i<38;i++)
            {
                float t=i/38f,u=(i+1)/38f;
                a.Ribbon(P(t),P(u),.055f,.041f,A(blue,.82f),.06f+t*.13f,.91f);
                a.Ribbon(P(t)+f.U*.015f,P(u)+f.U*.015f,.015f,.010f,A(foam,.91f),.08f+t*.13f,.93f);
            }
        }
        Show(parent,a,root,duration);
        using var wave=new Art(floor,view);
        float r=finale?Mathf.Clamp(spread,1.3f,5.4f):.76f*size;
        for(int k=0;k<(finale?2:1);k++)
        {
            float s=k==0?r:r*.65f;
            for(int j=0;j<44;j++)
            {
                float t=j/44f,u=(j+1)/44f;
                Vector3 P(float x,float rim)=>floor.Circle(x*Tau,s*(.70f+.28f*x)+rim,-.92f+.28f*Mathf.Sin(x*Tau*2)*x);
                wave.Quad(P(t,-.16f),P(t,.16f),P(u,.16f),P(u,-.16f),A(blue,.69f),.12f+t*.19f+k*.07f,.94f,1);
                wave.Ribbon(P(t,.16f)+Vector3.Up*.024f,P(u,.16f)+Vector3.Up*.024f,.025f,.014f,A(foam,.89f),.14f+t*.19f+k*.07f,.94f,1,Vector3.Up);
            }
        }
        Show(parent,wave,target,duration);
    }

    // Isshin's Engetsu-inspired contained ember edge. No invented Bankai.
    static void Engetsu(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color rust=new("b95331"),sun=new("ffad5a"),edge=new("ffdc91"),black=new("38232b");
        using var a=new Art(f,view);
        float len=activation?1.9f:reach;
        Vector3 foot=f.P(-.23f,-.14f,.13f),tip=f.P(.18f,.48f,Mathf.Min(len,3.5f));
        a.Blade(foot,tip,f.R,.094f,black,sun,.035f,.78f);
        Vector3 mid=foot.Lerp(tip,.28f);
        AngularRing(a,mid,f.R,f.U,.31f,.042f,edge,.04f,.81f,24,0);
        if(finale)
        {
            // Thin slanted burning halo, not Yamamoto's flame wall or Ichigo's crescent.
            using var ring=new Art(f,view);
            float radius=peak?1.34f:1.02f;
            Vector3 x=f.R,y=(f.U*.85f+f.F*.35f).Normalized();
            for(int i=0;i<44;i++)
            {
                float ang=i*Tau/44,b=(i+1)*Tau/44;
                Vector3 d=x*Mathf.Cos(ang)+y*Mathf.Sin(ang),e=x*Mathf.Cos(b)+y*Mathf.Sin(b);
                float birth=.085f+i*.005f;
                ring.Quad(d*radius*.87f,d*radius,e*radius,e*radius*.87f,A(rust,.84f),birth,.88f,4);
                ring.Ribbon(d*radius,e*radius,.024f,.017f,sun,birth+.02f,.90f,4);
                if(i%4==0)ring.Tri(d*radius,d*(radius+.22f)+f.F*(-.21f),e*radius,edge,birth+.06f,.88f,4);
            }
            Show(parent,ring,target,duration,activation?Vector3.Zero:target-root);
        }
        else
        {
            for(int i=0;i<12;i++)
            {
                float t=i/12f;Vector3 p=foot.Lerp(tip,t);
                a.Tri(p,p+f.U*(.10f+.14f*Seed(i)),p+f.F*.13f,A(sun,.86f),.06f+t*.17f,.85f);
            }
        }
        Show(parent,a,root,duration);
    }

    // Ichigo's Final Getsuga / Mugetsu is not conventional Bankai. The
    // advanced state is a visual interpretation only; no permanent power loss.
    static void Zenith(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color black=new("151623"),ink=new("272c41"),grey=new("a4b0c1");
        using var a=new Art(f,view);
        float w=peak?1.15f:.76f,h=peak?2.60f:1.75f;
        // Vertical ink seam and irregular contours, unlike Night Arc's
        // horizontal flying crescent. Narrow footprint; no screen fade.
        Vector3 P(float t,float side)=>f.P((Seed((int)(t*120))-.5f)*.13f+side*w*Mathf.Sin(Mathf.Pi*t)*(.56f+.44f*t),h*(t-.50f),-.17f*t);
        for(int i=0;i<40;i++)
        {
            float t=i/40f,u=(i+1)/40f;
            float born=.04f+t*.14f;
            a.Quad(P(t,-1),P(t,1),P(u,1),P(u,-1),A(ink,.77f),born,.90f,4);
            a.Quad(P(t,-.69f)+f.F*.014f,P(t,.69f)+f.F*.014f,P(u,.69f)+f.F*.014f,P(u,-.69f)+f.F*.014f,black,born+.012f,.91f,4);
            a.Ribbon(P(t,1),P(u,1),.018f,.009f,A(grey,.80f),born,.88f,4);
            if(i%3==0)a.Tri(P(t,-1),P(u,-1),P(t,-1.30f)-f.F*.22f,A(ink,.80f),born+.03f,.91f,4);
        }
        if(finale||activation)
        {
            for(int i=0;i<15;i++)
            {
                float t=.10f+.80f*Seed(i);
                Vector3 p=P(t,(i%2==0?1:-1)*.92f),q=p+f.P((i%2==0?1:-1)*.29f,.42f*Seed(i+3),-.26f);
                a.Ribbon(p,q,.036f,.002f,grey,.27f+Seed(i)*.10f,.94f,4);
            }
        }
        Show(parent,a,target,duration,activation?Vector3.Zero:target-root);
        if(!activation)
        {
            using var seam=new Art(f,view);
            float len=reach;
            seam.Ribbon(f.P(0,-.28f,.20f),f.P(0,-.28f,len),.035f,.008f,A(grey,.81f),.12f,.83f);
            for(int i=0;i<18;i++)
            {
                float t=i/18f;Vector3 p=f.P(0,-.2f,len*t);
                seam.Tri(p-f.R*.08f,p+f.R*.08f,p+f.U*(.31f+.58f*Seed(i)),A(black,.69f),.15f+t*.14f,.88f);
            }
            Show(parent,seam,root,duration);
        }
    }

    // Yoruichi Shunko lightning mantle: ordinary shoulder arcs vs the
    // feline advanced silhouette. Not a sword release or altered movespeed.
    static void Raiju(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color gold=new("f9d26d"),white=new("f9f1b3"),orange=new("d99c43");
        using var a=new Art(f,view);
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 p=f.P(side*.32f,.45f,-.11f),q=f.P(side*.68f,.22f,.12f);
            BoltLine(a,p,q,.033f,white,.04f,.83f);
            BoltLine(a,q,f.P(side*.49f,-.28f,.42f),.023f,gold,.08f,.87f);
            if(peak)
            {
                Vector3 ear=f.P(side*.24f,.86f,-.07f);
                a.Tri(ear-f.R*.12f,ear+f.R*.09f,ear+f.P(side*.06f,.27f,0),A(gold,.87f),.07f,.91f);
                a.Ribbon(ear-f.R*.12f,ear+f.P(side*.06f,.27f,0),.019f,.003f,white,.09f,.91f);
            }
        }
        if(peak)
        {
            Vector3 Tail(float t)=>f.P(Mathf.Sin(t*Tau*.78f)*.46f,.12f+.35f*Mathf.Sin(t*Mathf.Pi),-.14f-t*1.19f);
            for(int i=0;i<32;i++)a.Ribbon(Tail(i/32f),Tail((i+1)/32f),.032f,.020f,A(gold,.91f),.09f+i*.003f,.91f);
        }
        if(!activation&&!finale)
        {
            float len=reach;
            for(int i=0;i<3;i++)
                BoltLine(a,f.P((i-1)*.15f,.17f,.10f),f.P((i-1)*.10f,.12f,len),.018f,A(orange,.84f),.12f+i*.025f,.88f);
        }
        Show(parent,a,root,duration);
        using var claws=new Art(floor,view);
        int n=finale?(peak?9:6):3;
        float r=finale?Mathf.Clamp(spread,1.2f,4.4f):.63f;
        for(int i=0;i<n;i++)
        {
            float angle=i*Tau/n;
            Vector3 p=finale?floor.Circle(angle,r*.39f,-.55f):floor.P((i-1)*.18f,-.26f,0);
            Vector3 q=finale?floor.Circle(angle+.18f,r,-.20f):floor.P((i-1)*.18f+.20f,.35f,.08f);
            claws.Blade(p,q,floor.R,.040f,orange,white,.16f+i*.027f,.92f);
        }
        Show(parent,claws,target,duration);
    }

    // Nimaiya's unusually keen, unapologetically plain sword: minimal cutting
    // seam + separated abstract edges, no invented known Bankai.
    static void Sayafushi(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color metal=new("bdc9d6"),dark=new("33394b"),white=new("fff5d9");
        using var blade=new Art(f,view);
        Vector3 p=f.P(-.34f,-.17f,.10f),q=f.P(.20f,.51f,1.66f);
        blade.Blade(p,q,f.R,.075f,dark,metal,.025f,.79f);
        blade.Ribbon(p+f.R*.050f,q,.012f,.002f,white,.035f,.82f);
        blade.Ribbon(p,p-f.F*.28f,.036f,.031f,dark,.025f,.70f);
        blade.Ribbon(p-f.R*.14f,p+f.R*.14f,.021f,.021f,metal,.035f,.79f);
        if(!activation)
            blade.Ribbon(f.P(0,.10f,.15f),f.P(0,.10f,reach),.016f,.004f,white,.09f,.80f);
        Show(parent,blade,root,duration);
        using var cut=new Art(f,view);
        float s=peak?1.13f:.84f;
        Vector3 a=f.P(-s,-s*.38f,0),b=f.P(s,s*.38f,.04f);
        cut.Ribbon(a,b,.023f,.004f,white,.10f,.84f);
        cut.Ribbon(a+f.U*.05f,b+f.U*.05f,.009f,.001f,A(metal,.83f),.12f,.82f);
        if(finale)
        {
            // Gap appears between two severed energy ribbons. No world/rig deformation.
            cut.Ribbon(a-f.U*.12f,b-f.U*.12f,.058f,.007f,A(dark,.78f),.25f,.88f);
            cut.Ribbon(a+f.U*.15f,b+f.U*.15f,.055f,.007f,A(metal,.73f),.28f,.90f);
            Sparks(cut,Vector3.Zero,.53f,white,false,.35f);
        }
        Show(parent,cut,target,duration);
    }

    // Kirinji: separate white and red healing waters, not a new Bankai or
    // actual bleeding/teleport effect. Existing game healing is authoritative.
    static void Baths(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color ivory=new("edf5e1"),white=new("b9d7d6"),red=new("a94755"),rose=new("e99d87"),gold=new("d9bb6f");
        float r=finale?1.06f:activation?1.4f:Mathf.Clamp(spread,1.4f,4.5f);
        using var a=new Art(floor,view);
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 center=floor.R*(side*r*.34f)+Vector3.Up*-.92f;
            Color color=side<0?white:red,foam=side<0?ivory:rose;
            float rr=r*.64f,birth=side<0?.04f:.26f;
            for(int j=0;j<32;j++)
            {
                float t=j*Tau/32,u=(j+1)*Tau/32;
                Vector3 P(float ang,float off)=>center+floor.P(Mathf.Cos(ang)*(rr+off),.015f*Mathf.Sin(ang*4),Mathf.Sin(ang)*(rr+off));
                a.Quad(P(t,-.12f),P(t,.05f),P(u,.05f),P(u,-.12f),A(color,.74f),birth,.91f,1);
                a.Ribbon(P(t,.05f)+Vector3.Up*.018f,P(u,.05f)+Vector3.Up*.018f,.021f,.017f,A(foam,.87f),birth+.025f,.93f,1,Vector3.Up);
            }
            for(int i=0;i<(peak?12:8);i++)
            {
                Vector3 p=floor.Circle(i*2.399963f,rr*(.42f+.42f*Seed(i)),-.92f,center+Vector3.Up*.92f);
                a.Ribbon(p,p+Vector3.Up*(.25f+.39f*Seed(i+4)),.021f,.005f,A(foam,.70f),birth+.13f+Seed(i)*.15f,.94f,3);
            }
        }
        a.Ring(Vector3.Up*-.89f,r*.48f,.019f,A(gold,.87f),.50f,.95f,2);
        Show(parent,a,target,duration);
        if(finale&&!activation)
        {
            using var link=new Art(f,view);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 P(float t)=>f.P(s*Mathf.Cos(t*Tau)*.19f,.10f+s*Mathf.Sin(t*Tau)*.16f,reach*t);
                for(int i=0;i<32;i++)
                {
                    float t=i/32f,u=(i+1)/32f;
                    link.Ribbon(P(t),P(u),.044f,.025f,A(s==1?rose:ivory,.85f),.08f+t*.12f,.92f);
                }
            }
            Show(parent,link,root,duration);
        }
    }

    // Hikifune's spirit-grown trees: thin architectural birdcage ribs and
    // vine canopy with visible gaps. Not actual confinement/collision.
    static void LifeTree(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color bark=new("6e6747"),leaf=new("789e64"),gold=new("caba76"),pale=new("e3efad");
        float r=finale?Mathf.Clamp(spread*.83f,1.4f,5.1f):activation?1.4f:.82f;
        int n=finale?(peak?9:7):peak?5:4;
        using var a=new Art(floor,view);
        for(int i=0;i<n;i++)
        {
            float ang=i*Tau/n;
            Vector3 p=floor.Circle(ang,r,-.93f),mid=floor.Circle(ang,r*.89f,-.02f),tip=floor.Circle(ang,r*.26f,finale?1.9f:1.15f);
            Vector3 P(float t)=>QuadPath(p,mid,tip,t);
            for(int j=0;j<19;j++)
            {
                float t=j/19f,u=(j+1)/19f,b=.035f+t*.34f+i*.015f;
                a.Ribbon(P(t),P(u),.052f*(1-t*.65f),.052f*(1-u*.65f),A(bark,.88f),b,.94f);
                a.Ribbon(P(t)+Vector3.Up*.018f,P(u)+Vector3.Up*.018f,.010f,.005f,A(gold,.84f),b+.02f,.94f);
                if(j%5==2)
                {
                    Vector3 q=P(t),d=floor.P(-Mathf.Sin(ang)*.27f,.24f,Mathf.Cos(ang)*.27f);
                    a.Ribbon(q,q+d,.024f,.003f,bark,b+.03f,.93f);
                    a.Tri(q+d,q+d+floor.R*.13f,q+d+Vector3.Up*.22f,A(leaf,.82f),b+.05f,.94f,3);
                    a.Tri(q+d,q+d-floor.R*.12f,q+d+Vector3.Up*.18f,A(pale,.73f),b+.07f,.94f,3);
                }
            }
        }
        if(finale)
        {
            a.Ring(Vector3.Up*-.91f,r,.021f,A(leaf,.67f),.18f,.94f);
            a.Ring(Vector3.Up*1.84f,r*.26f,.030f,A(gold,.85f),.43f,.94f,2);
        }
        Show(parent,a,target,duration);
        if(!activation&&!finale)
        {
            using var seed=new Art(f,view);
            for(int i=0;i<6;i++)
            {
                float t=i*Tau/6;Vector3 d=f.R*Mathf.Cos(t)+f.U*Mathf.Sin(t);
                seed.Tri(d*.21f,d*.06f+f.F*.17f,d*.06f-f.F*.17f,A(pale,.94f),.03f,.75f,4);
            }
            Show(parent,seed,target,duration,target-root);
        }
    }

    // Hanataro: wound-storage indicator and scalpel-shaped Akeiro release,
    // not a canonical Bankai, not a medicine or actual physical wound.
    static void Salve(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color pale=new("e5f2e5"),green=new("86c4af"),grey=new("647f88"),red=new("d5636c"),wine=new("823b54");
        using var a=new Art(f,view);
        Vector3 p=f.P(-.18f,-.25f,.13f),q=f.P(.14f,.37f,.92f);
        a.Ribbon(p,q,.074f,.065f,grey,.025f,.83f);
        a.Ribbon(p+f.R*.025f,q+f.R*.025f,.041f,.031f,pale,.035f,.84f);
        Vector3 c=p.Lerp(q,.34f);
        for(int i=0;i<5;i++)
        {
            Vector3 k=c+f.U*i*.088f;
            a.Ribbon(k-f.R*.034f,k+f.R*.034f,.017f,.017f,i<(finale?5:peak?4:2)?red:green,.06f+i*.038f,.87f);
        }
        if(peak||finale)
        {
            a.Blade(q,q+f.P(0,.14f,.42f),f.R,.057f,wine,pale,.12f,.87f);
            if(finale)
            {
                float len=reach;
                for(int i=0;i<25;i++)
                {
                    float t=i/25f,u=(i+1)/25f;
                    Vector3 P(float k)=>f.P(.15f*Mathf.Sin(k*Tau),.09f,len*k);
                    a.Ribbon(P(t),P(u),.057f*(1-t*.65f),.057f*(1-u*.65f),A(red,.85f),.12f+t*.10f,.90f);
                }
            }
        }
        Show(parent,a,root,duration);
        using var local=new Art(f,view);
        Color tint=finale?red:green;
        for(int i=0;i<6;i++)
        {
            float t=i*Tau/6;Vector3 d=f.R*Mathf.Cos(t)+f.U*Mathf.Sin(t);
            local.Ribbon(d*.57f,d*.22f,.018f,.006f,A(tint,.91f),.24f+i*.025f,.92f,2);
        }
        AngularRing(local,Vector3.Zero,f.R,f.U,.62f,.022f,A(pale,.77f),.35f,.94f,12,0);
        Show(parent,local,target,duration);
    }

    // Omaeda's chain flail rather than Love's rigid mace. The suspended
    // spiked sphere visibly trails a chain around the existing wave radius.
    static void Flail(Node3D parent,Frame f,Frame floor,Vector3 target,Vector3 view,
        float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color iron=new("746f78"),shine=new("c9c1ae"),dark=new("343344");
        using var a=new Art(floor,view);
        float r=activation?1.22f:Mathf.Clamp(spread,1.3f,4.3f);
        float size=peak?.40f:.31f;
        float theta=finale?2.3f:.95f;
        Vector3 c=floor.Circle(theta,r*.86f,finale?-.34f:.11f);
        Vector3 origin=floor.P(0,.13f,0),sag=floor.Circle(theta-.34f,r*.43f,-.19f);
        LinkArc(a,origin,sag,c,.030f,dark,shine,.05f,.89f,5,25);
        a.Frustum(c-Vector3.Up*size,c-Vector3.Up*size*.48f,floor.R,floor.F,size*.16f,size*.86f,dark,iron,.09f,.90f,5,10);
        a.Frustum(c-Vector3.Up*size*.48f,c+Vector3.Up*size*.48f,floor.R,floor.F,size*.86f,size*.86f,iron,shine,.10f,.91f,5,10);
        a.Frustum(c+Vector3.Up*size*.48f,c+Vector3.Up*size,floor.R,floor.F,size*.86f,size*.16f,dark,shine,.11f,.91f,5,10);
        for(int i=0;i<9;i++)
        {
            float ang=i*Tau/9;Vector3 d=floor.P(Mathf.Cos(ang),0,Mathf.Sin(ang)),s=Vector3.Up.Cross(d);
            a.Frustum(c+d*size*.78f,c+d*size*1.44f,s,Vector3.Up,size*.20f,0,iron,shine,.12f,.90f,5,4);
        }
        a.Ring(Vector3.Up*-.93f,r*.88f,.035f,A(iron,.77f),.16f,.91f,5,theta-1.85f,1.91f,28);
        if(finale)
        {
            for(int i=0;i<9;i++)
            {
                Vector3 p=floor.Circle(theta-.43f+i*.09f,r*.72f,-.92f),q=floor.Circle(theta-.43f+i*.09f,r*.97f,-.90f);
                a.Ribbon(p,q,.046f,.004f,shine,.34f+i*.02f,.95f,0,Vector3.Up);
            }
        }
        Show(parent,a,target,duration);
    }

    // Hiyori's distinctive broad serration. Unrevealed Bankai remains unknown;
    // heavier phase is the same saw-tooth silhouette, not a Hollow release.
    static void Serration(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color steel=new("b9b7af"),dark=new("443949"),red=new("b85d59"),bright=new("f0d6b3");
        using var a=new Art(f,view);
        float scale=peak?1.20f:1;
        Vector3 P(float t,float band)=>f.P(scale*(Mathf.Lerp(-.72f,.77f,t)+.10f*Mathf.Sin(t*Mathf.Pi)),
            scale*(-.40f+.82f*t+band*(.13f+.18f*Mathf.Sin(t*Mathf.Pi))),.05f);
        for(int i=0;i<12;i++)
        {
            float t=i/12f,u=(i+1)/12f;
            a.Quad(P(t,-.62f),P(t,.70f),P(u,.70f),P(u,-.62f),dark,.035f+i*.009f,.86f,4);
            a.Quad(P(t,-.42f)+f.F*.014f,P(t,.55f)+f.F*.014f,P(u,.55f)+f.F*.014f,P(u,-.42f)+f.F*.014f,A(steel,.94f),.05f+i*.009f,.88f,4);
            a.Tri(P(t,.66f),P(t+.055f,1.48f),P(u,.66f),bright,.05f+i*.009f,.88f,4);
        }
        a.Ribbon(P(0,0),P(0,0)-f.P(.38f,.15f,0),.050f,.04f,dark,.03f,.81f,4);
        if(finale)
        {
            for(int i=0;i<11;i++)
            {
                Vector3 p=P(i/11f,.66f),q=p+f.P(.12f,.28f+Seed(i)*.19f,-.11f);
                a.Ribbon(p,q,.029f,.001f,A(red,.90f),.26f+i*.025f,.94f,4);
            }
        }
        Show(parent,a,target,duration,activation?Vector3.Zero:(target-root)*.78f);
        if(!activation)
        {
            using var sparks=new Art(f,view);
            Sparks(sparks,Vector3.Zero,peak?.74f:.56f,bright,peak,.35f);
            Show(parent,sparks,target,duration);
        }
    }
}
