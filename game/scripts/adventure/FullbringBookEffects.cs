using Godot;

namespace Adventure;

internal static partial class FullbringSignatureEffects
{
    // Book of the End: the bookmark is the blade, and a cut allows an
    // inserted past to branch. These are original symbolic leaves, not
    // literal history rewinds, extra victims, or additional gameplay effects.
    // Only the existing qualified same-target Echo finale gets two branches.
    static void DrawBookOfTheEnd(Art a,bool release,bool finale,bool empowered,
        float y,float z,float scale,bool contact)
    {
        Color ribbon=new("bf263d"), hot=new("ff9393");
        float s=scale;
        Vector3 P(float x,float h,float depth)=>a.P(x,y+h,z+depth);

        void Leaf(float cx,float cy,float cz,int side,float w,float h,float fold,
            float born,Color edge,bool altered)
        {
            var spineBottom=P(cx,cy-h,cz);
            var spineTop=P(cx,cy+h,cz);
            var outerBottom=P(cx+side*w,cy-h*.84f,cz+fold);
            var outerTop=P(cx+side*w,cy+h*.72f,cz+fold);
            var dogEar=P(cx+side*w*.78f,cy+h*.99f,cz+fold*.76f);
            a.Quad(spineBottom,outerBottom,outerTop,spineTop,new Color(Paper,.20f),born,.95f);
            a.Tri(spineTop,outerTop,dogEar,new Color(Paper,.37f),born+.045f,.95f);
            a.Tri(outerTop,dogEar,P(cx+side*w*.74f,cy+h*.70f,cz+fold+.03f),
                new Color(edge,.68f),born+.06f,.95f);
            a.Line(spineBottom,outerBottom,.019f,.018f,edge,born,.94f);
            a.Line(outerBottom,outerTop,.019f,.018f,edge,born,.94f);
            a.Line(outerTop,dogEar,.016f,.013f,Paper,born,.95f);
            a.Line(dogEar,spineTop,.016f,.016f,Paper,born,.94f);
            a.Line(spineTop,spineBottom,.028f,.026f,Ink,born,.95f);
            // Repeated lines on both leaves begin with a shared history.
            // The right branch gains the red inserted line only on payoff.
            for(int i=0;i<5;i++)
            {
                float t=.15f+.145f*i;
                var inner=spineTop.Lerp(spineBottom,t);
                var outer=outerTop.Lerp(outerBottom,t);
                Color line=altered&&i==2?ribbon:new Color(Iron,.88f);
                float width=altered&&i==2?.028f:.014f;
                a.Line(inner.Lerp(outer,.13f)+Vector3.Up*.012f,
                    inner.Lerp(outer,i%2==0?.84f:.68f)+Vector3.Up*.012f,
                    width,width,line,born+.055f+i*.014f,.94f);
            }
        }

        if(release)
        {
            // A real open-book silhouette to the caster's side, then the
            // vermilion bookmark rises into a sharp narrow blade. The
            // existing held bookmark sword stays the persistent regalia.
            float cx=-.80f*s,cy=-.14f*s,cz=.18f;
            Leaf(cx,cy,cz,-1,.50f*s,.43f*s,.23f*s,.03f,Gold,false);
            Leaf(cx,cy,cz, 1,.49f*s,.43f*s,.23f*s,.06f,Paper,false);
            var foot=P(cx,cy-.31f*s,cz+.05f);
            var hinge=P(cx+.11f*s,cy+.35f*s,cz+.06f);
            var tip=P(cx+.42f*s,cy+1.18f*s,cz+.10f);
            a.Brush(foot,hinge,.044f*s,.054f*s,ribbon,.06f,.86f);
            a.Brush(hinge,tip,.062f*s,0,Paper,.15f,.91f,.11f);
            a.Line(hinge,tip,.018f*s,0,hot,.20f,.91f);
            return;
        }

        // Narrow original sword trace and one cut centred on the selected
        // target's actual horizontal reach and height.
        if(contact)a.Brush(a.P(0,0,0),P(0,0,0),.034f,.009f,Paper,.035f,.66f);
        var start=P(-.83f*s,-.66f*s,-.04f);
        var finish=P(.88f*s,.70f*s,.09f);
        a.Brush(start,finish,.082f*s,.004f,Paper,.045f,.66f);
        a.Line(start.Lerp(finish,.25f),finish,.027f*s,0,ribbon,.08f,.80f);
        if(!finale || !empowered)
        {
            // Dog Ear and the unpaired Rewrite only cut a single record.
            // A severed corner exits on Rewrite, but never shows a false
            // second/past branch when the mark was not fulfilled.
            Leaf(-.36f*s,-.06f*s,-.13f,1,.82f*s,.58f*s,.19f*s,.12f,Gold,false);
            if(finale)
            {
                a.Tri(P(.44f*s,.36f*s,.08f),P(.77f*s,.61f*s,.11f),P(.47f*s,.83f*s,.16f),
                    Paper,.25f,.93f,.14f,.26f);
                a.Brush(P(.45f*s,.37f*s,.09f),P(.77f*s,.61f*s,.12f),
                    .022f*s,0,ribbon,.27f,.91f,.14f,.26f);
            }
            return;
        }

        // Confirmed Rewrite: two open leaves diverge in depth from a shared
        // seam. The late red bookmark connects the original record to the
        // new branch. No wall, actor duplicate or opaque volume obscures
        // the actual target or the existing cross-shaped combat footprint.
        Leaf(0,0,-.09f,-1,1.05f*s,.72f*s,.36f*s,.12f,Paper,false);
        Leaf(0,0,-.09f, 1,1.05f*s,.72f*s,-.43f*s,.24f,Gold,true);
        var bottom=P(0,-.75f*s,-.05f);
        var fork=P(0,.18f*s,-.05f);
        var left=P(-.95f*s,.62f*s,.29f*s);
        var right=P(.95f*s,.68f*s,-.46f*s);
        a.Brush(bottom,fork,.067f*s,.055f*s,ribbon,.21f,.90f);
        a.Brush(fork,left,.038f*s,.007f*s,Paper,.32f,.91f);
        a.Brush(fork,right,.056f*s,.010f*s,hot,.38f,.96f);
        a.Diamond(0,y+.18f*s,z-.045f,.11f*s,.16f*s,ribbon,.26f,.94f);
        // Two ribbon tails acknowledge the inserted bookmark, not another hit.
        for(int i=0;i<2;i++)
            a.Brush(bottom+Vector3.Up*.06f*i,P((i==0?-.19f:.21f)*s,-(1.02f+.09f*i)*s,.17f*s),
                .040f*s,0,ribbon,.25f+.04f*i,.91f,0,.18f);
    }
}
