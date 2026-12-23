using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Collections.Generic;
using BleachRpg.Core.Combat;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class BeamStruggleAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/beam-struggle-audio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated headless beam-struggle-audio-test profile, realtime --max-fps 60, not fixed-fps.");SetPhysicsProcess(false);GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckBeamStruggleAudio();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckBeamStruggleAudio()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");int result=0;string stage="setup";
        const float dt=1f/60;
        const string oldBeam="20e7d4071dec0f898cc6f57b7c6a7c74e1264c58eaf5e429dfdf92f6a0349c23";
        const string bed="62d224ce4b654bdb51ad1a2c4ac3532adc6c7673e298d93423ef4375df8fb7f9";
        const string collapse="7e74f0ce83bb7481887df85d868d90a3a2b9e9ab90c3703fb90df25aee4e434c";
        const string chime="bfa1e9b884564ecec133e8c9c6a4b75f874f5a494cba56734ba2d5d330e7bd8c";
        const string impact="1007c9edd063fc70a2c8198a7745b3494e7c2936e8baba608b47054e37393c7c";
        const string releaseHash="659d47ef2c10f62d638e3523f0f03212640a729a7eb2382f10b966faf31f042c";
        const string slash="eb617fab8b74eb3214d085431498785c43da596505bdcf65583cb1c92df63587";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static string Sha(byte[] data)=>Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Immutable V3 bank");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();Need(pool.Length==8,"Same eight native voices");
            bool Has(AudioStreamPlayer p,string hash)=>p.Stream is AudioStreamWav w&&Sha(w.Data)==hash;
            string Describe()=>string.Join(", ",pool.Where(p=>p.Stream!=null).Select(p=>$"{(p.Stream is AudioStreamWav c?Sha(c.Data)[..8]:"non-PCM")} playing={p.Playing} pitch={p.PitchScale:R} gain={p.VolumeDb:R}"));
            void ClearAudio(){foreach(var p in pool){p.Stop();p.Stream=null;}}
            AudioStreamPlayer Playing(string hash)
            {
                var owners=pool.Where(p=>p.Playing&&Has(p,hash)).ToArray();
                Need(owners.Length==1,"One actual playing owner for "+hash[..8]+": "+Describe());return owners[0];
            }
            void Verify(AudioStreamPlayer owner,string hash,int bytes,float pitch,float gain)
            {
                Need(Has(owner,hash)&&owner.Stream is AudioStreamWav clip&&clip.Data.Length==bytes&&clip.MixRate==44100&&
                    !clip.Stereo&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&owner.PitchScale==pitch&&owner.VolumeDb==gain,
                    "Exact native PCM/pitch/gain: "+Describe());
            }
            ulong bedId=0,collapseId=0;int realPulseCount=0,sustainCases=0;
            foreach(string mode in new[]{"win","loss","draw","escape","stale-escape"})
            {
                stage=mode;bool win=mode=="win",draw=mode=="draw",escape=mode.Contains("escape"),stale=mode=="stale-escape";
                // The exact previously verified native near-even Choir Cero X
                // matchup. No forged attack plan, result or modified HP.
                string seed=ProjectSettings.GlobalizePath("user://beam-struggle-"+mode+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=2,Awakened=true,Level=60,Training=3,OriginStep=3,Realm=2,Cleared=2,
                    Examined=new[]{true,true,true},Progress=new[]{4,4,4}
                }));
                j=Journey.Load(seed);Need(j.BossReady&&j.ReleaseUnlocked&&j.Route==2,"Actual release-ready guardian");
                j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();await Frames(4);
                var boss=Guardian??throw new InvalidOperationException("missing actual Bone Choir");
                foreach(var other in foes.Where(f=>f!=boss)){other.Hp=0;other.A.Root.Hide();}
                body.Position=boss.Home+Vector3.Back*7.4f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(boss.A.Pos-body.Position);time+=50;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();focus=boss;release=new();boss.Delay=.25f;
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(boss)&&ClearTownPath(body.Position,boss.A.Pos),"Actual grounded clear guardian lane");
                release.Land(true,false,false,false);ActivateRelease();Need(Released,"Actual release activation");
                for(int i=0;i<100&&boss.Windup<=0;i++)
                {
                    await Frames(1);var v=Approach(Vector3.Zero,dt);v.Y=FlightSpeed(dt);body.Velocity=v;body.MoveAndSlide();
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);ward-=dt;dodge-=dt;dash-=dt;
                    for(int k=0;k<cooldown.Length;k++)cooldown[k]=Mathf.Max(0,cooldown[k]-dt);
                    energy=Mathf.Min(100,energy+dt*11*FieldAtPlayer().Regen);if(body.IsOnFloor())flow.Land();Contact();
                    if(boss.Hp>0)TickFoe(boss,dt);
                }
                Need(boss.AttackPlan.Move==GuardianMove.Cero&&boss.Warning!=null&&boss.Windup>1.42f&&GuardianThreat(boss,body.Position)&&
                    boss.AttackPlan.Damage==39&&Mathf.Abs(boss.AttackPlan.Recovery-1.8f)<.001f&&ContestAgainst(boss,1).Close,
                    "Real committed first Choir Cero, near-even rating");
                float startLife=life,sp=energy;int startHp=boss.Hp;
                ClearAudio();using var key=new InputEventKey{Keycode=Key.X,Pressed=true,Echo=false};
                ulong begun=Time.GetTicksMsec();Need(ClashInput(key)&&clash!=null&&clash.Match.Ranged&&boss.Warning==null&&
                    boss.Windup==0&&boss.Hp==startHp&&clashDamage==39&&Mathf.Abs(energy-(sp-15))<.02f&&Mathf.Abs(cooldown[0]-2)<.01f,
                    "Actual accepted close X challenge, original paid cost/clock");
                var match=clash!.Match;Need(match.Duration==240&&match.Tick==0,"Original 4s/240 tick engine");
                var owner=Playing(baseline?oldBeam:bed);var resource=owner.Stream!;
                Verify(owner,baseline?oldBeam:bed,baseline?72324:352800,1,-8);
                if(bedId==0)bedId=resource.GetInstanceId();else Need(bedId==resource.GetInstanceId(),"Same prewarmed struggle across encounters");
                if(stale)
                {
                    // Real native pool pressure: replace the old ordinary
                    // slot, keep a protected incumbent and later free one
                    // unrelated slot for the genuine terminal collapse.
                    audio.Play(AnimeSfxKind.BankaiBurst,.8f,-12);var protectedOwner=Playing(releaseHash);var protectedResource=protectedOwner.Stream!;
                    for(int i=0;i<9;i++)audio.Play(AnimeSfxKind.SwordSlash,1,-12);
                    Need(owner.Playing&&Has(owner,slash)&&owner.Stream!=resource&&protectedOwner.Playing&&protectedOwner.Stream==protectedResource,
                        "Actual pool reused ordinary lease, protected owner retained: "+Describe());
                    var reused=owner.Stream;var idle=pool.Where(p=>p!=owner&&p!=protectedOwner).Take(2).ToArray();
                    foreach(var p in idle){p.Stop();p.Stream=null;}
                    using var cancel=new InputEventKey{Keycode=Key.Escape,Pressed=true,Echo=false};
                    Need(ClashInput(cancel)&&clash==null,"Actual Escape terminal from reused lease");
                    Need(owner.Playing&&owner.Stream==reused&&protectedOwner.Playing&&protectedOwner.Stream==protectedResource,
                        "Stale lease cannot stop its reused or protected occupant: "+Describe());
                    if(!baseline)Need(pool.Any(p=>Has(p,collapse)),"Actual terminal pressure collapse despite stale ordinary lease");
                    else Need(!pool.Any(p=>Has(p,collapse)),"Legacy has no collapse");
                    GD.Print($"BEAM STRUGGLE AUDIO {mode} stale reused live and protected retained; loss={startLife-life:R}");
                    ClearAudio();await Frames(3);continue;
                }
                int scored=0;
                while(clash!=null&&match.Tick<300)
                {
                    if(escape&&match.Tick==30)
                    {
                        using var cancel=new InputEventKey{Keycode=Key.Escape,Pressed=true,Echo=false};
                        Need(ClashInput(cancel)&&clash==null,"Actual user Escape resolves existing loss");break;
                    }
                    if((win||draw&&scored<3)&&match.Beats.Contains(match.Tick))
                    {
                        Need(ClashInput(key),"Real timed X pulse");scored++;realPulseCount++;
                        var pulse=Playing(chime);Verify(pulse,chime,31752,1.2f,-9);
                        Need(match.Scored(match.Tick),"Actual successful original timing feedback");
                    }
                    await Frames(1);Need(TickClash(),"Actual live match advances");
                    if(match.Tick==110)
                    {
                        ulong elapsed=Time.GetTicksMsec()-begun;
                        Need(elapsed>=1100&&elapsed<3400,"Real wall-clock capture, never fixed-fps, elapsed="+elapsed);
                        if(baseline)Need(!owner.Playing&&owner.Stream==resource,"Old opening ended before actual live struggle midpoint");
                        else Need(owner.Playing&&owner.Stream==resource&&owner.GetPlaybackPosition()>.82f,
                            "Real sustained audio audible past old duration: "+Describe()+" playback="+owner.GetPlaybackPosition());
                        sustainCases++;GD.Print($"BEAM STRUGGLE AUDIO {mode} midpoint tick={match.Tick} elapsedMs={elapsed} playing={owner.Playing} pos={owner.GetPlaybackPosition():R}");
                    }
                }
                Need(clash==null&&!boss.SignatureLocked&&boss.Warning==null&&Mathf.Abs(boss.Delay-1.8f)<.02f&&
                    Mathf.Abs(energy-(sp-15))<.02f&&Mathf.Abs(clashReady-(time+ClashProgress.Recovery))<.001f&&j.Cleared==2,
                    "Original no-pour paid result, exact guardian recovery and cooldown");
                if(!escape)Need(match.Tick==240&&match.Result==(win?ClashWinner.FighterA:draw?ClashWinner.DrawNeutralReset:ClashWinner.FighterB),
                    "Actual engine result (not assigned): "+match.Result+" push="+match.Push);
                if(win)Need(boss.Hp<startHp&&life==startLife&&scored==4,"Real win affects only guardian");
                else if(draw)Need(boss.Hp==startHp&&life==startLife&&scored==3,"Real draw no damage");
                else Need(boss.Hp==startHp&&Mathf.Abs(startLife-life-39*FieldAtPlayer().Incoming)<.04f,"Actual original loss damage");
                if(baseline)
                {
                    Need(!pool.Any(p=>Has(p,collapse)),"Old no terminal collapse");
                    if(escape)Need(owner.Stream==resource,"Legacy early Escape never explicitly retires generic opener");
                }
                else
                {
                    Need(!pool.Any(p=>Has(p,bed)),"Actual terminal removed only exact still-owned bed, no lingering sphere audio");
                    var end=Playing(collapse);Verify(end,collapse,19404,1,-12);
                    if(collapseId==0)collapseId=end.Stream!.GetInstanceId();else Need(collapseId==end.Stream!.GetInstanceId(),"Same prewarmed collapse");
                }
                if(!win&&!draw)
                    Need(pool.Any(p=>Has(p,impact)),"Separate actual body damage cue remains");
                else Need(!pool.Any(p=>p.Playing&&Has(p,impact)),"No invented player hit on win/draw");
                GD.Print($"BEAM STRUGGLE AUDIO {mode} result={match.Result} tick={match.Tick} push={match.Push:R} sp={energy:R} damageToBoss={startHp-boss.Hp} lifeLost={startLife-life:R} scored={scored}");
                ClearAudio();await Frames(3);
            }
            Need(sustainCases==3&&realPulseCount==7,"Three actual sustained wall-clock matches, seven genuine timed pulses");
            GD.Print($"BEAM STRUGGLE AUDIO {(baseline?"BASELINE":"CANDIDATE")} COMPLETE real win/loss/draw/Escape/stale-Escape; actual pulse and protected control");
        }
        catch(Exception e){result=1;GD.PushError(stage+": "+e);}
        finally
        {
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                foreach(var p in audio.GetChildren().OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
                ulong began=Time.GetTicksMsec();int frames=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}while(frames<4||Time.GetTicksMsec()-began<250);
                audio.QueueFree();for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(GodotObject.IsInstanceValid(audio)){GD.PushError("Owned native audio pool not freed after drain");result=1;}
            }
            GetTree().Quit(result);
        }
    }
}
