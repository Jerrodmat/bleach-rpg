using Godot;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
namespace Adventure;

public partial class GuardianLastBreathCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/guardian-last-breath-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated guardian-last-breath-test profile");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckGuardianLastBreath();}).CallDeferred();
    }
}

public partial class Expedition
{
    readonly record struct LastBreathAuthority(int HP,float Life,float Energy,int Cleared,int Xp,int Level,int Coins,
        int Progress,float Time,float Recovery,float Dash,float Ward,Vector3 Player,Vector3 Corpse,
        string Message,bool Warning,bool Target,bool Removed,bool TagVisible);
    protected async Task CheckGuardianLastBreath()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Frames(int n=3){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Wait(double t){await ToSignal(GetTree().CreateTimer(t),SceneTreeTimer.SignalName.Timeout);}
        MeshInstance3D[] Art()=>worldActors.GetChildren().OfType<MeshInstance3D>().Where(x=>x.Name=="Guardian_LastBreath").ToArray();
        try
        {
            bool literal=OS.GetCmdlineUserArgs().Contains("guardian-last-breath");
            Need(guardianLastBreathEnabled==literal,"Actual literal default/explicit flag");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            bool victoryBaseline=OS.GetCmdlineUserArgs().Contains("guardian-victory-baseline");
            var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
            Need(pool.Length==8,"Existing actual audio pool unchanged");
            string[] hashes=[
                "5c1d4219209248039aafb3def4b9bc85bfa8f2875da8ae2e992d96131fe5baee",
                "b7cd74f151111189dfdd1ab0c6c372a9885e1fbb41ed0824bc445daf20981e3a",
                "bbd440d4a2d947a8d354a44a071bbba651f208993d81e709e7bd0fd5e4b49319"
            ];
            string Hash(AudioStreamWav clip)=>Convert.ToHexString(SHA256.HashData(clip.Data)).ToLowerInvariant();
            AudioStreamPlayer[] VictoryVoices()=>pool.Where(p=>p.Stream is AudioStreamWav wav&&
                hashes.Contains(Hash(wav))).ToArray();
            void ClearAudio(){foreach(var p in pool){p.Stop();p.Stream=null;}}
            var cueIds=new Dictionary<int,ulong>();
            int victoryCount=0;
            void VerifyVictory(int realm,bool firstClear)
            {
                var actual=VictoryVoices();
                if(victoryBaseline||!firstClear)
                {
                    Need(actual.Length==0,"No first-clear motif on old source or actual denied/rewardless/rematch contact");
                    return;
                }
                Need(actual.Length==1&&actual[0].Playing&&actual[0].Stream is AudioStreamWav clip&&
                    Hash(clip)==hashes[realm]&&clip.MixRate==44100&&!clip.Stereo&&clip.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                    clip.LoopMode==AudioStreamWav.LoopModeEnum.Disabled&&clip.Data.Length==63504&&
                    Mathf.IsEqualApprox(actual[0].PitchScale,1)&&Mathf.IsEqualApprox(actual[0].VolumeDb,-11),
                    $"Actual first guardian clear owns exactly one prewarmed realm motif: realm={realm}, count={actual.Length}, gain={string.Join(",",actual.Select(p=>p.VolumeDb))}");
                ulong id=actual[0].Stream!.GetInstanceId();
                if(cueIds.TryGetValue(realm,out ulong prior))Need(prior==id,"Actual first-clear motif prewarm rebuilt");
                else cueIds[realm]=id;
                victoryCount++;
            }
            int cases=0,rematches=0;
            for(int realm=0;realm<3;realm++)
            {
                string file=ProjectSettings.GlobalizePath("user://guardian-last-breath-"+realm+".json");
                string rematchFile=ProjectSettings.GlobalizePath("user://guardian-last-breath-rematch-"+realm+".json");
                void Seed(string path,int cleared)=>File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=realm,Cleared=cleared,
                    Examined=Enumerable.Range(0,3).Select(i=>i<=realm).ToArray(),
                    Progress=Enumerable.Range(0,3).Select(i=>i<=realm?4:0).ToArray()
                }));
                Seed(file,realm);Seed(rematchFile,realm+1);
                Journey Fresh(bool rematch=false)
                {
                    var q=Journey.Load(rematch?rematchFile:file);
                    Need(q.Realm==realm&&q.Cleared==realm+(rematch?1:0)&&q.BossReady&&!q.OpeningActive,"Actual unlocked solo guardian or actual rematch");
                    q.StartTestRun();return q;
                }
                j=Fresh();wardrobe=Wardrobe.Starter(1);Build();await Frames(4);
                var first=Guardian??throw new InvalidOperationException("Real guardian missing");
                var home=first.Home;
                foreach(var other in foes.Where(o=>o!=first)){other.Hp=0;other.A.Root.Hide();}
                var dir=new[]{Vector3.Back,Vector3.Forward,Vector3.Right,Vector3.Left}
                    .FirstOrDefault(d=>ClearTownPath(home,home+d*2.5f));
                Need(dir!=Vector3.Zero,"Actual clear lane");

