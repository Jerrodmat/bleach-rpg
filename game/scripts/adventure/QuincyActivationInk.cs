using Godot;

namespace Adventure;

// The two featured Quincy schools already own distinct bow, face, wing
// and attack art. Their V presses previously skipped school activation
// art altogether. One short original ink surface follows the actual stage.
internal static class QuincyActivationInk
{
    internal static bool Has(string? name)=>name is "Polar Shift" or "Forked Future";
    const string Prefix="QuincyActivation_";
    internal static void Draw(Node3D parent,string name,Manifestation stage,Vector3 feet,
        Vector3 forward,Vector3 cameraForward)
    {
        if(!Has(name))return;
        int rank=stage switch{Manifestation.Bow=>0,Manifestation.FinalForm=>1,Manifestation.Vollstandig=>2,_=>-1};
        if(rank<0)return;
        // A rapid legitimate stage advance replaces only the previous
        // local reveal. Keep no obsolete layer around the new silhouette.
        foreach(var child in parent.GetChildren().OfType<MeshInstance3D>())
            if(child.Name.ToString().StartsWith(Prefix,StringComparison.Ordinal))
            {child.Hide();child.QueueFree();}
        using var a=new AQInk.Drawing(forward,cameraForward);
        var floor=a.P(0,-1.025f,0);
        float reach=1.58f+.28f*rank;
        bool royal=name=="Forked Future";
        if(!royal)
        {
            // Antithesis: mirrored arrow vanes advance outward in small
            // paired ranks. Their side placement leaves the live bow draw
            // and peak reishi wings visible rather than filling the face.
            var ice=AQInk.Ice;var blue=AQInk.Blue;var pearl=AQInk.White;
            for(int hand=-1;hand<=1;hand+=2)
            {
                for(int i=0;i<=rank;i++)
                {
                    float x=.86f+.29f*i, y=-.37f+.24f*i;
                    float born=-.04f+.048f*i;
                    var start=a.P(hand*x,y,-.20f-.14f*i);
                    var bend=a.P(hand*(x+.30f),y+.32f,-.65f);
                    var neck=a.P(hand*(reach-.10f),y+.46f,-.47f);
                    var tip=a.P(hand*(reach+.20f),y+.58f,-.25f);
                    a.Brush(start,bend,.024f,.051f,blue,ice,born,.58f);
                    a.Brush(bend,neck,.051f,.034f,blue,pearl,born+.025f,.66f);
                    a.Brush(neck,tip,.12f,0,blue,pearl,born+.05f,.70f);
                    a.Brush(neck+a.P(-hand*.15f,.18f,-.05f),tip,.031f,0,blue,ice,born+.07f,.73f);
                    a.Brush(neck+a.P(-hand*.20f,-.16f,-.04f),tip,.029f,0,blue,ice,born+.07f,.73f);
                    // Short reverse fletch, a second visible mirrored path.
                    a.Ribbon(bend+a.P(hand*.08f,.12f,-.045f),start,.018f,0,pearl,born+.10f,.77f);
                }
                float s=hand>0?0:Mathf.Pi;
                for(int i=0;i<12;i++)
                {
                    float t=s+.20f+i*.11f;
                    a.Ribbon(a.FloorPoint(floor,reach,t),a.FloorPoint(floor,reach,t+.11f),
                        .032f,.032f,ice,-.04f,.65f,AQInk.Motion.Impact,Vector3.Up);
                }
            }
            // Five sparse reishi spikes point away, never into the face.
            for(int i=0;i<5;i++)
            {
                float t=(i+.5f)*Mathf.Tau/5;
                a.Ribbon(a.FloorPoint(floor,reach*.72f,t),a.FloorPoint(floor,reach*1.09f,t),
                    .050f,0,pearl,.035f,.73f,AQInk.Motion.Impact,Vector3.Up);
            }
        }
        else
        {
            // Almighty-inspired game-original royal manifestation: multiple
            // possible paths fork behind the caster and collapse into one
            // sharp outward border. No canonical Vollstandig claim, no
            // opaque face overlay (actual pupils already belong to regalia).
            var ink=new Color("250e24");var blood=AQInk.Maroon;
            var scar=AQInk.Scarlet;var gold=new Color("e9b8a6");
            for(int hand=-1;hand<=1;hand+=2)
            {
                for(int i=0;i<=rank;i++)
                {
                    float q=i/(float)Mathf.Max(1,rank);
                    float x=.88f+.19f*i, y=-.69f+.34f*i;
                    float born=-.04f+.055f*i;
                    var root=a.P(hand*x,y,-.47f);
                    var fork=a.P(hand*(1.20f+.16f*i),y+.27f,-.83f);
                    var crest=a.P(hand*(reach+.14f*q),y+.65f,-.67f);
                    var broken=a.P(hand*(reach+.28f),y-.05f,-.28f);
                    a.Brush(root,fork,.065f,.080f,ink,blood,born,.64f);
                    a.Brush(fork,crest,.08f,0,ink,scar,born+.04f,.72f);
                    a.Brush(fork,broken,.045f,0,ink,gold,born+.06f,.68f);
                    // Angular negative-space panel rather than a stack of
                    // generic eyes. The black wedge stays outside the actor.
                    a.Tri(root,fork,broken,AQInk.Alpha(ink,.65f),born,.68f);
                    a.Ribbon(crest,broken,.014f,0,scar,born+.08f,.76f);
                }
                // Ground fracture paths fan outward as the futures diverge.
                for(int i=0;i<3+rank;i++)
                {
                    float t=(hand>0?0:Mathf.Pi)+(i-(2+rank)*.5f)*.31f;
                    var p=a.FloorPoint(floor,.88f,t);
                    var q=a.FloorPoint(floor,reach*.67f,t+.12f);
                    var r=a.FloorPoint(floor,reach,t-.09f);
                    a.Brush(p,q,.023f,.052f,ink,blood,-.04f+i*.018f,.62f);
                    a.Brush(q,r,.052f,0,ink,scar,.02f+i*.018f,.71f);
                }
            }
        }
        a.Play(parent,Prefix+(royal?"Almighty":"Antithesis")+"_"+stage,
            feet+Vector3.Up*1.10f,floor,Vector3.Zero,.80f+.08f*rank);
    }
}
