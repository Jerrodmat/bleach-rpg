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

public partial class AcceptedContactAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/accepted-contact-audio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated headless accepted-contact-audio-test profile.");SetPhysicsProcess(false);GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckAcceptedContactAudio();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckAcceptedContactAudio()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");int result=0;string stage="setup";
        const string impact="1007c9edd063fc70a2c8198a7745b3494e7c2936e8baba608b47054e37393c7c";
        const string blade="cba5729556022f0cb96e7046fbb3e8c6095fc1dfc1bcc0349572cb4d99d016ba";
        const string arrow="c1aebf06c2910f9d67e5e2d6ea8b18dab8673f6e95d1aa758bbd5daa1b7a17c7";
        const string claw="d193fb8e3377060b28987f93cda930c2fd5d019513fe306717e4f6b556ee27d0";
        const string fist="3498f0dd4cdd3d32f4f520a79ab55ada8bca28954cbb312fdd30f41f38f6ff77";
        const string slash="eb617fab8b74eb3214d085431498785c43da596505bdcf65583cb1c92df63587";
        const string clash="3b4ed540dcfd9aeb0121b5c5dbb9e3bd0ba2933c9712642de1106dd085104a36";
        const string parry="03a08edcc611d7e2f7ff28ff6674eb493028f6116b616b3cf70b1c12f17afdd7";
        string[] counter=["1545e4fac8adbd281ca7cc3772a71a7bf98b52db9b793197b3baa77a029c1eaf",
            "7d27005826c57ccc13e8fbb4f2584b812a40fe23b739c144786e28ad764b4e25",
            "93c0394cf93f5f57e13c86445ce56e17df281f4be77c386b38ce86b40bc0b54c",
            "e20f43081a6a3ef966e2fd4ab25298fe1db3df7c1823169c68aa2899dfc85171"];
        static void Need(bool ok,string msg){if(!ok)throw new InvalidOperationException(msg);}
        static string Sha(byte[] data)=>Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Immutable V3 bank");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();Need(pool.Length==8,"Existing audio pool");
            AudioStreamPlayer[] Cues()=>pool.Where(p=>p.Stream!=null).ToArray();
            void ClearAudio(){foreach(var p in pool){p.Stop();p.Stream=null;}}
            string Describe()=>string.Join(", ",Cues().Select(p=>$"{(p.Stream is AudioStreamWav clip?Sha(clip.Data)[..8]:"non-PCM")} pitch={p.PitchScale:R} gain={p.VolumeDb:R}"));
            void Silent()=>Need(Cues().Length==0,"Unexpected accepted sound: "+Describe());
            var ids=new Dictionary<string,ulong>();
            AudioStreamPlayer Verify(string hash,float pitch,float gain,int length=0)
            {
                var owners=Cues().Where(p=>Mathf.IsEqualApprox(p.PitchScale,pitch)&&Mathf.IsEqualApprox(p.VolumeDb,gain)&&
                    p.Stream is AudioStreamWav s&&Sha(s.Data)==hash).ToArray();
                Need(owners.Length==1,"Exact accepted PCM/pitch/gain owner "+hash[..8]);
                var clip=(AudioStreamWav)owners[0].Stream!;
                Need(clip.MixRate==44100&&!clip.Stereo&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                    (length==0||clip.Data.Length==length),"Actual native PCM format/length");
                ulong id=clip.GetInstanceId();if(ids.TryGetValue(hash,out ulong known))Need(known==id,"Resource rebuilt");else ids.Add(hash,id);
                return owners[0];
            }
            void Press(MouseButton button){using var e=new InputEventMouseButton{ButtonIndex=button,Pressed=true};_UnhandledInput(e);}
            int forms=0;
            foreach(int sample in Enumerable.Range(0,7))
            {
                // Six real forms plus actual released Pantera claw. Form0 is
                // the unawakened human origin; it is not a fabricated race.
                int form=sample==6?5:sample,route=form==0?1:form;bool pantera=sample==6;
                string file=ProjectSettings.GlobalizePath("user://contact-origin-"+sample+".json");
                File.WriteAllText(file,JsonSerializer.Serialize(new{Route=route,Awakened=form!=0,Level=form==0?1:43,
                    Training=3,OriginStep=form==0?0:3,Cleared=form==0?0:3,Remembered=form==0?0:7,
                    Uses=new[]{26,26,26,26}}));
                j=Journey.Load(file);j.StartTestRun();Need(j.Route==route&&j.Awakened==(form!=0)&&!j.OpeningActive,"Actual origin profile");
                // Keep the human unawakened via zero hunts, not missing drills.
                // ValidateTraining otherwise legitimately resets the four high
                // Uses and the first hit earns a separate mastery/drill chime.
                Need(!j.InTraining&&Enum.GetValues<Discipline>().All(d=>j.Count(d)==26),"No incidental mastery/drill reward at contact");
                if(pantera){int index=Array.FindIndex(j.Schools,s=>s.Name=="Blue Prowler");Need(index>=0&&j.Study(index),"Actual Pantera school");}
                wardrobe=Wardrobe.Starter(route);Build();await Frames(4);
                Need(Form==form&&!Online&&!duel,"Existing local origin");
                var foe=foes[2];var origin=new Vector3(0,0,-10);
                var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.First(a=>ClearTownPath(origin,origin+a*3.4f));
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                for(int i=0;i<12&&!body.IsOnFloor();i++){await Frames(1);body.Velocity=Vector3.Down*3;body.MoveAndSlide();}
                Need(body.IsOnFloor(),"Native grounded basic lane");origin=body.Position;
                const int hp=100000;
                void ResetBout(Foe target)
                {
                    ResetFlow();time+=15;guard=false;ward=dodge=dash=recovery=evadeUntil=0;life=MaxLife;energy=100;Array.Clear(cooldown);
                    body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                    foreach(var f in foes){f.Recover();ClearWarning(f);f.ClearArt();f.Hp=0;f.A.Root.Hide();f.Delay=60;}
                    target.Hp=target.Max=hp;target.A.Pos=origin+axis*2.2f;target.A.Root.Show();
                    focus=target;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;ClearAudio();
                    Need(ClearTownPath(body.Position,target.A.Pos),"Clear native lane");
                }
                ResetBout(foe);
                if(pantera){release.Land(true,false,false,false);ActivateRelease();TickRelease(.5f);Need(PanteraBasicClaw,"Real active Pantera claw");ClearAudio();}
                int family=pantera?2:form switch{1 or 5=>0,2=>1,3=>2,_=>3};
                string oldBody=family switch{0=>impact,1=>arrow,2=>claw,_=>fist};
                string newBody=family==0?blade:oldBody;
                int oldLen=family switch{0=>18964,2=>20286,_=>16758};
                for(int step=1;step<=3;step++)
                {
                    stage=$"form={form} pantera={pantera} step={step}";ClearAudio();float start=time;int previous=foe.Hp;float sp=energy;var cd=cooldown.ToArray();
                    Press(MouseButton.Left);var hit=pending;var beat=flow.Beat;
                    Need(hit!=null&&hit.Step==step&&!hit.Counter&&!flow.Aerial&&foe.Hp==previous&&Cues().Length==1&&
                        hit.At==start+beat.Contact&&Mathf.IsEqualApprox(recovery,beat.Recovery),"Exact real LMB windup and one material");
                    if(family==0)Verify(slash,step==3?.88f:1.1f,-7);
                    ClearAudio();Press(MouseButton.Left);Silent();Need(pending==hit,"Recovery rejects new strike");
                    time=hit!.At-.02f;Contact();Silent();Need(pending==hit&&foe.Hp==previous,"Early clock no damage/cue");
                    time=hit.At;Contact();Need(pending==null&&foe.Hp<previous&&flow.Confirmed&&energy==sp&&cooldown.SequenceEqual(cd),"Real normal hit, unchanged SP/cooldowns/flow");
                    Need(Cues().Length==1,"One accepted normal contact: "+Describe());Verify(baseline?oldBody:newBody,step==3?.78f:1.1f,-9,oldLen);
                    GD.Print($"ACCEPTED AUDIO {sample}/normal{step} delta={previous-foe.Hp} beat={beat.Contact:R}/{beat.Recovery:R} reach={hit.Reach:R}");
                    ClearAudio();Contact();Silent();time=start+beat.Recovery+.001f;recovery=0;
                }
                ResetBout(foe);stage=$"{sample}/precision";float beforeHp=life;
                Press(MouseButton.Right);guard=true;Hurt(10,foe);guard=false;
                Need(life==beforeHp&&flow.CounterUntil>time&&counterTarget==foe&&Cues().Length==1,"Real held precision parry, no damage: "+Describe());Verify(parry,1,-5);ClearAudio();
                float counterTime=time;int before=foe.Hp;Press(MouseButton.Left);var riposte=pending;var counterBeat=AttackBeat.Counter(form);
                Need(riposte is {Counter:true,Step:3}&&flow.Beat==counterBeat&&riposte.At==counterTime+counterBeat.Contact&&
                    recovery==counterBeat.Recovery&&Cues().Length==1,"Actual earned counter windup clock");
                ClearAudio();time=riposte!.At;Contact();Need(foe.Hp<before&&pending==null&&flow.Confirmed,"Real precision counter damage");
                Need(Cues().Length==(baseline?2:1),"Counter exactly physical+old body versus unified new contact: "+Describe());
                if(baseline){Verify(oldBody,.78f,-9,oldLen);Verify(impact,.64f,-4,18964);}else Verify(counter[family],1,-2,29632);
                GD.Print($"ACCEPTED AUDIO {sample}/counter delta={before-foe.Hp} beat={counterBeat.Contact:R}/{counterBeat.Recovery:R} reach={riposte.Reach:R} owners={Cues().Length}");
                ClearAudio();Contact();Silent();
                ResetBout(foe);stage=$"{sample}/miss";Press(MouseButton.Left);var miss=pending;Need(miss!=null,"Real miss queued");
                foe.A.Pos=origin+axis*(miss!.Reach+3);ClearAudio();time=miss.At;Contact();Need(pending==null&&foe.Hp==hp,"Out-of-reach miss no HP");Silent();
                // A guardian shield that becomes live before the pending contact
                // is after the initial reach test, but inside ApplyDamage's real gate.
                var boss=foes.FirstOrDefault(f=>f.Boss);if(boss==null){Spawn(origin+axis*2.2f,true);boss=foes.Last();}
                ResetBout(boss);stage=$"{sample}/shield";Press(MouseButton.Left);var blocked=pending;Need(blocked!=null&&blocked.Target==boss,"Real pending boss strike");
                boss.SignatureUntil=time+10;Need(boss.SignatureLocked,"Real shield state");ClearAudio();time=blocked!.At;Contact();
                Need(boss.Hp==hp&&pending==null&&flow.Confirmed==baseline,"Original shield damage rejected; no local phantom primary confirm");
                if(baseline){Need(Cues().Length==1,"Old false shield confirmation");Verify(oldBody,1.1f,-9,oldLen);}else Silent();
                boss.ClearSignature();ClearAudio();
                // Legacy blocked/defensive and body hit controls remain exact.
                ResetBout(foe);stage=$"{sample}/hurt";Hurt(10,foe);Need(life<MaxLife&&Cues().Length==1,"Real incoming body contact");Verify(impact,1,-5,18964);
                ResetBout(foe);guard=true;Hurt(10,foe);guard=false;Need(life<MaxLife&&Cues().Length==1,"Real held guard contact");Verify(clash,1,-5);
                ClearAudio();
                if(form==1&&!pantera)
                {
                    stage="friendly and safe field rejection";Need(j.JoinFaction(Banner.Home),"Real friendly patrol faction");
                    ResetBout(foe);Need(Friendly(foe)&&allyFocus==null,"Friendly patrol without explicit sparring target");
                    Press(MouseButton.Left);var friendly=pending;Need(friendly!=null&&friendly.Target==foe,"Real pending contact reaches friendly guard");
                    ClearAudio();time=friendly!.At;Contact();Need(foe.Hp==hp&&pending==null&&flow.Confirmed,"Actual rejected friendly hit");
                    if(baseline){Need(Cues().Length==1,"Old false friendly confirmation");Verify(oldBody,1.1f,-9);}else Silent();
                    Need(j.JoinFaction(Banner.None),"Leave faction control");
                    ResetBout(hunter);Need(!CanFightHere(hunter,body.Position),"Real field guard outside permitted danger");
                    Press(MouseButton.Left);var safe=pending;Need(safe!=null&&safe.Target==hunter,"Actual pending protected field contact");
                    ClearAudio();time=safe!.At;Contact();Need(hunter.Hp==hp&&pending==null&&flow.Confirmed,"Actual field gate rejects damage");
                    if(baseline){Need(Cues().Length==1,"Old false field confirmation");Verify(oldBody,1.1f,-9);}else Silent();
                }
                forms++;ClearAudio();
            }
            Need(forms==7,"Six origins and Pantera actual tested");GD.Print($"ACCEPTED CONTACT AUDIO {(baseline?"BASELINE":"CANDIDATE")} COMPLETE 21 normal, 7 counter, 7 miss, 7 shield, friendly/field, guard/parry/hurt");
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
                if(GodotObject.IsInstanceValid(audio)){GD.PushError("Owned audio pool not freed after native drain");result=1;}
            }
            GetTree().Quit(result);
        }
    }
}
