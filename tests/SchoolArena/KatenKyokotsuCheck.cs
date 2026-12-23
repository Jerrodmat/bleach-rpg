using Godot;

namespace Adventure;

// Real actual animated actor, normal catalog releases only (no optional
// TwinZangetsu state). Checks dual grip, stage transitions and owned cleanup.
public partial class KatenKyokotsuCheck : Node3D
{
    static void Require(bool ok,string message)
    {
        if(!ok)throw new InvalidOperationException(message);
    }
    async Task Frames(int count=2)
    {
        for(int i=0;i<count;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
    }
    static Vector3[] Points(MeshInstance3D part)
    {
        Require(part.Mesh!=null,"missing blade");
        using var arr=part.Mesh!.SurfaceGetArrays(0);
        var points=arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        Require(points.Length>100&&points.All(p=>float.IsFinite(p.X+p.Y+p.Z)),"invalid blade geometry");
        return points;
    }
    static float CuttingColor(MeshInstance3D part)
    {
        using var arr=part.Mesh!.SurfaceGetArrays(0);
        var points=arr[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var colors=arr[(int)Mesh.ArrayType.Color].AsColorArray();
        Require(part.MaterialOverride is StandardMaterial3D {VertexColorUseAsAlbedo:true},"blade lacks vertex paint");
        // Count only the cutting zone, never overwhelm it with the hilt.
        var steel=Enumerable.Range(0,points.Length).Where(i=>points[i].Y>.30f).ToArray();
        Require(steel.Length>30,"incomplete blade paint");
        return steel.Average(i=>(colors[i].R+colors[i].G+colors[i].B)/3f);
    }
    public override async void _Ready()
    {
        try
        {
            int index=Array.FindIndex(SchoolCatalog.Routes[1],s=>s.Name=="Shadow Play");
            Require(index>=0,"missing Shadow Play");
            var school=SchoolCatalog.Routes[1][index];
            var shikai=new ReleaseVisual(1,school.Motif,school.Pattern,0,index);
            var bankai=shikai with {Bankai=true};
            int passes=0;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var actor=new Actor(this,1,"Katen QA",look:Look.Default(1) with {Female=female,Build=build});
                try
                {
                    var left=actor.TwinBladeSocket!;
                    var right=actor.Rig.WeaponSocket;
                    int lp=left.GetChildCount(),rp=right.GetChildCount();
                    float t=0;
                    void Pose(bool moving=false,bool guard=false)
                    {
                        actor.AdvanceRelease(1/60f);
                        actor.Pose(t+=1/60f,1/60f,moving,guard);
                    }
                    Vector3[]? baseLeft=null,baseRight=null;
                    foreach(var stage in new[]{shikai,bankai})
                    {
                        // The normal catalog visual is transmitted without
                        // optional TwinZangetsu or new network state.
                        var roundTrip=ReleaseVisual.Read(1,stage.Flags(.4f),out _);
                        Require(roundTrip==stage&&!stage.IsTrueTwin,"ordinary party visual changed flags");
                        actor.WearRelease(roundTrip,0);
                        await Frames();
                        for(int i=0;i<40;i++)Pose();
                        var large=right.GetNode<MeshInstance3D>("SpiritEdge/Canon_KatenKyokotsu_Right");
                        var small=left.GetNode<MeshInstance3D>("Canon_KatenKyokotsu_Left");
                        var pointsR=Points(large);var pointsL=Points(small);
                        Require(large.GetAabb().End.Y>1.53f&&small.GetAabb().End.Y<1.21f&&small.GetAabb().End.Y>1.16f,
                            "long/short solid silhouette absent");
                        Require(CuttingColor(large)<.57f&&CuttingColor(small)<.57f,"Katen lost its dark steel");
                        Require(large.IsVisibleInTree()&&small.IsVisibleInTree()&&actor.RegaliaFx!.TwinVisible,
                            "paired blades did not reveal");
                        Require(actor.TwinIndependentGrip&&actor.TwinLeftGrip>.80f&&
                            small.GlobalPosition.DistanceTo(left.GlobalPosition)<.002f&&
                            large.GlobalPosition.DistanceTo(right.GlobalPosition)<.002f&&
                            small.GlobalPosition.DistanceTo(large.GlobalPosition)>.08f,"real dual grip not independent");
                        if(baseLeft==null){baseLeft=pointsL;baseRight=pointsR;}
                        else Require(pointsL.SequenceEqual(baseLeft)&&pointsR.SequenceEqual(baseRight!),
                            "Bankai fabricated different physical swords");
                        Vector3 initial=small.GlobalPosition;float motion=0;
                        actor.LocalMotion=new(2,0,-3);
                        for(int i=0;i<18;i++){Pose(true);motion=Mathf.Max(motion,small.GlobalPosition.DistanceTo(initial));}
                        actor.LocalMotion=Vector3.Zero;actor.BeginStrike(3);
                        for(int i=0;i<27;i++)
                        {
                            Pose();
                            Require(small.GlobalPosition.DistanceTo(left.GlobalPosition)<.002f&&
                                large.GlobalPosition.DistanceTo(right.GlobalPosition)<.002f,"weapon drift during authored pose");
                            motion=Mathf.Max(motion,small.GlobalPosition.DistanceTo(initial));
                        }
                        actor.CancelStrike();actor.Skill=1;actor.Swing=.34f;
                        for(int i=0;i<20;i++)Pose();
                        for(int i=0;i<10;i++)Pose(guard:true);
                        Require(motion>.035f&&actor.TwinIndependentGrip&&!actor.TwinCrossCue,
                            "Katen lacks true motion or acquired Zangetsu cross cue");
                        passes++;
                        // Keep Shikai alive into Bankai: exercise same-frame
                        // replacement, not just isolated release objects.
                    }
                    actor.RegaliaFx!.Fold();
                    for(int i=0;i<65;i++)Pose();
                    await Frames();
                    Require(actor.RegaliaFx==null&&left.GetChildCount()==lp&&right.GetChildCount()==rp&&
                        !actor.Root.HasNode("Manifestation"),"paired blade fold leaked");
                    actor.WearRelease(shikai,.5f);
                    actor.ClearRelease();await Frames();
                    Require(left.GetChildCount()==lp&&right.GetChildCount()==rp,"paired blade dispose leaked");
                }
                finally{actor.Root.QueueFree();await Frames();}
            }
            GD.Print($"KATEN NATIVE {passes} real animated stages / six avatar builds; ordinary flags, dual grip, long-short silhouettes, continuity, cleanup");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
