using Godot;
using System.IO;
using System.Security.Cryptography;
using BleachRpg.GodotGame.Audio;
namespace Adventure;

// Actual ordinary and Gran Rey core art casts. Geometry and damage are
// inspected in the same frame, with no test-only combat/presentation hook.
public partial class PlayerCeroContactCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/player-cero-contact-test"));
        if(DisplayServer.GetName()!="headless" ||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated player Cero contact profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _ = CheckPlayerCeroContact(); }).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckPlayerCeroContact()
    {
        const int targetHp=100000;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        bool audioBaseline=OS.GetCmdlineUserArgs().Contains("audio-baseline");
        int exitCode=0;
        const string generic="20e7d4071dec0f898cc6f57b7c6a7c74e1264c58eaf5e429dfdf92f6a0349c23";
        const string bala="53d96569f025b8207c81627a0cb3621559a9b4cd9c2f5705b35010e581a505e1";
        const string normal="e640c25a9ae4fc79c049633fc46b3d3fcec33ffc38804a2422b39d92483a3f9f";
        const string granRey="be82b9cbbd1c3d064ed34e1206aab1df59ed290e9bf22b9dca91accd240f9f7a";
        static string Sha(byte[] pcm)=>Convert.ToHexString(SHA256.HashData(pcm)).ToLowerInvariant();
        AudioStreamPlayer[] SoundPool()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in SoundPool()){p.Stop();p.Stream=null;}}
        void VerifyAudio(string hash,float gain,string label)
        {
            var pool=SoundPool();var playing=pool.Where(p=>p.Stream!=null).ToArray();
            Need(pool.Length==8&&playing.Length==1,"Exactly one actual piercing cue "+label);
            var clip=playing[0].Stream as AudioStreamWav;
            Need(clip!=null&&clip.MixRate==44100&&!clip.Stereo&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                Sha(clip.Data)==hash&&Mathf.IsEqualApprox(playing[0].PitchScale,1)&&
                Mathf.IsEqualApprox(playing[0].VolumeDb,gain),"Actual piercing PCM/gain "+label);
            GD.Print("PLAYER CERO AUDIO "+label+" SHA="+hash);
        }
        void SilentAudio()=>Need(SoundPool().All(p=>p.Stream==null),"Blocked piercing art emitted extra cue");
        static void Need(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException(message);
        }
        async Task Frames(int count)
        {
            for(int i=0;i<count;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Exact pinned V3 bank");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int test=0;test<2;test++)
            {
                bool peak=test==1;
                string file=ProjectSettings.GlobalizePath("user://player-cero-"+test+".json");
                // Same earned legacy-save migration used by SchoolArena.
                File.WriteAllText(file,
                    """
                    {"Route":5,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,
                    "Cleared":3,"SurveyRank":2,"Remembered":7,"Uses":[2,2,2,2]}
                    """);
                j=Journey.Load(file);
                Need(j.ResurreccionUnlocked&&j.SegundaEtapa&&j.Unlocked(4),"actual synthetic Arrancar progression");
                j.StartTestRun();wardrobe=Wardrobe.Starter(5);Build();
                if(test==0)SetupNetwork();
                await Frames(4);
                var primary=foes[2];var pierce=foes[3];var miss=foes[4];
                foreach(var f in foes)
                {
                    f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;
                    f.Hp=0;f.A.Root.Hide();
                }
                body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                var origin=body.Position;
                float gap=peak?10f:5f;
                var axes=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right};
                Vector3 axis=axes.FirstOrDefault(a=>
                    ClearTownPath(origin,origin+a*gap)&&ClearTownPath(origin,origin+a*(gap+3))&&
                    ClearTownPath(origin,origin+a*gap+a.Cross(Vector3.Up)*3.5f));
                Need(axis!=Vector3.Zero,"actual open terrain for range sample");
                foreach(var f in new[]{primary,pierce,miss})
                {
                    f.Hp=f.Max=targetHp;f.A.Root.Show();f.CastUntil=0;
                    Need(!f.Heavyweight&&!Friendly(f)&&!Shielded(f),"ordinary unlocked enemy fixture");
                }
                primary.A.Pos=origin+axis*gap;
                pierce.A.Pos=origin+axis*(gap+3);
                miss.A.Pos=origin+axis*gap+axis.Cross(Vector3.Up)*3.5f;
                focus=primary;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                time=10+20*test;life=MaxLife;energy=100;
                guard=false;dodge=dash=ward=recovery=0;Array.Clear(cooldown);
                if(peak){release.Land(true,false,false,false);ActivateRelease();}
                Need(GranRey==peak,"real ordinary or Gran Rey state");
                var expected=primary.A.Pos+Vector3.Up*1.36f;
                var beamOrigin=origin+Vector3.Up*1.1f;
                string name=peak?"AQInk_GranReyCero":"AQInk_Cero";
                var old=worldActors.GetChildren().OfType<MeshInstance3D>().Select(n=>n.GetInstanceId()).ToHashSet();
                // Stay between mastery thresholds: a legitimate UI rank-up
                // is neither a second physical discharge nor a test failure.
                int mastery=j.Rank(Discipline.Arts), artRank=j.ArtRank(4);
                ClearAudio();Attack(4);
                VerifyAudio(audioBaseline?generic:peak?granRey:normal,
                    audioBaseline||peak?-9f:-8f,peak?"Gran Rey":"ordinary Cero");
                Need(j.Rank(Discipline.Arts)==mastery&&j.ArtRank(4)==artRank,
                    "Fixture accidentally triggered a separate progression cue");
                Need(primary.Hp<targetHp&&pierce.Hp<targetHp&&miss.Hp==targetHp,
                    "actual Cero still hits primary and on-axis foe, not outside lane");
                Need(Mathf.IsEqualApprox(cooldown[3],16)&&Mathf.IsEqualApprox(energy,60),
                    "actual cost and cooldown paid");
                var effect=worldActors.GetChildren().OfType<MeshInstance3D>().Single(m=>
                    !old.Contains(m.GetInstanceId())&&m.Name.ToString().StartsWith(name,StringComparison.Ordinal));
                Need(effect.GlobalPosition.IsEqualApprox(beamOrigin)&&
                    effect.MaterialOverride is ShaderMaterial&&effect.Mesh!=null,
                    "existing full-range beam source");
                var mat=(ShaderMaterial)effect.MaterialOverride!;
                var impact=mat.GetShaderParameter("impact_position").AsVector3()+effect.GlobalPosition;
                Need(mat.GetShaderParameter("phase").AsSingle()<.001f,"contact effect begins this cast");
                using var arrays=effect.Mesh!.SurfaceGetArrays(0);
                var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var channels=arrays[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
                Need(vertices.Length>=1000&&vertices.Length<=3000&&vertices.Length==channels.Length&&
                    vertices.All(v=>float.IsFinite(v.X+v.Y+v.Z)),"bounded one-mesh cue");
                var localImpact=vertices.Where((v,i)=>channels[i].X>2.5f).ToArray();
                Need(localImpact.Length>=140&&localImpact.All(v=>
                    (v+effect.GlobalPosition).DistanceTo(impact)<3.3f),
                    "ring/shards actually located around declared impact");
                Need(vertices.Where((v,i)=>channels[i].X<.5f).Max(v=>v.Dot(axis))>=29.99f,
                    "full 30m beam still visible beyond first victim");
                if(baseline)
                    Need((impact-(beamOrigin+axis*30)).Length()<.01f&&impact.DistanceTo(expected)>19f,
                        "baseline actual distal flash is not the near target");
                else
                    Need(impact.DistanceTo(expected)<.01f&&
                        localImpact.All(v=>(v+effect.GlobalPosition).DistanceTo(expected)<3.3f),
                        "primary contact flash now matches actual victim");
                GD.Print($"PLAYER CERO {(baseline?"BASELINE":"PASS")} peak={peak} primaryDamage={targetHp-primary.Hp} "+
                    $"piercedDamage={targetHp-pierce.Hp} outsideDamage={targetHp-miss.Hp} "+
                    $"SP={energy:F3} cooldown={cooldown[3]:F3} gap={gap:F2} impactError={impact.DistanceTo(expected):F3}");
                int dealtHp=primary.Hp;float paid=energy,cd=cooldown[3];
                ClearAudio();Attack(4);SilentAudio(); // recovery gate
                Need(primary.Hp==dealtHp&&energy==paid&&cooldown[3]==cd,"Recovery must not replay Cero");
                recovery=0;ClearAudio();Attack(4);SilentAudio(); // actual cooldown gate
                Need(primary.Hp==dealtHp&&energy==paid&&cooldown[3]==cd,"Cooldown must not replay Cero");
                await Frames(66);
                Need(!GodotObject.IsInstanceValid(effect),"existing Cero tween lifetime leaked");
                if(peak)
                {
                    // Actual same fully released profile, different core art.
                    // Restore only the fixture's target positions and SP.
                    foreach(var f in new[]{primary,pierce,miss})
                    {f.Recover();ClearWarning(f);f.Hp=f.Max=targetHp;f.A.Root.Show();}
                    primary.A.Pos=origin+axis*gap;
                    pierce.A.Pos=origin+axis*(gap+3);
                    miss.A.Pos=origin+axis*gap+axis.Cross(Vector3.Up)*3.5f;
                    body.Position=origin;body.ResetPhysicsInterpolation();focus=primary;
                    energy=100;recovery=0;cooldown[0]=0;
                    Need(Released&&Piercing(1)&&ClearTownPath(body.Position,primary.A.Pos),"Actual released Bala lane");
                    ClearAudio();Attack(1);
                    VerifyAudio(audioBaseline?generic:bala,audioBaseline?-9f:-8.5f,"released piercing Bala");
                    Need(primary.Hp<targetHp&&pierce.Hp<targetHp&&miss.Hp==targetHp&&
                        Mathf.IsEqualApprox(energy,90)&&Mathf.IsEqualApprox(cooldown[0],2),
                        "Released Bala's actual piercing damage/clock unchanged");
                    int balaHp=primary.Hp;ClearAudio();Attack(1);SilentAudio();
                    Need(primary.Hp==balaHp&&energy==90&&cooldown[0]==2,"Bala recovery did not gate repeat");
                }
            }
            GD.Print(baseline?"PLAYER CERO BASELINE COMPLETE 2":"PLAYER CERO CONTACT COMPLETE 2");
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
                audio.QueueFree();
                for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(GodotObject.IsInstanceValid(audio)){GD.PushError("Owned audio pool not freed after native drain");exitCode=1;}
            }
            GetTree().Quit(exitCode);
        }
    }
}
