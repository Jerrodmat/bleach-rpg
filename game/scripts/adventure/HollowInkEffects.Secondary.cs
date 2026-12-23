using Godot;

namespace Adventure;

// Shares the original one-mesh Sketch shader, timing envelope and ink stroke
// helpers. No per-particle scene nodes, no update loop or combat decisions.
internal static partial class HollowInkEffects
{
    internal static bool HasSecondary(string? school) => school is
        "Fish Spines" or "Six Footfalls" or "Screech Nest" or "Nettle Lamp" or
        "Broken Shackle" or "Sand Eel" or "Body Thief" or "Knit Bone";

    static void Tip(Sketch art,Vector3 p,Vector3 tip,float halfWidth,Color tint,float born,float end)
    {
        float w=halfWidth;
        art.Tri(p+art.At(-w,0,0),p+art.At(w,0,0),tip,tint,born,end);
        art.Tri(p+art.At(0,-w,0),p+art.At(0,w,0),tip,tint.Darkened(.22f),born,end);
    }

    // A ring at an arbitrary anchor: floor=false is perpendicular to aim,
    // floor=true follows the horizontal wave plane. No global scale animation.
    static void Band(Sketch art,Vector3 anchor,float r,float width,Color tint,float born,float end,
        bool floor,int segments=20,float start=0,float arc=6.283185307f)
    {
        Vector3 Point(float radius,float a)=>floor
            ?anchor+art.At(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius)
            :anchor+art.At(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,0);
        for(int i=0;i<segments;i++)
        {
            float a=start+arc*i/segments,b=start+arc*(i+1)/segments;
            art.Quad(Point(r-width,a),Point(r,a),Point(r,b),Point(r-width,b),tint,born,end);
        }
    }

    // Jaw teeth are faceted bone rather than translucent generic claws.
    // Anchored at the true cast endpoint, never at a made-up collision target.
    static void Jaw(Sketch art,Vector3 c,float scale,float born,Color rim,bool crush)
    {
        int teeth=crush?7:5;
        for(int side=-1;side<=1;side+=2)
        {
            for(int i=0;i<teeth;i++)
            {
                float x=(i-(teeth-1)/2f)*.21f*scale;
                float round=1f-Mathf.Clamp(Mathf.Abs(x)/(scale*.79f),0,1);
                float y=side*(.27f+.20f*round)*scale;
                var root=c+art.At(x,y,-.17f*scale);
                float length=(.12f+.18f*round)*scale;
                Tip(art,root,root+art.At(-x*.08f,-side*length,.10f*scale),.075f*scale,Bone,born+i*.013f,.87f);
                if(i+1<teeth)
                    art.Brush(root,root+art.At(.21f*scale,0,.015f),.063f*scale,.052f*scale,rim,born,.8f);
            }
        }
    }

    static void Link(Sketch art,Vector3 p,float scale,bool vertical,Color tint,float born,float end)
    {
        Vector3 Point(float t,float f)=>p+(vertical
            ?art.At(0,Mathf.Cos(t)*.15f*scale*f,Mathf.Sin(t)*.25f*scale*f)
            :art.At(Mathf.Cos(t)*.15f*scale*f,0,Mathf.Sin(t)*.25f*scale*f));
        for(int i=0;i<12;i++)
        {
            float a=i*Mathf.Tau/12,b=(i+1)*Mathf.Tau/12;
            art.Quad(Point(a,.65f),Point(a,1),Point(b,1),Point(b,.65f),tint,born,end);
        }
    }

