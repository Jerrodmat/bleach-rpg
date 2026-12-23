using Godot;

namespace Adventure;

internal static partial class HollowInkEffects
{
    internal static bool HasFinalSchools(string? school) => school is
        "Lion Mask" or "Sun Worm" or "Dune Giant" or "Deep Brood" or "Reef Shield" or
        "Green Grip" or "Tall Tusk" or "Night Sniffer" or "Hound Pack" or "Twin Husk";

    // Eight faceted panels. Closed-looking original silhouette without a
    // separate mesh or particle node; the same phase/envelope owns every face.
    static void BroodCrystal(Sketch a,Vector3 p,float w,float h,float d,Color tint,float born,float end)
    {
        var crown=p+a.At(0,h,0);
        var bottom=p+a.At(0,-h,0);
        for(int i=0;i<8;i++)
        {
            float t=i*Mathf.Tau/8,u=(i+1)*Mathf.Tau/8;
            var left=p+a.At(Mathf.Cos(t)*w,0,Mathf.Sin(t)*d);
            var right=p+a.At(Mathf.Cos(u)*w,0,Mathf.Sin(u)*d);
            a.Tri(crown,left,right,i%2==0?tint:tint.Darkened(.19f),born,end);
            a.Tri(bottom,right,left,tint.Darkened(i%2==0?.25f:.35f),born,end);
        }
    }

    // A sandstone pillar comprises two ring rows and a broken summit. In sweep
    // mode all horizontal roots remain inside the real passed wave radius.
    static void ErodedPillar(Sketch a,Vector3 p,float w,float h,float lean,Color sandstone,float born,float end)
    {
        Vector3 Rim(int i,float scale,float y)=>p+a.At(Mathf.Cos(i*Mathf.Tau/5)*w*scale+lean*y/h,y,
            Mathf.Sin(i*Mathf.Tau/5)*w*scale);
        for(int i=0;i<5;i++)
        {
            var shade=i%2==0?sandstone:sandstone.Darkened(.21f);
            a.Quad(Rim(i,1,0),Rim(i+1,1,0),Rim(i+1,.57f,h*.82f),Rim(i,.57f,h*.82f),shade,born,end);
            a.Tri(Rim(i,.57f,h*.82f),Rim(i+1,.57f,h*.82f),
                p+a.At(lean,h,0),sandstone.Lightened(.18f),born,end);
        }
    }

    // Broad lion brow and mane fan (in aim plane), no fake monster actors.
    static void LionFace(Sketch a,Vector3 p,float s,Color gold,float born)
    {
        var nose=p+a.At(0,-.05f,.18f*s);
        for(int side=-1;side<=1;side+=2)
        {
            var brow=p+a.At(side*.21f*s,.25f*s,.03f);
            var cheek=p+a.At(side*.42f*s,-.03f,.01f);
            var jaw=p+a.At(side*.22f*s,-.39f*s,.02f);
            a.Tri(nose,brow,cheek,Bone,born,.83f);
            a.Tri(nose,cheek,jaw,gold,born,.83f);
            a.Tri(brow,cheek,p+a.At(side*.67f*s,.47f*s,-.09f),gold.Darkened(.23f),born,.88f);
            a.Strip(brow+a.At(0,.04f,.03f),brow+a.At(side*.15f*s,.02f,.03f),.031f*s,.016f*s,Black,born,.79f);
        }
        for(int i=0;i<10;i++)
        {
            float t=.20f+i*Mathf.Pi*.18f;
            var q=p+a.At(Mathf.Cos(t)*.43f*s,Mathf.Sin(t)*.47f*s,-.10f);
            var point=p+a.At(Mathf.Cos(t)*.80f*s,Mathf.Sin(t)*.80f*s,-.20f);
            Tip(a,q,point,.087f*s,i%2==0?gold:Bone,born+.02f*i,.9f);
        }
    }

