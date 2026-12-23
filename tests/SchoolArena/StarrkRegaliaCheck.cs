using Godot;
using System.IO;

namespace Adventure;

// Fixture-only reads of the genuine existing hand/trace state, available on
// baseline too. No change to motion, timings, visual code, or player save.
internal sealed partial class Actor
{
    internal float StarrkCheckRealGrip=>useSkeleton?limbs[0].Grip:1f;
    internal bool StarrkCheckActualTrace(out Vector3 tip)
    {
        tip=default;
        if(edges.Count==0||Mathf.Abs(edges[^1].Stamp-trailTime)>.001f)return false;
        tip=edges[^1].Tip;return true;
    }
}

public partial class StarrkRegaliaCheck : Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
    async Task Frame()=>await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
    public override async void _Ready()
    {
        try
        {
            string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/starrk-regalia-test"));
            Need(DisplayServer.GetName()=="headless"&&Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"Use isolated Starrk test");
            bool baseline=OS.GetCmdlineUserArgs().Contains("--starrk-regalia-old");
            string file=ProjectSettings.GlobalizePath("user://starrk.json");
            File.WriteAllText(file,"{\"Route\":5,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            var j=Journey.Load(file);int index=Array.FindIndex(j.Schools,s=>s.Name=="Wolf Arsenal");
            Need(index>=0&&j.ResurreccionUnlocked&&j.SegundaEtapa&&j.Study(index)&&j.Save(file),"Actual earned Los Lobos school");
            byte[] saved=File.ReadAllBytes(file);j=Journey.Load(file);
            var school=j.ActiveSchool!;
            Need(school.Title=="Los Lobos"&&school.Starter.Name=="Fang Volley"&&school.Finale.Name=="Pack Salvo",
                "Stable actual Los Lobos identities");
            int count=0,bonesCount=0,traceCount=0;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var a=new Actor(this,5,"Los Lobos Rig QA",look:Look.Portrait(5,female).Style with{Build=build});
                try
                {
                    var socket=a.Rig.WeaponSocket;var torso=a.Rig.UpperBodyPivot;
                    var bones=a.Rig.VisualRoot.GetNodeOrNull<Skeleton3D>("DeformRig");
                    var leftParent=(Node3D?)bones??a.SegundaForearm(0);
                    var oldSocket=socket.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                    var oldLeft=leftParent.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                    var oldRoot=a.Root.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                    var oldScales=new[]{socket.Scale,torso.Scale,a.Root.Scale,leftParent.Scale};
                    var oldLayers=socket.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
                        .ToDictionary(m=>m,m=>m.Layers);
                    bool oldVis=socket.Visible;
                    float t=0;
                    async Task Pose(bool moving=false,bool guard=false)
                    {a.AdvanceRelease(1/60f);a.Pose(t+=1/60f,1/60f,moving,guard);await Frame();}
                    foreach(bool peak in new[]{false,true})
                    {
                        var state=new ReleaseState();state.Land(true,false,false,false);
                        Need(state.Start(j)&&state.Remaining==12f,"Original Resurreccion stage and lifetime");
                        if(peak)Need(state.Advance(j)&&state.Segunda&&state.Remaining==12f,"Original Segunda stage and lifetime");
                        var visual=new ReleaseVisual(5,school.Motif,school.Pattern,(int)j.Aspect,index,Segunda:state.Segunda);
                        Need(visual.At(0)==(peak?Manifestation.Segunda:Manifestation.Resurreccion)&&
                            ReleaseVisual.Read(5,visual.Flags(.7f),out _)==visual,"Original party/school manifestation flags");
                        a.WearRelease(visual,0);await Frame();
                        var manifest=a.Root.GetNode<Node3D>("Manifestation");
                        var weapon=socket.GetNode<Node3D>("SpiritEdge");
                        var palm=a.Root.FindChild("StarrkLeftPalm",true,false) as Node3D;
                        if(baseline)
                        {
                            Need(palm==null&&weapon.GetChildCount()==1&&manifest.GetChildCount()==4,
                                "Actual old root-floating second prop and single right owner");
                            for(int n=0;n<60;n++)await Pose();
                            var floating=manifest.GetChildren().OfType<MeshInstance3D>().Where(m=>
                                m.Position.DistanceTo(new Vector3(-.78f,1.04f,-.13f))<.15f).ToArray();
                            Need(floating.Length==1&&floating[0].GetParent()==manifest,"Actual old floating companion far from native pivot");
                            GD.Print($"STARRK OLD actual floating companion {floating[0].Position}, peak={peak}");
                            a.ClearRelease();await Frame();count++;continue;
                        }
                        Need(palm!=null&&palm.GetParent()==leftParent&&weapon.GetChildCount()==1&&manifest.GetChildCount()==3,
                            "Only physically held right/left props, no root-floating duplicate");
                        int hand=bones?.FindBone("LeftHand")??-1;
                        if(bones!=null)
                        {
                            Need(palm is BoneAttachment3D b&&b.BoneIdx==hand&&hand>=0&&!b.OverridePose,
                                "Actual native LeftHand attachment");
                            bonesCount++;
                        }
                        var right=weapon.GetNode<MeshInstance3D>("Canon_StarrkRight");
                        var left=palm!.GetNode<MeshInstance3D>("Canon_StarrkLeft");
                        Need(left.Scale.Y<.01f&&right.GetParent()==weapon&&left.GetParent()==palm,
                            "Actual left/right existing regalia gather");
                        var rf=right.Mesh!.GetFaces();var lf=left.Mesh!.GetFaces();
                        var box=right.GetAabb();
                        float growth=peak?1.22f:1;
                        Need(rf.Length==960&&lf.SequenceEqual(rf)&&rf.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&
                            box.Size.Y>.886f*growth&&box.Size.Y<.895f*growth&&box.Size.X>.22f*growth&&
                            box.Size.Z>.17f*growth,"Two genuine matching dimensional spectral silhouettes");
                        for(int f=0;f<60;f++)await Pose();
                        float extentRatio=left.GlobalBasis.Y.Length()/right.GlobalBasis.Y.Length();
                        Need(left.IsVisibleInTree()&&right.IsVisibleInTree()&&extentRatio>.65f&&extentRatio<1.45f&&
                            a.StarrkCheckRealGrip>.92f,"Both actual held props and native left fingers at full stage");
                        void Attachment()
                        {
                            Need(left.GlobalTransform.IsEqualApprox(palm.GlobalTransform*left.Transform)&&
                                right.GlobalTransform.IsEqualApprox(weapon.GlobalTransform*right.Transform),"Actual held prop visually detached");
                            if(bones!=null)
                            {
                                var goal=bones.GlobalTransform*bones.GetBoneGlobalPose(hand);
                                Need(palm.GlobalPosition.DistanceTo(goal.Origin)<.004f&&palm.GlobalBasis.IsEqualApprox(goal.Basis),
                                    "Left actual hand bone transform lag");
                            }
                        }
                        Attachment();
                        var start=a.Root.ToLocal(left.GlobalPosition);float travel=0;
                        a.LocalMotion=new(2,0,-3);
                        for(int n=0;n<14;n++){await Pose(true);Attachment();travel=Mathf.Max(travel,a.Root.ToLocal(left.GlobalPosition).DistanceTo(start));}
                        a.LocalMotion=Vector3.Zero;a.InAir=true;a.Root.Position+=Vector3.Up*.6f;
                        for(int n=0;n<12;n++){await Pose();Attachment();}
                        a.InAir=false;
                        a.BeginStrike(3);int sampled=0;
                        for(int f=0;f<38;f++)
                        {
                            await Pose();Attachment();travel=Mathf.Max(travel,a.Root.ToLocal(left.GlobalPosition).DistanceTo(start));
                            if(a.StarrkCheckActualTrace(out var trace))
                            {
                                Need(trace.DistanceTo(right.ToGlobal(new(.075f*growth,.719f*growth,0)))<.004f,
                                    "Actual current melee trace exactly follows held shape, not phantom sword tip");
                                sampled++;
                            }
                        }
                        Need(sampled>0&&travel>.035f,
                            "Actual stance and melee use moving held prop");
                        traceCount+=sampled;
                        a.CancelStrike();
                        // Ordinary core palm retains original hands and pose,
                        // only the held left object tucks while actually open.
                        a.Skill=1;a.Swing=.34f;bool tucked=false;float minGrip=1f;
                        for(int f=0;f<14;f++){await Pose();tucked|=!left.Visible;minGrip=Mathf.Min(minGrip,a.StarrkCheckRealGrip);}
                        Need(tucked&&right.Visible&&(bones==null||minGrip<.8f),
                            "Ordinary core palm pose closes no fake left grip");
                        a.CancelStrike();
                        for(int n=0;n<10;n++)await Pose(guard:true);
                        Need(left.Visible&&right.Visible,"Actual two-held guard returned");
                        a.RegaliaFx!.Change(.65f);
                        Need(palm.IsQueuedForDeletion()&&right.IsQueuedForDeletion()&&
                            leftParent.GetChildCount()==oldLeft.Count+1,"Only one current left-hand owner on same-frame refit");
                        await Frame();var newPalm=a.Root.FindChild("StarrkLeftPalm",true,false);
                        Need(newPalm!=null&&!GodotObject.IsInstanceValid(palm)&&!GodotObject.IsInstanceValid(right),
                            "Old pair detached on actual resculpt");
                        a.RegaliaFx!.Fold();a.AdvanceRelease(1);await Frame();await Frame();
                        Need(a.RegaliaFx==null&&!GodotObject.IsInstanceValid(newPalm)&&
                            oldSocket.SetEquals(socket.GetChildren().Select(n=>n.GetInstanceId()))&&
                            oldLeft.SetEquals(leftParent.GetChildren().Select(n=>n.GetInstanceId()))&&
                            oldRoot.SetEquals(a.Root.GetChildren().Where(n=>oldRoot.Contains(n.GetInstanceId())||
                                n is not MeshInstance3D {Mesh:ImmediateMesh}).Select(n=>n.GetInstanceId()))&&
                            oldScales.SequenceEqual(new[]{socket.Scale,torso.Scale,a.Root.Scale,leftParent.Scale})&&
                            oldLayers.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Layers==p.Value)&&socket.Visible==oldVis,
                            "Actual fold restores rig / original gear, no held owner leaks");
                        count++;
                    }
                }
                finally{a.Root.QueueFree();await Frame();}
            }
            Need(count==12&&(baseline||traceCount>12&&(OS.GetCmdlineUserArgs().Contains("--classic-models")?bonesCount==0:bonesCount==12))&&
                File.ReadAllBytes(file).SequenceEqual(saved),"All actual builds, stages, attachments and save unchanged");
            GD.Print($"STARRK REGALIA COMPLETE {count} actual stages, native hands={bonesCount}, true held trace samples={traceCount}, baseline={baseline}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
