using Godot;
namespace Adventure;

public partial class ArcadeFacadeArtCheck : Node3D
{
    static void Need(bool v,string reason){if(!v)throw new Exception(reason);}
    async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    readonly record struct RayResult(bool Found,Vector3 Point);
    RayResult Ray(Vector3 a,Vector3 b)
    {
        using var q=PhysicsRayQueryParameters3D.Create(a,b,1);
        using var result=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return result.Count==0?new(false,Vector3.Zero):new(true,result["position"].AsVector3());
    }
    RayResult[] Roads()=>new[]{
        Ray(new(0,1.1f,8),new(0,1.1f,-60)),
        Ray(new(-10,1.1f,0),new(10,1.1f,0)),
        Ray(new(-9.7f,1.1f,-10),new(-9.7f,1.1f,-60)),
        Ray(new(9.7f,1.1f,-10),new(9.7f,1.1f,-60)),
        Ray(new(0,2,0),new(0,-2,0)),
        Ray(new(-9.7f,2,-31),new(-9.7f,-2,-31)),
        Ray(new(9.7f,2,-31),new(9.7f,-2,-31))};
    (Transform3D,string,bool)[] Shapes(StaticBody3D core)=>core.GetChildren().OfType<CollisionShape3D>()
        .Select(n=>(n.Transform,n.Shape switch{
            BoxShape3D box=>"Box:"+box.Size,
            ConvexPolygonShape3D convex=>"Convex:"+string.Join(";",convex.Points),
            CylinderShape3D cyl=>"Cylinder:"+cyl.Height+":"+cyl.Radius,
            SphereShape3D sphere=>"Sphere:"+sphere.Radius,
            _=>n.Shape?.GetClass().ToString()??"null"},n.Disabled)).ToArray();
    MeshInstance3D[] Art(WorldArt w)=>w.FindChildren("Karakura_ArcadeFacadeArt","MeshInstance3D",true,false)
        .OfType<MeshInstance3D>().ToArray();

