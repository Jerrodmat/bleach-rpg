using Godot;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Adventure;

public partial class ReleaseCharacterActingCheck:Node3D
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/release-character-acting-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated release-character-acting-test profile");GetTree().Quit(1);return;}
        Callable.From(()=>{_=Expedition.CheckReleaseCharacterActing(this);}).CallDeferred();
    }
}

internal sealed partial class Actor
{
    internal readonly record struct CharacterActingAuthority(Transform3D Upper,Transform3D Right,Transform3D Left,
        Transform3D RightElbow,Transform3D LeftElbow,Transform3D Socket,Vector3 Foot0,Vector3 Foot1,
        float Focus,float Voice,float Gaze,float Pain,float Smile,float Blink,Vector3 Chin,
        float AttackAge,AttackBeat Beat,int Step,float Mix);
    internal readonly record struct CharacterActingPose(CharacterActingAuthority Authority,Quaternion Head,float[] Weights,
        float[]? Second,float[]? Almighty,bool Armed,bool Unfold,bool Fold);
    internal CharacterActingPose CaptureCharacterActing()
    {
        static float[] Weights(MeshInstance3D eye)=>Enumerable.Range(0,eye.GetBlendShapeCount()).Select(eye.GetBlendShapeValue).ToArray();
        return new(new(Rig.UpperBodyPivot.Transform,Rig.RightArmPivot.Transform,Rig.LeftArmPivot.Transform,
            elbows[1].Transform,elbows[0].Transform,Rig.WeaponSocket.GlobalTransform,feet[0].Position,feet[1].Position,
            focusAmount,voiceAmount,gaze,painAmount,smileAmount,blinkAmount,chin,attackAge,attackBeat,StrikeStep,currentMix),
            head.Quaternion,expression!=null?Weights(expression):[],
            secondEye!=null?Weights(secondEye):null,
            RegaliaFx?.AlmightyEyes is {} iris&&GodotObject.IsInstanceValid(iris)?Weights(iris):null,
            ReleaseCharacterActingArmed,releaseCharacterUnfold,releaseCharacterFold);
    }
}

