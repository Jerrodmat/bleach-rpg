using Godot;
using System;
using System.IO;
using System.Security.Cryptography;
using BleachRpg.GodotGame.Audio;
using Voice=BleachRpg.GodotGame.Audio.InkSoundSynth.Voice;

namespace Adventure;

public partial class CinematicAudioRouteCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/cinematic-audio-route-test");
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated cinematic audio route test profile.");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(CheckCinematicAudioRoutes).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async void CheckCinematicAudioRoutes()
    {
        const int maxHp=50000;
        static void Need(bool ok,string detail){if(!ok)throw new InvalidOperationException(detail);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            byte[] raw=Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat");
            using var file=new MemoryStream(raw,false);
            Need(InkSoundBank.TryReadCinematic(file,out var bank)&&bank.Count==290,"Actual V3 bank unavailable");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string[] keys=["Night Arc","Polar Shift","Caustic Coil","Giant Cuff","Blue Prowler"];
            Voice[] starts=[Voice.Slash,Voice.BasicBow,Voice.BasicClaw,Voice.BasicFist,Voice.Slash];
            Voice[] hits=[Voice.Impact,Voice.BasicArrowImpact,Voice.BasicClawImpact,Voice.BasicFistImpact,Voice.Impact];
            Voice[] releases=[Voice.Getsuga,Voice.QuincyArrow,Voice.HollowAcid,Voice.FullbringFist,Voice.ArrancarClaw];
            Journey Profile(int race)
            {
                string seed=ProjectSettings.GlobalizePath("user://cinematic-audio-"+race+".json");
                File.WriteAllText(seed,$$"""
                {"Route":{{race}},"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,"SurveyRank":2,"Remembered":7,
                 "BladeQuestStarted":true,"BladeProofs":7,"BladePact":true,"BellflowerRank":3,
                 "Uses":[2,2,2,2]}
                """);
                var journey=Journey.Load(seed);journey.StartTestRun();return journey;
            }
            j=Profile(1);wardrobe=Wardrobe.Starter(1);Build();await Frames(4);
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
            Need(pool.Length==8,"Pool count changed");
            int played=0,blocked=0,prior=-1;
            var streamIds=new Dictionary<InkSoundBank.Key,ulong>();
            void Clear(){foreach(var p in pool){p.Stop();p.Stream=null;}}
            void Verify(Voice v,bool peak=false,bool releaseCue=false,bool finale=false,int band=0)
            {
                var active=pool.Where(p=>p.Stream!=null).ToArray();
                Need(active.Length==1,"One authoritative cue expected: "+v+" actual="+active.Length);
                int at=Array.IndexOf(pool,active[0]);Need(prior<0||at==(prior+1)%pool.Length,"Pool advanced incorrectly");prior=at;
                var k=new InkSoundBank.Key(v,peak,releaseCue,finale&&!releaseCue,band);
                var stream=active[0].Stream as AudioStreamWav;
                Need(stream!=null&&stream.MixRate==44100&&!stream.Stereo&&stream.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                    stream.Data.AsSpan().SequenceEqual(bank[k]),"Actual V3 wave did not match: "+k);
                ulong id=stream!.GetInstanceId();
                if(streamIds.TryGetValue(k,out ulong former))Need(id==former,"Prewarmed stream was rebuilt");
                else streamIds[k]=id;
                played++;GD.Print("CINEMATIC NATIVE "+k+" duration="+(stream.Data.Length/88200f).ToString("F3"));
            }
            var primary=foes[2];var origin=new Vector3(0,0,-10);
            Vector3 axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}
                .First(a=>ClearTownPath(origin,origin+a*3.4f));
            for(int race=1;race<=5;race++)
            {
                j=Profile(race);int ix=Array.FindIndex(j.Schools,s=>s.Name==keys[race-1]);
                Need(ix>=0&&j.Study(ix)&&j.ReleaseUnlocked&&j.EquipTalent(Talent.None),"Actual route/school unlock");
                wardrobe=Wardrobe.Starter(race);Close();ResetFlow();release=new();EndRegalia();Refit();
                time+=15;guard=false;recovery=ward=dodge=dash=0;life=MaxLife;energy=100;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();yaw=Facing(axis);
                foreach(var f in foes){f.Recover();ClearWarning(f);f.ClearArt();f.Hp=0;f.A.Root.Hide();}
                primary.Max=primary.Hp=maxHp;primary.A.Root.Show();primary.A.Pos=origin+axis*2.2f;
                focus=primary;player.Root.Rotation=Vector3.Up*yaw;await Frames(2);
                Need(ClearTownPath(body.Position,primary.A.Pos)&&!Friendly(primary)&&!Shielded(primary),"Actual attack lane");
                Clear();int hp=primary.Hp;Attack(0);
                Need(pending!=null&&primary.Hp==hp&&flow.Attacking,"Actual basic did not wind up");
                Verify(starts[race-1]);
                Clear();Attack(0);
                Need(pool.All(p=>p.Stream==null)&&primary.Hp==hp,"Blocked recovery played extra sound");blocked++;
                // Deliberately stay between discipline mastery thresholds:
                // Learn plays a separate UI chime at rank-up, not a second
                // physical impact. Do not mask that legitimate progression cue.
                var earned=flow.Countering?Discipline.Hakuda:flow.Aerial?Discipline.Hoho:Discipline.Zanjutsu;
                int beforeCount=j.Count(earned),beforeRank=j.Rank(earned);
                time=pending!.At;Contact();
                Need(primary.Hp<hp&&j.Count(earned)==beforeCount+1&&j.Rank(earned)==beforeRank,
                    "Actual basic contact absent or fixture crossed a mastery notification threshold");
                Verify(hits[race-1]);
                // Fresh first V is an action, not a direct audio method.
                Clear();recovery=0;release.Land(true,false,false,false);ActivateRelease();Need(Released,"Actual first V");
                int band=race==3?(j.HollowEvolutionStage<2?0:j.HollowEvolutionStage<5?3:5):0;
                bool peak=race switch{
                    2=>release.FinalForm||release.Vollstandig,3=>j.HollowEvolutionStage>=3,
                    4=>j.Attunement(j.Treasure)>=Journey.AttunementGoal,5=>release.Segunda,_=>release.Bankai};
                Verify(releases[race-1],peak,true,false,band);
                // Accepted core 1 while released, including Quincy piercing
                // and Arrancar actual Bala discharge. One cue must own it.
                Clear();recovery=0;flow.Cancel();pending=null;energy=90;cooldown[0]=0;
                hp=primary.Hp;float before=energy;
                int artRank=j.Rank(Discipline.Arts),artUses=j.Count(Discipline.Arts),castRank=j.ArtRank(1);
                Attack(1);
                Need(primary.Hp<hp&&energy<before&&cooldown[0]>0&&j.Count(Discipline.Arts)==artUses+1&&
                    j.Rank(Discipline.Arts)==artRank&&j.ArtRank(1)==castRank,
                    "Actual core art did not commit or fixture crossed a progression notification threshold");
                Voice core=race switch {1=>Voice.Getsuga,2=>Voice.QuincyArrow,3=>Voice.HollowMaw,4=>Voice.FullbringFist,_=>Voice.ArrancarSonic};
                Verify(core,race==5?false:CurrentVisual.BurstPower>0,false,false,band);
                if(race==5)
                {
                    Clear();recovery=0;energy=100;cooldown[3]=0;hp=primary.Hp;Attack(4);
                    Need(primary.Hp<hp&&energy==60&&cooldown[3]>0,"Actual Cero did not commit");
                    Need(GranRey,"Actual released fixture has three memories");
                    var active=pool.Where(p=>p.Stream!=null).ToArray();
                    Need(active.Length==1,"One authoritative Gran Rey cue");
                    int at=Array.IndexOf(pool,active[0]);
                    Need(prior<0||at==(prior+1)%pool.Length,"Pool advanced incorrectly for Gran Rey");prior=at;
                    var stream=active[0].Stream as AudioStreamWav;
                    Need(stream!=null&&stream.MixRate==44100&&!stream.Stereo&&
                        stream.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                        Convert.ToHexString(SHA256.HashData(stream.Data)).ToLowerInvariant()==
                        "be82b9cbbd1c3d064ed34e1206aab1df59ed290e9bf22b9dca91accd240f9f7a"&&
                        Mathf.IsEqualApprox(active[0].PitchScale,1)&&Mathf.IsEqualApprox(active[0].VolumeDb,-9),
                        "Actual prewarmed Gran Rey fusion PCM");
                    played++;GD.Print("CINEMATIC NATIVE Gran Rey fusion");
                }
            }
            Need(played==21&&blocked==5&&streamIds.Count>=16,"Cinematic actual route coverage: "+played+"/"+blocked);
            foreach(var voice in pool){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            Need(!GodotObject.IsInstanceValid(audio),"Actual isolated sound pool retired");
            GD.Print($"CINEMATIC NATIVE AUDIO COMPLETE {played} accepted sound owners / {blocked} blocked, actual five-faction V, windup/contact, core and Cero, exact bank and pool.");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
