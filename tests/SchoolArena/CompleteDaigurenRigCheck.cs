using Godot;

namespace Adventure;

public partial class CompleteDaigurenRigCheck : Node3D
{
    static void Require(bool ok,string message)
    {
        if(!ok)throw new InvalidOperationException(message);
    }
    static bool Finite(Vector3 v)=>float.IsFinite(v.X)&&float.IsFinite(v.Y)&&float.IsFinite(v.Z);
    async Task Frames(int n=2)
    {
        for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
    }

    public override async void _Ready()
    {
        try
        {
            int index=Array.FindIndex(SchoolCatalog.Routes[1],s=>s.Name=="Rime Crown");
            Require(index>=0,"missing Rime Crown");
            var s=SchoolCatalog.Routes[1][index];
            var ordinary=new ReleaseVisual(1,s.Motif,s.Pattern,0,index,Bankai:true);
            var path=ordinary with {RimeCompletionPath=true};
            var complete=path with {RimeComplete=true};
            int checks=0;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var actor=new Actor(this,1,"Daiguren QA",look:Look.Default(1) with {Female=female,Build=build});
                try
                {
                    var originalScale=actor.Rig.VisualRoot.Scale;
                    var rootScale=actor.Root.Scale;
                    var hand=actor.TwinBladeSocket!;
                    var socket=actor.Rig.WeaponSocket;
                    int socketChildren=socket.GetChildCount();
                    float t=0;
                    void Pose(bool moving=false,bool guarding=false)
                    {
                        actor.AdvanceRelease(1/60f);
                        actor.Pose(t+=1/60f,1/60f,moving,guarding);
                    }
                    for(int i=0;i<90;i++)Pose();
                    Vector3 Sole(int side)=>actor.RimeFoot(side).ToGlobal(new(0,-.12f,0));
                    float groundLeft=Sole(0).Y,groundRight=Sole(1).Y;

                    actor.WearRelease(ordinary,7);
                    await Frames();
                    var form=actor.Root.GetNode<Node3D>("Manifestation");
                    Require(form.HasNode("Canon_Daiguren_LeftWing")&&form.HasNode("Canon_Daiguren_RightWing"),"ordinary wing silhouette missing");
                    for(int i=1;i<=3;i++)
                        Require(form.GetNode<Node3D>($"Canon_Daiguren_FrostFlower_{i}").Visible,"ordinary flower was timed out");
                    Require(actor.Rig.VisualRoot.Scale==originalScale,"ordinary rig scale changed");
                    for(int i=0;i<64;i++)Pose(guarding:true);
                    float baselinePalmGap=hand.GlobalPosition.DistanceTo(socket.ToGlobal(new(0,-.209f,0)));
                    Require(float.IsFinite(baselinePalmGap),"ordinary grip invalid");
                    actor.ClearRelease();await Frames();
                    for(int i=0;i<90;i++)Pose();

                    actor.WearRelease(path,0);
                    await Frames();
                    form=actor.Root.GetNode<Node3D>("Manifestation");
                    int Flowers()=>Enumerable.Range(1,3).Count(i=>form.GetNode<Node3D>($"Canon_Daiguren_FrostFlower_{i}").Visible);
                    Require(Flowers()==3,"path initial flowers");
                    actor.AdvanceRelease(2.05f);Require(Flowers()==2,"path first flower");
                    actor.AdvanceRelease(2);Require(Flowers()==1,"path second flower");
                    actor.AdvanceRelease(2);Require(Flowers()==0,"path all flowers depleted");
                    Require(actor.Rig.VisualRoot.Scale==originalScale,"precompletion rig scale changed");

                    for(int cycle=0;cycle<2;cycle++)
                    {
                        actor.WearRelease(complete,0);
                        await Frames();
                        form=actor.Root.GetChildren().OfType<Node3D>().Single(n=>n.HasNode("Canon_CompleteDaiguren_Mantle"));
                        var releasedEdge=socket.GetChildren().OfType<Node3D>().Single(n=>n.HasNode("Canon_CompleteDaiguren_Edge"));
                        var sword=releasedEdge.GetNode<MeshInstance3D>("Canon_CompleteDaiguren_Edge");
                        Require(!form.HasNode("Canon_Daiguren_LeftWing")&&!form.HasNode("Canon_Daiguren_Tail"),"ordinary large armor survived completion");
                        Require(form.HasNode("Canon_CompleteDaiguren_Mantle"),"compact armor missing");
                        var gauntlet=form.GetNode<MeshInstance3D>("Canon_CompleteDaiguren_Gauntlet_0");
                        var shin=form.GetNode<MeshInstance3D>("Canon_CompleteDaiguren_Shin_1");
                        Require(gauntlet.Mesh!=null&&shin.Mesh!=null&&sword.Mesh!=null,"complete mesh absent");
                        for(int i=0;i<90;i++)Pose();
                        Require(actor.Rig.VisualRoot.Scale.DistanceTo(originalScale*1.10f)<.001f,"mature-inspired scale incorrect");
                        Require(actor.Root.Scale==rootScale,"combat actor root scaled");
                        Require(Mathf.Abs(Sole(0).Y-groundLeft)<.035f&&Mathf.Abs(Sole(1).Y-groundRight)<.035f,
                            "mature-inspired scale displaced planted sole");
                        Require(sword.GlobalPosition.DistanceTo(socket.GlobalPosition)<.002f,"right sword grip displaced");

                        float moved=0;var initial=gauntlet.GlobalPosition;
                        actor.LocalMotion=new(2,0,-3);
                        for(int i=0;i<24;i++)
                        {
                            Pose(true);
                            Require(gauntlet.GlobalPosition.DistanceTo(actor.RimeElbow(0).GlobalPosition)<.004f&&
                                shin.GlobalPosition.DistanceTo(actor.RimeKnee(1).GlobalPosition)<.004f,"armor mount lagged actual running joints");
                            moved=Mathf.Max(moved,gauntlet.GlobalPosition.DistanceTo(initial));
                        }
                        actor.LocalMotion=Vector3.Zero;
                        actor.BeginStrike(3);
                        for(int i=0;i<32;i++)
                        {
                            Pose();
                            Require(sword.GlobalPosition.DistanceTo(socket.GlobalPosition)<.002f&&Finite(hand.GlobalPosition),
                                "strike displaced sword or invalid palm");
                        }
                        actor.CancelStrike();
                        actor.InAir=true;actor.VerticalSpeed=3;
                        for(int i=0;i<18;i++)Pose();
                        Require(Finite(Sole(0))&&Finite(Sole(1))&&shin.GlobalPosition.DistanceTo(actor.RimeKnee(1).GlobalPosition)<.004f,
                            "airborne joints invalid");
                        actor.InAir=false;actor.VerticalSpeed=0;
                        for(int i=0;i<90;i++)Pose(guarding:true);
                        float maturePalmGap=hand.GlobalPosition.DistanceTo(socket.ToGlobal(new(0,-.209f,0)));
                        Require(float.IsFinite(maturePalmGap)&&maturePalmGap<=baselinePalmGap*1.10f+.055f,
                            "completed form degraded the two-hand grip");
                        Require(moved>.035f,"completed gauntlet did not animate");
                        Require(actor.Root.Scale==rootScale,"root changed during pose");

                        if(cycle==0)
                        {
                            actor.RegaliaFx!.Fold();
                            Require(actor.Rig.VisualRoot.Scale.DistanceTo(originalScale)<.001f,"fold did not restore rig immediately");
                            for(int i=0;i<64;i++)Pose();
                        }
                        else actor.ClearRelease(); // death/refit/dispose-equivalent
                        await Frames();
                        Require(actor.RegaliaFx==null&&actor.Rig.VisualRoot.Scale.DistanceTo(originalScale)<.001f&&
                            actor.Root.Scale==rootScale&&socket.GetChildCount()==socketChildren&&
                            !actor.Root.HasNode("Manifestation"),"completed form leaked geometry/stature");
                        for(int i=0;i<90;i++)Pose();
                        checks++;
                    }
                }
                finally{actor.Root.QueueFree();await Frames();}
            }
            GD.Print($"COMPLETE DAIGUREN NATIVE RIG {checks} cycles / 6 avatar builds, ordinary flowers, timed path, sole/socket/mount, cleanup");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
