using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Text.Json;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class RealmGateAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/realm-gate-audio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated headless realm-gate-audio-test profile.");SetPhysicsProcess(false);GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckRealmGateAudio();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckRealmGateAudio()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        const string sen="49fac5fb0298c9d280723d28f8732b7cdcec3f3f98e9982ef7f0c8a510d77f86";
        const string garg="753edfa5dcfc6d638fb904d5f3b0b09c0b23692729021f8713fea9a6eb16b924";
        string stage="setup";int result=0;
        static void Need(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}
        static string Sha(byte[] data)=>Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Existing immutable V3 bank");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
            Need(pool.Length==8,"Existing eight voices");
            void ClearAudio(){foreach(var p in pool){p.Stop();p.Stream=null;}}
            void Silent()=>Need(pool.All(p=>p.Stream==null),"Non-crossing emitted a cue");
            var ids=new Dictionary<string,ulong>();
            Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Where(b=>b.IsVisibleInTree()&&!b.Disabled).ToArray();
            void Click(Button b)=>b.EmitSignal(Godot.Button.SignalName.Pressed);
            string Label(int realm)=>new[]{"Human World  /  Karakura","Soul Society  /  Seireitei","Hueco Mundo"}[realm];
            async Task Load(int cleared)
            {
                ClearAudio();Close();
                string file=ProjectSettings.GlobalizePath("user://gate-"+cleared+".json");
                File.WriteAllText(file,JsonSerializer.Serialize(new{Route=1,Awakened=true,Level=8,Training=3,
                    OriginStep=3,Realm=0,Cleared=cleared,Examined=new[]{true,true,false},Progress=new[]{0,0,0},
                    Uses=new[]{2,2,2,2}}));
                j=Journey.Load(file);j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();await Frames(4);
                Need(j.Realm==0&&j.Cleared==cleared&&!Online&&!j.OpeningActive,"Actual saved realm/clearance");
                Need(body.Position.IsEqualApprox(new Vector3(0,0,8)),"Normal initial Build spawn");Silent();
            }
            async Task OpenGate()
            {
                body.Position=gatePos+Vector3.Back*1.3f;body.ResetPhysicsInterpolation();await Frames(2);
                Need(Prompt().Contains("realm gate"),"Real gate interaction prompt");
                Interact();await Frames(2);Need(panel!=null&&Buttons().Any(b=>b.Text.StartsWith(Label(j.Realm))),"Actual realm menu");Silent();
            }
            async Task Cross(int dest,bool admitted)
            {
                int source=j.Realm,clear=j.Cleared,level=j.Level,xp=j.Xp,coins=j.Coins,chapter=j.StoryChapter;
                var prior=world;ulong oldWorld=world.GetInstanceId();
                stage=$"{source}->{dest} admitted={admitted}";
                await OpenGate();var button=Buttons().Single(b=>b.Text.StartsWith(Label(dest)));
                Need(admitted?j.CanTravel(dest)&&source!=dest:!j.CanTravel(dest)||source==dest,"Actual travel eligibility");
                Click(button);
                if(!admitted)
                {
                    Need(j.Realm==source&&world.GetInstanceId()==oldWorld&&panel==null,"Sealed/current stays in place");Silent();
                    await Frames(2);return;
                }
                Need(j.Realm==dest&&world.GetInstanceId()!=oldWorld&&prior.IsQueuedForDeletion(),"Actual realm swap retires old world");
                Need(body.Position.IsEqualApprox(new Vector3(0,0,8))&&body.Velocity==Vector3.Zero&&life==MaxLife&&energy==100,
                    "Original Build spawn and replenishment");
                Need(j.Cleared==clear&&j.Level==level&&j.Xp==xp&&j.Coins==coins&&j.StoryChapter==chapter,
                    "Travel did not alter progression/rewards");
                bool hollow=source==2||dest==2;var owners=pool.Where(p=>p.Stream!=null).ToArray();
                if(baseline)Need(owners.Length==0,"Old real crossing silent");
                else
                {
                    Need(owners.Length==1&&owners[0].Stream is AudioStreamWav,"One actual gate cue");
                    var clip=(AudioStreamWav)owners[0].Stream!;string hash=Sha(clip.Data);
                    Need(hash==(hollow?garg:sen)&&clip.Data.Length==(hollow?92610:79380)&&clip.MixRate==44100&&!clip.Stereo&&
                        clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&owners[0].PitchScale==1&&
                        owners[0].VolumeDb==(hollow?-10:-12),"Exact prewarmed gate PCM, duration/gain");
                    ulong id=clip.GetInstanceId();if(ids.TryGetValue(hash,out ulong known))Need(id==known,"Gate resource rebuilt");else ids.Add(hash,id);
                    await Frames(4);
                    Need(pool.Count(p=>p.Stream!=null)==1&&owners[0].Stream==clip,"No guide or tick replay");
                    // Gate cues remain ordinary; 12 ordinary hits can recycle their
                    // slot rather than consuming the committed release pool.
                    for(int i=0;i<12;i++)audio.Play(AnimeSfxKind.SwordSlash,1,-12);
                    Need(owners[0].Stream!=clip,"Ordinary gate cue accidentally protected");
                }
                Need(panel!=null&&Buttons().Any(b=>b.Text=="Leave"),"Original arrival Guide remains open");
                GD.Print($"REALM GATE {source}->{dest} {(hollow?"Garganta":"Senkaimon")} owners={owners.Length} baseline={baseline}");
                Click(Buttons().Single(b=>b.Text=="Leave"));await Frames(2);Need(panel==null,"Guide closes normally");ClearAudio();
            }
            await Load(1);
            stage="cancel";await OpenGate();Click(Buttons().Single(b=>b.Text=="Leave"));await Frames(2);Silent();
            await Cross(0,false);await Cross(2,false);await Cross(1,true);await Cross(0,true);
            await Load(2);await Cross(1,true);await Cross(2,true);await Cross(1,true);await Cross(2,true);await Cross(0,true);
            Need(baseline?ids.Count==0:ids.Count==2,"Actual only two distinct prewarmed gate materials");
            // A pre-existing combat tear must still use its own immutable bank
            // PCM; real gate opening neither redefines nor protects this route.
            stage="existing combat portal control";ClearAudio();audio.Play(AnimeSfxKind.GargantaTear,1,-5);
            var control=pool.Single(p=>p.Stream!=null);
            Need(control.Stream is AudioStreamWav portalClip&&Sha(portalClip.Data)==
                "0fa95ae0ca1d6a92391cb90ec5abb10bb52afdff2fffaf4045c0e158195d2dfe"&&control.VolumeDb==-5,
                "Original independent combat portal unchanged");
            ClearAudio();GD.Print($"REALM GATE AUDIO {(baseline?"BASELINE":"CANDIDATE")} COMPLETE 7 accepted crossings, 2 blocked, 1 canceled, 2 hydration, original portal");
        }
        catch(Exception e){result=1;GD.PushError(stage+": "+e);}
        finally
        {
            Close();if(audio.GetParent()==null&&GodotObject.IsInstanceValid(audio))audio.Free();
            if(hud.GetParent()==null&&GodotObject.IsInstanceValid(hud))hud.Free();
            if(body.GetParent()==null&&GodotObject.IsInstanceValid(body))body.Free();
            if(camera.GetParent()==null&&GodotObject.IsInstanceValid(camera))camera.Free();
            if(menus.GetParent()==null&&GodotObject.IsInstanceValid(menus))menus.Free();
            GetTree().Quit(result);
        }
    }
}
