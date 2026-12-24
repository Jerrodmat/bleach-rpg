using Godot;
namespace Adventure;

internal static partial class HollowInkCarapace
{
    internal static bool MenosV4Enabled=OS.GetCmdlineUserArgs().Contains("menos-v4-art");
    internal const string MenosV4RobePath="res://models/menos-v4/Menos_SableMantle_LOD0.glb";
    internal const string MenosV4CowlPath="res://models/menos-v4/Menos_Cowl_LOD0.glb";
    // No implementation outside the disposable native QA fixture.
    static partial void MenosV4PathsForQa(ref string robe,ref string cowl);

    static (ArrayMesh Mesh,StandardMaterial3D Material)? LoadMenosV4(string path,bool hood)
    {
        if(!ResourceLoader.Exists(path,"PackedScene"))return null;
        var packed=GD.Load<PackedScene>(path);
        if(packed==null)return null;
        var scene=packed.Instantiate();
        try
        {
            MeshInstance3D? source=scene as MeshInstance3D;
            var children=scene.FindChildren("*","MeshInstance3D",true,false);
            if(source!=null&&children.Count!=0||source==null&&children.Count!=1)return null;
            source??=children[0] as MeshInstance3D;
            if(source==null || source.Skin!=null || scene is CollisionObject3D ||
               scene.FindChildren("*","CollisionObject3D",true,false).Count!=0 ||
               source.Mesh is not ArrayMesh mesh || mesh.GetSurfaceCount()!=1 ||
               mesh.SurfaceGetArrayIndexLen(0)!=(hood?1596:7416) ||
               mesh.SurfaceGetMaterial(0) is not StandardMaterial3D mat ||
               !mat.VertexColorUseAsAlbedo)return null;
            for(Node? n=source;n!=null;n=n.GetParent())
                if(n is Node3D spatial&&!spatial.Transform.IsEqualApprox(Transform3D.Identity))return null;
            using var arrays=mesh.SurfaceGetArrays(0);
            var v=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var normals=arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
            var uv=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var colors=arrays[(int)Mesh.ArrayType.Color].AsColorArray();
            var indices=arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
            if(v.Length==0||normals.Length!=v.Length||uv.Length!=v.Length||colors.Length!=v.Length||
               indices.Length!=(hood?1596:7416)||indices.Any(i=>i<0||i>=v.Length))return null;
            for(int i=0;i<v.Length;i++)
            {
                var p=v[i];var n=normals[i];var t=uv[i];var c=colors[i];
                if(!p.IsFinite()||!n.IsFinite()||Mathf.Abs(n.Length()-1)>.03f||
                   !t.IsFinite()||t.X<0||t.X>1||t.Y<0||t.Y>1||
                   !float.IsFinite(c.R+c.G+c.B+c.A))return null;
                if(hood)
                {
                    if(Mathf.Abs(p.X)>.28f||p.Y<-.191f||p.Y>.336f||p.Z<=-.14f||p.Z>.306f)return null;
                }
                else if(Mathf.Abs(p.X)>.491f||p.Y<-.711f||p.Y>.827f||p.Z<-.362f||p.Z>.35f)return null;
            }
            return (mesh,mat);
        }
        finally {scene.Free();}
    }

    static bool TryFitMenosV4(Node3D torso,Node3D mask,Actor actor)
    {
        string robePath=MenosV4RobePath,cowlPath=MenosV4CowlPath;
        MenosV4PathsForQa(ref robePath,ref cowlPath);
        MeshInstance3D? robe=null,hood=null;
        try
        {
            // Atomic: do not touch wardrobe visibility unless BOTH resources
            // and exact original meshes have validated.
            var r=LoadMenosV4(robePath,false);var c=LoadMenosV4(cowlPath,true);
            if(r is not {} r0 || c is not {} c0)return false;
            robe=new MeshInstance3D{Name="MenosCeremonialMantle",Mesh=r0.Mesh,MaterialOverride=r0.Material};
            hood=new MeshInstance3D{Name="MenosSableCowl",Mesh=c0.Mesh,MaterialOverride=c0.Material};
            if(!actor.TryConcealMenosV4()){robe.Free();hood.Free();return false;}
            torso.AddChild(robe);mask.AddChild(hood);
            return true;
        }
        catch(Exception ex)
        {
            actor.RestoreMenosV4Concealment();
            foreach(var part in new[]{robe,hood})
                if(GodotObject.IsInstanceValid(part))
                {
                    part!.GetParent()?.RemoveChild(part);
                    part.Free();
                }
            GD.PushWarning($"Menos V4 cosmetic unavailable; classic retained: {ex.Message}");
            return false;
        }
    }
}
