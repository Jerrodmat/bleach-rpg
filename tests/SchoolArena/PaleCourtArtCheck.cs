using Godot;
namespace Adventure;

public partial class PaleCourtArtCheck:Node3D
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
        foreach(float x in new[]{0,-8f,8f})
        foreach(float z in new[]{-140f,-170f,-181f})hits.Add(Ray(new(x,3,z),new(x,-3,z)));
        foreach(float x in new[]{0,-8f,8f})
        foreach(float y in new[]{1.2f,16f})hits.Add(Ray(new(x,y,-136),new(x,y,-182)));
        for(int s=-1;s<=1;s+=2)
        {
            hits.Add(Ray(new(0,8,-162.6f),new(23*s,8,-162.6f))); // shaft
            hits.Add(Ray(new(0,8,-158),new(23*s,8,-158))); // wall bay
            hits.Add(Ray(new(0,5,-170),new(14*s,5,-170))); // broken spire
            hits.Add(Ray(new(0,27.2f,-158),new(23*s,27.2f,-158))); // retained upper beam
        }
        hits.Add(Ray(new(0,33,-170),new(0,20,-170)));
        hits.Add(Ray(new(0,20,-170),new(0,33,-170)));
        return hits.ToArray();
    }
    async Task<Vector3[]> Travel()
    {
        var capsule=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        capsule.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(capsule);await Frames();
        var ends=new List<Vector3>();
        foreach(float x in new[]{0,-8f,8f})
        foreach(float y in new[]{.11f,16f})
        {
            capsule.GlobalPosition=new(x,y,-136);capsule.ResetPhysicsInterpolation();
            using var contact=capsule.MoveAndCollide(Vector3.Forward*46);
            Need(contact==null&&capsule.GlobalPosition.DistanceTo(new(x,y,-182))<.006f,
                $"real Pale Court grade/flight lane blocked x={x}, y={y}");
            ends.Add(capsule.GlobalPosition);
        }
        capsule.GlobalPosition=new(0,8,-162.6f);capsule.ResetPhysicsInterpolation();
        using(var blocked=capsule.MoveAndCollide(Vector3.Right*23))
        {
            Need(blocked!=null&&capsule.GlobalPosition.X>13.8f&&capsule.GlobalPosition.X<14.5f,
                "original column collider no longer blocks side flight");
            ends.Add(capsule.GlobalPosition);
        }
        capsule.GlobalPosition=new(0,20,-170);capsule.ResetPhysicsInterpolation();
        using(var blocked=capsule.MoveAndCollide(Vector3.Up*13))
        {
            Need(blocked!=null&&capsule.GlobalPosition.Y>25.8f&&capsule.GlobalPosition.Y<26.3f,
                "original roof collider no longer blocks upward flight");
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
    static string MaterialCode(MeshInstance3D mesh)=>
        (mesh.MaterialOverride as ShaderMaterial)?.Shader.Code??"";
    static (Transform3D,Vector2,string,Transform3D,float,float,int,string,Transform3D,Color,float,float,int) CourtOwners(StaticBody3D block)
    {
        var canopy=block.GetChildren().OfType<MeshInstance3D>().Single(n=>n.Mesh is PlaneMesh&&n.Position.IsEqualApprox(new Vector3(0,27.86f,-162)));
        var pool=block.GetChildren().OfType<MeshInstance3D>().Single(n=>n.Mesh is CylinderMesh&&n.Position.IsEqualApprox(new Vector3(0,.03f,-170)));
        var light=block.GetChildren().OfType<OmniLight3D>().Single(n=>n.Position.IsEqualApprox(new Vector3(0,7.5f,-170)));
        var pm=(CylinderMesh)pool.Mesh!;
        return(canopy.Transform,((PlaneMesh)canopy.Mesh!).Size,MaterialCode(canopy),pool.Transform,pm.TopRadius,pm.Height,
            pm.RadialSegments,MaterialCode(pool),light.Transform,light.LightColor,light.LightEnergy,light.OmniRange,
            block.GetChildren().OfType<OmniLight3D>().Count());
    }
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
        for(int i=0;i<v.Length;i+=3)
            Need((v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,
                "actual relief or crystal face culled/backwards");
        return v;
    }
    static (MeshInstance3D Stone,MeshInstance3D Glow) Inspect(StaticBody3D block,int oldInstances,int oldMeshes)
    {
        var stone=block.GetNode<MeshInstance3D>("PaleCourtReliefStone");
        var glow=block.GetNode<MeshInstance3D>("PaleCourtReliquarySeams");
        Need(block.GetChildren().OfType<MeshInstance3D>().Count()==oldMeshes+2&&
            block.FindChildren("PaleCourt*","CollisionShape3D",true,false).Count==0&&
            stone.CastShadow==GeometryInstance3D.ShadowCastingSetting.On&&
            glow.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off,
            "two bounded surfaces, real shadow ownership only");
        Need(oldInstances-Instances(block)==66,$"actual old visual parts not replaced {oldInstances}->{Instances(block)}");
        var v=Geometry(stone,4500,5200);var g=Geometry(glow,110,165);
        Need(stone.MaterialOverride is ShaderMaterial sh&&sh.Shader.Code.Contains("float runoff=")||
                !WorldArt.HuecoBoneArt&&stone.MaterialOverride is StandardMaterial3D,
            "existing plaster/bone palette branch retained");
        Need(glow.MaterialOverride is StandardMaterial3D {ShadingMode:BaseMaterial3D.ShadingModeEnum.Unshaded},
            "quiet seam material bounded and shadowless");
        // Verify actual dimensional relief and old opening envelope.
        Need(v.Where(p=>p.Y<7).All(p=>Mathf.Abs(p.X)>=10.48f)&&
            v.Where(p=>Mathf.Abs(p.X)<7.5f).All(p=>p.Y>=7.299f&&p.Y<=13.501f),
            "new solid-looking geometry intrudes on grade approach");
        for(int s=-1;s<=1;s+=2)
        for(int i=0;i<5;i++)
        {
            float z=-144-9.3f*i;
            var pillar=v.Where(p=>Mathf.Abs(p.Z-z)<1.86f&&Mathf.Abs(p.X-16*s)<2.26f).ToArray();
            Need(pillar.Length>900&&pillar.Min(p=>p.Y)<.001f&&pillar.Max(p=>p.Y)>25.99f&&
                pillar.Any(p=>Mathf.Abs(p.X-14.406f*s)<.002f&&p.Y>3.5f&&p.Y<20.1f)&&
                pillar.Any(p=>Mathf.Abs(p.X-14.485f*s)<.002f&&p.Y>3.5f&&p.Y<20.1f),
                "actual tall beveled column and physically stepped lancet recess absent");
            var seam=g.Where(p=>Mathf.Abs(p.Z-z)<.15f&&Mathf.Abs(p.X-14.393f*s)<.002f).ToArray();
            Need(seam.Length==24&&Mathf.Abs(seam.Min(p=>p.Y)-5.55f)<.002f&&Mathf.Abs(seam.Max(p=>p.Y)-17.45f)<.002f,
                "actual narrow original-height luminous seam missing");
        }
        var relic=v.Where(p=>Mathf.Abs(p.X)<2&&Mathf.Abs(p.Z+170)<2).ToArray();
        var seams=g.Where(p=>Mathf.Abs(p.X)<2&&Mathf.Abs(p.Z+170)<2).ToArray();
        float Radius(Vector3 p)=>new Vector2(p.X,p.Z+170).Length();
        Need(relic.Length>=235&&relic.Length<=250&&Mathf.Abs(relic.Min(p=>p.Y)-7.3f)<.002f&&
            Mathf.Abs(relic.Max(p=>p.Y)-13.5f)<.002f&&Mathf.Abs(relic.Max(Radius)-1.54f)<.003f&&
            relic.Select(p=>Mathf.Round(p.Y*1000)).Distinct().Count()==7&&seams.Length==96&&
            seams.Min(p=>p.Y)>8.34f&&seams.Max(p=>p.Y)<12.39f,
            "actual closed eight-sided suspended reliquary and attached luminous facet tracks");
        var pair=Enumerable.Range(0,relic.Length/3).SelectMany(i=>new[]{
            (relic[i*3],relic[i*3+1]),(relic[i*3+1],relic[i*3+2]),(relic[i*3+2],relic[i*3])});
        string V(Vector3 p)=>$"{(int)Mathf.Round(p.X*10000)}:{(int)Mathf.Round(p.Y*10000)}:{(int)Mathf.Round(p.Z*10000)}";
        string Edge(Vector3 a,Vector3 b)
        {string aa=V(a),bb=V(b);return string.CompareOrdinal(aa,bb)<0?aa+"|"+bb:bb+"|"+aa;}
        Need(pair.GroupBy(e=>Edge(e.Item1,e.Item2)).All(e=>e.Count()==2),"actual reliquary stone has an open crack/non-manifold edge");
        Need(block.GetNodeOrNull("Leviathan") is MeshInstance3D&&(block.GetNodeOrNull("NochesEntranceSculptedStone") is MeshInstance3D)==NochesEntranceArt.Enabled,
            "unchanged external entrance and rib passage ownership");
        GD.Print($"PALE COURT actual {v.Length/3} stone + {g.Length/3} quiet seam tris; old parts {oldInstances}->{Instances(block)}, only two new surfaces.");
        return(stone,glow);
    }
    public override async void _Ready()
    {
        bool prior=PaleCourtArt.Enabled;
        try
        {
            PaleCourtArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(2);old.Stream(new(0,0,-150),Vector3.Zero);await Frames();
            var block=old.GetNode<StaticBody3D>("Block_0_-1");
            var west=old.GetNode<StaticBody3D>("Block_-1_-1");var east=old.GetNode<StaticBody3D>("Block_1_-1");
            var before=Shapes(block);var westShapes=Shapes(west);var eastShapes=Shapes(east);
            int parts=Instances(block),oldMeshes=block.GetChildren().OfType<MeshInstance3D>().Count();
            var owners=CourtOwners(block);
            var rays=Paths();var walks=await Travel();
            Need(rays.Length==25&&rays.Take(9).All(r=>r.Hit&&Mathf.Abs(r.At.Y)<.14f)&&
                rays.Skip(9).Take(6).All(r=>!r.Hit)&&rays.Skip(15).All(r=>r.Hit),
                "actual original quest floor/three ground/air lanes, column, wall, spire, beam and roof rays");
            var points=RealmVisits.For(2).Select(v=>v.Point).ToArray();
            Need(points.SequenceEqual(new[]{new Vector3(-38,0,-41),new Vector3(38,0,-94),new Vector3(0,0,-170)})&&
                RealmVisits.For(2)[2].Prompt=="Finish the rain song","existing real ritual coordinates/prompt");
            old.QueueFree();await Frames(6);

            PaleCourtArt.Enabled=true;
            var world=new WorldArt();AddChild(world);world.Build(2);world.Stream(new(0,0,-150),Vector3.Zero);await Frames();
            block=world.GetNode<StaticBody3D>("Block_0_-1");
            var art=Inspect(block,parts,oldMeshes);
            Need(before.SequenceEqual(Shapes(block))&&westShapes.SequenceEqual(Shapes(world.GetNode<StaticBody3D>("Block_-1_-1")))&&
                eastShapes.SequenceEqual(Shapes(world.GetNode<StaticBody3D>("Block_1_-1")))&&owners.Equals(CourtOwners(block)),
                "actual original central/wing collider shapes/order or canopy/pool/light changed");
            Need(rays.Zip(Paths()).All(p=>p.First.Hit==p.Second.Hit&&(!p.First.Hit||
                p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f)),
                "actual 25 original contact rays changed");
            Need(walks.Zip(await Travel()).All(p=>p.First.DistanceTo(p.Second)<.003f)&&
                points.SequenceEqual(RealmVisits.For(2).Select(v=>v.Point)),
                "actual 8 capsule grade/flight/roof/wall paths or ritual coordinate changed");
            ulong stoneId=art.Stone.Mesh!.GetInstanceId(),glowId=art.Glow.Mesh!.GetInstanceId();
            world.Stream(new(640,0,512),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(art.Stone)&&!GodotObject.IsInstanceValid(art.Glow),"art escaped streamed retirement");
            world.Stream(new(0,0,-150),Vector3.Zero);await Frames(6);
            block=world.GetNode<StaticBody3D>("Block_0_-1");
            var restored=Inspect(block,parts,oldMeshes);
            Need(stoneId==restored.Stone.Mesh!.GetInstanceId()&&glowId==restored.Glow.Mesh!.GetInstanceId()&&
                before.SequenceEqual(Shapes(block))&&owners.Equals(CourtOwners(block)),
                "actual cached mesh identity/collision/ritual owners changed on revisit");
            world.QueueFree();await Frames(6);
            GD.Print("PASS Pale Court original sculpted relief and closed reliquary; 25 actual physics rays, 8 capsule paths, unchanged collision, ritual, sky, pool, light and two mesh resources on revisit. No GPU appearance asserted.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{PaleCourtArt.Enabled=prior;}
    }
}
