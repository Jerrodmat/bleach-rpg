using Godot;
using System.IO;

namespace Adventure;

public partial class BarraganCanonCheck : Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
    async Task Frame()=>await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
    // Actual front-facing ray through the mesh, not a test of a painted
    // black circle. Recesses must be physically behind the orbital lip.
    static float Depth(Vector3[] faces,Vector2 p)
    {
        float z=float.PositiveInfinity;
        for(int i=0;i<faces.Length;i+=3)
        {
            Vector3 pa=faces[i],pb=faces[i+1],pc=faces[i+2];
            var a=new Vector2(pa.X,pa.Y);var b=new Vector2(pb.X,pb.Y);var c=new Vector2(pc.X,pc.Y);
            float d=(b-a).Cross(c-a);
            if(Mathf.Abs(d)<1e-9f)continue;
            float u=(p-a).Cross(c-a)/d,v=(b-a).Cross(p-a)/d;
            if(u>=-.00001f&&v>=-.00001f&&u+v<=1.00001f)
                z=Mathf.Min(z,pa.Z+u*(pb.Z-pa.Z)+v*(pc.Z-pa.Z));
        }
        return z;
    }
    public override async void _Ready()
    {
        try
        {
            string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/barragan-canon-test"));
            Need(DisplayServer.GetName()=="headless"&&Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"Use isolated Arrogante test");
            string file=ProjectSettings.GlobalizePath("user://arrogante.json");
            File.WriteAllText(file,"{\"Route\":5,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            var j=Journey.Load(file);int index=Array.FindIndex(j.Schools,s=>s.Name=="Grey Breath");
            Need(index>=0&&j.ReleaseUnlocked&&j.SegundaEtapa&&j.Study(index)&&j.Save(file),"Actual earned Grey Breath school");
            j=Journey.Load(file);
            var school=j.ActiveSchool!;
            Need(school.Name=="Grey Breath"&&school.Title=="Arrogante"&&j.TechniqueName(11)=="Slow Breath"&&
                j.TechniqueName(12)=="Ash of Ages","Unchanged saved named technique");
            var old11=j.TechniqueFor(11);var old12=j.TechniqueFor(12);
            int count=0,cavities=0,hairSources=0;float minDepth=1;
            bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var look=Look.Portrait(5,female).Style with{Build=build,Hair=build==Look.Broad?8:6};
                var actor=new Actor(this,5,"Arrogante QA",look:look);
                try
                {
                    var head=actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot");
                    var socket=actor.Rig.WeaponSocket;
                    var originals=actor.BarraganHeadSources();
                    var originalVisibility=originals.Select(p=>p.Visible).ToArray();
                    Need(originalVisibility.Any(v=>v),"Actual original mesh visibility");
                    hairSources+=originals.Count(n=>n.GetParent()!=head);
                    var rigScale=actor.Rig.UpperBodyPivot.Scale;var headScale=head.Scale;var rootScale=actor.Root.Scale;
                    int headCount=head.GetChildCount(),socketCount=socket.GetChildCount();
                    bool Restored()=>originals.Select(p=>p.Visible).SequenceEqual(originalVisibility);
                    float t=0;
                    async Task Pose(bool moving=false,bool guarding=false)
                    {
                        actor.AdvanceRelease(1/60f);actor.Pose(t+=1/60f,1/60f,moving,guarding);await Frame();
                    }
                    foreach(bool peak in new[]{false,true})
                    {
                        var state=new ReleaseState();state.Land(true,false,false,false);
                        Need(state.Start(j)&&state.Remaining==12f,"Actual ordinary release");
                        if(peak)Need(state.Advance(j)&&state.Segunda&&state.Remaining==12f,"Existing advanced gate");
                        var v=new ReleaseVisual(5,school.Motif,school.Pattern,(int)j.Aspect,index,Segunda:state.Segunda);
                        Need(ReleaseVisual.Read(5,v.Flags(.7f),out _)==v,"Original party / stage flags");
                        actor.WearRelease(v,0);await Frame();
                        var skull=head.GetNodeOrNull<MeshInstance3D>("Canon_Arrogante_Skull");
                        var edge=socket.GetNode<Node3D>("SpiritEdge");
                        if(baseline)
                        {
                            Need(skull==null&&Restored()&&edge.GetChildCount()==1,"Old generic axe and unchanged human head");
                            actor.ClearRelease();await Frame();count++;continue;
                        }
                        Need(skull!=null&&!skull.Visible&&Restored()&&head.GetChildCount()==headCount+1,
                            "Original face stays intact through gather");
                        var axe=edge.GetNode<MeshInstance3D>("Canon_Arrogante_GreatAxe");
                        for(int n=0;n<60;n++)await Pose();
                        Need(skull!.IsVisibleInTree()&&originals.All(n=>!n.Visible)&&
                            skull.Scale==Vector3.One&&head.Scale==headScale&&actor.Root.Scale==rootScale&&actor.Rig.UpperBodyPivot.Scale==rigScale,
                            "Exact-size skull replacement without residual hair / skin or rig changes");
                        var face=skull.Mesh!.GetFaces();var bounds=skull.GetAabb();
                        Need(face.Length==7338&&face.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&
                            bounds.Size.X>.42f&&bounds.Size.X<.53f&&bounds.Position.Y<-.35f&&
                            bounds.End.Y>(peak?.40f:.38f)&&bounds.Size.Z>.36f,"Full closed cranium, jaw/neck and actual crown");
                        for(int s=-1;s<=1;s+=2)
                        {
                            float center=Depth(face,new(s*.084f,.012f));
                            float rim=Depth(face,new(s*.139f,.012f+.0044f));
                            float distance=center-rim;
                            Need(float.IsFinite(center)&&float.IsFinite(rim)&&distance>.09f&&
                                center>-.12f&&rim<-.205f,"Actual recessed eye socket: center="+center+" rim="+rim);
                            minDepth=Mathf.Min(minDepth,distance);cavities++;
                        }
                        var af=axe.Mesh!.GetFaces();var ab=axe.GetAabb();
                        Need(af.Length==516&&af.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&
                            ab.Size.X>(peak?1.54f:1.25f)&&ab.Size.Y>(peak?2.55f:2.08f)&&ab.Size.Z>.19f,
                            "Solid paired axe blade, not generic single wedge");
                        var report=actor.RegaliaFx!.Geometry();
                        Need(report.BodyMeshes==3&&report.WeaponMeshes==1,"Actual cape plus skull and axe ownership");
                        Quaternion before=head.Quaternion;
                        actor.LocalMotion=new(2,0,-3);
                        for(int n=0;n<20;n++)await Pose(true);
                        actor.LocalMotion=Vector3.Zero;actor.BeginStrike(3);
                        float motion=0;Vector3 original=actor.Root.ToLocal(axe.ToGlobal(new(.5f,1.2f,0)));
                        for(int n=0;n<38;n++)
                        {
                            await Pose();
                            Need(skull.GlobalTransform.IsEqualApprox(head.GlobalTransform*skull.Transform)&&
                                axe.GlobalTransform.IsEqualApprox(edge.GlobalTransform*axe.Transform)&&
                                originals.All(p=>!p.Visible),"Actual attack head/weapon attachment or original face leaked");
                            motion=Mathf.Max(motion,original.DistanceTo(actor.Root.ToLocal(axe.ToGlobal(new(.5f,1.2f,0)))));
                        }
                        Need(motion>.06f,"Held axe moves with actual strike");
                        actor.CancelStrike();
                        actor.RegaliaFx!.Change(.05f);await Frame();
                        Need(!GodotObject.IsInstanceValid(skull)&&head.GetChildCount()==headCount+1&&Restored(),
                            "Refit must restore exact original visibility until reveal");
                        var newSkull=head.GetNode<MeshInstance3D>("Canon_Arrogante_Skull");
                        for(int n=0;n<60;n++)await Pose();
                        Need(newSkull.Visible&&originals.All(p=>!p.Visible),"Rebuilt skull reveal");
                        actor.RegaliaFx.Fold();actor.AdvanceRelease(.42f);await Frame();
                        Need(actor.RegaliaFx!=null&&!newSkull.Visible&&Restored(),"Original face returns during actual fade, before disposal");
                        actor.AdvanceRelease(.6f);await Frame();await Frame();
                        Need(actor.RegaliaFx==null&&!GodotObject.IsInstanceValid(newSkull)&&Restored()&&
                            head.GetChildCount()==headCount&&socket.GetChildCount()==socketCount,"No skull/weapon/visibility leak");
                        count++;
                    }
                }
                finally{actor.Root.QueueFree();await Frame();}
            }
            Need(count==12&&j.TechniqueFor(11)==old11&&j.TechniqueFor(12)==old12&&
                (baseline||cavities==24),"All stage / profile / orbital parity");
            GD.Print($"ARROGANTE {(baseline?"BASELINE":"PASS")} {count} stages, true cavities={cavities}, min-depth={minDepth:F3}, additional skinned hair sources={hairSources}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
