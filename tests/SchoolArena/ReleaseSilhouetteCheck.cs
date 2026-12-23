using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class ReleaseSilhouetteCheck:Node3D
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/release-silhouette-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated release-silhouette-test profile");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=Expedition.CheckReleaseSilhouette(this);}).CallDeferred();
    }
}
public partial class Expedition
{
    readonly record struct SilhouetteResult(int Points,int Clipped,int Safe,float MaxRadius,float MaxLead,
        float HP,float SP,float Remaining,int Damage,float Cooldown,Vector3 Position,float Yaw,Manifestation Stage,
        Vector3 LastCamera,float LastFov,float TotalStep,int ArtsCountBefore,int ArtsRankBefore,
        int ArtsCountAfter,int ArtsRankAfter);
    internal static async Task CheckReleaseSilhouette(Node3D fixture)
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Frames(int n=3){for(int i=0;i<n;i++)await fixture.ToSignal(fixture.GetTree(),SceneTree.SignalName.PhysicsFrame);}
        SubViewport? liveRoom=null;
        try
        {
            bool literal=OS.GetCmdlineUserArgs().Contains("release-silhouette-framing");
            int improved=0,cases=0;
            foreach(var (route,name) in new[]{(1,"Rime Crown"),(1,"Red Loom"),(2,"White Barrel"),(2,"Giant Heart")})
            {
                var source=new Journey();source.Choose(route);
                int index=Array.FindIndex(SchoolCatalog.Routes[route],school=>school.Name==name);
                Need(index>=0,"Actual school");
                var room=new SubViewport{OwnWorld3D=true,Size=new Vector2I(1280,720),
                    RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled};
                fixture.AddChild(room);liveRoom=room;
                var q=new Expedition{inDojo=true,j=source.Rehearsal(index),wardrobe=Wardrobe.Starter(route)};
                room.AddChild(q);q.SetPhysicsProcess(false);await Frames(4);
                Need(q.releaseSilhouetteEnabled==literal,"Actual flag state in real rehearsal");
                q.camera.Current=true;
                void V()=>q._UnhandledInput(new InputEventKey{Keycode=Key.V,Pressed=true});

                async Task<SilhouetteResult> Run(bool enabled,Vector2I resolution,float z,bool reduced=false,
                    bool guardControl=false,bool duelControl=false,bool mouseControl=false)
                {
                    room.Size=resolution;
                    q.EndRegalia();q.release=new();
                    // ResetDojo clears transient actors/cooldowns, not the
                    // ordinary rehearsal's persistent mastery counters.
                    // ApplyDamage -> Learn(Arts) records a live use; the
                    // first rank adds 2%, which changes a Red Loom Arts
                    // release hit but not a Rime Crown Hoho release hit.
                    // Each paired trial starts a genuinely new legal rehearsal.
                    q.j=source.Rehearsal(index);
                    q.Refit();q.ResetDojo();
                    q.releaseSilhouetteEnabled=enabled;q.cinematic=!reduced;
                    q.dojoDuel=duelControl;q.zoom=z;q.time=20;q.camera.Fov=62;
                    q.cameraLift=q.body.Position.Y;q.bossView=0;
                    q.guard=guardControl;q.camera.Current=true;
                    // Legal unsaveable school rehearsal creation path, actual V
                    // advances the ordinary stage (no injected release flags).
                    await Frames(2);
                    for(int i=0;i<(route==1?2:3);i++)V();
                    Need(q.Released&&q.releaseRevealPower==(reduced?-1:1)&&q.player.RegaliaFx is { }&&
                        (route==1?q.release.Bankai:q.release.Vollstandig),"Actual accepted named peak "+name);
                    var owner=q.player.RegaliaFx!;
                    var parts=owner.ReleaseSilhouetteMeshes();
                    Need(parts.Length>=2&&parts.Length<=12&&parts.All(p=>p.IsInsideTree()),"Real owned selected solid meshes "+name);
                    Need(q.camera.GetViewport().GetVisibleRect().Size==(Vector2)resolution,"Actual requested native viewport dimensions");
                    bool expected=enabled&&!reduced&&!guardControl&&!duelControl;
                    Need((q.releaseSilhouetteOwner==owner)==expected,"Real accepted capture eligibility "+name);
                    if(mouseControl)
                    {
                        q._UnhandledInput(new InputEventMouseMotion{Relative=new Vector2(1,0)});
                        Need(q.releaseSilhouetteOwner==null,"Mouse override cancels actual reveal");
                    }
                    int points=0,clipped=0,safe=0;
                    float maxExtra=0,maxLead=0,maxStep=0;
                    Vector3 previous=Vector3.Zero;
                    const float dt=1f/60;
                    Vector3 SampleAim()
                    {
                        return Flat(q.body.Position)+Vector3.Up*(q.cameraLift+1.48f);
                    }
                    {
                        for(int k=1;k<=60;k++)
                        {
                            q.time+=dt;q.TickRelease(dt);q.player.Pose(q.time,dt,false,q.guard);
                            var aim=SampleAim();float tilt=q.pitch;
                            var lens=q.FrameCombat(dt,ref aim,ref tilt);
                            var end=aim+(-q.Forward.Rotated(Vector3.Up,lens.Y)*Mathf.Cos(tilt)+Vector3.Up*Mathf.Sin(tilt))*q.zoom*lens.X;
                            var ordinaryAim=aim;float ordinaryRadius=aim.DistanceTo(end);
                            q.FrameReleaseSilhouette(ref aim,ref end,dt);
                            maxExtra=Mathf.Max(maxExtra,aim.DistanceTo(end)-ordinaryRadius);
                            maxLead=Mathf.Max(maxLead,aim.DistanceTo(ordinaryAim));
                            q.PlaceCombatCamera(aim,end,dt);q.camera.LookAt(aim);q.camera.RotateObjectLocal(Vector3.Back,lens.Z);
                            if(previous!=Vector3.Zero)maxStep=Mathf.Max(maxStep,q.camera.Position.DistanceTo(previous));
                            previous=q.camera.Position;
                            if(k<8||k>52)continue;
                            var actual=new Vector3[102];int n=owner.ReleaseSilhouettePoints(parts,actual);
                            for(int i=0;i<n;i++)
                            {
                                points++;
                                var uv=q.camera.UnprojectPosition(actual[i])/(Vector2)resolution;
                                if(q.camera.IsPositionBehind(actual[i])||uv.X<0||uv.X>1||uv.Y<0||uv.Y>1)clipped++;
                                else if(uv.X>=.05f&&uv.X<=.95f&&uv.Y>=.05f&&uv.Y<=.95f)safe++;
                            }
                        }
                        Need(q.releaseSilhouetteOwner==null&&q.releaseSilhouetteLead==Vector3.Zero&&q.releaseSilhouetteExtra==0,
                            "Actual reveal expires without retained owner");
                        Need(maxExtra<=2.401f&&maxLead<=.551f,"Actual bounded fit");
                        // Real existing bound action after the presentation;
                        // compare the actual same hit and state in both arms.
                        int n0=q.dojoDamage;
                        int artsCount=q.j.Count(Discipline.Arts),artsRank=q.j.Rank(Discipline.Arts);
                        Need(artsCount==0&&artsRank==0,"Fresh ordinary rehearsal mastery before actual hit");
                        q.guard=false;
                        var key=q.j.KeyForArt(1);
                        Need(int.TryParse(key,out int button),"Actual art binding");
                        q._UnhandledInput(new InputEventKey{Keycode=(Key)((int)Key.Key0+button),Pressed=true});
                        return new(points,clipped,safe,maxExtra,maxLead,q.life,q.energy,q.release.Remaining,
                            q.dojoDamage-n0,q.cooldown[0],q.body.Position,q.yaw,owner.Stage,q.camera.Position,q.camera.Fov,maxStep,
                            artsCount,artsRank,q.j.Count(Discipline.Arts),q.j.Rank(Discipline.Arts));
                    }
                }

                static bool Authority(SilhouetteResult a,SilhouetteResult b)=>
                    a.Points==b.Points&&a.HP==b.HP&&a.SP==b.SP&&a.Remaining==b.Remaining&&a.Damage==b.Damage&&
                    a.Cooldown==b.Cooldown&&a.Position==b.Position&&a.Yaw==b.Yaw&&a.Stage==b.Stage&&a.LastCamera.IsEqualApprox(b.LastCamera)&&a.LastFov==b.LastFov&&
                    a.ArtsCountBefore==b.ArtsCountBefore&&a.ArtsRankBefore==b.ArtsRankBefore&&
                    a.ArtsCountAfter==b.ArtsCountAfter&&a.ArtsRankAfter==b.ArtsRankAfter;
                foreach(var (resolution,z) in new[]{(new Vector2I(1280,720),2.4f),(new Vector2I(2560,1080),2.4f),
                    (new Vector2I(1280,720),6.8f)})
                {
                    var a=await Run(false,resolution,z);var b=await Run(true,resolution,z);
                    Need(Authority(a,b)&&a.Damage>0&&a.ArtsCountAfter==1&&a.ArtsRankAfter==1,
                        "Exact release, position, clock, SP, actual hit, fresh mastery and expiry parity "+name+" "+a+" / "+b);
                    if(a.Clipped==0)
                        Need(b.Clipped==0&&b.MaxRadius<.001f&&b.MaxLead<.001f,
                            "Baseline already fits: candidate must stay ordinary "+name);
                    else
                    {
                        // Actual crop, not near margins, earns this test.
                        Need(b.Clipped<a.Clipped&&b.Clipped<=a.Clipped*.80f&&b.Safe>=a.Safe&&
                            b.TotalStep<.71f,"Actual improvement and bounded frame motion "+name+" "+a+" / "+b);
                        improved++;
                    }
                    cases++;
                    GD.Print($"RELEASE SILHOUETTE {name} {resolution} zoom={z:F1} points={a.Points} clipped={a.Clipped}->{b.Clipped} safe={a.Safe}->{b.Safe} max +radius={b.MaxRadius:F2} lead={b.MaxLead:F2} step={b.TotalStep:F3} actualDamage={a.Damage}/{b.Damage} Arts={a.ArtsCountBefore}/{a.ArtsRankBefore}->{a.ArtsCountAfter}/{a.ArtsRankAfter}");
                }
                if(name=="Rime Crown")
                {
                    var resolution=new Vector2I(1280,720);
                    // Ordinary reduced/danger/guard controls are paired,
                    // as is actual mouse cancellation and real outward wall.
                    foreach(int mode in new[]{0,1,2,3})
                    {
                        var a=await Run(false,resolution,2.4f,mode==0,mode==1,mode==2,mode==3);
                        var b=await Run(true,resolution,2.4f,mode==0,mode==1,mode==2,mode==3);
                        Need(Authority(a,b)&&a.Clipped==b.Clipped&&b.MaxRadius<.001f&&b.MaxLead<.001f,
                            "Actual original control camera "+mode+" "+a+" / "+b);
                        cases++;
                    }
                    q.EndRegalia();q.release=new();q.Refit();q.ResetDojo();
                    q.releaseSilhouetteEnabled=true;q.cinematic=true;q.dojoDuel=false;q.guard=false;
                    q.zoom=2.4f;q.time=20;q.camera.Fov=62;q.cameraLift=q.body.Position.Y;
                    await Frames(2);V();V();
                    Need(q.releaseSilhouetteOwner!=null,"Actual accepted wall trial");
                    var owner=q.releaseSilhouetteOwner!;
                    bool wallProof=false;
                    for(int step=1;step<=43;step++)
                    {
                        const float dt=1f/60;
                        q.time+=dt;q.TickRelease(dt);q.player.Pose(q.time,dt,false,false);
                        var ordinaryAim=Flat(q.body.Position)+Vector3.Up*(q.cameraLift+1.48f);
                        float tilt=q.pitch;var lens=q.FrameCombat(dt,ref ordinaryAim,ref tilt);
                        var ordinaryEnd=ordinaryAim+(-q.Forward.Rotated(Vector3.Up,lens.Y)*Mathf.Cos(tilt)+Vector3.Up*Mathf.Sin(tilt))*q.zoom*lens.X;
                        var proposedAim=ordinaryAim;var proposedEnd=ordinaryEnd;
                        q.FrameReleaseSilhouette(ref proposedAim,ref proposedEnd,dt);
                        float extra=proposedAim.DistanceTo(proposedEnd)-ordinaryAim.DistanceTo(ordinaryEnd);
                        if(extra<.13f)continue;
                        var axis=(ordinaryEnd-ordinaryAim).Normalized();
                        var wall=new StaticBody3D{CollisionLayer=1,CollisionMask=0,
                            Position=ordinaryEnd+axis*.075f};
                        wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(5,5,.04f)},Rotation=Vector3.Up*q.yaw});
                        q.worldActors.AddChild(wall);await Frames(3);
                        try
                        {
                            Need(q.LockShotClear(ordinaryAim,ordinaryEnd)&&!q.LockShotClear(proposedAim,proposedEnd),
                                "Actual wall intercepts only optional farther camera arm");
                            // Preserve accepted owner; restore the prior fit
                            // for the exact same native pose and camera sample.
                            q.releaseSilhouetteLead=proposedAim-ordinaryAim;
                            q.releaseSilhouetteExtra=extra;
                            var a=ordinaryAim;var e=ordinaryEnd;
                            q.FrameReleaseSilhouette(ref a,ref e,dt);
                            Need(a==ordinaryAim&&e==ordinaryEnd&&q.releaseSilhouetteOwner==null,
                                "Actual wall falls back to exact ordinary camera");
                            wallProof=true;
                        }
                        finally{wall.QueueFree();await Frames(3);}
                        break;
                    }
                    Need(wallProof,"Actual cropped release established outward wall test");
                    q.EndRegalia();q.release=new();q.Refit();q.ResetDojo();
                    q.releaseSilhouetteEnabled=true;q.cinematic=true;q.dojoDuel=false;q.guard=false;
                    q.time=20;await Frames(2);V();V();
                    Need(q.releaseSilhouetteOwner!=null,"Actual accepted movement trial");
                    var before=q.body.Position;q.body.Velocity=Vector3.Right*2;
                    q.body.MoveAndSlide();
                    Need(q.body.Position.DistanceTo(before)>.001f,"Actual physical motion");
                    q.player.LocalMotion=Flat(q.body.GetRealVelocity());
                    var movedAim=q.body.Position+Vector3.Up*1.48f;var movedEnd=movedAim+Vector3.Back*2.4f;
                    var oldAim=movedAim;var oldEnd=movedEnd;
                    q.FrameReleaseSilhouette(ref movedAim,ref movedEnd,1f/60);
                    Need(movedAim==oldAim&&movedEnd==oldEnd&&q.releaseSilhouetteOwner==null,"Actual physical movement returns exact ordinary camera");
                    q.ResetDojo();q.releaseSilhouetteEnabled=true;q.cinematic=true;q.dojoDuel=false;q.guard=false;
                    Need(q.release.Start(q.j)&&q.release.Advance(q.j),"Fixture direct peak hydration start");
                    q.ShowRegalia();
                    Need(q.releaseSilhouetteOwner==null,"Ordinary refit/hydration cannot arm a new camera");
                }
                room.QueueFree();await Frames(5);liveRoom=null;
                Need(!GodotObject.IsInstanceValid(room)&&!GodotObject.IsInstanceValid(q),"Real rehearsal and owner viewport disposed");
            }
            Need(improved>=2,"At least two actual baseline crop cases required; no speculative camera feature");
            GD.Print($"RELEASE SILHOUETTE CHECK COMPLETE literal={literal} pairs={cases} actual crop improvements={improved}, native projections not pixels");
            fixture.GetTree().Quit();
        }
        catch(Exception ex)
        {
            GD.PushError(ex.ToString());
            if(GodotObject.IsInstanceValid(liveRoom)){liveRoom!.QueueFree();await Frames(5);}
            fixture.GetTree().Quit(1);
        }
    }
}
