using Godot;
using System.IO;
using System.Reflection;

namespace Adventure;

public partial class TwinRiversActingCheck : Node3D
{
    public override void _Ready()
    {
        string root=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/twin-rivers-acting-test"));
        string data=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
        if(DisplayServer.GetName()!="headless"||!data.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {
            GD.PrintErr("Use an isolated Twin Rivers headless test profile.");
            GetTree().Quit(1);
            return;
        }
        Callable.From(()=>{_=Expedition.CheckTwinRiversActing(this);}).CallDeferred();
    }
}

internal sealed partial class Actor
{
    internal (float Right,float Left) RiversPalmHeights()
    {
        if(!useSkeleton||bones.GetBoneCount()<21||TwinBladeSocket==null||
            TwinBladeSocket.GetParent()!=elbows[0]||Rig.WeaponSocket.GetParent()!=wrist)
            throw new InvalidOperationException("Missing native wrist or articulated rig");
        for(int i=0;i<2;i++)
        {
            var joint=bones.GetBonePoseRotation(limbs[i].Elbow);
            if(!joint.IsFinite()||joint.AngleTo(elbows[i].Quaternion)>.004f)
                throw new InvalidOperationException("Bone differs from current elbow");
        }
        Vector3 Local(Vector3 p)=>Rig.UpperBodyPivot.ToLocal(p);
        return (Local(wrist.GlobalPosition).Y,Local(TwinBladeSocket.GlobalPosition).Y);
    }
}

public partial class Expedition
{
    readonly record struct RiversGame(float Hp,float Energy,float Clock,float Recovery,float Cooldown,
        float Dash,float Dodge,int Damage,int TargetHp,Vector3 Position,Vector3 Velocity,int Step,
        bool Confirmed,Manifestation Stage,float Age,float Gather,float Spread);
    readonly record struct RiversPose(RiversGame Game,Quaternion Right,Quaternion Left,
        Vector3 Chest,float RightY,float LeftY,bool Armed);

