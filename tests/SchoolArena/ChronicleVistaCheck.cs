using Godot;
using System;
using System.Linq;
using System.IO;
using System.Text.Json;

namespace Adventure;

public partial class ChronicleVistaCheck : Node3D
{
    static void Check(bool good,string detail){if(!good)throw new InvalidOperationException(detail);}
    async Task Frames(int count=4)
    {
        for(int i=0;i<count;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
    }
    readonly record struct Hit(bool Found,Vector3 At,ulong Shape);
    Hit Ray(Vector3 from,Vector3 to)
    {
        using var query=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var result=GetWorld3D().DirectSpaceState.IntersectRay(query);
        if(result.Count==0)return default;
        var body=result["collider"].AsGodotObject() as CollisionObject3D
            ??throw new InvalidOperationException("Unexpected physics body");
        int shape=result["shape"].AsInt32();
        return new(true,result["position"].AsVector3(),body.ShapeOwnerGetOwner(body.ShapeFindOwner(shape)).GetInstanceId());
    }

    // Optional diagnostic export only. These are the actual native CPU
    // mesh arrays and world transforms, not a screenshot or regenerated model.
    static float[] Vec(Vector3 v)=>[v.X,v.Y,v.Z];
    static float[] Ink(Color c)=>[c.R,c.G,c.B,c.A];
    static object CaptureMesh(MeshInstance3D node,string role)
    {
        var mesh=node.Mesh??throw new InvalidOperationException("Missing diagnostic mesh: "+node.Name);
        var transform=node.GlobalTransform;
        var material=node.MaterialOverride as BaseMaterial3D;
        var surfaces=new List<object>();
        for(int index=0;index<mesh.GetSurfaceCount();index++)
        {
            using var a=mesh.SurfaceGetArrays(index);
            var vertices=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var normals=a[(int)Mesh.ArrayType.Normal];
            var colors=a[(int)Mesh.ArrayType.Color];
            var indices=a[(int)Mesh.ArrayType.Index];
            surfaces.Add(new
            {
                vertices=vertices.Select(Vec).ToArray(),
                normals=normals.VariantType==Variant.Type.PackedVector3Array?normals.AsVector3Array().Select(Vec).ToArray():Array.Empty<float[]>(),
                colors=colors.VariantType==Variant.Type.PackedColorArray?colors.AsColorArray().Select(Ink).ToArray():Array.Empty<float[]>(),
                indices=indices.VariantType==Variant.Type.PackedInt32Array?indices.AsInt32Array():Array.Empty<int>()
            });
        }
        return new
        {
            name=node.Name.ToString(),role,
            world=new{origin=Vec(transform.Origin),basis=new[]{Vec(transform.Basis.X),Vec(transform.Basis.Y),Vec(transform.Basis.Z)}},
            material=new
            {
                kind=node.MaterialOverride?.GetClass().ToString()??"none",
                vertexColorSrgb=material?.VertexColorIsSrgb??false,
                vertexColorAlbedo=material?.VertexColorUseAsAlbedo??false,
                unshaded=material?.ShadingMode==BaseMaterial3D.ShadingModeEnum.Unshaded,
                roughness=material?.Roughness??.88f,
                tint=Ink(material?.AlbedoColor??Colors.White)
            },surfaces
        };
    }
    static void ExportVista(string output,int realm,string id,Vector3 point,StaticBody3D block,MeshInstance3D art,MeshInstance3D glow)
    {
        var meshes=new List<object>{CaptureMesh(art,"landmark"),CaptureMesh(glow,"luminous")};
        // Only directly readable native CPU context terrain, when available.
        // Existing instanced world props are deliberately NOT reconstructed
        // from the headless Dummy renderer's unsupported readback.
        foreach(var terrain in block.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString()=="Windward"))
            meshes.Add(CaptureMesh(terrain,"contextTerrain"));
        var payload=new{schema="bleach-chronicle-native-v1",realm,id,site=Vec(point),meshes,
            limitations="Native CPU arrays and world transforms; no game framebuffer, shader execution, or instanced environment readback."};
        File.WriteAllText(Path.Combine(output,id+".json"),JsonSerializer.Serialize(payload));
    }

