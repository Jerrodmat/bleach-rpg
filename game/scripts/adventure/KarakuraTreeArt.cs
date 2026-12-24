using Godot;

namespace Adventure;

public partial class WorldArt
{
    internal static bool TownTreeArtEnabled = !OS.GetCmdlineUserArgs().Contains("classic-town-trees");
    readonly List<(Transform3D Pose,Color Tint)> townTreeRows=[];
    ArrayMesh? townTreeBarkMesh,townTreeCanopyMesh;

    void QueueTownTree(float x,float z,bool pink,float scale,float spin,float variation,int shade)
    {
        // Species have subtly different dimensions while the original root,
        // collider and surrounding authored layout remain exactly the same.
        float width=(pink?1.01f:.92f)+.065f*(variation-.5f);
        float height=(pink?.99f:1.04f)+.035f*(variation-.5f);
        var at=_district*new Vector3(lotX+x,0,lotZ+z);
        Basis pose=_district*new Basis(Vector3.Up,Mathf.Tau*spin)*
            Basis.FromScale(new Vector3(width,height,width)*scale);
        string paint=pink ? shade switch{0=>"f8c7d6",1=>"ffe0e5",_=>"eaa9c2"} :
            shade switch{0=>"83ab59",1=>"a1b970",_=>"65a468"};
        Color tint=new Color(paint).SrgbToLinear();
        tint.A=pink?1:0; // existing spray shader: species, not opacity
        townTreeRows.Add((new Transform3D(pose,at),tint));
    }

    void FinishTownTrees()
    {
        if(townTreeRows.Count==0)return;
        if(townTreeBarkMesh==null||townTreeCanopyMesh==null)
        {
            bark??=new ShaderMaterial{Shader=GD.Load<Shader>("res://shaders/society_bark.gdshader")};
            (townTreeBarkMesh,townTreeCanopyMesh)=GroveMesh.TownTree(bark,GardenMaterial());
        }
        // Exactly two instance batches for the whole streamed block, regardless
        // of its tree count. No tree, branch, leaf or blossom scene nodes.
        SubmitTownTreeBatch(townTreeBarkMesh,"KarakuraTreeBark",false);
        SubmitTownTreeBatch(townTreeCanopyMesh,"KarakuraTreeCanopy",true);
        townTreeRows.Clear();
    }

    // Erased in the ordinary assembly; fixture records actual setter payload.
    partial void World01TreeSubmittedForQa(StaticBody3D owner,string name,float[] payload);

    void SubmitTownTreeBatch(ArrayMesh mesh,string name,bool color)
    {
        int stride=color?16:12;
        var payload=new float[townTreeRows.Count*stride];
        Vector3 lo=new(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
        Vector3 hi=new(float.NegativeInfinity,float.NegativeInfinity,float.NegativeInfinity);
        var bounds=mesh.GetAabb();
        for(int i=0;i<townTreeRows.Count;i++)
        {
            // Actual Godot MultiMesh buffer: three affine rows, then color
            // when enabled. Same submitted array is observable in native QA
            // without pretending the Dummy backend rendered a tree.
            var (pose,tint)=townTreeRows[i];
            var basis=pose.Basis;var origin=pose.Origin;
            int p=i*stride;
            payload[p]=basis.X.X;payload[p+1]=basis.Y.X;payload[p+2]=basis.Z.X;payload[p+3]=origin.X;
            payload[p+4]=basis.X.Y;payload[p+5]=basis.Y.Y;payload[p+6]=basis.Z.Y;payload[p+7]=origin.Y;
            payload[p+8]=basis.X.Z;payload[p+9]=basis.Y.Z;payload[p+10]=basis.Z.Z;payload[p+11]=origin.Z;
            if(color){payload[p+12]=tint.R;payload[p+13]=tint.G;payload[p+14]=tint.B;payload[p+15]=tint.A;}
            for(int corner=0;corner<8;corner++)
            {
                Vector3 q=bounds.Position+bounds.Size*new Vector3((corner&1)==0?0:1,(corner&2)==0?0:1,(corner&4)==0?0:1);
                q=pose*q;
                lo=lo.Min(q);hi=hi.Max(q);
            }
        }
        var group=new MultiMesh{
            TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
            UseColors=color,Mesh=mesh,InstanceCount=townTreeRows.Count
        };
        group.Buffer=payload;
        World01TreeSubmittedForQa(_solid,name,payload);
        // CPU bounds include the known card gust amplitude, keeping the
        // alpha silhouette/cast shadow stable during a camera orbit.
        _solid.AddChild(new MultiMeshInstance3D{
            Name=name,Multimesh=group,CustomAabb=new Aabb(lo-Vector3.One*.26f,hi-lo+Vector3.One*.52f),
            VisibilityRangeEnd=220,VisibilityRangeEndMargin=12,ExtraCullMargin=.19f
        });
    }
}
