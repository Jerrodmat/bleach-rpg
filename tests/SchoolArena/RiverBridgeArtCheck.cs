using Godot;
namespace Adventure;

public partial class RiverBridgeArtCheck:Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new Exception(why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    async Task DrainAudio(Node owner)
    {
        foreach(var p in owner.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>())
        {p.Stop();p.Stream=null;}
        foreach(var p in owner.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>())
        {p.Stop();p.Stream=null;}
        ulong began=Time.GetTicksMsec();int n=0;
        do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
        while(n<4||Time.GetTicksMsec()-began<250);
    }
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
        foreach(float z in new[]{-6.2f,0,6.2f})
        {
            hits.Add(Ray(new(224,1.1f,z),new(288,1.1f,z)));
            hits.Add(Ray(new(256,6,z),new(256,-4,z)));
        }
        foreach(float z in new[]{-20,20})
        foreach(float x in new[]{222,234,256,278,290})
            hits.Add(Ray(new(x,4,z),new(x,-5,z)));
        foreach(int side in new[]{-1,1})
            hits.Add(Ray(new(256,.55f,0),new(256,.55f,side*14)));
        hits.Add(Ray(new(256,-1.8f,-20),new(256,-1.8f,20)));
        hits.Add(Ray(new(224,5,0),new(288,5,0)));
        foreach(float x in new[]{244,268})
            hits.Add(Ray(new(x,2,-20),new(x,-4,-20)));
        return hits.ToArray();
    }
    async Task<Vector3[]> Travel()
    {
        var capsule=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        capsule.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
        AddChild(capsule);await Frames();
        var ends=new List<Vector3>();
        void Move(Vector3 at,Vector3 delta,bool blocked,string label)
        {
            capsule.GlobalPosition=at;capsule.ResetPhysicsInterpolation();
            using var contact=capsule.MoveAndCollide(delta);
            Need((contact!=null)==blocked&&(blocked||capsule.GlobalPosition.DistanceTo(at+delta)<.008f),
                $"actual old {label} path mismatch: {capsule.GlobalPosition}");
            ends.Add(capsule.GlobalPosition);
        }
        foreach(float z in new[]{-6.2f,0,6.2f})Move(new(224,.11f,z),Vector3.Right*64,false,"cross-deck walk");
        Move(new(224,5,0),Vector3.Right*64,false,"fly above bridge");
        Move(new(256,-3.28f,-20),Vector3.Back*40,false,"riverbed passing beneath existing bridge");
        Move(new(256,6,0),Vector3.Down*10,true,"deck landing");
        Need(Mathf.Abs(ends[^1].Y)<.03f,"actual deck landing surface not at old 0m");
        foreach(int side in new[]{-1,1})
        {
            Move(new(256,.11f,0),Vector3.Back*(14*side),true,"original rail blocks walk");
            Need(Mathf.Abs(ends[^1].Z)>7.2f&&Mathf.Abs(ends[^1].Z)<7.7f,"original solid rail position");
        }
        capsule.QueueFree();await Frames();return ends.ToArray();
    }
    static StaticBody3D Block(WorldArt world,int z)=>world.GetNode<StaticBody3D>($"Block_2_{z}");
    static (Transform3D,string,bool)[] Shapes(StaticBody3D block)=>block.GetChildren().OfType<CollisionShape3D>()
        .Select(c=>(c.Transform,c.Shape is BoxShape3D box?box.Size.ToString():c.Shape?.GetClass().ToString()??"null",c.Disabled)).ToArray();
    static int Instances(StaticBody3D block)=>block.GetChildren().OfType<MultiMeshInstance3D>().Sum(m=>m.Multimesh.InstanceCount);
    static int Glow(StaticBody3D b)=>b.GetChildren().OfType<MultiMeshInstance3D>().Where(m=>
        (m.Multimesh.Mesh as PrimitiveMesh)?.Material is ShaderMaterial s&&s.Shader.Code.Contains("dark*1.34")).Sum(m=>m.Multimesh.InstanceCount);
    static ShaderMaterial Water(StaticBody3D b)
    {
        var current=b.GetNode<MeshInstance3D>("Current");
        Need(current.Position.DistanceTo(new(256,-2.98f,b.Name.ToString().EndsWith("_0")?0:
            int.Parse(b.Name.ToString().Split('_')[2])*128))<.001f&&current.Mesh is PlaneMesh{Size:var size}&&
            size==new Vector2(38,128)&&current.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off,
            "old river water surface owner/geometry changed");
        return (ShaderMaterial)((PlaneMesh)current.Mesh!).Material!;
    }
    static (Vector3 Position,float Energy,bool Visible)[] Lights(WorldArt w)
    {
        w.TickTown(660-w.LocalTimeOffset,new(256,0,6),false);
        var lights=w.GetChildren().OfType<OmniLight3D>().Select(l=>(l.Position,l.LightEnergy,l.Visible)).ToArray();
        Need(lights.Length==10&&lights.Any(l=>l.Visible&&Mathf.Abs(l.Position.X-256)<.01f&&Mathf.Abs(l.Position.Z-7.85f)<.01f),
            "existing active river lookout lamp pool missing");
        return lights;
    }
    readonly record struct Geometry(Vector3[] V,Vector3[] N,Color[] C,Vector2[] Tags);
    static Geometry Data(MeshInstance3D model,int expected)
    {
        Need(model.Mesh is ArrayMesh&&model.Mesh.GetSurfaceCount()==1&&model.GetChildCount()==0,"actual bounded original single surface");
        using var ar=model.Mesh!.SurfaceGetArrays(0);
        var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();var n=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=ar[(int)Mesh.ArrayType.Color].AsColorArray();var t=ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        Need(v.Length==expected*3&&v.Length==n.Length&&v.Length==c.Length&&v.Length==t.Length,
            $"actual {model.Name} triangle budget {v.Length/3}, expected {expected}");
        for(int i=0;i<v.Length;i+=3)
        {
            Need(float.IsFinite(v[i].X+v[i].Y+v[i].Z)&&float.IsFinite(v[i+1].X+v[i+1].Y+v[i+1].Z)&&
                float.IsFinite(v[i+2].X+v[i+2].Y+v[i+2].Z)&&
                (v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,"actual front surface validity");
        }
        return new(v,n,c,t);
    }
    static bool Same(Geometry a,Geometry b)=>a.V.SequenceEqual(b.V)&&a.N.SequenceEqual(b.N)&&a.C.SequenceEqual(b.C)&&a.Tags.SequenceEqual(b.Tags);
    static (MeshInstance3D Body,MeshInstance3D Paint,Geometry G,Geometry P) Inspect(WorldArt world,int oldCount,int oldMeshes)
    {
        var block=Block(world,0);var body=block.GetNode<MeshInstance3D>("Karakura_RiverBridgeSculpt");
        var paint=block.GetNode<MeshInstance3D>("Karakura_RiverBridgeRoadPaint");
        Need(block.GetChildren().OfType<MeshInstance3D>().Count()==oldMeshes+2&&oldCount-Instances(block)==76&&
            world.FindChildren("Karakura_RiverBridge*","MeshInstance3D",true,false).Count==2&&
            block.FindChildren("Karakura_RiverBridge*","CollisionShape3D",true,false).Count==0&&
            body.Position==new Vector3(256,0,0)&&paint.Position==body.Position&&
            body.CastShadow==GeometryInstance3D.ShadowCastingSetting.On&&paint.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off&&
            body.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,VertexColorIsSrgb:true}&&
            body.MaterialOverride==paint.MaterialOverride,"actual central bridge two surfaces, exactly 76 old decorative instances replaced");
        var g=Data(body,5472);var p=Data(paint,40);
        for(int side=-1;side<=1;side+=2)
        {
            Vector3[] Group(int tag)=>Enumerable.Range(0,g.V.Length).Where(i=>g.Tags[i]==new Vector2(side,tag)).Select(i=>g.V[i]).ToArray();
            var rail=Group(3);var arch=Group(2);var posts=Group(5);var pier=Group(6);
            Need(rail.Length==3*(36+504+780)&&rail.All(v=>Mathf.Abs(v.X)<=26.10f&&v.Y>=.025f&&v.Y<=1.145f&&Mathf.Abs(v.Z-7.85f*side)<=.08f),
                "actual diagonal rail geometry escapes original bridge rail envelope");
            Need(arch.Length==3*624&&arch.All(v=>v.Y>=-.635f&&v.Y<=-.005f&&Mathf.Abs(v.Z-7.85f*side)<.266f)&&
                arch.Any(v=>v.Y>-.25f)&&arch.Any(v=>v.Y<-.5f),"actual curved steel fascia rise and fall missing");
            Need(posts.Length==3*420&&posts.Min(v=>v.Y)==0&&Mathf.Abs(posts.Max(v=>v.Y)-4.91f)<.0001f,
                "actual lamp silhouette not on original post/cap heights");
            Need(pier.Length==3*96&&pier.All(v=>Mathf.Abs(v.X-side*12)<=.801f&&Mathf.Abs(v.Z)<=7.001f&&v.Y>=-3.651f&&v.Y<=-.349f),
                "original submerged pier physical envelope changed visually");
        }
        Need(p.V.All(v=>Mathf.Abs(v.Y-.013f)<.0001f&&Mathf.Abs(v.X)<26&&Mathf.Abs(v.Z)<6)&&
            p.Tags.Select(t=>t.Y).Distinct().Count()==3,"actual thin deck lane/path paint missing");
        GD.Print($"KARAKURA story bridge actual body {g.V.Length/3} tris + road marking {p.V.Length/3}, parts {oldCount}->{Instances(block)}.");
        return(body,paint,g,p);
    }

    public override async void _Ready()
    {
        bool prior=RiverBridgeArt.Enabled;
        try
        {
            var at=new Vector3(256,0,6);
            RiverBridgeArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(0);old.Stream(at,Vector3.Zero);await Frames(6);
            var central=Block(old,0);var shapes=Shapes(central);var core=Shapes(old.GetNode<StaticBody3D>("Architecture"));
            int parts=Instances(central),meshes=central.GetChildren().OfType<MeshInstance3D>().Count(),glow=Glow(central);
            Need(glow==6&&old.FindChildren("Karakura_RiverBridge*","MeshInstance3D",true,false).Count==0,"literal classic bridge not intact");
            var otherShapes=new[]{Shapes(Block(old,-1)),Shapes(Block(old,1))};
            var otherParts=new[]{Instances(Block(old,-1)),Instances(Block(old,1))};
            var water=Water(central);var code=water.Shader.Code;var lamps=Lights(old);
            var waterNight=water.GetShaderParameter("night").AsSingle();
            var waterEvening=water.GetShaderParameter("evening").AsSingle();
            var rays=Paths();var paths=await Travel();
            Need(rays.Length==22&&rays[0].Hit==false&&rays[1].Hit&&Mathf.Abs(rays[1].At.Y)<.03f&&
                !rays[18].Hit&&!rays[19].Hit&&rays[16].Hit&&rays[17].Hit,
                "actual old deck/rail/under-bridge/open sky positive and negative controls");
            await DrainAudio(old);old.QueueFree();await Frames(6);

            RiverBridgeArt.Enabled=true;
            var world=new WorldArt();AddChild(world);world.Build(0);world.Stream(at,Vector3.Zero);await Frames(6);
            var art=Inspect(world,parts,meshes);var now=Block(world,0);var current=Water(now);
            Need(shapes.SequenceEqual(Shapes(now))&&core.SequenceEqual(Shapes(world.GetNode<StaticBody3D>("Architecture")))&&
                glow==Glow(now)&&current.Shader.Code==code&&otherParts.SequenceEqual(new[]{Instances(Block(world,-1)),Instances(Block(world,1))})&&
                otherShapes[0].SequenceEqual(Shapes(Block(world,-1)))&&otherShapes[1].SequenceEqual(Shapes(Block(world,1))),
                "exact old river, deck, piers, rails, bank and neighboring bridges differ");
            Need(lamps.SequenceEqual(Lights(world))&&Mathf.Abs(current.GetShaderParameter("night").AsSingle()-waterNight)<.0001f&&
                Mathf.Abs(current.GetShaderParameter("evening").AsSingle()-waterEvening)<.0001f,
                "actual dusk/night river and lamp pool owner/energy changed");
            Need(rays.Zip(Paths()).All(p=>p.First.Hit==p.Second.Hit&&(!p.First.Hit||
                p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f))&&
                paths.Zip(await Travel()).All(p=>p.First.DistanceTo(p.Second)<.003f),
                "actual 22 old rays/8 native crossing, rail and landing paths changed");
            var resource=art.Body.Mesh;var paintResource=art.Paint.Mesh;
            world.Stream(new(-640,0,8),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(art.Body)&&!GodotObject.IsInstanceValid(art.Paint),"actual bridge nodes escaped block retirement");
            world.Stream(at,Vector3.Zero);await Frames(6);
            var rebuilt=Inspect(world,parts,meshes);
            Need(rebuilt.Body.Mesh==resource&&rebuilt.Paint.Mesh==paintResource&&Same(art.G,rebuilt.G)&&Same(art.P,rebuilt.P)&&
                shapes.SequenceEqual(Shapes(Block(world,0))),"actual same shared cached bridge geometry/collision on streamed revisit");
            await DrainAudio(world);world.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(rebuilt.Body)&&!GodotObject.IsInstanceValid(rebuilt.Paint),"bridge owner escaped realm");
            GD.Print("PASS central story river bridge: 22 actual physics rays, 8 real capsule ground/flight/underpass/rail/landing paths, original water/lighting/banks/neighbor cells and bounded two meshes; no GPU screenshot claim.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{RiverBridgeArt.Enabled=prior;}
    }
}