                async Task<LastBreathAuthority> Run(bool enabled,bool reduced,bool rematch=false)
                {
                    guardianLastBreathEnabled=enabled;cinematic=!reduced;duel=false;
                    var prior=Guardian;
                    if(prior!=null){ClearWarning(prior);foes.Remove(prior);prior.A.Root.QueueFree();}
                    j=Fresh(rematch);wardrobe=Wardrobe.Starter(1);ResetFlow();Refit();Spawn(home,true);
                    var f=Guardian??throw new InvalidOperationException("Real fresh guardian");
                    await Frames();
                    body.Position=home+dir*2.5f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                    f.A.Pos=home;f.A.Root.Rotation=Vector3.Up*Facing(dir);
                    focus=f;time=20;life=MaxLife;energy=100;guard=false;dodge=dash=ward=recovery=0;
                    release=new();flow=new();f.Delay=0;await Frames(2);
                    var corpse=f.A.Root;
                    var oldScale=corpse.Scale;
                    var marks=f.A.GuardianFallingMarks();
                    Need(marks.Length==(realm==1?8:3),"Actual authored ornament count");
                    Need(!GuardianLastBreathEligible(f)&&Art().Length==0,"Living target cannot arm optional death");
                    int originalHp=f.Hp;
                    ClearAudio();ApplyDamage(1,f,9999,.01f);
                    Need(f.Hp==originalHp&&Art().Length==0&&foes.Contains(f),"Actual missed range cannot arm");
                    VerifyVictory(realm,false);
                    ClearAudio();ApplyDamage(1,f,1,8);
                    Need(f.Hp>0&&Art().Length==0&&foes.Contains(f),"Actual nonlethal cannot arm");
                    VerifyVictory(realm,false);
                    // Fixture deliberately begins the final accepted contact
                    // at 1 HP after the real signature gate. Not a whole boss
                    // encounter or a fabricated reward/kill callback.
                    f.ClearArt();f.Hp=1;focus=f;
                    int beforeClear=j.Cleared,beforeCoins=j.Coins;
                    ClearAudio();ApplyDamage(1,f,9999,8);
                    Need(f.Hp<=0&&!foes.Contains(f)&&Guardian==null&&focus==null&&
                        f.Warning==null&&!f.A.Tag.Visible&&j.Cleared==beforeClear+(rematch?0:1)&&j.Coins>beforeCoins,
                        "Actual lethal callback must synchronously retire and reward once");
                    VerifyVictory(realm,!rematch);
                    GD.Print($"GUARDIAN VICTORY realm={realm} rematch={rematch} visual={enabled&&!reduced} old={victoryBaseline} found={VictoryVoices().Length} clear={beforeClear}->{j.Cleared} " +
                        $"other={string.Join(",",pool.Where(p=>p.Stream is AudioStreamWav wav&&!hashes.Contains(Hash(wav))).Select(p=>$"{Hash((AudioStreamWav)p.Stream!)}:{p.PitchScale}:{p.VolumeDb}"))}");
                    var outcome=new LastBreathAuthority(f.Hp,life,energy,j.Cleared,j.Xp,j.Level,j.Coins,j.Kills,time,
                        recovery,dash,ward,body.Position,corpse.Position,hud.Message,f.Warning!=null,focus!=null,
                        !foes.Contains(f),f.A.Tag.Visible);
                    bool on=enabled&&!reduced;
                    Need(Art().Length==(on?1:0),"Exactly one optional art on accepted kill only");
                    MeshInstance3D? fx=on?Art().Single():null;
                    if(fx!=null)
                    {
                        Need(fx.GetParent()==worldActors&&fx.Position==home&&fx.Mesh is ArrayMesh&&fx.GetChildCount()==0&&
                            fx.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off&&
                            fx.MaterialOverride is ShaderMaterial&&fx.Mesh.GetSurfaceCount()==1,"Native isolated authored mesh");
                        var vertices=fx.Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                        var uv=fx.Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                        var uv2=fx.Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
                        int exact=realm==0?252:realm==1?204:180;
                        Need(vertices.Length==exact&&uv.Length==exact&&uv2.Length==exact&&
                            vertices.All(v=>v.IsFinite())&&uv.All(v=>v.X>=0&&v.X<.4f&&v.Y>0&&v.Y<2.2f)&&
                            uv2.All(v=>v.Y>0&&v.Y<1.2f),"Actual finite bounded shard/sigil payload");
                        Need(marks.All(m=>fx.CustomAabb.HasPoint(m)),"Actual ornament positions inside authored mesh cull envelope");
                        GD.Print($"LAST BREATH native realm={realm} marks={marks.Length} vertices={vertices.Length} bounds={fx.CustomAabb}");
                    }
                    // A second attempted hit on the already removed body
                    // must not create another death effect or reward.
                    ClearAudio();ApplyDamage(1,f,9999,8);
                    Need(j.Cleared==outcome.Cleared&&j.Coins==outcome.Coins&&Art().Length==(on?1:0),"No repeat kill reward/art");
                    VerifyVictory(realm,false);
                    await Wait(.29);
                    if(on)
                    {
                        Need(GodotObject.IsInstanceValid(corpse)&&corpse.Scale.X<oldScale.X&&corpse.Position==home&&
                            GodotObject.IsInstanceValid(fx),"Readable optional retired body and its art, original death position");
                        var p=((ShaderMaterial)fx!.MaterialOverride).GetShaderParameter("phase").AsSingle();
                        Need(p>0&&p<1,"Real tween phase progressed");
                    }
                    else Need(!GodotObject.IsInstanceValid(corpse),"Original .23s death retirement preserved");
                    await Wait(.50);
                    Need(!GodotObject.IsInstanceValid(corpse)&&Art().Length==0&&
                        (!on||!GodotObject.IsInstanceValid(fx)),"Native death/body/mesh retired within .79s");
                    cases++;
                    return outcome;
                }

