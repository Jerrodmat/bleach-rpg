// Test-only native release fixture, no character saves.
using Godot;
namespace Adventure;

public partial class SegundaAnatomyCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            int cases=0;
            foreach(string key in new[]{"Dark Pinion","Black Antlers"})
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Athletic,Look.Lean,Look.Broad})
            {
                var actor=new Actor(this,5,"Segunda QA",look:Look.Portrait(5,female).Style with {Build=build});
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                try
                {
                    var school=SchoolCatalog.Routes[5].Single(s=>s.Name==key);
                    int index=Array.IndexOf(SchoolCatalog.Routes[5],school);
                    var visual=new ReleaseVisual(5,school.Motif,school.Pattern,0,index);
                    Node3D[] joints=[actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot"),
                        actor.SegundaForearm(0),actor.SegundaForearm(1),actor.SegundaShin(0),actor.SegundaShin(1)];
                    string[] names=["Canon_Segunda_Horns","Canon_Segunda_LeftForearm","Canon_Segunda_RightForearm",
                        "Canon_Segunda_LeftShin","Canon_Segunda_RightShin"];
                    int[] baseCounts=joints.Select(j=>j.GetChildCount()).ToArray();
                    void Absent()
                    {
                        for(int i=0;i<joints.Length;i++)
                            if(joints[i].HasNode(names[i])||joints[i].GetChildCount()!=baseCounts[i])
                                throw new Exception("Segunda anatomy leaked into another stage "+names[i]);
                    }
                    MeshInstance3D[] Check()
                    {
                        var meshes=new MeshInstance3D[5];
                        for(int i=0;i<joints.Length;i++)
                        {
                            var joint=joints[i];
                            var part=joint.GetNodeOrNull<MeshInstance3D>(names[i]);
                            if(part==null||part.GetParent()!=joint||part.Mesh==null||
                                joint.GetChildCount()!=baseCounts[i]+1)
                                throw new Exception("Segunda joint attachment missing/duplicated "+names[i]);
                            Vector3[] vertices=part.Mesh.GetFaces();
                            if(vertices.Length<45||vertices.Length>300)
                                throw new Exception("Segunda vertex budget "+names[i]+" "+vertices.Length);
                            foreach(var v in vertices)
                            {
                                if(!float.IsFinite(v.X+v.Y+v.Z))
                                    throw new Exception("Invalid cosmetic vertex");
                                if(i==0 && (Mathf.Abs(v.X)>.51f||Mathf.Abs(v.Z)>.22f||v.Y<.10f||v.Y>1.10f) ||
                                   i>0 && (Mathf.Abs(v.X)>.17f||Mathf.Abs(v.Z)>.20f||v.Y<-.30f||v.Y>.11f))
                                    throw new Exception($"Segunda contour bound {names[i]} {v}");
                            }
                            if(!part.Position.IsZeroApprox()||!part.Rotation.IsZeroApprox()||
                                !part.GlobalTransform.IsEqualApprox(joint.GlobalTransform*part.Transform))
                                throw new Exception("Segunda attachment detached in animation");
                            if(!float.IsFinite(part.Scale.X)||part.Scale.X<=0||part.Scale.X>1.12f)
                                throw new Exception("Segunda reveal scale");
                            meshes[i]=part;
                        }
                        return meshes;
                    }

                    actor.WearRelease(visual,0);Absent();
                    actor.WearRelease(visual with {Segunda=true},0);
                    var original=Check();
                    if(original.Any(n=>n.Scale.X>=.01f))throw new Exception("Unfold start incorrect");
                    for(int i=1;i<=60;i++)
                    {
                        float t=i/60f;
                        actor.Root.Position=new(3.6f*t,.22f*Mathf.Sin(t*4f),-t*2.4f);
                        actor.Root.Rotation=Vector3.Up*(1.5f*t);
                        actor.LocalMotion=new(2.2f,0,-4.3f);
                        actor.InAir=i>38 && i<49;
                        actor.VerticalSpeed=actor.InAir?2:0;
                        if(i==18)actor.BeginStrike(3);
                        actor.AdvanceRelease(1f/60f);
                        actor.Pose(t,1f/60f,true,i>27&&i<37);
                        if(!Check().SequenceEqual(original))throw new Exception("Resculpted per-frame geometry");
                    }
                    if(original.Any(n=>Mathf.Abs(n.Scale.X-1f)>.015f))
                        throw new Exception("Segunda failed to open");

                    actor.RegaliaFx!.Change(.65f);
                    var changed=Check();
                    if(original.Any(n=>!n.IsQueuedForDeletion())||changed.SequenceEqual(original))
                        throw new Exception("Segunda same-frame resculpt leak");
                    actor.WearRelease(visual with {Segunda=true},.75f);
                    var rewear=Check();
                    if(changed.Any(n=>!n.IsQueuedForDeletion())||rewear.SequenceEqual(changed))
                        throw new Exception("Segunda same-frame rewear leak");
                    actor.RegaliaFx!.Fold();
                    actor.AdvanceRelease(1);
                    Absent();
                    if(actor.RegaliaFx!=null)throw new Exception("Fold incomplete");
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    if(original.Concat(changed).Concat(rewear).Any(n=>GodotObject.IsInstanceValid(n)))
                        throw new Exception("Segunda obsolete mesh not freed");
                    actor.WearRelease(visual,.5f);Absent();actor.ClearRelease();
                    // Unrelated Arrancar stage must never borrow this anatomy.
                    int shark=Array.FindIndex(SchoolCatalog.Routes[5],s=>s.Name=="Flood Shark");
                    actor.WearRelease(new ReleaseVisual(5,Motif.Tide,Pattern.Weave,0,shark,Segunda:true),.5f);
                    Absent();actor.ClearRelease();
                    cases++;
                    GD.Print($"SEGUNDA ANATOMY PASS {key} female={female} build={build}");
                }
                finally
                {
                    actor.Root.QueueFree();
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                }
            }
            GD.Print($"SEGUNDA ANATOMY COMPLETE {cases} base-to-advanced joint and cleanup checks");
            GetTree().Quit(cases==12?0:1);
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
