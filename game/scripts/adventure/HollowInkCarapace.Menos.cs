using Godot;

namespace Adventure;

internal static partial class HollowInkCarapace
{
    static void FitMenosSignature(Node3D torso,Node3D mask,Color bone)
    {
        using var drape=new Sculpt();
        using var cowl=new Sculpt();
        Color black=new("171923"), fold=new("232735"), ivory=bone.Lerp(new Color("efe7d5"),.52f);

        // Existing rear drape stays. Split front panels stop above lower legs,
        // retaining stride and claw articulation rather than a solid cone.
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 M(float x,float y,float z)=>Mir(side,x,y,z);
            drape.Mantle(
                [M(.055f,.40f,-.245f),M(.18f,.39f,-.285f),M(.31f,.35f,-.252f),M(.41f,.32f,-.105f)],
                [M(.095f,-.04f,-.285f),M(.23f,-.02f,-.33f),M(.36f,-.015f,-.24f),M(.42f,-.065f,-.105f)],
                [M(.145f,-.61f,-.32f),M(.27f,-.71f,-.34f),M(.43f,-.65f,-.235f),M(.49f,-.55f,-.09f)],
                black);
            drape.Plate([M(.16f,.36f,-.289f),M(.24f,.31f,-.293f),M(.28f,-.02f,-.337f),
                M(.21f,-.33f,-.344f)],M(.225f,.03f,-.361f),fold,black,.009f);

            // A ruff of bone sweeps around the rear/side of the neck.
            // Open front for mask; tips stay inside original shoulder width.
            for(int i=0;i<4;i++)
            {
                float angle=.15f+i*.35f;
                var root=M(Mathf.Cos(angle)*.19f,.675f,.020f+Mathf.Sin(angle)*.15f);
                var shoulder=M(Mathf.Cos(angle)*.27f,.746f,.035f+Mathf.Sin(angle)*.20f);
                var point=M(Mathf.Cos(angle)*.35f,.825f-.025f*i,.055f+Mathf.Sin(angle)*.27f);
                drape.Barb([root,shoulder,point],[.047f,.029f,0],ivory,bone,.64f);
            }
        }

        // Closed cap, open-front hood behind the original white face.
        // Head-local min z > -.14, well behind the -.304 eye sockets.
        const int segments=10;
        var bottom=new Vector3[segments+1];
        var middle=new Vector3[segments+1];
        var top=new Vector3[segments+1];
        for(int i=0;i<=segments;i++)
        {
            float t=-.20f+(Mathf.Pi+.40f)*i/segments;
            bottom[i]=new(Mathf.Cos(t)*.18f,-.19f,.045f+Mathf.Sin(t)*.17f);
            middle[i]=new(Mathf.Cos(t)*.277f,.065f,.036f+Mathf.Sin(t)*.27f);
            top[i]=new(Mathf.Cos(t)*.223f,.255f,.044f+Mathf.Sin(t)*.19f);
        }
        cowl.Mantle(top,middle,bottom,black);
        cowl.Plate(top,new Vector3(0,.335f,.105f),fold,black,.013f);

        drape.Finish(torso,"MenosCeremonialMantle");
        cowl.Finish(mask,"MenosSableCowl");
    }
}
