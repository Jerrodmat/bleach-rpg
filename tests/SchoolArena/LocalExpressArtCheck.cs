using Godot;
using System.IO;

namespace Adventure;

public partial class WorldArt
{
    // QA-only observer of the existing payload, immediately before the old
    // Flush submits all groups. Never claim Dummy renderer readback.
    internal (Transform3D Pose,Color Tint)[][] ExpressQaGroups{get;private set;}=[];
    partial void ExpressArtSubmittedForQa(List<(Transform3D Pose,Color Tint)>[] groups)
        =>ExpressQaGroups=groups.Select(g=>g.ToArray()).ToArray();
}

public partial class LocalExpressArtCheck:Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new Exception("LocalExpress art: "+why);}
    async Task Frames(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    async Task Retire(WorldArt w)
    {
        foreach(var p in w.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>())
        {p.Stop();p.Stream=null;}
        foreach(var p in w.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>())
        {p.Stop();p.Stream=null;}
        ulong began=Time.GetTicksMsec();int n=0;
        do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
        while(n<4||Time.GetTicksMsec()-began<250);
        w.QueueFree();await Frames(6);
    }
    static AnimatableBody3D Train(WorldArt w)=>w.GetNode<AnimatableBody3D>("LocalExpress");
    static (Transform3D,Vector3,bool,uint,uint) Physical(WorldArt w)
    {
        var train=Train(w);var body=train.GetChildren().OfType<CollisionShape3D>().Single();
        Need(body.Shape is BoxShape3D&&body.Position==new Vector3(0,1.93f,0)&&
            ((BoxShape3D)body.Shape).Size==new Vector3(3.21f,3.19f,55.8f)&&!body.Disabled,
            "actual exact sole original moving roof collider");
        return(body.Transform,((BoxShape3D)body.Shape).Size,body.Disabled,train.CollisionLayer,train.CollisionMask);
    }
    static int Parts(AnimatableBody3D t)=>t.GetChildren().OfType<MultiMeshInstance3D>().Sum(n=>n.Multimesh.InstanceCount);
    static ((int Count,string Code)[] Groups,int Parts) NativeBatches(AnimatableBody3D train)
    {
        var groups=train.GetChildren().OfType<MultiMeshInstance3D>().Select(n=>
        {
            Need(n.Multimesh.UseColors&&n.Multimesh.Mesh is PrimitiveMesh,"actual original colored native batching");
            var p=(PrimitiveMesh)n.Multimesh.Mesh;
            string code=p.Material is ShaderMaterial shader?shader.Shader.Code:p.Material?.GetClass().ToString()??"";
            return(n.Multimesh.InstanceCount,code);
        }).ToArray();
        Need(groups.Length==3&&groups.Any(x=>x.InstanceCount==8)&&groups.Any(x=>x.InstanceCount==72),
            "actual existing eight headlamps and seventy-two glazing native instances");
        return(groups,Parts(train));
    }
    static void Submission((Transform3D Pose,Color Tint)[][] old,(Transform3D Pose,Color Tint)[][] now)
    {
        Need(old.Length==10&&now.Length==10&&old[0].Length==216&&now[0].Length==168&&
            old[7].Length==8&&old[8].Length==72&&old[7].SequenceEqual(now[7])&&old[8].SequenceEqual(now[8])&&
            Enumerable.Range(1,9).All(i=>old[i].SequenceEqual(now[i])),
            "exact original old mesh submit data for all glazing/headlamps, minus48 shell pieces");
        int k=0,omitted=0;
        foreach(var p in old[0])
        {
            if(k<now[0].Length&&p==now[0][k])k++;else omitted++;
        }
        Need(k==168&&omitted==48,"exact actual same ordered side doors/window trim,48 removed carriage shell pieces");
        var expected=new List<(Transform3D,Color)>();
        void P(Vector3 at,Vector3 size,string col)=>expected.Add((new Transform3D(Basis.FromScale(size),at),new Color(col).SrgbToLinear()));
        for(int i=0;i<4;i++)
        {
            float z=14*(i-1.5f);
            foreach(int s in new[]{-1,1})
            {
                for(int l=-4;l<=4;l++)
                {
                    bool door=l%3==0;
                    P(new(s*1.596f,door?1.92f:2.24f,z+l*1.47f),new(.06f,door?2.51f:1.2f,1.32f),door?"778b96":"233b54");
                    P(new(s*1.658f,2.67f,z+l*1.47f),new(.02f,.14f,1.14f),"aacdd2");
                    if(door)P(new(s*1.66f,1.92f,z+l*1.47f),new(.03f,2.49f,.04f),"242338");
                }
            }
        }
        Need(expected.SequenceEqual(now[0]),"actual native CPU submit of all authored side doors and trim matches original positions/colors");
    }
    static MeshInstance3D Sculpt(WorldArt w)
    {
        var a=Train(w).GetNode<MeshInstance3D>("LocalExpressCarriages");
        Need(a.Position==Vector3.Zero&&a.Mesh is ArrayMesh&&a.Mesh.GetSurfaceCount()==1&&
            a.MaterialOverride is StandardMaterial3D m&&m.VertexColorUseAsAlbedo&&!m.EmissionEnabled&&
            a.GetChildren().Count==0,"actual one original cached local train surface");
        using var ar=a.Mesh.SurfaceGetArrays(0);var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var t=ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array();var n=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var c=ar[(int)Mesh.ArrayType.Color].AsColorArray();
        Need(v.Length==3680*3&&v.Length==t.Length&&v.Length==n.Length&&v.Length==c.Length&&c.Distinct().Count()>15,
            $"actual native train mesh geometry vertices={v.Length}, tris={v.Length/3}, tags={t.Length}, normals={n.Length}, colors={c.Length}/{c.Distinct().Count()}");
        Need(Mathf.Abs(v.Min(p=>p.Y)-.07f)<.003f&&Mathf.Abs(v.Max(p=>p.Y)-3.816f)<.003f&&
            v.Max(p=>Mathf.Abs(p.X))<1.62f&&v.Max(p=>Mathf.Abs(p.Z))<27.98f&&v.Max(p=>Mathf.Abs(p.Z))>27.9f,
            "actual complete train remains within authored visual gauge and machinery envelope");
        for(int i=0;i<v.Length;i+=3)Need((v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(n[i])<-.98f,
            "actual clockwise dimensional carriage winding");
        for(int i=0;i<4;i++)
        {
            bool outer=i==0||i==3;
            Need(t.Count(q=>q==new Vector2(0,i))==144*3&&t.Count(q=>q==new Vector2(1,i))==48*3&&
                t.Count(q=>q==new Vector2(2,i))==32*3&&t.Count(q=>q==new Vector2(3,i))==32*3&&
                t.Count(q=>q==new Vector2(4,i))==64*3&&t.Count(q=>q==new Vector2(5,i))==384*3&&
                t.Count(q=>q==new Vector2(6,i))==(outer?16:0)*3&&t.Count(q=>q==new Vector2(7,i))==(outer?14:0)*3&&
                t.Count(q=>q==new Vector2(8,i))==(outer?34:68)*3&&t.Count(q=>q==new Vector2(9,i))==128*3&&
                t.Count(q=>q==new Vector2(10,i))==22*3,
                $"actual carriage {i}: sculpt shell, wheel housings, outer cab/interior gangway distinction");
            var roof=v.Where((p,k)=>t[k]==new Vector2(0,i)&&Mathf.Abs(p.Y-3.525f)<.0001f).ToArray();
            float z=14*(i-1.5f);
            Need(roof.Length>=12&&roof.Min(p=>p.X)<=-1.49f&&roof.Max(p=>p.X)>=1.49f&&
                roof.Min(p=>p.Z)<z-6.8f&&roof.Max(p=>p.Z)>z+6.8f,
                "actual native broad flat roof riding surface at original physical height");
        }
        GD.Print($"LOCAL EXPRESS actual triangles={v.Length/3} span={a.Mesh.GetAabb().Size}");
        return a;
    }
    readonly record struct Hit(Vector3 At,Vector3 Normal);
    Hit RoofRay(AnimatableBody3D train,Vector3 p)
    {
        using var q=PhysicsRayQueryParameters3D.Create(p+Vector3.Up*4,p+Vector3.Down*4,1);
        using var r=GetWorld3D().DirectSpaceState.IntersectRay(q);
        Need(r.Count>0&&r["rid"].AsRid()==train.GetRid()&&Mathf.Abs(r["position"].AsVector3().Y-10.665f)<.035f,
            "actual old moving roof RID and boardable surface "+p);
        return new(r["position"].AsVector3(),r["normal"].AsVector3());
    }
    async Task<(Hit[],Vector3[],Vector3[])> Motion(WorldArt w)
    {
        var train=Train(w);w.TickTown(6,Vector3.Zero,false);await Frames();
        Need(train.Position.DistanceTo(new(48,7.14f,0))<.001f,"actual original timetable at t6");
        var rays=new List<Hit>();
        foreach(float x in new[]{-1.4f,0,1.4f})
        foreach(float z in new[]{-25f,-14f,0,14f,25f})
            rays.Add(RoofRay(train,new Vector3(48+x,10.665f,z)));
        var body=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
        body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
        AddChild(body);await Frames(3);var routes=new List<Vector3>();
        try
        {
            body.Position=new(48,10.785f,-24f);body.ResetPhysicsInterpolation();
            using(var hit=body.MoveAndCollide(Vector3.Back*48))
                Need(hit==null&&body.Position.DistanceTo(new(48,10.785f,24))<.003f,"actual clear original physical full-length roof lane");
            routes.Add(body.Position);
            body.Position=new(48,14,3);body.ResetPhysicsInterpolation();
            using(var hit=body.MoveAndCollide(Vector3.Down*5))
                Need(hit!=null&&hit.GetColliderRid()==train.GetRid()&&Mathf.Abs(body.Position.Y-10.665f)<.04f,
                    "actual full-size native capsule lands on train body");
            routes.Add(body.Position);
        }
        finally{body.QueueFree();await Frames(3);}
        var sites=new List<Vector3>{train.Position};
        w.TickTown(6+1f/60,Vector3.Zero,false);await Frames(3);
        Need(train.SyncToPhysics&&Mathf.Abs(train.Position.Z-23f/60)<.002f,
            "actual 23m/s timetable adjacent update without warp");sites.Add(train.Position);
        rays.Add(RoofRay(train,new(48,10.665f,train.Position.Z)));
        w.TickTown(6,new(48,0,760),false);await Frames(4);
        Need(!train.SyncToPhysics&&Mathf.Abs(train.Position.Z-768)<.003f,"actual old nearest-train wrap disables physics synchronization");
        sites.Add(train.Position);rays.Add(RoofRay(train,new(48,10.665f,768)));
        return(rays.ToArray(),routes.ToArray(),sites.ToArray());
    }
    public override async void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/local-express-art-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated LocalExpress art fixture.");GetTree().Quit(1);return;}
        bool prior=LocalExpressArt.Enabled;WorldArt? current=null;
        try
        {
            Need(prior==OS.GetCmdlineUserArgs().Contains("karakura-express-sculpt"),"actual literal opt-in default off");
            LocalExpressArt.Enabled=false;
            var old=new WorldArt();current=old;AddChild(old);old.Build(0);await Frames(5);
            var phys=Physical(old);var payload=old.ExpressQaGroups;var batch=NativeBatches(Train(old));
            Need(Train(old).GetNodeOrNull<Node3D>("LocalExpressCarriages")==null,"actual old train geometry");
            var motion=await Motion(old);await Retire(old);current=null;
            LocalExpressArt.Enabled=true;
            var w=new WorldArt();current=w;AddChild(w);w.Build(0);await Frames(5);
            var art=Sculpt(w);var newBatch=NativeBatches(Train(w));
            Need(phys==Physical(w)&&batch.Parts-newBatch.Parts==48&&
                batch.Groups.Zip(newBatch.Groups).All(pair=>pair.First.Code==pair.Second.Code)&&
                Train(w).GetChildren().OfType<MeshInstance3D>().Count()==1,
                "actual identical collision/masks/material programs:48 old primitives replaced by one authored mesh");
            Submission(payload,w.ExpressQaGroups);
            var next=await Motion(w);
            Need(motion.Item1.Zip(next.Item1).All(p=>p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f)&&
                motion.Item2.Zip(next.Item2).All(p=>p.First.DistanceTo(p.Second)<.003f)&&motion.Item3.SequenceEqual(next.Item3)&&
                art.GetParent()==Train(w)&&art.Position==Vector3.Zero&&art.GlobalPosition==Train(w).GlobalPosition,
                "actual old/new 17 train roof physics rays, two native body routes, speed/wrap and moving-local art parity");
            var mesh=art.Mesh;await Retire(w);current=null;
            var again=new WorldArt();current=again;AddChild(again);again.Build(0);await Frames(5);
            Need(Sculpt(again).Mesh==mesh&&Physical(again)==phys,"actual original train cache on new realm build");
            await Retire(again);current=null;
            GD.Print("LOCAL EXPRESS ART PASS · actual four sculpted cars and two cabs, exact glazing/lamps/doors submit, unchanged collision/17 rays/2 routes and 23m/s/wrap. Full actual rider/course check separate.");
            GetTree().Quit();
        }
        catch(Exception e){if(GodotObject.IsInstanceValid(current))await Retire(current!);GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{LocalExpressArt.Enabled=prior;}
    }
}