    internal static async Task CheckTwinRiversActing(Node3D fixture)
    {
        const float dt=1f/60f;
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        // Optional fields allow a pristine v123 baseline. The paired control
        // changes only the opt-in switch. No release/acting state is forged.
        var gate=typeof(Expedition).GetField("twinRiversActingEnabled",flags);
        var sourceField=typeof(ReleaseRegalia).GetField("TwinRiversSource",flags);
        bool candidate=OS.GetCmdlineUserArgs().Contains("--twin-rivers-draw");
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Frames(int n=1){for(int i=0;i<n;i++)await fixture.ToSignal(fixture.GetTree(),SceneTree.SignalName.PhysicsFrame);}
        SubViewport? room=null;
        int pairs=0,cordFrames=0;
        float worstEnd=0,worstJoin=0;
        string stage="start";
        void Cord(Actor actor)
        {
            if(actor.RegaliaFx?.TwinVisible!=true)return;
            var right=actor.Rig.WeaponSocket.GetNode<MeshInstance3D>("SpiritEdge/Canon_Sogyo_Right");
            var left=actor.TwinBladeSocket!.GetNode<MeshInstance3D>("Canon_Sogyo_Left");
            var rope=actor.Root.GetNode<MultiMeshInstance3D>("Manifestation/Sogyo_RedCord");
            var tags=actor.Root.GetNode<MultiMeshInstance3D>("Manifestation/Sogyo_Plaques");
            var data=rope.Multimesh.Buffer;var ornaments=tags.Multimesh.Buffer;
            Need(rope.Visible&&tags.Visible&&data.Length==288&&ornaments.Length==60&&
                data.All(float.IsFinite)&&ornaments.All(float.IsFinite),"native cord and plaque payload");
            Vector3 End(int i,float sign)
            {
                int p=i*12;
                var center=new Vector3(data[p+3],data[p+7],data[p+11]);
                var axis=new Vector3(data[p+1],data[p+5],data[p+9]);
                return rope.ToGlobal(center+axis*(.5f*sign));
            }
            worstEnd=Mathf.Max(worstEnd,End(0,-1).DistanceTo(right.ToGlobal(new(0,-.35f,0))));
            worstEnd=Mathf.Max(worstEnd,End(23,1).DistanceTo(left.ToGlobal(new(0,-.35f,0))));
            for(int i=1;i<24;i++)worstJoin=Mathf.Max(worstJoin,End(i-1,1).DistanceTo(End(i,-1)));
            Need(worstEnd<.004f&&worstJoin<.004f&&right.GlobalPosition.DistanceTo(left.GlobalPosition)>.07f,
                "cord detachment or overlapping grips");
            cordFrames++;
        }

        try
        {
            var seed=new Journey();seed.Choose(1);
            foreach(string mode in new[]{"quiet","reduced","other","advanced","refit","guard","hit","move","cast","lower-motion"})
            {
                stage=mode;
                string school=mode=="other"?"Night Arc":"Twin Rivers";
                int index=Array.FindIndex(SchoolCatalog.Routes[1],s=>s.Name==school);
                Need(index>=0,"school index");
                room=new SubViewport{OwnWorld3D=true,Size=new(1280,720),RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled};
                fixture.AddChild(room);
                var q=new Expedition{inDojo=true,j=seed.Rehearsal(index),wardrobe=Wardrobe.Starter(1)};
                room.AddChild(q);q.SetPhysicsProcess(false);await Frames(4);
                Need((gate?.GetValue(q) is true)==candidate,"literal opt-in flag");
                bool eligible=mode is not ("reduced" or "other" or "advanced" or "refit");
                void Press(Key key)
                {
                    using var e=new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true};
                    q._UnhandledInput(e);
                }
                async Task<List<RiversPose>> Run(bool enabled)
                {
                    q.EndRegalia();q.release=new();q.j=seed.Rehearsal(index);q.Refit();q.ResetDojo();
                    gate?.SetValue(q,enabled);
                    q.cinematic=mode!="reduced";q.guard=q.dojoDuel=false;
                    q.time=19;await Frames(2);
                    q.body.Velocity=Vector3.Down*2;q.body.MoveAndSlide();q.body.Velocity=Vector3.Zero;
                    Need(q.body.IsOnFloor(),"real rehearsal floor");
                    for(int i=0;i<60;i++){q.time+=dt;q.player.Pose(q.time,dt,false);}
                    Press(Key.V);
                    if(mode=="advanced")Press(Key.V);
                    if(mode=="refit")q.ShowRegalia();
                    var owner=q.player.RegaliaFx??throw new InvalidOperationException("missing V owner");
                    Need(q.Released&&owner.Visual.Equipped?.Name==school&&q.release.Bankai==(mode=="advanced")&&
                        q.release.Remaining==ReleaseState.Duration,"actual accepted release");
                    bool Armed()=>ReferenceEquals(sourceField?.GetValue(owner),q);
                    Need(Armed()==(enabled&&eligible),"real V ownership");
                    var trace=new List<RiversPose>();
                    for(int tick=1;tick<=66;tick++)
                    {
                        if(tick==16)
                        {
                            switch(mode)
                            {
                                case "guard":
                                    q.guard=true;q.GuardCancel();break;
                                case "hit":
                                    float before=q.life;q.Hurt(8,q.foes[0]);
                                    Need(q.life<before&&q.life>0,"accepted hit");break;
                                case "move":
                                    var origin=q.body.Position;
                                    q.body.Velocity=Vector3.Right*2;q.body.MoveAndSlide();
                                    Need(q.body.Position.DistanceTo(origin)>.001f,"actual physical step");
                                    q.player.LocalMotion=Flat(q.body.GetRealVelocity());break;
                                case "cast":
                                    Need(int.TryParse(q.j.KeyForArt(1),out int key),"bound core art");
                                    Press((Key)((int)Key.Key0+key));
                                    Need(q.dojoDamage>0&&q.cooldown[0]>0,"accepted paying attack");break;
                                case "lower-motion":q.cinematic=false;break;
                            }
                        }
                        if(tick==19)
                        {
                            q.guard=false;q.player.LocalMotion=Vector3.Zero;
                            if(mode=="lower-motion")q.cinematic=true;
                        }
                        q.time+=dt;q.TickRelease(dt);
                        q.player.Pose(q.time,dt,q.player.LocalMotion.LengthSquared()>.04f,q.guard);
                        Need(q.player.RegaliaFx==owner&&q.Released&&!owner.Ending,"active stage");
                        var h=q.player.RiversPalmHeights();var rig=q.player.Rig;
                        if(mode!="other")Cord(q.player);
                        trace.Add(new(new(q.life,q.energy,q.release.Remaining,q.recovery,q.cooldown[0],
                            q.dash,q.dodge,q.dojoDamage,q.foes[0].Hp,q.body.Position,q.body.Velocity,q.flow.Step,
                            q.flow.Confirmed,owner.Stage,owner.RevealAge,owner.Gather,owner.Spread),
                            rig.RightArmPivot.Quaternion,rig.LeftArmPivot.Quaternion,rig.UpperBodyPivot.Rotation,
                            h.Right,h.Left,Armed()));
                    }
                    Need(!Armed(),"no lingering arm");
                    if(mode=="quiet")
                    {
                        float skip=q.release.Remaining-.1f;
                        q.time+=skip;q.TickRelease(skip);
                        for(int i=0;i<70;i++)
                        {q.time+=dt;q.TickRelease(dt);q.player.Pose(q.time,dt,false);}
                        Need(!q.Released&&q.player.RegaliaFx==null&&!Armed(),"native fold retired");
                    }
                    return trace;
                }
                var old=await Run(false);
                var current=await Run(candidate);
                float left=0,right=0,chest=0,maxStep=0;
                for(int i=0;i<current.Count;i++)
                {
                    var a=old[i];var b=current[i];
                    Need(a.Game==b.Game,"changed gameplay or release envelope at frame "+i);
                    float dr=a.Right.AngleTo(b.Right),dl=a.Left.AngleTo(b.Left),dc=a.Chest.DistanceTo(b.Chest);
                    right=Mathf.Max(right,dr);left=Mathf.Max(left,dl);chest=Mathf.Max(chest,dc);
                    if(i>0)maxStep=Mathf.Max(maxStep,Mathf.Max(current[i-1].Left.AngleTo(b.Left),current[i-1].Right.AngleTo(b.Right)));
                    if(!candidate||!eligible||i>=15&&mode!="quiet"||b.Game.Age>=.87f)
                        Need(!b.Armed,"cancellation must not resume at frame "+i);
                    else Need(b.Armed,"premature release of gesture at frame "+i);
                    if(!candidate||!eligible||i>=62)
                        Need(dr<.005f&&dl<.005f&&dc<.002f,"native fallback / returned pose at frame "+i);
                }
                if(mode=="quiet"&&candidate)
                {
                    var lead=current[17];var answer=current[26];
                    Need(lead.RightY-lead.LeftY>.14f&&answer.LeftY-answer.RightY>.12f,"staggered opposing hand heights");
                    Need(right>.24f&&left>.35f&&chest>.1f&&maxStep<.45f,"readable continuous draw");
                }
                GD.Print($"TWIN RIVERS {mode} candidate={candidate} right={right:F3} left={left:F3} chest={chest:F3} step={maxStep:F3}");
                room.QueueFree();room=null;await Frames(3);pairs++;
            }
            Need(pairs==10&&cordFrames>300,"trial coverage");
            GD.Print($"TWIN RIVERS COMPLETE pairs={pairs} candidate={candidate} cordFrames={cordFrames} worstEnd={worstEnd:F6} worstJoin={worstJoin:F6}");
            fixture.GetTree().Quit();
        }
        catch(Exception error)
        {
            room?.QueueFree();GD.PushError(stage+" "+error);fixture.GetTree().Quit(1);
        }
    }
}
