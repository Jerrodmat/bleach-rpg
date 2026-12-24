using Godot;
using System;
using System.IO;
using System.Linq;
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
            int cases=0;
            for(int realm=0;realm<3;realm++)
            {
                string file=ProjectSettings.GlobalizePath("user://guardian-last-breath-"+realm+".json");
                File.WriteAllText(file,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=1,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=realm,Cleared=realm,
                    Examined=Enumerable.Range(0,3).Select(i=>i<=realm).ToArray(),
                    Progress=Enumerable.Range(0,3).Select(i=>i<=realm?4:0).ToArray()
                }));
                Journey Fresh()
                {
                    var q=Journey.Load(file);Need(q.Realm==realm&&q.BossReady&&!q.OpeningActive,"Actual unlocked solo guardian");
                    q.StartTestRun();return q;
                }
                j=Fresh();wardrobe=Wardrobe.Starter(1);Build();await Frames(4);
                var first=Guardian??throw new InvalidOperationException("Real guardian missing");
                var home=first.Home;
                foreach(var other in foes.Where(o=>o!=first)){other.Hp=0;other.A.Root.Hide();}
                var dir=new[]{Vector3.Back,Vector3.Forward,Vector3.Right,Vector3.Left}
                    .FirstOrDefault(d=>ClearTownPath(home,home+d*2.5f));
                Need(dir!=Vector3.Zero,"Actual clear lane");

                async Task<LastBreathAuthority> Run(bool enabled,bool reduced)
                {
                    guardianLastBreathEnabled=enabled;cinematic=!reduced;duel=false;
                    var prior=Guardian;
                    if(prior!=null){ClearWarning(prior);foes.Remove(prior);prior.A.Root.QueueFree();}
                    j=Fresh();wardrobe=Wardrobe.Starter(1);ResetFlow();Refit();Spawn(home,true);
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
                    ApplyDamage(1,f,9999,.01f);
                    Need(f.Hp==originalHp&&Art().Length==0&&foes.Contains(f),"Actual missed range cannot arm");
                    ApplyDamage(1,f,1,8);
                    Need(f.Hp>0&&Art().Length==0&&foes.Contains(f),"Actual nonlethal cannot arm");
                    // Fixture deliberately begins the final accepted contact
                    // at 1 HP after the real signature gate. Not a whole boss
                    // encounter or a fabricated reward/kill callback.
                    f.ClearArt();f.Hp=1;focus=f;
                    int beforeClear=j.Cleared,beforeCoins=j.Coins;
                    ApplyDamage(1,f,9999,8);
                    Need(f.Hp<=0&&!foes.Contains(f)&&Guardian==null&&focus==null&&
                        f.Warning==null&&!f.A.Tag.Visible&&j.Cleared==beforeClear+1&&j.Coins>beforeCoins,
                        "Actual lethal callback must synchronously retire and reward once");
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
                    ApplyDamage(1,f,9999,8);
                    Need(j.Cleared==outcome.Cleared&&j.Coins==outcome.Coins&&Art().Length==(on?1:0),"No repeat kill reward/art");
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
            doomed.Hp=1;focus=doomed;ApplyDamage(1,doomed,9999,8);
            Need(Art().Length==1&&!foes.Contains(doomed),"Actual crossing during last-breath art");
            var priorWorld=world;var priorArt=Art().Single();var priorCorpse=doomed.A.Root;
            Build();await Frames(4);
            Need(!GodotObject.IsInstanceValid(priorWorld)&&!GodotObject.IsInstanceValid(priorArt)&&
                !GodotObject.IsInstanceValid(priorCorpse)&&Art().Length==0,"Actual crossing owner frees pending entire presentation");
            GD.Print($"GUARDIAN LAST BREATH CHECK COMPLETE literal={literal} {cases} actual paired cases plus actual early world cleanup");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
