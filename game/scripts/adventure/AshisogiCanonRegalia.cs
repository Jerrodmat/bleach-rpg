using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Original Ashisogi Jizo Shikai (three undulating tips and infant hilt),
    // then the original giant golden larva. Not the modified TYBW Bankai.
    // The big Bankai is presentation only: a compact grip preserves the
    // existing combat trace and no extra pet, poison, damage or collider.
    void AshisogiCanon(Forge blade)
    {
        var black=new Color("252433");var brass=new Color("bc9650");
        var gild=new Color("ebc758");var darkGold=new Color("77552b");
        var metal=new Color("a8afb8");var edge=new Color("f2eeda");
        CanonGrip(blade,.29f,black,new("7a374b"));
        if(Peak)
        {
            blade.Stroke(new(0,.15f,0),new(0,.43f,0),.044f,.034f,black,brass,Vector3.Right);
            blade.Arc(new(0,.47f,0),Vector3.Back*.080f,Vector3.Up*.075f,.025f,gild,count:16);
            KonjikiAvatar();
            return;
        }
        blade.Stroke(new(0,.15f,0),new(0,.42f,0),.063f,.092f,brass,gild,Vector3.Right);
        for(int side=-1;side<=1;side++)
        {
            Vector3[] path=[new(0,.38f,side*.045f),new(0,.64f,side*.23f),
                new(0,.87f,side*.31f+(side==0?.045f:0)),
                new(0,1.08f,side*.24f),new(0,side==0?1.48f:1.32f,side*.36f+(side==0?.055f:0))];
            float[] width=[.055f,.074f,.069f,.054f,0];
            for(int i=1;i<path.Length;i++)
            {
                var a=path[i-1];var b=path[i];
                blade.Stroke(a,b,width[i-1],width[i],brass,gild,Vector3.Right);
                var across=Vector3.Right.Cross(b-a).Normalized();
                blade.Stroke(a+across*width[i-1]*.80f,b+across*width[i]*.80f,
                    width[i-1]*.20f,width[i]*.20f,metal,edge,Vector3.Right);
            }
        }
        var face=new BenihimeSkin();
        face.Loft(gild,16,new(.13f,.045f,.055f),new(.17f,.11f,.072f),
            new(.27f,.176f,.10f),new(.36f,.17f,.11f),
            new(.43f,.13f,.081f),new(.47f,.046f,.042f));
        foreach(int s in new[]{-1,1})
        {
            face.Bar(new(s*.045f,.31f,-.095f),new(s*.113f,.325f,-.081f),.021f,.016f,black);
            face.Bar(new(s*.045f,.36f,-.096f),new(s*.115f,.35f,-.080f),.012f,.009f,darkGold);
        }
        face.Loft(darkGold,10,new(.205f,.028f,.017f,0,-.088f),
            new(.228f,.046f,.023f,0,-.095f),new(.254f,.028f,.016f,0,-.092f));
        face.Bar(new(0,.315f,-.107f),new(0,.268f,-.125f),.026f,.018f,gild);
        var hilt=face.Mount(weapon,"Canon_Ashisogi_HiltFace");
        hilt.RotationDegrees=new(0,90,0);
    }

    void KonjikiAvatar()
    {
        var goldSkin=new Color("d9ac45");var bright=new Color("ecc969");
        var edge=new Color("f4da86");var dark=new Color("55412b");
        var inkFace=new Color("28222b");var cloth=new Color("842c44");
        var clothRidge=new Color("b54752");var silver=new Color("d1ccd0");
        var b=new BenihimeSkin();
        // Main caterpillar-like connected volumes taper back from a heavy,
        // broad infant head; repeated overlapping segments give real profile.
        for(int i=0;i<6;i++)
        {
            float z=.22f+i*.31f;
            float w=.52f-i*.060f;float d=.39f-i*.030f;
            b.Loft(i%2==0?goldSkin:bright,16,
                new(.16f,.08f,.09f,0,z),new(.28f,w*.78f,d*.79f,0,z),
                new(.52f+w*.25f,w,d,0,z),new(.81f,w*.83f,d*.91f,0,z),
                new(.95f-i*.045f,.07f,.07f,0,z));
            foreach(int s in new[]{-1,1})
            {
                b.Bar(new(s*w*.78f,.38f,z),new(s*(w+.13f),.15f,z-.08f),.11f,.08f,goldSkin);
                b.Bar(new(s*(w+.13f),.15f,z-.08f),new(s*(w+.18f),.12f,z-.18f),.08f,.04f,bright);
            }
        }
        // Front red mantle folds, kept visibly separate from gold body.
        b.Loft(cloth,18,new(.46f,.51f,.37f,0,.09f),
            new(.77f,.59f,.43f,0,.12f),new(1.00f,.54f,.39f,0,.09f),
            new(1.24f,.40f,.31f,0,.02f),new(1.34f,.28f,.22f,0,-.04f));
        for(int i=0;i<11;i++)
        {
            float a=Mathf.Tau*(i+.5f)/11;
            b.Bar(new(Mathf.Cos(a)*.52f,.73f,.12f+Mathf.Sin(a)*.43f),
                new(Mathf.Cos(a)*.40f,1.18f,.02f+Mathf.Sin(a)*.31f),.018f,.012f,clothRidge);
        }
        // Baby-faced gold head. Broad cheek and brow, ink lips and eye slits;
        // no detached heads, gore or literal source asset.
        b.Loft(bright,24,new(1.11f,.14f,.13f,0,-.16f),
            new(1.21f,.36f,.28f,0,-.19f),new(1.42f,.51f,.37f,0,-.16f),
            new(1.62f,.57f,.41f,0,-.14f),new(1.87f,.54f,.38f,0,-.10f),
            new(2.04f,.43f,.34f,0,-.08f),new(2.17f,.16f,.17f,0,-.04f));
        foreach(int s in new[]{-1,1})
        {
            b.Loft(goldSkin,12,new(1.46f,.07f,.11f,s*.48f,-.14f),
                new(1.61f,.12f,.13f,s*.54f,-.12f),new(1.77f,.07f,.09f,s*.52f,-.10f));
            b.Bar(new(s*.12f,1.71f,-.522f),new(s*.36f,1.75f,-.458f),.045f,.033f,inkFace);
            b.Bar(new(s*.13f,1.82f,-.49f),new(s*.38f,1.84f,-.44f),.027f,.014f,dark);
            b.Bar(new(s*.27f,1.49f,-.46f),new(s*.40f,1.53f,-.42f),.022f,.015f,edge);
        }
        b.Loft(goldSkin,12,new(1.48f,.062f,.07f,0,-.48f),
            new(1.56f,.11f,.102f,0,-.51f),new(1.67f,.055f,.06f,0,-.51f));
        b.Loft(inkFace,18,new(1.24f,.066f,.020f,0,-.43f),
            new(1.30f,.16f,.032f,0,-.496f),new(1.37f,.12f,.023f,0,-.513f),
            new(1.40f,.057f,.013f,0,-.51f));
        // Halo above and behind the head, a solid silver circle.
        Vector3 Halo(float a)=>new(Mathf.Cos(a)*.62f,2.23f+Mathf.Sin(a)*.24f,.10f+.32f*Mathf.Sin(a));
        for(int i=0;i<32;i++)b.Bar(Halo(Mathf.Tau*i/32),Halo(Mathf.Tau*(i+1)/32),.026f,.026f,silver);
        var avatar=b.Mount(root,"Canon_Konjiki_Ashisogi_Avatar");
        ornaments.Add((avatar,new(1.40f,.08f,.32f),MotionKind.Float,1));
    }
}
