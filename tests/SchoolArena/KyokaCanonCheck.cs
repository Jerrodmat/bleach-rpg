using Godot;

namespace Adventure;

public partial class KyokaCanonCheck : Node3D
{
    static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    async Task Frames(){for(int i=0;i<2;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
    public override async void _Ready()
    {
        try
        {
            int idx=Array.FindIndex(SchoolCatalog.Routes[1],s=>s.Name=="Still Mirror");
            Need(idx>=0,"missing Still Mirror");var school=SchoolCatalog.Routes[1][idx];
            var shikai=new ReleaseVisual(1,school.Motif,school.Pattern,0,idx);
            int checks=0;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var actor=new Actor(this,1,"Kyoka QA",look:Look.Default(1) with{Female=female,Build=build});
                try
                {
                    var socket=actor.Rig.WeaponSocket;int sealedCount=socket.GetChildCount();float tick=0;
                    void Pose(int n=1,bool motion=false)
                    {
                        for(int i=0;i<n;i++)
                        {
                            actor.AdvanceRelease(1/60f);
                            actor.Pose(tick+=1/60f,1/60f,motion);
                        }
                    }
                    Need(ReleaseVisual.Read(1,shikai.Flags(.5f),out _)==shikai,"ordinary packet changed");
                    actor.WearRelease(shikai,0);await Frames();
                    var steel=socket.GetNode<MeshInstance3D>("SpiritEdge/Canon_Kyoka_Suigetsu");
                    MeshInstance3D[] shards=Enumerable.Range(0,12).Select(i=>
                        actor.Root.GetNode<MeshInstance3D>($"Manifestation/Canon_Kyoka_Veil_{i:D2}")).ToArray();
                    var ripple=actor.Root.GetNode<MeshInstance3D>("Manifestation/Canon_Kyoka_WaterTrace");
                    var bounds=steel.GetAabb();
                    Need(bounds.End.Y>1.52f&&bounds.Size.Z<.37f&&bounds.Size.X<.27f,"plain slender steel silhouette lost");
                    using(var arrays=steel.Mesh!.SurfaceGetArrays(0))
                    {
                        var p=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                        var colors=arrays[(int)Mesh.ArrayType.Color].AsColorArray();
                        var grip=Enumerable.Range(0,p.Length).Where(i=>p[i].Y<.12f).ToArray();
                        Need(grip.Count(i=>colors[i].G>colors[i].R+.055f&&colors[i].G>colors[i].B+.035f)>50,
                            "green Kyoka hilt lost");
                        Need(grip.Length>100&&p.All(v=>float.IsFinite(v.X+v.Y+v.Z)),"invalid katana geometry");
                    }
                    Pose(5);Need(shards.All(s=>!s.Visible),"veil before draw");
                    Pose(10);
                    var material=(StandardMaterial3D)shards[0].MaterialOverride;
                    Need(shards.All(s=>s.IsVisibleInTree())&&steel.IsVisibleInTree()&&
                        material.AlbedoColor.A>.50f,"reveal missing or literal sword disappears");
                    var initial=shards.Select(s=>steel.ToLocal(s.GlobalPosition)).ToArray();
                    Need(initial.All(p=>Mathf.Abs(p.X-.12f)<.03f),"veil not aligned to actual weapon");
                    Need(actor.RegaliaFx!.Geometry().BodyMeshes==13,"shards or low water line unowned");
                    actor.LocalMotion=new(1,0,-2);Pose(14,true);actor.LocalMotion=Vector3.Zero;
                    var split=shards.Select(s=>steel.ToLocal(s.GlobalPosition)).ToArray();
                    Need(split.Zip(initial,(a,b)=>a.DistanceTo(b)).All(d=>d>.22f),
                        "shards did not physically disperse in blade-local space");
                    Pose(22);Need(shards.All(s=>!s.Visible)&&steel.IsVisibleInTree()&&ripple.IsVisibleInTree(),
                        "permanent hallucination chunks or lost katana");
                    actor.RegaliaFx!.Fold();Pose(65);await Frames();
                    Need(actor.RegaliaFx==null&&socket.GetChildCount()==sealedCount&&!actor.Root.HasNode("Manifestation"),
                        "Kyoka fold leaked");
                    actor.WearRelease(shikai,8);Pose(2);
                    var late=actor.Root.GetNode<MeshInstance3D>("Manifestation/Canon_Kyoka_Veil_00");
                    Need(!late.Visible,"late party join replayed old reveal");
                    actor.ClearRelease();await Frames();checks++;
                    var peak=shikai with{Bankai=true};
                    actor.WearRelease(peak,0);await Frames();Pose(40);
                    Need(ReleaseTitles.StageTitle(peak,Manifestation.Bankai).Contains("fan concept")&&
                        !actor.Root.HasNode("Manifestation/Canon_Kyoka_Veil_00")&&
                        !socket.HasNode("SpiritEdge/Canon_Kyoka_Suigetsu"),"fan Bankai conflated with Shikai");
                    Need(actor.RegaliaFx!.Geometry().BodyMeshes==5,"prior fan concept art removed");
                    actor.ClearRelease();await Frames();
                    Need(socket.GetChildCount()==sealedCount&&!actor.Root.HasNode("Manifestation"),"fan phase leak");
                    checks++;
                }
                finally{actor.Root.QueueFree();await Frames();}
            }
            GD.Print($"KYOKA NATIVE {checks} real stages / six build combinations; plain katana, timed fracture, late-join suppression and fan-stage separation");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
