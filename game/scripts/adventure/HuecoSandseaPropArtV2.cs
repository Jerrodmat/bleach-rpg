using Godot;
using System.Security.Cryptography;

namespace Adventure;

public partial class WorldArt
{
    // Optional original prop art only inside the explicitly opted-in WORLD41 sandsea.
    // No saved setting, geometry physics, road, lore, quest, or encounter ownership.
    internal static bool HuecoSandseaPropsV2Requested=OS.GetCmdlineUserArgs().Contains("hueco-sandsea-props-v2");
    private bool huecoSandseaPropsV2;
    private bool sandseaV2Attempted;
    private Mesh[,]? sandseaV2Meshes;
    private StandardMaterial3D? sandseaV2Material;
    private static readonly string[] SandseaV2Kinds=["SilicaTree","ErodedColumn","BurialRib"];
    private static readonly int[,] SandseaV2IndexCounts={{18618,4194},{3156,948},{2820,534}};
    private static readonly float[] SandseaV2Distances=[105f,80f,52f];

    // Load and validate the complete exact source kit once, only for enabled worlds.
    // Any incomplete/malformed asset fails closed to ALL original visuals; no partial swap.
    private bool SandseaV2Ready()
    {
        if(!huecoSandseaPropsV2)return false;
        if(sandseaV2Attempted)return sandseaV2Meshes!=null;
        sandseaV2Attempted=true;
        try
        {
            var loaded=new Mesh[3,2];
            StandardMaterial3D? first=null;
            byte[]? atlasHash=null;
            for(int kind=0;kind<3;kind++)for(int lod=0;lod<2;lod++)
            {
                string path=$"res://models/hueco-v2/Hueco_{SandseaV2Kinds[kind]}_LOD{lod}.glb";
                if(!ResourceLoader.Exists(path,"PackedScene"))throw new InvalidOperationException("missing "+path);
                var packed=GD.Load<PackedScene>(path)??throw new InvalidOperationException("bad scene "+path);
                var sourceRoot=packed.Instantiate<Node3D>();
                try
                {
                    var parts=sourceRoot.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().ToList();
                    if(sourceRoot is MeshInstance3D rootMesh)parts.Insert(0,rootMesh);
                    if(parts.Count!=1||sourceRoot.FindChildren("*","CollisionObject3D",true,false).Count!=0)throw new InvalidOperationException("not isolated static asset "+path);
                    var part=parts[0];var mesh=part.Mesh as ArrayMesh;
                    Transform3D pose=Transform3D.Identity;
                    for(Node? n=part;n is Node3D n3;n=n.GetParent())
                    {
                        pose=n3.Transform*pose;
                        if(n==sourceRoot)break;
                    }
                    if(!pose.IsEqualApprox(Transform3D.Identity)||part.Skin!=null||mesh==null||
                       mesh.GetSurfaceCount()!=1||mesh.SurfaceGetArrayIndexLen(0)!=SandseaV2IndexCounts[kind,lod])
                        throw new InvalidOperationException("static mesh/identity/index mismatch "+path);
                    if(part.GetActiveMaterial(0) is not StandardMaterial3D mat||mat.AlbedoTexture==null||
                       mat.AlbedoTexture.GetWidth()!=1024||mat.AlbedoTexture.GetHeight()!=1024)
                        throw new InvalidOperationException("original atlas missing "+path);
                    // Exact embedded image bytes are identical in the six pinned GLBs.
                    // Validate decoded native image bytes before sharing a local material resource.
                    using var image=mat.AlbedoTexture.GetImage();
                    if(image==null||image.IsEmpty())throw new InvalidOperationException("atlas unavailable "+path);
                    byte[] hash=SHA256.HashData(image.GetData());
                    if(atlasHash!=null&&!hash.SequenceEqual(atlasHash))throw new InvalidOperationException("atlas differs "+path);
                    atlasHash??=hash;
                    first??=mat;
                    // Duplicate source mesh locally before clearing its redundant imported
                    // material reference; the exact original source/import remains untouched.
                    var local=(ArrayMesh)mesh.Duplicate();
                    local.SurfaceSetMaterial(0,null);
                    loaded[kind,lod]=local;
                }
                finally{sourceRoot.Free();}
            }
            sandseaV2Material=(StandardMaterial3D)first!.Duplicate();
            sandseaV2Meshes=loaded;
            return true;
        }
        catch(Exception e)
        {
            sandseaV2Meshes=null;sandseaV2Material=null;
            GD.PushWarning("Hueco optional V2 prop art rejected; original generic visuals retained. "+e.Message);
            return false;
        }
    }

    private void MountSandseaV2(int kind,Vector3 at,Vector3 scale,Basis rotation)
    {
        // Original caller already created the unchanged physical shape.
        // Both native render-only LODs use identical placement and shared bounds.
        // Existing district block owns the children and retires them normally.
        var mesh0=sandseaV2Meshes![kind,0];var mesh1=sandseaV2Meshes[kind,1];
        var aabb=mesh0.GetAabb().Merge(mesh1.GetAabb());
        float distance=SandseaV2Distances[kind];
        var parent=new Node3D{Name=$"SandseaV2_{SandseaV2Kinds[kind]}_{Mathf.RoundToInt(at.X*1000)}_{Mathf.RoundToInt(at.Z*1000)}",
            Transform=new(rotation*Basis.FromScale(scale),at)};
        parent.SetMeta("sandsea_v2_kind",kind);
        parent.SetMeta("sandsea_v2_lod_distance",distance);
        _solid.AddChild(parent);
        parent.AddChild(new MeshInstance3D{Name="LOD0",Mesh=mesh0,MaterialOverride=sandseaV2Material,
            CustomAabb=aabb,VisibilityRangeEnd=distance,VisibilityRangeEndMargin=0});
        parent.AddChild(new MeshInstance3D{Name="LOD1",Mesh=mesh1,MaterialOverride=sandseaV2Material,
            CustomAabb=aabb,VisibilityRangeBegin=distance,VisibilityRangeBeginMargin=0});
    }
}
