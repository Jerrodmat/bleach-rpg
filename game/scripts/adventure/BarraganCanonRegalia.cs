using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Actual original head, face, neck, hair, and the separately skinned
    // nape are visual nodes only; do not hide the actor, its rig or name tag.
    internal Node3D[] BarraganHeadSources()
    {
        var pieces=head.GetChildren().OfType<Node3D>().ToList();
        if(useSkeleton)
            foreach(var mesh in bones.GetChildren().OfType<MeshInstance3D>())
                if(mesh.MaterialOverride is ShaderMaterial paint&&
                    paint.GetShaderParameter("weighted_hair").VariantType==Variant.Type.Bool&&
                    paint.GetShaderParameter("weighted_hair").AsBool())
                    pieces.Add(mesh);
        return pieces.ToArray();
    }
}

internal sealed partial class ReleaseRegalia
{
    readonly List<(Node3D Part,bool Visible)> barraganOriginal=[];
    MeshInstance3D? barraganSkull,barraganAxe;
    bool barraganRevealed;

    // Original sculptural Arrogante: a solid cranial shell, deep cranial
    // cavities, jaw and individually modeled teeth under a fitted crown.
    // The same crowned king remains present in the existing game peak;
    // the slightly broader crown tips/axe are cosmetic, not canon Segunda.
    void BarraganCanon(float growth)
    {
        foreach(var part in actor.BarraganHeadSources())
            barraganOriginal.Add((part,part.Visible));
        var b=new BenihimeSkin();
        var ivory=new Color("e9e2cf");var pale=new Color("fff4dc");
        var shade=new Color("aba99b");var shadow=new Color("625c61");
        var dark=new Color("17131d");var purple=new Color("322137");
        var brass=new Color("b99242");var bright=new Color("e4c575");
        // Rear cranium supports the bones and cavities but remains well
        // behind the actual orbital recesses. The front forehead is a
        // separate solid volume that never caps either eye aperture.
        b.Loft(ivory,20,new(-.145f,.106f,.095f,0,.09f),new(-.085f,.153f,.128f,0,.08f),
            new(.015f,.180f,.136f,0,.075f),new(.115f,.184f,.145f,0,.063f),
            new(.196f,.150f,.131f,0,.045f),new(.237f,.078f,.079f,0,.03f));
        b.Loft(pale,20,new(.078f,.155f,.105f,0,-.070f),new(.105f,.169f,.125f,0,-.045f),
            new(.165f,.164f,.145f,0,-.02f),new(.223f,.115f,.123f,0,0),new(.245f,.041f,.057f));
        const int points=16;
        foreach(int side in new[]{-1,1})
        {
            // Build each real concave orbit from wider rim to a narrow
            // recessed black shell. A flat frontal decal cannot produce
            // this 11 cm front-to-back change in actual mesh depth.
            Vector3 P(int loop,int i)
            {
                float a=Mathf.Tau*(i%points)/points;
                float rx=loop==0?.075f:loop==1?.055f:loop==2?.028f:.005f;
                float ry=loop==0?.063f:loop==1?.044f:loop==2?.026f:.005f;
                float z=loop==0?-.178f:loop==1?-.222f:loop==2?-.132f:-.103f;
                return new(side*.084f+rx*Mathf.Cos(a),.012f+ry*Mathf.Sin(a)+side*.08f*rx*Mathf.Cos(a),z);
            }
            for(int loop=0;loop<3;loop++)
            for(int k=0;k<points;k++)
                b.Quad(P(loop,k),P(loop,k+1),P(loop+1,k+1),P(loop+1,k),
                    loop==0?(k<8?pale:shade):loop==1?shadow:dark);
            b.Quad(new(side*.084f-.008f,.004f,-.101f),new(side*.084f+.008f,.004f,-.101f),
                new(side*.084f+.008f,.020f,-.101f),new(side*.084f-.008f,.020f,-.101f),dark);
            // Prominent orbital ridge, hollow temple and lower cheekbone.
            b.Loft(ivory,12,new(-.146f,.025f,.056f,side*.112f,-.065f),
                new(-.095f,.036f,.085f,side*.124f,-.07f),
                new(-.058f,.043f,.102f,side*.124f,-.058f),
                new(-.035f,.037f,.067f,side*.139f,-.03f));
            b.Bar(new(side*.16f,.035f,-.080f),new(side*.151f,-.093f,-.122f),.026f,.027f,shade);
            b.Bar(new(side*.127f,-.103f,-.105f),new(side*.100f,-.189f,-.118f),.032f,.023f,ivory);
            // Nasal ridge slopes back from the bridge into the inverted
            // triangular recess; the black interior is truly behind.
            b.Bar(new(side*.018f,.049f,-.179f),new(side*.033f,-.066f,-.192f),.026f,.019f,pale);
        }
        b.Quad(new(-.029f,-.073f,-.145f),new(.029f,-.073f,-.145f),
            new(.010f,-.016f,-.140f),new(-.010f,-.016f,-.140f),dark);
        b.Loft(ivory,16,new(-.139f,.098f,.071f,0,-.091f),
            new(-.107f,.112f,.087f,0,-.091f),new(-.076f,.074f,.064f,0,-.087f));
        // Open dark mouth with two sculpted rows of teeth, and a lower
        // jaw/chin separated by a thin but visible black gap.
        b.Loft(dark,12,new(-.200f,.092f,.041f,0,-.130f),new(-.128f,.098f,.050f,0,-.129f));
        b.Loft(ivory,16,new(-.235f,.057f,.033f,0,-.114f),
            new(-.215f,.095f,.064f,0,-.12f),new(-.187f,.096f,.064f,0,-.109f));
        for(int row=0;row<2;row++)
        for(int i=0;i<8;i++)
        {
            float x=-.079f+.0225f*i;
            float z=-.181f+Mathf.Abs(x)*.25f;
            float y=row==0?-.145f:-.182f;
            b.Loft(i%3==0?ivory:pale,8,
                new(y-.012f,.0085f,.014f,x,z),
                new(y+.009f,.0097f,.015f,x,z),
                new(y+.014f,.009f,.013f,x,z));
        }
        // Replace the hidden human neck with a short collar and compact
        // bone spine, joined into the existing dark cape rather than a
        // disconnected floating skull over the player's torso.
        b.Loft(purple,16,new(-.369f,.162f,.133f),new(-.33f,.145f,.115f),
            new(-.283f,.113f,.087f),new(-.245f,.095f,.072f));
        for(int i=0;i<3;i++)
        {
            float y=-.285f+i*.027f;
            b.Loft(shade,10,new(y-.011f,.044f,.045f,0,-.038f),
                new(y,.057f,.049f,0,-.038f),new(y+.010f,.048f,.042f,0,-.038f));
        }
        // Open, beveled eight-spire crown encircles the actual cranium
        // and turns with it. Do not use the previous root-space halo.
        Vector3 Rim(int k,float radius,float y)
        {
            float a=Mathf.Tau*(k%16)/16;
            return new(radius*Mathf.Cos(a),y,radius*.90f*Mathf.Sin(a)+.015f);
        }
        for(int i=0;i<16;i++)
        {
            int k=i+1;
            b.Quad(Rim(i,.168f,.193f),Rim(k,.168f,.193f),Rim(k,.203f,.193f),Rim(i,.203f,.193f),brass);
            b.Quad(Rim(i,.203f,.193f),Rim(k,.203f,.193f),Rim(k,.213f,.249f),Rim(i,.213f,.249f),brass);
            b.Quad(Rim(i,.213f,.249f),Rim(k,.213f,.249f),Rim(k,.179f,.249f),Rim(i,.179f,.249f),bright);
            b.Quad(Rim(i,.179f,.249f),Rim(k,.179f,.249f),Rim(k,.168f,.193f),Rim(i,.168f,.193f),shadow);
            if(i%2==0)
            {
                float tip=(i%4==0?.395f:.345f)+(Peak?.028f:0);
                b.Bar(Rim(i,.194f,.236f),Rim(i,.228f,tip),.040f,.004f,bright);
            }
        }
        var head=actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot");
        barraganSkull=b.Mount(head,"Canon_Arrogante_Skull");
        barraganSkull.Hide();
        BarraganGreatAxe(growth);
    }

