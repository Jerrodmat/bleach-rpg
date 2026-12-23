using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    enum CompletedPiece { Torso, Shoulder, Forearm, Shin }
    sealed record CompletedPlate(MeshInstance3D Mesh,Node3D Joint,CompletedPiece Piece,int Side);
    readonly List<CompletedPlate> completedFullbring=[];
    MeshInstance3D? completedBlade;

    void ClearCompletedFullbring()
    {
        foreach(var item in completedFullbring)
        {
            if(!GodotObject.IsInstanceValid(item.Mesh))continue;
            item.Mesh.Hide();item.Mesh.QueueFree();item.Mesh.GetParent()?.RemoveChild(item.Mesh);
        }
        completedFullbring.Clear();
        if(GodotObject.IsInstanceValid(completedBlade))
        {
            completedBlade!.Hide();completedBlade.QueueFree();completedBlade.GetParent()?.RemoveChild(completedBlade);
        }
        completedBlade=null;
    }

    void MoveCompletedFullbring(float open)
    {
        float size=Mathf.Max(.001f,open);
        foreach(var item in completedFullbring)
            if(GodotObject.IsInstanceValid(item.Mesh))item.Mesh.Scale=Vector3.One*size;
        // This route's basic authority/poses are fists. Manifest the true
        // styled blade in its existing art animation only, not a phantom
        // long sword on an unarmed punch. No new contact or attack state.
        if(GodotObject.IsInstanceValid(completedBlade))
            completedBlade!.Visible=!Ending&&open>.55f&&actor.Skill>0&&actor.Swing>0;
    }

    void BlackBadgeCompletedRegalia()
    {
        var ink=new Color("19191f");var ridge=new Color("373540");
        var bone=new Color("e8e5d9");var pale=new Color("fff4e7");var shadow=new Color("a9a5af");
        var upper=actor.Rig.UpperBodyPivot;
        void Mount(BenihimeSkin s,Node3D joint,string name,CompletedPiece kind,int side=0)
        {
            var part=s.Mount(joint,name);
            completedFullbring.Add(new(part,joint,kind,side));
        }
        // A genuinely solid bevel plate with a raised central ridge. All
        // armor surfaces are original, not traced sprites or flat decal.
        void Plate(BenihimeSkin s,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal)
        {
            s.Quad(a,b,c,d,shadow);
            s.Quad(a+normal*.012f,b+normal*.012f,c+normal*.012f,d+normal*.012f,bone);
            s.Bar((a+d)*.5f+normal*.014f,(b+c)*.5f+normal*.014f,.009f,.007f,pale);
            s.Quad(a,a+normal*.012f,b+normal*.012f,b,shadow);
            s.Quad(b,b+normal*.012f,c+normal*.012f,c,bone);
            s.Quad(c,c+normal*.012f,d+normal*.012f,d,shadow);
            s.Quad(d,d+normal*.012f,a+normal*.012f,a,bone);
        }

        // The completed Fullbring's black/pale fitted carapace persists
        // between arts. This is not Bankai, Hollowfication or the older
        // incomplete Worn Badge school. The actual face stays uncovered.
        var body=new BenihimeSkin();
        body.Loft(ink,16,new(.035f,.247f,.185f),new(.12f,.250f,.187f),
            new(.25f,.267f,.192f),new(.39f,.300f,.212f),new(.53f,.317f,.206f),
            new(.60f,.294f,.184f),new(.68f,.182f,.142f));
        body.Loft(ridge,16,new(.06f,.255f,.190f),new(.11f,.264f,.198f),
            new(.16f,.252f,.190f));
        // Broad clavicle arc and angular pale ribs against a dark center
        // seam. Front and back carry coherent fitted segmented plates.
        foreach(int f in new[]{-1,1})foreach(int s in new[]{-1,1})
        {
            Vector3 P(float x,float y,float z)=>new(x*s,y,z*f);
            Vector3 N=Vector3.Back*f;
            Plate(body,P(.035f,.53f,.215f),P(.245f,.60f,.169f),P(.293f,.50f,.181f),P(.103f,.405f,.226f),N);
            Plate(body,P(.105f,.383f,.226f),P(.283f,.455f,.187f),P(.270f,.345f,.187f),P(.052f,.255f,.213f),N);
            Plate(body,P(.060f,.233f,.209f),P(.238f,.290f,.176f),P(.202f,.198f,.171f),P(.033f,.153f,.203f),N);
            Plate(body,P(0,.105f,.202f),P(.202f,.135f,.177f),P(.233f,.080f,.174f),P(.036f,.058f,.201f),N);
        }
        // Restrained collar/back spine; no artificial wing, face plate or
        // crown. It leaves genuine head expression and hair unchanged.
        body.Bar(new(0,.65f,.138f),new(0,.68f,.146f),.037f,.025f,bone);
        body.Bar(new(0,.58f,.216f),new(0,.17f,.205f),.022f,.018f,ridge);
        Mount(body,upper,"Canon_CompletedBadge_Chest",CompletedPiece.Torso);

        for(int i=0;i<2;i++)
        {
            int s=i==0?-1:1;
            var shoulder=new BenihimeSkin();
            shoulder.Loft(ink,12,new(-.224f,.095f,.100f),new(-.15f,.128f,.129f),
                new(-.048f,.141f,.137f),new(.047f,.110f,.112f));
            // Pale clean taper with tip at outside shoulder: not Chad's
            // huge asymmetrical gauntlet or a hovering wing.
            shoulder.Loft(bone,12,new(-.174f,.116f,.116f,s*.016f,.004f),
                new(-.096f,.154f,.142f,s*.023f,.006f),new(.015f,.153f,.140f,s*.018f,.005f),
                new(.067f,.082f,.097f,s*.007f,.002f));
            Plate(shoulder,new(s*.030f,-.010f,-.146f),new(s*.13f,.015f,-.098f),
                new(s*.15f,-.092f,-.107f),new(s*.039f,-.144f,-.136f),Vector3.Forward);
            shoulder.Bar(new(s*.065f,-.161f,-.094f),new(s*.135f,-.111f,-.071f),.011f,.010f,ridge);
            Mount(shoulder,i==0?actor.Rig.LeftArmPivot:actor.Rig.RightArmPivot,
                i==0?"Canon_CompletedBadge_LeftShoulder":"Canon_CompletedBadge_RightShoulder",CompletedPiece.Shoulder,i);

            var forearm=new BenihimeSkin();
            forearm.Loft(ink,14,new(-.291f,.068f,.080f,0,-.092f),
                new(-.245f,.093f,.105f,0,-.072f),new(-.135f,.122f,.123f,0,-.030f),
                new(-.035f,.126f,.124f),new(.078f,.086f,.088f));
            // Narrow forearm armor terminates before real fingers.
            forearm.Loft(bone,14,new(-.263f,.078f,.094f,0,-.096f),
                new(-.211f,.102f,.112f,0,-.072f),new(-.101f,.135f,.132f,0,-.024f),
                new(.025f,.126f,.123f),new(.062f,.087f,.085f));
            Plate(forearm,new(-.066f,.014f,-.115f),new(.066f,.014f,-.115f),
                new(.079f,-.135f,-.153f),new(-.079f,-.135f,-.153f),Vector3.Forward);
            foreach(int k in new[]{-1,1})
                forearm.Bar(new(k*.081f,-.093f,-.128f),new(k*.057f,-.234f,-.179f),.013f,.009f,ridge);
            Mount(forearm,actor.SegundaForearm(i),
                i==0?"Canon_CompletedBadge_LeftForearm":"Canon_CompletedBadge_RightForearm",CompletedPiece.Forearm,i);

            var shin=new BenihimeSkin();
            shin.Loft(ink,14,new(-.306f,.079f,.096f,0,.008f),
                new(-.223f,.100f,.105f,0,.014f),new(-.084f,.119f,.119f),
                new(.046f,.123f,.127f),new(.105f,.104f,.119f));
            shin.Loft(bone,14,new(-.277f,.086f,.107f,0,.002f),
                new(-.201f,.110f,.121f,0,.003f),new(-.068f,.127f,.137f),
                new(.054f,.128f,.138f),new(.094f,.108f,.125f));
            Plate(shin,new(-.065f,.043f,-.132f),new(.065f,.043f,-.132f),
                new(.043f,-.24f,-.108f),new(-.043f,-.24f,-.108f),Vector3.Forward);
            shin.Bar(new(-.063f,-.20f,-.104f),new(.063f,-.20f,-.104f),.014f,.013f,ridge);
            Mount(shin,actor.SegundaShin(i),
                i==0?"Canon_CompletedBadge_LeftShin":"Canon_CompletedBadge_RightShin",CompletedPiece.Shin,i);
        }

        var blade=new BenihimeSkin();
        // Compact black blade with white folded cutting edge, not the
        // previous round hoop. The existing fist route remains untouched;
        // this weapon is presented only when actual skill poses are active.
        blade.Loft(ink,8,new(.11f,.023f,.073f),new(.25f,.028f,.125f,0,.019f),
            new(.53f,.030f,.142f,0,.040f),new(.88f,.025f,.119f,0,.078f),
            new(1.18f,.020f,.087f,0,.118f),new(1.40f,.003f,.006f,0,.175f));
        blade.Bar(Vector3.Down*.24f,Vector3.Up*.14f,.040f,.039f,ridge);
        for(int s=-1;s<=1;s+=2)
        {
            blade.Bar(new(0,.136f,0),new(0,.19f,s*.126f),.037f,.012f,bone);
            blade.Bar(new(s*.024f,.25f,.122f),new(s*.028f,.53f,.166f),.017f,.016f,pale);
            blade.Bar(new(s*.028f,.53f,.166f),new(s*.022f,.88f,.185f),.016f,.013f,bone);
            blade.Bar(new(s*.022f,.88f,.185f),new(s*.004f,1.40f,.175f),.013f,.0015f,pale);
        }
        completedBlade=blade.Mount(weapon,"Canon_CompletedBadge_CastBlade");
        completedBlade.Visible=false;
    }
}