                var off=await Run(false,false);
                var on=await Run(true,false);
                var reduced=await Run(true,true);
                Need(off==on&&off==reduced,"Exact paired synchronous kill authority "+realm+" "+off+" / "+on+" / "+reduced);
                await Run(false,false,true);rematches++;
                GD.Print($"LAST BREATH PASS realm={realm} same reward={on.Coins} cleared={on.Cleared} xp={on.Xp} actual target removed");
            }
            // Lifecycle on actual crossing owner removal before tween expiry:
            // invoke genuine fresh guardian lethal contact once more and
            // rebuild the world immediately, not a detached global tween.
            guardianLastBreathEnabled=cinematic=true;
            string latest=ProjectSettings.GlobalizePath("user://guardian-last-breath-2.json");
            j=Journey.Load(latest);j.StartTestRun();ResetFlow();Refit();
            Spawn(new Vector3(0,0,-24),true);var doomed=Guardian??throw new InvalidOperationException("Crossing guardian");
            await Frames(4);
            var lane=new[]{Vector3.Back,Vector3.Forward,Vector3.Right,Vector3.Left}
                .FirstOrDefault(d=>ClearTownPath(doomed.Home,doomed.Home+d*2.5f));
            Need(lane!=Vector3.Zero,"Actual crossing clear lane");
            body.Position=doomed.Home+lane*2.5f;body.ResetPhysicsInterpolation();
            doomed.Hp=1;focus=doomed;int crossingClear=j.Cleared;
            ClearAudio();ApplyDamage(1,doomed,9999,8);
            Need(Art().Length==1&&!foes.Contains(doomed)&&j.Cleared==crossingClear+1,"Actual crossing during last-breath art");
            VerifyVictory(2,true);
            var priorWorld=world;var priorArt=Art().Single();var priorCorpse=doomed.A.Root;
            Build();await Frames(4);
            Need(!GodotObject.IsInstanceValid(priorWorld)&&!GodotObject.IsInstanceValid(priorArt)&&
                !GodotObject.IsInstanceValid(priorCorpse)&&Art().Length==0,"Actual crossing owner frees pending entire presentation");
            Need(cases==12&&rematches==3&&(victoryBaseline?victoryCount==0&&cueIds.Count==0:victoryCount==10&&cueIds.Count==3),
                "All earned clears, actual rematch reward controls, and three realm prewarms");
            ClearAudio();
            GD.Print($"GUARDIAN VICTORY {(victoryBaseline?"OLD SILENT":"NATIVE EXACT")} positive={victoryCount} materials={cueIds.Count} rematches={rematches}");
            GD.Print($"GUARDIAN LAST BREATH CHECK COMPLETE literal={literal} {cases} actual paired cases plus actual early world cleanup");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
