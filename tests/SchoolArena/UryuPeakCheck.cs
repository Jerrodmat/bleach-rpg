// Test-only fixture, copied into disposable native game assembly.
using Godot;
namespace Adventure;

public partial class UryuPeakCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            int cases=0;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Athletic,Look.Lean,Look.Broad})
            {
                var actor=new Actor(this,2,"Uryu Peak QA",look:Look.Portrait(2,female).Style with {Build=build});
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                try
                {
                    var school=SchoolCatalog.Routes[2].Single(s=>s.Name=="Polar Shift");
                    int index=Array.IndexOf(SchoolCatalog.Routes[2],school);
                    var baseForm=new ReleaseVisual(2,school.Motif,school.Pattern,0,index);
                    var upper=actor.Rig.UpperBodyPivot;
                    var head=upper.GetNode<Node3D>("head_pivot");
                    var socket=actor.Rig.WeaponSocket;
                    var strings=socket.FindChildren("*","MeshInstance3D",true,false)
                        .Cast<MeshInstance3D>().Where(n=>actor.BowString(n)).ToArray();
                    if(strings.Length!=2)throw new Exception("Bow strings were replaced");
                    string[] names=["Canon_Uryu_LeftWing","Canon_Uryu_RightWing","Canon_Uryu_StarRing"];
                    Node3D[] parents=[upper,upper,head];
                    int upperCount=upper.GetChildCount(),headCount=head.GetChildCount();
                    void Absent()
                    {
                        for(int i=0;i<names.Length;i++)
                            if(parents[i].HasNode(names[i]))throw new Exception("Uryu peak leaked into "+names[i]);
                    }
                    MeshInstance3D[] Check()
                    {
                        if(upper.GetChildCount()!=upperCount+2||head.GetChildCount()!=headCount+1)
                            throw new Exception("Peak release does not own exactly two wings and one halo");
                        var all=new MeshInstance3D[3];
                        for(int i=0;i<all.Length;i++)
                        {
                            var part=parents[i].GetNodeOrNull<MeshInstance3D>(names[i]);
                            if(part==null||part.Mesh==null||part.GetParent()!=parents[i]||
                                !part.GlobalTransform.IsEqualApprox(parents[i].GlobalTransform*part.Transform))
                                throw new Exception("Joint attachment mismatch "+names[i]);
                            var verts=part.Mesh.GetFaces();
                            if(verts.Length<140||verts.Length>260||verts.Any(v=>!float.IsFinite(v.X+v.Y+v.Z)))
                                throw new Exception("Vertex budget "+names[i]+" "+verts.Length);
                            if(i==2)
                            {
                                if(verts.Length!=240||verts.Any(v=>Mathf.Abs(v.Y)>.023f||
                                    new Vector2(v.X,v.Z).Length()<.20f||new Vector2(v.X,v.Z).Length()>.391f)||
                                    !part.Position.IsEqualApprox(new Vector3(0,.48f,.015f)))
                                    throw new Exception("Star ring lost its hole / overhead anchor");
                            }
                            else
                            {
                                int side=i==0?-1:1;
                                if(verts.Any(v=>side*v.X<-.06f||side*v.X>1.60f||v.Y<-.70f||
                                    v.Y>1.02f||v.Z<-.06f||v.Z>.32f) ||
                                   !verts.Any(v=>side*v.X>1.45f)||!verts.Any(v=>v.Y>.90f)||
                                   !part.Position.IsEqualApprox(new Vector3(side*.17f,.50f,.225f)))
                                    throw new Exception("Wing silhouette or root attachment changed "+names[i]);
                            }
                            if(!float.IsFinite(part.Scale.X)||part.Scale.X<=0||part.Scale.X>1.12f)
                                throw new Exception("Release scale invalid");
                            all[i]=part;
                        }
                        return all;
                    }
                    void CheckBow()
                    {
                        float scale=actor.RegaliaFx!.BowScale;
                        if(scale<.20f)return;
                        var negative=socket.ToGlobal(new Vector3(0,-.816f,.118f)*scale);
                        var positive=socket.ToGlobal(new Vector3(0,.816f,.118f)*scale);
                        bool Endpoint(MeshInstance3D s,Vector3 target)
                        {
                            var tr=s.GlobalTransform;
                            return (tr.Origin+tr.Basis.Y*.5f).DistanceTo(target)<.005f ||
                                   (tr.Origin-tr.Basis.Y*.5f).DistanceTo(target)<.005f;
                        }
                        if(strings.Any(s=>!s.Visible)||!strings.Any(s=>Endpoint(s,negative))||
                            !strings.Any(s=>Endpoint(s,positive)))
                            throw new Exception("Bowstring solver no longer aligns with original nocks");
                    }
                    actor.WearRelease(baseForm,.5f);Absent();actor.ClearRelease();
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    actor.WearRelease(baseForm with {FinalForm=true},.5f);Absent();actor.ClearRelease();
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    var peak=baseForm with {Vollstandig=true};
                    actor.WearRelease(peak,0);
                    var initial=Check();
                    if(initial.Any(m=>m.Scale.X>=.01f))throw new Exception("Peak did not gather first");
                    var prev=initial[1].Rotation;
                    bool motion=false;
                    for(int i=1;i<=72;i++)
                    {
                        float t=i/60f;
                        actor.Root.Position=new(3.2f*t,.2f*Mathf.Sin(t*4),-2.2f*t);
                        actor.Root.Rotation=Vector3.Up*(1.3f*t);
                        actor.LocalMotion=new(2,0,-4);
                        actor.InAir=i>42&&i<58;
                        actor.VerticalSpeed=actor.InAir?2:0;
                        if(i==21)actor.BeginStrike(3);
                        actor.AdvanceRelease(1f/60f);
                        actor.Pose(t,1f/60f,true,i>35&&i<42);
                        var now=Check();
                        if(!now.SequenceEqual(initial))throw new Exception("Peak regenerated meshes every frame");
                        motion|=prev.DistanceTo(initial[1].Rotation)>.03f;
                        CheckBow();
                    }
                    if(!motion||initial.Any(n=>Mathf.Abs(n.Scale.X-1f)>.015f))
                        throw new Exception("Peak failed to open/articulate");
                    actor.RegaliaFx!.Change(.65f);
                    var changed=Check();
                    if(initial.Any(n=>!n.IsQueuedForDeletion())||initial.SequenceEqual(changed))
                        throw new Exception("Peak resculpt leaked");
                    actor.WearRelease(peak,.70f);
                    var rewear=Check();
                    if(changed.Any(n=>!n.IsQueuedForDeletion())||rewear.SequenceEqual(changed))
                        throw new Exception("Peak rewear leaked");
                    actor.RegaliaFx!.Fold();actor.AdvanceRelease(1);
                    Absent();
                    if(actor.RegaliaFx!=null||upper.GetChildCount()!=upperCount||head.GetChildCount()!=headCount)
                        throw new Exception("Fold failed to restore original joint roster");
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    if(initial.Concat(changed).Concat(rewear).Any(n=>GodotObject.IsInstanceValid(n)))
                        throw new Exception("Obsolete peak geometry still lives");
                    actor.WearRelease(baseForm,.5f);Absent();actor.ClearRelease();
                    int royal=Array.FindIndex(SchoolCatalog.Routes[2],s=>s.Name=="Forked Future");
                    actor.WearRelease(new ReleaseVisual(2,Motif.Star,Pattern.Duel,0,royal,Vollstandig:true),.5f);
                    Absent();actor.ClearRelease();
                    cases++;
                    GD.Print($"URYU PEAK PASS female={female} build={build}");
                }
                finally
                {
                    actor.Root.QueueFree();
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                }
            }
            GD.Print($"URYU PEAK COMPLETE {cases} wings, halo, bow nocks and cleanup checks");
            GetTree().Quit(cases==6?0:1);
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
