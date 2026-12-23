using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    enum GerardMount { Helmet, Breast, Shoulder, Wing }
    sealed record GerardPart(MeshInstance3D Mesh,Node3D Joint,GerardMount Mount,int Side);
    readonly List<GerardPart> gerardParts=[];

    // Miracle is a size-changing power in the story. This fitted regalia
    // is a bounded visual adaptation of the existing playable stages:
    // it never grows the player's body/collision/camera or makes a new
    // health rule. The original Quincy bow and strings are still native.
    void GerardCanon()
    {
        var silver=new Color("d7dbe0");var white=new Color("f3f4ef");
        var steel=new Color("7e899e");var dark=new Color("313b50");
        var trim=new Color("c7a167");var goldHighlight=new Color("ebd4a3");
        var upper=actor.Rig.UpperBodyPivot;
        var head=upper.GetNode<Node3D>("head_pivot");
        void Mount(BenihimeSkin art,Node3D parent,string name,GerardMount type,int side=0,Vector3 position=default)
        {
            var part=art.Mount(parent,name);part.Position=position;
            gerardParts.Add(new(part,parent,type,side));
        }

        var helm=new BenihimeSkin();
        // Open fitted metal circlet/forehead. The real face and hair remain
        // visible underneath; no painted-in opaque eye or fake face.
        const int sides=24;
        Vector3 Rim(int k,float rx,float rz,float y)
        {
            float a=Mathf.Tau*(k%sides)/sides;
            return new(rx*Mathf.Cos(a),y,.014f+rz*Mathf.Sin(a));
        }
        for(int k=0;k<sides;k++)
        {
            int n=k+1;
            helm.Quad(Rim(k,.209f,.237f,.095f),Rim(n,.209f,.237f,.095f),
                Rim(n,.221f,.244f,.181f),Rim(k,.221f,.244f,.181f),steel);
            helm.Quad(Rim(k,.221f,.244f,.181f),Rim(n,.221f,.244f,.181f),
                Rim(n,.181f,.196f,.181f),Rim(k,.181f,.196f,.181f),white);
            helm.Quad(Rim(k,.181f,.196f,.181f),Rim(n,.181f,.196f,.181f),
                Rim(n,.177f,.199f,.095f),Rim(k,.177f,.199f,.095f),dark);
            helm.Quad(Rim(k,.177f,.199f,.095f),Rim(n,.177f,.199f,.095f),
                Rim(n,.209f,.237f,.095f),Rim(k,.209f,.237f,.095f),trim);
        }
        // Central raised iron ridge and a narrow nose guard. No metal crosses
        // either actual pupil position or jaw/mouth expression.
        helm.Loft(silver,12,new(-.032f,.014f,.023f,0,-.199f),
            new(.048f,.021f,.034f,0,-.198f),new(.112f,.049f,.041f,0,-.195f),
            new(.195f,.065f,.030f,0,-.169f),new(.267f,.020f,.022f,0,-.113f));
        helm.Bar(new(0,.11f,-.239f),new(0,.228f,-.178f),.011f,.008f,goldHighlight);
        for(int side=-1;side<=1;side+=2)
        {
            // Sculpted temple/cheek rail surrounds the eye opening rather
            // than blocking the actual animated expression or hanging free.
            helm.Loft(steel,12,new(-.117f,.018f,.036f,side*.163f,-.128f),
                new(-.049f,.027f,.054f,side*.171f,-.122f),
                new(.023f,.035f,.075f,side*.183f,-.091f),
                new(.121f,.039f,.081f,side*.184f,-.066f),
                new(.162f,.031f,.051f,side*.188f,-.062f));
            helm.Bar(new(side*.17f,-.090f,-.160f),new(side*.196f,.105f,-.127f),.012f,.015f,silver);
            // Five solid feathered iron vanes per side, rooted on the
            // same forehead band. Mirrored upward taper and bevels read
            // as a winged knight helmet, not horns or giant floating halo.
            for(int k=0;k<5;k++)
            {
                float baseY=.121f+.022f*k,tip=baseY+.251f+.039f*k+(Peak?.10f:0);
                float baseX=.188f+.009f*k,outer=baseX+.21f+.018f*k+(Peak?.027f:0);
                float z=.014f+.026f*k;
                helm.Loft(k%2==0?silver:steel,8,
                    new(baseY,.032f,.024f,side*baseX,z),
                    new(baseY+.064f,.054f,.037f,side*(baseX+.069f),z+.010f),
                    new(Mathf.Lerp(baseY,tip,.64f),.044f,.025f,side*(outer-.069f),z+.032f),
                    new(tip,.0035f,.0035f,side*outer,z+.061f));
                helm.Bar(new(side*(baseX+.020f),baseY+.026f,z-.024f),
                    new(side*(outer-.014f),tip-.019f,z+.052f),.008f,.003f,white);
            }
        }
        Mount(helm,head,"Canon_Gerard_WingedIronHelm",GerardMount.Helmet);

        // Fitted solid gorget, broad cuirass and layered waist. All sculpt
        // is in the actual torso-local rig frame, not actor-space spikes.
        var breast=new BenihimeSkin();
        breast.Loft(dark,20,new(.10f,.246f,.182f),new(.20f,.236f,.178f),
            new(.33f,.265f,.199f),new(.45f,.295f,.207f),
            new(.57f,.278f,.188f),new(.625f,.174f,.148f));
        breast.Loft(steel,20,new(.205f,.246f,.200f),new(.285f,.264f,.213f),
            new(.43f,.315f,.232f),new(.51f,.310f,.227f),new(.58f,.264f,.199f),new(.609f,.188f,.162f));
        breast.Loft(silver,16,new(.56f,.172f,.155f),new(.62f,.153f,.151f),new(.672f,.121f,.124f));
        // Raised broad panels plus metal bevels along the gothic cut.
        foreach(int side in new[]{-1,1})
        {
            Vector3 P(float x,float y,float z)=>new(side*x,y,z);
            breast.Quad(P(.016f,.53f,-.224f),P(.188f,.54f,-.175f),
                P(.258f,.447f,-.134f),P(.033f,.388f,-.234f),silver);
            breast.Quad(P(.033f,.388f,-.234f),P(.258f,.447f,-.134f),
                P(.207f,.319f,-.16f),P(.017f,.257f,-.207f),steel);
            breast.Bar(P(.030f,.531f,-.229f),P(.178f,.54f,-.179f),.014f,.014f,white);
            breast.Bar(P(.038f,.392f,-.239f),P(.207f,.319f,-.165f),.015f,.008f,trim);
        }
        breast.Bar(new(0,.287f,-.225f),new(0,.595f,-.212f),.023f,.026f,goldHighlight);
        breast.Bar(new(-.104f,.448f,-.221f),new(.104f,.448f,-.221f),.023f,.023f,trim);
        for(int k=0;k<3;k++)
        {
            float y=.135f+.032f*k;
            breast.Loft(k==1?trim:steel,16,new(y,.251f,.191f),
                new(y+.020f,.258f,.198f),new(y+.029f,.246f,.183f));
        }
        Mount(breast,upper,"Canon_Gerard_Cuirass",GerardMount.Breast);

        for(int side=-1;side<=1;side+=2)
        {
            var joint=side<0?actor.Rig.LeftArmPivot:actor.Rig.RightArmPivot;
            var plate=new BenihimeSkin();
            float broad=Peak?.170f:.151f;
            plate.Loft(steel,16,new(-.183f,.103f,.107f,side*.016f),new(-.115f,.133f,.135f,side*.028f),
                new(-.038f,broad,.151f,side*.030f),new(.040f,broad,.145f,side*.022f),
                new(.107f,.100f,.105f,side*.022f));
            plate.Loft(silver,12,new(-.09f,.091f,.124f,side*.075f),
                new(-.025f,.135f,.158f,side*.061f),new(.052f,.112f,.131f,side*.056f),
                new(.142f,.020f,.041f,side*.106f));
            plate.Bar(new(side*.160f,-.14f,-.05f),new(side*.169f,-.032f,-.105f),.015f,.019f,goldHighlight);
            Mount(plate,joint,side<0?"Canon_Gerard_LeftPauldron":"Canon_Gerard_RightPauldron",GerardMount.Shoulder,side);
        }

        if(!Peak)return;
        // Existing Vollständig gains a broad, articulated two-wing mantle.
        // This is original compact visual adaptation of the angelic form,
        // not a giant-player mechanic or new progression stage.
        for(int side=-1;side<=1;side+=2)
        {
            var wing=new BenihimeSkin();
            wing.Loft(steel,12,new(-.16f,.075f,.077f,side*.09f,.012f),
                new(.005f,.125f,.112f,side*.16f,.02f),new(.19f,.161f,.099f,side*.26f,.067f),
                new(.44f,.089f,.074f,side*.39f,.12f));
            for(int k=0;k<7;k++)
            {
                float f=k/6f,tipY=.99f-f*1.24f,tipX=1.31f-.34f*f;
                float x=.18f+.15f*f, y=.18f-.14f*f, z=.045f+.050f*f;
                // Each overlapping broad ivory feather is a solid closed
                // foil with a taper and dark lower edge.
                wing.Loft(k%2==0?white:silver,10,
                    new(y,.046f,.037f,side*x,z),
                    new(Mathf.Lerp(y,tipY,.35f),.143f,.055f,side*(x+.36f),z+.04f),
                    new(Mathf.Lerp(y,tipY,.71f),.104f,.047f,side*(tipX-.19f),z+.091f),
                    new(tipY,.003f,.003f,side*tipX,z+.141f));
                wing.Bar(new(side*(x+.10f),Mathf.Lerp(y,tipY,.15f),z-.03f),
                    new(side*(tipX-.09f),Mathf.Lerp(y,tipY,.88f),z+.10f),.010f,.003f,PaleWing());
            }
            Mount(wing,upper,side<0?"Canon_Gerard_LeftWing":"Canon_Gerard_RightWing",GerardMount.Wing,side,
                new(.18f*side,.48f,.22f));
        }
        Color PaleWing()=>new Color("9fbcd2");
    }

    void MoveGerard(float size,float speed)
    {
        foreach(var part in gerardParts)
        {
            part.Mesh.Scale=Vector3.One*Mathf.Max(.001f,size);
            if(part.Mount!=GerardMount.Wing)continue;
            float fold=1-Mathf.Min(1,size);
            part.Mesh.Rotation=new(.05f*Mathf.Sin(clock*3.2f),
                -part.Side*(.16f+.30f*speed+.70f*fold),
                part.Side*(.035f*Mathf.Sin(clock*2.7f)-.40f*fold));
        }
    }

    void ClearGerard()
    {
        foreach(var part in gerardParts)
        {
            if(!GodotObject.IsInstanceValid(part.Mesh))continue;
            part.Mesh.Hide();part.Mesh.QueueFree();part.Mesh.GetParent()?.RemoveChild(part.Mesh);
        }
        gerardParts.Clear();
    }
}