    void BarraganGreatAxe(float g)
    {
        var a=new BenihimeSkin();
        var iron=new Color("34303c");var silver=new Color("b4b1ad");
        var dark=new Color("1a1722");var goldLine=new Color("b29453");
        var red=new Color("923a4e");
        Vector3 P(float x,float y,float z=0)=>new(x*g,y*g,z*g);
        a.Bar(P(0,-.55f),P(0,1.45f),.043f*g,.057f*g,iron);
        a.Bar(P(0,-.60f),P(0,-.48f),.057f*g,.057f*g,goldLine);
        a.Bar(P(0,.88f),P(0,1.46f),.077f*g,.068f*g,dark);
        (float Y,float Inner,float Outer,float Depth)[] rows=
        [
            (.73f,.115f,.33f,.022f),(.87f,.073f,.52f,.052f),
            (1.10f,.050f,.65f,.063f),(1.36f,.055f,.61f,.058f),
            (1.53f,.11f,.38f,.033f)
        ];
        foreach(int side in new[]{-1,1})
        {
            Vector3 V(int row,int k)
            {
                var r=rows[row];float ridge=Mathf.Lerp(r.Inner,r.Outer,.74f);
                return k switch {0=>P(side*r.Inner,r.Y),1=>P(side*ridge,r.Y,-r.Depth),
                    2=>P(side*r.Outer,r.Y),_=>P(side*ridge,r.Y,r.Depth)};
            }
            for(int row=0;row<rows.Length-1;row++)
            for(int k=0;k<4;k++)
                a.Quad(V(row,k),V(row,(k+1)%4),V(row+1,(k+1)%4),V(row+1,k),
                    k is 1 or 2?silver:k==0?iron:dark);
            a.Quad(V(0,0),V(0,1),V(0,2),V(0,3),dark);
            int e=rows.Length-1;a.Quad(V(e,0),V(e,1),V(e,2),V(e,3),iron);
        }
        // The central dark fixture joins both axe blades; small red inset
        // catches the existing ash visual without promising a new attack.
        a.Bar(P(0,1.02f,-.068f),P(0,1.28f,-.068f),.070f*g,.070f*g,iron);
        a.Bar(P(0,1.06f,-.127f),P(0,1.23f,-.127f),.024f*g,.024f*g,red);
        barraganAxe=a.Mount(weapon,"Canon_Arrogante_GreatAxe");
    }

    void MoveBarragan(float open)
    {
        if(barraganSkull==null)return;
        // Existing gather/spread masks an exact-size head substitution, not
        // a shrinking skull clipped through the human face. Keep the old
        // face throughout gathering and restore it during the fold.
        bool reveal=ending?barraganRevealed&&open>.50f:open>=.78f;
        if(reveal==barraganRevealed)return;
        barraganRevealed=reveal;
        foreach(var (part,shown) in barraganOriginal)
            if(GodotObject.IsInstanceValid(part))part.Visible=!reveal&&shown;
        barraganSkull.Visible=reveal;
    }

    void ClearBarragan()
    {
        foreach(var (part,shown) in barraganOriginal)
            if(GodotObject.IsInstanceValid(part))part.Visible=shown;
        barraganOriginal.Clear();barraganRevealed=false;
        void Remove(MeshInstance3D? n)
        {
            if(!GodotObject.IsInstanceValid(n))return;
            n!.Hide();n.QueueFree();n.GetParent()?.RemoveChild(n);
        }
        Remove(barraganSkull);Remove(barraganAxe);
        barraganSkull=null;barraganAxe=null;
    }
}
