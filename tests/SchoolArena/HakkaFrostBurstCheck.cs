using Godot;
using System.IO;
using System.Security.Cryptography;
namespace Adventure;

// Actual Winter Veil techniques, not a direct custom shader invocation.
public partial class HakkaFrostBurstCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/hakka-frost-burst-test"));
        if(DisplayServer.GetName()!="headless" ||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PushError("Use isolated headless Hakka frost burst test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _ = CheckHakkaFrostBurst(); }).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckHakkaFrostBurst()
    {
        const int targetHp=100000;
        static void Need(bool good,string text)
        {
            if(!good)throw new InvalidOperationException(text);
        }
        async Task Frames(int count=2)
        {
            for(int i=0;i<count;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        async Task Wait(float seconds)=>await ToSignal(GetTree().CreateTimer(seconds),SceneTreeTimer.SignalName.Timeout);
        var cueIds=new System.Collections.Generic.Dictionary<string,ulong>();
        bool baseline=OS.GetCmdlineUserArgs().Contains("audio-baseline");
        int exitCode=0;
        static string Sha(byte[] pcm)=>Convert.ToHexString(SHA256.HashData(pcm)).ToLowerInvariant();
        AudioStreamPlayer[] Voices()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in Voices()){p.Stop();p.Stream=null;}}
        void Silent()=>Need(Voices().All(p=>p.Stream==null),"Blocked or duplicate frost action emitted audio");
        void Verify(string hash,float gain,float seconds)
        {
            var pool=Voices();var play=pool.Where(p=>p.Stream!=null).ToArray();
            Need(pool.Length==8&&play.Length==1,"Exactly one actual frost cue");
            var clip=play[0].Stream as AudioStreamWav;
            Need(clip!=null&&clip.MixRate==44100&&!clip.Stereo&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                Sha(clip.Data)==hash&&Mathf.IsEqualApprox(clip.Data.Length/88200f,seconds)&&
                Mathf.IsEqualApprox(play[0].PitchScale,1)&&Mathf.IsEqualApprox(play[0].VolumeDb,gain),
                "Actual frost stage exact PCM/pitch/gain "+hash);
            ulong id=clip!.GetInstanceId();
            if(cueIds.TryGetValue(hash,out ulong previous))Need(previous==id,"Prewarmed frost resource rebuilt");
            else cueIds[hash]=id;
        }

        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Exact V3 bank pin");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://hakka-synthetic.json");
            File.WriteAllText(file,"""
                {"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,
                "SurveyRank":2,"Remembered":7,"BellflowerRank":3,
                "BladeQuestStarted":true,"BladeProofs":7,"BladePact":true}
                """);
            j=Journey.Load(file);j.StartTestRun();
            Need(j.BankaiUnlocked&&j.ReleaseUnlocked&&!j.OpeningActive,"Real synthetic Bankai progression");
            int index=Array.FindIndex(j.Schools,s=>s.Name=="Winter Veil");
            Need(index>=0&&j.Study(index)&&j.ActiveSchool?.Name=="Winter Veil"&&j.LearnedSkill(12),"Actual Winter Veil school");
            wardrobe=Wardrobe.Starter(1);Build();await Frames(4);
            var school=j.ActiveSchool!;
            var art=j.TechniqueFor(12);
            Need(art.Range==6&&art.Cost==25&&art.Percent==280&&
                school.Play.AreaFor(12)==Area.Ring,"Authentic finale footprint/range/cost changed");

            for(int test=0;test<3;test++)
            {
                bool bankai=test>0;
                release=new();EndRegalia();ResetFlow();ResetReiatsu();
                guard=false;ward=dodge=dash=recovery=0;time=10+20*test;life=MaxLife;energy=100;saveAt=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes)
                {
                    f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;f.Hp=0;f.A.Root.Hide();
                }
                body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                var origin=body.Position;
                float gap=test==2?5.5f:3.7f;
                var axes=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right};
                Vector3 axis=axes.FirstOrDefault(a=>
                    ClearTownPath(origin,origin+a*gap)&&
                    ClearTownPath(origin,origin+a.Cross(Vector3.Up)*gap)&&
                    ClearTownPath(origin,origin-a*1.2f));
                Need(axis!=Vector3.Zero,"Actual open terrain for ring sample");
                var primary=foes[2];var other=foes[3];var outside=foes[4];
                foreach(var f in new[]{primary,other,outside})
                {
                    f.Hp=f.Max=targetHp;f.A.Root.Show();f.CastUntil=0;
                    Need(!f.Heavyweight&&!Friendly(f)&&!Shielded(f),"Ordinary unlocked enemy fixture");
                }
                primary.A.Pos=origin+axis*gap;
                other.A.Pos=origin+axis.Cross(Vector3.Up)*gap;
                outside.A.Pos=origin-axis*1.2f;
                focus=primary;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                release.Land(true,false,false,false);ClearAudio();ActivateRelease();
                Need(Released&&!release.Bankai,"Actual first V");
                Verify("56dd4ab6ca0b7e94fb95558658862a2f24c544bb064d7e414099aa390bddf984",-7,.77f);
                if(bankai)
                {
                    ClearAudio();ActivateRelease();
                    Verify("664b77a70213bcb150aaa9f052dca55d25d378218b67f23bc1ff9fea2056fd67",-7,.93f);
                }
                Need(Released&&release.Bankai==bankai,"Actual stage selection");
                ClearAudio();await Wait(1.18f);await Frames();Silent();
                // Real blocked low resource and out-of-range primary before
                // the ordinary accepted ring path. No preview sound or cost.
                energy=0;recovery=0;float initialClock=release.Remaining;
                CastTechnique(12);Silent();
                Need(primary.Hp==targetHp&&energy==0&&extraCooldowns[12]==0&&release.Remaining==initialClock,
                    "Blocked low SP ring untouched");
                float before=60;energy=before;
                var to=primary.A.Pos;
                primary.A.Pos=origin+axis*30;other.Hp=outside.Hp=0;
                CastTechnique(12);Silent();
                Need(primary.Hp==targetHp&&energy==before&&extraCooldowns[12]==0&&release.Remaining==initialClock,
                    "Blocked target beyond real ring range");
                primary.A.Pos=to;other.Hp=outside.Hp=targetHp;
                var old=worldActors.GetChildren().OfType<MeshInstance3D>().Select(n=>n.GetInstanceId()).ToHashSet();
                ClearAudio();CastTechnique(12);
                Verify(bankai?(baseline?"af5b881609fa46dc822eba47a2cca0c0c2f4b3d486848d0508602df2324857aa":
                    "cc6a15c513cff0006aacb61e94eb11384d1f0aae7bcbca5cb375d92f6a0d5ec1"):
                    "ca69681c5a70216a56f2612d433a34395aefcf6e6aae99d3479998610ee2d13a",
                    -5,bankai?(baseline?.70f:.86f):.64f);
                Need(primary.Hp<targetHp&&other.Hp<targetHp&&outside.Hp==targetHp,
                    "Actual ring must hit primary and opposite annulus foe, not the inner hole");
                Need(Mathf.Abs(energy-(before-art.Cost))<.002f&&
                    Mathf.Abs(extraCooldowns[12]-art.Cooldown)<.002f&&Mathf.Abs(recovery-.28f)<.002f,
                    "Existing SP/cooldown/recovery changed");
                int postPrimary=primary.Hp,postOther=other.Hp,postOutside=outside.Hp;
                float postSp=energy,postCd=extraCooldowns[12],postRemaining=release.Remaining;
                ClearAudio();CastTechnique(12);Silent();
                Need(primary.Hp==postPrimary&&other.Hp==postOther&&outside.Hp==postOutside&&
                    energy==postSp&&extraCooldowns[12]==postCd&&release.Remaining==postRemaining,
                    "Actual duplicate blocked by existing recovery/cooldown");
                var fresh=worldActors.GetChildren().OfType<MeshInstance3D>().Where(m=>!old.Contains(m.GetInstanceId())).ToArray();
                var effects=fresh.Where(m=>m.Name.ToString().StartsWith("ZanHakkaFrostBurstFx",StringComparison.Ordinal)).ToArray();
                Need(effects.Length==(bankai?1:0),"Only actual Bankai finale owns the new single effect");
                if(bankai)
                {
                    var effect=effects[0];var mat=(ShaderMaterial)effect.MaterialOverride!;
                    Need(effect.GlobalPosition.DistanceTo(origin+Vector3.Up*.06f)<.001f&&
                        effect.Mesh!.GetSurfaceCount()==1&&mat.GetShaderParameter("phase").AsSingle()<.001f&&
                        !mat.GetShaderParameter("moving").AsBool(),
                        "Frost ring must start at actual caster, not an undershooting projectile");
                    using var arrays=effect.Mesh.SurfaceGetArrays(0);
                    var v=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var uv=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                    var colors=arrays[(int)Mesh.ArrayType.Color].AsColorArray();
                    Need(v.Length==uv.Length&&v.Length==colors.Length&&v.Length>1000&&v.Length<2400&&
                        v.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&uv.All(p=>p.X>=0&&p.Y<=1&&p.X<p.Y),
                        "Real native bounded frost mesh");
                    float Radial(Vector3 p)=>new Vector2(p.X,p.Z).Length();
                    Vector3[] Group(float end)=>v.Where((p,i)=>Mathf.Abs(uv[i].Y-end)<.0003f).ToArray();
                    float min=gap-1.3f,max=Mathf.Min(art.Range,gap+1.3f);
                    var ringIn=Group(.63f);var ringOut=Group(.79f);
                    Need(ringIn.Length==52*6&&ringOut.Length==52*6&&
                        Mathf.Abs(ringIn.Min(Radial)-min)<.002f&&
                        Mathf.Abs(ringOut.Max(Radial)-max)<.002f&&
                        ringIn.All(p=>Radial(p)<min+.041f)&&ringOut.All(p=>Radial(p)>max-.045f)&&
                        ringOut.All(p=>p.Y<.08f),
                        "Frost contour must match exact annulus and hard range, never cover center or beyond range");
                    var column=Group(.56f);
                    Need(column.Length==8*6&&column.All(p=>Radial(p)<.3f)&&column.Max(p=>p.Y)>2.9f,
                        "Actual cold pillar no longer originates at caster");
                    var shards=Group(.94f);
                    Need(shards.Length==14*54&&shards.All(p=>Radial(p)>min+.06f&&Radial(p)<max-.06f&&p.Y<1.1f),
                        "Sparse crystallization escaped accepted band");
                    var snap=Group(.52f);var snapCenter=to+Vector3.Up*1.36f;
                    Need(snap.Length==8*3&&snap.All(p=>(p+effect.GlobalPosition).DistanceTo(snapCenter)<.76f),
                        "Immediate freeze fracture must be centered on actual primary");
                    Need(uv.Where(t=>Mathf.Abs(t.Y-.52f)<.0003f).All(t=>t.X==0)&&
                        uv.Where(t=>Mathf.Abs(t.Y-.94f)<.0003f).Min(t=>t.X)>.05f,
                        "Freeze contact must precede sparse trailing crystallization");
                    await Wait(.19f);
                    float phase=mat.GetShaderParameter("phase").AsSingle();
                    Need(GodotObject.IsInstanceValid(effect)&&phase>.08f&&phase<.65f,
                        "Actual lifetime phase not advancing");
                    await Wait(.85f);await Frames();
                    Need(!GodotObject.IsInstanceValid(effect),"Frost burst transient leaked");
                    GD.Print($"HAKKA FROST PASS gap={gap:F2} trueRing={min:F2}..{max:F2} vertices={v.Length} phase={phase:F3}");
                }
                else await Wait(1.05f);
                Silent();
                Need(primary.Hp==postPrimary&&other.Hp==postOther&&outside.Hp==postOutside&&
                    energy==postSp&&extraCooldowns[12]==postCd&&release.Remaining==postRemaining,
                    "No delayed additional sound, damage, cost or clock");
                GD.Print($"HAKKA ACTUAL CAST bankai={bankai} primary={targetHp-primary.Hp} ring={targetHp-other.Hp} innerMiss={targetHp-outside.Hp} SP={energy:F2}");
                // Same true stage, separate accepted opener control.
                energy=100;recovery=0;int beforeOpener=primary.Hp;
                ClearAudio();CastTechnique(11);
                Need(primary.Hp<beforeOpener&&extraCooldowns[11]>0,"Actual unchanged Frost Lance/Hakuren opener");
                Verify(bankai?"ac16d26bac59efdfc78dd16952c4913ec57f21453d7ccedddba5dd150b879422":
                    "132baffd8c40c536efc798b672a2f1d0833fff52903d4442bb3c3414ea6e69ed",-7,bankai?.58f:.52f);
            }
            Need(cueIds.Count==6,"Actual unchanged opener/reveal plus distinct stage finale resources");
            GD.Print($"HAKKA FROST AUDIO {(baseline?"BASELINE":"NATIVE")} COMPLETE 3 actual stage/ring casts, control V/openers, no blocked/duplicate/late audio.");
            GD.Print("HAKKA FROST BURST COMPLETE 3 actual stage/ring casts");
        }
        catch(Exception e){GD.PushError(e.ToString());exitCode=1;}
        finally
        {
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                ClearAudio();
                ulong began=Time.GetTicksMsec();int frames=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
                while(frames<4||Time.GetTicksMsec()-began<250);
                audio.QueueFree();await Frames(5);
                if(GodotObject.IsInstanceValid(audio)){GD.PushError("Owned frost audio not freed");exitCode=1;}
            }
            GetTree().Quit(exitCode);
        }
    }
}
