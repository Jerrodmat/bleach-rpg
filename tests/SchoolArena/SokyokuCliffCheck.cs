using Godot;
using System;
using System.Linq;

namespace Adventure;

public partial class SokyokuCliffCheck : Node3D
{
    private static void Check(bool pass,string message)
    {
        if(!pass)throw new InvalidOperationException(message);
    }

    private readonly record struct Hit(bool Found,Vector3 At,Vector3 Normal,ulong ShapeNode);
    private Hit Cast(Vector3 from,Vector3 to)
    {
        using var q=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var result=GetWorld3D().DirectSpaceState.IntersectRay(q);
        if(result.Count==0)return default;
        var body=result["collider"].AsGodotObject() as CollisionObject3D
            ?? throw new InvalidOperationException("Unexpected ray collider");
        int shape=result["shape"].AsInt32();
        var node=body.ShapeOwnerGetOwner(body.ShapeFindOwner(shape));
        return new(true,result["position"].AsVector3(),result["normal"].AsVector3(),node.GetInstanceId());
    }

    public override async void _Ready()
    {
        try
        {
            var world=new WorldArt();
            AddChild(world);
            world.Build(1);
            world.Stream(new Vector3(0,0,-90),Vector3.Zero);
            for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            var hill=world.GetNode<StaticBody3D>("Block_0_-1");
            CollisionShape3D[] HillShapes()=>hill.GetChildren().OfType<CollisionShape3D>().ToArray();
            CollisionShape3D BoxAt(Vector3 p,Vector3 size)=>HillShapes().Single(n=>
                n.Position.IsEqualApprox(p)&&n.Shape is BoxShape3D b&&b.Size.IsEqualApprox(size));
            var baseBox=BoxAt(new(-35,8.74f,-104),new(23.8f,17.48f,23.8f));
            var capBox=BoxAt(new(-35,17.66f,-104),new(24.91f,.68f,24.91f));
            var pole=BoxAt(new(-29,31,-109),new(1.92f,26,2.21f));
            var stair=HillShapes().Single(n=>n.Shape is BoxShape3D b&&
                b.Size.IsEqualApprox(new(4.44f,.24f,Mathf.Sqrt(28*28+18*18))));
            var crosspiece=BoxAt(new(-35,39,-109),new(18,1.7f,2.3f));
            Check(crosspiece.Shape!=null,"Scaffold crosspiece missing");
            Check(Mathf.Abs(stair.Position.X+49.2f)<.001f,"Ascent moved");

            MultiMeshInstance3D[] Batches()=>world.FindChildren("*","MultiMeshInstance3D",true,false)
                .OfType<MultiMeshInstance3D>().Where(n=>n.Multimesh!=null&&!n.IsQueuedForDeletion())
                .OrderBy(n=>n.GetInstanceId()).ToArray();
            ShaderMaterial[] Finishes(MultiMeshInstance3D[] nodes)=>nodes
                .Select(n=> (n.Multimesh?.Mesh as PrimitiveMesh)?.Material as ShaderMaterial)
                .Where(m=>m!=null&&m.Shader.Code.Contains("sokyoku_cliff_art")).Cast<ShaderMaterial>()
                .DistinctBy(m=>m.GetInstanceId()).ToArray();
            var all=Finishes(Batches());
            var material=all.Single(m=>m.GetShaderParameter("kind").AsInt32()==0);
            Check(Finishes(hill.GetChildren().OfType<MultiMeshInstance3D>().ToArray())
                .Contains(material),"Existing landmark stone batch missing");
            Check(material.GetShaderParameter("sokyoku_cliff_art").AsBool(),"Default cliff material disabled");
            Check(all.Where(m=>m!=material).All(m=>!m.GetShaderParameter("sokyoku_cliff_art").AsBool()),
                "Roof / column / window material unexpectedly opted in");
            Check(material.Shader.Code.Contains("kind==0 && top<.5 && extent.y>15.5 && extent.y<17.6") &&
                material.Shader.Code.Contains("world.x>-48. && world.x<-22. && world.z>-117. && world.z<-90."),
                "Cliff selector unbounded");
            Check(!material.Shader.Code.Contains("VERTEX +=")&&!material.Shader.Code.Contains("VERTEX=")&&
                !material.Shader.Code.Contains("POSITION="),"Unexpected spatial displacement");

            var quest=RealmVisits.For(1)[1].Point;
            Check(quest.IsEqualApprox(new(-35,0,-88)),"Sokyoku quest position changed");
            // Actual three stair points, approach floor, top of main platform,
            // front/east base contact, timber post and clear central path.
            var rays=new (Vector3 From,Vector3 To)[]
            {
                (quest+Vector3.Up*1.2f,quest-Vector3.Up*2),
                (new(-49.2f,9,-81),new(-49.2f,-2,-81)),
                (new(-49.2f,14,-90),new(-49.2f,-2,-90)),
                (new(-49.2f,20,-100),new(-49.2f,-2,-100)),
                (new(-35,24,-104),new(-35,-2,-104)),
                (new(-35,8,-89),new(-35,8,-108)),
                (new(-19,8,-104),new(-35,8,-104)),
                (new(-29,29,-105),new(-29,29,-112)),
                (new(-35,1.2f,-83),new(-35,1.2f,-89))
            };

            (ulong,ulong,ulong,int,Transform3D,bool)[] BatchSnapshot()=>Batches()
                .Select(n=>(n.GetInstanceId(),n.Multimesh!.GetInstanceId(),
                    n.Multimesh!.Mesh!.GetInstanceId(),n.Multimesh!.InstanceCount,
                    n.GlobalTransform,n.Visible)).ToArray();
            (ulong,ulong,Transform3D,bool)[] Shapes()=>world.FindChildren("*","CollisionShape3D",true,false)
                .OfType<CollisionShape3D>().Where(n=>n.Shape!=null&&!n.IsQueuedForDeletion())
                .OrderBy(n=>n.GetInstanceId()).Select(n=>(n.GetInstanceId(),n.Shape!.GetInstanceId(),
                    n.GlobalTransform,n.Disabled)).ToArray();
            (ulong,ulong,ulong,Transform3D,bool)[] Meshes()=>world.FindChildren("*","MeshInstance3D",true,false)
                .OfType<MeshInstance3D>().Where(n=>n.Mesh!=null&&!n.IsQueuedForDeletion())
                .OrderBy(n=>n.GetInstanceId()).Select(n=>(n.GetInstanceId(),n.Mesh!.GetInstanceId(),
                    n.MaterialOverride?.GetInstanceId()??0UL,n.GlobalTransform,n.Visible)).ToArray();

            var oldBatches=BatchSnapshot();var oldShapes=Shapes();var oldMeshes=Meshes();
            material.SetShaderParameter("sokyoku_cliff_art",false);
            await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            Check(!material.GetShaderParameter("sokyoku_cliff_art").AsBool(),"Baseline switch");
            var baseline=rays.Select(r=>Cast(r.From,r.To)).ToArray();
            Check(baseline.Take(8).All(x=>x.Found)&&!baseline[8].Found,
                "Existing approach / platform / scaffold visibility geometry changed");
            Check(Mathf.Abs(baseline[0].At.Y)<.04f,"Existing quest ground grade");
            for(int i=1;i<=3;i++)
            {
                float y=18f*(-76f-rays[i].From.Z)/28f;
                Check(baseline[i].ShapeNode==stair.GetInstanceId()&&Mathf.Abs(baseline[i].At.Y-y)<.06f,
                    $"Existing walkable ascent sample {i}");
            }
            Check(baseline[4].ShapeNode==capBox.GetInstanceId()&&
                Mathf.Abs(baseline[4].At.Y-18)<.04f,"Actual top walkable cap");
            Check(baseline[5].ShapeNode==baseBox.GetInstanceId()&&
                baseline[6].ShapeNode==baseBox.GetInstanceId(),"Actual cliff contact");
            Check(baseline[7].ShapeNode==pole.GetInstanceId(),"Actual scaffold pole contact");

            material.SetShaderParameter("sokyoku_cliff_art",true);
            await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            Check(material.GetShaderParameter("sokyoku_cliff_art").AsBool(),"Candidate switch");
            var current=rays.Select(r=>Cast(r.From,r.To)).ToArray();
            Check(current.Select((r,i)=>r.Found==baseline[i].Found&&r.ShapeNode==baseline[i].ShapeNode&&
                r.At.IsEqualApprox(baseline[i].At)&&r.Normal.IsEqualApprox(baseline[i].Normal)).All(b=>b),
                "Visual material changed the collision rays");
            Check(oldBatches.SequenceEqual(BatchSnapshot())&&oldShapes.SequenceEqual(Shapes())&&
                oldMeshes.SequenceEqual(Meshes()),"World geometry identity changed");
            Check(quest.IsEqualApprox(RealmVisits.For(1)[1].Point),"Quest route changed");
            foreach(var p in world.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>())
            {p.Stop();p.Stream=null;}
            foreach(var p in world.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>())
            {p.Stop();p.Stream=null;}
            ulong began=Time.GetTicksMsec();int drainFrames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);drainFrames++;}
            while(drainFrames<4||Time.GetTicksMsec()-began<250);
            world.QueueFree();for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            GD.Print($"SOKYOKU CLIFF CHECK COMPLETE batches={oldBatches.Length} meshes={oldMeshes.Length} colliders={oldShapes.Length} rays=9 hits=8 clear=1");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
