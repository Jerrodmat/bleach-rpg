using Godot;
using System;

namespace Adventure;

/// <summary>Final sixteen authored Soul Reaper visual profiles.
/// TV-original/one-shot/game-adapted techniques are labeled accurately below.
/// No combat rules, damage, titles, colliders or character transforms.</summary>
internal static partial class ZanSecondarySignatures
{
    static bool HasFinalBlades(string? name)=>name is
        "Storm Verse" or "Rain Clinic" or "Furnace Hook" or "Triple Gale" or
        "Prism Haze" or "Storm Catcher" or "Mutiny" or "Folded Path" or
        "Dark Parasol" or "Hanging Bloom" or "Caged Fists" or "Grasshopper" or
        "Four Gates" or "Paper Hawk" or "Bear Print" or "Hunger Blade";

    static void DrawFinalBlades(Node3D parent,string name,Frame f,Frame floor,
        Vector3 root,Vector3 target,Vector3 view,float reach,float spread,float duration,
        bool activation,bool peak,bool finale)
    {
        switch(name)
        {
            case "Storm Verse": HadoVerse(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            case "Rain Clinic": KaidoRain(parent,floor,target,view,spread,duration,activation,peak,finale);break;
            case "Furnace Hook": RaikaFlare(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Triple Gale": ReppuWind(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Prism Haze": RainbowFog(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Storm Catcher": ChargeReturn(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            case "Mutiny": RebelSteel(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            case "Folded Path": FoldDoor(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Dark Parasol": UmbrellaDraw(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Hanging Bloom": HangingPollen(parent,floor,target,view,spread,duration,activation,peak,finale);break;
            case "Caged Fists": ChainedArms(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            case "Grasshopper": MashiroKick(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Four Gates": BarrierGates(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
            case "Paper Hawk": ScriptBirds(parent,f,root,target,view,reach,duration,activation,peak,finale);break;
            case "Bear Print": PawImprint(parent,f,floor,target,view,spread,duration,activation,peak,finale);break;
            case "Hunger Blade": HungryEdge(parent,f,floor,root,target,view,reach,spread,duration,activation,peak,finale);break;
        }
    }

    // Hadō is a spell discipline, not Bankai. Original concentric glyphs
    // are abstract geometry, not purported Japanese writing.
    static void HadoVerse(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color indigo=new("536cbb"),white=new("e6f4f4"),blue=new("93c8ee");
        using var a=new Art(f,view);
        Vector3 c=f.P(0,.15f,.32f);
        for(int i=0;i<3;i++)
        {
            float r=.25f+i*.14f+(peak?.07f:0);
            AngularRing(a,c+f.F*.07f*i,f.R,f.U,r,.018f,A(i%2==0?blue:indigo,.86f),
                .025f+i*.06f,.75f+i*.06f,6+i*2,0,i*.24f);
        }
        for(int i=0;i<6;i++)
        {
            float angle=i*Tau/6;
            Vector3 d=f.R*Mathf.Cos(angle)+f.U*Mathf.Sin(angle);
            a.Ribbon(c+d*.60f,c+d*.42f,.017f,.008f,white,.12f+i*.02f,.80f);
        }
        if(!activation)
        {
            Vector3 tip=f.P(0,.15f,reach);
            if(finale)
            {
                a.Blade(c,tip,f.R,peak?.19f:.14f,A(indigo,.82f),white,.17f,.80f);
                for(int j=0;j<4;j++)a.Ribbon(c+f.P(.10f*Mathf.Cos(j*Tau/4),.10f*Mathf.Sin(j*Tau/4),0),
                    tip,.020f,.004f,A(blue,.85f),.19f+j*.025f,.86f);
            }
            else BoltLine(a,c,tip,.047f,white,.15f,.82f);
        }
        Show(parent,a,root,duration);
        using var impact=new Art(f,view);
        if(!activation)Sparks(impact,Vector3.Zero,finale?(peak?1.05f:.80f):.62f,blue,peak,.38f);
        AngularRing(impact,Vector3.Zero,f.R,f.U,finale?.73f:.42f,.023f,A(white,.78f),.33f,.93f,8);
        Show(parent,impact,target,duration);
    }

    // Kaidō recovery field: many small pale water threads fall vertically,
    // unlike the two restorative pools of Golden Baths. Existing heal owns HP.
    static void KaidoRain(Node3D parent,Frame floor,Vector3 target,Vector3 view,
        float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color mint=new("a0d6c7"),pale=new("effbe8"),water=new("669bb1");
        float r=activation?1.4f:Mathf.Clamp(spread,1.2f,5.3f);
        using var a=new Art(floor,view);
        int count=peak?34:24;
        for(int i=0;i<count;i++)
        {
            Vector3 p=floor.Circle(i*2.399963f,r*(.20f+.74f*Seed(i)),.25f+.80f*Seed(i+3));
            Vector3 end=p-Vector3.Up*(.25f+.36f*Seed(i+5));
            a.Ribbon(p,end,.012f,.002f,A(i%3==0?pale:mint,.76f),.035f+Seed(i)*.28f,.91f,6);
            if(i%3==0)a.Ring(floor.Circle(i*2.399963f,r*(.20f+.74f*Seed(i)),-.93f),
                .08f+.06f*Seed(i+4),.011f,A(water,.67f),.42f+Seed(i)*.14f,.95f,0,0,Tau,12);
        }
        for(int j=0;j<(finale?3:2);j++)
            a.Ring(Vector3.Up*-.925f,r*(.42f+.28f*j),.022f,A(pale,.73f),.18f+j*.12f,.96f,1);
        Show(parent,a,target,duration);
    }

    // TV-original Amagai's Raika; named TV-only advanced title already exists.
    // Broad hook and clustered rising flame tongues, not Yamamoto's fire shell.
    static void RaikaFlare(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color coal=new("633737"),red=new("bd493d"),gold=new("f3a253"),hot=new("ffe4a3");
        using var a=new Art(f,view);
        float len=activation||finale?1.82f:reach;
        Vector3 h=f.P(0,-.09f,.20f),elbow=f.P(0,.15f,len*.70f),tip=f.P(.51f,.36f,len*.95f);
        a.Ribbon(h,elbow,.051f,.092f,coal,.03f,.79f);
        a.Blade(elbow,tip,f.R,peak?.25f:.17f,red,gold,.07f,.84f);
        a.Blade(tip,tip-f.F*.32f+f.U*.18f,f.R,.099f,red,hot,.09f,.86f);
        for(int i=0;i<7;i++)
        {
            float x=i/7f;Vector3 p=elbow.Lerp(tip,x);
            a.Tri(p-f.R*.08f,p+f.R*.06f,p+f.U*(.25f+.13f*Seed(i)),A(gold,.85f),.13f+i*.025f,.93f,3);
        }
        Show(parent,a,root,duration);
        using var ring=new Art(floor,view);
        float r=finale?Mathf.Clamp(spread,1.3f,5.2f):.72f;
        int n=finale?(peak?18:13):5;
        for(int i=0;i<n;i++)
        {
            float t=i*Tau/n;Vector3 p=floor.Circle(t,r*.75f,-.93f);
            Vector3 q=floor.Circle(t+.12f,r*.91f,-.30f+.34f*Seed(i));
            Vector3 side=Vector3.Up.Cross(q-p).Normalized();
            if(side.LengthSquared()<.001f)side=floor.R;
            ring.Tri(p-side*.10f,p+side*.10f,q,A(red,.86f),.20f+i*.02f,.92f,3);
            ring.Tri(p-side*.035f,p+side*.035f,p.Lerp(q,.72f),A(hot,.88f),.24f+i*.02f,.92f,3);
        }
        if(finale)ring.Ring(Vector3.Up*-.94f,r,.035f,A(red,.78f),.24f,.94f,1);
        Show(parent,ring,target,duration);
    }

    // TV-original Reppu: three remote whirling sharp steel edges.
    static void ReppuWind(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color sea=new("6da7aa"),silver=new("dcece9"),dark=new("3f6272");
        using var a=new Art(f,view);
        float len=activation?1.42f:finale?1.7f:reach;
        for(int i=0;i<3;i++)
        {
            float turn=i*Tau/3;
            Vector3 P(float t)=>f.P(Mathf.Cos(turn+t*Tau)*.37f,Mathf.Sin(turn+t*Tau)*.32f,len*t);
            for(int j=0;j<25;j++)
            {
                float t=j/25f,u=(j+1)/25f;
                a.Ribbon(P(t),P(u),.026f,.012f,A(sea,.80f),.045f+t*.15f,.89f);
            }
            Vector3 b=P(.91f),d=P(1);
            a.Blade(b,d+f.F*.32f,f.R,peak?.10f:.075f,dark,silver,.15f+i*.06f,.91f);
        }
        Show(parent,a,root,duration);
        if(finale)
        {
            using var circle=new Art(floor,view);
            float r=Mathf.Clamp(spread,1.1f,5.2f);
            for(int k=0;k<3;k++)
            {
                float angle=k*Tau/3;
                circle.Ring(Vector3.Up*-.75f,r,.046f,A(sea,.83f),.17f+k*.09f,.94f,5,angle,Tau*.27f,20);
                Vector3 p=floor.Circle(angle+1.50f,r,-.75f),q=floor.Circle(angle+1.90f,r,-.55f);
                circle.Blade(p,q,floor.R,.098f,dark,silver,.22f+k*.09f,.94f,5);
            }
            Show(parent,circle,target,duration);
        }
    }

    // TV-original Nijigasumi: luminous triangular facets and split spectrum.
    // Distinct from Nanao's rectangular mirror or Aizen's broken shadows.
    static void RainbowFog(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color pearl=new("e8eef3"),blue=new("8ab9df"),rose=new("d19bc7"),green=new("a6d6ad");
        Color[] colors=[blue,rose,green,pearl];
        using var a=new Art(f,view);
        Vector3 c=f.P(0,.10f,.40f),v=f.P(0,.46f,.44f),p=f.P(-.34f,-.17f,.44f),q=f.P(.34f,-.17f,.44f);
        a.Tri(v,p,q,A(pearl,.72f),.04f,.84f);
        a.Tri(v,c,p,A(blue,.87f),.05f,.85f);
        a.Tri(v,q,c,A(rose,.76f),.05f,.85f);
        if(!activation&&!finale)
        {
            for(int i=0;i<4;i++)
            {
                Vector3 d=f.P((i-1.5f)*.16f,.10f,reach);
                a.Ribbon(c,d,.019f,.005f,A(colors[i],.88f),.13f+i*.035f,.90f);
            }
        }
        Show(parent,a,root,duration);
        using var facets=new Art(floor,view);
        float r=finale?Mathf.Clamp(spread,1.3f,5.2f):.63f;
        int n=finale?7:3;
        for(int i=0;i<n;i++)
        {
            float angle=i*Tau/n;
            Vector3 b=floor.Circle(angle,r*.68f,-.73f),top=b+Vector3.Up*(peak?.92f:.76f);
            Vector3 side=floor.P(-Mathf.Sin(angle),0,Mathf.Cos(angle))*.19f;
            facets.Tri(b-side,b+side,top,A(colors[i%4],.71f),.15f+i*.05f,.93f,2);
            facets.Ribbon(b-side,top,.013f,.006f,pearl,.20f+i*.05f,.94f,2);
            facets.Ribbon(top,b+side,.013f,.006f,pearl,.20f+i*.05f,.94f,2);
            if(finale)facets.Ribbon(top,floor.Circle(angle+.42f,r*.30f,.25f),.015f,.002f,A(colors[(i+1)%4],.81f),.26f+i*.045f,.94f);
        }
        Show(parent,facets,target,duration);
    }

    // TV-original Arazome Shigure: a charge-retaining blade, then a
    // sharp returning fan. Existing ward only; no reflection mechanic.
    static void ChargeReturn(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color copper=new("bd8061"),amber=new("e9cc75"),white=new("fff3cb"),dark=new("564859");
        using var a=new Art(f,view);
        Vector3 low=f.P(0,-.22f,.13f),high=f.P(.12f,.53f,.68f);
        a.Blade(low,high,f.R,.097f,dark,copper,.03f,.78f);
        for(int k=0;k<(peak?5:3);k++)
        {
            float radius=.20f+k*.075f;
            AngularRing(a,low.Lerp(high,(k+1f)/(peak?6:4)),f.R,f.U,radius,.025f,A(amber,.84f),.045f+k*.035f,.88f,8,2,.16f*k);
        }
        if(!activation&&finale)
        {
            for(int i=0;i<4;i++)
            {
                Vector3 start=high+f.P((i-1.5f)*.09f,0,.05f),tip=f.P((i-1.5f)*.08f,.13f,reach);
                BoltLine(a,start,tip,.025f,A(i%2==0?white:amber,.90f),.18f+i*.04f,.84f);
            }
        }
        else if(!activation)a.Blade(high,f.P(0,.13f,reach),f.R,.047f,copper,white,.16f,.80f);
        Show(parent,a,root,duration);
        using var hit=new Art(f,view);
        if(finale)AngularRing(hit,Vector3.Zero,f.R,f.U,peak?.86f:.67f,.023f,A(white,.84f),.38f,.92f,10);
        else AngularRing(hit,Vector3.Zero,f.R,f.U,.45f,.032f,A(copper,.84f),.22f,.91f,6,2);
        if(!activation)Sparks(hit,Vector3.Zero,peak?.73f:.53f,white,peak,.40f);
        Show(parent,hit,target,duration);
    }

    // TV-original Muramasa rebel weapon motif. No brainwashing, ally
    // inversion, enemy AI, summoned sword combatant or extra damage.
    static void RebelSteel(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color ink=new("362638"),purple=new("9a769f"),steel=new("c9c0d0");
        using var a=new Art(f,view);
        float len=activation?1.6f:reach;
        Vector3 c=f.P(0,.20f,0);
        for(int i=0;i<(finale?5:3);i++)
        {
            float x=(i-(finale?2f:1f))*.26f;
            Vector3 p=f.P(x,.28f,-.10f),q=f.P(x*.43f,.02f,len*.53f),t=f.P(x*.17f,.18f,len);
            a.Blade(q,t,f.R,.053f,ink,steel,.07f+i*.035f,.87f);
            Vector3 bend=p.Lerp(q,.5f)+f.U*.24f;
            for(int j=0;j<20;j++)
                a.Ribbon(QuadPath(p,bend,q,j/20f),QuadPath(p,bend,q,(j+1)/20f),.012f,.005f,A(purple,.82f),.04f+i*.025f,.90f);
            a.Ribbon(c,p,.013f,.009f,A(steel,.76f),.10f+i*.025f,.90f);
        }
        Show(parent,a,root,duration);
        using var echo=new Art(f,view);
        for(int i=0;i<(peak?5:4);i++)
        {
            float x=(i-2)*.17f;
            echo.Blade(f.P(x,-.22f,0),f.P(-x,.32f,.09f),f.R,.035f,ink,purple,.32f+i*.045f,.92f);
        }
        Show(parent,echo,target,duration);
    }

    static void DoorOutline(Art a,Vector3 center,Vector3 x,Vector3 y,float w,float h,Color dark,Color light,float born,float end)
    {
        Vector3 p=center-x*w-y*h,q=center+x*w-y*h,r=center+x*w+y*h,s=center-x*w+y*h;
        a.Ribbon(p,q,.034f,.034f,dark,born,end);
        a.Ribbon(q,r,.034f,.034f,dark,born,end);
        a.Ribbon(r,s,.034f,.034f,dark,born,end);
        a.Ribbon(s,p,.034f,.034f,dark,born,end);
        a.Ribbon(p,r,.015f,.003f,A(light,.87f),born+.05f,end);
        a.Ribbon(q,s,.015f,.003f,A(light,.87f),born+.07f,end);
    }

    // TV-original Raiku: offset paired apertures imply space folding, not
    // actual portals, teleports, alternate damage source or screen effect.
    static void FoldDoor(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color dark=new("554768"),light=new("d2b9ec"),silver=new("ddd6e6");
        using var start=new Art(f,view);
        DoorOutline(start,f.P(0,.15f,.32f),f.R,f.U,.38f,.62f,dark,light,.04f,.75f);
        if(!activation&&!finale)
        {
            Vector3 p=f.P(0,.15f,.32f),q=f.P(.28f,.33f,reach*.56f),r=f.P(0,.15f,reach);
            start.Ribbon(p,q,.024f,.015f,A(light,.89f),.12f,.81f);
            start.Ribbon(q,r,.015f,.004f,A(silver,.91f),.17f,.84f);
        }
        Show(parent,start,root,duration);
        using var end=new Art(floor,view);
        if(finale)
        {
            float r=Mathf.Clamp(spread*.74f,1.2f,4.3f);
            for(int i=0;i<(peak?4:3);i++)
            {
                float t=i*Tau/(peak?4:3);
                Vector3 c=floor.Circle(t,r,-.05f),side=floor.P(-Mathf.Sin(t),0,Mathf.Cos(t));
                DoorOutline(end,c,side,Vector3.Up,.35f,.66f,dark,light,.18f+i*.07f,.95f);
            }
        }
        else DoorOutline(end,floor.P(0,.15f,0),floor.R,Vector3.Up,peak?.49f:.39f,.69f,dark,silver,.27f,.92f);
        Show(parent,end,target,duration);
    }

    // TV-original Sumitsukigasa: dark open umbrella ribs and inward force
    // accents. No collision shield, reflection or literal absorption.
    static void UmbrellaDraw(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color black=new("373044"),violet=new("8370a4"),silver=new("c6bfd8");
        using var a=new Art(floor,view);
        float r=activation?1.05f:finale?1.18f:Mathf.Clamp(spread*.66f,1.1f,3.50f);
        Vector3 pole=Vector3.Up*.83f;
        a.Ribbon(pole,Vector3.Up*-.38f,.029f,.016f,silver,.035f,.85f);
        for(int i=0;i<8;i++)
        {
            float t=i*Tau/8,u=(i+1)*Tau/8;
            Vector3 p=floor.Circle(t,r,.18f),q=floor.Circle(u,r,.18f);
            a.Tri(pole,p,q,A(i%2==0?black:violet,.59f),.06f+i*.024f,.89f,2);
            a.Ribbon(pole,p,.023f,.010f,A(silver,.85f),.08f+i*.024f,.91f,2);
            a.Ribbon(p,q,.018f,.018f,A(violet,.87f),.12f+i*.023f,.92f,2);
        }
        for(int i=0;i<(peak?14:10);i++)
        {
            float t=i*2.399963f;
            Vector3 p=floor.Circle(t,r*.98f,-.73f),q=p.Lerp(pole,.58f);
            a.Ribbon(p,q,.018f,.004f,A(violet,.74f),.24f+Seed(i)*.12f,.94f,2);
        }
        Show(parent,a,target,duration);
        if(finale&&!activation)
        {
            using var ray=new Art(f,view);
            for(int j=0;j<5;j++)
                ray.Blade(f.P((j-2)*.13f,.16f,.12f),f.P((j-2)*.05f,.12f,reach),f.R,.035f,black,silver,.11f+j*.045f,.87f);
            Show(parent,ray,root,duration);
        }
    }

    // TV-original Benishidare: downward bell-like flowers and small pollen
    // grains, distinct from Plum Spark projectile and Byakuya blade petals.
    static void HangingPollen(Node3D parent,Frame floor,Vector3 target,Vector3 view,
        float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color branch=new("68536b"),pink=new("d68eac"),pale=new("f5cfca"),seed=new("f4dba6");
        using var a=new Art(floor,view);
        float radius=activation?1.35f:Mathf.Clamp(spread*.85f,1.4f,5.3f);
        int n=peak?10:7;
        for(int i=0;i<n;i++)
        {
            float ang=i*Tau/n,birth=.035f+i*.035f;
            Vector3 origin=floor.Circle(ang,radius*.38f,1.22f),end=floor.Circle(ang,radius*.87f,.55f);
            Vector3 middle=floor.Circle(ang,radius*.66f,1.37f);
            for(int j=0;j<12;j++)
                a.Ribbon(QuadPath(origin,middle,end,j/12f),QuadPath(origin,middle,end,(j+1)/12f),.024f,.013f,branch,birth,.87f);
            for(int j=0;j<5;j++)
            {
                float t=j*Tau/5;Vector3 d=floor.P(Mathf.Cos(t),0,Mathf.Sin(t)),side=Vector3.Up.Cross(d);
                a.Tri(end+d*.07f,end+d*.21f+side*.057f-Vector3.Up*.22f,
                    end+d*.21f-side*.057f-Vector3.Up*.22f,A(j%2==0?pink:pale,.87f),birth+.09f,.93f);
            }
            for(int j=0;j<(finale?5:3);j++)
            {
                Vector3 p=end+floor.P((Seed(i*5+j)-.5f)*.25f,-.21f-j*.12f,(Seed(i*7+j)-.5f)*.19f);
                a.Tri(p-floor.R*.035f,p+floor.R*.035f,p-Vector3.Up*.065f,A(seed,.80f),birth+.16f+j*.046f,.95f,6);
            }
        }
        Show(parent,a,target,duration);
    }

    // TV-original Daichimaru: paired square cuffs joined by a visible
    // chain, not Kensei's bare repeated contact or a restraint on opponents.
    static void ChainedArms(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color dark=new("3b4256"),metal=new("9ba9ba"),gold=new("d4b076");
        using var a=new Art(f,view);
        float s=peak?1.2f:1;
        Vector3 left=f.P(-.54f,.12f,0),right=f.P(.54f,.12f,.06f);
        foreach(int side in new[]{-1,1})
        {
            Vector3 p=side<0?left:right,q=p+f.F*.29f*s;
            a.Frustum(p-f.F*.24f*s,p,f.R,f.U,.13f*s,.21f*s,dark,metal,.04f,.82f,4,4);
            a.Frustum(p,q,f.R,f.U,.21f*s,.21f*s,metal,gold,.07f,.85f,4,4);
            a.Frustum(q,q+f.F*.19f*s,f.R,f.U,.21f*s,.12f*s,dark,metal,.10f,.87f,4,4);
        }
        LinkArc(a,left,f.P(0,-.68f,-.04f),right,.030f,dark,gold,.07f,.88f,4,24);
        Show(parent,a,target,duration,activation?Vector3.Zero:target-root);
        if(!activation)
        {
            using var link=new Art(f,view);
            LinkArc(link,f.P(0,.11f,.14f),f.P(.22f,-.29f,reach*.46f),f.P(0,.11f,reach),
                .021f,dark,metal,.09f,.79f,0,28);
            if(finale)
            {
                AngularRing(link,f.P(0,.13f,reach),f.R,f.U,.64f,.040f,A(gold,.83f),.34f,.92f,4);
                Sparks(link,f.P(0,.13f,reach),.74f,metal,peak,.42f);
            }
            Show(parent,link,root,duration);
        }
    }

    // Mashiro's kick sequence: obvious boot-like leading arc and green
    // heel strokes. Existing movement remains authoritative.
    static void MashiroKick(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color dark=new("4b6c58"),green=new("8ed18d"),white=new("e4f1bb");
        using var a=new Art(f,view);
        float s=peak?1.15f:1;
        Vector3 ankle=f.P(-.14f,.42f,-.12f),heel=f.P(-.08f,-.03f,.22f),toe=f.P(.18f,.02f,.64f);
        a.Frustum(ankle,heel,f.R,f.F,.10f*s,.13f*s,dark,green,.04f,.82f,4,6);
        a.Frustum(heel,toe,f.R,f.U,.13f*s,.08f*s,green,white,.07f,.85f,4,6);
        for(int i=0;i<3;i++)
            a.Ribbon(heel+f.P((i-1)*.053f,-.11f,.02f),toe+f.P((i-1)*.03f,-.08f,0),.019f,.009f,white,.10f,.85f,4);
        for(int i=0;i<6;i++)
        {
            Vector3 p=f.P((Seed(i)-.5f)*.41f,.18f+Seed(i+3)*.36f,-.35f);
            a.Ribbon(p-f.F*.39f,p,.022f,.004f,A(green,.83f),.07f+Seed(i)*.11f,.90f,4);
        }
        Show(parent,a,target,duration,activation||finale?Vector3.Zero:target-root);
        using var hit=new Art(floor,view);
        float r=finale?Mathf.Clamp(spread,1.2f,5.3f):.65f;
        for(int i=0;i<3;i++)
            hit.Ring(Vector3.Up*(-.76f+i*.18f),r*(.94f-i*.17f),.035f,A(i==1?white:green,.82f),
                .20f+i*.10f,.95f,1,.35f+i*.65f,Tau*.43f,28);
        Show(parent,hit,target,duration);
    }

    // Hachigen's barriers; four distinct border silhouettes rather than
    // Sixfold Seal's bars. No collision, cage, or forced movement.
    static void BarrierGates(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color rose=new("bc8ec0"),silver=new("e8d9e9"),dark=new("646185");
        using var a=new Art(floor,view);
        float r=finale?Mathf.Clamp(spread*.78f,1.4f,5.2f):activation?1.15f:.84f;
        for(int i=0;i<4;i++)
        {
            float angle=i*Tau/4;
            Vector3 c=floor.Circle(angle,r,.20f);
            Vector3 x=floor.P(-Mathf.Sin(angle),0,Mathf.Cos(angle));
            float b=.035f+i*.055f;
            DoorOutline(a,c,x,Vector3.Up,r*.57f,peak?.86f:.74f,dark,rose,b,.92f);
            Vector3 top=c+Vector3.Up*.74f;
            a.Tri(top-x*.21f,top+x*.21f,top+Vector3.Up*.28f,A(silver,.83f),b+.05f,.94f);
            a.Ribbon(top,top-x*r*.57f,.020f,.008f,A(rose,.77f),b+.10f,.94f);
        }
        if(finale)a.Ring(Vector3.Up*-.93f,r,.035f,A(silver,.72f),.45f,.95f,2,Mathf.Pi/4,Tau,4);
        Show(parent,a,target,duration);
        if(!activation&&!finale)
        {
            using var line=new Art(f,view);
            line.Blade(f.P(0,.16f,.12f),f.P(0,.16f,reach),f.R,.032f,rose,silver,.06f,.84f);
            Show(parent,line,root,duration);
        }
    }

    static void PaperBirdShape(Art a,Vector3 center,float scale,Color ivory,Color ink,float birth,float end,int motion)
    {
        Frame f=a.Frame;
        Vector3 nose=center+f.F*.34f*scale,spine=center+f.U*.13f*scale,
            tail=center-f.F*.35f*scale;
        for(int s=-1;s<=1;s+=2)
        {
            Vector3 elbow=center+f.P(s*.19f*scale,.055f*scale,.08f*scale),
                wing=center+f.P(s*.46f*scale,.09f*scale,-.17f*scale);
            a.Tri(nose,spine,elbow,ivory,birth,end,motion);
            a.Tri(elbow,spine,wing,A(ink,.86f),birth+.01f,end,motion);
            a.Tri(wing,spine,tail,ivory,birth+.02f,end,motion);
            a.Ribbon(spine,wing,.009f*scale,.004f*scale,ink,birth+.02f,end,motion);
        }
    }

    // Taka is from the anniversary one-shot, not known personal Bankai.
    // Original folded-paper-like energy hawks emphasize folded geometry.
    static void ScriptBirds(Node3D parent,Frame f,Vector3 root,Vector3 target,Vector3 view,
        float reach,float duration,bool activation,bool peak,bool finale)
    {
        Color ivory=new("eee6d8"),ink=new("564154"),rose=new("b29aa4");
        using var a=new Art(f,view);
        int n=finale?(peak?8:6):peak?4:3;float len=activation?1.7f:reach;
        for(int i=0;i<n;i++)
        {
            float t=(i+.45f)/n,val=Seed(i+2);
            Vector3 c=f.P((Seed(i)-.5f)*.86f,.16f+(val-.5f)*.55f,len*t);
            PaperBirdShape(a,c,(peak?.58f:.49f)*(.75f+.25f*val),ivory,ink,.04f+t*.17f,.90f,0);
            a.Ribbon(c-f.F*.36f,c-f.F*.11f,.013f,.003f,A(rose,.73f),.06f+t*.17f,.90f);
        }
        Show(parent,a,root,duration);
        using var flock=new Art(f,view);
        for(int j=0;j<(finale?4:2);j++)
        {
            float x=(j-(finale?1.5f:.5f))*.23f;
            PaperBirdShape(flock,f.P(x,.20f+Seed(j)*.28f,.04f),.37f,ivory,ink,.28f+j*.075f,.93f,1);
        }
        Show(parent,flock,target,duration);
    }

    // Existing one-shot bear strike remains unnamed; large stylized distinct
    // paw pad plus four toes, ward/point/radial authority unchanged.
    static void PawImprint(Node3D parent,Frame f,Frame floor,Vector3 target,Vector3 view,
        float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color black=new("3d303b"),bronze=new("9b7559"),pale=new("d9b891");
        using var a=new Art(f,view);
        float s=peak?1.25f:1;
        Vector3 center=f.P(0,-.15f,0);
        a.Frustum(center-f.F*.12f,center+f.F*.09f,f.R,f.U,.27f*s,.39f*s,black,bronze,.04f,.85f,4,8);
        a.Frustum(center+f.F*.09f,center+f.F*.20f,f.R,f.U,.39f*s,.24f*s,bronze,pale,.06f,.87f,4,8);
        for(int i=0;i<4;i++)
        {
            float x=(i-1.5f)*.23f*s,y=.37f*s+.07f*s*Mathf.Sin(i*Mathf.Pi/3);
            Vector3 c=f.P(x,y,.02f);
            a.Frustum(c-f.F*.08f,c+f.F*.14f,f.R,f.U,.10f*s,.12f*s,black,bronze,.10f+i*.025f,.89f,4,6);
            a.Blade(c+f.U*.10f*s,c+f.U*.25f*s,f.R,.058f*s,bronze,pale,.15f+i*.025f,.91f,4);
        }
        Show(parent,a,target,duration,activation?Vector3.Zero:f.F*.55f);
        using var stamp=new Art(floor,view);
        float r=activation?1.2f:finale?.87f:Mathf.Clamp(spread,1.2f,4.3f);
        stamp.Ring(Vector3.Up*-.93f,r,.033f,A(bronze,.82f),.29f,.94f,1);
        for(int i=0;i<4;i++)
        {
            Vector3 p=floor.P((i-1.5f)*r*.26f,-.92f,r*.35f);
            stamp.Ribbon(p,p+floor.F*r*.44f,.037f,.008f,A(pale,.88f),.32f+i*.034f,.94f,1,Vector3.Up);
        }
        Show(parent,stamp,target,duration);
    }

    // TV-original Bakkoto artifact, not normal Zanpakuto or canon Bankai.
    // Jagged grained edge and branching thorns, no new drain, injury or
    // world deformation beyond the game's existing spirit stat.
    static void HungryEdge(Node3D parent,Frame f,Frame floor,Vector3 root,Vector3 target,Vector3 view,
        float reach,float spread,float duration,bool activation,bool peak,bool finale)
    {
        Color dark=new("412d3c"),rust=new("956c64"),bone=new("d1bdaa"),green=new("86916d");
        using var a=new Art(f,view);
        float len=activation||finale?1.7f:reach;
        for(int i=0;i<16;i++)
        {
            float t=i/16f,u=(i+1)/16f;
            Vector3 p=f.P(Mathf.Sin(t*Tau)*.13f,.11f,len*t),q=f.P(Mathf.Sin(u*Tau)*.13f,.11f,len*u);
            float w=(peak?.13f:.105f)*(1-t*.72f),v=(peak?.13f:.105f)*(1-u*.72f);
            a.Ribbon(p,q,w,v,dark,.03f+t*.12f,.86f);
            a.Ribbon(p+f.U*.021f,q+f.U*.021f,w*.31f,v*.28f,rust,.04f+t*.12f,.88f);
            if(i%2==0)
            {
                int side=(i/2)%2==0?1:-1;
                Vector3 tip=p+f.P(side*w*2,.12f+Seed(i)*.10f,.10f);
                a.Tri(p,q,tip,A(bone,.90f),.08f+t*.13f,.91f);
            }
        }
        Show(parent,a,root,duration);
        using var spikes=new Art(floor,view);
        float r=finale?Mathf.Clamp(spread,1.2f,5.2f):.67f;
        for(int i=0;i<(finale?(peak?14:11):5);i++)
        {
            float ang=i*2.399963f;
            Vector3 p=floor.Circle(ang,r*.25f,-.93f),q=floor.Circle(ang+.18f,r*.62f,-.62f),
                tip=floor.Circle(ang+.29f,r*.87f,-.40f+.32f*Seed(i));
            spikes.Blade(p,q,floor.R,.057f,dark,green,.18f+i*.022f,.90f,1);
            spikes.Blade(q,tip,floor.R,.039f,rust,bone,.22f+i*.022f,.93f,1);
        }
        Show(parent,spikes,target,duration);
    }
}
