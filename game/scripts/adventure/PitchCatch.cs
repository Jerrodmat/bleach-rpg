using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    // Existing Riverside club rigs and signed ball, not a new battle or
    // quest. The whole pitch session is transient and explicitly voluntary.
    PitchCatchRun? pitchCatch;
    Node3D? pitchCatchRoot,pitchCatchBall,pitchCatchRing;
    Label3D? pitchCatchSign;
    float pitchCatchPoseUntil;
    static Vector3 CatchPoint(System.Numerics.Vector3 p)=>new(p.X,p.Y,p.Z);
    static System.Numerics.Vector3 CatchValue(Vector3 p)=>new(p.X,p.Y,p.Z);
    bool PitchCatchActive=>pitchCatch!=null&&IsInstanceValid(pitchCatchRoot)&&
        !pitchCatchRoot!.IsQueuedForDeletion();
    bool PitchCatchQuiet=>j.AtPitchRally&&j.SevenLit&&!Online&&!OnlineBusy&&!PartyJoined&&!duel&&
        life>0&&!HasFieldActivity&&!Participating&&!Flying&&!AirWalking&&!InFlight&&body.IsOnFloor()&&
        PitchCatchRun.InField(CatchValue(body.Position))&&RallyQuiet();
    bool PitchCatchMayStart=>PitchCatchQuiet&&gathering=="Field"&&NearStreetPair()&&friends.Count==2&&
        friends.All(a=>a.Root.Visible)&&park!=null&&IsInstanceValid(park.Root)&&cheerEnds<=time;

    void OfferPitchCatch(VBoxContainer list)
    {
        if(!PitchCatchMayStart)return;
        Button(list,"Play catch with the club",BeginPitchCatch);
    }

    void BeginPitchCatch()
    {
        Close();
        if(!PitchCatchMayStart){Notify("Join the ball club on the field when it is quiet.");return;}
        EndPitchCatch();
        pitchCatch=new();
        pitchCatchRoot=new Node3D{Name="RiversideClubCatch"};park!.Root.AddChild(pitchCatchRoot);
        pitchCatchBall=SignedBall(pitchCatchRoot);
        pitchCatchBall.Name="ClubPracticeBall";
        pitchCatchRing=PitchProp(pitchCatchRoot,new TorusMesh
        {InnerRadius=.91f,OuterRadius=1.02f,Rings=32,RingSegments=6},Glow(Chalk),Vector3.Zero);
        pitchCatchRing.Name="CatchLandingCircle";
        pitchCatchSign=Actor.Label(pitchCatchRoot,"",0,Chalk);
        pitchCatchSign.Name="CatchLandingCue";pitchCatchSign.FontSize=31;
        pitchCatchSign.VisibilityRangeBegin=0;pitchCatchSign.VisibilityRangeEnd=46;
        gathering="Catch";
        RefreshPitchCatch();
        Notify("Three practice throws · Move to each ring · E as the ball reaches you");
    }

    void EndPitchCatch(string message="")
    {
        if(IsInstanceValid(pitchCatchRoot)){pitchCatchRoot!.Hide();pitchCatchRoot.QueueFree();}
        pitchCatch=null;
        pitchCatchRoot=pitchCatchBall=pitchCatchRing=null;pitchCatchSign=null;pitchCatchPoseUntil=0;
        if(gathering=="Catch")
        {
            foreach(var actor in friends)actor.Root.Hide();
            gathering="";
        }
        if(message.Length>0)Notify(message);
    }

    void RefreshPitchCatch()
    {
        if(pitchCatch is not {} run)return;
        pitchCatchBall!.Visible=run.Phase!=PitchCatchPhase.Complete;
        pitchCatchBall.Position=CatchPoint(run.Ball);
        pitchCatchBall.Rotation=Vector3.Right*(run.Age*17);
        pitchCatchRing!.Visible=run.Phase!=PitchCatchPhase.Complete;
        pitchCatchRing.Position=CatchPoint(run.Mark)+Vector3.Up*.11f;
        pitchCatchSign!.Position=CatchPoint(run.Mark)+Vector3.Up*.65f;
        pitchCatchSign.Text=run.Phase switch
        {
            PitchCatchPhase.Ready=>$"THROW {run.Catches+1}/3 · MOVE HERE",
            PitchCatchPhase.Flight=>run.Window?"E · CATCH!":"WATCH THE BALL",
            PitchCatchPhase.Miss=>"MISSED · E RETRY",
            _=>"THREE CAUGHT · WELL PLAYED"
        };
        pitchCatchSign.Modulate=run.Window?new Color("a2f4d9"):Chalk;
        pitchCatchRing.Scale=Vector3.One*(run.Window?1.16f:1);
    }

    // Called instead of the existing ambient pair's idle schedule only for
    // this activity. Their actual Field positions are already 148/151,-24.
    bool TickPitchCatch(float dt)
    {
        if(pitchCatch==null)return false;
        if(!PitchCatchActive||!PitchCatchQuiet||park==null||!IsInstanceValid(park.Root))
        {EndPitchCatch("Club catch ended · Return whenever the field is quiet");return false;}
        var run=pitchCatch!;
        if(run.Tick(dt)&&run.Phase==PitchCatchPhase.Miss)
            Notify("Missed · E to retry the same throw");
        RefreshPitchCatch();
        for(int i=0;i<2;i++)
        {
            var a=friends[i];
            a.Root.Show();
            a.Pos=CatchPoint(i==1?PitchCatchRun.Thrower:PitchCatchRun.Friend);
            a.Root.Rotation=Vector3.Up*Facing((i==1?CatchPoint(run.Mark):body.Position)-a.Pos);
            a.LocalMotion=Vector3.Zero;a.Pose(WorldTime,dt,false);
            if(i==1)
            {
                float wind=run.Phase==PitchCatchPhase.Ready?Mathf.SmoothStep(.6f,PitchCatchRun.ReadySeconds,run.Age):
                    run.Phase==PitchCatchPhase.Flight?1-Mathf.Clamp(run.Age/.35f,0,1):0;
                if(wind>0)a.PitchCatchGesture(wind,false);
            }
        }
        if(pitchCatchPoseUntil>time)player.PitchCatchGesture(Mathf.Clamp((pitchCatchPoseUntil-time)/.36f,0,1),true);
        return true;
    }

    string PitchCatchPrompt()
    {
        if(!PitchCatchActive||!PitchCatchQuiet)return "";
        var run=pitchCatch!;
        return run.Phase switch{
            PitchCatchPhase.Complete=>"E Play again · Backspace Leave club",
            PitchCatchPhase.Miss=>"E Retry throw · Backspace Leave club",
            PitchCatchPhase.Ready=>$"Move to ring · Throw {run.Catches+1}/3 · Backspace Leave",
            _ when run.Window=>"E Catch the ball · Backspace Leave",
            _=>"Watch the descending ball · Backspace Leave"
        };
    }
    bool TryPitchCatchInteract()
    {
        if(!PitchCatchActive)return false;
        if(!PitchCatchQuiet){EndPitchCatch();return false;}
        var run=pitchCatch!;
        if(run.Phase==PitchCatchPhase.Complete)
        {
            pitchCatch=new();RefreshPitchCatch();Notify("Three more practice throws");return true;
        }
        if(run.Retry()){RefreshPitchCatch();Notify("Watch the next ball");return true;}
        if(!run.Catch(CatchValue(body.Position),body.IsOnFloor()))
        {Notify(run.Window?"Move closer to the ball":"Wait for the descending ball");return true;}
        pitchCatchPoseUntil=time+.36f;
        audio.Play(AnimeSfxKind.HitImpact,.7f,-12);
        Pulse(body.Position,.85f,new Color("a2f4d9"),.24f);
        RefreshPitchCatch();
        Notify(run.Phase==PitchCatchPhase.Complete?"Three caught · The club cheers!":
            $"Caught {run.Catches}/3 · Watch the next throw");
        return true;
    }
}

internal sealed partial class Actor
{
    // Local presentation gesture only; never changes strike/guard/contact.
    internal void PitchCatchGesture(float weight,bool receiving)
    {
        if(weight<=0)return;
        Rig.RightArmPivot.Rotation=Rig.RightArmPivot.Rotation.Lerp(
            receiving?new Vector3(1.28f,0,.48f):new Vector3(1.55f,0,1.36f),weight);
        elbows[1].Rotation=elbows[1].Rotation.Lerp(new Vector3(1.1f,0,.14f),weight);
        if(receiving)
        {
            Rig.LeftArmPivot.Rotation=Rig.LeftArmPivot.Rotation.Lerp(new Vector3(1.28f,0,-.48f),weight);
            elbows[0].Rotation=elbows[0].Rotation.Lerp(new Vector3(1.1f,0,-.14f),weight);
        }
        DriveSkeleton(0);
    }
}