    static bool DrawSecondary(Sketch art,string school,float reach,float radius,float size,bool last,Color aura)
    {
        // Actual caster/target separation and actual authored point/wave shape
        // come from the same AbilityEffect call used by the damage resolver.
        float s=Mathf.Clamp(size,1f,1.67f);
        float r=radius>0?Mathf.Clamp(radius,.8f,6f):0;
        var target=art.At(0,0,reach*.96f);
        var bronze=new Color("c6a97d");
        var dark=new Color("422839");
        switch(school)
        {
            case "Fish Spines":
            {
                // Rush line / skeletal spine. No generic radial impact.
                int ribCount=last?7:3;
                for(int i=0;i<ribCount;i++)
                {
                    float f=(i+1f)/(ribCount+1),z=reach*f;
                    if(last)
                        art.Brush(art.At(0,.05f,z-reach/(ribCount+1)),art.At(0,.05f,z),
                            .046f*s,.055f*s,Bone,f*.15f,.75f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        var root=art.At(0,.06f,z);
                        var joint=art.At(side*(last?.42f:.27f)*s,.20f*s,z-.16f*s);
                        var tip=art.At(side*.52f*s,-.10f*s,z+.06f*s);
                        art.Brush(root,joint,.055f*s,.045f*s,Bone,f*.15f,.79f);
                        Tip(art,joint,tip,.064f*s,Bone,f*.15f,.84f);
                    }
                }
                Jaw(art,target,s*(last?1.16f:.88f),.14f,bronze,last);
                break;
            }
            case "Six Footfalls":
            {
                if(!last)
                {
                    for(int i=0;i<3;i++)for(int k=-1;k<=1;k+=2)
                    {
                        float z=reach*(.2f+.25f*i),delay=.10f*i;
                        var toe=art.At(k*Mathf.Min(.20f+z*.20f*s,z*.41f),-.79f,z);
                        Tip(art,toe,toe+art.At(k*.08f,-.06f,.28f*s),.12f*s,Crimson,delay,delay+.48f);
                        art.Brush(toe-art.At(0,0,.20f*s),toe,.025f*s,.06f*s,Bone,delay,.77f);
                    }
                }
                else
                {
                    // Landing Claws is a caster-centered wave. Six individual
                    // low slash sweeps stay inside the actual wave footprint.
                    float outer=r>0?r*.83f:1.3f;
                    for(int i=0;i<6;i++)
                    {
                        float a=i*Mathf.Tau/6;
                        Vector3 Point(float f)=>art.At(Mathf.Cos(a+f*.46f)*outer*f,-.87f+.32f*Mathf.Sin(f*Mathf.Pi),
                            Mathf.Sin(a+f*.46f)*outer*f);
                        for(int n=0;n<6;n++)
                        {
                            float f=(n+.7f)/7,b=(n+1.7f)/7;
                            art.Brush(Point(f),Point(b),(.025f+.12f*Mathf.Sin(f*Mathf.Pi))*s,
                                (.012f+.09f*Mathf.Sin(b*Mathf.Pi))*s,Crimson,.025f*i,.89f);
                        }
                    }
                }
                break;
            }
            case "Screech Nest":
            {
                var pod=new Color("c9778b");
                if(!last)
                {
                    for(int i=0;i<9;i++)
                    {
                        float a=i*2.399963f,f=.18f+.75f*Seed(i+6);
                        var p=art.At(Mathf.Cos(a)*.55f*s,Mathf.Sin(a)*.28f*s,reach*f);
                        var tip=p+art.At(0,.055f,.26f);
                        Tip(art,p,tip,.12f*s,pod,.025f*i,.82f);
                        Tip(art,p,tip-art.At(0,0,.41f),.10f*s,Bone,.025f*i,.76f);
                        art.Strip(p-art.At(0,0,Mathf.Min(.48f,reach*f)),p,.018f,.052f,pod,.025f*i,.85f);
                    }
                }
                else
                {
                    // Audible concept: directional oscillation builds into a
                    // localized pressure burst around the primary, not a
                    // caster-centered wave. No exact hitbox claim.
                    for(int i=0;i<3;i++)
                    {
                        float f=(i+1)/3f;
                        Band(art,art.At(0,0,reach*f),(.27f+.44f*f)*s,.065f*s,
                            Alpha(i%2==0?Crimson:pod,.83f),i*.09f,.86f,false,20);
                    }
                    for(int i=0;i<2;i++)
                        Band(art,target+art.At(0,-.68f+.08f*i,0),(.62f+.36f*i)*s,.045f*s,
                            Alpha(pod,.76f),.22f+i*.08f,.90f,true,16);
                    art.Shards(target,.50f*s,pod,9,.24f);
                }
                break;
            }
            case "Nettle Lamp":
            {
                var needle=new Color("bade83").Lerp(aura,.10f);
                if(!last)
                {
                    for(int i=-1;i<=1;i++)
                    {
                        var a=art.At(i*.15f*s,.08f,.08f);
                        var b=target+art.At(i*.12f*s,.15f,0);
                        art.Brush(a,b,.018f,.037f*s,needle,.04f*(i+1),.72f);
                        Tip(art,b-art.At(0,0,.25f*s),b,.055f*s,Bone,.06f,.79f);
                    }
                }
                else
                {
                    // Drop several short jagged filaments, then fade. They never
                    // anchor to an enemy node or suggest an actual immobilization.
                    for(int i=0;i<6;i++)
                    {
                        float a=i*Mathf.Tau/6;
                        var basePoint=target+art.At(Mathf.Cos(a)*.73f*s,-.35f,Mathf.Sin(a)*.55f*s);
                        Vector3 Knot(float f)=>basePoint+art.At(Mathf.Sin(f*8f+i)*.13f*s,1.73f*s*f,
                            Mathf.Cos(f*7f+i)*.09f*s);
                        for(int n=0;n<8;n++)
                        {
                            float f=n/8f,b=(n+1)/8f;
                            art.Brush(Knot(f),Knot(b),.019f*s,.023f*s,needle,.06f+.018f*i,.84f);
                        }
                        Tip(art,Knot(.15f),Knot(0),.065f*s,Bone,.16f,.90f);
                    }
                }
                break;
            }
            case "Broken Shackle":
            {
                var iron=new Color("b9a0d5");
                if(!last)
                {
                    for(int side=-1;side<=1;side+=2)for(int i=0;i<4;i++)
                    {
                        float f=(i+.5f)/4,z=reach*f;
                        var p=art.At(side*Mathf.Min(z*.23f,.56f*s),Mathf.Sin(f*Mathf.Pi)*.24f*s,z);
                        Link(art,p,s,i%2==0,i%3==0?bronze:iron,i*.043f,.84f);
                    }
                }
                else
                {
                    float outer=r>0?r*.81f:1.5f;
                    for(int i=0;i<8;i++)
                    {
                        float t=i*Mathf.Tau/8,rr=outer*(.78f+.17f*Seed(i+2));
                        var p=art.At(Mathf.Cos(t)*rr,-.79f+.20f*Seed(i+7),Mathf.Sin(t)*rr);
                        Link(art,p,s*.77f,i%2==0,iron,.10f+.02f*i,.86f);
                    }
                    Band(art,art.At(0,-.90f,0),outer*.83f,.046f,Alpha(bronze,.75f),.10f,.77f,true,20);
                }
                break;
            }
            case "Sand Eel":
            {
                var sand=new Color("bc9470");
                if(!last)
                {
                    // Dive Under is low and small. Blank center keeps player
                    // body readable; leave the true combat ring untouched.
                    float outer=r>0?r*.82f:1.5f;
                    for(int i=0;i<4;i++)
                        Band(art,art.At(0,-.90f,0),outer*(.48f+i*.14f),.10f*s,
                            Alpha(sand,.78f),.035f*i,.80f,true,8,i*1.43f,Mathf.Pi*.64f);
                    for(int i=0;i<10;i++)
                    {
                        float a=i*2.399963f,rr=outer*.73f*Seed(i+8);
                        var p=art.At(Mathf.Cos(a)*rr,-.84f,Mathf.Sin(a)*rr);
                        Tip(art,p,p+art.At(.10f,.18f+.12f*Seed(i),.10f),.045f*s,sand,.10f,.78f);
                    }
                }
                else
                {
                    Vector3 Trace(float f)=>art.At(Mathf.Sin(f*9f)*.18f*s,-.88f+.07f*Mathf.Sin(f*Mathf.Pi),reach*f);
                    for(int i=0;i<20;i++)
                    {
                        float f=i/20f,b=(i+1)/20f;
                        art.Brush(Trace(f),Trace(b),.10f*s,.12f*s,sand,f*.12f,.76f);
                    }
                    // Sand-colored spine bursts upward, not the same white
                    // skeleton jaw used by Fish Spines.
                    for(int i=0;i<7;i++)
                    {
                        float a=(i-3)*.25f;
                        var foot=target+art.At(a*s,-.82f,0);
                        var middle=target+art.At(a*1.1f*s,.42f*s,-.24f*s);
                        var tip=target+art.At(a*.72f*s,.82f*s,.13f*s);
                        art.Brush(foot,middle,.10f*s,.065f*s,sand,.16f+.018f*i,.86f);
                        Tip(art,middle,tip,.075f*s,bronze,.20f,.90f);
                    }
                }
                break;
            }
            case "Body Thief":
            {
                var vine=new Color("a6c75d").Lerp(aura,.10f);
                int tendrils=last?5:2,sections=last?12:9;
                for(int i=0;i<tendrils;i++)
                {
                    float signed=i-(tendrils-1)/2f;
                    Vector3 Root(float f)=>art.At(signed*.22f*s*Mathf.Sin(f*Mathf.Pi)+Mathf.Sin(f*10+i)*.10f*s,
                        (last?.55f:.25f)*Mathf.Sin(f*Mathf.Pi)*s+.15f*Mathf.Sin(f*7+i),reach*f);
                    for(int n=0;n<sections;n++)
                    {
                        float f=n/(float)sections,b=(n+1)/(float)sections;
                        art.Brush(Root(f),Root(b),(.045f+.078f*Mathf.Sin(f*Mathf.Pi))*s,
                            (.012f+.065f*Mathf.Sin(b*Mathf.Pi))*s,i%2==0?vine:dark,
                            f*.09f+i*.018f,.89f);
                    }
                    if(last)
                    {
                        var basePoint=target+art.At(signed*.40f*s,-.58f,0);
                        Tip(art,basePoint,target+art.At(signed*.31f*s,.58f*s,.15f*s),.08f*s,vine,.20f+.02f*i,.89f);
                    }
                }
                if(!last)Tip(art,target-art.At(0,0,.43f*s),target,.20f*s,Bone,.10f,.83f);
                break;
            }
            case "Knit Bone":
            {
                var marrow=new Color("b9e6ce").Lerp(aura,.08f);
                // Heal effect stays on caster. This is ephemeral visual closure,
                // not a persistent armor change or a second heal.
                for(int i=0;i<6;i++)
                {
                    float a=i*Mathf.Tau/6;
                    var outer=art.At(Mathf.Cos(a)*.70f*s,-.35f+.16f*(i%2),Mathf.Sin(a)*.70f*s);
                    var inner=art.At(Mathf.Cos(a+.18f)*.46f*s,.27f,Mathf.Sin(a+.18f)*.46f*s);
                    Tip(art,outer,inner,.105f*s,Bone,.025f*i,.80f);
                    art.Brush(outer-art.At(0,.17f,0),outer,.035f,.065f,marrow,.025f*i,.78f);
                }
                if(!last)
                {
                    art.Strip(art.At(0,.08f,0),target,.025f,.045f*s,marrow,.08f,.62f);
                    Jaw(art,target,s*.65f,.14f,Bone,false);
                }
                else
                {
                    float outer=r>0?r*.79f:1.6f;
                    for(int i=0;i<12;i++)
                    {
                        float a=i*Mathf.Tau/12;
                        var root=art.At(Mathf.Cos(a)*outer*.54f,-.80f,Mathf.Sin(a)*outer*.54f);
                        var tip=art.At(Mathf.Cos(a)*outer,.35f,Mathf.Sin(a)*outer);
                        Tip(art,root,tip,.12f*s,Bone,.14f+.012f*i,.88f);
                    }
                    Band(art,art.At(0,-.87f,0),outer*.94f,.065f,Alpha(marrow,.75f),.14f,.90f,true,24);
                }
                break;
            }
            default:return false;
        }
        return true;
    }
}
