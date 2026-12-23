using Godot;
using System.IO;
using BleachRpg.Core.Combat;

namespace Adventure;

public partial class FieldCastResponseCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/field-cast-response-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated field cast response test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckFieldCastResponse();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckFieldCastResponse()
    {
        const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        void Deliver(Key button)
        {
            using var e=new InputEventKey{Keycode=button,PhysicalKeycode=button,Pressed=true};
            _UnhandledInput(e);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            for(int sample=0;sample<4;sample++)
            {
                bool hado=sample is 0 or 2,rebound=sample==1,unbound=sample==2,cero=sample==3;
                int realm=hado?1:2,route=cero?5:1;
                stage=sample switch{0=>"actual Hadō resource and response boundaries",1=>"actual tracking Bala rebound key",
                    2=>"actual Hadō unbound core, legal X",_=>"actual Arrancar Cero alternate"};
                string seed=ProjectSettings.GlobalizePath("user://field-cast-response-"+sample+".json");
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=route,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=realm,Cleared=realm
                }));
                j=Journey.Load(seed);Need(j.Realm==realm&&j.Route==route&&j.Awakened,"actual ordinary field profile");
                j.StartTestRun();
                if(rebound)Need(j.BindSkill(9,1),"actual key 0 assignment before combat");
                if(unbound)Need(j.BindSkill(0,0),"actual manual first art removal before combat");
                wardrobe=Wardrobe.Starter(route);Build();if(sample==0)SetupNetwork();
                await Frames(4);
                var foe=foes.Single(f=>f.WorldId==3);
                foreach(var other in foes.Where(f=>f!=foe)){other.Hp=0;other.A.Root.Hide();}
                Need(FieldCastActor(foe)&&foe.Hp==foe.Max&&foe.CastUntil==0&&!Friendly(foe),
                    "actual authored hostile ordinary sentry");
                var origin=foe.A.Pos;
                var axis=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(origin,origin+a*7.5f)&&
                    ClearTownPath(origin,origin+a*7.5f+a.Cross(Vector3.Up)*2.1f));
                Need(axis!=Vector3.Zero,"actual unobstructed field");
                body.Position=origin+axis*7.5f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                time=10+35*sample;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                evadeUntil=perfectUntil=clashReady=0;Array.Clear(cooldown);ResetFlow();yaw=Facing(-axis);
                await Frames(2);body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                Need(body.IsOnFloor()&&Engaged(foe)&&ClearTownPath(foe.A.Pos,body.Position),"native ground and engagement");
                Deliver(Key.Tab);
                Need(focus==foe&&reticle is {Visible:true},"actual Tab lock selects caster");
                for(int i=0;i<30&&foe.CastUntil==0;i++)
                {
                    await Frames(1);time+=dt;
                    body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                    TickFoe(foe,dt);
                }
                Need(foe.CastUntil>time&&Mathf.Abs(foe.CastUntil-time-1.55f)<.002f&&
                    Mathf.Abs(foe.NextCast-time-9)<.002f&&((foe.HadoWarning!=null)==hado),
                    "actual original committed field cast");
                float deadline=foe.CastUntil,nextCast=foe.NextCast,started=time;
                var warning=foe.HadoWarning;
                float hp=life;int targetHp=foe.Hp;
                string firstKey=rebound?"0":"1";
                Key firstInput=rebound?Key.Key0:Key.Key1;

                // Probe live HUD after current resource/cooldown boundaries,
                // never fake a warning, spend or contest. Candidate hint
                // must be a pure observation of the actual original state.
                string Hint(string label)
                {
                    float sp=energy,cd1=cooldown[0],cd4=cooldown[3],rec=recovery,step=dodge,ready=clashReady;
                    bool holding=guard;int buffered=flow.BufferedSlot;
                    var oldFocus=focus;
                    OfferClash();
                    Need(time==started&&energy==sp&&cooldown[0]==cd1&&cooldown[3]==cd4&&recovery==rec&&
                        dodge==step&&guard==holding&&clashReady==ready&&flow.BufferedSlot==buffered&&
                        foe.Hp==targetHp&&life==hp&&foe.CastUntil==deadline&&foe.NextCast==nextCast&&
                        foe.HadoWarning==warning&&clash==null&&focus==oldFocus,
                        label+" read-only offer");
                    Need(hud.CombatHint.Contains(IncomingName(foe))&&hud.CombatHint.Contains(hado?"Sidestep":"Shift to dodge"),
                        label+" actual warning name and defense fallback");
                    GD.Print($"FIELD CAST HINT {stage} {label} {(baseline?"old":"new")} {hud.CombatHint}");
                    return hud.CombatHint;
                }
                void CheckHint(string label,bool ready1,bool ready4,bool canX)
                {
                    var expected=FindClash();
                    Need((expected.Target==foe&&expected.Beam)==canX,
                        label+" exact existing X-selection authority");
                    string hint=Hint(label);
                    if(!baseline)
                    {
                        Need(hint.Contains(firstKey+" intercept")==ready1&&hint.Contains("4 intercept")==ready4&&
                            hint.Contains("X ")==canX,label+" truthful currently admitted response: "+hint);
                        if(ready1)Need(hint.Contains(firstKey+" intercept · 10 SP"),label+" exact core cost");
                        if(ready4)Need(hint.Contains("4 intercept · 40 SP"),label+" exact Cero cost");
                        if(canX)
                        {
                            var rating=ContestAgainst(foe,1);
                            string result=rating.Close?"X Beam struggle · 15 SP":rating.FirstWins?
                                $"X Overpower {rating.BlockedPercent}% blocked · 15 SP":"X Outmatched · 15 SP";
                            Need(hint.Contains(result),label+" exact current X contest and price");
                        }
                    }
                    else
                    {
                        // Old ordinary cast branch only looked at bind 1,
                        // and Cero cooldown 4, never the X authority.
                        Need(!hint.Contains("X "),label+" old hidden X");
                        if(!cero)
                        {
                            bool saysCore=hint.Contains(firstKey+(hado?" intercept":" to intercept"));
                            Need(saysCore==!unbound,label+" old misleading bound-key offer");
                        }
                        else Need(hint.Contains("1 or 4"),label+" old Cero also displays cooling first art");
                    }
                }
                void Reject(Key button,string why)
                {
                    float sp=energy,cd1=cooldown[0],cd4=cooldown[3],ready=clashReady;
                    Deliver(button);
                    Need(time==started&&energy==sp&&cooldown[0]==cd1&&cooldown[3]==cd4&&clashReady==ready&&
                        foe.CastUntil==deadline&&foe.NextCast==nextCast&&foe.HadoWarning==warning&&
                        foe.Hp==targetHp&&life==hp&&clash==null&&focus==foe,
                        why+" actual key rejection leaves current cast and resources unchanged");
                }
                if(sample==0)
                {
                    CheckHint("ready",true,false,true);
                    energy=9;CheckHint("low SP",false,false,false);
                    Reject(firstInput,"low SP core");Reject(Key.X,"low SP X");
                    energy=12;CheckHint("core-only 10–14 SP",true,false,false);
                    Reject(Key.X,"core-only X rejection");energy=100;
                    cooldown[0]=.5f;CheckHint("core cooldown",false,false,false);
                    Reject(firstInput,"cooling core");Reject(Key.X,"cooling X");cooldown[0]=0;
                    guard=true;CheckHint("holding guard",false,false,true);
                    Reject(firstInput,"guarded core");guard=false;
                    recovery=.4f;CheckHint("ordinary recovery",false,false,false);
                    Reject(firstInput,"recovering core");Reject(Key.X,"recovering X");recovery=0;
                    dodge=.18f;CheckHint("active step",false,false,false);
                    Reject(firstInput,"active-step core");Reject(Key.X,"active-step X");dodge=0;
                    clashReady=time+.5f;CheckHint("contest cooldown",false,false,false);
                    Reject(Key.X,"contest cooling X");clashReady=0;
                    CheckHint("ready restored",true,false,true);
                }
                else if(rebound)
                {
                    Need(Array.IndexOf(hud.SkillIds,1)==9,"native hotbar shows rebound key 0");
                    CheckHint("rebound ready",true,false,true);
                }
                else if(unbound)
                {
                    Need(Array.IndexOf(hud.SkillIds,1)<0,"native hotbar has no first art");
                    CheckHint("unbound, X still legal",false,false,true);
                    Reject(Key.Key1,"empty first key");
                }
                else
                {
                    Need(Form==5&&j.Unlocked(4)&&Array.IndexOf(hud.SkillIds,4)==3,"native Cero loaded");
                    // First art cooling cannot disqualify the independently
                    // ready Cero. X still uses the old first-art cooldown.
                    cooldown[0]=.5f;
                    CheckHint("only Cero ready",false,true,false);
                    Reject(Key.Key1,"cooling Bala");Reject(Key.X,"cooling X with Cero ready");
                }

                // Actually execute the displayed core or X. This is the
                // same original contest/damage controller in both binaries.
                int slot=cero?4:1;
                var ratingActual=ContestAgainst(foe,slot);
                float raw=IncomingDamage(foe),spBefore=energy;
                float expectedCost=unbound?ClashProgress.BeamCost:slot*10;
                Deliver(unbound?Key.X:cero?Key.Key4:firstInput);
                Need(time==started&&foe.CastUntil==0&&foe.HadoWarning==null&&
                    Mathf.Abs(foe.NextCast-(time+8))<.02f&&
                    Mathf.Abs(energy-(spBefore-expectedCost))<.02f&&
                    Mathf.Abs(cooldown[slot-1]-(slot==4?16:2))<.02f&&
                    clashDamage==(int)raw&&(focus==foe||foe.Hp<=0&&focus==null),
                    "original accepted input consumes one exact contest, fee, cooldown and warning");
                if(ratingActual.Close)
                {
                    Need(clash!=null&&clash.Match.Ranged&&clashFoe==foe&&foe.Hp==targetHp&&life==hp,
                        "actual near-even beam opens timing before any hit");
                    var match=clash!.Match;
                    using var pulse=new InputEventKey{Keycode=Key.X,Pressed=true};
                    for(int i=0;i<600&&clash!=null;i++)
                    {
                        if(match.Beats.Contains(match.Tick))Need(ClashInput(pulse),"actual timed resonance");
                        TickClash();
                    }
                    Need(clash==null&&match.Result==ClashWinner.FighterA&&foe.Hp<targetHp&&life==hp,
                        "actual native timed contest win, one hit and no doubled incoming");
                }
                else if(ratingActual.FirstWins)
                    Need(clash==null&&foe.Hp<targetHp&&life==hp,"actual instant overpower hit only");
                else Need(clash==null&&foe.Hp==targetHp&&life<hp,"actual outmatched result preserved");
                Need(time==started&&clashReady>time&&foe.CastUntil==0&&
                    Mathf.Abs(cooldown[slot-1]-(slot==4?16:2))<.02f,
                    "original clash world clock, anti-spam and cooldown unchanged");
                GD.Print($"FIELD CAST RESPONSE {stage} {(baseline?"old":"new")} slot={slot} X={unbound} "+
                    $"cost={expectedCost} raw={raw} dealt={targetHp-foe.Hp} lost={hp-life:F2} "+
                    $"rating={ratingActual.FirstPower}/{ratingActual.SecondPower}");
                await Frames(3);
            }
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong start=Time.GetTicksMsec();int count=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);count++;}
            while(count<4||Time.GetTicksMsec()-start<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"isolated audio retired");
            GD.Print("FIELD CAST RESPONSE COMPLETE 4 actual casts and live key/resource boundaries");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(stage+" "+ex);GetTree().Quit(1);}
    }
}
