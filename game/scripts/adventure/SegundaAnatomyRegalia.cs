using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Expose only the existing visual joints; no animation or skeleton changes.
    internal Node3D SegundaForearm(int side)=>elbows[side];
    internal Node3D SegundaShin(int side)=>knees[side];
}

internal sealed partial class ReleaseRegalia
{
    // Persistent visual anatomy, owned by this release despite being mounted
    // to actual animated joints. Dark bat form remains distinct from the
    // first white-robed Murciélago; no body stage or attack data is altered.
    readonly List<MeshInstance3D> segundaParts=[];

    void ClearSegundaAnatomy()
    {
        foreach(var part in segundaParts)
        {
            if(!GodotObject.IsInstanceValid(part))continue;
            part.QueueFree();
            part.GetParent()?.RemoveChild(part);
        }
        segundaParts.Clear();
    }

    void ScaleSegundaAnatomy(float size)
    {
        foreach(var part in segundaParts)
            if(GodotObject.IsInstanceValid(part))
                part.Scale=Vector3.One*Mathf.Max(.001f,size);
    }

    void MountSegunda(SurfaceTool sculpt,Node3D joint,string partName)
    {
        var part=new MeshInstance3D
        {
            Name=partName, Mesh=sculpt.Commit(),
            MaterialOverride=new StandardMaterial3D
            {
                VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled
            },
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityRangeEnd=48
        };
        joint.AddChild(part);
        segundaParts.Add(part);
    }

    static void SegundaTri(SurfaceTool sculpt,Vector3 a,Vector3 b,Vector3 c,Color color)
    {
        if((b-a).Cross(c-a).LengthSquared()<.0000001f)return;
        sculpt.SetColor(color);
        sculpt.AddVertex(a);sculpt.AddVertex(b);sculpt.AddVertex(c);
    }

    void SegundaAnatomy()
    {
        // Actual Segunda head silhouette: a pair of long narrow swept
        // dark horns. Original low-poly facets, not an imported face.
        var dark=new Color("0c1018");
        var ridge=new Color("35404d");
        var shadow=new Color("171b26");
        using(var horns=new SurfaceTool())
        {
            horns.Begin(Mesh.PrimitiveType.Triangles);
            const int n=6;
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 P(float x,float y,float z)=>new(side*x,y,z);
                Vector3[] path=[P(.16f,.19f,.018f),P(.22f,.42f,.02f),
                    P(.31f,.73f,.04f),P(.405f,1.02f,.115f)];
                float[] widths=[.104f,.075f,.040f,.003f];
                var rings=new Vector3[path.Length,n];
                for(int i=0;i<path.Length;i++)
                {
                    var axis=(path[Math.Min(path.Length-1,i+1)]-path[Math.Max(0,i-1)]).Normalized();
                    var x=axis.Cross(Vector3.Back).Normalized();
                    var z=axis.Cross(x).Normalized();
                    for(int j=0;j<n;j++)
                    {
                        float angle=j*Mathf.Tau/n;
                        rings[i,j]=path[i]+(x*Mathf.Cos(angle)+z*Mathf.Sin(angle)*.78f)*widths[i];
                    }
                }
                for(int i=0;i<path.Length-1;i++)
                    for(int j=0;j<n;j++)
                    {
                        int k=(j+1)%n;
                        var tone=j%3==0?ridge:j%3==1?shadow:dark;
                        SegundaTri(horns,rings[i,j],rings[i,k],rings[i+1,k],tone);
                        SegundaTri(horns,rings[i,j],rings[i+1,k],rings[i+1,j],tone);
                    }
                for(int j=0;j<n;j++)
                    SegundaTri(horns,path[0],rings[0,j],rings[0,(j+1)%n],dark);
            }
            MountSegunda(horns,actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot"),"Canon_Segunda_Horns");
        }

        // The dark lower limbs of Segunda are part of its silhouette, not
        // floating spine/shoulder ornaments. Jagged tapered cuffs use local
        // forearm and calf centres read from the existing elbow/boot geometry.
        for(int side=0;side<2;side++)
        {
            SegundaFur(actor.SegundaForearm(side),false,side==0?"Canon_Segunda_LeftForearm":"Canon_Segunda_RightForearm");
            SegundaFur(actor.SegundaShin(side),true,side==0?"Canon_Segunda_LeftShin":"Canon_Segunda_RightShin");
        }
    }

    void SegundaFur(Node3D joint,bool shin,string partName)
    {
        using var fur=new SurfaceTool();
        fur.Begin(Mesh.PrimitiveType.Triangles);
        const int n=10;
        var dark=new Color("10131b");
        var shade=new Color("232b36");
        var edgeTone=new Color("3a444f");
        var ring=new Vector3[3,n];

        // Elbow-to-hand is approximately (0,-.239,-.105), while the
        // separate shin boot pivot extends to y=-.312. Keep the real wrist
        // and foot visible; only the outer limb gets the jagged charcoal fur.
        float low=shin?-.277f:-.214f;
        float endZ=shin?.006f:-.083f;
        float[] ys=[.014f,low*.48f,low];
        float[] rs=shin?[.121f,.107f,.088f]:[.121f,.105f,.077f];
        for(int i=0;i<3;i++)
            for(int j=0;j<n;j++)
            {
                float angle=(j+i*.13f)*Mathf.Tau/n;
                float tooth=(j%2==0?.013f:-.009f);
                ring[i,j]=new Vector3(Mathf.Cos(angle)*(rs[i]+tooth),ys[i]+(i==0?tooth:0),
                    Mathf.Sin(angle)*(rs[i]+tooth)*.90f+endZ*i/2);
            }

        for(int i=0;i<2;i++)
            for(int j=0;j<n;j++)
            {
                int k=(j+1)%n;
                var tone=j%3==0?shade:j%3==1?dark:edgeTone;
                SegundaTri(fur,ring[i,j],ring[i,k],ring[i+1,k],tone);
                SegundaTri(fur,ring[i,j],ring[i+1,k],ring[i+1,j],dark);
            }

        for(int j=0;j<n;j++)
        {
            // Unequal coarse fur points swept back toward the original joint;
            // no literal blades, no moving shader and no collision extension.
            float angle=(j+.39f)*Mathf.Tau/n;
            var tip=new Vector3(.143f*Mathf.Cos(angle),
                .064f+(j%3)*.018f,.134f*Mathf.Sin(angle));
            SegundaTri(fur,ring[0,j],ring[0,(j+1)%n],tip,j%2==0?shade:edgeTone);
        }
        MountSegunda(fur,joint,partName);
    }
}
