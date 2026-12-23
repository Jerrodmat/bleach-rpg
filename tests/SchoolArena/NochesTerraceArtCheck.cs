using Godot;
using System.IO;

namespace Adventure;

public partial class WorldArt
{
    // Exact original primitive submissions made by NochesTerrace, before
    // any subsequent dune generation. No renderer/Dummy readback.
    internal (Transform3D Pose,Color Tint)[][] TerraceQaBatch{get;private set;}=[];
    partial void TerraceSubmittedForQa(List<(Transform3D Pose,Color Tint)>[] groups)
        =>TerraceQaBatch=groups.Select(g=>g.ToArray()).ToArray();
}

public partial class NochesTerraceArtCheck:Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Las Noches terrace: "+why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    static StaticBody3D Terrace(WorldArt w)=>w.GetNode<StaticBody3D>("Block_0_-2");
    static StaticBody3D Court(WorldArt w)=>w.GetNode<StaticBody3D>("Block_0_-1");
    static string Shape(Shape3D? s)=>s switch
    {
        BoxShape3D b=>"box:"+b.Size,CylinderShape3D c=>"cylinder:"+c.Radius+":"+c.Height,
        SphereShape3D c=>"sphere:"+c.Radius,ConcavePolygonShape3D c=>"faces:"+string.Join(";",c.GetFaces()),
        ConvexPolygonShape3D c=>"points:"+string.Join(";",c.Points),_=>s?.GetClass().ToString()??"null"
    };
    static (Transform3D,string,bool)[] Shapes(StaticBody3D b)=>b.GetChildren().OfType<CollisionShape3D>()
        .Select(c=>(c.Transform,Shape(c.Shape),c.Disabled)).ToArray();
    static int Parts(StaticBody3D b)=>b.GetChildren().OfType<MultiMeshInstance3D>().Sum(m=>m.Multimesh.InstanceCount);
    static int Direct(StaticBody3D b)=>b.GetChildren().OfType<MeshInstance3D>().Count();
    static (Transform3D,string,Transform3D,string,Transform3D,Color,float,float) RitualOwners(WorldArt w)
    {
        var c=Court(w);
        var sky=c.GetChildren().OfType<MeshInstance3D>().Single(m=>m.Mesh is PlaneMesh&&m.Position.IsEqualApprox(new(0,27.86f,-162)));
        var pool=c.GetChildren().OfType<MeshInstance3D>().Single(m=>m.Mesh is CylinderMesh&&m.Position.IsEqualApprox(new(0,.03f,-170)));
        var l=c.GetChildren().OfType<OmniLight3D>().Single(n=>n.Position.IsEqualApprox(new(0,7.5f,-170)));
        return(sky.Transform,((ShaderMaterial)sky.MaterialOverride!).Shader.Code,pool.Transform,
            ((ShaderMaterial)pool.MaterialOverride!).Shader.Code,l.Transform,l.LightColor,l.LightEnergy,l.OmniRange);
    }
    static void Batch((Transform3D Pose,Color Tint)[][] before,(Transform3D Pose,Color Tint)[][] after)
    {
        Need(before.Length==10&&after.Length==10,"actual primitive submissions");
        for(int k=0;k<10;k++)
        {
            int want=k==0?86:0,at=0,omitted=0;
            foreach(var p in before[k])if(at<after[k].Length&&after[k][at]==p)at++;else omitted++;
            Need(at==after[k].Length&&omitted==want&&before[k].Length-after[k].Length==want,
                $"exact retained tower/old glow primitive group {k}, omitted {omitted}");
        }
        int lamps=after[7].Count(a=>Mathf.Abs(a.Pose.Origin.Z+202)<.001f&&
            Mathf.Abs(a.Pose.Basis.X.Length()-1.36f)<.001f&&Mathf.Abs(a.Pose.Basis.Y.Length()-.44f)<.001f);
        Need(lamps==8,"all eight exact original luminous pier caps remain");
    }

    readonly record struct Hit(Vector3 At,Vector3 Normal);
    Hit[] Rays()
    {
        var hits=new List<Hit>();
        void Sample(float x,float z,float expected)
        {
            using var q=PhysicsRayQueryParameters3D.Create(new(x,10,z),new(x,-2,z),1);
            using var r=GetWorld3D().DirectSpaceState.IntersectRay(q);
            Need(r.Count>0&&Mathf.Abs(r["position"].AsVector3().Y-expected)<.04f,$"original native grade {x},{z} expected {expected}");
            hits.Add(new(r["position"].AsVector3(),r["normal"].AsVector3()));
        }
        foreach(int s in new[]{-1,1})
        {
            foreach(float z in new[]{-233.5f,-231.5f,-229.5f,-225f,-221.5f,-216.5f})
                Sample(s*26,z,(z+234)*8/18);
            foreach(float z in new[]{-214f,-210f,-205f})Sample(s*26,z,8);
        }
        Sample(0,-236,0);Sample(0,-225,0);Sample(0,-208,0);
        return hits.ToArray();
    }
    async Task<Vector3[]> Paths()
    {
        var body=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,FloorSnapLength=.65f,
            FloorMaxAngle=Mathf.DegToRad(45f)};
        body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
        AddChild(body);await Frames();
        var ends=new List<Vector3>();
        async Task Walk(float target,float velocity)
        {
            for(int n=0;n<600;n++)
            {
                await Frames(1);
                if((target-body.Position.Z)*velocity<=0)break;
                body.Velocity=new(0,-3,velocity);body.MoveAndSlide();
            }
            Need(Mathf.Abs(body.Position.Z-target)<.16f&&body.IsOnFloor(),
                $"true grounded ramp route target {target}, position {body.Position}");
            ends.Add(body.Position);
        }
        try
        {
            foreach(int s in new[]{-1,1})
            {
                body.GlobalPosition=new(s*26,.06f,-236.3f);body.ResetPhysicsInterpolation();
                for(int i=0;i<5;i++){await Frames(1);body.Velocity=Vector3.Down*3;body.MoveAndSlide();}
                Need(body.IsOnFloor(),"real ground before climb");
                await Walk(-213.3f,6);
                Need(Mathf.Abs(body.Position.Y-8)<.07f,"real deck reached +8m without flight");
                await Walk(-236.3f,-6);
                Need(Mathf.Abs(body.Position.Y)<.07f,"real descent returns to unchanged grade");
            }
            body.MotionMode=CharacterBody3D.MotionModeEnum.Floating;
            void Fly(Vector3 p,Vector3 motion,bool hit)
            {
                body.GlobalPosition=p;body.ResetPhysicsInterpolation();
                using var c=body.MoveAndCollide(motion);
                Need((c!=null)==hit&&(hit||body.Position.DistanceTo(p+motion)<.009f),
                    $"actual unchanged flight/approach lane {p}->{body.Position}");
                ends.Add(body.Position);
            }
            Fly(new(0,1.2f,-236),Vector3.Back*28,false); // central ground-height through route
            Fly(new(-26,10,-210),Vector3.Right*52,false); // above both physical decks
            foreach(int s in new[]{-1,1})
            {
                Fly(new(s*26,18,-210),Vector3.Down*15,true);
                Need(Mathf.Abs(body.Position.Y-8)<.08f,"actual deck landing");
                Fly(new(s*14,11,-202),Vector3.Right*s*6,true);
                Need(Mathf.Abs(body.Position.X-s*(17-.65f-.34f))<.08f,"actual unchanged solid pier block");
            }
            return ends.ToArray();
        }
        finally{body.QueueFree();await Frames();}
    }
    readonly record struct Geo(Vector3[] V,Vector2[] T,Color[] C,Vector3[] N);
    static Geo Mesh(MeshInstance3D m,int tris)
    {
        Need(m.Mesh is ArrayMesh&&m.Mesh.GetSurfaceCount()==1&&m.Position==Vector3.Zero&&
            m.GetChildCount()==0&&m.CastShadow==GeometryInstance3D.ShadowCastingSetting.On,"actual bounded render-only surface");
        using var ar=m.Mesh!.SurfaceGetArrays(0);
        var v=ar[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array();
        var t=ar[(int)Godot.Mesh.ArrayType.TexUV2].AsVector2Array();
        var c=ar[(int)Godot.Mesh.ArrayType.Color].AsColorArray();
        var n=ar[(int)Godot.Mesh.ArrayType.Normal].AsVector3Array();
        Need(v.Length==tris*3&&v.Length==t.Length&&v.Length==c.Length&&v.Length==n.Length&&
            c.Distinct().Count()>6&&v.All(p=>float.IsFinite(p.X+p.Y+p.Z)),$"actual geometry budget {m.Name}, triangles {v.Length/3}");
        for(int i=0;i<v.Length;i+=3)
            Need((v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,
                $"actual outward clockwise winding {m.Name} {i/3}");
        return new(v,t,c,n);
    }
    static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
    static string Key(Vector3 p)=>$"{Mathf.Round(p.X*10000)}:{Mathf.Round(p.Y*10000)}:{Mathf.Round(p.Z*10000)}";
    static string Edge(Vector3 a,Vector3 b)
    {string x=Key(a),y=Key(b);return string.CompareOrdinal(x,y)<0?x+"|"+y:y+"|"+x;}
    static void Closed(Vector3[] v)
    {
        var e=Enumerable.Range(0,v.Length/3).SelectMany(i=>new[]{
            Edge(v[i*3],v[i*3+1]),Edge(v[i*3+1],v[i*3+2]),Edge(v[i*3+2],v[i*3])});
        Need(e.GroupBy(x=>x).All(x=>x.Count()==2),"actual connected closed stair shell");
    }
    static (MeshInstance3D Deck,MeshInstance3D Step) Inspect(WorldArt w,int parts,int direct)
    {
        var b=Terrace(w);var d=b.GetNode<MeshInstance3D>("NochesTerraceDeckStone");
        var stairs=b.GetNode<MeshInstance3D>("NochesTerraceStairStone");
        Need(d.MaterialOverride==stairs.MaterialOverride&&
            (WorldArt.HuecoBoneArt?d.MaterialOverride is ShaderMaterial sh&&sh.Shader.Code.Contains("float runoff=")
                :d.MaterialOverride is StandardMaterial3D mat&&mat.VertexColorUseAsAlbedo),
            "same existing bone/ash palette branch on two surfaces");
        Need(Parts(b)==parts-86&&Direct(b)==direct+2&&b.FindChildren("NochesTerrace*","CollisionShape3D",true,false).Count==0,
            "old 86 primitive skins removed, two render-only surfaces");
        var dg=Mesh(d,2688);var sg=Mesh(stairs,872);
        foreach(int s in new[]{-1,1})
        {
            var deck=dg.V.Where((p,i)=>dg.T[i]==new Vector2(1,s)).ToArray();
            Need(deck.Length==192*3&&Near(deck.Max(p=>p.Y),8.01f)&&Near(deck.Min(p=>p.Y),0)&&
                deck.All(p=>Mathf.Abs(p.X-s*33)<=20.151f&&Mathf.Abs(p.Z+208)<=8.131f),
                "actual old footprint/top and layered stone deck");
            for(int j=0;j<4;j++)
            {
                float x=(17+j*10)*s,h=j*2+8;var pier=dg.V.Where((p,i)=>dg.T[i]==new Vector2(2,s*(j+1))).ToArray();
                Need(pier.Length==288*3&&Near(pier.Min(p=>p.Y),8)&&Near(pier.Max(p=>p.Y),8+h)&&
                    pier.All(p=>Mathf.Abs(p.X-x)<=.651f&&Mathf.Abs(p.Z+202)<=1.001f)&&
                    pier.Any(p=>Near(Mathf.Abs(p.Z+202),.8f)&&p.Y>8.6f&&p.Y<8+h-1f),
                    "actual recessed pier faces inside exact old box "+x);
            }
            var shell=sg.V.Where((p,i)=>sg.T[i]==new Vector2(3,s)).ToArray();
            Need(shell.Length==436*3&&Near(shell.Min(p=>p.Y),0)&&Near(shell.Max(p=>p.Y),8*35.5f/36)&&
                Near(shell.Min(p=>p.Z),-234)&&Near(shell.Max(p=>p.Z),-216)&&shell.All(p=>Mathf.Abs(p.X-s*26)<=4.501f),
                "actual staircase width, old footprint and last tread height");
            for(int j=0;j<36;j++)
            {
                float y=8*(j+.5f)/36,z=-234+j*.5f;
                Need(shell.Any(p=>Near(p.Y,y)&&Near(p.Z,z+.035f))&&shell.Any(p=>Near(p.Y,y)&&Near(p.Z,z+.5f))&&
                     shell.Any(p=>Near(p.Y,y-.018f)&&Near(p.Z,z)),
                    "actual old tread heights and shaved nosings "+j);
            }
            Closed(shell);
        }
        return(d,stairs);
    }
    public override async void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/noches-terrace-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated terrace QA profile.");GetTree().Quit(1);return;}
        bool prior=NochesTerraceArt.Enabled;
        try
        {
            Need(prior==OS.GetCmdlineUserArgs().Contains("noches-terrace-sculpt"),"literal default off");
            async Task Retire(WorldArt w)
            {
                foreach(var p in w.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
                foreach(var p in w.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>()){p.Stop();p.Stream=null;}
                ulong started=Time.GetTicksMsec();int frames=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
                while(frames<4||Time.GetTicksMsec()-started<250);
                w.QueueFree();await Frames(6);
            }
            NochesTerraceArt.Enabled=false;
            var old=new WorldArt();AddChild(old);old.Build(2);old.Stream(new(0,0,-230),Vector3.Zero);await Frames();
            var oldShape=Shapes(Terrace(old));var courtShape=Shapes(Court(old));var owners=RitualOwners(old);
            var oldBatch=old.TerraceQaBatch;int parts=Parts(Terrace(old)),direct=Direct(Terrace(old));
            var rays=Rays();var routes=await Paths();
            var points=RealmVisits.For(2).Select(v=>v.Point).ToArray();
            Need(points.SequenceEqual(new[]{new Vector3(-38,0,-41),new Vector3(38,0,-94),new Vector3(0,0,-170)})&&
                RealmVisits.For(2)[2].Prompt=="Finish the rain song","original ritual order and target");
            await Retire(old);
            NochesTerraceArt.Enabled=true;
            var world=new WorldArt();AddChild(world);world.Build(2);world.Stream(new(0,0,-230),Vector3.Zero);await Frames();
            var art=Inspect(world,parts,direct);
            Batch(oldBatch,world.TerraceQaBatch);
            Need(oldShape.SequenceEqual(Shapes(Terrace(world)))&&courtShape.SequenceEqual(Shapes(Court(world)))&&
                owners.Equals(RitualOwners(world)),"actual original terrain, slope and all deck/pier/court shapes and ritual owners");
            var next=Rays();
            Need(rays.Length==21&&next.Length==rays.Length&&rays.Zip(next).All(r=>r.First.At.DistanceTo(r.Second.At)<.003f&&
                r.First.Normal.DistanceTo(r.Second.Normal)<.003f),"actual 21 contact rays matched");
            var after=await Paths();
            Need(routes.Length==10&&after.Length==routes.Length&&routes.Zip(after).All(r=>r.First.DistanceTo(r.Second)<.025f),
                "actual paired ground ascents/descents and six flight/collision routes");
            ulong deckId=art.Deck.Mesh!.GetInstanceId(),stepId=art.Step.Mesh!.GetInstanceId();
            world.Stream(new(640,0,512),Vector3.Zero);await Frames(6);
            Need(!GodotObject.IsInstanceValid(art.Deck)&&!GodotObject.IsInstanceValid(art.Step),"original streamed retirement");
            world.Stream(new(0,0,-230),Vector3.Zero);await Frames(6);
            var again=Inspect(world,parts,direct);Batch(oldBatch,world.TerraceQaBatch);
            Need(deckId==again.Deck.Mesh!.GetInstanceId()&&stepId==again.Step.Mesh!.GetInstanceId()&&oldShape.SequenceEqual(Shapes(Terrace(world)))&&
                courtShape.SequenceEqual(Shapes(Court(world)))&&owners.Equals(RitualOwners(world)),"cached surfaces and exact physical/ritual replay");
            GD.Print("PASS Las Noches rear terraces: actual 2 closed stair shells, 8 sculpted piers, 21 rays, 4 grounded routes both inclines, 6 flight/obstruction routes, exact glows/ritual/streamed lifetime. No GPU assertion.");
            await Retire(world);GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{NochesTerraceArt.Enabled=prior;}
    }
}
