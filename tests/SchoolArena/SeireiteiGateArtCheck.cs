using Godot;
namespace Adventure;

public partial class SeireiteiGateArtCheck:Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new Exception(why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    readonly record struct GateCase(string Block,Vector3 Center,int Quarter,string Dye)
    {
        internal Basis Turn=>new(Vector3.Up,Quarter*Mathf.Pi*.5f);
        internal Vector3 P(float x,float y,float z)=>Center+Turn*new Vector3(x,y,z);
        internal Transform3D Pose=>new(Turn,Center);
    }
    static readonly GateCase[] gates=[
        new("Block_0_-1",new(0,0,-189),0,"355e70"),
        new("Block_-1_0",new(-189,0,0),1,"914549"),
        new("Block_0_1",new(0,0,189),2,"845b37"),
        new("Block_1_0",new(189,0,0),-1,"677246")];
    readonly record struct RayHit(bool Hit,Vector3 At,Vector3 Normal);
    RayHit Ray(Vector3 a,Vector3 b)
    {
        using var q=PhysicsRayQueryParameters3D.Create(a,b,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count==0?default:new(true,hit["position"].AsVector3(),hit["normal"].AsVector3());
    }
    RayHit[] Paths(GateCase g)
    {
        var hits=new List<RayHit>();
        foreach(float z in new[]{-14,-7,0,7,14})hits.Add(Ray(g.P(0,10,z),g.P(0,-4,z)));
        foreach(float y in new[]{1.2f,8,17,20,33})hits.Add(Ray(g.P(0,y,14),g.P(0,y,-14)));
        foreach(float x in new[]{-14.45f,14.45f,-34,34})hits.Add(Ray(g.P(x,8,14),g.P(x,8,-14)));
        foreach(float x in new[]{-14.45f,14.45f})hits.Add(Ray(g.P(x,29,14),g.P(x,29,-14)));
        return hits.ToArray();
    }
    async Task<Vector3[]> Travel(GateCase g)
    {
        var capsule=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        capsule.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(capsule);await Frames();
        var ends=new List<Vector3>();
        var travel=g.Turn*Vector3.Forward*28;
        foreach(float y in new[]{.11f,8,15})
        {
            capsule.GlobalPosition=g.P(0,y,14);capsule.ResetPhysicsInterpolation();
            using var contact=capsule.MoveAndCollide(travel);
            Need(contact==null&&capsule.GlobalPosition.DistanceTo(g.P(0,y,-14))<.006f,
                $"actual {g.Block} gate approach/flight was blocked y={y}");
            ends.Add(capsule.GlobalPosition);
        }
        capsule.GlobalPosition=g.P(0,17.2f,14);capsule.ResetPhysicsInterpolation();
        using(var blocked=capsule.MoveAndCollide(travel))
        {
            float local=(g.Turn.Transposed()*(capsule.GlobalPosition-g.Center)).Z;
            Need(blocked!=null&&local>3.5f&&local<14,$"original {g.Block} overhead lintel no longer blocks real flight");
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
    static int Instances(StaticBody3D block)=>block.GetChildren().OfType<MultiMeshInstance3D>().Sum(m=>m.Multimesh.InstanceCount);
    static ulong[] GeometryIds(StaticBody3D block)=>block.GetChildren().OfType<MeshInstance3D>().Where(m=>
        m.Name.ToString().StartsWith("SeireiteiGate",StringComparison.Ordinal)).Select(m=>m.GetInstanceId()).ToArray();
    static (Vector3[] V,Vector2[] U,Color[] C) Geometry(MeshInstance3D m,int min,int max)
    {
        Need(m.Mesh is ArrayMesh&&m.Mesh.GetSurfaceCount()==1&&m.GetChildCount()==0,"actual single art mesh surface");
        using var ar=m.Mesh!.SurfaceGetArrays(0);
        var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var n=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=ar[(int)Mesh.ArrayType.Color].AsColorArray();
        var u=ar[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        Need(v.Length%3==0&&v.Length/3>=min&&v.Length/3<=max&&n.Length==v.Length&&c.Length==v.Length&&u.Length==v.Length&&
            v.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&n.All(p=>p.LengthSquared()>.9f)&&
            c.All(p=>float.IsFinite(p.R+p.G+p.B+p.A))&&u.All(p=>p.X==0||p.X==1),
            $"actual {m.Name} geometry budget {v.Length/3} tris");
        for(int i=0;i<v.Length;i+=3)
            Need((v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,
                "actual back-face-culling orientation on sculpture");
        return(v,u,c);
    }
    static (MeshInstance3D Body,MeshInstance3D Roof) Inspect(StaticBody3D block,GateCase g,int oldInstances,int oldMeshes)
    {
        var body=block.GetNode<MeshInstance3D>("SeireiteiGateSculpt");
        var roof=block.GetNode<MeshInstance3D>("SeireiteiGateTiles");
        Need(block.GetChildren().OfType<MeshInstance3D>().Count()==oldMeshes+2&&GeometryIds(block).Length==2&&
            body.Transform.Basis.IsEqualApprox(g.Pose.Basis)&&roof.Transform.Basis.IsEqualApprox(g.Pose.Basis)&&
            body.Position.DistanceTo(g.Center)<.001f&&roof.Position.DistanceTo(g.Center)<.001f&&
            body.CastShadow==GeometryInstance3D.ShadowCastingSetting.On&&roof.CastShadow==GeometryInstance3D.ShadowCastingSetting.On,
            $"actual {g.Block} two new draws and correct cardinal transform: meshes {block.GetChildren().OfType<MeshInstance3D>().Count()}/{oldMeshes+2}; geometry {GeometryIds(block).Length}; body {body.Transform}; roof {roof.Transform}; expected {g.Pose}; shadows {body.CastShadow}/{roof.CastShadow}");
        Need(oldInstances-Instances(block)==260,$"actual {g.Block} old parts not replaced: {oldInstances}->{Instances(block)}");
        var (v,u,c)=Geometry(body,2850,3350);
        var (r,_,_)=Geometry(roof,4050,4650);
        // No geometry newly shrinks the old central ground/air opening.
        Need(v.Where(p=>Mathf.Abs(p.X)<10.16f).All(p=>p.Y>=18.364f)&&
            v.Min(p=>p.Y)<.001f&&v.Max(p=>p.Y)>=27.99f&&
            r.Max(p=>p.Y)>30.85f&&r.Max(p=>p.Y)<31.02f,
            "actual old interior clearance / tower height silhouette");
        // Real 3D roof roll and curved hip surfaces, not a texture-only
        // slope: front center roof has broad span and actual varied edge/elevations.
        var center=r.Where(p=>Mathf.Abs(p.X)<11.9f&&p.Y>25.38f&&p.Y<28.42f&&p.Z<-2.2f).ToArray();
        Need(center.Length>750&&center.Select(p=>Mathf.Round(p.Y*1000)).Distinct().Count()>38&&
            center.Any(p=>p.Y>26&&Mathf.Abs(p.X)<.2f)&&
            r.Any(p=>Mathf.Abs(p.X)>19.75f&&p.Y>28.15f),
            "actual continuous curved hip/tile rolls and tower eave tips");
        // Both real seal faces have independently dyed geometry; the
        // original outer standards remain in their own existing draw.
        var dyed=v.Where((p,i)=>u[i].X==1).ToArray();
        Need(dyed.Length==96&&dyed.Any(p=>p.Z>4.30f)&&dyed.Any(p=>p.Z<-4.30f)&&
            dyed.All(p=>Mathf.Abs(p.X)<=1.69f&&p.Y>19.89f&&p.Y<23.29f),
            "actual paired cardinal seal geometry");
        Need(body.MaterialOverride is ShaderMaterial pm&&roof.MaterialOverride is ShaderMaterial tm&&
            pm.Shader==tm.Shader&&pm.GetShaderParameter("cardinal_dye").AsColor().IsEqualApprox(new Color(g.Dye))&&
            !pm.GetShaderParameter("roof").AsBool()&&tm.GetShaderParameter("roof").AsBool(),
            "cardinal dye and real roof material distinction");
        Need(c.Any(a=>a.R>.75f&&a.G>.65f&&a.B>.55f)&&c.Any(a=>a.R>.35f&&a.G<.15f&&a.B<.10f),
            "actual white plaster/vermillion timber colors missing");
        GD.Print($"SEIREITEI {g.Block} shared sculpt {v.Length/3} + roof {r.Length/3} tris; instanced {oldInstances}->{Instances(block)}; two new draw surfaces.");
        return(body,roof);
    }
    public override async void _Ready()
    {
        bool prior=SeireiteiGateArt.Enabled;
        try
        {
            SeireiteiGateArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(1);await Frames();
            var oldShapes=new List<(Transform3D,string,bool)[]>();var oldInstances=new List<int>();var oldMeshes=new List<int>();
            var rays=new List<RayHit[]>();var walks=new List<Vector3[]>();
            foreach(var g in gates)
            {
                old.Stream(g.Center,Vector3.Zero);await Frames();
                var block=old.GetNode<StaticBody3D>(g.Block);
                oldShapes.Add(Shapes(block));oldInstances.Add(Instances(block));oldMeshes.Add(block.GetChildren().OfType<MeshInstance3D>().Count());
                var hit=Paths(g);rays.Add(hit);walks.Add(await Travel(g));
                Need(hit.Take(5).All(r=>r.Hit&&Mathf.Abs(r.At.Y)<.14f)&&
                    !hit[5].Hit&&!hit[6].Hit&&!hit[7].Hit&&hit[8].Hit&&!hit[9].Hit&&
                    hit.Skip(10).All(r=>r.Hit),$"actual original entrance/flight/towers/walls at {g.Block}");
            }
            old.QueueFree();await Frames(6);
            SeireiteiGateArt.Enabled=true;
            var world=new WorldArt();AddChild(world);world.Build(1);await Frames();
            var sculpted=new List<(MeshInstance3D Body,MeshInstance3D Roof)>();
            for(int i=0;i<gates.Length;i++)
            {
                var g=gates[i];
                world.Stream(g.Center,Vector3.Zero);await Frames();
                var block=world.GetNode<StaticBody3D>(g.Block);
                sculpted.Add(Inspect(block,g,oldInstances[i],oldMeshes[i]));
                Need(oldShapes[i].SequenceEqual(Shapes(block))&&rays[i].Zip(Paths(g)).All(p=>p.First.Hit==p.Second.Hit&&
                    (!p.First.Hit||p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f)),
                    $"exact old {g.Block} collision transforms, shapes, ordering and 16 real rays changed");
                Need(walks[i].Zip(await Travel(g)).All(p=>p.First.DistanceTo(p.Second)<.003f),
                    $"actual {g.Block} approach, flight and overhead collision changed");
            }
            Need(sculpted.Select(p=>p.Body.Mesh!.GetInstanceId()).Distinct().Count()==1&&
                sculpted.Select(p=>p.Roof.Mesh!.GetInstanceId()).Distinct().Count()==1&&
                sculpted.Select(p=>p.Body.MaterialOverride!.GetInstanceId()).Distinct().Count()==4&&
                sculpted.Select(p=>p.Roof.MaterialOverride!.GetInstanceId()).Distinct().Count()==1,
                "actual four cardinal sites must share two mesh resources with distinct cardinal-only paint");
            var bodyId=sculpted[0].Body.Mesh!.GetInstanceId();var roofId=sculpted[0].Roof.Mesh!.GetInstanceId();
            world.Stream(new(640,0,640),Vector3.Zero);await Frames(6);
            Need(sculpted.All(p=>!GodotObject.IsInstanceValid(p.Body)&&!GodotObject.IsInstanceValid(p.Roof)),
                "actual gate nodes escaped streamed retirement");
            world.Stream(new(0,0,8),Vector3.Zero);await Frames(6);
            for(int i=0;i<gates.Length;i++)
            {
                var block=world.GetNode<StaticBody3D>(gates[i].Block);
                var (body,roof)=Inspect(block,gates[i],oldInstances[i],oldMeshes[i]);
                Need(oldShapes[i].SequenceEqual(Shapes(block))&&body.Mesh!.GetInstanceId()==bodyId&&roof.Mesh!.GetInstanceId()==roofId,
                    "actual revisit restored collider and shared art cache without duplicate geometry");
            }
            world.QueueFree();await Frames(6);
            GD.Print("PASS Seireitei four sculpted ceremonial gates: exact 64 original native rays and 16 real capsule traversals, unchanged collider sets, shared real geometry/dye, streamed retirement and revisit. No GPU visual claim.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{SeireiteiGateArt.Enabled=prior;}
    }
}
