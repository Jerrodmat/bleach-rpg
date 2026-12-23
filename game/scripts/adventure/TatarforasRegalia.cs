using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    readonly List<(Node3D Part,bool Visible)> tatarOriginal=[];
    readonly List<(MeshInstance3D Part,int Side)> tatarParts=[];
    MeshInstance3D? tatarMask;
    bool tatarRevealed;

    // Fitted original Tatar Foras appearance for the existing true
    // Vollstandig, not the separate giant horror silhouette or a new
    // stage. The existing fear bow, strings and combat controller remain
    // unchanged. The drawn fear arts still use their authored hit areas.
    void TatarforasCanon()
    {
        foreach(var part in actor.BarraganHeadSources())
            tatarOriginal.Add((part,part.Visible));
        var pale=new Color("ebe3d9");var ivory=new Color("fff2e0");
        var shade=new Color("a9a1a7");var dark=new Color("141018");
        var deep=new Color("171221");var hair=new Color("241b2c");
        var plum=new Color("46314f");var violet=new Color("8b48b9");
        var thorn=new Color("b77cd7");var stitch=new Color("35303b");
        var upper=actor.Rig.UpperBodyPivot;
        var head=upper.GetNode<Node3D>("head_pivot");
        var mask=new BenihimeSkin();

        // A long, pale, fitted face supported by a dark cranial shell.
        // Eyes and mouth are recessed between sculptural face surfaces.
        mask.Loft(dark,20,new(-.205f,.078f,.090f,0,.075f),
            new(-.12f,.149f,.141f,0,.076f),new(.015f,.173f,.154f,0,.067f),
            new(.128f,.181f,.151f,0,.053f),new(.231f,.143f,.121f,0,.042f),
            new(.282f,.065f,.064f,0,.035f));
        mask.Loft(pale,20,new(.059f,.145f,.095f,0,-.067f),
            new(.113f,.174f,.124f,0,-.043f),new(.188f,.166f,.139f,0,-.018f),
            new(.242f,.117f,.103f,0,.005f),new(.271f,.043f,.055f,0,.03f));
        const int eyeN=20;
        foreach(int side in new[]{-1,1})
        {
            Vector3 P(int ring,int i)
            {
                float a=Mathf.Tau*(i%eyeN)/eyeN;
                float rx=ring==0?.073f:ring==1?.049f:ring==2?.028f:.005f;
                float ry=ring==0?.064f:ring==1?.041f:ring==2?.025f:.005f;
                float z=ring==0?-.185f:ring==1?-.230f:ring==2?-.145f:-.119f;
                return new(side*.087f+rx*Mathf.Cos(a),.005f+ry*Mathf.Sin(a)+side*.09f*rx*Mathf.Cos(a),z);
            }
            for(int r=0;r<3;r++)
            for(int k=0;k<eyeN;k++)
                mask.Quad(P(r,k),P(r,k+1),P(r+1,k+1),P(r+1,k),
                    r==0?k<10?ivory:shade:r==1?stitch:dark);
            // Dark inner cavity with tiny violet iris; not a painted pupil.
            mask.Loft(deep,12,new(-.020f,.024f,.008f,side*.087f,-.150f),
                new(.005f,.028f,.013f,side*.087f,-.151f),
                new(.028f,.018f,.008f,side*.087f,-.150f));
            mask.Loft(thorn,10,new(-.004f,.005f,.005f,side*.087f,-.165f),
                new(.004f,.009f,.005f,side*.087f,-.166f),
                new(.014f,.004f,.004f,side*.087f,-.165f));
            mask.Loft(pale,12,new(-.236f,.026f,.037f,side*.081f,-.073f),
                new(-.172f,.041f,.084f,side*.119f,-.087f),
                new(-.098f,.049f,.107f,side*.131f,-.064f),
                new(-.038f,.043f,.075f,side*.145f,-.048f));
            mask.Bar(new(side*.017f,.042f,-.185f),new(side*.022f,-.064f,-.209f),.022f,.018f,ivory);
            // Two charcoal strands sculpted behind the cheek and continuous
            // with the visible upper cranium and nape.
            for(int k=0;k<3;k++)
            {
                float x=side*(.141f+k*.022f);
                mask.Loft(k==1?hair:dark,10,new(-.391f-.043f*k,.007f,.008f,x*1.40f,.118f+.04f*k),
                    new(-.25f,.033f,.042f,x*1.16f,.087f+.031f*k),
                    new(-.056f,.046f,.067f,x,.056f+.026f*k),
                    new(.147f,.043f,.067f,x*.87f,.043f+.027f*k),
                    new(.237f,.015f,.029f,x*.72f,.073f+.032f*k));
            }
        }
        mask.Loft(dark,16,new(-.228f,.063f,.032f,0,-.134f),
            new(-.177f,.104f,.053f,0,-.125f),new(-.109f,.109f,.068f,0,-.126f),
            new(-.084f,.083f,.035f,0,-.109f));
        mask.Loft(pale,16,new(-.274f,.044f,.036f,0,-.092f),
            new(-.248f,.087f,.051f,0,-.116f),new(-.22f,.094f,.058f,0,-.105f));
        for(int row=0;row<2;row++)
        for(int k=0;k<10;k++)
        {
            float x=(k-4.5f)*.018f,z=-.187f+.23f*Mathf.Abs(x);
            float y=row==0?-.121f:-.212f;
            float tip=y+(row==0?-.034f:.028f);
            float lo=Mathf.Min(y,tip),hi=Mathf.Max(y,tip);
            mask.Loft(k%3==0?shade:ivory,8,new(lo,.005f,.012f,x,z),
                new((lo+hi)*.5f,.0095f,.014f,x,z),new(hi,.006f,.009f,x,z));
        }
        mask.Loft(shade,16,new(-.403f,.135f,.117f),new(-.356f,.105f,.093f),
            new(-.290f,.082f,.075f),new(-.246f,.080f,.070f));
        // True thorn circlet is a closed, dimensional, open-centred rim.
        // Each thorn is joined to it instead of a separate floating spike.
        const int count=24;
        Vector3 C(int k,float radius,float y)
        {
            float a=Mathf.Tau*(k%count)/count;
            return new(radius*Mathf.Cos(a),y+.019f*Mathf.Sin(a),.035f+.82f*radius*Mathf.Sin(a));
        }
        for(int k=0;k<count;k++)
        {
            mask.Bar(C(k,.261f,.317f),C(k+1,.261f,.317f),.018f,.018f,deep);
            mask.Bar(C(k,.264f,.321f),C(k+1,.264f,.321f),.008f,.008f,violet);
            if(k%2==0)
                mask.Bar(C(k,.263f,.317f),C(k,.34f,k%4==0?.504f:.435f),
                    .024f,.003f,k%4==0?thorn:plum);
        }
        // Two dark supporting rises connect the ring to the actual head.
        foreach(int side in new[]{-1,1})
            mask.Bar(new(side*.150f,.166f,.111f),new(side*.247f,.317f,.069f),.025f,.014f,hair);
        tatarMask=mask.Mount(head,"Canon_Tatarforas_DeathMask");
        tatarMask.Hide();

        // The narrow pale torso and long dark rear mantle are actual
        // chest-local volumes, not expanding body collision or fake wings.
        var mantle=new BenihimeSkin();
        mantle.Loft(pale,24,new(.090f,.240f,.182f),new(.216f,.262f,.200f),
            new(.365f,.284f,.207f),new(.501f,.300f,.211f),new(.604f,.224f,.17f),
            new(.659f,.118f,.121f));
        mantle.Bar(new(0,.112f,-.184f),new(0,.558f,-.205f),.012f,.011f,stitch);
        for(int k=0;k<11;k++)
        {
            float y=.14f+k*.040f,z=-.205f-.013f*Mathf.Sin(k*Mathf.Pi/10);
            mantle.Bar(new(-.035f,y,z),new(.035f,y+.020f,z+.006f),.007f,.007f,stitch);
        }
        for(int side=-1;side<=1;side+=2)
        for(int k=0;k<4;k++)
        {
            float x=side*(.105f+.043f*k),z=.169f+.030f*k;
            mantle.Loft(k%2==0?dark:hair,10,new(-.390f-.058f*k,.005f,.008f,x*1.22f,z+.10f),
                new(-.235f,.036f,.040f,x*1.20f,z+.12f),
                new(.120f,.051f,.067f,x,z+.085f),new(.425f,.065f,.065f,x,z+.032f),
                new(.587f,.028f,.040f,x*.74f,z-.007f));
        }
        tatarParts.Add((mantle.Mount(upper,"Canon_Tatarforas_Mantle"),0));

        foreach(int side in new[]{-1,1})
        {
            // Two branching fear briars emerge from the upper back. The
            // stylised energy thorn silhouette is cosmetic, no attack or
            // damage inference and no broad conventional angel wings.
            var briar=new BenihimeSkin();
            Vector3 P(float x,float y,float z)=>new(side*x,y,z);
            Vector3[] stem=[P(.21f,.39f,.18f),P(.42f,.53f,.27f),P(.67f,.71f,.34f),
                P(.84f,.90f,.38f),P(.98f,1.10f,.45f)];
            for(int i=0;i<stem.Length-1;i++)
                briar.Bar(stem[i],stem[i+1],.056f-.010f*i,.046f-.011f*i,deep);
            for(int i=1;i<stem.Length-1;i++)
            {
                var p=stem[i];var tip=p+P(.29f+.06f*i,-.18f-.055f*i,.055f);
                var knee=p.Lerp(tip,.53f)+Vector3.Down*.036f;
                briar.Bar(p,knee,.037f,.024f,plum);
                briar.Bar(knee,tip,.024f,.004f,violet);
                briar.Bar(knee,knee+P(.088f,.14f,.036f),.019f,.003f,thorn);
                briar.Bar(p,p+P(-.065f,.215f,.04f),.029f,.004f,plum);
            }
            briar.Bar(stem[^2],P(1.17f,.84f,.49f),.024f,.003f,thorn);
            tatarParts.Add((briar.Mount(upper,side<0?"Canon_Tatarforas_LeftBriar":"Canon_Tatarforas_RightBriar"),side));
        }
    }

    void MoveTatarforas(float open,float speed)
    {
        if(tatarMask==null)return;
        bool reveal=ending?tatarRevealed&&open>.50f:open>=.78f;
        if(tatarRevealed!=reveal)
        {
            tatarRevealed=reveal;
            foreach(var (part,shown) in tatarOriginal)
                if(GodotObject.IsInstanceValid(part))part.Visible=!reveal&&shown;
            tatarMask.Visible=reveal;
        }
        foreach(var (part,side) in tatarParts)
        {
            part.Scale=Vector3.One*Mathf.Max(.001f,open);
            if(side==0)continue;
            // Pivot at the actual upper-body origin and preserve attached
            // thorn bases. Restrict drift so neither approaches the hands.
            part.Rotation=new(.018f*Mathf.Sin(clock*2.2f),0,
                side*(.025f*Mathf.Sin(clock*3.2f)+.045f*speed));
        }
    }

    void ClearTatarforas()
    {
        foreach(var (part,shown) in tatarOriginal)
            if(GodotObject.IsInstanceValid(part))part.Visible=shown;
        tatarOriginal.Clear();tatarRevealed=false;
        void Remove(MeshInstance3D? part)
        {
            if(!GodotObject.IsInstanceValid(part))return;
            part!.Hide();part.QueueFree();part.GetParent()?.RemoveChild(part);
        }
        Remove(tatarMask);tatarMask=null;
        foreach(var (part,_) in tatarParts)Remove(part);
        tatarParts.Clear();
    }
}
