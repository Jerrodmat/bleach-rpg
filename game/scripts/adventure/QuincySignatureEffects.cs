using Godot;

namespace Adventure;

/// <summary>
/// Quincy signature shapes based on the existing school identities and attack
/// outcomes. The visual cast is independent of damage and cannot reverse a
/// target, create a projectile hurtbox or change a release timer.
/// </summary>
internal static class QuincySignatureEffects
{
    internal static bool Has(string? key)=>key is
        "Polar Shift" or "Forked Future" or "White Barrel" or "Meteor Sketch" or
        "Broken Scales" or "Blast Seed" or "Sky Circuit" or "Silver Kite" or
        "White Choir" or "Silver Circuit" or "Broken Glove";

    static readonly Color Ice=AQInk.Ice,White=AQInk.White,Blue=AQInk.Blue;
    static readonly Color Crimson=AQInk.Scarlet,Blood=AQInk.Maroon,Ink=new("210d20"),Gold=new("eab8a1");

    internal static void Draw(Node3D parent,string name,Vector3 from,Vector3 to,
        Vector3 forward,Vector3 cameraForward,int id,bool peak,float radius=0)
    {
        if(!Has(name) || id is not (11 or 12))return;
        // Gremmy's former flat stone fan is now one genuinely dimensional
        // rock with a closed split shell. Keep the same cast owner/lifetime.
        if(name=="Meteor Sketch")
        {
            VisionMeteorArt.Draw(parent,from,to,forward,cameraForward,id,peak);
            return;
        }
        bool finale=id==12;
        var direction=to-from;
        if(direction.LengthSquared()<.001f)direction=forward;
        float length=Mathf.Clamp((to-from).Length(),.40f,20f);
        using var art=new AQInk.Drawing(direction,cameraForward);
        var hit=art.Along(length);
        var travel=Vector3.Zero;
        float duration=finale?.76f:.49f;

        switch(name)
        {
            case "Polar Shift":
            {
                // Antithesis: the opener is a mirrored silver-blue arrow.
                // The finisher includes a visibly reversed pair and symmetric
                // fractured lenses. The bounded healing is still game code.
                float width=finale?.105f:.061f;
                art.Arrow(0,0,0,length,width,Blue,Ice);
                int pairCount=finale?2:1;
                for(int i=0;i<pairCount;i++)
                {
                    foreach(int k in new[]{-1,1})
                    {
                        float off=k*(i==0?(finale?.68f:.31f):1.06f);
                        float y=i==0?.22f:-.38f;
                        art.Arrow(off,y,.22f,length,width*.68f,Blue,Ice,.015f+i*.025f,.64f+i*.08f);
                        if(finale)
                            art.Arrow(off*.82f,-y*.82f,length,.10f,width*.43f,Blue,White,.095f+i*.055f,.80f);
                    }
                }
                if(finale)
                {
                    // Two opposed crystalline arcs and a diagonal mirror fault.
                    foreach(int k in new[]{-1,1})
                    {
                        var a=art.P(k*.98f,-.68f,length);
                        var b=art.P(k*.37f,.14f,length+.04f);
                        var c=art.P(-k*.40f,.78f,length);
                        art.Brush(a,b,.036f,.059f,Blue,White,.035f,.79f);
                        art.Brush(b,c,.059f,0,Blue,Ice,.055f,.84f);
                        art.Ring(art.P(k*.37f,-.19f,length),.47f,.04f,Ice,.03f,.70f,count:16);
                    }
                    art.Shards(hit,peak?1.62f:1.06f,Ice,peak?13:7,.11f,.90f);
                    if(peak)
                        art.Ring(hit,1.28f,.055f,White,.09f,.83f,motion:AQInk.Motion.Impact);
                }
                else art.Burst(hit,.75f,Ice,7,.045f,.72f);
                break;
            }
            case "Forked Future":
            {
                // The Almighty's many foresight branches collapse at the
                // target. The red eyes and angular black negative space are
                // visual motifs, not a canonical Vollständig or new power.
                int count=finale?5:3;
                for(int i=0;i<count;i++)
                {
                    float t=i/(float)(count-1);
                    float x=(t-.5f)*(finale?3.15f:1.7f);
                    float y=i%2==0?.67f:-.30f;
                    float z=length*(.76f+.18f*t);
                    var center=art.P(x,y,z);
                    art.Eye(center,finale?.38f:.27f,Ink,Crimson,Gold,.012f*i,.88f);
                    var a=art.P(x*1.35f,y*.80f,Mathf.Max(0,z-length*.40f));
                    var b=art.P(x*.69f,y*.49f,Mathf.Lerp(z,length,.33f));
                    art.Brush(a,b,.039f,finale?.12f:.068f,Ink,Crimson,-.04f+.018f*i,.59f);
                    art.Brush(b,hit,finale?.12f:.068f,0,Ink,Crimson,-.026f+.019f*i,.69f);
                }
                var opening=art.P(0,0,0);
                art.Brush(opening,hit,finale?.062f:.036f,0,Blood,Crimson,-.04f,.45f);
                art.Eye(hit,finale?(peak?.70f:.49f):.31f,Ink,Crimson,Gold,-.04f,.81f);
                if(finale)
                {
                    // Four wide but very thin fate fractures converge in the
                    // eye's plane; no global red flash/obscured telegraphs.
                    for(int i=0;i<4;i++)
                    {
                        float a=(i+.5f)*Mathf.Tau/4;
                        var start=art.RingPoint(hit,peak?1.71f:1.22f,a);
                        var middle=art.RingPoint(hit,.71f,a+.20f);
                        art.Brush(start,middle,.025f,.041f,Ink,Crimson,.09f+i*.02f,.86f);
                        art.Brush(middle,hit,.041f,0,Blood,Crimson,.13f+i*.02f,.83f);
                    }
                    art.Burst(hit,peak?1.84f:1.15f,Crimson,11,.08f,.86f);
                }
                duration=finale?.92f:.61f;
                break;
            }
            case "White Barrel":
            {
                // X-Axis: surgical instantaneous line, faint crosshair and
                // a very short white interruption. No oversized magic beam.
                var color=new Color("e6f7e9");
                float w=finale?.095f:.049f;
                art.Brush(Vector3.Zero,hit,w,w*.53f,Ink,color,-.05f,.25f);
                art.Brush(art.P(0,.02f,0),art.P(0,.02f,length),w*.20f,w*.15f,color,White,-.05f,.17f);
                for(int k=0;k<2;k++)
                {
                    var c=k==0?Vector3.Zero:hit;
                    var size=(finale?.81f:.38f)*(k==0?1.0f:.75f);
                    art.Ring(c,size,.024f,AQInk.Alpha(color,.82f),-.03f,.61f,count:28);
                    for(int i=0;i<4;i++)
                    {
                        float a=i*Mathf.Tau/4;
                        art.Ribbon(art.RingPoint(c,size*.65f,a),art.RingPoint(c,size*1.20f,a),
                            .019f,.012f,color,-.04f,.61f);
                    }
                }
                if(finale)art.Burst(hit,1.12f,color,6,.03f,.72f);
                break;
            }
            case "Broken Scales":
            {
                // The Balance: two offset hanging scales form a clear
                // gold-white motif rather than another arrow made yellow.
                var brass=new Color("d1ac67");
                float w=finale?1.36f:.82f;
                var anchor=hit+art.P(0,.67f,0);
                art.Brush(anchor+art.P(-w,0,0),anchor+art.P(w,0,0),.055f,.055f,Ink,brass,-.04f,.72f);
                art.Brush(anchor+art.P(0,.50f,0),anchor,.038f,.07f,Ink,White,-.04f,.72f);
                for(int k=-1;k<=1;k+=2)
                {
                    var top=anchor+art.P(k*w,.02f,0);
                    var bottom=top+art.P(0,-.66f+(finale?k*.19f:0),0);
                    art.Brush(top,bottom+art.P(-.24f,0,0),.017f,.022f,Ink,brass,-.03f,.78f);
                    art.Brush(top,bottom+art.P(.24f,0,0),.017f,.022f,Ink,brass,-.03f,.78f);
                    art.Claw(bottom+art.P(-.36f,0,0),bottom+art.P(0,-.19f,0),bottom+art.P(.36f,0,0),
                        .08f,Ink,brass,-.025f,.75f);
                    art.Ring(bottom,.11f,.023f,White,.09f,.71f,count:10);
                }
                art.Burst(hit,finale?1.44f:.73f,brass,finale?10:5,.08f,.76f);
                break;
            }
            case "Blast Seed":
            {
                // E · Explode: compressed glyphs fracture into several
                // bounded light bursts. Sweep stays around the caster.
                var rose=new Color("f185ab");
                int n=finale?6:2;
                float reach=radius>0?Mathf.Clamp(radius,1.5f,6f):Mathf.Min(length,3f);
                for(int i=0;i<n;i++)
                {
                    var c=radius>0?art.FloorPoint(art.P(0,-.42f,0),reach*.68f,i*Mathf.Tau/n):
                        art.Along(length*(.82f+.16f*AQInk.Seed(i+3)))+art.P((i%2==0?-.18f:.18f),.09f,0);
                    float size=finale?.45f:.30f;
                    art.Ring(c,size,.060f,rose,-.04f+i*.025f,.55f+i*.035f,count:14);
                    art.Brush(c+art.P(-size,-size,0),c+art.P(size,size,0),.04f,.024f,Ink,White,
                        -.04f+i*.025f,.51f+i*.035f);
                    art.Brush(c+art.P(size,-size,0),c+art.P(-size,size,0),.04f,.024f,Ink,White,
                        -.04f+i*.025f,.51f+i*.035f);
                    for(int j=0;j<4;j++)
                    {
                        float a=j*Mathf.Pi*.5f+i*.61f;
                        art.Brush(art.RingPoint(c,size*.14f,a),art.RingPoint(c,size*1.72f,a),
                            .049f,0,Ink,rose,.08f+i*.026f,.76f);
                    }
                }
                if(finale && radius>0)
                    art.Ring(art.P(0,-.94f,0),reach*.90f,.041f,AQInk.Alpha(rose,.37f),.02f,.81f,floor:true);
                break;
            }
            case "Sky Circuit":
            {
                // Thunderbolt: jagged branching reishi arcs, with cold white
                // center and amethyst edge, not a cylindrical lightning bolt.
                var violet=new Color("aa94ff");
                int n=finale?3:1;
                for(int j=0;j<n;j++)
                {
                    var prior=art.P((j-(n-1)*.5f)*.42f,0,0);
                    const int segments=11;
                    for(int i=1;i<=segments;i++)
                    {
                        float t=i/(float)segments;
                        var next=art.P((AQInk.Seed(i+j*17)-.5f)*Mathf.Sin(t*Mathf.Pi)*.85f,
                            (AQInk.Seed(i+11+j*9)-.5f)*Mathf.Sin(t*Mathf.Pi)*.63f,t*length);
                        art.Brush(prior,next,finale?.048f:.032f,i==segments?0:.034f,Blue,White,-.04f+i*.005f,.48f+j*.05f);
                        if(i%3==0 && i<segments)
                            art.Brush(next,next+art.P((i%2==0?1:-1)*.57f,.18f,.22f),
                                .018f,0,Blue,violet,.08f,.62f);
                        prior=next;
                    }
                }
                art.Burst(hit,finale?1.7f:.86f,violet,finale?12:8,.03f,.74f);
                break;
            }
            case "Silver Kite":
            case "White Choir":
            case "Broken Glove":
            {
                // Bow/halo/Letzt Stil accents. These remain the existing
                // game's move patterns; a narrow fan of actual arrow shapes.
                bool glove=name=="Broken Glove",choir=name=="White Choir";
                var tone=glove?new Color("d7ecff"):choir?new Color("c2f6ff"):Ice;
                int count=finale?(choir?9:glove?5:7):3;
                for(int i=0;i<count;i++)
                {
                    float off=(i-(count-1)*.5f)*(finale?.27f:.34f);
                    art.Arrow(off,i%2==0?.16f:-.16f,0,length,finale?.064f:.045f,Blue,tone,
                        -.04f+i*.010f,.64f+i*.013f);
                }
                if(glove)
                {
                    art.Ring(Vector3.Zero,finale?.76f:.46f,.045f,White,-.04f,.41f,count:20);
                    art.ChargeMotes(finale?1.05f:.61f,tone,finale?16:8);
                }
                else if(choir)
                {
                    art.Ring(art.P(0,.42f,0),finale?1.10f:.67f,.038f,tone,-.04f,.63f,count:28);
                    art.Ring(hit,finale?1.23f:.62f,.046f,White,-.04f,.64f,motion:AQInk.Motion.Impact);
                }
                art.Burst(hit,finale?1.66f:.82f,tone,finale?13:7,.034f,.78f);
                break;
            }
            case "Silver Circuit":
            {
                // Seele Schneider/Sprenger: sharp cutting blade and three
                // or five arranged glyph stakes, no new traps or hitboxes.
                float d=radius>0?Mathf.Clamp(radius,1.8f,6f):Mathf.Clamp(length,1.2f,6f);
                int n=finale?5:3;
                art.Arrow(0,0,0,length,.105f,Blue,White);
                for(int i=0;i<n;i++)
                {
                    float a=i*Mathf.Tau/n;
                    var c=radius>0?art.FloorPoint(art.P(0,-.93f,0),d*.81f,a):art.RingPoint(hit,d*.15f,a);
                    var top=c+Vector3.Up*(finale?.86f:.53f);
                    art.Brush(c,top,.06f,0,Blue,White,.03f+i*.025f,.77f);
                    var next=radius>0?art.FloorPoint(art.P(0,-.93f,0),d*.81f,a+Mathf.Tau/n):
                        art.RingPoint(hit,d*.15f,a+Mathf.Tau/n);
                    art.Ribbon(c,next,.028f,.028f,Ice,.04f+i*.025f,.80f);
                }
                if(finale && radius>0)
                    art.Ring(art.P(0,-.93f,0),d*.65f,.037f,White,.03f,.69f,floor:true);
                break;
            }
        }

        string nodeName=name switch
        {
            "Forked Future"=>"QuincySignature_Almighty",
            "Polar Shift"=>"QuincySignature_Antithesis",
            _=>"QuincySignature_"+name.Replace(" ","")
        };
        art.Play(parent,nodeName,from+Vector3.Up*1.10f,hit,travel,duration);
    }
}
