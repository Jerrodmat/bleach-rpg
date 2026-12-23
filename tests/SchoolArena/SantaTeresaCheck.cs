using Godot;
using System.IO;

namespace Adventure;

public partial class SantaTeresaCheck : Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
    async Task Frame()=>await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
    public override async void _Ready()
    {
        try
        {
            string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/santa-teresa-test"));
            Need(DisplayServer.GetName()=="headless"&&Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"Use isolated Santa Teresa test");
            string file=ProjectSettings.GlobalizePath("user://santa.json");
            File.WriteAllText(file,"{\"Route\":5,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            var j=Journey.Load(file);int index=Array.FindIndex(j.Schools,s=>s.Name=="Mantid Guard");
            Need(index>=0&&j.ReleaseUnlocked&&j.SegundaEtapa&&j.Study(index)&&j.Save(file),"Actual earned school");
            j=Journey.Load(file);
            var school=j.ActiveSchool!;
            Need(school.Name=="Mantid Guard"&&school.Title=="Santa Teresa"&&j.TechniqueName(11)=="Scythe Brace"&&
                j.TechniqueName(12)=="Sixfold Reap","Existing stable school identity");
            var old11=j.TechniqueFor(11);var old12=j.TechniqueFor(12);
            int count=0,scythes=0,auxCount=0,boneCount=0;float minSwing=100;
            bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var actor=new Actor(this,5,"Santa Teresa QA",look:Look.Portrait(5,female).Style with{Build=build});
                try
                {
                    var upper=actor.Rig.UpperBodyPivot;var socket=actor.Rig.WeaponSocket;
                    var bones=actor.Rig.VisualRoot.GetNodeOrNull<Skeleton3D>("DeformRig");
                    var leftParent=(Node3D?)bones??actor.SegundaForearm(0);
                    int originalUpper=upper.GetChildCount(),originalSocket=socket.GetChildCount(),originalPalm=leftParent.GetChildCount();
                    float t=0;
                    async Task Pose(bool moving=false,bool guarding=false)
                    {
                        actor.AdvanceRelease(1/60f);actor.Pose(t+=1/60f,1/60f,moving,guarding);await Frame();
                    }
                    Node3D[] Shoulders()=>upper.GetChildren().OfType<Node3D>().Where(n=>
                        n.Name.ToString().StartsWith("SantaShoulder_")&&!n.IsQueuedForDeletion()).ToArray();
                    foreach(bool peak in new[]{false,true})
                    {
                        var state=new ReleaseState();state.Land(true,false,false,false);
                        Need(state.Start(j)&&state.Remaining==12f,"Actual first release duration");
                        if(peak)Need(state.Advance(j)&&state.Segunda&&state.Remaining==12f,"Existing advanced gate and duration");
                        var v=new ReleaseVisual(5,school.Motif,school.Pattern,(int)j.Aspect,index,Segunda:state.Segunda);
                        Need(v.At(0)==(peak?Manifestation.Segunda:Manifestation.Resurreccion)&&
                            ReleaseVisual.Read(5,v.Flags(.7f),out _)==v,"Original stage/party flag parity");
                        actor.WearRelease(v,0);await Frame();
                        var left=actor.Root.FindChild("SantaLeftPalm",true,false) as Node3D;
                        var spiritEdge=socket.GetNode<Node3D>("SpiritEdge");
                        if(baseline)
                        {
                            Need(left==null&&Shoulders().Length==0&&spiritEdge.GetChildCount()==1,
                                "Old generic single blade / no real extra shoulders");
                            actor.ClearRelease();await Frame();count++;continue;
                        }
                        int extra=peak?4:2;
                        var roots=Shoulders();
                        Need(left!=null&&left.GetParent()==leftParent&&roots.Length==extra&&
                            roots.All(r=>r.GetParent()==upper&&r.Scale.X<.01f)&&
                            upper.GetChildCount()==originalUpper+extra&&leftParent.GetChildCount()==originalPalm+1,
                            "Actual chest-rooted four/six arm reveal");
                        int hand=bones?.FindBone("LeftHand")??-1;
                        if(bones!=null)
                        {
                            Need(left is BoneAttachment3D b&&b.BoneIdx==hand&&hand>=0&&!b.OverridePose,
                                "Actual left-hand bone grip");
                            boneCount++;
                        }
                        var primary=spiritEdge.GetNode<MeshInstance3D>("Canon_SantaPrimary");
                        var off=left!.GetNode<MeshInstance3D>("Canon_SantaLeftScythe");
                        var elbows=roots.Select(r=>r.GetChildren().OfType<Node3D>().Single(n=>n.Name.ToString().StartsWith("SantaElbow_"))).ToArray();
                        var grips=elbows.Select(e=>e.GetChildren().OfType<Node3D>().Single(n=>n.Name.ToString().StartsWith("SantaGrip_"))).ToArray();
                        var blades=new[]{primary,off}.Concat(grips.Select(g=>g.GetChildren().OfType<MeshInstance3D>().Single())).ToArray();
                        var bodyMeshes=roots.Select(r=>r.GetChildren().OfType<MeshInstance3D>().Single())
                            .Concat(elbows.Select(e=>e.GetChildren().OfType<MeshInstance3D>().Single())).ToArray();
                        for(int n=0;n<60;n++)await Pose();
                        Need(blades.Length==(peak?6:4)&&blades.All(b=>b.IsVisibleInTree())&&
                            roots.All(r=>Mathf.Abs(r.Scale.X-1)<.025f)&&Mathf.Abs(off.Scale.X-1)<.025f,
                            "Actual visible four/six scythe form after original reveal tail");
                        foreach(var blade in blades)
                        {
                            var face=blade.Mesh!.GetFaces();var box=blade.GetAabb();
                            Need(face.Length==312&&face.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&
                                box.Size.X>.76f&&box.Size.Y>1.7f&&box.Size.Z>.10f&&box.Size.Z<.16f,
                                "Solid broad crescent and shaft dimensions");
                        }
                        Need(bodyMeshes.All(m=>m.IsVisibleInTree()&&m.Mesh!.GetFaces().Length is 408 or 924)&&
                            bodyMeshes.Sum(m=>m.Mesh!.GetFaces().Length)+blades.Sum(b=>b.Mesh!.GetFaces().Length)==(peak?7200:3912),
                            "Bounded actual arm and scythe geometry");
                        var geo=actor.RegaliaFx!.Geometry();
                        Need(geo.BodyMeshes==2*extra&&geo.WeaponMeshes==extra+2,"Studio counts actual arms and weapons");
                        var start=grips.Select(g=>actor.Root.ToLocal(g.GlobalPosition)).ToArray();
                        float[] movement=new float[extra];
                        actor.LocalMotion=new(2,0,-3);
                        for(int n=0;n<20;n++)await Pose(true);
                        actor.LocalMotion=Vector3.Zero;
                        actor.BeginStrike(3);
                        for(int n=0;n<38;n++)
                        {
                            await Pose();
                            if(bones!=null)
                            {
                                var expected=bones.GlobalTransform*bones.GetBoneGlobalPose(hand);
                                Need(left.GlobalPosition.DistanceTo(expected.Origin)<.003f&&
                                    left.GlobalBasis.IsEqualApprox(expected.Basis),"Real left bone attachment drift");
                            }
                            for(int a=0;a<extra;a++)
                            {
                                Need(elbows[a].GetParent()==roots[a]&&grips[a].GetParent()==elbows[a]&&
                                    blades[a+2].GlobalTransform.IsEqualApprox(grips[a].GlobalTransform*blades[a+2].Transform),
                                    "Auxiliary weapon detached from articulated elbow/fist");
                                movement[a]=Mathf.Max(movement[a],start[a].DistanceTo(actor.Root.ToLocal(grips[a].GlobalPosition)));
                            }
                        }
                        Need(movement.All(m=>m>.05f),"Auxiliary arms did not move with actual combat");
                        minSwing=Mathf.Min(minSwing,movement.Min());
                        actor.CancelStrike();
                        // Ordinary native palm-cast state retains its actual
                        // authored pose; only the left weapon is tucked.
                        actor.Skill=1;actor.Swing=.34f;
                        bool tucked=false;
                        for(int n=0;n<16;n++){await Pose();tucked|=!off.Visible;}
                        Need(tucked&&primary.Visible&&blades.Skip(2).All(b=>b.Visible),"Only open-palm cast tucks the left scythe");
                        actor.BeginStrike(3);for(int n=0;n<12;n++)await Pose();
                        Need(off.Visible,"Ordinary regrip restored left scythe");
                        actor.CancelStrike();
                        for(int n=0;n<10;n++)await Pose(guarding:true);
                        actor.RegaliaFx!.Change(.65f);
                        Need(roots.All(r=>r.IsQueuedForDeletion())&&left.IsQueuedForDeletion()&&
                            Shoulders().Length==extra&&upper.GetChildCount()==originalUpper+extra&&
                            leftParent.GetChildCount()==originalPalm+1,"Refit owns exactly one set of articulated arm chains");
                        await Frame();
                        var current=Shoulders();var currentLeft=actor.Root.FindChild("SantaLeftPalm",true,false);
                        Need(roots.All(r=>!GodotObject.IsInstanceValid(r))&&!GodotObject.IsInstanceValid(left)&&currentLeft!=null,
                            "Previous arms survived resculpt");
                        actor.RegaliaFx!.Fold();actor.AdvanceRelease(1);await Frame();await Frame();
                        Need(actor.RegaliaFx==null&&current.All(r=>!GodotObject.IsInstanceValid(r))&&
                            !GodotObject.IsInstanceValid(currentLeft)&&upper.GetChildCount()==originalUpper&&
                            socket.GetChildCount()==originalSocket&&leftParent.GetChildCount()==originalPalm,
                            "Actual fade/fold leaked a scythe or joint");
                        count++;scythes+=blades.Length;auxCount+=extra;
                    }
                }
                finally{actor.Root.QueueFree();await Frame();}
            }
            Need(count==12&&j.TechniqueFor(11)==old11&&j.TechniqueFor(12)==old12&&
                (baseline||scythes==60&&auxCount==36&&(OS.GetCmdlineUserArgs().Contains("--classic-models")?boneCount==0:boneCount==12)),
                "All stage / profile / scythe parity");
            GD.Print($"SANTA TERESA {(baseline?"BASELINE":"PASS")} {count} stages, physical scythes={scythes}, extra arms={auxCount}, native left hands={boneCount}, min-swing={minSwing:F3}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
