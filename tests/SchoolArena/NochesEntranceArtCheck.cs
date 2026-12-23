using Godot;
namespace Adventure;

public partial class NochesEntranceArtCheck:Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new Exception(why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    readonly record struct RayHit(bool Hit,Vector3 At,Vector3 Normal);
    RayHit Ray(Vector3 a,Vector3 b)
    {
        using var q=PhysicsRayQueryParameters3D.Create(a,b,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count==0?default:new(true,hit["position"].AsVector3(),hit["normal"].AsVector3());
    }
    RayHit[] Paths()
    {
        var hits=new List<RayHit>();
        foreach(float z in new[]{-35,-84,-95,-101,-112,-118,-128,-145,-170})
            hits.Add(Ray(new(0,10,z),new(0,-4,z)));
        // Ground approach and three flying heights; exact original lintel,
        // jamb, and tower-cylinder blocks are distinct real ray controls.
        foreach(float y in new[]{1.2f,8,16,20,38})
            hits.Add(Ray(new(0,y,-95),new(0,y,-126)));
        foreach(float x in new[]{-10.96f,10.96f,-24,24,-56,56})
            hits.Add(Ray(new(x,8,-95),new(x,8,-126)));
        foreach(float x in new[]{-24,24})
            hits.Add(Ray(new(x,46,-95),new(x,46,-126)));
        return hits.ToArray();
    }
    async Task<Vector3[]> Travel()
    {
        var capsule=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,
            MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        capsule.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(capsule);await Frames();
        var ends=new List<Vector3>();
        foreach(float y in new[]{.11f,8,15})
        {
            capsule.GlobalPosition=new(0,y,-95);capsule.ResetPhysicsInterpolation();
            using var contact=capsule.MoveAndCollide(Vector3.Forward*31f);
            Need(contact==null&&capsule.GlobalPosition.DistanceTo(new(0,y,-126))<.006f,
                $"real gate approach/flight was blocked at y={y}");
            ends.Add(capsule.GlobalPosition);
        }
        capsule.GlobalPosition=new(0,19,-95);capsule.ResetPhysicsInterpolation();
        using(var blocked=capsule.MoveAndCollide(Vector3.Forward*31f))
        {
            Need(blocked!=null&&capsule.GlobalPosition.Z>-112&&capsule.GlobalPosition.Z<-100,
                "original lintel collision no longer blocks actual high traversal");
            ends.Add(capsule.GlobalPosition);
        }
        capsule.QueueFree();await Frames();return ends.ToArray();
    }
    static string Shape(Shape3D? shape)=>shape switch
    {
        BoxShape3D box=>"box:"+box.Size,
        CylinderShape3D cy=>"cylinder:"+cy.Height+":"+cy.Radius,
        SphereShape3D s=>"sphere:"+s.Radius,
        CapsuleShape3D cap=>"capsule:"+cap.Height+":"+cap.Radius,
        ConcavePolygonShape3D m=>"tri:"+string.Join(";",m.GetFaces()),
        ConvexPolygonShape3D cv=>"convex:"+string.Join(";",cv.Points),
        _=>shape?.GetClass().ToString()??"null"
    };
    static (Transform3D,string,bool)[] Shapes(StaticBody3D block)=>block.GetChildren()
        .OfType<CollisionShape3D>().Select(c=>(c.Transform,Shape(c.Shape),c.Disabled)).ToArray();
    static int Instances(StaticBody3D block)=>block.GetChildren().OfType<MultiMeshInstance3D>()
        .Sum(m=>m.Multimesh.InstanceCount);
    static Vector3[] Geometry(MeshInstance3D m,int min,int max)
    {
        Need(m.Mesh is ArrayMesh&&m.Mesh.GetSurfaceCount()==1&&m.GetChildCount()==0,"actual single art mesh surface");
        using var ar=m.Mesh!.SurfaceGetArrays(0);
        var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var n=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=ar[(int)Mesh.ArrayType.Color].AsColorArray();
        Need(v.Length%3==0&&v.Length/3>=min&&v.Length/3<=max&&n.Length==v.Length&&c.Length==v.Length&&
            v.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&n.All(p=>p.LengthSquared()>.9f)&&
            c.All(p=>float.IsFinite(p.R+p.G+p.B+p.A)),
            $"actual {m.Name} art counts/budget {v.Length/3} tris");
        // Renderer back-face culls these surfaces. Every actual triangle's
        // clockwise front must face its supplied outward normal.
        for(int i=0;i<v.Length;i+=3)
        {
            var cross=(v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized();
            Need(cross.Dot(n[i])<-.98f,"culled/mirrored face normal on actual entrance mesh");
        }
        return v;
    }
    static void Inspect(StaticBody3D central,StaticBody3D east,StaticBody3D west,int oldInstances,int oldMeshes)
    {
        var stone=central.GetNode<MeshInstance3D>("NochesEntranceSculptedStone");
        var glow=central.GetNode<MeshInstance3D>("NochesEntranceQuietSeams");
        Need(central.GetChildren().OfType<MeshInstance3D>().Count()==oldMeshes+2&&
            east.GetNodeOrNull("NochesEntranceSculptedStone")==null&&west.GetNodeOrNull("NochesEntranceSculptedStone")==null&&
            central.FindChildren("NochesEntrance*","CollisionShape3D",true,false).Count==0&&
            stone.CastShadow==GeometryInstance3D.ShadowCastingSetting.On&&
            glow.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off,
            "two bounded meshes only in central streamed entrance, existing shadow routes");
        int remaining=Instances(central);
        // Exact old gate 59 parts + four 33-part towers (8 drums,
        // 20 ribs, 4 stone trim/slit parts and one glow each).
        Need(oldInstances-remaining==191,
            $"actual old/candidate instanced part count {oldInstances}->{remaining}");
        var v=Geometry(stone,5200,8500);var g=Geometry(glow,850,1200);
        Need(stone.MaterialOverride is ShaderMaterial sh&&sh.Shader.Code.Contains("float runoff=")||
                !WorldArt.HuecoBoneArt&&stone.MaterialOverride is StandardMaterial3D,
            "existing bone plaster material/palette branch preserved");
        Need(glow.MaterialOverride is StandardMaterial3D {ShadingMode:BaseMaterial3D.ShadingModeEnum.Unshaded},
            "quiet seam material not bounded shadowless");
        // Actual front vault shape: broad center clearance, continuous
        // arch surface (32 authored steps vs old box stair silhouette).
        var front=v.Where(p=>Mathf.Abs(p.Z+109.5f)<.001f&&Mathf.Abs(p.X)<=10.001f&&p.Y>=12.25f&&p.Y<=21.45f).ToArray();
        var bottom=front.GroupBy(p=>Mathf.Round(p.X*1000)/1000)
            .Select(q=>(X:q.Key,Y:q.Min(p=>p.Y))).OrderBy(p=>p.X).ToArray();
        Need(bottom.Length>=33&&bottom.Min(p=>p.Y)<12.32f&&bottom.Max(p=>p.Y)>18.77f,
            "actual continuous vaulted physical silhouette lost");
        foreach(var p in bottom.Where(p=>Mathf.Abs(p.X)<=9.99f))
        {
            float y=22-3.2f-6.5f*(1-Mathf.Sqrt(Mathf.Max(0,1-p.X*p.X/100)));
            Need(Mathf.Abs(p.Y-y)<.03f,"stepped/broken vault boundary returned");
        }
        for(int s=-1;s<=1;s+=2)
        foreach(var t in new[]{(X:24f*s,Z:-111f,R:8.3f,H:43f),(X:56f*s,Z:-109f,R:6.9f,H:32f)})
        {
            float Rad(Vector3 a)=>new Vector2(a.X-t.X,a.Z-t.Z).Length();
            var tower=v.Where(p=>Rad(p)<t.R*1.12f).ToArray();
            Need(tower.Length>2000&&tower.Max(p=>p.Y)>1.22f*t.H&&tower.Max(p=>p.Y)<1.24f*t.H&&
                tower.Any(p=>p.Y>1.10f*t.H&&Rad(p)>t.R*.64f)&&
                tower.Any(p=>p.Y<t.H*.79f&&p.Y>t.H*.38f&&Rad(p)>t.R*1.005f),
                "actual original-height tapered crown/fang and deep radial lancet absent");
            Need(g.Any(p=>Mathf.Abs(p.X-t.X)<.17f&&p.Z>t.Z+t.R&&p.Y>t.H*.4f),
                "actual approach-facing slit seam absent");
        }
        Need(central.GetChildren().OfType<MeshInstance3D>().Any(n=>n.Name=="Leviathan")&&
            central.GetChildren().OfType<MeshInstance3D>().Any(n=>n.Position.IsEqualApprox(new Vector3(0,27.86f,-162))&&
                n.MaterialOverride is ShaderMaterial sky&&sky.Shader.Code.Contains("float beam=")),
            "actual Leviathan and inner PaleCourt false sky unchanged");
        GD.Print($"LAS NOCHES real central architecture {v.Length/3} stone tris, {g.Length/3} seam tris, "+
            $"native old instances {oldInstances}->{remaining}, two bounded extra mesh surfaces.");
    }
    public override async void _Ready()
    {
        bool prior=NochesEntranceArt.Enabled;
        try
        {
            NochesEntranceArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(2);old.Stream(new(0,0,-90),Vector3.Zero);await Frames();
            var oldBlock=old.GetNode<StaticBody3D>("Block_0_-1");
            var oldEast=old.GetNode<StaticBody3D>("Block_1_-1");var oldWest=old.GetNode<StaticBody3D>("Block_-1_-1");
            var priorShapes=Shapes(oldBlock);var east=Shapes(oldEast);var west=Shapes(oldWest);
            int instances=Instances(oldBlock),meshes=oldBlock.GetChildren().OfType<MeshInstance3D>().Count();
            int eastInstances=Instances(oldEast),westInstances=Instances(oldWest);
            var rays=Paths();var walks=await Travel();
            Need(priorShapes.Length>60&&rays.Take(9).All(r=>r.Hit&&Mathf.Abs(r.At.Y)<.14f)&&
                !rays[9].Hit&&!rays[10].Hit&&!rays[11].Hit&&rays[12].Hit&&!rays[13].Hit&&
                rays.Skip(14).Take(6).All(r=>r.Hit),"real prior ground/flight/lintel/jamb/tower ray controls");
            old.QueueFree();await Frames(6);

            NochesEntranceArt.Enabled=true;
            var world=new WorldArt();AddChild(world);world.Build(2);world.Stream(new(0,0,-90),Vector3.Zero);await Frames();
            var block=world.GetNode<StaticBody3D>("Block_0_-1");
            var eb=world.GetNode<StaticBody3D>("Block_1_-1");var wb=world.GetNode<StaticBody3D>("Block_-1_-1");
            Inspect(block,eb,wb,instances,meshes);
            Need(priorShapes.SequenceEqual(Shapes(block))&&east.SequenceEqual(Shapes(eb))&&west.SequenceEqual(Shapes(wb))&&
                Instances(eb)==eastInstances&&Instances(wb)==westInstances&&
                rays.Zip(Paths()).All(p=>p.First.Hit==p.Second.Hit&&
                    (!p.First.Hit||p.First.At.DistanceTo(p.Second.At)<.002f&&p.First.Normal.DistanceTo(p.Second.Normal)<.002f)),
                "actual exact old central/wing colliders, wing parts or original 22 physics rays changed");
            Need(walks.Zip(await Travel()).All(p=>p.First.DistanceTo(p.Second)<.003f),
                "actual capsule ground/air travel and original lintel collision changed");
            var stone=block.GetNode<MeshInstance3D>("NochesEntranceSculptedStone");
            var glow=block.GetNode<MeshInstance3D>("NochesEntranceQuietSeams");
            world.Stream(new(640,0,512),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(stone)&&!GodotObject.IsInstanceValid(glow),
                "new art escaped streamed district retirement");
            world.Stream(new(0,0,-90),Vector3.Zero);await Frames(6);
            var revived=world.GetNode<StaticBody3D>("Block_0_-1");
            Inspect(revived,world.GetNode<StaticBody3D>("Block_1_-1"),world.GetNode<StaticBody3D>("Block_-1_-1"),instances,meshes);
            Need(priorShapes.SequenceEqual(Shapes(revived)),"restored original collision on district revisit");
            world.QueueFree();await Frames(6);
            GD.Print("PASS Las Noches sculpted entrance native geometry/material/budget, exact old central and wing collisions, 22 actual rays and 4 capsule paths, streamed retirement/revisit. No GPU appearance asserted.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{NochesEntranceArt.Enabled=prior;}
    }
}