public partial class Expedition
{
    enum ReleaseActingTrial{Quiet,Guard,Attack,Move,Hit,Reduced}
    readonly record struct CharacterActingGame(float Life,float SP,float Remaining,float Cooldown,int Damage,
        Vector3 Body,Vector3 Velocity,float Yaw,Vector3 Model,bool Released,Manifestation Stage,bool Ending,
        float Age, float Gather,float Spread);
    readonly record struct CharacterActingSample(CharacterActingGame Game,Actor.CharacterActingPose Pose,int Phase);
    protected internal static async Task CheckReleaseCharacterActing(Node3D fixture)
    {
        static void Need(bool good,string detail){if(!good)throw new InvalidOperationException(detail);}
        async Task Frames(int n=3){for(int i=0;i<n;i++)await fixture.ToSignal(fixture.GetTree(),SceneTree.SignalName.PhysicsFrame);}
        static void Face(Actor.CharacterActingPose p)
        {
            Need(p.Weights.Length==7&&p.Weights.All(w=>float.IsFinite(w)&&w>=0&&w<=1.0001f)&&
                p.Weights.Sum()<=1.0001f,"Actual seven normalized facial weights");
            if(p.Second is {} second)Need(second.Length==7&&second.SequenceEqual(p.Weights),"Actual second mask eye morphology");
            if(p.Almighty is {} iris)Need(iris.Length==7&&iris.SequenceEqual(p.Weights),"Actual Almighty iris morphology");
        }
        SubViewport? live=null;
        try
        {
            bool literal=OS.GetCmdlineUserArgs().Contains("release-character-acting");
            int cases=0;float fierce=0,restrained=0;
            foreach(var (route,name,activations) in new[]{
                (1,"Night Arc",2),(1,"Still Mirror",2),(2,"Polar Shift",3),(2,"Forked Future",3),
                (3,"Choir Maw",1),(4,"Giant Cuff",1),(5,"Blue Prowler",2),(5,"Dark Pinion",2)})
            {
                var source=new Journey();source.Choose(route);
                int index=Array.FindIndex(SchoolCatalog.Routes[route],s=>s.Name==name);
                Need(index>=0,"Actual school identity "+name);
                var room=new SubViewport{OwnWorld3D=true,Size=new(1280,720),RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled};
                fixture.AddChild(room);live=room;
                var q=new Expedition{inDojo=true,j=source.Rehearsal(index),wardrobe=Wardrobe.Starter(route)};
                room.AddChild(q);q.SetPhysicsProcess(false);await Frames(4);
                Need(q.releaseCharacterActingEnabled==literal,"Actual flag literal");
                void V()=>q._UnhandledInput(new InputEventKey{Keycode=Key.V,Pressed=true});
                async Task<List<CharacterActingSample>> Run(bool enabled,ReleaseActingTrial mode)
                {
                    // Fresh real legal rehearsal per arm. Never allow previously
                    // used mastery counters to change the paired combat hit.
                    q.EndRegalia();q.release=new();q.j=source.Rehearsal(index);q.Refit();q.ResetDojo();
                    q.releaseCharacterActingEnabled=enabled;q.cinematic=mode!=ReleaseActingTrial.Reduced;
                    q.dojoDuel=false;q.guard=false;q.body.Velocity=Vector3.Zero;q.player.LocalMotion=Vector3.Zero;
                    q.player.InAir=q.player.Flying=q.player.Dashing=false;q.player.VerticalSpeed=0;
                    q.time=19;await Frames(2);
                    const float dt=1f/60;
                    for(int i=0;i<60;i++){q.time+=dt;q.player.Pose(q.time,dt,false,false);}
                    for(int i=0;i<activations;i++)V();
                    Need(q.Released&&q.player.RegaliaFx is {}&&q.release.Remaining==ReleaseState.Duration,
                        "Actual successful V "+name);
                    var owner=q.player.RegaliaFx!;
                    Need(owner.Visual.Equipped?.Name==name&&
                        (route==1?q.release.Bankai:route==2?q.release.Vollstandig:route==5?q.release.Segunda:true),
                        "Actual legal requested stage "+name);
                    Need(q.player.ReleaseCharacterActingArmed==(enabled&&mode!=ReleaseActingTrial.Reduced),"Actual accepted owner gate");
                    if(name=="Forked Future")Need(owner.AlmightyEyes!=null,"Actual advanced in-game Almighty iris owner");
                    if(route==3)Need(q.player.CaptureCharacterActing().Second is {Length:7},"Actual Hollow secondary mask eye");
                    var trace=new List<CharacterActingSample>();
                    void Step(int phase)
                    {
                        q.time+=dt;q.TickRelease(dt);
                        q.player.Pose(q.time,dt,q.player.LocalMotion.LengthSquared()>.04f,q.guard);
                        var p=q.player.CaptureCharacterActing();Face(p);
                        var r=q.player.RegaliaFx;
                        trace.Add(new(new(q.life,q.energy,q.release.Remaining,q.cooldown[0],q.dojoDamage,
                            q.body.Position,q.body.Velocity,q.yaw,q.player.Root.Position,q.Released,
                            r?.Stage??Manifestation.None,r?.Ending??false,r?.RevealAge??0,r?.Gather??0,r?.Spread??0),p,phase));
                    }
                    for(int i=1;i<=60;i++)
                    {
                        if(i==12)
                        {
                            switch(mode)
                            {
                                case ReleaseActingTrial.Guard:q.guard=true;q.GuardCancel();break;
                                case ReleaseActingTrial.Attack:
                                    Need(int.TryParse(q.j.KeyForArt(1),out int key),"Actual bound art");
                                    int before=q.dojoDamage;
                                    q._UnhandledInput(new InputEventKey{Keycode=(Key)((int)Key.Key0+key),Pressed=true});
                                    Need(q.dojoDamage>before,"Actual immediate accepted damaging art");break;
                                case ReleaseActingTrial.Move:
                                    var from=q.body.Position;
                                    q.body.Velocity=Vector3.Right*2;q.body.MoveAndSlide();
                                    Need(q.body.Position.DistanceTo(from)>.001f,"Actual physical motion");
                                    q.player.LocalMotion=Flat(q.body.GetRealVelocity());break;
                                case ReleaseActingTrial.Hit:
                                    float hp=q.life;
                                    q.Hurt(8,q.foes[0]);
                                    Need(q.life<hp&&q.life>0,"Actual accepted nonlethal damage");break;
                            }
                        }
                        Step(0);
                        if(i==12&&mode is ReleaseActingTrial.Guard or ReleaseActingTrial.Attack or ReleaseActingTrial.Move or ReleaseActingTrial.Hit)
                            Need(!trace[^1].Pose.Unfold,"Actual interruption yields face immediately "+mode);
                    }
                    if(mode!=ReleaseActingTrial.Quiet)return trace;
                    Need(q.player.RegaliaFx==owner&&!owner.Ending,"Original owner retained before expiry");
                    // Advance the real release clock (not injected flags) to
                    // its final .13 seconds; no skipped attacks or contacts.
                    float skip=q.release.Remaining-.13f;
                    q.time+=skip;q.TickRelease(skip);q.player.Pose(q.time,dt,false,false);
                    Need(q.Released&&q.release.Remaining>.1f&&q.release.Remaining<.15f,"Actual final release clock");
                    for(int i=1;i<=76;i++)Step(1);
                    Need(!q.Released&&q.player.RegaliaFx==null&&!q.player.ReleaseCharacterActingArmed,
                        "Original Fold expiry and exact owner retirement");
                    return trace;
                }

                async Task<(float Exert,float Focus)> Pair(ReleaseActingTrial mode)
                {
                    var a=await Run(false,mode);var b=await Run(true,mode);
                    Need(a.Count==b.Count,"Equal exact actual sample count");
                    float maxHead=0,maxFace=0,foldHead=0,foldFace=0,exert=0,focus=0,prior=0,maxStep=0;
                    for(int i=0;i<a.Count;i++)
                    {
                        var old=a[i];var fresh=b[i];
                        Need(old.Game==fresh.Game&&old.Pose.Authority==fresh.Pose.Authority,
                            "Paired actual combat/weapon/rig/ordinary face state "+name+" "+mode+" frame "+i+
                            " old="+old.Game+" new="+fresh.Game);
                        float h=old.Pose.Head.AngleTo(fresh.Pose.Head);
                        float delta=old.Pose.Weights.Zip(fresh.Pose.Weights).Sum(v=>Mathf.Abs(v.First-v.Second));
                        Need(h<=.201f,"Bounded actual head offset "+h);
                        if(fresh.Phase==0)
                        {
                            maxHead=Mathf.Max(maxHead,h);maxFace=Mathf.Max(maxFace,delta);
                            exert=Mathf.Max(exert,fresh.Pose.Weights[2]);focus=Mathf.Max(focus,fresh.Pose.Weights[0]);
                            maxStep=Mathf.Max(maxStep,Mathf.Abs(h-prior));prior=h;
                            if(mode==ReleaseActingTrial.Reduced||i>=11&&mode!=ReleaseActingTrial.Quiet)
                                Need(h<.001f&&delta<.0001f,"Exact original action/reduced face on interrupt "+mode+" frame "+i);
                        }
                        else if(fresh.Game.Ending)
                        {foldHead=Mathf.Max(foldHead,h);foldFace=Mathf.Max(foldFace,delta);}
                        if(!fresh.Game.Released&&!fresh.Game.Ending&&fresh.Phase==1)
                            Need(h<.001f&&delta<.0001f,"Exact ordinary face after owner retirement");
                    }
                    if(mode==ReleaseActingTrial.Quiet)
                    {
                        Need(maxHead>.06f&&maxFace>.30f&&maxStep<.10f&&foldHead>.04f&&foldFace>.12f,
                            "Meaningful actual reveal/fold acting and continuity "+name+" "+maxHead+"/"+maxFace+"/"+foldHead+"/"+foldFace);
                        Need(a[59].Pose.Head.AngleTo(b[59].Pose.Head)<.001f&&
                            a[59].Pose.Weights.SequenceEqual(b[59].Pose.Weights),"Exact ordinary face by reveal end");
                    }
                    GD.Print($"RELEASE CHARACTER {name} {mode} actual head={maxHead:F3} face={maxFace:F3} exert={exert:F3} focus={focus:F3} fold={foldHead:F3}/{foldFace:F3} maxstep={maxStep:F3}");
                    cases++;
                    return(exert,focus);
                }

                var peak=await Pair(ReleaseActingTrial.Quiet);
                if(name=="Night Arc")fierce=peak.Exert;
                if(name=="Still Mirror")restrained=peak.Exert;
                if(name=="Forked Future")Need(q.player.CpuVisualActualSkeletonForReleaseActing(),"Actual native Quincy rig");
                if(name=="Night Arc")
                {
                    foreach(var mode in new[]{ReleaseActingTrial.Guard,ReleaseActingTrial.Attack,ReleaseActingTrial.Move,
                        ReleaseActingTrial.Hit,ReleaseActingTrial.Reduced})await Pair(mode);
                    q.ResetDojo();q.releaseCharacterActingEnabled=true;q.cinematic=true;
                    q.release=new();V();
                    Need(!q.Released&&!q.player.ReleaseCharacterActingArmed,"Rejected V cannot cue");
                    q.release.Land(true,false,false,false);
                    Need(q.release.Start(q.j),"Fixture direct hydrate existing state");
                    q.ShowRegalia();
                    Need(!q.player.ReleaseCharacterActingArmed,"Refit/replica-like direct hydration cannot cue");
                }
                room.QueueFree();await Frames(5);live=null;
                Need(!GodotObject.IsInstanceValid(room)&&!GodotObject.IsInstanceValid(q),"Real rehearsal owner retired");
            }
            Need(fierce>.55f&&restrained<.17f&&fierce-restrained>.45f,"Actually distinct forceful and restrained identity");
            GD.Print($"RELEASE CHARACTER ACTING CHECK COMPLETE literal={literal} pairs={cases} fierce={fierce:F3} restrained={restrained:F3} actual morph/rig/clock not pixels");
            fixture.GetTree().Quit();
        }
        catch(Exception ex)
        {
            GD.PushError(ex.ToString());
            if(GodotObject.IsInstanceValid(live)){live!.QueueFree();await Frames(5);}
            fixture.GetTree().Quit(1);
        }
    }
}

internal sealed partial class Actor
{
    internal bool CpuVisualActualSkeletonForReleaseActing()=>useSkeleton;
}
