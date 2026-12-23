using Godot;
using System.IO;

namespace Adventure;

internal sealed partial class Actor
{
    // Native test-only observer, no production timing changes.
    internal (Vector3 Hilt,Vector3 Tip)? PanteraFreshEdge=>edges.Count>0&&
        Mathf.Abs(edges[^1].Stamp-trailTime)<.0001f?(edges[^1].Hilt,edges[^1].Tip):null;
    internal bool PanteraTraceWindow=>attackAge>attackBeat.Contact-.085f&&attackAge<attackBeat.Contact+.08f;
    internal bool PanteraTrailCleared=>edges.Count==0&&twinEdges.Count==0;
}

public partial class PanteraHandsCheck : Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
    async Task Frame()=>await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
    public override async void _Ready()
    {
        try
        {
            string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/pantera-hands-test"));
            Need(DisplayServer.GetName()=="headless"&&Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"Use isolated Pantera test");
            string file=ProjectSettings.GlobalizePath("user://pantera.json");
            File.WriteAllText(file,"{\"Route\":5,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            var j=Journey.Load(file);Need(j.ReleaseUnlocked&&j.SegundaEtapa,"Existing progression gates");
            int count=0,nails=0,boneMounts=0,traces=0;float maxSpan=0;
            bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
            foreach(string key in new[]{"Blue Prowler","Sky Panther"})
            {
                bool darts=key=="Sky Panther";
                int index=Array.FindIndex(j.Schools,s=>s.Name==key);
                Need(index>=0&&j.Study(index)&&j.Save(file),"Actual saved school");j=Journey.Load(file);
                Need(j.ActiveSchool?.Name==key&&j.TechniqueName(11)==(darts?"Bone Dart":"Raking Leap")&&
                    j.TechniqueName(12)==(darts?"Spine Salvo":"Desgarrón"),"Existing skill identities");
                var old11=j.TechniqueFor(11);var old12=j.TechniqueFor(12);
                foreach(bool female in new[]{false,true})
                foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
                {
                    var actor=new Actor(this,5,"Pantera QA",look:Look.Portrait(5,female).Style with{Build=build});
                    try
                    {
                        var socket=actor.Rig.WeaponSocket;
                        var bones=actor.Rig.VisualRoot.GetNodeOrNull<Skeleton3D>("DeformRig");
                        int beforeSocket=socket.GetChildCount(),beforeBones=bones?.GetChildCount()??0;
                        var forearms=new[]{actor.SegundaForearm(0),actor.SegundaForearm(1)};
                        int[] beforeArms=forearms.Select(f=>f.GetChildCount()).ToArray();
                        float t=0;
                        async Task Pose(bool moving=false,bool guarding=false)
                        {
                            actor.AdvanceRelease(1/60f);actor.Pose(t+=1/60f,1/60f,moving,guarding);await Frame();
                        }
                        Node3D[] Mounts()=>actor.Root.FindChildren("PanteraClawMount_*","Node3D",true,false)
                            .OfType<Node3D>().Where(n=>!n.IsQueuedForDeletion()).ToArray();
                        foreach(bool peak in new[]{false,true})
                        {
                            var state=new ReleaseState();state.Land(true,false,false,false);
                            Need(state.Start(j)&&state.Remaining==12f,"Actual ordinary release");
                            if(peak)Need(state.Advance(j)&&state.Segunda&&state.Remaining==12f,"Existing advanced gate");
                            var school=j.ActiveSchool!;
                            var v=new ReleaseVisual(5,school.Motif,school.Pattern,(int)j.Aspect,index,Segunda:state.Segunda);
                            Need(ReleaseVisual.Read(5,v.Flags(.7f),out _)==v,"Original party release flags");
                            actor.WearRelease(v,0);await Frame();
                            var mounts=Mounts();var edge=socket.GetNode<Node3D>("SpiritEdge");
                            if(baseline)
                            {
                                Need(mounts.Length==0&&edge.GetChildCount()==1,"Old disconnected socket blades");
                                actor.ClearRelease();await Frame();count++;continue;
                            }
                            Need(mounts.Length==10&&edge.GetChildCount()==0&&
                                forearms.Select((f,i)=>f.GetChildCount()==beforeArms[i]+1).All(x=>x),
                                "Ten distal claws, both fitted forearms, no fake held blade");
                            var parts=new List<MeshInstance3D>();
                            string[] digits=["Index","Middle","Ring","Little","Thumb"];
                            for(int side=0;side<2;side++)
                            for(int finger=0;finger<5;finger++)
                            {
                                var mount=mounts.Single(n=>n.Name.ToString()==$"PanteraClawMount_{side}_{finger}");
                                if(bones!=null)
                                {
                                    int bone=bones.FindBone((side==0?"Left":"Right")+digits[finger]+"3");
                                    Need(bone>=0&&mount is BoneAttachment3D a&&a.BoneIdx==bone&&
                                        !a.OverridePose&&a.GetParent()==bones,"Actual corresponding distal hand bone");
                                    boneMounts++;
                                }
                                else Need(mount.GetParent() is MeshInstance3D m&&m.Mesh is CylinderMesh,
                                    "Classic actual fingertip link");
                                var part=mount.GetNode<MeshInstance3D>($"Canon_PanteraClaw_{side}_{finger}");
                                Need(part.Scale.X<.01f,"Native gather");
                                parts.Add(part);
                            }
                            var arms=forearms.Select((f,i)=>f.GetNode<MeshInstance3D>($"Canon_PanteraForearm_{i}")).ToArray();
                            for(int n=0;n<60;n++)await Pose();
                            Need(parts.All(m=>m.IsVisibleInTree()&&Mathf.Abs(m.Scale.X-1)<.025f&&m.Mesh!.GetFaces().Length==420)&&
                                arms.All(m=>m.IsVisibleInTree()&&m.Mesh!.GetFaces().Length==(darts?828:468)),
                                "Actual claws and pointed elbow dart geometry");
                            var middle=parts[6].GetAabb();
                            Need(middle.Position.Y<-(darts?.072f:.099f)&&middle.Size.X<.09f&&middle.Size.Z<.06f&&
                                arms.All(m=>m.GetAabb().End.Y>(darts?.24f:.045f)),
                                "Finger-length talons and actual swept elbow silhouette");
                            var report=actor.RegaliaFx!.Geometry();
                            Need(report.BodyMeshes>=4&&report.WeaponMeshes==10,"Strict gallery actual limb owners");
                            actor.LocalMotion=new(2,0,-3);for(int n=0;n<15;n++)await Pose(true);
                            actor.LocalMotion=Vector3.Zero;
                            for(int step=1;step<=3;step++)
                            {
                                actor.BeginStrike(step);int hits=0;
                                for(int n=0;n<38;n++)
                                {
                                    await Pose();
                                    var fresh=actor.PanteraFreshEdge;
                                    if(fresh is {} sample)
                                    {
                                        bool anchored=actor.RegaliaFx!.TryPanteraTrace(out var h,out var end);
                                        Need(actor.PanteraTraceWindow&&anchored&&
                                            sample.Hilt.DistanceTo(h)<.003f&&sample.Tip.DistanceTo(end)<.003f,
                                            "Trace left actual original attack window or moved from real right claw");
                                        var span=h.DistanceTo(end);maxSpan=Mathf.Max(maxSpan,span);
                                        Need(span>.025f&&span<.20f,"No imaginary 1.43m sword ribbon");
                                        hits++;traces++;
                                    }
                                    if(bones!=null)
                                        foreach(var mount in mounts.Cast<BoneAttachment3D>())
                                        {
                                            var expected=bones.GlobalTransform*bones.GetBoneGlobalPose(mount.BoneIdx);
                                            Need(mount.GlobalPosition.DistanceTo(expected.Origin)<.003f&&
                                                mount.GlobalBasis.IsEqualApprox(expected.Basis),"Actual articulated claw drift");
                                        }
                                }
                                Need(hits>1,"Actual right claw trace absent at strike contact");
                                actor.CancelStrike();
                            }
                            actor.RegaliaFx!.Change(.65f);
                            Need(mounts.All(n=>n.IsQueuedForDeletion())&&Mounts().Length==10,
                                "Refit does not duplicate the ten finger anchors");
                            await Frame();var replacement=Mounts();
                            actor.RegaliaFx.Fold();actor.AdvanceRelease(1);await Frame();await Frame();
                            Need(actor.RegaliaFx==null&&actor.PanteraTrailCleared&&Mounts().Length==0&&
                                mounts.Concat(replacement).All(m=>!GodotObject.IsInstanceValid(m))&&
                                socket.GetChildCount()==beforeSocket&&(bones==null||bones.GetChildCount()==beforeBones)&&
                                forearms.Select((f,i)=>f.GetChildCount()==beforeArms[i]).All(x=>x),
                                "Actual fold clears claws, darts and their old ribbon");
                            count++;nails+=10;
                        }
                    }
                    finally{actor.Root.QueueFree();await Frame();}
                }
                Need(j.TechniqueFor(11)==old11&&j.TechniqueFor(12)==old12,"Original exact attack profiles unchanged");
            }
            Need(count==24&&(baseline||nails==240&&traces>144&&
                (OS.GetCmdlineUserArgs().Contains("--classic-models")?boneMounts==0:boneMounts==240)),"All school/stage/body motion cases");
            GD.Print($"PANTERA HANDS {(baseline?"BASELINE":"PASS")} {count} stages, claws={nails}, attached bones={boneMounts}, actual trace samples={traces}, maximum real talon ribbon length={maxSpan:F3}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
