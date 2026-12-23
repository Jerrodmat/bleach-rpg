using Godot;

namespace Adventure;

public partial class ReforgedBankaiRigCheck : Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
    async Task Frames(){for(int i=0;i<2;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
    public override async void _Ready()
    {
        try
        {
            int idx=Array.FindIndex(SchoolCatalog.Routes[1],s=>s.Name=="Night Arc");
            var school=SchoolCatalog.Routes[1][idx];var basic=new ReleaseVisual(1,school.Motif,school.Pattern,0,idx);
            int count=0;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var actor=new Actor(this,1,"Reforged Bankai QA",look:Look.Default(1) with{Female=female,Build=build});
                try
                {
                    var socket=actor.Rig.WeaponSocket;var left=actor.TwinBladeSocket!;
                    var head=actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot");
                    int sc=socket.GetChildCount(),lc=left.GetChildCount(),hc=head.GetChildCount();
                    float clock=0;
                    void Pose(int n=1,bool run=false)
                    {
                        for(int i=0;i<n;i++){actor.AdvanceRelease(1/60f);actor.Pose(clock+=1/60f,1/60f,run);}
                    }
                    actor.WearRelease(basic with{TrueTwin=true,DemiActive=true},.70f);
                    Pose(36);
                    var old=left.GetNode<MeshInstance3D>("Canon_Zangetsu_TrueTwin_Left");
                    Need(old.IsVisibleInTree()&&actor.RegaliaFx!.TwinVisible,"baseline real Demi twin unavailable");
                    var oldHorn=head.GetNode<Node3D>("Canon_DemiHollow_SingleHorn");
                    actor.WearRelease(basic with{Bankai=true,ReforgedBankai=true},0);
                    await Frames();Pose(40);
                    Need(!GodotObject.IsInstanceValid(old)||old.IsQueuedForDeletion(),"old left blade leaked");
                    var weapon=socket.GetNode<Node3D>("SpiritEdge");
                    var blade=weapon.GetNode<MeshInstance3D>("Canon_Reforged_Tensa_CombinedBlade");
                    var horn=head.GetNode<Node3D>("Canon_DemiHollow_SingleHorn");
                    Need(!ReferenceEquals(horn,oldHorn)&&horn.IsVisibleInTree()&&
                        head.HasNode("Canon_DemiHollow_FacialInk")&&head.GetChildCount()==hc+2,
                        "combined form lost its single horn / face marking");
                    Need(left.GetChildCount()==lc&&!actor.RegaliaFx!.TwinVisible&&
                        weapon.GetChildCount()==2&&actor.RegaliaFx.Geometry().WeaponMeshes==2,
                        "combined Bankai is not one actual blade and hilt");
                    var bounds=blade.GetAabb();
                    Need(bounds.End.Y>1.78f&&bounds.Size.Z>.46f&&bounds.Size.X>.10f,
                        "combined blade is not broad solid silhouette");
                    using(var a=blade.Mesh!.SurfaceGetArrays(0))
                    {
                        var color=a[(int)Mesh.ArrayType.Color].AsColorArray();
                        var points=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                        var indices=a[(int)Mesh.ArrayType.Index].AsInt32Array();
                        Need(indices.Length>120&&points.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&
                            color.Count(c=>c.R>.75f&&c.G>.75f&&c.B>.65f)>40&&
                            color.Count(c=>c.R<.25f&&c.G<.25f&&c.B<.25f)>30,"white sheath / dark core not solid distinct geometry");
                    }
                    void Trace()
                    {
                        Need(actor.RegaliaFx!.TryPairedBladeTrail(out var a,out var b,out _,out _,out var leftLive)&&
                            !leftLive&&a.DistanceTo(weapon.ToGlobal(new(0,.15f,0)))<.002f&&
                            b.DistanceTo(weapon.ToGlobal(new(0,1.79f,.30f)))<.002f,
                            "combined actual trail uses wrong grip or phantom secondary");
                    }
                    Trace();
                    actor.LocalMotion=new(2,0,-3);Pose(15,true);actor.LocalMotion=Vector3.Zero;
                    actor.BeginStrike(3);
                    for(int i=0;i<35;i++){Pose();Trace();}
                    actor.CancelStrike();
                    Need(blade.GlobalPosition.DistanceTo(socket.GlobalPosition)<.002f,"combined blade detached from grip");
                    actor.RegaliaFx!.Fold();Pose(65);await Frames();
                    Need(actor.RegaliaFx==null&&socket.GetChildCount()==sc&&left.GetChildCount()==lc&&head.GetChildCount()==hc,
                        "combined fold leaked");
                    actor.WearRelease(basic with{Bankai=true},.5f);await Frames();Pose(20);
                    Need(!actor.RegaliaFx!.Visual.IsReforgedBankai&&!head.HasNode("Canon_DemiHollow_SingleHorn")&&
                        !socket.HasNode("SpiritEdge/Canon_Reforged_Tensa_CombinedBlade"),"classic Bankai overwritten");
                    actor.ClearRelease();await Frames();count++;
                }
                finally{actor.Root.QueueFree();await Frames();}
            }
            GD.Print($"REFORGED RIG COMPLETE {count} builds; solid combined blade, real single horn, one actual grip/trail, classic and cleanup");
            GetTree().Quit(count==6?0:1);
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
