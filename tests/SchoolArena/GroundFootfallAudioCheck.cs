using Godot;
using System.IO;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Adventure;

// Exact source-owned motion phase and actual planted gait blend on the
// old source too, independent of the candidate's audio observer.
internal sealed partial class Actor
{
    internal float FootfallTestStride=>stride;
    internal float FootfallTestPlant=>wind*(1-rush)*(1-air)*(1-currentMix);
}

public partial class GroundFootfallAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/ground-footfall-audio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated footfall audio test");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckGroundFootfallAudio();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckGroundFootfallAudio()
    {
        const float dt=1f/60;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string[] hashes=[
            "b495619f83ec89f1f117422a36cac8467a27587943480df0bf5db9d73aae0a85",
            "f76d5e1a8d4e6f823434ccb0efd7418594807f8d4f4240c9f9309eb27eeee8dc",
            "31d7325f6d54f148b9b2ef8eb52d900d10b65d2b93302d1392983e63256f0e97",
            "40083a8a5efe52bb15bcd1b4c9a37705b0d7f09eeeb373001b608521947ae30d"
        ];
        ulong[] resources=new ulong[4];
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.003f;
        static string Sha(byte[] pcm)=>Convert.ToHexString(SHA256.HashData(pcm)).ToLowerInvariant();
        static int Sample(byte[] pcm,int i)=>BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(2*i,2));
        AudioStreamPlayer[] Pool()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in Pool()){p.Stop();p.Stream=null;}}
        void KeyState(Key key,bool down)
        {
            using var e=new InputEventKey{Keycode=key,Pressed=down};
            Input.ParseInputEvent(e);
        }
        void ActualKey(Key key,bool down)
        {
            KeyState(key,down);
            // Actual existing key handler if native input propagation has
            // not yet reached it this frame; no synthetic movement flags.
            using var e=new InputEventKey{Keycode=key,Pressed=down};
            if(key==Key.Shift&&down&&!shifting||key==Key.Shift&&!down&&shifting||
                key==Key.Space&&down&&body.IsOnFloor())
                _UnhandledInput(e);
        }
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        int exitCode=0;bool gritty=false;bool excluded=false;
        float sinceResume=0;int steps=0,sprintSteps=0,warmCross=0;int lastFoot=-1;
        async Task<int> Tick(string phase,bool silent=false,bool steady=false)
        {
            await Frames(1);
            var before=body.Position;float startStride=player.FootfallTestStride;bool priorGround=body.IsOnFloor();
            ClearAudio();_PhysicsProcess(dt);
            float endStride=player.FootfallTestStride;
            int priorHalf=(int)Mathf.Floor(startStride/Mathf.Pi),afterHalf=(int)Mathf.Floor(endStride/Mathf.Pi);
            bool crossing=priorHalf!=afterHalf;
            float speed=Flat(body.GetRealVelocity()-FloorMotion).Length();
            float distance=Flat(body.Position-before-FloorMotion*dt).Length();
            sinceResume+=distance;
            var pool=Pool();Need(pool.Length==8,"Original eight ordinary voices");
            var heard=pool.Where(p=>p.Stream is AudioStreamWav x&&Array.IndexOf(hashes,Sha(x.Data))>=0).ToArray();
            Need(heard.Length<=1,"At most one current footfall per native pose");
            if(baseline||silent||excluded)Need(heard.Length==0,"No candidate footfall "+phase);
            else if(steady&&crossing&&priorGround&&body.IsOnFloor()&&speed>1&&
                player.FootfallTestPlant>.30f&&distance>.006f)
            {
                warmCross++;Need(heard.Length==1,"Actual steady plant missed sound "+phase+" speed="+speed);
            }
            if(heard.Length>0)
            {
                var voice=heard.Single();var clip=(AudioStreamWav)voice.Stream!;
                int index=Array.IndexOf(hashes,Sha(clip.Data));bool fast=Traveling&&speed>7.4f;
                Need(index==(gritty?2:0)+(afterHalf==1?1:0)&&priorGround&&body.IsOnFloor()&&crossing&&
                    player.FootfallTestPlant>.30f&&speed>1&&distance>.006f&&sinceResume>=.22f&&!InFlight&&dodge<=0,
                    "Actual pose sole wrap, regional palette, own floor displacement, resume distance "+phase);
                Need(clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&clip.MixRate==44100&&!clip.Stereo&&
                    clip.Data.Length==17640&&Sample(clip.Data,0)==0&&Sample(clip.Data,8819)==0&&
                    Near(voice.VolumeDb,guard?-23:fast?-16:-19)&&Near(voice.PitchScale,guard?.92f:fast?1.08f:1),
                    "Exact quiet ordinary sample and pitch "+phase);
                if(resources[index]==0)resources[index]=clip.GetInstanceId();
                else Need(resources[index]==clip.GetInstanceId(),"No repeated per-step PCM construction");
                if(lastFoot>=0&&steady)Need(lastFoot!=afterHalf,"Alternating actual gait feet in steady run");
                lastFoot=afterHalf;steps++;if(fast)sprintSteps++;
            }
            return heard.Length;
        }
        async Task Rest(int n)
        {
            KeyState(Key.W,false);ActualKey(Key.Shift,false);KeyState(Key.Space,false);KeyState(Key.F,false);
            for(int i=0;i<n;i++)await Tick("idle stop",true);
            sinceResume=0;lastFoot=-1;
        }
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Immutable original bank");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int scene=0;scene<3;scene++)
            {
                int realm=scene==0?0:2,route=scene==2?3:1;
                gritty=realm==2;excluded=route==3;
                string seed=ProjectSettings.GlobalizePath("user://footfall-"+scene+".json");
                File.WriteAllText(seed,$"{{\"Route\":{route},\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Realm\":{realm},\"Cleared\":2,\"SurveyRank\":2}}");
                byte[] saved=File.ReadAllBytes(seed);
                j=Journey.Load(seed);j.StartTestRun();
                Need(j.Realm==realm&&Form==route,"Actual authored local route and realm");
                wardrobe=Wardrobe.Starter(route);Build();if(scene==0)SetupNetwork();await Frames(4);
                foreach(var other in foes){other.Hp=0;other.Respawn=99999;other.A.Root.Hide();}
                var origin=new Vector3(0,0,-10);
                Vector3 axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(origin,origin+a*18));
                Need(axis!=Vector3.Zero,"Actual open native travel lane");
                void Place()
                {
                    body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                    yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;focus=null;
                    recovery=ward=dodge=dash=0;guard=false;
                }
                Place();await Rest(18);
                Need(body.IsOnFloor()&&!InFlight&&!MovementCombat,"Actual grounded travel state");
                steps=sprintSteps=warmCross=0;
                KeyState(Key.W,true);
                var start=body.Position;
                for(int i=0;i<62;i++)await Tick("real ordinary W",excluded,i>=22);
                float moved=Flat(body.Position-start).Length();
                Need(moved>4.5f&&moved<7.2f&&body.IsOnFloor(),"Original native walk displacement "+moved);
                if(!baseline&&!excluded)Need(steps>=3&&warmCross>=2,"Actual repeated ordinary footfalls");
                int walkSteps=steps;
                await Rest(20);
                KeyState(Key.W,true);
                await Tick("resume before distance");
                if(!baseline)Need(steps==walkSteps,"No stale resumed footfall before real distance");
                for(int i=0;i<27;i++)await Tick("actual resume",excluded,i>=20);
                await Rest(20);
                Place();await Rest(12);
                if(excluded)
                {
                    Need(steps==0&&saved.SequenceEqual(File.ReadAllBytes(seed)),"Excluded actual Hollow gait and unchanged save");
                    GD.Print($"FOOTFALL {(baseline?"OLD":"NEW")} realm={realm} Hollow real movement {moved:F3} no human shoe cue");
                    continue;
                }
                steps=sprintSteps=warmCross=0;start=body.Position;
                KeyState(Key.W,true);ActualKey(Key.Shift,true);
                bool fastSeen=false;
                for(int i=0;i<50;i++)
                {
                    await Tick("real Shift sprint",false,i>=28&&Traveling);
                    if(Traveling&&TravelSpeed>7.4f)fastSeen=true;
                }
                float sprintMoved=Flat(body.Position-start).Length();
                Need(fastSeen&&sprintMoved>5.0f,"Actual original sprint acceleration "+sprintMoved);
                if(!baseline)Need(sprintSteps>=2,"Actual sprint footfall at quieter paced contact");
                int sprintCount=sprintSteps;
                await Rest(20);Place();await Rest(16);
                // Actual static collision in the native capsule's lane,
                // not a fabricated zero speed or desired velocity.
                var wall=new StaticBody3D{Position=body.Position+axis*1.15f+Vector3.Up*1.6f,
                    Rotation=Vector3.Up*Facing(axis)};
                wall.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new Vector3(8,3.2f,.8f)}});
                AddChild(wall);await Frames(3);KeyState(Key.W,true);
                for(int i=0;i<35;i++)await Tick("real wall contact",i>=12);
                Need(TravelSpeed<.1f&&body.IsOnWall(),"Actual pressed movement physically blocked by wall");
                await Rest(16);wall.QueueFree();await Frames(3);Place();await Rest(14);
                // Real W+Space native jump. No grounded steps during air or
                // landing, and no artificial sound on a free fall.
                KeyState(Key.W,true);for(int i=0;i<12;i++)await Tick("pre jump");
                ActualKey(Key.Space,true);bool airborneSeen=false;
                for(int i=0;i<18;i++)
                {
                    await Tick("native jump",true);airborneSeen|=!body.IsOnFloor();
                }
                Need(airborneSeen,"Actual jump entered air");
                KeyState(Key.W,false);KeyState(Key.Space,false);
                for(int i=0;i<70&&!body.IsOnFloor();i++)await Tick("native descent/landing",true);
                Need(body.IsOnFloor(),"Actual landing recovered native floor");
                await Rest(20);Place();await Rest(14);
                // Actual travel Shift tap, not assigned dodge state.
                KeyState(Key.W,true);ActualKey(Key.Shift,true);await Tick("pending Step");
                ActualKey(Key.Shift,false);bool dodgeSeen=dodge>0;
                for(int i=0;i<10;i++)
                {
                    bool active=dodge>dt;
                    await Tick("native paid Step",active);
                    dodgeSeen|=dodge>0;
                }
                Need(dodgeSeen,"Real accepted movement step");
                await Rest(20);
                // Flight input from actual grounded position and real
                // travel motion. No footstep on travel via open sky.
                Place();await Rest(15);KeyState(Key.W,true);
                // F is a toggle, unlike W and held Shift: the native
                // handler needs one press, not a parsed event plus an
                // immediate fallback that might be delivered again later.
                // Use the same single actual input path as FlightHudFuelCheck.
                Need(body.IsOnFloor()&&!InFlight&&!Flying&&!MovementCombat&&
                    !flow.AirSpent&&recovery<=0&&dodge<=0&&time>=flightLockout&&
                    Exertion>=TraversalState.CatchCost&&!traversal.Winded,
                    "Actual grounded flight admission: floor="+body.IsOnFloor()+" exertion="+Exertion+
                    " combat="+MovementCombat+" airSpent="+flow.AirSpent);
                float flightBudget=Exertion,launchY=body.Position.Y;
                using(var launch=new InputEventKey{Keycode=Key.F,Pressed=true})_UnhandledInput(launch);
                Need(Flying&&traversal.TakingOff&&Near(Exertion,flightBudget-TraversalState.CatchCost),
                    "Actual single native F launch and travel cost");
                for(int i=0;i<24;i++)await Tick("actual flight",true);
                Need(Flying&&!body.IsOnFloor()&&body.Position.Y>launchY+.10f,
                    "Real native flight and elevation: pos="+body.Position+" flying="+Flying);
                KeyState(Key.W,false);
                using(var drop=new InputEventKey{Keycode=Key.F,Pressed=true})_UnhandledInput(drop);
                for(int i=0;i<80&&!body.IsOnFloor();i++)await Tick("real flight drop",true);
                await Rest(12);
                Need(saved.SequenceEqual(File.ReadAllBytes(seed)),"Original isolated progress untouched");
                GD.Print($"FOOTFALL {(baseline?"OLD":"NEW")} realm={realm} walk={moved:F3} sprint={sprintMoved:F3} walkCues={walkSteps} sprintCues={sprintCount} real collision/jump/step/flight/stop no false plants");
            }
            if(!baseline)Need(resources.All(x=>x!=0)&&resources.Distinct().Count()==4,"All four real prewarmed left/right material cues");
            GD.Print("FOOTFALL AUDIO COMPLETE two actual realm gait palettes, real Hollow excluded, actual local W/Shift/Space/F physics, no idle/blocked/air/step fake cues");
        }
        catch(Exception ex){GD.PushError(ex.ToString());exitCode=1;}
        finally
        {
            KeyState(Key.W,false);KeyState(Key.Shift,false);KeyState(Key.F,false);KeyState(Key.Space,false);
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                ClearAudio();ulong start=Time.GetTicksMsec();int n=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
                while(n<4||Time.GetTicksMsec()-start<250);
                audio.QueueFree();await Frames(4);
            }
            GetTree().Quit(exitCode);
        }
    }
}
