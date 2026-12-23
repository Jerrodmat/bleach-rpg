using Godot;
using System;

namespace Adventure;

/// <summary>Further manga-school cosmetic cues. No new hits, titles or states.</summary>
internal static partial class ZanSecondarySignatures
{
    static bool HasManga(string? name)=>name is
        "Three Peaks" or "Clay Fault" or "Crow Flock" or "Black Darter" or
        "Triple Shadow" or "Static Palm" or "Cicada Shell" or "Sixfold Seal" or
        "Split Visor" or "Twin Bones" or "Passing Needle" or "Cinder Bird";

    static void DrawManga(Node3D parent,string name,Frame f,Frame floor,
        Vector3 root,Vector3 target,Vector3 view,float reach,float spread,float duration,
        bool activation,bool peak,bool finale)
    {
        switch(name)
        {
            case "Three Peaks": ForkedSteel(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Clay Fault": EarthSplit(parent,f,floor,root,target,view,reach,duration,activation,peak,finale);break;
            case "Crow Flock": FlyingEdges(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            case "Black Darter": PoleEdge(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Triple Shadow": ThreeBeasts(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Static Palm": ShunkoPalm(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Cicada Shell": EmptyHusk(parent,f,root,target,view,duration,activation,peak,finale);break;
            case "Sixfold Seal": SixRods(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            case "Split Visor": MaskFlash(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            case "Twin Bones": BoneFists(parent,f,target,view,duration,activation,peak,finale);break;
            case "Passing Needle": FlashSeam(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            case "Cinder Bird": Phoenix(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            default:
                DrawFinalBlades(parent,name,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);
                break;
        }
    }

    // Isane's three-branched Itegumo. Actual manga power not established;
    // cool palette and the game-authored ward wave do not claim ice canon.
    static void ForkedSteel(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color steel=new("d5e0e7"),shade=new("647f91"),white=new("f0f6e9");
        using var a=new Art(f,view);
        float len=activation||finale?1.9f:reach;
        float s=peak?1.22f:1f;
        Vector3 baseP=f.P(0,.11f,.10f),joint=f.P(0,.12f,len*.44f);
        a.Ribbon(baseP,joint,.045f,.056f,shade,.04f,.87f);
        a.Blade(joint,f.P(0,.12f,len),f.R,.078f*s,steel,white,.08f,.91f);
        foreach(int side in new[]{-1,1})
        {
            Vector3 jab=f.P(side*.20f*s,.12f,len*.69f);
            a.Ribbon(joint,jab,.047f,.046f,shade,.07f,.87f);
            a.Blade(jab,f.P(side*.42f*s,.12f,len*.95f),f.R,.071f*s,steel,white,.12f,.92f);
        }
        Show(parent,a,root,duration);
        using var guard=new Art(floor,view);
        float r=finale?Mathf.Clamp(spread,1.2f,4.4f):.65f*s;
        for(int j=0;j<3;j++)
        {
            float ang=j*Tau/3;
            Vector3 b=floor.Circle(ang,r*.43f,-.92f),e=floor.Circle(ang,r*.91f,-.92f);
            Vector3 side=Vector3.Up.Cross(e-b).Normalized();
            guard.Tri(b-side*.12f*s,b+side*.12f*s,e+Vector3.Up*.55f*s,A(steel,.80f),.20f+j*.08f,.92f,1);
        }
        if(finale)guard.Ring(Vector3.Up*-.94f,r,.024f,A(shade,.76f),.18f,.94f,1);
        Show(parent,guard,target,duration);
    }

    // Zennosuke's earth-inspired strike: chunky clay facets lift along
    // the actual point path; no terrain mesh mutation or collision.
    static void EarthSplit(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color soil=new("574c44"),clay=new("a28261"),edge=new("d0af84");
        using var path=new Art(f,view);
        int n=finale?11:peak?7:5;float len=activation?1.80f:reach;
        for(int i=0;i<n;i++)
        {
            float t=(i+.25f)/n, b=.035f+i*.035f;
            Vector3 center=f.P((Seed(i)-.5f)*.24f,-.37f,len*t);
            float s=.09f+.11f*Seed(i+3)+(peak?.055f:0);
            // Split irregular octahedra, not spheres or smooth explosions.
            path.Frustum(center-f.U*s*.67f,center+f.U*s*.18f,f.R,f.F,s*.34f,s,soil,clay,b,.83f,3,5);
            path.Frustum(center+f.U*s*.18f,center+f.U*s*1.4f,f.R,f.F,s,s*.12f,clay,edge,b+.04f,.88f,3,5);
            if(finale)
                path.Ribbon(center-f.F*.28f,center+f.F*.25f,.035f,.007f,soil,b,.86f,0,f.U);
        }
        Show(parent,path,root,duration);
        using var hit=new Art(floor,view);
        for(int i=0;i<(peak?12:8);i++)
        {
            float ang=i*2.399963f;
            Vector3 p=floor.Circle(ang,.24f,-.92f),q=floor.Circle(ang+.16f,(finale?1.25f:.63f)*(.62f+.38f*Seed(i)),-.80f+Seed(i)*.35f);
            hit.Tri(p-floor.R*.07f,p+floor.R*.06f,q,A(i%2==0?clay:edge,.88f),.32f+i*.017f,.94f,1);
            hit.Ribbon(p,q,.025f,.003f,soil,.34f,.94f,0,Vector3.Up);
        }
        Show(parent,hit,target,duration);
    }

    static void FourEdge(Art a,Vector3 center,float r,Color steel,Color dark,float born,float death,int motion,float angle)
    {
        Frame f=a.Frame;
        for(int j=0;j<4;j++)
        {
            float t=j*Tau/4+angle;
            Vector3 ray=f.R*Mathf.Cos(t)+f.U*Mathf.Sin(t),side=f.F.Cross(ray);
            a.Tri(center+ray*r,center+ray*.13f*r+side*.35f*r,center+ray*.20f*r-side*.11f*r,steel,born,death,motion);
            a.Tri(center+ray*r,center+ray*.20f*r-side*.11f*r,center+ray*.42f*r-side*.24f*r,dark,born,death,motion);
        }
    }

    // Jirobo's flying cutting heads are angular blades, not summoned birds
    // or Byakuya's petal storm. Point skills keep a narrow flight corridor.
    static void FlyingEdges(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color steel=new("c9d0d7"),dark=new("4c5269"),blue=new("829cb5");
        using var a=new Art(f,view);
        int n=activation?5:finale?(peak?16:12):peak?8:6;
        float len=activation?1.5f:reach;
        for(int i=0;i<n;i++)
        {
            float t=(i+.5f)/n,ang=i*2.399963f;
            Vector3 c=f.P(Mathf.Cos(ang)*(.22f+.20f*Seed(i)),Mathf.Sin(ang)*.36f,len*t);
            float size=(peak?.20f:.15f)*(.74f+.40f*Seed(i+2));
            FourEdge(a,c,size,steel,dark,.035f+t*.16f,.90f,0,ang);
            a.Ribbon(c-f.F*.35f,c-f.F*.055f,.016f,.003f,A(blue,.75f),.06f+t*.16f,.89f);
        }
        Show(parent,a,root,duration);
        using var hit=new Art(f,view);
        for(int i=0;i<(finale?5:3);i++)
        {
            float angle=i*Tau/(finale?5:3);
            Vector3 p=f.P(Mathf.Cos(angle)*.45f,Mathf.Sin(angle)*.45f,0);
            FourEdge(hit,p,.12f,steel,dark,.35f+i*.040f,.93f,1,angle);
        }
        Show(parent,hit,target,duration);
    }

    // Lisa: long pole and broad single cutting head, not insect wings or
    // a known Bankai. Sweep bends along a partial radial arc.
    static void PoleEdge(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color ink=new("292b3b"),steel=new("b6c4c8"),gold=new("b7a47c"),white=new("f1eee0");
        using var a=new Art(f,view);
        float len=activation||finale?2.3f:reach;
        float s=peak?1.16f:1f;
        Vector3 p=f.P(-.29f,-.18f,.1f),q=f.P(0,.10f,len*.72f),tip=f.P(.08f,.23f,len);
        a.Ribbon(p,q,.035f,.045f,ink,.03f,.83f);
        a.Ribbon(p,p.Lerp(q,.20f),.040f,.037f,gold,.04f,.83f);
        Vector3 m=q.Lerp(tip,.48f);
        a.Quad(q-f.R*.07f*s,q+f.R*.11f*s,m+f.R*.27f*s,m-f.R*.11f*s,steel,.06f,.87f);
        a.Tri(m-f.R*.11f*s,m+f.R*.27f*s,tip,steel,.07f,.88f);
        a.Ribbon(q+f.R*.09f*s,m+f.R*.25f*s,.026f,.021f,white,.07f,.89f);
        a.Ribbon(m+f.R*.25f*s,tip,.021f,.002f,white,.09f,.90f);
        Show(parent,a,root,duration);
        using var arc=new Art(floor,view);
        float r=finale?Mathf.Clamp(spread,1.4f,5.1f):.67f;
        for(int i=0;i<40;i++)
        {
            float t=i/40f,u=(i+1)/40f;
            float a0=.45f+t*4.35f,a1=.45f+u*4.35f;
            float w=.025f+.11f*Mathf.Sin(t*Mathf.Pi),v=.025f+.11f*Mathf.Sin(u*Mathf.Pi);
            arc.Quad(floor.Circle(a0,r-w,-.52f+t*.30f),floor.Circle(a0,r+w,-.52f+t*.30f),
                floor.Circle(a1,r+v,-.52f+u*.30f),floor.Circle(a1,r-v,-.52f+u*.30f),A(steel,.80f),.16f+t*.20f,.93f,1);
            arc.Ribbon(floor.Circle(a0,r+w,-.50f+t*.30f),floor.Circle(a1,r+v,-.50f+u*.30f),.016f,.006f,white,.18f+t*.20f,.94f,1);
        }
        Show(parent,arc,target,duration);
    }

    // Yachiru's mysterious two companions bracket one sword strike.
    // Original low-poly silhouettes: round soft mass and lean rib figure.
    // Neither spawns a companion or applies extra damage.
    static void ThreeBeasts(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color fur=new("cfacb0"),shade=new("746078"),rib=new("e5d6be"),black=new("3c3744");
        using var a=new Art(f,view);
        float s=peak?1.17f:1;
        Vector3 front=f.P(-.70f*s,.22f,.26f),back=f.P(.70f*s,.18f,-.24f);
        a.Frustum(front-f.U*.52f*s,front+f.U*.18f*s,f.R,f.F,.29f*s,.35f*s,A(fur,.86f),A(shade,.85f),.045f,.81f,4,8);
        a.Frustum(front+f.U*.18f*s,front+f.U*.58f*s,f.R,f.F,.35f*s,.09f*s,A(fur,.88f),rib,.07f,.84f,4,8);
        for(int k=0;k<4;k++)
        {
            float t=k/4f;
            a.Tri(front+f.P(-.30f*s,t*.37f*s,0),front+f.P(-.40f*s,t*.37f*s+.09f,0),front+f.P(-.28f*s,t*.37f*s+.12f,0),A(fur,.88f),.08f,.87f,4);
        }
        a.Frustum(back-f.U*.45f*s,back+f.U*.48f*s,f.R,f.F,.18f*s,.13f*s,A(black,.86f),A(shade,.85f),.15f,.90f,4,6);
        a.Frustum(back+f.U*.50f*s,back+f.U*.72f*s,f.R,f.F,.17f*s,.13f*s,rib,fur,.18f,.92f,4,6);
        for(int i=0;i<5;i++)
        {
            Vector3 v=back+f.U*((-.25f+i*.125f)*s);
            a.Ribbon(v-f.R*.16f*s,v+f.R*.16f*s,.021f,.014f,rib,.20f,.91f,4);
        }
        Vector3 c=f.P(0,-.10f,.12f);
        for(int i=-1;i<=1;i++)
        {
            Vector3 start=c+f.P(i*.50f*s,-.15f,.04f),end=c+f.P(i*.50f*s+.24f,.60f,.17f);
            a.Blade(start,end,f.R,.077f,A(i==0?rib:shade,.90f),rib,.16f+(i+1)*.08f,.94f);
        }
        Show(parent,a,target,duration,activation?Vector3.Zero:(target-root)*.65f);
        if(finale)
        {
            using var wave=new Art(floor,view);
            float r=Mathf.Clamp(spread,1.3f,5.2f);
            for(int i=0;i<3;i++)
                wave.Ring(Vector3.Up*-.93f,r*(.46f+.25f*i),.027f,A(i==1?rib:fur,.75f),.24f+.12f*i,.95f,1,.40f,Tau*.72f);
            Show(parent,wave,target,duration);
        }
    }

    // Basic Hakuda/Kido shoulder pressure; cyan-white converging wrist
    // currents deliberately lack the ears/tail of Storm Cat.
    static void ShunkoPalm(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color white=new("f4f8e9"),cyan=new("99d6e1"),deep=new("426d8e");
        using var a=new Art(f,view);
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 shoulder=f.P(side*.45f,.50f,-.16f),bend=f.P(side*.65f,.23f,.16f),
                hand=f.P(side*.25f,.08f,activation||finale?.68f:Mathf.Min(reach,.98f));
            for(int i=0;i<16;i++)
            {
                float t=i/16f,u=(i+1)/16f;
                Vector3 p=QuadPath(shoulder,bend,hand,t),q=QuadPath(shoulder,bend,hand,u);
                a.Ribbon(p,q,.065f*(1-t*.72f),.065f*(1-u*.72f),A(deep,.80f),.035f+t*.10f,.84f);
                a.Ribbon(p+f.U*.023f,q+f.U*.023f,.018f,.008f,white,.05f+t*.10f,.87f);
            }
            BoltLine(a,shoulder+f.U*.14f,hand,.026f,A(cyan,.87f),.10f,.89f);
        }
        if(!activation&&!finale)
            a.Blade(f.P(0,.09f,.60f),f.P(0,.09f,reach),f.R,.074f,A(cyan,.86f),white,.15f,.80f);
        Show(parent,a,root,duration);
        using var hit=new Art(floor,view);
        float r=finale?Mathf.Clamp(spread,1.3f,4.4f):.63f;
        for(int i=0;i<(finale?10:5);i++)
        {
            float ang=i*2.399963f;
            Vector3 p=floor.Circle(ang,r*.34f,-.70f),q=floor.Circle(ang+.38f,r,-.42f);
            hit.Ribbon(p,q,.045f,.005f,A(i%2==0?white:cyan,.82f),.19f+i*.03f,.94f,1);
        }
        Sparks(hit,Vector3.Zero,peak?.85f:.63f,white,peak,.36f);
        Show(parent,hit,target,duration);
    }

    // Utsusemi afterimage is an empty garment outline, not a body double,
    // enemy target, clone or invulnerability change.
    static void EmptyHusk(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float duration,bool activation,bool peak,bool finale)
    {
        Color dark=new("4d5369"),edge=new("c0c6d3"),paper=new("e2e2d5");
        using var a=new Art(f,view);
        int n=finale?3:peak?2:1;
        for(int i=0;i<n;i++)
        {
            float b=.04f+i*.12f;Vector3 back=f.F*(-.25f*i);
            Vector3 collar=f.P(0,.62f,0)+back,hem=f.P(0,-.54f,.17f)+back;
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 shoulder=collar+f.P(s*.31f,-.07f,0);
                Vector3 cuff=shoulder+f.P(s*.26f,-.39f,.15f);
                Vector3 waist=hem+f.R*s*.23f;
                a.Quad(collar,shoulder,cuff,waist,A(dark,.53f),b,.68f+i*.10f);
                a.Ribbon(collar,shoulder,.024f,.020f,A(edge,.86f),b,.80f+i*.05f);
                a.Ribbon(shoulder,cuff,.022f,.009f,A(edge,.86f),b+.025f,.80f+i*.05f);
                a.Ribbon(cuff,waist,.014f,.007f,A(paper,.78f),b+.045f,.84f+i*.04f);
                a.Ribbon(collar,waist,.016f,.014f,A(paper,.75f),b+.06f,.85f+i*.04f);
            }
        }
        Show(parent,a,root,duration);
        if(!activation)
        {
            using var strips=new Art(f,view);
            for(int i=0;i<(finale?11:7);i++)
            {
                Vector3 p=f.P((Seed(i)-.5f)*.88f,.13f+(Seed(i+3)-.5f)*.76f,-.26f);
                strips.Ribbon(p-f.F*.50f,p+f.F*.23f,.023f,.003f,A(edge,.82f),.12f+Seed(i)*.12f,.92f,4);
            }
            Show(parent,strips,target,duration,target-root);
        }
    }

    // Bakudo light rods: exactly six spoke bars and optional six upright
    // frame outlines, not a trap/collider. Existing ward only.
    static void SixRods(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color gold=new("e8c76f"),white=new("fff0bb"),dark=new("8e783e");
        using var a=new Art(f,view);
        float r=peak?1.10f:.92f;
        for(int i=0;i<6;i++)
        {
            float t=i*Tau/6;Vector3 d=f.R*Mathf.Cos(t)+f.U*Mathf.Sin(t),s=f.F.Cross(d);
            Vector3 p=d*r,q=d*.21f;
            a.Quad(p-s*.065f,p+s*.065f,q+s*.042f,q-s*.042f,dark,.035f+i*.026f,.90f,2);
            a.Quad(p-s*.035f+f.F*.021f,p+s*.035f+f.F*.021f,q+s*.024f+f.F*.021f,q-s*.024f+f.F*.021f,white,.065f+i*.026f,.91f,2);
            a.Tri(q-s*.042f,q+s*.042f,d*.13f,gold,.08f+i*.026f,.94f,2);
            if(finale)
            {
                Vector3 baseP=f.P(Mathf.Cos(t)*r,-.85f,Mathf.Sin(t)*r);
                a.Ribbon(baseP,baseP+Vector3.Up*1.66f,.024f,.018f,A(gold,.83f),.20f+i*.04f,.92f,2);
            }
        }
        AngularRing(a,Vector3.Zero,f.R,f.U,r,.025f,A(gold,.86f),.34f,.95f,6,2);
        Show(parent,a,target,duration);
        if(!activation)
        {
            using var ray=new Art(f,view);
            ray.Ribbon(f.P(0,.12f,.15f),f.P(0,.12f,reach),.016f,.003f,A(gold,.82f),.03f,.72f);
            for(int i=0;i<6;i++)
            {
                float x=(i-2.5f)*.08f;
                ray.Tri(f.P(x,.09f,reach*.76f),f.P(x+.04f,.15f,reach*.76f),f.P(x,.12f,reach),white,.09f+i*.025f,.76f);
            }
            Show(parent,ray,root,duration);
        }
    }

    // Visored mask fragment and compact colored Cero on the existing axis.
    // Does not add an actual Hollow transformation.
    static void MaskFlash(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color bone=new("ebdfc5"),shade=new("716b79"),red=new("be3e50"),black=new("302535"),pale=new("ffd8bd");
        using var mask=new Art(f,view);
        // Split mask silhouette above caster; central eye-shaped gap.
        Vector3 c=f.P(0,.51f,.12f);
        foreach(int s in new[]{-1,1})
        {
            Vector3 brow=c+f.P(s*.34f,.22f,0),nose=c+f.P(s*.06f,-.10f,.05f),chin=c+f.P(s*.15f,-.39f,.03f);
            mask.Tri(brow,c+f.P(s*.12f,.27f,0),nose,bone,.03f,.75f);
            mask.Tri(brow,c+f.P(s*.35f,-.16f,0),chin,A(shade,.91f),.05f,.76f);
            mask.Tri(brow,chin,nose,bone,.06f,.78f);
            mask.Tri(c+f.P(s*.31f,.07f,-.01f),c+f.P(s*.08f,.10f,-.01f),c+f.P(s*.14f,-.02f,-.01f),black,.09f,.76f);
            mask.Ribbon(brow,chin,.029f,.009f,red,.07f,.80f);
            if(peak)mask.Blade(brow,brow+f.P(s*.06f,.18f,0),f.R,.049f,bone,shade,.08f,.80f);
        }
        if(!activation)
        {
            if(finale)
            {
                // Thinner red axial discharge, bright center and sparse shock rings.
                Vector3 start=f.P(0,.16f,.16f),end=f.P(0,.16f,reach);
                mask.Blade(start,end,f.R,peak?.19f:.13f,A(red,.79f),pale,.10f,.78f);
                mask.Ribbon(start,end,.036f,.007f,pale,.12f,.81f);
                for(int i=0;i<3;i++)
                    AngularRing(mask,start+f.F*(.30f+i*.38f),f.R,f.U,.18f+i*.07f,.022f,A(red,.82f),.12f+i*.05f,.84f,12);
            }
            else mask.Blade(f.P(-.34f,-.08f,.25f),f.P(.12f,.30f,reach),f.R,.085f,red,pale,.10f,.81f);
        }
        Show(parent,mask,root,duration);
        using var hit=new Art(f,view);
        Sparks(hit,Vector3.Zero,finale?(peak?1.12f:.85f):.52f,pale,peak,.36f);
        if(finale)AngularRing(hit,Vector3.Zero,f.R,f.U,peak?.95f:.70f,.024f,A(red,.81f),.37f,.94f,10);
        Show(parent,hit,target,duration);
    }

    // Ikkotsu/Sokotsu are one/two bare-fist disciplines, not named Bankai.
    // Rounded knuckle blocks and short angular compression marks distinguish
    // the single full-body blow from Kensei's repeated explosions.
    static void BoneFists(Node3D parent,Frame f,Vector3 target,Vector3 view,
        float duration,bool activation,bool peak,bool finale)
    {
        Color dark=new("725953"),bronze=new("bd9578"),ivory=new("e9d4aa");
        using var a=new Art(f,view);
        int n=finale?2:1;float s=peak?1.20f:1;
        for(int i=0;i<n;i++)
        {
            float x=n==1?0:(i-.5f)*.53f*s;
            Vector3 wrist=f.P(x,-.06f,-.55f*s),knuckle=f.P(x,.09f,-.05f);
            a.Frustum(wrist,knuckle,f.R,f.U,.12f*s,.24f*s,dark,bronze,.035f+i*.03f,.80f,4,6);
            a.Frustum(knuckle,knuckle+f.F*.18f*s,f.R,f.U,.24f*s,.19f*s,bronze,ivory,.06f+i*.03f,.83f,4,6);
            for(int j=0;j<4;j++)
            {
                Vector3 p=knuckle+f.P((j-1.5f)*.10f*s,.09f*s,.19f*s);
                a.Ribbon(p,p+f.U*.10f*s,.028f*s,.021f*s,ivory,.09f+i*.03f,.84f,4);
            }
        }
        // One blunt broad compression contact, not a sequence of damage hits.
        AngularRing(a,Vector3.Zero,f.R,f.U,(finale?.88f:.58f)*s,.050f,A(ivory,.86f),.28f,.90f,6,0,Mathf.Pi/6);
        for(int i=0;i<8;i++)
        {
            float t=i*Tau/8;Vector3 d=f.R*Mathf.Cos(t)+f.U*Mathf.Sin(t);
            a.Ribbon(d*.33f*s,d*(finale?.96f:.66f)*s,.038f,.003f,A(bronze,.85f),.33f+i*.018f,.95f);
        }
        Show(parent,a,target,duration,activation?Vector3.Zero:f.F*.70f);
    }

    // Senka is movement plus a precise cut, not projectile damage or a
    // new teleport. Two separate short seam traces converge behind point.
    static void FlashSeam(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color white=new("edf1ee"),blue=new("91aab9"),dark=new("53647d");
        using var a=new Art(f,view);
        float len=activation?1.8f:reach;
        for(int i=0;i<(peak?11:8);i++)
        {
            float t=Seed(i);
            Vector3 p=f.P((Seed(i+3)-.5f)*.42f,(Seed(i+5)-.5f)*.38f,len*t);
            a.Ribbon(p,p+f.F*(.21f+.35f*Seed(i+7)),.014f,.001f,A(i%2==0?white:blue,.85f),.035f+t*.13f,.73f);
        }
        Show(parent,a,root,duration);
        using var cut=new Art(f,view);
        float width=peak?.77f:.58f;
        Vector3 c=f.P(0,.03f,.08f);
        for(int s=-1;s<=1;s+=2)
        {
            Vector3 p=c+f.P(s*width,-.34f,-.09f),q=c+f.P(-s*width,.34f,.11f);
            cut.Ribbon(p,q,.028f,.005f,A(white,.93f),.18f+(s+1)*.065f,.89f);
            cut.Ribbon(p-f.U*.06f,q-f.U*.06f,.012f,.002f,A(dark,.82f),.21f+(s+1)*.065f,.91f);
        }
        if(finale)
        {
            for(int i=0;i<10;i++)
            {
                Vector3 p=c+f.P((Seed(i)-.5f)*.50f,(Seed(i+4)-.5f)*.64f,-.09f);
                cut.Ribbon(p,p+f.F*.28f,.020f,.002f,A(blue,.75f),.43f+Seed(i)*.07f,.94f);
            }
        }
        Show(parent,cut,target,duration);
    }

    // Sokyoku/Kikoo phoenix-like spiritual execution implement, not a
    // normal personal Bankai. Angular original fire-bird silhouette;
    // peak is game's existing selected form only. No added lethal behavior.
    static void Phoenix(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color ember=new("b84732"),gold=new("f0a744"),white=new("fff0b2"),dark=new("5b3340");
        using var a=new Art(f,view);
        float s=peak?1.20f:1;
        float w=finale?Mathf.Clamp(spread*.55f,1.10f,3.15f):1.28f*s;
        Vector3 body=f.P(0,.20f,.02f),beak=f.P(0,.44f,.58f),tail=f.P(0,-.08f,-.71f);
        a.Frustum(tail,body,f.R,f.U,.08f*s,.17f*s,ember,gold,.04f,.88f,4,6);
        a.Frustum(body,beak,f.R,f.U,.17f*s,.015f,gold,white,.06f,.90f,4,6);
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 shoulder=body+f.P(side*.21f,.10f,0),tip=body+f.P(side*w,.65f,-.30f);
            Vector3 knuckle=body+f.P(side*w*.67f,.36f,.02f);
            a.Tri(shoulder,knuckle,tip,A(gold,.93f),.06f,.88f,4);
            for(int j=0;j<8;j++)
            {
                float t=j/8f;
                Vector3 p=shoulder.Lerp(tip,t),q=shoulder.Lerp(tip,(j+1)/8f);
                Vector3 e=p+f.P(side*.12f,-.23f-.10f*Seed(j),-.31f-.17f*t);
                a.Tri(p,q,e,A(j%3==0?white:ember,.87f),.08f+t*.11f,.91f,4);
                a.Ribbon(p,e,.031f,.004f,A(gold,.93f),.09f+t*.11f,.91f,4);
            }
            a.Blade(tail,tail+f.P(side*.34f,-.28f,-.50f),f.R,.08f,gold,white,.10f,.93f,4);
        }
        a.Blade(tail,tail+f.P(0,-.22f,-.81f),f.R,.083f,dark,gold,.09f,.91f,4);
        Show(parent,a,target,duration,activation||finale?Vector3.Zero:target-root);
        using var shock=new Art(floor,view);
        float r=finale?Mathf.Clamp(spread,1.4f,6.2f):.86f;
        if(finale)shock.Ring(Vector3.Up*-.93f,r,.046f,A(ember,.81f),.24f,.95f,1);
        for(int i=0;i<(finale?18:9);i++)
        {
            float angle=i*2.399963f;
            Vector3 p=floor.Circle(angle,r*.51f,-.85f),q=floor.Circle(angle+.07f,r*(.72f+.22f*Seed(i)),-.54f);
            shock.Tri(p-floor.R*.055f,p+floor.R*.055f,q,A(i%3==0?white:gold,.87f),.30f+Seed(i)*.08f,.94f,1);
        }
        Show(parent,shock,target,duration);
    }
}
