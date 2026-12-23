using Godot;

namespace Adventure;

public partial class Expedition
{
    internal static bool HasArrancarSignature(string? school)=>school is
        "Blue Prowler" or "Flood Shark" or "Dark Pinion" or "Black Antlers" or
        "Jade Lancer" or "Mantid Guard" or "Wolf Arsenal" or "Grey Breath" or
        "Many Eyes" or "Pink Marionette" or "Paired Suns" or "Twin Flare" or "Royal Scar";

    // Hit-confirm presentation only. The original caller's footprint, damage,
    // release gating, school key and simulation remain authoritative.
    void ArrancarSignatureEffect(string school,int id,Vector3 from,Vector3 to,float radius)
    {
        if(id is not (11 or 12) || !HasArrancarSignature(school))return;
        if(school=="Black Antlers" && id==12)
        {
            SegundaLanzaArt.Draw(worldActors,from,to,Forward,j.TechniqueFor(id,release.Segunda).Range);
            return;
        }
        if(school=="Flood Shark")
        {
            TiburonCascadeArt.Draw(worldActors,from,to,Forward,id,
                j.TechniqueFor(id,release.Segunda).Range,Released&&release.Segunda);
            return;
        }
        bool finale=id==12;
        var span=to-from;
        var direction=span.LengthSquared()>.01f?span.Normalized():Forward;
        float length=Mathf.Clamp(span.Length(),1.0f,30f);
        float reach=radius>0 ? Mathf.Clamp(radius,1.8f,8f) : length;
        using var art=new AQInk.Drawing(direction,camera.GlobalTransform.Basis.Z);
        Vector3 hit=art.Along(radius>0?Mathf.Min(reach,length):length);
        var black=AQInk.Ink;
        var white=AQInk.White;
        var blue=new Color("16a9ec");
        var green=AQInk.Jade;
        var voidColor=new Color("050f17");
        float duration=finale?.82f:.58f;
        Vector3 travel=Vector3.Zero;

        switch(school)
        {
            case "Blue Prowler":
            {
                // Pantera: five broad serrated ripper contours in the finisher,
                // three tighter diagonal claw marks in the rushing opener.
                float d=Mathf.Clamp(reach,1.55f,6f);
                int count=finale?5:3;
                float spread=finale?.38f:.22f;
                for(int i=0;i<count;i++)
                {
                    float off=(i-(count-1)*.5f)*spread;
                    var heel=art.P(off-.60f,.90f,0);
                    var elbow=art.P(off*1.40f-.35f,.23f,d*.49f);
                    var tip=art.P(off*2.1f+.62f,-.58f+Mathf.Abs(off)*.12f,d);
                    art.Claw(heel,elbow,tip,finale?.34f:.25f,black,blue,-.04f+i*.013f,.61f+i*.023f);
                    // A narrow trailing brush fractures the blue edge.
                    art.Ribbon(elbow+art.P(.06f,-.12f,0),tip+art.P(.10f,-.10f,.05f),
                        .035f,0,AQInk.Alpha(white,.85f),.08f+i*.015f,.75f);
                }
                art.Burst(hit,finale?1.70f:.90f,blue,finale?14:8);
                art.Shards(hit,finale?1.25f:.68f,blue,finale?11:6);
                if(finale)
                    art.Ring(art.P(0,-.94f,0),d*.94f,.052f,AQInk.Alpha(blue,.45f),.02f,.58f,floor:true);
                break;
            }
            case "Dark Pinion":
            {
                // Murciélago Cero Oscuras: an ink-black beam shrouded in
                // hard emerald edges and a crumbling residual ring.
                if(finale)
                {
                    float d=length;
                    art.Beam(d,.54f,voidColor,green,white,voidCore:true);
                    art.ChargeMotes(.88f,green,16);
                    art.Ring(Vector3.Zero,.74f,.059f,green,-.04f,.37f);
                    art.Ring(art.Along(d),1.36f,.08f,green,-.035f,.77f,motion:AQInk.Motion.Impact);
                    art.Burst(hit,2.3f,green,15);
                    art.Shards(hit,1.51f,green,8);
                    duration=.92f;
                }
                else
                {
                    // Wing-like pair of long green-black cleaves, not the
                    // panther's repeated vertical rakes.
                    float d=Mathf.Clamp(length,1.3f,9f);
                    foreach(int k in new[]{-1,1})
                        art.Claw(art.P(k*1.22f,.45f,0),art.P(k*.70f,.15f,d*.52f),
                            art.P(k*.26f,-.27f,d),.27f,voidColor,green,k>0?.01f:-.04f,.64f);
                    art.Burst(hit,.92f,green,8);
                }
                break;
            }
            case "Black Antlers":
            {
                // Existing Night Claw opener remains exactly the same.
                foreach(int k in new[]{-1,1})
                    art.Claw(art.P(k*.58f,.79f,0),art.P(-k*.25f,.17f,length*.53f),
                        art.P(-k*.52f,-.53f,length),.19f,voidColor,green,k>0?.035f:-.04f,.63f);
                art.Burst(hit,1.09f,green,10);
                break;
            }
            case "Jade Lancer":
            {
                // Nelliel's Gamuza spear: two crossing spiral strokes around
                // one pointed shaft. A distinct pale jade/natural gold palette.
                var jade=new Color("5dd8a8");
                var gold=new Color("e2d89f");
                art.Arrow(0,0,0,length,finale?.11f:.07f,black,jade);
                int turns=finale?30:18;
                for(int i=0;i<turns;i++)
                {
                    float a=i/(float)turns,b=(i+1)/(float)turns;
                    float r=(finale?.59f:.34f)*Mathf.Sin(a*Mathf.Pi);
                    float r2=(finale?.59f:.34f)*Mathf.Sin(b*Mathf.Pi);
                    float ang=a*Mathf.Tau*(finale?2.25f:1.25f),ang2=b*Mathf.Tau*(finale?2.25f:1.25f);
                    for(int k=0;k<2;k++)
                        art.Brush(art.RingPoint(art.Along(a*length),r,ang+k*Mathf.Pi),
                            art.RingPoint(art.Along(b*length),r2,ang2+k*Mathf.Pi),
                            .026f,.027f,black,k==0?jade:gold,-.03f+.11f*a,.73f);
                }
                art.Burst(hit,finale?1.85f:.84f,jade,finale?12:7);
                break;
            }
            case "Mantid Guard":
            {
                // Santa Teresa: staggered scythe silhouettes strike around the
                // caster (three during brace, six in the finisher).
                var chitin=new Color("d2b56a");
                int count=finale?6:3;
                float d=Mathf.Clamp(reach,2.0f,5.7f);
                for(int i=0;i<count;i++)
                {
                    float a=i*Mathf.Tau/count;
                    var start=art.FloorPoint(art.P(0,.12f,0),d*.12f,a-.44f);
                    var elbow=art.FloorPoint(art.P(0,.65f,0),d*.58f,a-.25f);
                    var tip=art.FloorPoint(art.P(0,.06f,0),d*.88f,a+.32f);
                    art.Claw(start,elbow,tip,.17f+(finale?.07f:0),black,chitin,-.04f+i*.018f,.65f);
                }
                art.Ring(art.P(0,-.94f,0),d*.92f,.048f,AQInk.Alpha(chitin,.38f),.08f,.65f,floor:true);
                break;
            }
            case "Wolf Arsenal":
            {
                // Los Lobos: articulated wolf-head silhouettes precede a pack
                // volley. These are energy marks, not gameplay summons.
                var wolf=new Color("80caff");
                int count=finale?5:2;
                for(int i=0;i<count;i++)
                {
                    float x=(i-(count-1)*.5f)*(finale?.58f:.72f);
                    float f=length*(.72f+.19f*AQInk.Seed(i+1));
                    var c=art.P(x*.64f,0,f);
                    Vector3 P(float xx,float yy,float zz=0)=>c+art.P(xx,yy,zz);
                    art.Brush(art.P(x,0,0),P(0,0),.044f,.013f,AQInk.Blue,wolf,-.04f+i*.025f,.58f);
                    art.Tri(P(-.40f,.06f),P(-.31f,.53f),P(0,.24f),black,.04f,.56f);
                    art.Tri(P(.40f,.06f),P(.31f,.53f),P(0,.24f),black,.04f,.56f);
                    art.Tri(P(-.40f,.06f),P(0,-.33f),P(.40f,.06f),black,.04f,.61f);
                    art.Brush(P(-.31f,.48f),P(0,.13f),.026f,.021f,AQInk.Blue,wolf,.035f,.64f);
                    art.Brush(P(.31f,.48f),P(0,.13f),.026f,.021f,AQInk.Blue,wolf,.035f,.64f);
                    art.Brush(P(-.17f,-.01f),P(-.06f,-.075f),.03f,.019f,wolf,white,.06f,.63f);
                    art.Brush(P(.17f,-.01f),P(.06f,-.075f),.03f,.019f,wolf,white,.06f,.63f);
                    art.Brush(P(-.31f,.01f),P(0,-.28f),.023f,.035f,AQInk.Blue,wolf,.06f,.65f);
                    art.Brush(P(.31f,.01f),P(0,-.28f),.023f,.035f,AQInk.Blue,wolf,.06f,.65f);
                }
                art.Burst(hit,finale?1.85f:.84f,wolf,finale?14:8);
                break;
            }
            case "Grey Breath":
            {
                // Arrogante/Respira: sparse dark veins and flaking ash, rather
                // than an opaque smoke sphere hiding the opponent.
                var ash=new Color("817993");
                int count=finale?15:8;
                float d=Mathf.Clamp(reach,1.8f,12f);
                for(int i=0;i<count;i++)
                {
                    float a=i*2.39996f;
                    Vector3 center=finale?art.FloorPoint(art.P(0,-.72f,0),d*.78f,a):art.Along(d);
                    var heel=art.P(.13f*Mathf.Cos(a),-.5f,0);
                    var tip=center+art.P(.20f,.25f+AQInk.Seed(i)*.75f,.25f);
                    var elbow=heel.Lerp(tip,.55f)+art.P(.40f*Mathf.Cos(a),.28f,.27f);
                    art.Brush(heel,elbow,.071f,.12f,black,AQInk.Alpha(ash,.68f),-.04f+i*.005f,.78f);
                    art.Brush(elbow,tip,.12f,0,black,AQInk.Alpha(ash,.61f),.05f+i*.006f,.89f);
                    art.Tri(tip,tip+art.P(.09f,.19f,0),tip+art.P(.21f,-.09f,0),AQInk.Alpha(ash,.62f),.14f,.82f);
                }
                if(finale)
                    art.Ring(art.P(0,-.94f,0),d*.90f,.055f,AQInk.Alpha(ash,.36f),.05f,.82f,floor:true);
                duration=.98f;
                break;
            }
            case "Many Eyes":
            {
                // Brujería: a fan of ochre eye seals and a single closing
                // line at the target, not a game-control effect.
                var ochre=new Color("d7c36b");
                int n=finale?7:3;
                for(int i=0;i<n;i++)
                {
                    float a=i*Mathf.Tau/n;
                    var c=art.RingPoint(hit,finale?.97f:.60f,a);
                    art.Eye(c,finale?.31f:.27f,black,ochre,white,.018f*i,.78f);
                    art.Brush(c,hit,.016f,.032f,black,ochre,.04f+.018f*i,.62f);
                }
                art.Eye(hit,finale?.56f:.39f,black,ochre,white,-.04f,.65f);
                break;
            }
            case "Pink Marionette":
            {
                // Fornicarás: puppet strings and an abstract diamond doll
                // shape, no simulation control, no literal gore.
                var petal=new Color("eb83c1");
                int n=finale?7:4;
                for(int i=0;i<n;i++)
                {
                    float x=(i-(n-1)*.5f)*.38f;
                    var anchor=art.P(x,.97f,length*.35f);
                    var knot=art.P(x*.22f,.11f,length);
                    art.Brush(anchor,knot,.018f,.013f,black,petal,-.04f+i*.021f,.68f);
                    art.Ring(knot,.13f,.028f,white,.14f,.70f,count:10);
                }
                art.Eye(hit,.51f,black,petal,white,.02f,.75f);
                art.Brush(hit+art.P(-.64f,.64f,0),hit+art.P(.64f,-.64f,0),
                    .047f,.031f,black,petal,.09f,.74f);
                art.Brush(hit+art.P(.64f,.64f,0),hit+art.P(-.64f,-.64f,0),
                    .047f,.031f,black,petal,.09f,.74f);
                break;
            }
            case "Paired Suns":
            case "Twin Flare":
            case "Royal Scar":
            {
                var color=school=="Royal Scar"?new Color("427fff"):school=="Twin Flare"?new Color("ed754b"):new Color("d5ab49");
                var inner=school=="Royal Scar"?new Color("d9eaff"):new Color("fff1c5");
                if(finale)
                {
                    art.Beam(length,school=="Royal Scar"?.64f:.49f,black,color,inner);
                    if(school!="Royal Scar")
                        foreach(int k in new[]{-1,1})
                            art.Brush(art.P(k*.72f,.12f,0),hit,.09f,.03f,black,color,-.04f,.49f);
                    art.ChargeMotes(.94f,color,16);
                    art.Ring(hit,1.39f,.073f,color,-.04f,.78f,motion:AQInk.Motion.Impact);
                    art.Burst(hit,2.05f,color,12);
                }
                else
                {
                    art.Arrow(0,0,0,length,.09f,black,color);
                    art.Ring(hit,.43f,.045f,color,-.04f,.63f,motion:AQInk.Motion.Impact);
                    art.Burst(hit,.88f,color,7);
                }
                break;
            }
        }

        art.Play(worldActors,"ArrancarSignature_"+school.Replace(" ",""),from+Vector3.Up*1.10f,
            hit,travel,duration);
    }

}
