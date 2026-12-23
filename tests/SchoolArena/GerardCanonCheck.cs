using Godot;
using System.IO;

namespace Adventure;

public partial class GerardCanonCheck : Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
    async Task Frame()=>await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
    static bool Covered(Vector3[] faces,Vector2 p)
    {
        for(int i=0;i<faces.Length;i+=3)
        {
            var a=new Vector2(faces[i].X,faces[i].Y);var b=new Vector2(faces[i+1].X,faces[i+1].Y);var c=new Vector2(faces[i+2].X,faces[i+2].Y);
            float d=(b-a).Cross(c-a);
            if(Mathf.Abs(d)<1e-9f)continue;
            float u=(p-a).Cross(c-a)/d,v=(b-a).Cross(p-a)/d;
            if(u>=-.00001f&&v>=-.00001f&&u+v<=1.00001f)return true;
        }
        return false;
    }

    public override async void _Ready()
    {
        try
        {
            string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/gerard-canon-test"));
            Need(DisplayServer.GetName()=="headless"&&Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"Use isolated Miracle test");
            string file=ProjectSettings.GlobalizePath("user://gerard.json");
            File.WriteAllText(file,"{\"Route\":2,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Realm\":1,\"Cleared\":3,\"SurveyRank\":2}");
            var j=Journey.Load(file);int idx=Array.FindIndex(j.Schools,s=>s.Name=="Giant Heart");
            Need(idx>=0&&j.ReleaseUnlocked&&j.FinalFormUnlocked&&j.VollstandigUnlocked&&j.Study(idx)&&j.Save(file),"Actual earned Miracle study");
            j=Journey.Load(file);var school=j.ActiveSchool!;
            Need(school.Name=="Giant Heart"&&school.Title=="The Miracle"&&
                j.TechniqueName(11)=="Hope Strike"&&j.TechniqueName(12)=="Giant Miracle","Existing saved canonical school");
            var old11=j.TechniqueFor(11);var old12=j.TechniqueFor(12);
            bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
            int count=0,helmCount=0,wingCount=0,nockChecks=0;float minWing=10;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var actor=new Actor(this,2,"Miracle QA",look:Look.Portrait(2,female).Style with{Build=build});
                try
                {
                    var upper=actor.Rig.UpperBodyPivot;var head=upper.GetNode<Node3D>("head_pivot");
                    var l=actor.Rig.LeftArmPivot;var r=actor.Rig.RightArmPivot;var socket=actor.Rig.WeaponSocket;
                    Node3D[] joints=[head,upper,l,r,socket];
                    int[] initial=joints.Select(n=>n.GetChildCount()).ToArray();
                    var originalHead=head.GetChildren().OfType<Node3D>().ToArray();
                    bool[] visibility=originalHead.Select(n=>n.Visible).ToArray();
                    var originalScale=actor.Root.Scale;var chestScale=upper.Scale;var headScale=head.Scale;
                    var strings=socket.FindChildren("*","MeshInstance3D",true,false)
                        .OfType<MeshInstance3D>().Where(actor.BowString).ToArray();
                    Need(strings.Length==2,"Original bow solver");
                    float time=0;
                    async Task Pose(bool moving=false,bool guarding=false)
                    {
                        actor.AdvanceRelease(1/60f);actor.Pose(time+=1/60f,1/60f,moving,guarding);await Frame();
                    }
                    void CheckBow()
                    {
                        float scale=actor.RegaliaFx!.BowScale;if(scale<.20f)return;
                        bool End(MeshInstance3D s,Vector3 target)
                        {
                            var tr=s.GlobalTransform;return(tr.Origin+tr.Basis.Y*.5f).DistanceTo(target)<.005f||
                                (tr.Origin-tr.Basis.Y*.5f).DistanceTo(target)<.005f;
                        }
                        Need(strings.All(s=>s.Visible)&&
                            strings.Any(s=>End(s,socket.ToGlobal(new Vector3(0,-.816f,.118f)*scale)))&&
                            strings.Any(s=>End(s,socket.ToGlobal(new Vector3(0,.816f,.118f)*scale))),
                            "Original animated bow nock parity");
                        nockChecks++;
                    }
                    MeshInstance3D[] Armor()=>actor.Root.FindChildren("Canon_Gerard_*","MeshInstance3D",true,false)
                        .OfType<MeshInstance3D>().Where(m=>!m.IsQueuedForDeletion()).ToArray();
                    void Absent()=>Need(joints.Select(n=>n.GetChildCount()).SequenceEqual(initial)&&Armor().Length==0&&
                        originalHead.Select(n=>n.Visible).SequenceEqual(visibility),"No leaked or hidden original geometry");
                    foreach(int stage in new[]{0,1,2})
                    {
                        var state=new ReleaseState();state.Land(true,false,false,false);
                        Need(state.Start(j),"Actual base release");
                        for(int i=0;i<stage;i++)Need(state.Advance(j),"Actual existing V stage gate");
                        Need(state.Remaining==12f,"Original release duration");
                        var visual=new ReleaseVisual(2,school.Motif,school.Pattern,0,idx,
                            FinalForm:state.FinalForm,Vollstandig:state.Vollstandig);
                        Need(ReleaseVisual.Read(2,visual.Flags(.7f),out _)==visual,"Original network stage flags");
                        actor.WearRelease(visual,0);await Frame();
                        for(int i=0;i<60;i++)await Pose();
                        CheckBow();
                        if(stage==0||baseline)
                        {
                            Need(Armor().Length==0,"No invented armor on existing base / old fixture");
                            actor.ClearRelease();await Frame();Absent();count++;continue;
                        }
                        var helm=head.GetNode<MeshInstance3D>("Canon_Gerard_WingedIronHelm");
                        var breast=upper.GetNode<MeshInstance3D>("Canon_Gerard_Cuirass");
                        var left=l.GetNode<MeshInstance3D>("Canon_Gerard_LeftPauldron");
                        var right=r.GetNode<MeshInstance3D>("Canon_Gerard_RightPauldron");
                        var parts=new List<MeshInstance3D>{helm,breast,left,right};
                        var wings=upper.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Name.ToString().StartsWith("Canon_Gerard_")&&n!=breast).ToArray();
                        Need(wings.Length==(stage==2?2:0),"Only true existing peak gets back wings");
                        parts.AddRange(wings);
                        Need(Armor().Length==parts.Count&&parts.All(m=>m.IsVisibleInTree()&&
                            Mathf.Abs(m.Scale.X-1)<.025f)&&head.GetChildCount()==initial[0]+1&&
                            upper.GetChildCount()==initial[1]+1+wings.Length&&l.GetChildCount()==initial[2]+1&&
                            r.GetChildCount()==initial[3]+1,"Actual fitted one-per-joint regalia");
                        int[] expected=stage==2?[4200,2904,804,804,2292,2292]:[4200,2904,804,804];
                        for(int i=0;i<parts.Count;i++)
                        {
                            var f=parts[i].Mesh!.GetFaces();
                            Need(f.Length==expected[i]&&f.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&
                                parts[i].VisibilityRangeEnd==48,"Bounded actual metal mesh "+parts[i].Name+" count="+f.Length);
                        }
                        var hf=helm.Mesh!.GetFaces();var bounds=helm.GetAabb();
                        Need(bounds.Size.X>.82f&&bounds.Size.Z>.44f&&bounds.End.Y>(stage==2?.61f:.51f)&&
                            !Covered(hf,new(-.075f,.021f))&&!Covered(hf,new(.075f,.021f))&&
                            !Covered(hf,new(0,-.123f))&&Covered(hf,new(0,.15f)),
                            "Winged metallic silhouette, genuine pupil and mouth clearance");
                        Need(breast.GetAabb().Size.X>.60f&&breast.GetAabb().Size.Z>.44f&&
                            wings.All(w=>w.GetAabb().Size.Y>1.15f&&w.GetAabb().Size.X>1.15f),
                            "Broad actual knight torso and peak feather fans");
                        Need(actor.RegaliaFx!.Geometry().BodyMeshes==parts.Count&&actor.RegaliaFx.Geometry().WeaponMeshes==1,
                            "Actual owned armor count and unchanged single bow");
                        var wingRot=wings.Select(w=>w.Rotation).ToArray();float motion=0;
                        for(int n=0;n<70;n++)
                        {
                            actor.Root.Position=new(.04f*n,.07f*Mathf.Sin(n*.2f),-.03f*n);
                            actor.Root.Rotation=Vector3.Up*n*.018f;actor.LocalMotion=new(2,0,-3);
                            actor.InAir=n>46&&n<60;actor.VerticalSpeed=actor.InAir?2:0;
                            if(n==24)actor.BeginStrike(3);
                            await Pose(true,n>60);
                            CheckBow();
                            Need(actor.Root.Scale==originalScale&&upper.Scale==chestScale&&head.Scale==headScale&&
                                originalHead.Select(x=>x.Visible).SequenceEqual(visibility),
                                "No player scale or original face visibility changes");
                            foreach(var part in parts)
                            {
                                var parent=(Node3D)part.GetParent();
                                Need(part.GlobalTransform.IsEqualApprox(parent.GlobalTransform*part.Transform),
                                    "Fitted armor drifted from actual pose");
                            }
                            for(int i=0;i<wings.Length;i++)motion=Mathf.Max(motion,wings[i].Rotation.DistanceTo(wingRot[i]));
                        }
                        if(stage==2){Need(motion>.04f,"Native wing articulation");minWing=Mathf.Min(minWing,motion);}
                        actor.CancelStrike();
                        actor.RegaliaFx!.Change(.65f);
                        Need(parts.All(m=>m.IsQueuedForDeletion())&&Armor().Length==parts.Count,"Refit replaced exact fitted parts");
                        await Frame();var replacement=Armor();
                        actor.RegaliaFx.Fold();actor.AdvanceRelease(1);await Frame();await Frame();
                        Need(actor.RegaliaFx==null&&parts.Concat(replacement).All(m=>!GodotObject.IsInstanceValid(m)),
                            "Actual folded stage retired both generations");
                        Absent();count++;helmCount++;wingCount+=wings.Length;
                    }
                }
                finally{actor.Root.QueueFree();await Frame();}
            }
            Need(count==18&&j.TechniqueFor(11)==old11&&j.TechniqueFor(12)==old12&&
                (baseline||helmCount==12&&wingCount==12&&nockChecks>840),"All actual stage/build profile and nock cases");
            GD.Print($"GERARD {(baseline?"BASELINE":"PASS")} {count} stages, helms={helmCount}, wings={wingCount}, nocks={nockChecks}, peak wing articulation={minWing:F3}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
