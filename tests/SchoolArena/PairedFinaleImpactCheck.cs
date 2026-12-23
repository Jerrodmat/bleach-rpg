using Godot;
using System.IO;

namespace Adventure;

// Real equipped signature casts, including the school sequence check. No
// direct call to ImpactCue, no forged bonus, no artificial hit stop.
public partial class PairedFinaleImpactCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/paired-finale-impact-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated paired finale impact profile.");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckPairedFinaleImpact();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckPairedFinaleImpact()
    {
        const int hp=100000;
        const float dt=1f/60;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool ok,string detail){if(!ok)throw new InvalidOperationException(detail);}
        async Task Frames(int n)
        {for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        Journey Profile(int route,string key)
        {
            var path=ProjectSettings.GlobalizePath("user://paired-finale-"+route+".json");
            File.WriteAllText(path,$$"""
            {"Route":{{route}},"Awakened":true,"Level":43,"Training":3,"OriginStep":3,
             "Cleared":3,"SurveyRank":2,"Remembered":7}
            """);
            var journey=Journey.Load(path);journey.StartTestRun();
            int index=Array.FindIndex(journey.Schools,s=>s.Name==key);
            Need(index>=0&&journey.Study(index)&&journey.ReleaseUnlocked&&journey.EquipTalent(Talent.None),
                "Actual school unlock "+key);
            return journey;
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            j=Profile(2,"Silver Kite");wardrobe=Wardrobe.Starter(2);Build();SetupNetwork();await Frames(4);

            int cases=0;
            foreach(var (route,key,gap,shape) in new[]{
                (2,"Silver Kite",9f,TechniqueShape.Shot),
                (5,"Blue Prowler",3.4f,TechniqueShape.Wave)})
            {
                // Each case owns fresh earned progression + real first V:
                // no previous mark, perk, cooldown or learned reward leaks.
                (int Damage,int Splash,float Spirit,float Cooldown,float Recovery,float Stun,float Brace,Vector3 Shove,float Vertical)? control=null;
                for(int mode=0;mode<3;mode++)
                {
                    bool paired=mode!=0, cameraOn=mode!=2;
                    cinematic=cameraOn;
                    j=Profile(route,key);wardrobe=Wardrobe.Starter(route);
                    Close();ResetFlow();release=new();EndRegalia();Refit();
                    time=20+cases*20;guard=false;ward=dodge=dash=recovery=0;
                    life=MaxLife;energy=100;Array.Clear(cooldown);Array.Clear(extraCooldowns);
                    foreach(var f in foes)
                    {f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Hp=0;f.A.Root.Hide();}
                    var primary=foes[2];var other=foes[3];
                    var origin=new Vector3(0,0,-10);
                    Vector3 axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                        ClearTownPath(origin-a*3,origin+a*(gap+1.5f))&&
                        ClearTownPath(origin+a*gap,origin+a*(gap+1)+a.Cross(Vector3.Up)*.45f));
                    Need(axis!=Vector3.Zero,"Real open lane for "+key);
                    body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();yaw=Facing(axis);
                    primary.Hp=primary.Max=hp;primary.A.Root.Show();primary.A.Pos=origin+axis*gap;
                    Need(!primary.Heavyweight&&!Friendly(primary)&&!Shielded(primary),"Actual eligible primary foe");
                    focus=primary;player.Root.Rotation=Vector3.Up*yaw;
                    await Frames(2);
                    release.Land(true,false,false,false);ActivateRelease();
                    Need(Released&&j.ActiveSchool?.Finale.Shape==shape,"Actual first release and authored shape");
                    if(paired)
                    {
                        ClearCamera();
                        CastTechnique(11);
                        Need(primary.Hp<hp&&extraCooldowns[11]>0&&sequence.Marked(primary,time)&&
                            Mathf.IsEqualApprox(impactWeight,.22f),"Ordinary opener remained light; real mark created");
                        // Run the authored motion/recovery instead of inventing
                        // a pair; no skill cooldown, mark or bonus is reset.
                        for(int i=0;i<30;i++)
                        {
                            await Frames(1);
                            time+=dt;recovery=Mathf.Max(0,recovery-dt);
                            var v=Vector3.Zero;ApplySchoolMotion(ref v,dt);
                            body.Velocity=v;body.MoveAndSlide();TickReaction(primary,dt);
                        }
                        Need(sequence.Marked(primary,time)&&recovery<=0,"Actual short pair window");
                    }
                    else Need(!sequence.Marked(primary,time),"No forged setup");
                    // Add a true splash victim once the opener has resolved.
                    var direction=Flat(primary.A.Pos-body.Position).Normalized();
                    other.A.Pos=primary.A.Pos+direction*.65f+direction.Cross(Vector3.Up)*.32f;
                    other.Hp=other.Max=hp;other.A.Root.Show();
                    Need(!Friendly(other)&&!Shielded(other)&&!other.Heavyweight&&
                        SchoolSplash(j.ActiveSchool!.Play.Finale,body.Position,primary,j.ActiveSchool.Finale.Range).Contains(other),
                        "Actual authored finale includes secondary foe");
                    focus=primary;
                    int before=primary.Hp,otherBefore=other.Hp;
                    var point=primary.A.Pos+Vector3.Up*1.36f;
                    var oldLabels=worldActors.GetChildren().OfType<Label3D>().Select(n=>n.GetInstanceId()).ToHashSet();
                    var oldSparks=liveContactSparks.Where(n=>GodotObject.IsInstanceValid(n)&&!n.IsQueuedForDeletion())
                        .Select(n=>n.GetInstanceId()).ToHashSet();
                    ClearCamera();hud.TrainingHint="";energy=90; // same ample budget for all finale comparisons
                    CastTechnique(12);
                    int damage=before-primary.Hp,splash=otherBefore-other.Hp;
                    Need(damage>0&&splash>0&&extraCooldowns[12]>0&&energy<100&&!sequence.Marked(primary,time),
                        "Actual damaging finale and real resource spend");
                    Need(hud.TrainingHint.Contains($"+{j.ActiveSchool.Bonus}%")==paired,
                        "Real finale qualified from its authored sequence, not a synthetic bonus");
                    bool emphatic=paired&&!baseline;
                    float weight=emphatic?.62f:.22f;
                    Need(Mathf.IsEqualApprox(impactWeight,weight),"Contact envelope mismatch "+key+" mode "+mode);
                    var added=worldActors.GetChildren().OfType<Label3D>().Where(n=>!oldLabels.Contains(n.GetInstanceId())).ToArray();
                    var main=added.Single(n=>n.Text==damage.ToString()&&n.GlobalPosition.DistanceTo(
                        point+new Vector3(.49f,.34f,.12f))<.03f);
                    Need(main.FontSize==(emphatic?76:58)&&main.Modulate.IsEqualApprox(
                        emphatic?new Color("ffdb83"):Colors.White),"Only actual paired primary gets emphasis");
                    Need(added.Any(n=>n!=main&&n.Text==splash.ToString()&&n.FontSize==58&&n.Modulate.IsEqualApprox(Colors.White)),
                        "Collateral victim remains ordinary white number");
                    var spawned=liveContactSparks.Where(n=>GodotObject.IsInstanceValid(n)&&!n.IsQueuedForDeletion()&&
                        !oldSparks.Contains(n.GetInstanceId())).ToArray();
                    Need(spawned.Length==(emphatic&&cameraOn?1:0),"Exactly one confirmed strong spark and camera preference");
                    if(spawned.Length==1)Need(spawned[0].GlobalPosition.DistanceTo(point)<.03f,"Spark anchored to actual contacted chest");

                    var result=(damage,splash,energy,extraCooldowns[12],recovery,primary.Stun,primary.Brace,primary.Shove,primary.Vertical);
                    if(mode==1)control=result;
                    if(mode==2)
                    {
                        Need(control.HasValue,"Missing prior comparison");
                        var c=control.Value;
                        Need(c.Damage==damage&&c.Splash==splash&&Mathf.IsEqualApprox(c.Spirit,energy)&&
                            Mathf.IsEqualApprox(c.Cooldown,extraCooldowns[12])&&Mathf.IsEqualApprox(c.Recovery,recovery)&&
                            Mathf.IsEqualApprox(c.Stun,primary.Stun)&&Mathf.IsEqualApprox(c.Brace,primary.Brace)&&
                            c.Shove.IsEqualApprox(primary.Shove)&&Mathf.IsEqualApprox(c.Vertical,primary.Vertical),
                            "Camera preference changed actual damage/resources/reaction");
                    }
                    time+=.06f;
                    Vector3 aim=body.Position+Vector3.Up*1.48f;float tilt=.14f;
                    _=FrameCombat(dt,ref aim,ref tilt);
                    if(!cameraOn)
                        Need(Mathf.IsZeroApprox(camera.HOffset)&&Mathf.IsZeroApprox(camera.VOffset)&&
                            Mathf.IsZeroApprox(lensRoll)&&speedLines?.Visible!=true,
                            "Reduced camera mode remains respected");
                    GD.Print($"PAIRED FINALE {(baseline?"BASELINE":"PASS")} {key} paired={paired} camera={cameraOn} "+
                        $"damage={damage}/{splash} SP={energy:F3} cd={extraCooldowns[12]:F3} recovery={recovery:F3} "+
                        $"stun={primary.Stun:F3} brace={primary.Brace:F3} weight={impactWeight:F3} spark={spawned.Length} font={main.FontSize}");
                    cases++;
                    await Frames(66);
                }
            }
            GD.Print($"PAIRED FINALE IMPACT {(baseline?"BASELINE":"COMPLETE")} {cases}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
