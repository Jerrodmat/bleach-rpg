using Godot;
using System;

namespace Adventure;

/// <summary>
/// Twelve further authored visual identities. Existing casts own damage, radius,
/// timers and progression; this layer only draws short lived original geometry.
/// Null/unrevealed Bankai titles remain null. Hisagi's advanced idea is a
/// supplemental novel-derived interpretation, not an anime recreation.
/// </summary>
internal static partial class ZanSecondarySignatures
{
    static bool HasMore(string? name)=>name is
        "War Drum" or "Blast Cuffs" or "Gilt Strings" or "Black Script" or
        "Fate Shuttle" or "Thunder Veil" or "Twin Harvest" or "Bent Scales" or
        "Ash Drift" or "Mute Bell" or "Ember Mace" or "Plum Spark";

    static void DrawMore(Node3D parent,string name,Frame f,Frame floor,
        Vector3 root,Vector3 target,Vector3 view,float reach,float spread,float duration,
        bool activation,bool peak,bool finale)
    {
        switch(name)
        {
            case "War Drum": Drum(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Blast Cuffs": Cuffs(parent,f,target,view,duration,activation,peak,finale);break;
            case "Gilt Strings": Strings(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Black Script": Brush(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            case "Fate Shuttle": Loom(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Thunder Veil": Thunder(parent,f,floor,root,target,view,reach,duration,activation,peak,finale);break;
            case "Twin Harvest": Harvest(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            case "Bent Scales": Weight(parent,f,floor,target,view,duration,activation,peak,finale);break;
            case "Ash Drift": Ash(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Mute Bell": Bell(parent,f,floor,target,view,spread,duration,activation,peak,finale);break;
            case "Ember Mace": Mace(parent,f,floor,root,target,view,spread,duration,activation,peak,finale);break;
            case "Plum Spark": Blossom(parent,f,root,target,view,duration,activation,peak,finale);break;
            default:
                DrawRoyal(parent,name,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);
                break;
        }
    }

    static void AngularRing(Art a,Vector3 center,Vector3 x,Vector3 y,
        float r,float width,Color c,float birth,float end,int sides,int motion=0,float turn=0)
    {
        for(int k=0;k<sides;k++)
        {
            float q=turn+Tau*k/sides,s=turn+Tau*(k+1)/sides;
            Vector3 v=x*Mathf.Cos(q)+y*Mathf.Sin(q),w=x*Mathf.Cos(s)+y*Mathf.Sin(s);
            a.Quad(center+v*(r-width),center+v*r,center+w*r,center+w*(r-width),c,birth,end,motion);
        }
    }

    static Vector3 QuadPath(Vector3 a,Vector3 b,Vector3 c,float t)
        =>a.Lerp(b,t).Lerp(b.Lerp(c,t),t);

    static void LinkArc(Art a,Vector3 start,Vector3 sag,Vector3 end,float width,Color dark,Color light,float birth,float death,int motion=0,int count=19)
    {
        for(int i=0;i<count;i++)
        {
            float t=i/(float)count; Vector3 p=QuadPath(start,sag,end,t);
            Vector3 q=QuadPath(start,sag,end,Mathf.Min(1,t+.75f/count));
            a.Ribbon(p,q,width,width,dark,birth,death,motion);
            Vector3 d=(q-p).Normalized();
            if(d.LengthSquared()<.01f)d=a.Frame.F;
            Vector3 n=d.Cross(a.Frame.U).Normalized();
            if(n.LengthSquared()<.01f)n=a.Frame.R;
            a.Ribbon(p+n*width*.65f,q+n*width*.65f,width*.22f,width*.22f,light,birth+.02f,death,motion);
        }
    }

    static void Drum(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color bronze=new("a97946"),steel=new("ddd5ba"),gold=new("f7c25c");
        using var a=new Art(f,view);
        if(!peak)
        {
            float s=activation?1.75f:finale?Mathf.Clamp(spread*.84f,1.45f,4.6f):reach;
            Vector3 p=f.P(-.68f,.08f,-.32f),q=f.P(-.17f,.19f,s*.33f),
                r=f.P(finale?1.02f:.12f,.34f,s*.66f),tip=f.P(finale?s*.68f:.04f,.10f,s*(finale?.72f:1));
            Vector3[] joint=[p,q,r,tip];
            for(int i=0;i<3;i++)
            {
                a.Ribbon(joint[i],joint[i+1],.052f,.052f,bronze,.035f+i*.045f,.86f);
                a.Ribbon(joint[i]+f.U*.034f,joint[i+1]+f.U*.034f,.014f,.014f,steel,.05f+i*.045f,.88f);
                if(i<2)a.Frustum(joint[i+1]-f.U*.08f,joint[i+1]+f.U*.08f,f.R,f.F,.085f,.085f,bronze,gold,.05f+i*.043f,.90f);
            }
            a.Blade(tip-f.F*.28f,tip+f.F*.34f,f.R,.105f,steel,gold,.12f,.91f);
            if(finale)
                a.Ring(Vector3.Up*-.93f,Mathf.Min(spread,5.2f),.036f,A(bronze,.73f),.18f,.93f,1,.2f,Tau*.84f);
            Show(parent,a,root,duration);
            if(!activation&&!finale)
            {
                using var hit=new Art(f,view);
                Sparks(hit,Vector3.Zero,.64f,steel,false,.32f);
                Show(parent,hit,target,duration);
            }
        }
        else
        {
            // Three massive blades on separate hubs and a small abstract dragon
            // crest, not a copy of the original engraved dragon.
            float s=activation?1.1f:finale?Mathf.Clamp(spread*.65f,1.1f,3.25f):.98f;
            for(int i=-1;i<=1;i++)
            {
                Vector3 baseP=f.P(i*.66f*s,-.22f,-.22f),
                    endP=f.P(i*1.37f*s,1.08f*s,.55f);
                Vector3 axis=(endP-baseP).Normalized();
                Vector3 side=f.F.Cross(axis).Normalized();
                if(side.LengthSquared()<.01f)side=f.R;
                Vector3 h=baseP.Lerp(endP,.35f),m=baseP.Lerp(endP,.76f);
                float born=.03f+(i+1)*.05f;
                a.Quad(baseP-side*.11f*s,baseP+side*.11f*s,h+side*.29f*s,h-side*.29f*s,bronze,born,.86f,activation||finale?0:4);
                a.Quad(h-side*.29f*s,h+side*.29f*s,m+side*.25f*s,endP,steel,born+.025f,.90f,activation||finale?0:4);
                a.Ribbon(baseP,endP,.026f*s,.004f,gold,born+.04f,.91f,activation||finale?0:4);
            }
            Vector3 c=f.P(0,.48f,0);
            AngularRing(a,c,f.R,f.U,.59f*s,.031f,A(gold,.90f),.08f,.91f,22);
            Vector3 D(float t)=>c+f.R*(Mathf.Sin(t*Tau)*.19f*s)+f.U*((t-.50f)*.68f*s);
            for(int j=0;j<19;j++)a.Ribbon(D(j/19f),D((j+1)/19f),.027f*s,.024f*s,gold,.12f+j*.005f,.91f);
            a.Tri(D(1),D(1)+f.P(-.09f*s,.14f*s,0),D(1)+f.P(.11f*s,.10f*s,0),gold,.24f,.91f);
            if(finale)a.Ring(Vector3.Up*-.93f,Mathf.Min(spread,5.2f),.047f,A(bronze,.80f),.21f,.92f,1);
            if(!activation)Sparks(a,Vector3.Zero,s*.8f,gold,true,.30f);
            Show(parent,a,activation?root:target,duration,activation||finale?Vector3.Zero:target-root);
        }
    }

    static void Cuffs(Node3D parent,Frame f,Vector3 target,Vector3 view,
        float duration,bool activation,bool peak,bool finale)
    {
        Color white=new("eee8d8"),steel=new("8a9ca8"),shade=new("3d4553");
        using var a=new Art(f,view);
        if(!peak)
        {
            Vector3 top=f.P(-.35f,.46f,-.38f),tip=f.P(.22f,-.12f,.27f);
            a.Blade(top,tip,f.R,.095f,steel,white,.04f,.75f,4);
            a.Tri(tip+f.P(-.30f,.11f,0),tip+f.P(.22f,-.09f,0),tip+f.P(.09f,.24f,.16f),A(white,.79f),.20f,.77f);
            AngularRing(a,tip,f.R,f.U,finale?.68f:.48f,.035f,A(steel,.81f),.22f,.88f,6);
            Show(parent,a,target,duration,activation?Vector3.Zero:f.F*.8f);
        }
        else
        {
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 c=f.P(side*.49f,.16f,-.29f);
                a.Frustum(c-f.F*.30f,c+f.F*.06f,f.R,f.U,.20f,.26f,shade,steel,.04f,.67f,0,4);
                a.Frustum(c+f.F*.06f,c+f.F*.28f,f.R,f.U,.26f,.22f,steel,white,.08f,.72f,0,4);
                for(int kn=0;kn<4;kn++)
                    a.Ribbon(c+f.P(-.15f+kn*.10f,.20f,.10f),c+f.P(-.15f+kn*.10f,.20f,.26f),.02f,.02f,white,.10f,.75f);
            }
            int count=finale?3:2;
            for(int i=0;i<count;i++)
                AngularRing(a,f.P(0,.15f,.12f),f.R,f.U,.4f+i*.28f,.042f,A(i%2==0?white:steel,.9f),
                    .16f+i*.13f,.58f+i*.13f,8,0,i*.16f);
            Sparks(a,f.P(0,.15f,.16f),.81f,white,finale,.40f);
            Show(parent,a,target,duration);
        }
    }

    static void Strings(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color gold=new("d6ae58"),pale=new("fff0b1"),black=new("4b3549"),coral=new("c88255"),blue=new("7babc6");
        using var a=new Art(f,view);
        if(!peak)
        {
            float len=activation?2.1f:reach;
            Vector3 P(float t)=>f.P(Mathf.Sin(t*Tau*1.25f)*(.55f*Mathf.Sin(t*Mathf.Pi)),.13f+.16f*Mathf.Sin(t*Tau),len*t);
            for(int i=0;i<46;i++)
            {
                float t=i/46f,u=(i+1)/46f;
                a.Ribbon(P(t),P(u),.026f,.026f,gold,.02f+t*.11f,.87f);
                a.Ribbon(P(t)+f.U*.035f,P(u)+f.U*.035f,.008f,.008f,pale,.04f+t*.11f,.89f);
            }
            Vector3 e=P(1);
            for(int i=0;i<5;i++)
            {
                float t=i*Tau/5;
                Vector3 d=f.R*Mathf.Cos(t)+f.U*Mathf.Sin(t),s=f.F.Cross(d);
                a.Tri(e+d*.23f,e+d*.04f+s*.07f,e+d*.04f-s*.07f,pale,.16f,.91f);
            }
            AngularRing(a,e,f.R,f.U,.34f,.018f,gold,.20f,.92f,16);
            Show(parent,a,root,duration);
        }
        else
        {
            using var puppets=new Art(floor,view);
            float r=activation?1.6f:Mathf.Clamp(spread*.82f,1.4f,4.8f);
            int n=finale||activation?10:8;
            Vector3 baton=floor.P(0,1.46f,-.15f);
            // Dancer silhouettes in one mesh; hands and feet are ribbon gestures.
            for(int i=0;i<n;i++)
            {
                float angle=Tau*i/n, b=.055f+i*.025f;
                Vector3 center=floor.Circle(angle,r,-.86f);
                Vector3 facing=floor.P(Mathf.Cos(angle),0,Mathf.Sin(angle));
                Vector3 side=Vector3.Up.Cross(facing);
                Vector3 hip=center+Vector3.Up*.55f,head=hip+Vector3.Up*.41f;
                Vector3 shoulder=hip+Vector3.Up*.28f;
                puppets.Tri(hip-side*.095f,hip+side*.095f,shoulder,A(black,.79f),b,.88f);
                puppets.Frustum(head-Vector3.Up*.09f,head+Vector3.Up*.08f,side,facing,.10f,.073f,A(gold,.84f),A(pale,.84f),b+.02f,.88f,0,6);
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 hand=shoulder+side*s*.35f+Vector3.Up*(s==(i%2==0?1:-1)?.20f:-.05f);
                    puppets.Ribbon(shoulder,hand,.026f,.012f,gold,b,.89f);
                    puppets.Ribbon(hip,center+side*s*.18f,.025f,.012f,gold,b,.89f);
                    puppets.Ribbon(hand,baton+side*s*.1f,.008f,.005f,A(pale,.55f),b+.02f,.9f);
                }
            }
            Vector3 origin=floor.P(0,1.17f,-.15f);
            puppets.Ribbon(origin,baton,.09f,.033f,black,.035f,.80f);
            for(int i=0;i<5;i++)
                puppets.Ribbon(baton,baton+floor.P((i-2)*.095f,.22f+Seed(i)*.14f,.02f),.020f,.006f,pale,.06f,.85f);
            puppets.Ring(Vector3.Up*-.93f,r*.78f,.022f,A(blue,.68f),.29f,.72f,1);
            puppets.Ring(Vector3.Up*-.93f,r*.98f,.027f,A(coral,.71f),.47f,.92f,1);
            puppets.Ring(Vector3.Up*-.93f,r*.47f,.021f,A(gold,.70f),.63f,.95f,2);
            Show(parent,puppets,target,duration);
        }
    }

    static void Brush(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color black=new("181524"),edge=new("514c64"),paper=new("fff6e1");
        using var a=new Art(f,view);
        float len=activation?2.1f:Mathf.Min(reach,12f);
        Vector3 shaft=f.P(-.39f,.56f,-.18f),tuft=f.P(0,.11f,.42f);
        a.Ribbon(shaft,tuft,.046f,.066f,peak?paper:edge,.015f,.69f);
        for(int i=0;i<15;i++)
        {
            float x=(i-7)*.021f;
            a.Ribbon(tuft+f.R*x,tuft+f.P(x*1.8f,-.18f,.39f+Seed(i)*.11f),.020f,.003f,peak?paper:black,.025f,.72f);
        }
        Vector3 P(float t)=>f.P(Mathf.Sin(t*Mathf.Pi)*.38f,.04f+Mathf.Sin(t*Tau)*.17f,len*t);
        for(int i=0;i<48;i++)
        {
            float t=i/48f,u=(i+1)/48f;
            float width=.15f+.30f*Mathf.Sin(t*Mathf.Pi);
            float next=.15f+.30f*Mathf.Sin(u*Mathf.Pi);
            // Large ink body with a narrow gray edge to stay visible in dark zones.
            a.Ribbon(P(t),P(u),width,next,A(edge,.72f),.07f+t*.12f,.79f);
            a.Ribbon(P(t)+f.U*.02f,P(u)+f.U*.02f,width*.76f,next*.76f,black,.08f+t*.12f,.81f);
            if(peak)a.Ribbon(P(t)+f.U*.025f,P(u)+f.U*.025f,.027f,.021f,paper,.26f+t*.09f,.90f);
        }
        Show(parent,a,root,duration);
        using var sign=new Art(f,view);
        for(int i=0;i<(peak?14:11);i++)
        {
            float ang=i*2.399963f;float r=.27f+.45f*Seed(i);
            Vector3 p=f.P(Mathf.Cos(ang)*r,Mathf.Sin(ang)*r,0);
            Vector3 d=p.LengthSquared()>.001f?p.Normalized():f.R;
            sign.Ribbon(p*.2f,p,.073f,.007f,A(black,.87f),.17f+Seed(i)*.12f,.90f,peak?2:1);
            if(peak)sign.Tri(p,p+f.R*.05f,p+f.U*.12f,A(paper,.82f),.45f+Seed(i)*.09f,.91f,2);
        }
        if(peak)
        {
            // Nonlinguistic seal, not an actual Japanese character or renamed entity.
            Vector3 p=f.P(-.30f,.29f,.05f),q=f.P(.29f,.18f,.05f),r=f.P(-.13f,-.24f,.05f),s=f.P(.36f,-.13f,.05f);
            sign.Ribbon(p,q,.025f,.013f,paper,.42f,.96f);
            sign.Ribbon(q,r,.018f,.025f,paper,.48f,.96f);
            sign.Ribbon(r,s,.022f,.007f,paper,.54f,.96f);
        }
        Show(parent,sign,target,duration);
    }

    static void Loom(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color gold=new("dfbc74"),ivory=new("fff3d8"),red=new("992c4b"),blue=new("536078"),black=new("352231");
        using var a=new Art(f,view);
        if(!peak)
        {
            float len=activation?1.8f:reach;
            Vector3 tail=f.P(0,.1f,.12f),tip=f.P(0,.1f,len);
            a.Blade(tail,tip,f.R,.026f,gold,ivory,.03f,.80f);
            AngularRing(a,tail+f.F*.18f,f.R,f.U,.075f,.024f,gold,.04f,.83f,12);
            for(int i=0;i<5;i++)
            {
                Vector3 p=f.P((i-2)*.12f,.07f,-.06f),q=tip+f.P((i-2)*.06f,0,0);
                Vector3 mid=p.Lerp(q,.5f)+f.U*(.10f+(i%2)*.17f);
                for(int j=0;j<24;j++)
                    a.Ribbon(QuadPath(p,mid,q,j/24f),QuadPath(p,mid,q,(j+1)/24f),.009f,.006f,A(i==2?red:gold,.83f),.07f+i*.018f,.90f);
            }
            Show(parent,a,root,duration);
        }
        else
        {
            using var cloth=new Art(floor,view);
            float radius=activation?1.65f:Mathf.Clamp(spread*.82f,1.35f,4.9f);
            // Six narrow banners and negative space. The six original patterns
            // are geometry; no story-room transition or confinement mechanic.
            for(int i=0;i<6;i++)
            {
                float ang=i*Tau/6;float born=.035f+i*.075f;
                Vector3 radial=floor.P(Mathf.Cos(ang),0,Mathf.Sin(ang));
                Vector3 side=Vector3.Up.Cross(radial);
                float w=Mathf.Min(.44f,radius*.19f);
                Vector3 top=radial*radius+Vector3.Up*1.54f;
                Vector3 C(float t)=>top-Vector3.Up*(t*2.26f)+radial*(.15f*Mathf.Sin(t*Tau+i));
                for(int j=0;j<16;j++)
                {
                    float t=j/16f,u=(j+1)/16f;
                    Vector3 p=C(t),q=C(u);
                    Color color=i%2==0?red:blue;
                    cloth.Quad(p-side*w,p+side*w,q+side*w,q-side*w,A(color,.73f),born+t*.10f,.96f,2);
                    cloth.Ribbon(p-side*w,q-side*w,.014f,.014f,gold,born+t*.10f,.96f,2,radial);
                    cloth.Ribbon(p+side*w,q+side*w,.014f,.014f,ivory,born+t*.10f,.96f,2,radial);
                }
                Vector3 m=C(.46f)+radial*.014f;
                float b=born+.12f;
                switch(i)
                {
                    case 0: // Wave
                        for(int j=0;j<17;j++)
                        {
                            float t=j/17f,u=(j+1)/17f;
                            cloth.Ribbon(m+side*((2*t-1)*w*.7f)+Vector3.Up*.11f*Mathf.Sin(t*Tau),
                                m+side*((2*u-1)*w*.7f)+Vector3.Up*.11f*Mathf.Sin(u*Tau),.018f,.018f,ivory,b,.96f,2,radial);
                        }
                        break;
                    case 1: // Cross
                        cloth.Ribbon(m-side*w*.65f,m+side*w*.65f,.026f,.026f,ivory,b,.96f,2,radial);
                        cloth.Ribbon(m-Vector3.Up*.21f,m+Vector3.Up*.21f,.026f,.026f,ivory,b,.96f,2,radial);break;
                    case 2: // Three knots
                        for(int j=-1;j<=1;j++)AngularRing(cloth,m+Vector3.Up*j*.15f,side,Vector3.Up,.048f,.028f,gold,b,.96f,8,2);break;
                    case 3: // Chevron
                        cloth.Ribbon(m-side*w*.68f-Vector3.Up*.12f,m+Vector3.Up*.14f,.027f,.027f,ivory,b,.96f,2,radial);
                        cloth.Ribbon(m+Vector3.Up*.14f,m+side*w*.68f-Vector3.Up*.12f,.027f,.027f,ivory,b,.96f,2,radial);break;
                    case 4: // Diamond
                        AngularRing(cloth,m,side,Vector3.Up,.21f,.026f,gold,b,.96f,4,2);break;
                    case 5: // Bars
                        for(int j=-1;j<=1;j++)cloth.Ribbon(m+Vector3.Up*j*.12f-side*w*.66f,m+Vector3.Up*j*.12f+side*w*.66f,.018f,.018f,gold,b,.96f,2,radial);break;
                }
                cloth.Ribbon(top,Vector3.Up*1.73f,.018f,.012f,A(gold,.72f),born,.94f,2);
            }
            cloth.Ring(Vector3.Up*-.93f,radius,.023f,A(gold,.73f),.17f,.94f,2);
            cloth.Ring(Vector3.Up*1.73f,.34f,.022f,A(ivory,.83f),.54f,.96f,2);
            Show(parent,cloth,target,duration);
        }
    }

    static void BoltLine(Art a,Vector3 top,Vector3 foot,float width,Color c,float birth,float end)
    {
        Vector3 p=top;
        for(int i=1;i<=8;i++)
        {
            float t=i/8f;
            Vector3 q=top.Lerp(foot,t)+a.Frame.R*((Seed(i)-.5f)*.25f*Mathf.Sin(t*Mathf.Pi));
            a.Ribbon(p,q,width*(1-t*.43f),width*(1-t*.55f),c,birth,end);
            p=q;
        }
    }

    static void Thunder(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color gold=new("e8be51"),white=new("fff5ce"),dark=new("86682e");
        using var a=new Art(floor,view);
        if(!peak)
        {
            using var tip=new Art(f,view);
            tip.Blade(f.P(0,.03f,.11f),f.P(0,.03f,activation?1.7f:reach),f.R,.035f,gold,white,.04f,.78f);
            Show(parent,tip,root,duration);
            BoltLine(a,Vector3.Up*1.75f,Vector3.Zero,.035f,white,.18f,.78f);
        }
        else
        {
            const float r=1.12f;
            Vector3 crown=Vector3.Up*1.80f;
            a.Ring(crown,r,.028f,A(gold,.92f),.03f,.95f,2);
            a.Ring(crown,r*.63f,.018f,A(white,.88f),.07f,.87f,2);
            for(int i=0;i<6;i++)
            {
                float ang=i*Tau/6; Vector3 p=floor.Circle(ang,r,1.80f);
                Vector3 q=floor.Circle(ang,finale?.14f:.61f,-.86f);
                a.Ribbon(crown,p,.014f,.018f,dark,.05f,.89f);
                BoltLine(a,p,q,.025f,A(i%2==0?white:gold,.92f),.13f+i*.065f,.60f+i*.055f);
            }
            if(finale)BoltLine(a,crown,Vector3.Zero,.050f,white,.55f,.93f);
            Sparks(a,Vector3.Zero,finale?.90f:.55f,gold,true,.58f);
        }
        Show(parent,a,target,duration);
    }

    static void SickleShape(Art a,Vector3 center,float scale,bool mirrored,Color edge,Color inner,float born,float end,int motion)
    {
        Frame f=a.Frame;
        float sign=mirrored?-1:1;
        Vector3 P(float t,float r)=>center+f.R*(sign*Mathf.Cos(.9f+t*3.75f)*r*scale)+f.U*(Mathf.Sin(.9f+t*3.75f)*r*scale);
        for(int i=0;i<24;i++)
        {
            float t=i/24f,u=(i+1)/24f;
            float wt=.025f+.16f*Mathf.Sin(t*Mathf.Pi),wu=.025f+.16f*Mathf.Sin(u*Mathf.Pi);
            a.Quad(P(t,.45f-wt),P(t,.45f+wt),P(u,.45f+wu),P(u,.45f-wu),edge,born,end,motion);
            a.Quad(P(t,.43f-wt*.63f),P(t,.43f+wt*.63f),P(u,.43f+wu*.63f),P(u,.43f-wu*.63f),inner,born+.015f,end,motion);
        }
        a.Ribbon(center-f.U*.48f*scale,center+f.R*sign*.28f*scale,.042f,.031f,inner,born,end,motion);
    }

    static void Harvest(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color metal=new("aeb6bf"),ink=new("312c42"),purple=new("806a98");
        using var a=new Art(f,view);
        float s=peak?1.16f:.92f;
        Vector3 left=f.P(-.56f,.22f,.07f),right=f.P(.54f,-.12f,-.19f);
        SickleShape(a,left,s,false,metal,ink,.04f,.87f,4);
        SickleShape(a,right,s,true,metal,ink,.10f,.93f,4);
        LinkArc(a,left,f.P(0,-.76f,-.06f),right,.024f,ink,metal,.07f,.92f,4,23);
        if(peak)
        {
            AngularRing(a,f.P(0,1.43f,0),f.R,f.F,1.02f,.035f,A(purple,.86f),.10f,.94f,22,4);
            LinkArc(a,f.P(-.85f,1.40f,0),f.P(-.64f,.55f,.04f),left,.023f,ink,metal,.15f,.94f,4,18);
            LinkArc(a,f.P(.85f,1.40f,0),f.P(.64f,.55f,.04f),right,.023f,ink,metal,.15f,.94f,4,18);
        }
        if(finale)
        {
            a.Ribbon(left,right,.019f,.018f,metal,.48f,.91f);
            Sparks(a,Vector3.Zero,.63f,purple,peak,.60f);
        }
        Show(parent,a,target,duration,activation?Vector3.Zero:target-root);
        if(!activation)
        {
            using var cord=new Art(f,view);
            LinkArc(cord,f.P(0,.03f,.10f),f.P(.30f,-.40f,reach*.50f),
                f.P(0,.12f,reach),.018f,ink,metal,.11f,.78f,0,30);
            Show(parent,cord,root,duration);
        }
    }

    static void Weight(Node3D parent,Frame f,Frame floor,Vector3 target,Vector3 view,
        float duration,bool activation,bool peak,bool finale)
    {
        Color metal=new("c8d0da"),dark=new("3f3a56"),blue=new("8586ae");
        using var a=new Art(f,view);
        // Right-angle hook, rather than a curved sickle.
        Vector3 p=f.P(-.28f,.77f,-.14f),q=f.P(-.28f,-.44f,.07f),r=f.P(.39f,-.44f,.07f);
        a.Ribbon(p,q,.102f,.102f,dark,.035f,.82f);
        a.Ribbon(q,r,.098f,.098f,dark,.04f,.82f);
        a.Ribbon(p+f.R*.055f,q+f.R*.055f,.022f,.022f,metal,.04f,.83f);
        a.Ribbon(q+f.U*.052f,r+f.U*.052f,.021f,.021f,metal,.045f,.83f);
        a.Blade(r,r+f.U*.22f,f.R,.081f,metal,dark,.05f,.83f);
        int count=finale?(peak?5:4):peak?3:2;
        for(int i=0;i<count;i++)
        {
            float y=.86f-i*.27f,born=.14f+i*.095f;
            Vector3 c=f.P(0,y,.11f);
            a.Ribbon(c-f.R*.35f,c+f.R*.35f,.043f,.043f,A(i%2==0?blue:metal,.90f),born,.68f+i*.045f,6,f.F);
            a.Ribbon(c-f.R*.36f,c-f.R*.33f-f.U*.23f,.023f,.002f,blue,born,.81f+i*.025f,6);
            a.Ribbon(c+f.R*.36f,c+f.R*.33f-f.U*.23f,.023f,.002f,blue,born,.81f+i*.025f,6);
        }
        Show(parent,a,target,duration);
        using var crack=new Art(floor,view);
        for(int i=0;i<6;i++)
        {
            Vector3 start=floor.Circle(i*Tau/6,.15f,-.93f);
            Vector3 tip=floor.Circle(i*Tau/6+.09f,(finale?.81f:.48f)*(.65f+.35f*Seed(i)),-.93f);
            crack.Ribbon(start,tip,.031f,.002f,blue,.37f,.95f,0,Vector3.Up);
        }
        Show(parent,crack,target,duration);
    }

    static void Ash(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color grey=new("a8a6a2"),dark=new("4f515c"),silver=new("d5d5cc");
        using var a=new Art(floor,view);
        int n=peak?92:70;
        float r=activation?1.35f:finale?1.18f:Mathf.Clamp(spread,1.4f,4.6f);
        for(int i=0;i<n;i++)
        {
            float t=i/(float)n,angle=i*2.399963f;
            float radial=r*(.22f+.74f*Seed(i));
            Vector3 p=floor.Circle(angle,radial,-.68f+1.20f*Seed(i+5));
            Vector3 side=floor.P(Mathf.Cos(angle),.23f,Mathf.Sin(angle))*(.022f+.057f*Seed(i+3));
            Color c=A(i%7==0?silver:i%3==0?grey:dark,.49f+.26f*Seed(i+2));
            float birth=.04f+t*.29f;
            a.Tri(p-side,p+side,p+side*.22f+Vector3.Up*(.038f+.06f*Seed(i)),c,birth,.93f,finale?2:i%2==0?5:1);
        }
        if(finale)
        {
            // Ash converges into sharply defined gray edge, unlike petal blades.
            a.Ribbon(floor.P(-1.20f,-.08f,0),floor.P(1.20f,.46f,.15f),.046f,.006f,silver,.40f,.91f,2);
            a.Ribbon(floor.P(-1.12f,-.12f,-.01f),floor.P(1.06f,.38f,.14f),.079f,.011f,A(dark,.87f),.38f,.91f,2);
        }
        Show(parent,a,target,duration);
        if(finale&&!activation)
        {
            using var trail=new Art(f,view);
            for(int i=0;i<25;i++)
            {
                float t=i/25f;
                Vector3 p=f.P((Seed(i)-.5f)*.33f,.08f+(Seed(i+3)-.5f)*.25f,reach*t);
                trail.Ribbon(p,p+f.F*.11f,.026f,.006f,A(i%3==0?silver:dark,.66f),.05f+t*.16f,.90f);
            }
            Show(parent,trail,root,duration);
        }
    }

    static void Bell(Node3D parent,Frame f,Frame floor,Vector3 target,Vector3 view,
        float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color cream=new("f0e3a5"),ink=new("2d2a3b"),grey=new("696376");
        float r=activation?1.55f:Mathf.Clamp(spread,1.3f,5.3f);
        using var a=new Art(floor,view);
        if(!peak)
        {
            Vector3 stem=floor.P(0,-.35f,.10f),upper=floor.P(0,.20f,.10f);
            a.Ribbon(stem,upper,.027f,.027f,grey,.03f,.75f);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 bend=upper+floor.R*s*.24f;
                a.Ribbon(upper,bend,.030f,.030f,cream,.04f,.78f);
                a.Ribbon(bend,bend+Vector3.Up*.53f,.030f,.022f,cream,.04f,.78f);
            }
            for(int i=0;i<3;i++)a.Ring(Vector3.Up*-.93f,r*(.36f+i*.31f),.023f,A(cream,.76f),.12f+i*.12f,.88f+i*.035f,1);
        }
        else
        {
            // Only enough silhouette to imply the boundary. Dark hollow center
            // remains genuinely empty, and no actual audio/UI/vision changes.
            a.Ring(Vector3.Up*-.93f,r,.052f,A(ink,.76f),.04f,.91f,2);
            a.Ring(Vector3.Up*-.91f,r*.96f,.017f,A(cream,.58f),.10f,.96f,2);
            for(int i=0;i<12;i++)
            {
                float angle=i*Tau/12,born=.08f+i*.022f;
                Vector3 bottom=floor.Circle(angle,r,-.91f);
                Vector3 mid=floor.Circle(angle,r*.94f,.38f),tip=floor.Circle(angle,r*.71f,1.65f);
                a.Ribbon(bottom,mid,.031f,.031f,A(ink,.82f),born,.90f,0,Vector3.Up);
                a.Ribbon(mid,tip,.031f,.008f,A(grey,.69f),born+.035f,.91f);
            }
            a.Ring(Vector3.Up*-.88f,r*.71f,.024f,A(cream,.82f),.46f,.96f,2);
        }
        Show(parent,a,target,duration);
    }

    static void Mace(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color coal=new("4d3b42"),iron=new("8d755e"),fire=new("e98646"),light=new("ffcd78");
        using var a=new Art(f,view);
        float scale=peak?1.23f:.99f;Vector3 c=f.P(.12f,.20f,.09f);
        a.Frustum(c-f.F*.44f*scale,c-f.F*.27f*scale,f.R,f.U,.12f*scale,.38f*scale,coal,iron,.035f,.87f,4,10);
        a.Frustum(c-f.F*.27f*scale,c+f.F*.27f*scale,f.R,f.U,.38f*scale,.38f*scale,coal,iron,.04f,.88f,4,10);
        a.Frustum(c+f.F*.27f*scale,c+f.F*.45f*scale,f.R,f.U,.38f*scale,.12f*scale,coal,iron,.05f,.88f,4,10);
        for(int i=0;i<10;i++)
        {
            float angle=i*Tau/10;Vector3 d=f.R*Mathf.Cos(angle)+f.U*Mathf.Sin(angle);
            Vector3 p=c+d*.35f*scale;
            Vector3 tangent=f.F.Cross(d);
            a.Frustum(p,p+d*.23f*scale,tangent,f.F,.075f*scale,0,iron,fire,.06f,.88f,4,4);
        }
        a.Ribbon(c-f.R*.23f,c+f.P(-.91f,-.65f,-.17f),.073f,.041f,coal,.03f,.84f,4);
        for(int i=0;i<12;i++)
        {
            Vector3 p=c+f.P((Seed(i)-.5f)*.77f,(Seed(i+2)-.5f)*.77f,-.4f-Seed(i+5)*.43f);
            a.Ribbon(p,p-f.F*.22f,.022f,.002f,A(i%3==0?light:fire,.85f),.11f+Seed(i)*.12f,.91f,4);
        }
        Show(parent,a,target,duration,activation?Vector3.Zero:target==root?f.F*.58f:(target-root)*.75f);
        if(finale)
        {
            using var ring=new Art(floor,view);
            float r=Mathf.Clamp(spread,1.15f,5.2f);
            ring.Ring(Vector3.Up*-.93f,r,.044f,A(fire,.80f),.25f,.95f,1,0,Tau*.89f);
            for(int i=0;i<14;i++)
            {
                float ang=i*2.399963f;
                Vector3 p=floor.Circle(ang,r*.58f,-.93f),q=floor.Circle(ang+.13f,r*(.74f+.20f*Seed(i)),-.80f);
                ring.Tri(p-floor.R*.06f,p+floor.R*.08f,q,A(i%3==0?light:iron,.84f),.29f+Seed(i)*.08f,.95f,1);
            }
            Show(parent,ring,target,duration);
        }
    }

    static void Blossom(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float duration,bool activation,bool peak,bool finale)
    {
        Color rose=new("f29aa3"),orange=new("ee8548"),gold=new("ffcb6c"),core=new("fff0cb");
        using var orb=new Art(f,view);
        // Final energy trails are visual echoes within an existing single hit.
        int n=finale?3:1;
        for(int i=0;i<n;i++)
        {
            float s=(peak?.30f:.24f)*(i==0?1:.64f);
            Vector3 c=f.P(i==0?0:i==1?-.19f:.19f,.08f+(i==2?.18f:0),i==0?0:-.17f);
            float born=.035f+i*.105f;
            orb.Frustum(c-f.F*s,c-f.F*s*.47f,f.R,f.U,s*.15f,s*.87f,orange,rose,born,.88f,4,8);
            orb.Frustum(c-f.F*s*.47f,c+f.F*s*.47f,f.R,f.U,s*.87f,s*.87f,rose,gold,born,.89f,4,8);
            orb.Frustum(c+f.F*s*.47f,c+f.F*s,f.R,f.U,s*.87f,s*.13f,orange,core,born,.89f,4,8);
            for(int j=0;j<5;j++)
            {
                float angle=j*Tau/5;
                Vector3 d=f.R*Mathf.Cos(angle)+f.U*Mathf.Sin(angle),v=f.F.Cross(d);
                orb.Tri(c+d*s*1.4f,c+d*s*.55f+v*s*.38f,c+d*s*.55f-v*s*.38f,A(gold,.86f),born+.03f,.89f,4);
            }
        }
        Show(parent,orb,target,duration,activation?Vector3.Zero:target-root);
        using var bloom=new Art(f,view);
        for(int i=0;i<5;i++)
        {
            float angle=i*Tau/5;Vector3 d=f.R*Mathf.Cos(angle)+f.U*Mathf.Sin(angle),side=f.F.Cross(d);
            float radius=peak?.66f:.52f;
            bloom.Tri(d*radius,d*.12f+side*.12f,d*.12f-side*.12f,A(rose,.77f),.45f+i*.022f,.91f,1);
            bloom.Ribbon(d*.1f,d*radius,.021f,.002f,A(core,.89f),.46f+i*.022f,.93f);
        }
        Sparks(bloom,Vector3.Zero,peak?.74f:.59f,orange,peak,.54f);
        Show(parent,bloom,target,duration);
    }
}
