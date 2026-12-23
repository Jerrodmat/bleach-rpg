using Godot;
using System;
using System.IO;
using System.Threading.Tasks;
namespace Adventure;

public partial class MenosSilhouetteCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/menos-silhouette-test");
        if(DisplayServer.GetName()!="headless" ||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Menos silhouette test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckMenosSilhouette).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckMenosSilhouette()
    {
        static void Check(bool pass,string why)
        {
            if(!pass)throw new InvalidOperationException(why);
        }
        async Task Frame(){await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        int trials=0;
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Athletic,Look.Lean,Look.Broad})
            {
                j=new Journey();j.Choose(3);
                for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
                j.OriginHit(0,1,true,false,1);
                j.OriginHit(0,1,false,false,1);
                j.OriginHit(2,1,false,false,1);
                j.StartTestRun();
                wardrobe=Wardrobe.Starter(3);
                wardrobe.Forms[3]=Look.Portrait(3,female).Style with{Build=build};
                Build();
                if(trials==0)SetupNetwork();
                await Frame();await Frame();
                var head=player.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot");
                var left=head.GetNode<Node3D>("HollowBaseHornLeft");
                var right=head.GetNode<Node3D>("HollowBaseHornRight");
                Check(left.Visible && right.Visible && j.HollowEvolutionStage==0,"small base horns");
                Check(j.ConsumeHollow(false)&&j.EvolveHollow(),"Medium path");
                ApplyHollowForm();
                Check(j.ConsumeHollow(false)&&j.RecordHollowHit(1,false,false,false,false)&&j.EvolveHollow(),"Large path");
                ApplyHollowForm();
                Check(left.Visible && right.Visible && j.HollowEvolutionStage==2,"large base horns");
                Check(j.ConsumeHollow(false)&&j.RecordHollowHit(0,false,true,false,false)&&j.EvolveHollow(),"Menos path");
                ApplyHollowForm();
                await Frame();await Frame();
                Check(!left.Visible && !right.Visible && j.HollowEvolutionStage==3,"Menos-only horn suppression");
                var robe=hollowCrest!.GetNode<MeshInstance3D>("MenosCeremonialMantle");
                var hood=hollowMask!.GetNode<MeshInstance3D>("MenosSableCowl");
                Check(robe.GetParent()==hollowCrest && hollowCrest!.GetParent()==player.Rig.UpperBodyPivot &&
                      hood.GetParent()==hollowMask && hollowMask!.GetParent()==head,"native attachment");
                Check(robe.Mesh!=null && hood.Mesh!=null && robe.MaterialOverride is StandardMaterial3D &&
                      hood.MaterialOverride is StandardMaterial3D,"actual material and mesh");
                var rv=robe.Mesh!.GetFaces();var hv=hood.Mesh!.GetFaces();
                Check(rv.Length>=12 && hv.Length>=12 && rv.Length+hv.Length<=1250,"two-mesh triangle budget");
                Check(hood.Mesh!.GetAabb().Position.Z>-.14f,"hood behind front eye plane");

                float minGround=float.PositiveInfinity,maxHeight=float.NegativeInfinity,maxSide=0;
                void Bounds(bool planted)
                {
                    foreach(var item in new[]{(node:robe,vertices:rv),(node:hood,vertices:hv)})
                    foreach(var v in item.vertices)
                    {
                        var p=item.node.ToGlobal(v)-player.Root.GlobalPosition;
                        Check(float.IsFinite(p.X+p.Y+p.Z),"finite animated geometry");
                        maxSide=Mathf.Max(maxSide,Mathf.Max(Mathf.Abs(p.X),Mathf.Abs(p.Z)));
                        maxHeight=Mathf.Max(maxHeight,p.Y);
                        if(planted)minGround=Mathf.Min(minGround,p.Y);
                    }
                }
                float clock=0;const float dt=1f/60f;
                for(int i=0;i<36;i++){clock+=dt;player.Pose(clock,dt,false);Bounds(true);}
                for(int i=0;i<60;i++){clock+=dt;player.Pose(clock,dt,true);Bounds(true);}
                foreach(int strike in new[]{1,2,3})
                {
                    player.BeginStrike(strike);
                    for(int i=0;i<40;i++){clock+=dt;player.Pose(clock,dt,false);Bounds(true);}
                    player.CancelStrike();
                }
                player.BeginStrike(3,true);
                for(int i=0;i<40;i++){clock+=dt;player.Pose(clock,dt,false);Bounds(false);}
                player.CancelStrike();
                Check(minGround>=-.04f && maxHeight<=4.25f && maxSide<=1.12f,
                    $"animated bounds ground={minGround:F3} height={maxHeight:F3} horizontal={maxSide:F3}");
                GD.Print($"MENOS BOUNDS female={female} build={build} vertices={rv.Length+hv.Length} ground={minGround:F3} height={maxHeight:F3} horizontal={maxSide:F3}");

                // Mutation re-fit replaces old nodes, not stacking geometry.
                Check(j.ToggleMutation(HollowMutation.Marrow),"Menos mutation");
                ApplyHollowForm();await Frame();await Frame();
                Check(!GodotObject.IsInstanceValid(robe) && !GodotObject.IsInstanceValid(hood),"old mesh cleanup");
                var refitRobe=hollowCrest!.GetNode<MeshInstance3D>("MenosCeremonialMantle");
                var refitHood=hollowMask!.GetNode<MeshInstance3D>("MenosSableCowl");
                Check(!left.Visible && !right.Visible,"Menos refit preserved");

                // Real existing prerequisites and same-actor next evolution.
                j.Investigate();
                for(int i=0;i<4;i++){j.ConsumeHollow(false);j.Defeat();}
                j.ConsumeHollow(false);j.Defeat(true);
                Check(j.Cleared==1 && j.HollowKills>=7,"Menos guardian prerequisite");
                release=new();release.Land(true,false,false,false);ActivateRelease();
                Check(Released && j.RecordHollowHit(2,false,false,false,Released) &&
                      j.RecordHollowHit(0,true,false,false,Released),"Menos release mark APIs");
                TickRelease(ReleaseState.Duration+1);
                Check(!Released && j.EvolveHollow() && j.HollowEvolutionStage==4,"Adjuchas path");
                ApplyHollowForm();await Frame();await Frame();
                Check(left.Visible && right.Visible &&
                      hollowCrest!.GetNodeOrNull<MeshInstance3D>("MenosCeremonialMantle")==null &&
                      hollowMask!.GetNodeOrNull<MeshInstance3D>("MenosSableCowl")==null &&
                      !GodotObject.IsInstanceValid(refitRobe) && !GodotObject.IsInstanceValid(refitHood),
                      "Menos-only cleanup and same original horn restoration");
                trials++;
            }
            GD.Print($"MENOS SILHOUETTE COMPLETE {trials}/6 body variants");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