    public override async void _Ready()
    {
        try
        {
            string? output=null;
            if(OS.GetCmdlineUserArgs().Contains("export-chronicle-vistas"))
            {
                string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/chronicle-vista-export-test"));
                string profile=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
                Check(DisplayServer.GetName()=="headless"&&profile.StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),
                    "Optional geometry export requires isolated headless chronicle-vista-export-test profile.");
                output=Path.Combine(profile,"native-vista-geometry");Directory.CreateDirectory(output);
            }
            var sites=new (int Realm,string Id,int X,int Z,float Height)[]
            {
                (0,"RelaySpire",-3,-1,40),(0,"SteelwaterGantry",3,-1,35),(0,"EchoShrine",-1,3,20),
                (1,"CrimsonBell",-3,0,38),(1,"LanternBastion",3,0,22),(1,"CloudPagoda",0,-3,41),
                (2,"Glasswood",-3,1,37),(2,"BrokenIvoryGate",3,1,33),(2,"MoonOssuary",0,3,27)
            };
            int total=0;
            for(int realm=0;realm<3;realm++)
            {
                var world=new WorldArt();AddChild(world);
                world.Build(realm);await Frames();
                Vector3[]? firstVertices=null;Color[]? firstColors=null;string firstId="";
                MeshInstance3D? firstMesh=null;
                var subset=sites.Where(s=>s.Realm==realm).ToArray();
                foreach(var site in subset)
                {
                    Vector3 point=new(site.X*128,0,site.Z*128);
                    world.Stream(point,Vector3.Zero);
                    await Frames(4);
                    var block=world.GetNode<StaticBody3D>($"Block_{site.X}_{site.Z}");
                    var art=block.GetNode<MeshInstance3D>("ChronicleVista_"+site.Id);
                    var glow=block.GetNode<MeshInstance3D>("ChronicleVistaGlow_"+site.Id);
                    Check(art.Mesh!.GetSurfaceCount()==1&&glow.Mesh!.GetSurfaceCount()==1&&
                        art.MaterialOverride is StandardMaterial3D&&glow.MaterialOverride is StandardMaterial3D lamp&&
                        lamp.ShadingMode==BaseMaterial3D.ShadingModeEnum.Unshaded&&
                        glow.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off,
                        "bounded two-batch material ownership "+site.Id);
                    using var data=art.Mesh.SurfaceGetArrays(0);
                    var v=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var n=data[(int)Mesh.ArrayType.Normal].AsVector3Array();
                    var c=data[(int)Mesh.ArrayType.Color].AsColorArray();
                    Check(v.Length>=600&&v.Length<=12500&&v.Length==n.Length&&v.Length==c.Length&&
                        v.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&n.All(p=>p.LengthSquared()>.85f)&&
                        c.Distinct().Count()>=10&&v.Max(p=>p.Y)>=site.Height,
                        $"native monumental silhouette/palette budget {site.Id}: {v.Length}, h={v.Max(p=>p.Y):F1}, colors={c.Distinct().Count()}");
                    var worldV=v.Select(p=>art.GlobalTransform*p).ToArray();
                    using var lampData=glow.Mesh.SurfaceGetArrays(0);
                    var lv=lampData[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    Check(lv.Length>=12&&lv.Length<=1000&&lv.All(p=>float.IsFinite(p.X+p.Y+p.Z)),
                        $"small luminous accent budget {site.Id}: {lv.Length} vertices");
                    // Thirty real outward window panes, each two triangles.
                    // No hidden five faces of each old tiny emissive box.
                    if(site.Id=="CloudPagoda")Check(lv.Length==5*2*3*6,
                        $"CloudPagoda lost window panes or retained hidden faces: {lv.Length}");
                    // Artist-reviewed supernatural overlays must remain in
                    // the actual native mesh, with their original two batches.
                    int expectedGlow=site.Id switch {"RelaySpire"=>942,"CrimsonBell"=>984,"EchoShrine"=>462,_=>0};
                    if(expectedGlow>0)Check(lv.Length==expectedGlow&&lv.Any(p=>p.Y>18&&Mathf.Abs(p.X)>5),
                        $"spiritual silhouette missing/density drift {site.Id}: {lv.Length}/{expectedGlow}");
                    if(site.Id=="EchoShrine")Check(v.Any(p=>p.Y>24&&Mathf.Abs(p.X)>2),
                        "exaggerated asymmetric blossom canopy missing");
                    Check(worldV.Concat(lv.Select(p=>glow.GlobalTransform*p)).All(p=>
                        p.X-point.X>8.2f&&p.Z-point.Z>8.2f&&p.X-point.X<63.7f&&p.Z-point.Z<63.7f),
                        "vista infringes central roads or neighbouring block "+site.Id);
                    var shapes=block.GetChildren().OfType<CollisionShape3D>()
                        .Where(s=>s.Name.ToString().StartsWith("Vista_"+site.Id+"_Solid_")).ToArray();
                    Check(shapes.Length>=5&&shapes.Length<=100&&shapes.All(s=>s.Shape!=null&&!s.Disabled),
                        $"actual bounded owned colliders {site.Id}: {shapes.Length}");
                    // The supernatural cloth, light and branches are decor:
                    // preserve the actual v51 ground/structural colliders exactly.
                    int originalSolids=site.Id switch {"RelaySpire"=>50,"CrimsonBell"=>21,"EchoShrine"=>16,_=>0};
                    if(originalSolids>0)Check(shapes.Length==originalSolids,
                        $"v51 original collider count changed {site.Id}: {shapes.Length}/{originalSolids}");
                    var baseShape=block.GetNode<CollisionShape3D>("Vista_"+site.Id+"_Solid_0");
                    Check(baseShape.Shape is BoxShape3D box&&box.Size.IsEqualApprox(new Vector3(31,.13f,29)),
                        "actual matching base collider "+site.Id);
                    // Real ray under the apron near its open front. Foundation
                    // exists at its true top; no invisible floor on the road.
                    var cast=Ray(art.GlobalTransform*new Vector3(0,1.1f,12.5f),
                        art.GlobalTransform*new Vector3(0,-1,12.5f));
                    Check(cast.Found&&cast.Shape==baseShape.GetInstanceId()&&Mathf.Abs(cast.At.Y-.13f)<.035f,
                        $"actual walkable apron {site.Id}: height={cast.At.Y:F3}");
                    var center=Ray(point+Vector3.Up*4,point-Vector3.Up*2);
                    Check(center.Found&&Mathf.Abs(center.At.Y)<.035f,"actual chronicle point remains level "+site.Id);
                    foreach(var axis in new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right})
                    {
                        // The whole 8m approach circle and four through axes
                        // remain open at walking height in the native world.
                        Check(!Ray(point+Vector3.Up*1.1f,point+axis*12+Vector3.Up*1.1f).Found,
                            "actual discovery approach blocked "+site.Id+" "+axis);
                    }
                    if(firstId.Length==0){firstMesh=art;firstVertices=v;firstColors=c;firstId=site.Id;}
                    if(output!=null)ExportVista(output,realm,site.Id,point,block,art,glow);
                    total++;
                    GD.Print($"CHRONICLE VISTA {site.Id} realm={realm} vertices={v.Length}, glow={lv.Length}, h={v.Max(p=>p.Y):F2}, owned solids={shapes.Length}, roads clear");
                }
                // Real streaming ownership: force unload, then revisit the
                // first site; authored geometry and palette are deterministic.
                world.Stream(new Vector3(0,0,realm==1?1024:-1024),Vector3.Zero);
                await Frames(5);
                Check(firstId.Length>0&&!GodotObject.IsInstanceValid(firstMesh),"distant vista did not unload "+firstId);
                var first=subset[0];world.Stream(new Vector3(first.X*128,0,first.Z*128),Vector3.Zero);
                await Frames(4);
                var revived=world.GetNode<StaticBody3D>($"Block_{first.X}_{first.Z}")
                    .GetNode<MeshInstance3D>("ChronicleVista_"+firstId);
                using var reborn=revived.Mesh!.SurfaceGetArrays(0);
                Check(reborn[(int)Mesh.ArrayType.Vertex].AsVector3Array().SequenceEqual(firstVertices!)&&
                    reborn[(int)Mesh.ArrayType.Color].AsColorArray().SequenceEqual(firstColors!),
                    "stream rebuild changed visual identity "+firstId);
                world.QueueFree();await Frames(6);
            }
            Check(total==9,"not all nine actual world landmark routes verified");
            if(output!=null)GD.Print("CHRONICLE NATIVE GEOMETRY EXPORT 9: "+output);
            GD.Print("CHRONICLE VISTA COMPLETE 9 native world landmarks: geometry/palette, actual walkable apron, center roads, streamed retirement and exact rebuild");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
