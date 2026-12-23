using Godot;
namespace Adventure;

public partial class SokyokuSummitArtCheck:Node3D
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
    readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal);
    Hit Ray(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return hit.Count==0?default:new(true,hit["position"].AsVector3(),hit["normal"].AsVector3());
    }
    Hit[] Rays()
    {
        var quest=RealmVisits.For(1)[1].Point;
        var hits=new List<Hit>{
            Ray(quest+Vector3.Up*1.2f,quest-Vector3.Up*2),
            Ray(new(-49.2f,9,-81),new(-49.2f,-2,-81)),
            Ray(new(-49.2f,14,-90),new(-49.2f,-2,-90)),
            Ray(new(-49.2f,20,-100),new(-49.2f,-2,-100)),
            Ray(new(-35,24,-104),new(-35,-2,-104)),
            Ray(new(-35,8,-89),new(-35,8,-108)),
            Ray(new(-19,8,-104),new(-35,8,-104)),
            Ray(new(-29,29,-105),new(-29,29,-112)),
            Ray(new(-35,1.2f,-83),new(-35,1.2f,-89))};
        foreach(float y in new[]{20,35,39,45})hits.Add(Ray(new(-35,y,-96),new(-35,y,-115)));
        hits.Add(Ray(new(-41,30,-105),new(-41,30,-112)));
        hits.Add(Ray(new(-35,49,-96),new(-35,49,-102)));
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
                $"actual {label} path mismatch: {capsule.GlobalPosition}");
            ends.Add(capsule.GlobalPosition);
        }
        // Existing stair slope rises 18m in 28m, its flat landing spans
        // z=-104.5 and leads onto the old summit cap beside the signal.
        Move(new(-49.2f,.24f,-76),new(0,16.2f,-25.2f),false,"walkable slope clearance");
        Move(new(-49.2f,18.11f,-104.5f),Vector3.Right*5,false,"survey landing to summit");
        Move(new(-35,25,-104),Vector3.Down*10,true,"old summit landing");
        Need(Mathf.Abs(ends[^1].Y-18)<.035f,"summit cap physical height");
        Move(new(-35,30,-96),Vector3.Forward*19,false,"central under-crosspiece flight");
        Move(new(-35,38.3f,-96),Vector3.Forward*19,true,"old crosspiece collision");
        Need(ends[^1].Z>-109&&ends[^1].Z<-107,"old scaffold lintel stop");
        Move(new(-35,45,-96),Vector3.Forward*19,false,"above original scaffold flight");
        capsule.QueueFree();await Frames();return ends.ToArray();
    }
    static string Shape(Shape3D? shape)=>shape switch
    {
        BoxShape3D box=>"box:"+box.Size,
        CylinderShape3D cy=>"cylinder:"+cy.Height+":"+cy.Radius,
        ConvexPolygonShape3D cv=>"convex:"+string.Join(";",cv.Points),
        ConcavePolygonShape3D cc=>"tri:"+string.Join(";",cc.GetFaces()),
        SphereShape3D s=>"sphere:"+s.Radius,
        CapsuleShape3D cap=>"capsule:"+cap.Height+":"+cap.Radius,
        _=>shape?.GetClass().ToString()??"null"
    };
    static (Transform3D,string,bool)[] Shapes(StaticBody3D block)=>block.GetChildren().OfType<CollisionShape3D>()
        .Select(c=>(c.Transform,Shape(c.Shape),c.Disabled)).ToArray();
    static StaticBody3D Hill(WorldArt w)=>w.GetNode<StaticBody3D>("Block_0_-1");
    static int Instances(StaticBody3D h)=>h.GetChildren().OfType<MultiMeshInstance3D>().Sum(m=>m.Multimesh.InstanceCount);
    static ShaderMaterial Cliff(StaticBody3D h)=>h.GetChildren().OfType<MultiMeshInstance3D>().Select(m=>
        (m.Multimesh.Mesh as PrimitiveMesh)?.Material as ShaderMaterial).First(m=>m!=null&&
            m.Shader.Code.Contains("sokyoku_cliff_art")&&m.GetShaderParameter("kind").AsInt32()==0)!;
    readonly record struct Geometry(Vector3[] V,Vector3[] N,Color[] C,Vector2[] T);
    static bool Same(Geometry a,Geometry b)=>a.V.SequenceEqual(b.V)&&a.N.SequenceEqual(b.N)&&a.C.SequenceEqual(b.C)&&a.T.SequenceEqual(b.T);
    static (MeshInstance3D Mesh,Geometry G) Inspect(WorldArt w,int oldParts,int oldMeshes)
    {
        var h=Hill(w);var m=h.GetNode<MeshInstance3D>("SokyokuSummitSculpt");
        Need(h.GetChildren().OfType<MeshInstance3D>().Count()==oldMeshes+1&&oldParts-Instances(h)==32&&
            w.FindChildren("SokyokuSummitSculpt","MeshInstance3D",true,false).Count==1&&
            m.Position==new Vector3(-35,0,-104)&&m.Transform.Basis==Basis.Identity&&m.Mesh is ArrayMesh&&
            m.Mesh.GetSurfaceCount()==1&&m.GetChildCount()==0&&m.CastShadow==GeometryInstance3D.ShadowCastingSetting.On&&
            m.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,VertexColorIsSrgb:true},
            $"actual one bounded summit mesh, old parts {oldParts}->{Instances(h)}");
        using var ar=m.Mesh!.SurfaceGetArrays(0);
        var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();var n=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=ar[(int)Mesh.ArrayType.Color].AsColorArray();var t=ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
        Need(v.Length==1358*3&&v.Length==n.Length&&v.Length==c.Length&&v.Length==t.Length,
            $"actual new summit triangle budget {v.Length/3}");
        for(int i=0;i<v.Length;i+=3)
            Need(float.IsFinite(v[i].X+v[i].Y+v[i].Z)&&float.IsFinite(v[i+1].X+v[i+1].Y+v[i+1].Z)&&
                float.IsFinite(v[i+2].X+v[i+2].Y+v[i+2].Z)&&
                (v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,"actual summit winding/normal");
        Vector3[] Group(int part,int slot)=>Enumerable.Range(0,v.Length).Where(i=>t[i]==new Vector2(part,slot)).Select(i=>v[i]).ToArray();
        foreach(int side in new[]{-1,1})
        {
            var pole=Group(0,side);
            Need(pole.Length==288*3&&pole.All(p=>Mathf.Abs(p.X-side*6)<=1.391f&&Mathf.Abs(p.Z+5)<=1.381f&&
                p.Y>=18&&p.Y<=44.166f)&&Group(1,side).Length==8*3&&Group(2,side).Length==96*3,
                "actual sculpted timber/metal joint envelope and continuity");
        }
        var cross=Group(3,0);
        Need(cross.Length==96*3&&cross.All(p=>Mathf.Abs(p.X)<=9.001f&&Mathf.Abs(p.Y-39)<=.851f&&
            Mathf.Abs(p.Z+5)<=1.151f)&&Group(4,0).Length==6,"actual dimensioned crossbar envelope");
        for(int i=-4;i<=4;i++)
        {
            var paper=Group(5,i);
            Need(paper.Length==28*3&&paper.All(p=>Mathf.Abs(p.X-1.6f*i)<.28f&&p.Y>=37.06f&&p.Y<=39.02f&&
                p.Z>-3.92f&&p.Z<-3.38f)&&paper.Select(p=>Mathf.RoundToInt(p.Z*100)).Distinct().Count()>=6,
                "actual nine existing folded paper strips");
        }
        var shaft=Group(6,0);var blade=Group(7,0);
        Need(shaft.Length==128*3&&shaft.Min(p=>p.Y)==18&&shaft.Max(p=>p.Y)==47&&
            shaft.All(p=>Mathf.Abs(p.X)<=.411f&&Mathf.Abs(p.Z-5)<=.411f),
            "actual separate shaft at original axis/height");
        Need(blade.Length==96*3&&blade.Min(p=>p.Y)==46.8f&&Mathf.Abs(blade.Max(p=>p.Y)-52.8f)<.0001f&&
            blade.All(p=>Mathf.Abs(p.X)<=1.401f&&Mathf.Abs(p.Z-5)<=.621f)&&
            blade.Any(p=>Mathf.Abs(p.X)>1.39f)&&blade.Any(p=>Mathf.Abs(p.Z-5)>.61f)&&
            blade.Any(p=>p.Y==52.8f&&p.X==0&&p.Z==5),"actual broad, deep, pointed steel head, not original primitive cone");
        // Verify the real blade surface is closed. Quantized position edges
        // must be shared exactly twice, regardless of color/normal seams.
        string Key(Vector3 p)=>$"{Mathf.RoundToInt(p.X*10000)},{Mathf.RoundToInt(p.Y*10000)},{Mathf.RoundToInt(p.Z*10000)}";
        var edges=new Dictionary<string,int>();
        for(int i=0;i<blade.Length;i+=3)
        for(int j=0;j<3;j++)
        {
            string a=Key(blade[i+j]),b=Key(blade[i+(j+1)%3]);
            string e=string.CompareOrdinal(a,b)<0?a+"|"+b:b+"|"+a;
            edges[e]=edges.GetValueOrDefault(e)+1;
        }
        Need(edges.Count==144&&edges.Values.All(e=>e==2),"actual closed manifold ceremonial steel head");
        Need(t.Select((a,i)=>(a,i)).Where(q=>q.a.X==7).Select(q=>c[q.i]).Distinct().Count()>=4,
            "actual pale steel/beveled dark ridge pigment separation");
        GD.Print($"SOKYOKU summit actual {v.Length/3} triangles, {edges.Count} welded blade edges, parts {oldParts}->{Instances(h)}.");
        return(m,new(v,n,c,t));
    }

    public override async void _Ready()
    {
        bool prior=SokyokuSummitArt.Enabled;
        try
        {
            var approach=new Vector3(0,0,-90);
            SokyokuSummitArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(1);old.Stream(approach,Vector3.Zero);await Frames(6);
            var h=Hill(old);var shapes=Shapes(h);int parts=Instances(h),meshes=h.GetChildren().OfType<MeshInstance3D>().Count();
            var cliff=Cliff(h);var cliffCode=cliff.Shader.Code;
            Need(cliff.GetShaderParameter("sokyoku_cliff_art").AsBool()&&old.FindChildren("SokyokuSummitSculpt","MeshInstance3D",true,false).Count==0&&
                RealmVisits.For(1)[1].Point==new Vector3(-35,0,-88),"literal existing cliff/quest/classic arm");
            var rays=Rays();var travel=await Travel();
            Need(rays.Length==15&&rays.Take(8).All(x=>x.Found)&&!rays[8].Found&&!rays[9].Found&&!rays[10].Found&&
                rays[11].Found&&!rays[12].Found&&rays[13].Found&&!rays[14].Found,"actual native old approach, stair, cap, post and air controls");
            await DrainAudio(old);old.QueueFree();await Frames(6);

            SokyokuSummitArt.Enabled=true;
            var w=new WorldArt();AddChild(w);w.Build(1);w.Stream(approach,Vector3.Zero);await Frames(6);
            var art=Inspect(w,parts,meshes);var now=Hill(w);
            Need(shapes.SequenceEqual(Shapes(now))&&Cliff(now).Shader.Code==cliffCode&&
                Cliff(now).GetShaderParameter("sokyoku_cliff_art").AsBool()&&
                RealmVisits.For(1)[1].Point==new Vector3(-35,0,-88)&&
                WatchSightline.Landing==new System.Numerics.Vector3(-49.2f,18,-104.5f)&&
                WatchSightline.NearEcho==new System.Numerics.Vector3(-41,20,-104.5f)&&
                WatchSightline.FarEcho==new System.Numerics.Vector3(-26,21.5f,-104.5f),
                "existing material/stair/quest and signal coordinates preserved exactly");
            Need(rays.Zip(Rays()).All(p=>p.First.Found==p.Second.Found&&(!p.First.Found||
                p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f))&&
                travel.Zip(await Travel()).All(p=>p.First.DistanceTo(p.Second)<.003f),
                "actual 15 original rays or 6 physical stair/landing/flight paths diverged");
            var resource=art.Mesh.Mesh;
            w.Stream(new(640,0,640),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(art.Mesh),"actual summit node escaped block retirement");
            w.Stream(approach,Vector3.Zero);await Frames(6);
            var rebuilt=Inspect(w,parts,meshes);
            Need(rebuilt.Mesh.Mesh==resource&&Same(art.G,rebuilt.G)&&shapes.SequenceEqual(Shapes(Hill(w))),
                "deterministic cached original art/physics on streamed revisit");
            await DrainAudio(w);w.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(rebuilt.Mesh),"summit owner escaped realm retirement");
            GD.Print("PASS SOKYOKU summit sculpture: actual 15 rays and 6 physical stair/landing/flight paths, exact original cliff/quest/collider, one bounded cached mesh, welded blade. NO GPU screenshot claim.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{SokyokuSummitArt.Enabled=prior;}
    }
}
