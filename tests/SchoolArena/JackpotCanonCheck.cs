using Godot;
using System.IO;

namespace Adventure;

public partial class JackpotCanonCheck : Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
    async Task Frame(){await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
    // Project actual mesh triangles along the finger axis. The four
    // holes must really be open geometry, not black painted rectangles.
    static bool Covered(Vector3[] faces,Vector2 p)
    {
        for(int i=0;i<faces.Length;i+=3)
        {
            var a=new Vector2(faces[i].X,faces[i].Z);
            var b=new Vector2(faces[i+1].X,faces[i+1].Z);
            var c=new Vector2(faces[i+2].X,faces[i+2].Z);
            float area=(b-a).Cross(c-a);
            if(Mathf.Abs(area)<1e-9f)continue;
            if(Mathf.Min((b-a).Cross(p-a)/area,Mathf.Min((c-b).Cross(p-b)/area,
                (a-c).Cross(p-c)/area))>=-.00001f)return true;
        }
        return false;
    }

    public override async void _Ready()
    {
        try
        {
            string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/jackpot-canon-test"));
            Need(DisplayServer.GetName()=="headless"&&Path.GetFullPath(
                ProjectSettings.GlobalizePath("user://")).StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),
                "Use isolated Jackpot sandbox");
            string file=ProjectSettings.GlobalizePath("user://jackpot-palm.json");
            File.WriteAllText(file,"{\"Route\":4,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            var j=Journey.Load(file);
            int idx=Array.FindIndex(j.Schools,s=>s.Name=="Lucky Charm");
            Need(idx>=0&&j.ReleaseUnlocked&&j.Study(idx)&&j.Save(file),"Actual school unlock and stable save");
            j=Journey.Load(file);
            var school=j.ActiveSchool!;
            Need(school.Name=="Lucky Charm"&&school.Title=="Jackpot Knuckle"&&j.SchoolIndex==idx&&
                j.TechniqueName(11)=="Coin Toss"&&j.TechniqueName(12)=="Jackpot Fist","Existing saved skill identity");
            var original11=j.TechniqueFor(11);var original12=j.TechniqueFor(12);
            var state=new ReleaseState();state.Land(true,false,false,false);
            Need(state.Start(j)&&state.Remaining==12f&&!state.Advance(j),"Actual ordinary Fullbring release; no new stage");
            bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
            int count=0,holes=0,bonesSeen=0;float minMotion=100;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var actor=new Actor(this,4,"Jackpot QA",look:Look.Portrait(4,female).Style with{Build=build});
                try
                {
                    var socket=actor.Rig.WeaponSocket;
                    var initialSocket=socket.GetChildCount();
                    var skeleton=actor.Rig.VisualRoot.GetNodeOrNull<Skeleton3D>("DeformRig");
                    int originalCount=(skeleton as Node3D??actor.SegundaForearm(1)).GetChildCount();
                    float time=0;
                    async Task Pose(bool moving=false,bool guarding=false)
                    {
                        actor.AdvanceRelease(1/60f);
                        actor.Pose(time+=1/60f,1/60f,moving,guarding);
                        await Frame();
                    }
                    foreach(int progress in new[]{0,5})
                    {
                        var v=new ReleaseVisual(4,school.Motif,school.Pattern,0,idx,Progress:progress);
                        Need(v.At(0)==Manifestation.Fullbring&&ReleaseVisual.Read(4,v.Flags(.7f),out float age)==v&&
                            Mathf.Abs(age-.7f)<.001f,"Existing transform/party flags");
                        actor.WearRelease(v,0);await Frame();
                        var mount=actor.Root.FindChild("JackpotPalm",true,false) as Node3D;
                        var generic=socket.GetNode<Node3D>("SpiritEdge");
                        if(baseline)
                        {
                            Need(mount==null&&generic.GetChildCount()==1,"Baseline old charm socket prop");
                            actor.ClearRelease();await Frame();count++;continue;
                        }
                        Need(mount!=null&&generic.GetChildCount()==0,"Old generic hoop still present or absent actual fist");
                        var mesh=mount!.GetNode<MeshInstance3D>("Canon_JackpotKnuckle");
                        var parent=(Node3D)mount.GetParent();
                        Need(parent==(skeleton as Node3D??actor.SegundaForearm(1))&&parent.GetChildCount()==originalCount+1&&
                            mesh.GetParent()==mount&&mesh.Mesh!.GetSurfaceCount()==1&&mesh.Scale.X<.01f,"Single right-palm mount during reveal");
                        int hand=skeleton?.FindBone("RightHand")??-1;
                        if(skeleton!=null)
                        {
                            Need(mount is BoneAttachment3D attachment&&attachment.BoneIdx==hand&&hand>=0&&!attachment.OverridePose,
                                "Actual skinned right hand, not shoulder or left palm");
                            bonesSeen++;
                        }
                        // The normal release has a .87 s spread pulse tail.
                        // At .58 s the mesh is still legitimately overscaled.
                        for(int i=0;i<60;i++){await Pose();if(i==34)Need(mesh.IsVisibleInTree()&&mesh.Scale.X>1.04f&&mesh.Scale.X<1.09f,"Actual visible spread pulse");}
                        Need(mesh.IsVisibleInTree()&&Mathf.Abs(mesh.Scale.X-1)<.025f,
                            $"Actual fully revealed mesh: visible={mesh.IsVisibleInTree()} scale={mesh.Scale.X:F3}");
                        var faces=mesh.Mesh!.GetFaces();
                        Need(faces.Length==(progress==5?2148:1968)&&faces.All(p=>float.IsFinite(p.X+p.Y+p.Z)),
                            "Bounded dimensional knuckle payload: "+faces.Length);
                        Aabb bounds=mesh.GetAabb();
                        Need(bounds.Size.Z>.136f&&bounds.Size.Z<.16f&&bounds.Size.X>.065f&&
                            bounds.Size.X<.10f&&bounds.Size.Y>.04f&&bounds.Size.Y<.075f,
                            "Four finger-sized knuckle silhouette, not oversize floating arm hoop");
                        for(int f=0;f<4;f++)
                        {
                            float z=-.052f+.035f*f;
                            Need(!Covered(faces,new(.035f,z))&&!Covered(faces,new(.041f,z))&&
                                !Covered(faces,new(.035f,z+.006f))&&Covered(faces,new(.061f,z))&&
                                Covered(faces,new(.009f,z)),"Open and surrounded finger slot "+f);
                            holes++;
                        }
                        var geometry=actor.RegaliaFx!.Geometry();
                        Need(geometry.BodyMeshes>0&&geometry.WeaponMeshes==1,"Studio tracks actual knuckle once");
                        Vector3 rest=actor.Root.ToLocal(mesh.ToGlobal(new(.071f,-.016f,0)));
                        float swing=0;
                        actor.LocalMotion=new(2,0,-3);
                        for(int n=0;n<20;n++)await Pose(true);
                        actor.LocalMotion=Vector3.Zero;actor.BeginStrike(3);
                        for(int n=0;n<35;n++)
                        {
                            await Pose();
                            if(skeleton!=null)
                            {
                                Transform3D handPose=skeleton.GlobalTransform*skeleton.GetBoneGlobalPose(hand);
                                Need(mount.GlobalPosition.DistanceTo(handPose.Origin)<.003f&&
                                    mount.GlobalBasis.IsEqualApprox(handPose.Basis),"Actual moving bone attachment drift");
                            }
                            Need(mesh.GlobalTransform.IsEqualApprox(mount.GlobalTransform*mesh.Transform),"Weapon drift at real strike");
                            swing=Mathf.Max(swing,actor.Root.ToLocal(mesh.ToGlobal(new(.071f,-.016f,0))).DistanceTo(rest));
                        }
                        actor.CancelStrike();for(int n=0;n<8;n++)await Pose(guarding:true);
                        Need(swing>.06f,"Weapon did not follow actual strike");
                        minMotion=Mathf.Min(minMotion,swing);
                        actor.RegaliaFx!.Change(.65f);
                        Need(mount.IsQueuedForDeletion()&&parent.GetChildCount()==originalCount+1,
                            "Refit did not replace right palm ownership");
                        await Frame();
                        var replacement=actor.Root.FindChild("JackpotPalm",true,false) as Node3D;
                        Need(!GodotObject.IsInstanceValid(mount)&&replacement!=null,"Old palm survived refit");
                        actor.RegaliaFx.Fold();actor.AdvanceRelease(1);
                        await Frame();await Frame();
                        Need(actor.RegaliaFx==null&&!GodotObject.IsInstanceValid(replacement)&&
                            parent.GetChildCount()==originalCount&&socket.GetChildCount()==initialSocket,
                            "Palm mesh or old weapon leaked beyond actual fold");
                        count++;
                    }
                }
                finally{actor.Root.QueueFree();await Frame();}
            }
            Need(count==12&&j.TechniqueFor(11)==original11&&j.TechniqueFor(12)==original12,
                "Stage and original technique profile parity");
            Need(baseline||holes==48&&
                (OS.GetCmdlineUserArgs().Contains("--classic-models")?bonesSeen==0:bonesSeen==12),
                "All six default skeletal builds/two attunements or explicit fallback and 48 slots");
            GD.Print($"JACKPOT {(baseline?"BASELINE":"PASS")} {count} stages, native hand bones={bonesSeen}, open slots={holes}, min-swing={minMotion:F3}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