    // Carved turtle shell: a curving fan of angular plates, not a spherical
    // solid shield and not the actual ward system.
    static void ShellFan(Sketch a,Vector3 p,float s,Color shell,float born,float end,float start,float span)
    {
        for(int i=0;i<9;i++)
        {
            float t=start+span*i/9,u=t+span/9;
            Vector3 On(float r,float angle,float z)=>p+a.At(Mathf.Cos(angle)*r*s,Mathf.Sin(angle)*r*s,z*s);
            var peak=On(.23f,(t+u)/2,.26f);
            var b=On(.65f,t,.03f);
            var c=On(.65f,u,.03f);
            var edge=On(.82f,(t+u)/2,-.14f);
            a.Tri(peak,b,c,shell.Lightened(.12f),born,end);
            a.Tri(b,edge,c,shell.Darkened(.18f),born,end);
            // Thin seam gives shell material definition at gameplay distance.
            a.Brush(peak,edge,.018f*s,.013f*s,Bone,born,end);
        }
    }

    // A leaf wedge attached to a path; no copied sprite/textures.
    static void Frond(Sketch a,Vector3 root,Vector3 tip,float width,Color c,float born,float end)
    {
        var mid=(root+tip)*.5f;
        a.Tri(root,mid+a.At(width,.06f,0),tip,c,born,end);
        a.Tri(root,tip,mid-a.At(width,.02f,0),c.Darkened(.21f),born,end);
        a.Strip(root,tip,.011f,.007f,Bone,born,end);
    }

    // Hound side silhouettes: pointed ear, muzzle and jaw facet. Unlike the
    // Night Sniffer line effect, these are small afterimages near primary.
    static void HoundEcho(Sketch a,Vector3 p,float s,int side,Color tint,float born)
    {
        var ear=p+a.At(side*.20f*s,.48f*s,-.20f*s);
        var brow=p+a.At(side*.15f*s,.14f*s,.03f);
        var snout=p+a.At(side*.22f*s,-.05f,.39f*s);
        var jaw=p+a.At(side*.08f*s,-.23f*s,.09f*s);
        var throat=p+a.At(-side*.17f*s,-.16f*s,-.18f*s);
        a.Tri(ear,brow,throat,tint.Darkened(.3f),born,.85f);
        a.Tri(brow,snout,jaw,tint,born,.85f);
        a.Tri(throat,brow,jaw,Black,born,.86f);
        a.Brush(brow,snout,.032f*s,.012f*s,Bone,born+.04f,.89f);
    }

