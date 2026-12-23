using Godot;
namespace Adventure;

public partial class MirrorLakeVistaCheck:Node3D
{
    static void Need(bool ok,string label){if(!ok)throw new Exception(label);}
    async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    readonly record struct Hit(bool Contact,Vector3 Point,Vector3 Normal);
    Hit Ray(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count==0?default:new(true,hit["position"].AsVector3(),hit["normal"].AsVector3());
    }
    Hit[] Rays()
    {
        var result=new List<Hit>();
        foreach(float x in new[]{-49f,-28f,0f,28f,49f})
        foreach(float z in new[]{-49f,-28f,0f,28f,49f})
            result.Add(Ray(new(x,2,z),new(x,-2,z)));
        foreach(var dir in new[]{Vector3.Left,Vector3.Right,Vector3.Forward,Vector3.Back})
        {
            result.Add(Ray(dir*51+Vector3.Up*2,dir*51+Vector3.Down*2));
            result.Add(Ray(Vector3.Up,dir*29+Vector3.Up));
        }
        return result.ToArray();
    }
    async Task<Vector3[]> Walk()
    {
        var person=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,
            MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        person.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,
            Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(person);await Frames();
        var ends=new List<Vector3>();
        for(int i=0;i<8;i++)
        {
            var aim=Vector3.Forward.Rotated(Vector3.Up,i*Mathf.Pi/4);
            person.GlobalPosition=Vector3.Up*.08f;person.ResetPhysicsInterpolation();
            using var walk=person.MoveAndCollide(aim*28f);
            Need(walk==null&&person.GlobalPosition.DistanceTo(aim*28f+Vector3.Up*.08f)<.005f,
                "real capsule hit a newly blocked rehearsal approach");
            using var floor=person.MoveAndCollide(Vector3.Down*.35f);
            Need(floor!=null&&floor.GetNormal().Y>.99f&&person.GlobalPosition.Y>=-.005f&&person.GlobalPosition.Y<.015f,
                "real capsule did not land on original floor");
            ends.Add(person.GlobalPosition);
        }
        person.QueueFree();await Frames();
        return ends.ToArray();
    }
    static (Vector3 Size,Transform3D Pose) Floor(WorldArt world)
    {
        var solids=world.GetChildren().OfType<StaticBody3D>().ToArray();
        Need(solids.Length==1,"actual lake requires one original floor body");
        var shapes=solids[0].GetChildren().OfType<CollisionShape3D>().ToArray();
        Need(shapes.Length==1&&shapes[0].Shape is BoxShape3D&&!shapes[0].Disabled&&
            world.FindChildren("*","CollisionShape3D",true,false).Count==1,
            "new hidden collision or missing original ground");
        return(((BoxShape3D)shapes[0].Shape).Size,shapes[0].Transform);
    }
    static (Color Ambient,float Energy,Color Fog,float Density,bool Enabled,bool Glow,
        Vector3 Sun,Color Color,float SunEnergy,bool Shadow,int Motes,string Sky) Light(WorldArt world)
    {
        var env=world.GetChildren().OfType<WorldEnvironment>().Single().Environment!;
        var sun=world.GetChildren().OfType<DirectionalLight3D>().Single();
        var petals=world.GetChildren().OfType<CpuParticles3D>().Single();
        return(env.AmbientLightColor,env.AmbientLightEnergy,env.FogLightColor,env.FogDensity,env.FogEnabled,env.GlowEnabled,
            sun.Rotation,sun.LightColor,sun.LightEnergy,sun.ShadowEnabled,petals.Amount,
            ((ShaderMaterial)env.Sky!.SkyMaterial!).Shader.Code);
    }
    static Vector3[] Geometry(MeshInstance3D instance,int minTris,int maxTris)
    {
        Need(instance.Mesh is ArrayMesh&&instance.Mesh.GetSurfaceCount()==1&&instance.GetChildCount()==0,"one real batched surface");
        using var d=instance.Mesh!.SurfaceGetArrays(0);
        var v=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var n=d[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=d[(int)Mesh.ArrayType.Color].AsColorArray();
        Need(v.Length%3==0&&v.Length/3>=minTris&&v.Length/3<=maxTris&&n.Length==v.Length&&c.Length==v.Length&&
            n.All(p=>p.LengthSquared()>.9f)&&v.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&
            c.All(col=>float.IsFinite(col.R+col.G+col.B+col.A)),
            $"{instance.Name}: actual finite geometry/topology budget {v.Length/3} tris");
        return v;
    }
    static void Inspect(WorldArt world)
    {
        var draws=world.GetChildren().OfType<MeshInstance3D>().ToArray();
        Need(draws.Length==13,"one plane plus four directional architecture/light/horizon draws");
        var water=world.GetNode<MeshInstance3D>("MirrorLakeWater");
        Need(water.Position==Vector3.Zero&&water.Mesh is PlaneMesh plane&&plane.Size==new Vector2(240,240)&&
            water.MaterialOverride is ShaderMaterial,"exact old water plane and position");
        var mat=(ShaderMaterial)water.MaterialOverride!;
        Need(mat.Shader.ResourcePath=="res://shaders/mirror_lake_water.gdshader"&&
            Mathf.IsEqualApprox(mat.GetShaderParameter("range_ring_meters").AsSingle(),4f)&&
            mat.Shader.Code.Contains("mod(r+half_step,range_ring_meters)-half_step")&&
            !mat.Shader.Code.Contains("sampler")&&!mat.Shader.Code.Contains("SCREEN_TEXTURE"),
            "old 4m range ring positions or unexpectedly expensive water sampling");
        ulong? archId=null,glowId=null;
        ulong? archMat=null,glowMat=null,horizonMat=null;
        var horizonIds=new HashSet<ulong>();int archTri=0,glowTri=0,horizonTri=0;
        float MinRadius(Vector3[] p)=>p.Min(x=>new Vector2(x.X,x.Z).Length());
        for(int i=0;i<4;i++)
        {
            var arch=world.GetNode<MeshInstance3D>("MirrorLakeCeremonialArchitecture_"+i);
            var glow=world.GetNode<MeshInstance3D>("MirrorLakeLanternLight_"+i);
            var horizon=world.GetNode<MeshInstance3D>("MirrorLakeInkHorizon_"+i);
            var yaw=new Basis(Vector3.Up,i*Mathf.Pi*.5f);
            Need(new[]{arch,glow,horizon}.All(m=>m.Basis.IsEqualApprox(yaw)&&m.Position==Vector3.Zero)&&
                arch.CastShadow==GeometryInstance3D.ShadowCastingSetting.On&&
                glow.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off&&horizon.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off,
                "real four cardinal placements and bounded shadow routes");
            var a=Geometry(arch,3300,5500);var g=Geometry(glow,180,180);var h=Geometry(horizon,420,520);
            archTri+=a.Length/3;glowTri+=g.Length/3;horizonTri+=h.Length/3;
            Need(MinRadius(a.Where(p=>p.Y<3).ToArray())>29.5f&&MinRadius(g)>29.5f&&MinRadius(h)>49f,
                "actual art intrudes into combat space or distant shard not safely decorative");
            if(i==0)
            {
                archId=arch.Mesh!.GetInstanceId();glowId=glow.Mesh!.GetInstanceId();
                archMat=arch.MaterialOverride!.GetInstanceId();glowMat=glow.MaterialOverride!.GetInstanceId();
                horizonMat=horizon.MaterialOverride!.GetInstanceId();
                // Roof is a real broad sweeping curved lintel, not a box.
                var center=a.Where(p=>Mathf.Abs(p.X)<.10f&&Mathf.Abs(p.Z+33)<1.4f&&p.Y>10.5f).ToArray();
                var tips=a.Where(p=>Mathf.Abs(p.X)>11.7f&&Mathf.Abs(p.Z+33)<1.4f&&p.Y>11).ToArray();
                Need(center.Length>4&&tips.Length>4&&tips.Max(p=>p.Y)-center.Max(p=>p.Y)>1.1f&&
                    a.Max(p=>p.Y)>12.7f&&a.Min(p=>p.X)<-28.8f&&a.Max(p=>p.X)>28.8f,
                    "actual huge bowed roof/lantern row silhouette");
                var ropeCenter=a.Where(p=>Mathf.Abs(p.X)<.55f&&Mathf.Abs(p.Z+32.32f)<.34f&&p.Y is >6.8f and <8.8f).ToArray();
                var ropeEnd=a.Where(p=>Mathf.Abs(p.X)>5.8f&&Mathf.Abs(p.X)<6.5f&&
                    Mathf.Abs(p.Z+32.32f)<.34f&&p.Y is >7.7f and <8.8f).ToArray();
                Need(ropeCenter.Length>10&&ropeEnd.Length>10&&ropeEnd.Max(p=>p.Y)-ropeCenter.Min(p=>p.Y)>.8f&&
                    g.Any(p=>p.Y>9f)&&g.Any(p=>p.Y>6f&&p.Y<8f),
                    "actual hanging depth cord/crest/paper accents lost");
            }
            Need(arch.Mesh!.GetInstanceId()==archId&&glow.Mesh!.GetInstanceId()==glowId&&
                arch.MaterialOverride!.GetInstanceId()==archMat&&glow.MaterialOverride!.GetInstanceId()==glowMat&&
                horizon.MaterialOverride!.GetInstanceId()==horizonMat&&horizonIds.Add(horizon.Mesh!.GetInstanceId())&&
                h.Max(p=>p.Y)>15f&&h.Min(p=>p.Y)<0f,
                "real shared architecture/light assets and independent layered horizon silhouettes");
        }
        Need(archTri<=22000&&glowTri==720&&horizonTri<=2080,
            $"actual global triangle budget {archTri}/{glowTri}/{horizonTri}");
        GD.Print($"MIRROR LAKE real 177->13 visible-geometry instances (before culling), shared 4-way arch/light, "+
            $"actual authored triangles arch={archTri} accents={glowTri} horizon={horizonTri}, outside 29m play circle");
    }
    public override async void _Ready()
    {
        bool prior=MirrorLakeVistaArt.Enabled;
        try
        {
            MirrorLakeVistaArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.BuildLake();await Frames();
            Need(old.GetChildren().OfType<MeshInstance3D>().Count()==177,"exact original fallback draw scene");
            var floor=Floor(old);var light=Light(old);var rays=Rays();var walk=await Walk();
            Need(floor.Size==new Vector3(100,1,100)&&rays.Take(25).All(r=>r.Contact)&&
                rays.Skip(25).All(r=>!r.Contact),"actual original floor/ray controls");
            old.QueueFree();await Frames(6);
            MirrorLakeVistaArt.Enabled=true;
            var world=new WorldArt();AddChild(world);world.BuildLake();await Frames();
            Inspect(world);
            Need(Floor(world)==floor&&Light(world)==light&&Rays().SequenceEqual(rays), "exact old floor/light/sky and 33 ray parity");
            var newWalk=await Walk();
            Need(newWalk.Zip(walk).All(pair=>pair.First.DistanceTo(pair.Second)<.002f),
                "actual eight radial capsule walk and landing endpoints differ");
            var current=world.GetChildren().OfType<MeshInstance3D>().ToArray();
            world.QueueFree();await Frames(6);
            Need(current.All(n=>!GodotObject.IsInstanceValid(n)),"rehearsal vista art escaped its scene");
            GD.Print("PASS original Mirror Lake architecture visual replacement, actual meshes/materials/rings, same collider/sky/light, 33 real rays and eight native capsule travel/land routes, scene cleanup. GPU appearance not asserted.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{MirrorLakeVistaArt.Enabled=prior;}
    }
}