    (Vector3[],Vector3[],Color[],Vector2[]) Inspect(MeshInstance3D m)
    {
        Need(m.GetParent()?.Name=="Architecture"&&m.Mesh!.GetSurfaceCount()==1&&
            m.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off&&
            m.MaterialOverride is StandardMaterial3D mat&&mat.VertexColorUseAsAlbedo&&
            mat.VertexColorIsSrgb&&m.VisibilityRangeEnd==152&&m.GetChildCount()==0,
            "single core-owned bounded facade art batch");
        using var arr=m.Mesh.SurfaceGetArrays(0);
        var v=arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var n=arr[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=arr[(int)Mesh.ArrayType.Color].AsColorArray();
        var tags=arr[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        Need(v.Length>=24000&&v.Length<=27000&&v.Length%3==0&&n.Length==v.Length&&
            c.Length==v.Length&&tags.Length==v.Length&&v.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&
            n.All(p=>p.LengthSquared()>.9f&&float.IsFinite(p.X+p.Y+p.Z))&&c.Distinct().Count()>40,
            "actual facade detail/native buffer budget");
        var identities=new HashSet<string>();
        int faces=0;
        for(int shop=0;shop<6;shop++)
        {
            var indices=Enumerable.Range(0,tags.Length).Where(i=>tags[i].X==shop).ToArray();
            Need(indices.Length>1600,"missing shop "+shop);
            identities.Add(string.Join(";",indices.Select(i=>c[i]).Distinct().OrderBy(k=>k.ToHtml()).Select(k=>k.ToHtml())));
            Vector3 center=new(shop<3?-20:20,0,-(new[]{20,36,53}[shop%3]));
            Basis basis=new(Vector3.Up,(shop<3?1:-1)*Mathf.Pi*.5f);
            foreach(int side in new[]{0,1,2})
            {
                var group=indices.Where(i=>tags[i].Y==side).ToArray();
                Need(group.Length>=500,"missing real front/side storefront face "+shop+"/"+side);
                var local=group.Select(i=>basis.Inverse()*(v[i]-center)).ToArray();
                float outward(Vector3 p)=>side==0?p.Z:side==1?-p.X:p.X;
                float low=local.Min(outward),high=local.Max(outward);
                Need(low>=7.08f&&high<=7.36f&&high-low>.21f&&
                    local.Any(p=>p.Y>6.9f)&&local.Any(p=>p.Y<.8f)&&
                    local.All(p=>Mathf.Abs(p.X)<7.42f&&Mathf.Abs(p.Z)<7.42f),
                    $"fitted facade exceeded existing eave or not actually dimensional {shop}/{side}: {low}/{high}");
                Vector3 normal=side==0?basis.Z:side==1?-basis.X:basis.X;
                Need(group.Count(i=>n[i].Dot(normal)>.7f)>group.Length*.78f,
                    "storefront paint normal points away from street");
                faces++;
            }
            GD.Print($"ARCADE native shop {shop}: {indices.Length} verts across true front/side walls, {indices.Select(i=>c[i]).Distinct().Count()} painted colors");
        }
        Need(faces==18&&identities.Count==6&&v.All(p=>Mathf.Abs(p.X)>12.4f&&p.Z< -12.4f&&p.Z> -61f),
            "six unique storefront identities encroached on road or outside original lot");
        GD.Print($"ARCADE native relief {v.Length} vertices / {v.Length/3} triangles, one lit mesh");
        return(v,n,c,tags);
    }

    public override async void _Ready()
    {
        bool prior=WorldArt.ArcadeFacadeArtEnabled;
        try{
            WorldArt.ArcadeFacadeArtEnabled=false;
            var legacy=new WorldArt();AddChild(legacy);legacy.Build(0);await Frames();
            Need(Art(legacy).Length==0,"classic facade branch altered");
            var oldShapes=Shapes(legacy.GetNode<StaticBody3D>("Architecture"));
            var oldRoads=Roads();
            Need(oldShapes.Length>100&&!oldRoads[0].Found&&!oldRoads[1].Found&&
                oldRoads[4].Found&&Mathf.Abs(oldRoads[4].Point.Y)<.06f,"actual crossing control missing");
            legacy.QueueFree();await Frames(6);

            WorldArt.ArcadeFacadeArtEnabled=true;
            var world=new WorldArt();AddChild(world);world.Build(0);await Frames();
            var owned=Art(world);Need(owned.Length==1,"extra per-lot or outer facade draw");
            var mesh=owned[0];
            var first=Inspect(mesh);
            var newShapes=Shapes(world.GetNode<StaticBody3D>("Architecture"));
            var newRoads=Roads();
            Need(oldShapes.SequenceEqual(newShapes)&&oldRoads.Zip(newRoads,(a,b)=>
                a.Found==b.Found&&(!a.Found||a.Point.DistanceTo(b.Point)<.002f)).All(x=>x),
                "core collision or real road geometry changed");
            world.Stream(new(0,0,-640),Vector3.Zero);await Frames(6);
            Need(Art(world).Length==1&&Art(world)[0]==mesh,"permanent core ownership lost or duplicated during stream-out");
            world.Stream(new(0,0,8),Vector3.Zero);await Frames(6);
            Need(Art(world).Length==1&&Art(world)[0]==mesh,"return duplicated core art");
            world.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(mesh),"core art survived world retirement");

            var again=new WorldArt();AddChild(again);again.Build(0);await Frames();
            var fresh=Inspect(Art(again).Single());
            Need(first.Item1.SequenceEqual(fresh.Item1)&&first.Item2.SequenceEqual(fresh.Item2)&&
                first.Item3.SequenceEqual(fresh.Item3)&&first.Item4.SequenceEqual(fresh.Item4),
                "same district rebuild changed native authored data");
            Need(Shapes(again.GetNode<StaticBody3D>("Architecture")).SequenceEqual(oldShapes),"deterministic collision drift");
            GD.Print($"PASS actual Karakura crossing: 6 identities / 18 dimensional faces; {oldShapes.Length} old colliders exactly preserved; 7 actual ray probes; one core batch retained, retired and rebuilt arrays identical.");
            again.QueueFree();await Frames(4);GetTree().Quit();
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{WorldArt.ArcadeFacadeArtEnabled=prior;}
    }
}