    static bool DrawFinalSchools(Sketch a,string school,float reach,float radius,float size,bool last,Color aura)
    {
        float s=Mathf.Clamp(size,1f,1.67f);
        float r=radius>0?Mathf.Clamp(radius,.8f,6f):0;
        var end=a.At(0,0,reach*.96f);
        switch(school)
        {
            case "Lion Mask":
            {
                var gold=new Color("ffd465").Lerp(aura,.09f);
                if(!last)
                {
                    // Brief caster brow shield plus point-contact paw shape;
                    // the actual ward stays owned by the existing Technique.
                    LionFace(a,a.At(0,.12f,.26f),s*.70f,gold,.02f);
                    var paw=end+a.At(0,-.32f,0);
                    BroodCrystal(a,paw,.30f*s,.17f*s,.22f*s,gold,.17f,.82f);
                    for(int i=-1;i<=1;i++)
                        Tip(a,paw+a.At(i*.18f*s,0,.13f),paw+a.At(i*.22f*s,.18f*s,.37f*s),
                            .091f*s,Bone,.18f,.88f);
                }
                else
                {
                    for(int i=0;i<7;i++)
                    {
                        float f=(i+1f)/7;
                        var p=a.At(0,-.06f,reach*f);
                        for(int side=-1;side<=1;side+=2)
                            a.Brush(p+a.At(side*.30f*s,0,-reach/7),p+a.At(side*.22f*s,.12f,0),
                                .066f*s,.032f*s,gold,f*.15f,.72f);
                    }
                    LionFace(a,end,s*.94f,gold,.12f);
                }
                break;
            }
            case "Sun Worm":
            {
                var amber=new Color("f8a937").Lerp(aura,.08f);
                if(!last)
                {
                    // Five shallow fan rays, colored petal tips and sun core;
                    // range is visually suggested, not an extra hitbox.
                    for(int i=-2;i<=2;i++)
                    {
                        float dx=i*Mathf.Min(.13f*reach,.32f*s);
                        var root=a.At(dx*.25f,0,reach*.23f);
                        var wing=a.At(dx*.70f,.12f*s,reach*.7f);
                        var tip=a.At(dx,.18f*s,reach*.92f);
                        a.Tri(root,wing+a.At(.12f*s,0,0),tip,amber,.035f*(i+2),.79f);
                        a.Tri(root,tip,wing-a.At(.12f*s,0,0),Bone,.035f*(i+2),.83f);
                    }
                    BroodCrystal(a,end,.26f*s,.27f*s,.20f*s,amber,.17f,.85f);
                }
                else
                {
                    // Area.Ring is centered on the caster at target distance.
                    // Its decoration is an inward-pointing crown, not an
                    // invented localized AoE or extra full-radius wave.
                    float ring=Mathf.Max(.65f,reach*.91f),petal=Mathf.Min(ring*.26f,.48f*s);
                    for(int i=0;i<12;i++)
                    {
                        float t=i*Mathf.Tau/12;
                        Vector3 P(float rad,float y,float angle)=>a.At(Mathf.Cos(angle)*rad,y,Mathf.Sin(angle)*rad);
                        var outer=P(ring,-.77f,t);
                        var left=P(ring-petal*.32f,-.56f,t-.15f);
                        var right=P(ring-petal*.32f,-.56f,t+.15f);
                        var tip=P(ring-petal,.09f*s,t);
                        a.Tri(left,outer,tip,amber,.035f*i,.90f);
                        a.Tri(outer,right,tip,Bone,.035f*i,.90f);
                    }
                    Band(a,a.At(0,-.83f,0),ring,.045f*s,Alpha(amber,.72f),.14f,.9f,true,26);
                }
                break;
            }
            case "Dune Giant":
            {
                var sand=new Color("d7a66e");
                if(!last)
                {
                    float outer=r>0?r*.72f:1.25f;
                    for(int i=0;i<10;i++)
                    {
                        float t=i*2.399963f,rr=outer*(.52f+.46f*Seed(i+7));
                        var p=a.At(Mathf.Cos(t)*rr,-.97f,Mathf.Sin(t)*rr);
                        ErodedPillar(a,p,.12f+.18f*Seed(i+4),(.34f+.66f*Seed(i+2))*s,
                            .14f*Mathf.Sin(t),sand,.025f*i,.89f);
                    }
                    Band(a,a.At(0,-.91f,0),outer,.057f,Alpha(sand,.75f),.07f,.86f,true,22);
                }
                else
                {
                    // A tight central crest advancing up the actual Line shot.
                    // Keep it distinct from Sand Eel's low trace and jaw.
                    for(int i=0;i<12;i++)
                    {
                        float f=(i+1f)/12;
                        var p=a.At(Mathf.Sin(f*9)*.12f,-.94f,reach*f);
                        float width=(.12f+f*.16f)*s;
                        ErodedPillar(a,p,width,(.40f+1.10f*f)*s,.14f*Mathf.Cos(f*7),sand,
                            .02f+i*.021f,.90f);
                    }
                }
                break;
            }
            case "Deep Brood":
            {
                var rose=new Color("ffa7c1").Lerp(aura,.10f);
                if(!last)
                {
                    // Burst is localized at true primary (not caster). Egg
                    // images are momentary fragments, not gameplay entities.
                    for(int i=0;i<11;i++)
                    {
                        float t=i*2.399963f,rr=(.19f+.57f*Seed(i+11))*s;
                        var p=end+a.At(Mathf.Cos(t)*rr,Mathf.Sin(t)*rr*.55f,Mathf.Sin(t)*rr*.37f);
                        float w=(.08f+.11f*Seed(i+4))*s;
                        BroodCrystal(a,p,w,w*1.47f,w,Alpha(rose,.87f),.06f+i*.023f,.9f);
                    }
                    a.Strip(a.At(0,0,0),end,.03f,.08f*s,Alpha(rose,.62f),0,.70f);
                }
                else
                {
                    // Fork cues: three small open shell lobes surrounding the
                    // actual primary; they do not pretend to pick other foes.
                    for(int branch=-1;branch<=1;branch++)
                    {
                        var p=end+a.At(branch*.60f*s,-Mathf.Abs(branch)*.16f,.04f);
                        for(int k=0;k<8;k++)
                        {
                            float t=k*Mathf.Tau/8,u=(k+1)*Mathf.Tau/8;
                            var q=p+a.At(Mathf.Cos(t)*.29f*s,Mathf.Sin(t)*.29f*s,-.10f);
                            var v=p+a.At(Mathf.Cos(u)*.29f*s,Mathf.Sin(u)*.29f*s,-.10f);
                            var petal=p+a.At(Mathf.Cos((t+u)/2)*.45f*s,Mathf.Sin((t+u)/2)*.45f*s,.12f);
                            a.Tri(q,v,petal,k%2==0?Bone:rose,.10f+.04f*(branch+1),.91f);
                        }
                        a.Brush(a.At(branch*.08f,0,reach*.19f),p,.035f,.065f*s,rose,.035f*(branch+1),.7f);
                        BroodCrystal(a,p,.15f*s,.19f*s,.12f*s,rose,.20f,.85f);
                    }
                }
                break;
            }
            case "Reef Shield":
            {
                var teal=new Color("51e1c0").Lerp(aura,.09f);
                if(!last)
                {
                    ShellFan(a,a.At(0,.03f,.23f),s*.72f,teal,.02f,.75f,.15f,Mathf.Pi*1.65f);
                    ShellFan(a,end,s*.66f,teal,.16f,.87f,-.4f,Mathf.Pi*1.2f);
                    Tip(a,end-a.At(0,0,.31f*s),end+a.At(0,0,.14f*s),.15f*s,Bone,.18f,.84f);
                }
                else
                {
                    float outer=r>0?r*.74f:1.35f;
                    // Horizontal armored scales centered on caster. Avoid a
                    // persistent shell or enemy trap visual.
                    for(int i=0;i<12;i++)
                    {
                        float t=i*Mathf.Tau/12,u=t+.19f;
                        Vector3 P(float rad,float y,float q)=>a.At(Mathf.Cos(q)*rad,y,Mathf.Sin(q)*rad);
                        var left=P(outer*.67f,-.83f,t-.12f);
                        var right=P(outer*.67f,-.83f,t+.12f);
                        var peak=P(outer,.08f*s,u);
                        var hinge=P(outer*.83f,-.40f,u);
                        a.Tri(left,hinge,peak,teal,.025f*i,.87f);
                        a.Tri(right,peak,hinge,teal.Darkened(.27f),.025f*i,.87f);
                        a.Brush(left,right,.02f,.018f,Bone,.025f*i,.89f);
                    }
                }
                break;
            }
            case "Green Grip":
            {
                var leaf=new Color("65f074").Lerp(aura,.08f);
                if(!last)
                {
                    for(int i=0;i<12;i++)
                    {
                        float f=i/12f,g=(i+1)/12f;
                        Vector3 Stalk(float t)=>a.At(Mathf.Sin(t*8)*.13f*s,Mathf.Sin(t*Mathf.Pi)*.20f*s,reach*t);
                        var p=Stalk(f);var q=Stalk(g);
                        a.Brush(p,q,.045f*s,.064f*s,leaf,f*.13f,.78f);
                        int side=i%2==0?1:-1;
                        Frond(a,p,p+a.At(side*.39f*s,.22f*s,.14f),.10f*s,leaf,f*.13f,.86f);
                    }
                    BroodCrystal(a,end,.28f*s,.24f*s,.24f*s,leaf,.18f,.87f);
                }
                else
                {
                    float outer=r>0?r*.69f:1.35f;
                    for(int i=0;i<8;i++)
                    {
                        float t=i*2.399963f,rr=outer*(.42f+.51f*Seed(i+5));
                        var root=a.At(Mathf.Cos(t)*rr,-.93f,Mathf.Sin(t)*rr);
                        var joint=root+a.At(Mathf.Cos(t)*.13f,.52f*s,Mathf.Sin(t)*.13f);
                        var top=joint+a.At(Mathf.Cos(t)*.12f,.73f*s,Mathf.Sin(t)*.12f);
                        float delay=i*.034f;
                        a.Brush(root,joint,.11f*s,.065f*s,leaf,delay,.88f);
                        a.Brush(joint,top,.065f*s,.025f*s,leaf,delay,.88f);
                        // Leaf growth points mostly upward/inward, within
                        // actual wave radius even at large stage.
                        Frond(a,joint,joint+a.At(-Mathf.Cos(t)*.26f*s,.35f*s,-Mathf.Sin(t)*.26f*s),
                            .095f*s,leaf,delay+.06f,.90f);
                        Frond(a,top,top+a.At(-Mathf.Cos(t)*.25f*s,.20f*s,-Mathf.Sin(t)*.25f*s),
                            .062f*s,Bone,delay+.11f,.90f);
                    }
                }
                break;
            }
            case "Tall Tusk":
            {
                var tusk=new Color("ffe2ad");
                if(!last)
                {
                    // Fan pair rather than a broad single line. Two tapered
                    // warthog-style tusks arc into primary approach.
                    for(int side=-1;side<=1;side+=2)
                    {
                        Vector3 T(float f)=>a.At(side*Mathf.Min(reach*f*.30f,.61f*s),
                            Mathf.Sin(f*Mathf.Pi*.5f)*.51f*s,reach*f);
                        for(int n=0;n<14;n++)
                        {
                            float f=n/14f,g=(n+1)/14f;
                            a.Brush(T(f),T(g),(.14f*(1-f)+.012f)*s,(.14f*(1-g)+.009f)*s,
                                tusk,.02f+n*.011f,.86f);
                        }
                    }
                    a.Tri(a.At(-.28f*s,.11f,.45f),a.At(.28f*s,.11f,.45f),a.At(0,.51f*s,.24f),
                        Bone,0,.76f);
                }
                else
                {
                    // Area.Cross: axial slash + a perpendicular cut through
                    // primary, not a caster-centered storm ring.
                    for(int side=-1;side<=1;side+=2)
                    {
                        var tip=end+a.At(side*1.32f,-.08f,0);
                        var mid=end+a.At(side*.67f*s,.45f*s,.08f);
                        a.Tri(end+a.At(0,-.22f,0),mid,tip,tusk,.10f,.83f);
                        a.Brush(end,tip,.09f*s,.015f,Bone,.17f,.88f);
                    }
                    for(int n=0;n<10;n++)
                    {
                        float f=n/10f,g=(n+1)/10f;
                        a.Brush(a.At(0,-.62f+.30f*f,reach*f),a.At(0,-.62f+.30f*g,reach*g),
                            .07f*s,.11f*s,tusk,f*.1f,.76f);
                    }
                    BroodCrystal(a,end,.23f*s,.40f*s,.21f*s,tusk,.2f,.89f);
                }
                break;
            }
            case "Night Sniffer":
            {
                var violet=new Color("b062e7").Lerp(aura,.08f);
                if(!last)
                {
                    // Low scent chevrons are fading spoor, not a waypoint
                    // marker, damage ring, or another moving character.
                    for(int n=0;n<12;n++)
                    {
                        float f=(n+1f)/12,z=reach*f;
                        var p=a.At(Mathf.Sin(f*12)*.13f*s,-.78f+.15f*Seed(n+4),z);
                        a.Tri(p+a.At(-.08f*s,0,-.10f),p+a.At(.08f*s,0,-.10f),
                            p+a.At(0,.07f*s,.13f),Alpha(violet,.78f),n*.035f,.83f);
                        a.Strip(p-a.At(0,0,.14f),p,.018f,.028f,Black,n*.035f,.84f);
                    }
                }
                else
                {
                    // Narrow line prow: extended ears and long jackal muzzle.
                    // This is lateral/axial outline, distinct from lion mane.
                    var muzzle=end+a.At(0,.03f,.27f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        var brow=end+a.At(side*.19f*s,.23f*s,-.22f*s);
                        var cheek=end+a.At(side*.26f*s,-.16f,-.25f*s);
                        var ear=end+a.At(side*.31f*s,.70f*s,-.52f*s);
                        a.Tri(brow,cheek,muzzle,violet,.13f,.88f);
                        a.Tri(brow,ear,cheek,Black,.12f,.86f);
                        a.Brush(brow,muzzle,.035f*s,.013f,Bone,.16f,.89f);
                        a.Brush(a.At(side*.07f,0,.08f),cheek,.034f,.065f*s,Alpha(violet,.8f),.04f,.82f);
                    }
                }
                break;
            }
            case "Hound Pack":
            {
                var ember=new Color("fa744b").Lerp(aura,.1f);
                if(!last)
                {
                    for(int side=-1;side<=1;side+=2)for(int n=0;n<5;n++)
                    {
                        float f=(n+1f)/5,z=reach*f;
                        var p=a.At(side*Mathf.Min(z*.29f,.58f*s),-.79f,z);
                        // Three small triangular toes atop one polygonal pad
                        // leave unmistakable split paw traces.
                        a.Tri(p+a.At(-.10f*s,0,-.08f),p+a.At(.10f*s,0,-.08f),
                            p+a.At(0,0,.11f),ember,n*.045f,.82f);
                        for(int i=-1;i<=1;i++)
                            a.Tri(p+a.At(i*.055f*s-.028f*s,0,.14f),p+a.At(i*.055f*s+.028f*s,0,.14f),
                                p+a.At(i*.063f*s,.03f,.23f),Bone,n*.045f,.83f);
                    }
                }
                else
                {
                    for(int i=-1;i<=1;i++)
                    {
                        var echo=end+a.At(i*.61f*s,-Mathf.Abs(i)*.17f,-Mathf.Abs(i)*.18f);
                        HoundEcho(a,echo,s*.79f,i<0?-1:1,ember,.13f+.045f*(i+1));
                        a.Strip(a.At(i*.18f,0,reach*.25f),echo,.035f,.068f*s,
                            Alpha(ember,.72f),.035f*(i+1),.78f);
                    }
                }
                break;
            }
            case "Twin Husk":
            {
                var green=new Color("aefc5b").Lerp(aura,.10f);
                if(!last)
                {
                    // Two split black/ivory graft blades around the point,
                    // not an extra character clone or release.
                    for(int side=-1;side<=1;side+=2)
                    {
                        var basePoint=end+a.At(side*.53f*s,-.43f*s,-.34f*s);
                        var mid=end+a.At(side*.27f*s,.08f,.08f);
                        var tip=end+a.At(-side*.19f*s,.53f*s,.17f);
                        a.Tri(basePoint,mid,tip,side<0?Bone:Black,.08f,.85f);
                        a.Tri(basePoint,mid+a.At(side*.14f*s,-.02f,0),tip,
                            side<0?green:Bone,.08f,.85f);
                        a.Brush(basePoint,tip,.034f*s,.012f,green,.12f,.88f);
                    }
                }
                else
                {
                    // Localized Burst: torn husk plates around primary,
                    // alternating pale carapace and dark inside surfaces.
                    for(int i=0;i<14;i++)
                    {
                        float t=i*2.399963f,rr=(.25f+.45f*Seed(i+10))*s;
                        var p=end+a.At(Mathf.Cos(t)*rr,Mathf.Sin(t)*rr,
                            Mathf.Cos(t*.56f)*.19f*s);
                        var upper=p+a.At(Mathf.Cos(t)*.22f*s,.38f*s,.16f);
                        var lower=p+a.At(-Mathf.Sin(t)*.16f*s,-.23f*s,-.14f);
                        var tip=p+a.At(Mathf.Cos(t)*.30f*s,Mathf.Sin(t)*.30f*s,.19f);
                        a.Tri(p,upper,tip,i%2==0?Bone:Black,.09f+i*.016f,.9f);
                        a.Tri(p,tip,lower,i%2==0?Black:Bone,.09f+i*.016f,.9f);
                        a.Brush(upper,tip,.017f,.014f,green,.15f+i*.012f,.88f);
                    }
                    BroodCrystal(a,end,.15f*s,.22f*s,.14f*s,green,.14f,.82f);
                }
                break;
            }
            default:return false;
        }
        return true;
    }
}
