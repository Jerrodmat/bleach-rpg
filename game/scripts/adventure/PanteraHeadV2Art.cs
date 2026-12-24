using Godot;
namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    internal static bool PanteraHeadV2Enabled=OS.GetCmdlineUserArgs().Contains("pantera-head-v2");
    internal const string PanteraHeadV2Path="res://models/pantera-v2/Pantera_FelineHead_LOD0.glb";

    // Only implemented in the isolated test assembly, not shipping game.
    partial void PanteraHeadV2PathForQa(ref string path);

    bool TryPanteraHeadV2()
    {
        string path=PanteraHeadV2Path;
        PanteraHeadV2PathForQa(ref path);
        Node? instance=null;
        try
        {
            if(!ResourceLoader.Exists(path,"PackedScene"))return false;
            var packed=GD.Load<PackedScene>(path);
            if(packed==null)return false;
            instance=packed.Instantiate();
            MeshInstance3D? source=instance as MeshInstance3D;
            var others=instance.FindChildren("*","MeshInstance3D",true,false);
            if(source!=null && others.Count!=0 || source==null && others.Count!=1)return false;
            source??=others[0] as MeshInstance3D;
            if(source==null || source.Skin!=null || source.Mesh is not ArrayMesh mesh ||
               instance is CollisionObject3D || instance.FindChildren("*","CollisionObject3D",true,false).Count!=0 ||
               mesh.GetSurfaceCount()!=1 || mesh.SurfaceGetArrayIndexLen(0)!=4740 ||
               mesh.SurfaceGetMaterial(0) is not StandardMaterial3D mat ||
               mat.AlbedoTexture==null || mat.AlbedoTexture.GetWidth()!=1024 ||
               mat.AlbedoTexture.GetHeight()!=1024)return false;
            // Do not bake or silently discard importer transforms.
            for(Node? n=source;n!=null;n=n.GetParent())
                if(n is Node3D spatial && !spatial.Transform.IsEqualApprox(Transform3D.Identity))return false;
            var faces=mesh.GetFaces();
            if(faces.Length!=4740 || faces.Any(v=>!v.IsFinite() || Mathf.Abs(v.X)>.31f ||
               v.Y<-.18f || v.Y>.50f || Mathf.Abs(v.Z)>.20f))return false;
            for(int i=0;i<faces.Length;i+=3)
            {
                float a=faces[i].Y,b=faces[i+1].Y,c=faces[i+2].Y;
                if(Mathf.Min(a,Mathf.Min(b,c))<.145f && Mathf.Max(a,Mathf.Max(b,c))>-.038f)return false;
            }
            // Mesh and authored atlas are shared immutable resources; exactly
            // the previous owner and lifetime, no skin/collider/new node tree.
            panteraHead=new MeshInstance3D
            {
                Name="Canon_Pantera_FelineHead",Mesh=mesh,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
                VisibilityRangeEnd=48
            };
            actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot").AddChild(panteraHead);
            return true;
        }
        catch(Exception ex)
        {
            GD.PushWarning($"Pantera optional head unavailable; using classic: {ex.Message}");
            if(panteraHead!=null)ClearPanteraHead();
            return false;
        }
        finally { instance?.Free(); }
    }
}
