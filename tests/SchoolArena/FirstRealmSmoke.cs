using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace Adventure;

public partial class FirstRealmSmoke : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/first-realm-smoke");
        if(!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated first-realm-smoke profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        base._Ready();Callable.From(CheckFirstRealmSmoke).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckFirstRealmSmoke()
    {
        string stage="start";
        Key held=Key.None;
        bool guarding=false;
        static void Check(bool result,string msg){if(!result)throw new InvalidOperationException(msg);}
        async Task Wait(int frames)
        {
            for(int i=0;i<frames;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=pressed});
        static void Tap(Key key){KeyState(key,true);KeyState(key,false);}
        void Move(Key key)
        {
            if(held==key)return;
            if(held!=Key.None)KeyState(held,false);
            held=key;if(held!=Key.None)KeyState(held,true);
        }
        void MoveWorld(Vector3 delta)
        {
            var local=Flat(delta).Rotated(Vector3.Up,-yaw);
            if(local.Length()<.32f){Move(Key.None);return;}
            Move(Mathf.Abs(local.X)>Mathf.Abs(local.Z)?
                (local.X>0?Key.D:Key.A):(local.Z<0?Key.W:Key.S));
        }
        void Guard(bool active)
        {
            if(active==guarding)return;
            guarding=active;
            Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Pressed=active});
        }
        async Task Until(Func<bool> done,int frames,string label)
        {
            for(int i=0;i<frames&&!done();i++)await Wait(1);
            Check(done(),label);
        }
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.Disabled).ToArray();
        void Click(string prefix)
        {
            Check(panel!=null,"expected panel "+prefix);
            var choices=Buttons().Where(b=>b.Text.StartsWith(prefix,StringComparison.Ordinal)).ToArray();
            Check(choices.Length==1,"expected single choice "+prefix+" among "+string.Join(" | ",Buttons().Select(b=>b.Text)));
            choices[0].EmitSignal(Godot.Button.SignalName.Pressed);
        }
        void Place(Vector3 point,string reason)
        {
            Move(Key.None);Guard(false);
            if(focus!=null)ToggleFocus();
            body.Position=point;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            GD.Print($"NAVIGATION-STAGED {reason} at {point}");
        }
        async Task InReach(Vector3 point,string reason)
        {
            Place(point+Vector3.Back*1.8f,reason);
            yaw=Facing(point-body.Position);player.Root.Rotation=Vector3.Up*yaw;await Wait(3);
        }
        async Task AimAt(Foe enemy,float distance,string reason,bool lockOn=true)
        {
            Place(enemy.A.Pos+Vector3.Back*distance,reason);
            yaw=Facing(enemy.A.Pos-body.Position);player.Root.Rotation=Vector3.Up*yaw;
            await Wait(2);
            Check(ClearTownPath(body.Position,enemy.A.Pos),"staged approach unobstructed");
            if(lockOn){ToggleFocus();Check(focus==enemy,"actual lock at "+reason);}
        }
        Foe LivePatrol()=>foes.Where(f=>f.WorldId is >=1 and <=6&&f.Hp>0&&!Friendly(f)&&!f.FieldGuard)
            .OrderBy(f=>f.A.Pos.DistanceSquaredTo(body.Position)).FirstOrDefault()
            ?? throw new InvalidOperationException("no live patrol; wait for actual respawn");
        bool CanCast(int slot)=>j.Unlocked(slot)&&cooldown[slot-1]<=0&&energy>=slot*10&&dodge<=0;
        void Log(string label)=>GD.Print($"SMOKE {label}: route={j.Route} opening={j.Opening} forms={j.OriginStep} lvl={j.Level} hp={life:F1}/{MaxLife} SP={energy:F1} kills={j.Kills}/{j.Goal} cleared={j.Cleared} chapter={j.StoryChapter}");

        // One initial position per encounter. No combat transforms, resource
        // injection, direct hit damage or bypass of authored guardian phase.
        async Task Fight(Foe enemy,Func<bool> complete,int maxFrames,bool basicOnly=false)
        {
            float priorHp=enemy.Hp;int resets=0;
            int safeBeat=-1;
            Vector3 refuge=Vector3.Zero;
            for(int n=0;n<maxFrames&&!complete();n++)
            {
                if(panel!=null)throw new InvalidOperationException("unexpected combat panel at "+stage);
                if(enemy.Hp<=0)break;
                if(focus!=enemy)
                {
                    if(focus!=null)ToggleFocus();
                    ToggleFocus();
                }
                float gap=Flat(body.Position-enemy.A.Pos).Length();
                if(enemy.Hp>priorHp+4&&drain?.Active!=true&&!j.AcademySpar&&enemy.Hp==enemy.Max)
                {
                    GD.Print($"SMOKE encounter reset {stage} attempt={++resets}");
                    if(resets>2)throw new InvalidOperationException("too many encounter resets");
                }
                priorHp=enemy.Hp;
                if(!enemy.SignatureLocked)safeBeat=-1;
                // Incoming aerial exchange is an existing authored mechanic.
                // Use its actual Shift escape window (or guard), never EndExchange.
                if(j.Realm>0 && Participating && exchange is {} active && !active.PlayerAttacks)
                {
                    Move(Key.None);
                    if(LaunchProgress.CanEscape(time-active.Start)&&energy>=StepCost&&dash<=0)
                    {Guard(false);Tap(Key.Shift);}
                    else Guard(true);
                }
                else if(enemy.SignatureLocked)
                {
                    Guard(false);
                    if(j.Realm==0)
                    {
                        float wanted=enemy.SignatureBeat switch {0=>5.3f,1=>2.8f,_=>ReturningToll?5.8f:3.3f};
                        Move(gap<wanted-.35f?Key.S:gap>wanted+.35f?Key.W:Key.None);
                    }
                    else
                    {
                        // Actual authored safe corridors/circles. Choose a
                        // nearby one, then traverse with real WASD, not warp.
                        if(safeBeat!=enemy.SignatureBeat)
                        {
                            safeBeat=enemy.SignatureBeat;
                            var center=enemy.A.Pos;
                            var points=Enumerable.Range(0,j.Realm==1?4:3).Select(i=>{
                                if(j.Realm==2)
                                {
                                    var p=SignatureProgress.Refuge(safeBeat,i);
                                    return center+new Vector3(p.X,0,p.Y);
                                }
                                float a=i*Mathf.Pi*.5f+(safeBeat==0?Mathf.Pi*.25f:0);
                                return center+new Vector3(Mathf.Sin(a)*5,0,Mathf.Cos(a)*5);
                            }).Where(p=>!SignatureThreat(p,center,safeBeat)&&ClearTownPath(body.Position,p))
                              .OrderBy(p=>Flat(p-body.Position).LengthSquared()).ToArray();
                            Check(points.Length>0,"native signature has reachable authored refuge");
                            refuge=points[0];
                            GD.Print($"CAMPAIGN {j.Realm} signature {safeBeat+1} refuge={refuge}");
                        }
                        MoveWorld(refuge-body.Position);
                    }
                }
                else if(enemy.Echo!=null&&body.Position.DistanceTo(enemy.Echo.Position)<enemy.EchoRadius+.45f)
                {
                    Guard(false);
                    if(j.Realm==0)Move(Key.S);
                    else
                    {
                        var away=Flat(body.Position-enemy.Echo.Position);
                        MoveWorld(away.LengthSquared()<.05f?-Forward:away.Normalized()*2);
                    }
                }
                else if(enemy.Windup>0&&InsideAttack(enemy))
                {
                    if(enemy.Windup<.14f){Move(Key.None);Guard(true);}
                    else {Guard(false);Move(Key.A);}
                }
                else if(enemy.CastUntil>time)
                {
                    Move(Key.None);Guard(enemy.CastUntil-time<.16f);
                }
                else
                {
                    Guard(false);
                    Move(gap>2.8f&&!(Form==2&&gap<10)?Key.W:Key.None);
                    if(j.Opening==OpeningStep.Ambush&&drain is {Active:true}&&
                        CanCast(drain.BreakArt)&&gap<(drain.BreakArt==1?18:5.8f))
                        InputStrike(drain.BreakArt);
                    else if(recovery<=0&&dodge<=0)
                    {
                        if(!basicOnly&&j.ReleaseUnlocked&&!Released&&release.Charge>=100&&!j.OpeningActive)
                            Tap(Key.V);
                        else if(!basicOnly&&j.Realm>0&&j.Route==1&&j.BankaiUnlocked&&Released&&!release.Bankai)
                            Tap(Key.V);
                        else if(!basicOnly&&gap<5.5f&&CanCast(2))InputStrike(2);
                        else if(!basicOnly&&gap<18&&CanCast(1))InputStrike(1);
                        else if(gap<(Form==2?17:3.1f))InputStrike(0);
                    }
                }
                await Wait(1);
            }
            Move(Key.None);Guard(false);
            Check(complete(),$"fight timeout {stage}, target={enemy.Hp}/{enemy.Max}, hp={life:F1}, pos={body.Position}");
            await Wait(6);
        }

        async Task Proof(bool useHotbar=false)
        {
            int previous=j.OriginStep;
            for(int attempt=0;attempt<4&&j.OriginStep==previous;attempt++)
            {
                var f=j.AcademySpar?bladeShadow!:LivePatrol();
                bool air=(j.Route,previous) is (2,1) or (3,0) or (5,2);
                bool longshot=j.Route==2&&previous==0;
                bool art1=(j.Route,previous) is (1,1) or (2,0) or (4,0) or (5,0);
                bool art2=(j.Route,previous) is (2,2) or (3,2) or (4,2) or (5,1);
                bool finish=j.Route==1&&previous==2;
                if(art1)await Until(()=>CanCast(1)&&recovery<=0,220,"origin art 1 ready");
                if(art2)await Until(()=>CanCast(2)&&recovery<=0,360,"origin art 2 ready");
                await AimAt(f,longshot?12f:1.9f,$"origin {j.Route}/{previous}",!longshot);
                if(air)
                {
                    Tap(Key.Space);await Wait(5);
                    Check(InFlight,"real airborne proof");
                    InputStrike(0);await Wait(35);
                }
                else if(art1||art2)
                {
                    int art=art1?1:2;
                    if(useHotbar)
                    {
                        Check(int.TryParse(j.KeyForArt(art),out int key),"actual manually rebound proof key");
                        Tap((Key)((int)Key.Key0+key));
                    }
                    else InputStrike(art);
                    await Wait(30);
                }
                else if(finish)await Fight(f,()=>j.OriginStep>previous,500,true);
                else {InputStrike(0);await Wait(32);}
            }
            Check(j.OriginStep>previous,$"origin proof {previous} did not advance: {j.OriginHint}");
            Log("origin form earned");
        }

        async Task Campaign()
        {
            Check(j.Route is >=1 and <=5 && j.Realm==1&&j.Cleared==1&&j.StoryChapter==3&&
                j.Errands[1]==1&&j.OriginComplete&&j.ReleaseUnlocked,
                "actual prior smoke checkpoint");
            if(j.Route==1)Check(j.ShikaiUnlocked&&!j.BankaiUnlocked&&j.SpiritBond==1,
                "actual prior Soul Reaper checkpoint");
            else if(j.Route==3)Check(j.HollowEvolutionStage==2&&j.HollowKills>=7&&j.CanEvolve,
                "actual prior Large Hollow checkpoint");
            else if(j.Route==5)Check(j.ResurreccionUnlocked&&!j.SegundaEtapa&&!j.ArrancarQuestStarted&&
                j.ArrancarQuestCount==0,"actual prior Arrancar checkpoint");
            else if(j.Route==2)Check(!j.FinalFormUnlocked&&!j.VollstandigUnlocked&&!j.SurveyActive&&
                j.SurveyLetters>=1,"actual prior trained Quincy checkpoint");
            else Check(j.Attunement(Keepsake.Bracelet)==Journey.AttunementGoal&&j.PlatformAnswered,
                "actual prior Fullbringer checkpoint");
            Log("CAMPAIGN RESUMED FROM REAL REN REQUEST");

            async Task Lesson(string caption,int strikes,Func<bool> earned)
            {
                stage=caption;
                Click(caption);
                for(int i=1;i<=strikes;i++)
                {
                    string beat=$"Beat {i} of {strikes}";
                    // Real meter prompt is driven by the native trial clock.
                    // Poll UI, no accessing trial state or pre-answering it.
                    await Until(()=>panel!=null&&panel.FindChildren("*","Label",true,false).OfType<Label>()
                        .Any(l=>l.Text.Contains(beat)&&l.Text.Contains("Guard now!")),180,
                        "native gold band "+beat);
                    Tap(Key.Space);await Wait(2);
                }
                await Until(earned,12,"real completed lesson "+caption);
                Tap(Key.Escape);await Wait(5);
                Check(panel==null,"returned from real Inner World");
                Log(caption+" complete");
            }
            async Task<Foe> Field(bool hunter=false)
            {
                Foe? Pick()=>foes.Where(f=>f.WorldId is >=1 and <=6&&f.Hp>0&&
                    !Friendly(f)&&!f.FieldGuard&&!f.A.InAir&&(!hunter||(f.WorldId is 1 or 4)))
                    .OrderByDescending(f=>f.Hp==f.Max).ThenBy(f=>f.A.Pos.DistanceSquaredTo(body.Position)).FirstOrDefault();
                if(Pick()==null)
                {
                    await InReach(mentorPos,"wait at safety for real patrol respawn");
                    await Until(()=>Pick()!=null,1250,"native patrol respawn");
                }
                return Pick()!;
            }
            async Task Charge()
            {
                // Only called AFTER finishing prior fight, so safe staging
                // does not teleport the player out of an active exchange.
                if(Released)
                {
                    await InReach(mentorPos,"let release expire at safety");
                    await Until(()=>!Released,800,"release expired naturally");
                }
                for(int i=0;i<8&&release.Charge<100;i++)
                {
                    var f=await Field();
                    await AimAt(f,2.1f,"real charge encounter");
                    await Fight(f,()=>f.Hp<=0,2400,true); // basicOnly: no auto-release
                }
                Check(!Released&&release.Charge>=100,"gauge earned through actual live contacts");
            }

            async Task SafeMastery(string label="safe Hollow mastery")
            {
                await InReach(mentorPos,label);
                await Until(()=>!Released,800,"release ended naturally");
                await Wait(3);
                Check(!foes.Any(f=>f!=practice&&f.Hp>0&&Engaged(f)),"native mastery out of combat");
            }
            async Task ClaimHollow(int expected)
            {
                Check(j.Route==3&&j.CanEvolve&&j.HollowEvolutionStage==expected-1,
                    "real earned next Hollow stage "+expected);
                stage="claim Hollow "+j.NextStage;
                await SafeMastery();
                Tap(Key.M);await Wait(4);
                Click("Evolve into "+j.NextStage);await Wait(5);
                Check(j.HollowEvolutionStage==expected,"actual evolution claim "+expected);
                Click("Return to the hunt");await Wait(4);
                Log("actual evolved "+j.HollowTitle);
            }
            async Task<Foe> ReleasedHit(int slot,bool air=false)
            {
                await Charge();
                await Until(()=>recovery<=0&&pending==null&&dodge<=0,180,"natural prior recovery");
                if(slot>0)await Until(()=>CanCast(slot),400,"live art cooled");
                var f=await Field();
                await AimAt(f,1.9f,"live release proof");
                Tap(Key.V);await Wait(2);
                Check(Released,"actual release");
                if(air){Tap(Key.Space);await Wait(5);Check(InFlight,"actual airborne action");}
                int hp=f.Hp;
                InputStrike(slot);
                await Until(()=>f.Hp<hp,45,"confirmed live release contact");
                return f;
            }
            async Task CompleteWitness(Foe f)
            {
                if(f.Hp>0)await Fight(f,()=>f.Hp<=0,3600);
                await Wait(6);
            }
            async Task HollowMenos()
            {
                Check(j.HollowEvolutionStage==2&&j.HollowKills>=7&&j.CanEvolve,"actual Large checkpoint");
                await ClaimHollow(3);
                Check(j.HollowQuestHint.Contains("Rend"),"new Menos quest requires Rend");
                stage="Menos released Rend";
                var f=await ReleasedHit(2);
                await Until(()=>j.HollowQuestHint.Contains("air claws"),45,"confirmed Menos Rend mark");
                await CompleteWitness(f);
                stage="Menos released air claws";
                f=await ReleasedHit(0,true);
                await Until(()=>j.CanEvolve&&!j.HollowNeedsTechnique,45,"confirmed Menos Sky mark");
                await CompleteWitness(f);
                await ClaimHollow(4);
                Check(j.HollowEvolutionStage==4&&j.HollowQuestHint.Contains("Fang Shot"),
                    "native Adjuchas commission");
            }
            async Task HollowLastHunt()
            {
                stage="Adjuchas released Fang Shot";
                var f=await ReleasedHit(1);
                await Until(()=>!j.HollowQuestHint.Contains("Fang Shot"),45,"native Adjuchas Signal");
                await CompleteWitness(f);
                // Only a kill during an actual release qualifies this mark.
                for(int i=0;i<5&&j.HollowNeedsTechnique;i++)
                {
                    stage="Adjuchas released hunt";
                    f=await ReleasedHit(2);
                    await CompleteWitness(f);
                }
                Check(!j.HollowNeedsTechnique,"real Adjuchas last hunt");
                for(int i=0;i<5&&j.HollowKills<12;i++)
                {
                    stage="remaining lifetime hunts";
                    f=await Field();
                    await AimAt(f,2.1f,"actual lifetime hunt");
                    await Fight(f,()=>f.Hp<=0,3600,true);
                }
                Check(j.HollowKills==12,"actual twelve lifetime kills");
                Check(!j.CanEvolve&&j.Cleared<3,"Vasto still gated by final guardian");
                Log("ADJUCHAS PROOFS EARNED; VASTO AWAITS GUARDIAN");
            }

            async Task ArrancarMarks()
            {
                stage="accept Two names in bone";
                await SafeMastery("safe Vela commission");
                Tap(Key.M);await Wait(4);
                Click("J   /   "+j.ArrancarQuestTitle);await Wait(4);
                Click("Accept   ·   Let both voices speak");await Wait(4);
                Check(j.ArrancarQuestStarted&&j.ArrancarQuestCount==0&&!j.SegundaEtapa,
                    "actual accepted second Arrancar commission");
                foreach(var aspect in new[]{ArrancarAspect.Halcon,ArrancarAspect.Escorpion,ArrancarAspect.Toro})
                {
                    stage="equip "+Journey.AspectName(aspect);
                    await SafeMastery("safe Arrancar aspect selection");
                    if(j.Aspect!=aspect)
                    {
                        Tap(Key.M);await Wait(4);
                        Click(Journey.AspectName(aspect)+"   ·   Equip");await Wait(4);
                    }
                    Check(j.Aspect==aspect,"actual equipped aspect "+aspect);
                    int before=j.ArrancarQuestCount;
                    int slot=aspect switch {ArrancarAspect.Halcon=>0,ArrancarAspect.Escorpion=>1,_=>2};
                    stage="Resurrección proof "+Journey.AspectName(aspect);
                    var f=await ReleasedHit(slot,aspect==ArrancarAspect.Halcon);
                    await Until(()=>j.ArrancarQuestCount==before+1,45,
                        "native matching aspect signature "+aspect);
                    Check(!release.Segunda,"first release proof, not Segunda");
                    GD.Print($"CAMPAIGN actual {aspect} mark {j.ArrancarQuestCount}/3 memories={j.Memories}");
                    await CompleteWitness(f);
                }
                Check(j.ArrancarQuestCount==3&&
                    j.Memories==(Journey.Memory.Sky|Journey.Memory.Sting|Journey.Memory.Horn),
                    "all three actual beast signatures and memories");
                Check(j.ArrancarNeedsGuardians&&!j.ArrancarQuestReady&&j.Cleared<3,
                    "Segunda remains gated by final guardian");
                Log("THREE ARRANCAR SIGNATURES EARNED; SEGUNDA AWAITS GUARDIAN");
            }
            async Task ArrancarSegunda()
            {
                stage="claim Segunda Etapa";
                Check(j.Route==5&&j.Cleared==3&&j.ArrancarQuestReady&&!j.SegundaEtapa,
                    "actual earned Segunda claim");
                await SafeMastery("safe final Vela claim");
                Tap(Key.M);await Wait(4);
                Click("J   /   "+j.ArrancarQuestTitle);await Wait(4);
                Click("Claim Segunda Etapa");await Wait(4);
                Check(j.SegundaEtapa&&!j.ArrancarQuestStarted,"native Segunda claim");
                stage="Segunda live strike";
                // Claim legitimately fills the gauge; Charge handles an empty
                // one by means of actual ordinary strikes, never by state injection.
                await Charge();
                await Until(()=>CanCast(2)&&recovery<=0&&pending==null&&dodge<=0,400,
                    "native Segunda Crescent ready");
                var f=await Field();
                await AimAt(f,1.9f,"actual Segunda live witness");
                Tap(Key.V);await Wait(2);
                Check(Released&&!release.Segunda,"actual first V Resurrección");
                Tap(Key.V);await Wait(3);
                Check(Released&&release.Segunda,"actual second V Segunda Etapa");
                int hp=f.Hp;InputStrike(2);
                await Until(()=>f.Hp<hp,45,"confirmed live Segunda Crescent");
                Check(Released&&release.Segunda,"contact during actual Segunda");
                await CompleteWitness(f);
                Log("SEGUNDA ETAPA EARNED AND USED");
            }

            async Task OpenSurvey(bool accepting)
            {
                await SafeMastery("safe Iori commission");
                Tap(Key.J);await Wait(4);
                Click(j.SurveyForm+"   /   "+j.SurveyTitle);await Wait(4);
                if(accepting)
                {
                    Click("Accept Iori’s survey");await Wait(4);
                    Check(j.SurveyActive&&j.SurveyCount==0,"actual accepted survey");
                }
            }
            async Task<Foe> QuincyWitness(float distance)
            {
                Foe? Pick()=>foes.Where(f=>f.WorldId is >=1 and <=6&&f.Hp>0&&!Friendly(f)&&
                    !f.FieldGuard&&!f.A.InAir&&ClearTownPath(f.A.Pos+Vector3.Back*distance,f.A.Pos))
                    .OrderByDescending(f=>f.Hp==f.Max).ThenBy(f=>f.A.Pos.DistanceSquaredTo(body.Position))
                    .FirstOrDefault();
                if(Pick()==null)
                {
                    await InReach(mentorPos,"wait for an unobstructed live target");
                    await Until(()=>Pick()!=null,1250,"actual ranged witness respawn");
                }
                var f=Pick()!;
                await AimAt(f,distance,"actual Quincy survey witness",distance<8);
                return f;
            }
            async Task SurveyShot(int slot,float distance,bool advanced,bool air=false)
            {
                int before=j.SurveyCount;
                await Charge();
                await Until(()=>recovery<=0&&pending==null&&dodge<=0,180,"natural prior recovery");
                if(slot>0)await Until(()=>CanCast(slot),400,"survey art ready");
                var f=await QuincyWitness(distance);
                Tap(Key.V);await Wait(2);
                Check(Released&&!release.FinalForm&&!release.Vollstandig,"actual Reishi Storm");
                if(advanced)
                {
                    Tap(Key.V);await Wait(3);
                    Check(Released&&release.FinalForm&&!release.Vollstandig,"actual Final Form");
                }
                if(air){Tap(Key.Space);await Wait(5);Check(InFlight,"actual survey air shot");}
                int hp=f.Hp;
                InputStrike(slot);
                await Until(()=>j.SurveyCount==before+1,60,"native survey credit; target HP "+hp);
                GD.Print($"CAMPAIGN actual survey {j.SurveyTitle} {j.SurveyCount}/2, targetHP={f.Hp}/{hp}");
                await CompleteWitness(f);
            }
            async Task ChartSurvey(bool advanced)
            {
                stage="chart "+j.SurveyForm;
                Check(j.SurveyReady,"actual earned star chart");
                await OpenSurvey(false);
                Click("Chart the stars");await Wait(4);
                Check(panel is SurveySky,"native visible SurveySky");
                var sky=(SurveySky)panel!;
                // SurveySky paints the alignment and flash rather than using
                // label nodes. Observe those exact visible meter values only;
                // never Tick/Fire the model, or directly FinishSurvey.
                const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|
                    System.Reflection.BindingFlags.NonPublic;
                var chart=(StarChart)(typeof(SurveySky).GetField("chart",flags)?.GetValue(sky)
                    ?? throw new InvalidOperationException("native visible chart unavailable"));
                var flash=typeof(SurveySky).GetField("flash",flags)
                    ?? throw new InvalidOperationException("native chart feedback unavailable");
                Check(chart.Advanced==advanced&&chart.Goal==(advanced?5:3),"correct native chart");
                for(int i=0;i<chart.Goal;i++)
                {
                    await Until(()=>chart.Aligned&&((float)flash.GetValue(sky)!)<=.22f,900,
                        "native painted target aligned "+i);
                    Tap(Key.Space);
                    await Until(()=>chart.Hits==i+1,6,"actual Space chart hit "+i);
                    GD.Print($"CAMPAIGN actual chart {chart.Hits}/{chart.Goal}");
                }
                await Until(()=>advanced?j.VollstandigUnlocked:j.FinalFormUnlocked,12,
                    "native chart callback awarded release");
                Click("Return to the field");await Wait(4);
                Log(advanced?"VOLLSTÄNDIG EARNED":"FINAL FORM EARNED");
            }
            async Task QuincyFirst()
            {
                stage="accept The broken compass";
                await OpenSurvey(true);
                stage="Reishi Storm long Star Arrow";
                await SurveyShot(1,14.5f,false);
                stage="Reishi Storm Arrow Rain";
                await SurveyShot(2,2.1f,false);
                Check(j.SurveyCount==2&&j.SurveyLetters>=1&&j.Cleared>=1,"actual first survey field requirements");
                await ChartSurvey(false);
                Check(j.FinalFormUnlocked&&!j.VollstandigUnlocked,"first Quincy advance only");
                stage="accept The missing star";
                await OpenSurvey(true);
                stage="Seireitei Final Form air shot";
                await SurveyShot(0,2.1f,true,true);
                Check(j.SurveyCount==1&&!j.SurveyReady,"one realm-specific second survey mark");
            }
            async Task QuincyHueco()
            {
                Check(j.Realm==2&&j.FinalFormUnlocked&&j.SurveyCount==1,"native second realm observation ready");
                stage="Hueco Final Form long Star Arrow";
                await SurveyShot(1,16.5f,true);
                // The first campaign checkpoint already mastered Tithe and
                // recorded Horizon once. If intervening contacts don't finish
                // Horizon, earn remaining real ranged contacts here.
                for(int i=0;i<3&&j.SurveyLetters<2;i++)
                {
                    stage="remaining Horizon mastery";
                    await Until(()=>CanCast(1)&&recovery<=0&&pending==null&&dodge<=0,400,"long arrow ready");
                    var f=await QuincyWitness(16.5f);
                    int before=j.SchriftCount(Schrift.Horizon);
                    InputStrike(1);
                    await Until(()=>j.SchriftCount(Schrift.Horizon)>before,60,"actual long-range mastery");
                    await CompleteWitness(f);
                }
                Check(j.SurveyCount==2&&j.SurveyLetters>=2&&j.Cleared>=2&&j.SurveyReady,
                    "both realm-specific observations, two letters and Warden earned");
                await ChartSurvey(true);
                stage="native Vollständig witness";
                await Charge();
                await Until(()=>CanCast(1)&&recovery<=0&&pending==null&&dodge<=0,400,"wing art ready");
                var wing=await QuincyWitness(10f);
                Tap(Key.V);await Wait(2);Check(Released&&!release.FinalForm&&!release.Vollstandig,"native first V");
                Tap(Key.V);await Wait(3);Check(Released&&release.FinalForm,"native second V");
                Tap(Key.V);await Wait(3);Check(Released&&release.Vollstandig&&!release.FinalForm,"native third V");
                int hp=wing.Hp;InputStrike(1);
                await Until(()=>wing.Hp<hp,60,"actual Vollständig damaging arrow");
                Check(Released&&release.Vollstandig,"contact in actual wing state");
                await CompleteWitness(wing);
                Log("VOLLSTÄNDIG EARNED AND USED");
            }
            async Task Carry(Keepsake keepsake)
            {
                await SafeMastery("safe Fullbring keepsake");
                if(j.Treasure!=keepsake)
                {
                    Tap(Key.M);await Wait(4);
                    Click(Journey.KeepsakeName(keepsake));await Wait(4);
                }
                Check(j.Treasure==keepsake,"native carried keepsake");
            }
            async Task FullbringMastery()
            {
                stage="Winged shoelaces mastery";
                await Carry(Keepsake.Wings);
                for(int i=0;i<8&&j.Attunement(Keepsake.Wings)<Journey.AttunementGoal;i++)
                {
                    int before=j.Attunement(Keepsake.Wings);
                    await Until(()=>!InFlight&&recovery<=0&&dodge<=0&&pending==null&&
                        time>=flow.ChainUntil&&time>=flow.CounterUntil,180,"native air opener ready");
                    var f=await Field();
                    await AimAt(f,1.9f,"live Fullbring air opener");
                    Tap(Key.Space);await Wait(5);
                    Check(InFlight,"native Fullbring jump");
                    InputStrike(0);
                    Check(flow.Aerial&&flow.Step==1&&!flow.Countering,"actual fresh air opener");
                    await Until(()=>j.Attunement(Keepsake.Wings)>before,45,"native Winged shoelaces bond");
                    await CompleteWitness(f);
                    Log("Wings bond "+j.Attunement(Keepsake.Wings)+"/5");
                }
                Check(j.Attunement(Keepsake.Wings)==Journey.AttunementGoal,"five native Wings triggers");
                stage="Station watch mastery";
                await Carry(Keepsake.Watch);
                for(int i=0;i<8&&j.Attunement(Keepsake.Watch)<Journey.AttunementGoal;i++)
                {
                    int before=j.Attunement(Keepsake.Watch);
                    await Until(()=>!InFlight&&recovery<=0&&dodge<=0&&pending==null&&
                        flow.NextParry<=time,180,"native guard ready");
                    var f=await Field(true);
                    await AimAt(f,1.9f,"live Fullbring watch counter");
                    Guard(false);Move(Key.None);
                    await Until(()=>f.Windup>0&&InsideAttack(f),180,"actual hunter tell");
                    await Until(()=>f.Windup>0&&f.Windup<=.08f,120,"actual parry timing");
                    Check(InsideAttack(f)&&flow.NextParry<=time,"native threat and defense ready");
                    float hp=life;Guard(true);
                    await Until(()=>counterTarget==f&&flow.CounterUntil>time,16,"actual perfect parry");
                    Check(precision=="Perfect parry"&&life>=hp,"native no-damage defense");
                    Guard(false);await Wait(1);InputStrike(0);
                    Check(flow.Countering&&pending?.Counter==true&&flow.Step==3,"actual Watch counter");
                    await Until(()=>j.Attunement(Keepsake.Watch)>before,45,"native Station watch bond");
                    await CompleteWitness(f);
                    Log("Watch bond "+j.Attunement(Keepsake.Watch)+"/5");
                }
                Check(Enum.GetValues<Keepsake>().All(k=>j.Attunement(k)==Journey.AttunementGoal),
                    "all three actual mastered keepsakes");
                await Carry(Keepsake.Wings);
                Log("ALL THREE FULLBRING KEEPSAKES MASTERED");
            }
            async Task FullbringRelease()
            {
                stage="mastered Fullbring live release";
                Check(j.Treasure==Keepsake.Wings&&
                    Enum.GetValues<Keepsake>().All(k=>j.Attunement(k)==Journey.AttunementGoal),
                    "actual mastered loadout");
                await Charge();
                await Until(()=>!InFlight&&recovery<=0&&dodge<=0&&pending==null&&
                    time>=flow.ChainUntil&&time>=flow.CounterUntil,180,"native final air opener");
                var f=await Field();
                await AimAt(f,1.9f,"mastered Fullbring release witness");
                Tap(Key.V);await Wait(2);Check(Released,"actual Last Link");
                Tap(Key.Space);await Wait(5);Check(InFlight,"native release air attack");
                int hp=f.Hp;InputStrike(0);
                Check(flow.Aerial&&flow.Step==1&&!flow.Countering,"mastered release opener");
                await Until(()=>f.Hp<hp,45,"actual mastered release contact");
                await CompleteWitness(f);
                Log("MASTERED FULLBRING RELEASE USED");
            }

            stage="Ren temple seal";
            await InReach(memoryPos,"Ren temple seal");Tap(Key.E);await Wait(4);
            Check(j.Errands[1]==2,"actual temple seal pickup");
            await InReach(courierPos,"return to Ren");Tap(Key.E);await Wait(4);
            Click("Return the");await Wait(4);
            Check(j.Errands[1]==3,"actual Ren errand credit");

            if(j.Route==1)
            {
                stage="accept Bankai quest";
                await InReach(mentorPos,"Bellflower commission");
                Tap(Key.J);await Wait(4);Click("Begin Bankai quest");await Wait(4);
                Click("Accept");await Wait(4);
                Check(j.BankaiQuestStarted&&j.BankaiProofCount==0&&!j.BankaiUnlocked,"real accepted Bankai");
                Tap(Key.M);await Wait(4);
                await Lesson("Begin lesson",4,()=>j.SpiritBond==2); // rank2 trial
            }

            stage="Seireitei clue and hunt";
            await InReach(CluePos,"stolen clapper");Tap(Key.E);await Wait(4);
            Click("Hunt on the roads");await Wait(4);
            Check(!j.NeedsClue,"actual Seireitei clue acquired");
            if(j.Route==3)
            {
                await HollowMenos();
                await HollowLastHunt();
            }
            else if(j.Route==5)await ArrancarMarks();
            else if(j.Route==2)await QuincyFirst();
            else if(j.Route==4)await FullbringMastery();
            while(j.Kills<j.Goal)
            {
                var f=await Field();int old=j.Kills;
                await AimAt(f,2.1f,"real Fallen Guard hunt");
                await Fight(f,()=>j.Kills>old,3600);
                Log($"Seireitei hunt proof={j.BankaiProofCount}/3");
            }
            stage="Warden Shino actual fight";
            var warden=Guardian??throw new InvalidOperationException("actual Warden missing");
            Check(j.BossReady&&j.Realm==1&&j.Cleared==1,"earned Warden fight");
            await AimAt(warden,6,"Warden Shino");
            await Fight(warden,()=>j.Cleared==2,12000);
            Check(j.Cleared==2&&j.StoryReady,"genuine second realm guardian victory");
            Log("WARDEN SHINO DEFEATED");

            if(j.Route==1)
            {
                // Ordinary battles may have already earned some Shikai proofs.
                // Missing ones must be confirmed Shikai contacts, across genuine releases.
                for(int attempt=0;attempt<6&&j.BankaiProofCount<3;attempt++)
                {
                    int before=j.BankaiProofCount;
                    string missing=j.NextShikaiHit;
                    bool wind=missing.Contains("Wind Cut"), bell=missing.Contains("Bell Sweep");
                    stage="remaining Bankai proof "+missing;
                    await Charge();
                    await Until(()=>recovery<=0&&pending==null&&dodge<=0,180,"natural prior recovery");
                    if(wind)await Until(()=>CanCast(1),220,"Wind Cut naturally ready");
                    if(bell)await Until(()=>CanCast(2),360,"Bell Sweep naturally ready");
                    var f=await Field(!wind&&!bell);
                    await AimAt(f,1.9f,"real Shikai proof");
                    Tap(Key.V);await Wait(2);
                    Check(Released&&!release.Bankai,"real Shikai activation");
                    if(wind||bell)
                    {
                        InputStrike(wind?1:2);
                        await Until(()=>j.BankaiProofCount>before,45,"confirmed Shikai art proof");
                    }
                    else
                    {
                        // Native parry path already exercised by v44 Vela smoke.
                        Move(Key.None);Guard(false);
                        await Until(()=>f.Windup>0&&InsideAttack(f),180,"real Shikai hunter melee warning");
                        await Until(()=>f.Windup>0&&f.Windup<=.08f,120,"native parry timing");
                        Check(InsideAttack(f)&&flow.NextParry<=time,"active threat and parry ready");
                        float hp=life;Guard(true);
                        await Until(()=>counterTarget==f&&flow.CounterUntil>time,16,"real perfect parry");
                        Check(precision=="Perfect parry"&&life>=hp,"native defense");
                        Guard(false);await Wait(1);InputStrike(0);
                        Check(flow.Countering&&pending?.Counter==true,"actual Shikai counter");
                        await Until(()=>j.BankaiProofCount>before,45,"confirmed counter proof");
                    }
                    if(f.Hp>0)await Fight(f,()=>f.Hp<=0,3600);
                    Log($"real Shikai proof {j.BankaiProofCount}/3");
                }
                Check(j.BankaiProofCount==3&&j.BankaiTrialReady&&j.SpiritBond==2,
                    "all actual Bankai requirements met");
                await InReach(mentorPos,"safe Bankai exam");
                await Until(()=>!Released,800,"Shikai ended normally");
                Tap(Key.M);await Wait(4);
                await Lesson("Begin Bankai trial",5,()=>j.BankaiUnlocked);
                Check(j.SpiritBond==3&&j.BankaiUnlocked,"actual five-guard Bankai earned");

                stage="native Bankai strike";
                await Charge();
                await Until(()=>CanCast(1)&&recovery<=0&&pending==null,220,"Bankai art naturally ready");
                var witness=await Field();
                await AimAt(witness,2.1f,"Bankai actual live demonstration");
                Tap(Key.V);await Wait(2);Check(Released&&!release.Bankai,"native Shikai");
                Tap(Key.V);await Wait(3);Check(Released&&release.Bankai,"native second V Bankai");
                int hp0=witness.Hp;InputStrike(1);await Wait(30);
                Check(witness.Hp<hp0,"genuine confirmed Bankai damaging art");
                if(witness.Hp>0)await Fight(witness,()=>witness.Hp<=0,3600);
                Log("BANKAI EARNED AND USED");
            }

            stage="chapter four and Hueco gate";
            await InReach(mentorPos,"safe chapter four");
            JourneyOverview();await Wait(4);
            var ready4=Buttons().Single(b=>b.Text==j.StoryLabel||b.Text.StartsWith("Read chapter 4"));
            ready4.EmitSignal(Godot.Button.SignalName.Pressed);await Wait(4);
            Click("Continue");await Wait(4);
            Check(j.StoryChapter==4&&j.GuideStep().Target==StoryTarget.Gate,"real Hueco objective");
            await InReach(gatePos,"Hueco Mundo gate");Tap(Key.E);await Wait(4);
            Click("Hueco Mundo");await Wait(7);
            Check(j.Realm==2&&j.Cleared==2,"actual Hueco realm arrival");Close();

            stage="Hueco clue and Rain Under Bone";
            await InReach(CluePos,"singing bone");Tap(Key.E);await Wait(4);
            Click("Follow");await Wait(4); // existing trail pin button
            Check(!j.NeedsClue&&j.TrailAvailable,"real Hueco clue and alternate trail");
            var sites=RealmVisits.For(2);
            string[] notes=["Low","Middle","High"];
            for(int i=0;i<sites.Length;i++)
            {
                stage="Rain Under Bone "+sites[i].Name;
                await InReach(sites[i].Point,sites[i].Name);
                Check(RealmVisitPrompt().Length>0,"actual realm visit interaction");
                Tap(Key.E);await Wait(4);
                Click(sites[i].Action);await Wait(4);
                for(int n=0;n<=i;n++)
                {
                    // Authored visible melody: low, high, middle. Actual
                    // puzzle accepts each native choice, not direct credit.
                    Click(notes[DuneMelody.Note(n)]);await Wait(4);
                }
                Check(j.RealmVisitStep(2)==i+1,"real melody stop credited");
                if(i<2){Click("Follow the signal");await Wait(4);}
                else {Close();await Wait(3);}
                Log("actual Hueco trail stop");
            }
            Check(j.TrailComplete&&j.BossReady&&j.Realm==2,"real alternate route summoned Bone Choir");
            if(j.Route==2)await QuincyHueco();
            stage="Bone Choir actual fight";
            var choir=Guardian??throw new InvalidOperationException("actual Choir missing");
            await AimAt(choir,6,"Bone Choir");
            await Fight(choir,()=>j.Cleared==3,18000);
            Check(j.Cleared==3&&j.StoryReady,"genuine final guardian victory");
            Log("BONE CHOIR DEFEATED");
            if(j.Route==3)
            {
                await ClaimHollow(5);
                Check(j.HollowEvolutionComplete&&j.HollowTitle=="Vasto Lorde"&&j.MutationSlots==3,
                    "real final Hollow evolution");
                stage="Vasto Lorde live release witness";
                var finalWitness=await ReleasedHit(1);
                await CompleteWitness(finalWitness);
                Log("VASTO LORDE EARNED AND USED");
            }
            else if(j.Route==5)await ArrancarSegunda();
            else if(j.Route==4)await FullbringRelease();
            stage="finish chapter five";
            await InReach(mentorPos,"safe final chapter");
            JourneyOverview();await Wait(4);
            var ready5=Buttons().Single(b=>b.Text==j.StoryLabel||b.Text.StartsWith("Read chapter 5"));
            ready5.EmitSignal(Godot.Button.SignalName.Pressed);await Wait(4);
            Click("Finish");await Wait(4);
            Check(j.StoryChapter==Journey.StoryLength&&j.Cleared==3&&
                (j.Route switch {1=>j.BankaiUnlocked,2=>j.VollstandigUnlocked,3=>j.HollowEvolutionComplete,
                    4=>Enum.GetValues<Keepsake>().All(k=>j.Attunement(k)==Journey.AttunementGoal),
                    5=>j.SegundaEtapa,_=>false}),
                "actual complete campaign");
            if(j.Route==1)GD.Print("CAMPAIGN-02 COMPLETE route=1, Bankai used, all three guardians, Hueco melody, final chapter");
            else if(j.Route==3)GD.Print("CAMPAIGN-03 COMPLETE route=3, Menos/Adjuchas/Vasto Lorde earned, final release used, all three guardians, Hueco melody, final chapter");
            else if(j.Route==5)GD.Print("CAMPAIGN-04 COMPLETE route=5, three beast signatures, Segunda Etapa used, all three guardians, Hueco melody, final chapter");
            else if(j.Route==2)GD.Print("CAMPAIGN-05 COMPLETE route=2, two native surveys and star charts, Vollständig used, all three guardians, Hueco melody, final chapter");
            else GD.Print("CAMPAIGN-05 COMPLETE route=4, all three keepsakes mastered, Last Link used, all three guardians, Hueco melody, final chapter");
        }

        try
        {
            string[] args=OS.GetCmdlineUserArgs();
            string? flag=args.SingleOrDefault(x=>x.StartsWith("--route="));
            int route=0;
            Check(flag!=null&&int.TryParse(flag[8..],out route)&&route is >=1 and <=5,"use --route=1..5");
            bool early=args.Contains("--opening-only");
            bool firstGuidance=args.Contains("--first-release-guidance");
            bool platformPulses=args.Contains("--platform-pulses");
            if(platformPulses)Check(route==4&&!args.Contains("--resume-campaign"),"platform pulses use fresh Fullbringer power opening");
            if(firstGuidance)Check(route is 2 or 3&&!args.Contains("--resume-campaign"),"first-release guidance uses fresh Quincy/Hollow opening");
            if(args.Contains("--resume-campaign"))
            {
                Check(!early,"resume a full campaign only");
                var saved=characters.List(()=>Wardrobe.Starter(route)).Single(x=>
                    x.Journey.Route==route&&x.Journey.Realm==1&&x.Journey.Cleared==1&&
                    x.Journey.StoryChapter==3&&x.Journey.Errands[1]==1&&!x.Legacy);
                EnterJourney(saved.Path,saved.Journey,saved.Wardrobe);await Wait(8);
                await Campaign();GetTree().Quit();return;
            }
            var state=Journey.Begin(route);
            var appearance=Wardrobe.Starter(route);appearance.Name=$"Smoke{route}";
            var slot=characters.Create(state,appearance);
            Check(slot!=null,"create isolated native slot");
            EnterJourney(slot!,state,appearance);await Wait(8);
            Log("new character");

            stage="opening briefing";
            if(route!=3)
            {
                await InReach(OpeningTarget,"opening guide");Tap(Key.E);await Wait(3);
                Click(route==1?"Protect the class":"Go after the Hollow");await Wait(4);
            }
            stage="opening hunt";
            var first=foes[^1];await AimAt(first,2,"opening hunt");
            await Fight(first,()=>j.Opening==OpeningStep.Echo,1800);
            stage="echo choice";
            await InReach(OpeningTarget,"opening relic");Tap(Key.E);await Wait(4);
            Click(platformPulses?j.SceneAt(0).Second:j.SceneAt(0).First);await Wait(5);
            Check(j.Opening==OpeningStep.Ambush&&j.Awakened,"actual choice awakening");
            if(platformPulses)Check(j.SecondAnswer(0),"actual opening Power choice selected");
            stage="opening ambush";
            var ambush=foes[^1];await AimAt(ambush,2.1f,"opening ambush");
            await Fight(ambush,()=>j.Opening==OpeningStep.Crossing,2400);
            Log("ambush cleared");

            if(route==1)
            {
                stage="academy sword forms";
                while(j.AcademySpar)await Proof();
                Check(j.AcademyLesson,"earned all forms");
                await InReach(OpeningTarget,"Nao exam");Tap(Key.E);await Wait(4);
                Click("Enter the Inner World");await Wait(4);
                stage="actual timed Shikai lesson";
                Click("Begin Shikai exam");
                await Wait(88);Tap(Key.Space);await Wait(74);Tap(Key.Space);await Wait(74);Tap(Key.Space);
                await Until(()=>j.ShikaiUnlocked,12,"three actual timed guards");
                Tap(Key.Escape);await Wait(5);Tap(Key.V);await Wait(6);
                Check(!j.ShowShikai&&passage.Visible,"real graduation V");
            }
            stage="Karakura crossing";
            await InReach(OpeningTarget,"crossing");Tap(Key.E);await Wait(4);
            Click("Enter Karakura");await Wait(4);
            Check(!j.OpeningActive&&j.Realm==0&&j.StoryReady,"real crossing");
            Click("Continue");await Wait(5);
            if(panel!=null){Click("Keep "+j.ReleaseTitle);await Wait(4);}
            stage="first origin release";
            if(firstGuidance)
            {
                async Task SafeEditor()
                {
                    await InReach(mentorPos,"safe first release guidance");
                    await Until(()=>!SkillEditLocked(),480,"actual field skill edit safe");
                    UpdateHud();
                }
                T FindVisible<T>(string name) where T:Control=>panel!.FindChildren("*","",true,false).OfType<T>()
                    .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion()&&n.Name==name);
                async Task Named(string name)
                {
                    var b=FindVisible<Button>(name);
                    Check(!b.Disabled,"actual enabled "+name);
                    b.EmitSignal(Godot.Button.SignalName.Pressed);await Wait(4);
                }
                async Task Remove(int art)
                {
                    await SafeEditor();
                    Tap(Key.F1);await Wait(4);Check(panel is SkillBook,"actual F1 editor");
                    await Named("SkillChoice"+art);await Named("SkillContextAction");
                    Check(j.KeyForArt(art)=="Equip via F1","actual explicit removal "+j.Skill(art));
                    Tap(Key.F1);await Wait(4);
                }
                void Require(int art,string goal,int done,int total)
                {
                    UpdateHud();
                    Check(hud.Tracked is {} actual&&actual.BindArt==art&&actual.Target==StoryTarget.None&&
                        actual.Heading==goal&&actual.Done==done&&actual.Total==total&&trackedMapGoal==null&&hud.Bearing.Length==0&&
                        hud.Objective.Contains("F1   ·   Bind "+j.Skill(art)),
                        "actual first proof directs binding instead of misleading enemy: "+hud.QuestTitle+" / "+hud.Objective);
                }
                async Task Bind(int art,int key)
                {
                    var previous=j.EquippedSkills();int step=j.OriginStep,coins=j.Coins,xp=j.Xp;
                    Tap(Key.J);await Wait(4);
                    Check(panel?.Name=="JourneyOverview","actual J first proof ledger");
                    foreach(var (w,h) in new[]{(1280,720),(820,620)})
                    {
                        panel!.Size=new(w,h);await Wait(8);
                        var b=FindVisible<Button>("JourneyBindRequiredArt");
                        var card=FindVisible<PanelContainer>("CurrentObjective").GetGlobalRect();var r=b.GetGlobalRect();
                        Check(b.Text.StartsWith("Bind "+j.Skill(art))&&r.Position.X>=card.Position.X&&r.End.X<=card.End.X&&
                            r.Position.Y>=card.Position.Y&&r.End.Y<=card.End.Y&&
                            b.GetThemeFont("font").GetStringSize(b.Text,fontSize:b.GetThemeFontSize("font_size")).X<=b.Size.X-8,
                            "actual first proof card at "+w+"x"+h);
                        GD.Print($"FIRST RELEASE BIND CARD route={route}, art={art}, {w}x{h}");
                    }
                    await Named("JourneyBindRequiredArt");
                    Check(panel is SkillBook&&FindVisible<Label>("SelectedSkillTitle").Text==j.Skill(art)&&
                        previous.SequenceEqual(j.EquippedSkills()),"actual focused F1 art without automatic allocation");
                    Tap((Key)((int)Key.Key0+key));await Wait(4);
                    Check(j.KeyForArt(art)==key.ToString()&&j.OriginStep==step&&j.Coins==coins&&j.Xp==xp,
                        "actual explicit manual key assignment grants no proof/reward");
                    Tap(Key.F1);await Wait(4);UpdateHud();
                    Check(hud.Tracked is {BindArt:0,Target:StoryTarget.Enemy}&&trackedMapGoal!=null,
                        "actual rebound first proof restores real enemy waypoint");
                }
                async Task Priority(string choice,bool expected)
                {
                    await SafeEditor();Tap(Key.J);await Wait(4);Click(choice);await Wait(4);
                    Check(j.StoryFirst==expected&&panel==null,"actual explicit J story priority");
                    UpdateHud();
                }
                if(route==3)
                {
                    await SafeEditor();
                    Check(j.HollowEvolutionStage==0&&j.CanEvolve&&hud.Tracked?.Heading==j.HollowQuestName&&
                        j.OriginStep==0&&!j.StoryFirst,"actual opening hunts earn optional Small→Medium before release");
                    await Priority("Prioritize the story over optional form goals",true);
                    Check(hud.Tracked is {Heading:"Release trial",Done:0,Total:3,Target:StoryTarget.Enemy},
                        "actual story-first now points at mandatory air-claw release proof, not optional evolution");
                    await Priority("Show optional form goals on HUD",false);
                    Check(hud.Tracked?.Heading==j.HollowQuestName,"actual default optional evolution guidance preserved");
                    Tap(Key.M);await Wait(4);Click("Evolve into "+j.NextStage);await Wait(4);Click("Return to the hunt");await Wait(4);
                    Check(j.HollowEvolutionStage==1&&j.HollowNeedsTechnique&&j.HollowProofArt==1,"actual Medium Hollow unlocks Fang proof");
                    await Remove(1);Require(1,j.HollowQuestName,0,1);await Bind(1,9);
                    var fang=LivePatrol();
                    await Until(()=>CanCast(1)&&recovery<=0,220,"Fang ready");
                    await AimAt(fang,2.1f,"actual manually bound Medium Fang");int origin=j.OriginStep;
                    Tap(Key.Key9);await Wait(35);
                    Check(!j.HollowNeedsTechnique&&j.CanEvolve&&j.OriginStep==origin,
                        "actual manually bound Fang earns only Medium proof, not first-release air claw");
                    await Priority("Prioritize the story over optional form goals",true);
                    Check(hud.Tracked is {Heading:"Release trial",Done:0,Total:3},"actual story-first keeps mandatory trial ahead of earned optional next evolution");
                }
                else
                {
                    await Remove(1);Require(1,"Release trial",0,3);await Bind(1,9);
                    await Proof(true);
                    Check(j.OriginStep==1,"actual manually assigned long Star Arrow earned first release proof");
                }
                while(j.OriginStep<2)await Proof(true);
                await Remove(2);Require(2,"Release trial",2,3);await Bind(2,0);
                await Proof(true);
                Check(j.OriginComplete&&j.ReleaseUnlocked,"actual final manually rebound art completes original first release");
                var receipt=ExistingCharacters().Single(x=>x.Path==characterPath).Journey;
                Check(receipt.OriginComplete&&receipt.ReleaseUnlocked&&receipt.KeyForArt(2)=="0",
                    "actual earned first release and explicit hotbar persist");
                GD.Print($"FIRST RELEASE GUIDANCE PASS route={route}; actual opening, optional story priority, manual binding cards, true proof casts, saved release");
            }
            else while(!j.OriginComplete)await Proof();
            if(route==5&&!j.ResurreccionUnlocked)
            {
                await InReach(mentorPos,"safe price commission");
                ArrancarQuest();await Wait(3);Click("Accept");await Wait(4);
                stage="Vela price long Bala";
                var f=LivePatrol();await Until(()=>CanCast(1)&&recovery<=0,220,"Bala ready");
                await AimAt(f,10,"Vela long Bala",false);InputStrike(1);await Wait(35);
                Check(j.ArrancarQuestCount==1,"actual first price proof");
                stage="Vela price parry counter";
                await Until(()=>recovery<=0&&dodge<=0&&pending==null,180,"price prior action recovered");
                await Until(()=>foes.Any(x=>x.WorldId is 1 or 4 && x.Hp==x.Max && !Friendly(x) && !x.A.InAir),480,"fresh hunter available");
                f=foes.Where(x=>x.WorldId is 1 or 4 && x.Hp==x.Max && !Friendly(x) && !x.A.InAir).OrderBy(x=>x.WorldId==4?0:1).First();
                await AimAt(f,1.9f,"price fresh hunter parry");
                Move(Key.None);Guard(false);
                await Until(()=>f.Windup>0&&InsideAttack(f),180,"real hunter melee warning");
                await Until(()=>f.Windup>0&&f.Windup<=.08f,120,"actual parry timing");
                Check(InsideAttack(f)&&flow.NextParry<=time,"native threat and guard ready");
                float hp=life; Guard(true);
                await Until(()=>counterTarget==f&&flow.CounterUntil>time,16,"actual perfect parry credited");
                Check(precision=="Perfect parry"&&life>=hp,"native no-damage parry");
                Guard(false); await Wait(1); InputStrike(0);
                Check(flow.Countering&&pending?.Counter==true,"actual counter strike committed");
                await Until(()=>j.ArrancarQuestReady,45,"native counter contact earned price");
                Check(j.ArrancarQuestCount==2,"both real price proofs");
                Log("Vela real parry counter earned");
                await InReach(mentorPos,"safe price claim");
                ArrancarQuest();await Wait(4);Click("Claim Resurrección");await Wait(4);
                // First-release claim opens the real school recommendation panel.
                if(panel!=null){Click("Keep "+j.ReleaseTitle);await Wait(4);}
            }
            Check(j.ReleaseUnlocked,"first release earned with real actions");
            Log("FIRST RELEASE EARNED");
            if(platformPulses)
            {
                stage="actual Fullbring power, earn real bracelet attunement";
                Check(j.SecondAnswer(0)&&j.Treasure==Keepsake.Bracelet&&j.Route==4&&j.StoryChapter==2,"actual Power branch and default bracelet");
                while(!j.StoryMastery)
                {
                    int before=j.Attunement(Keepsake.Bracelet);
                    await Until(()=>CanCast(2)&&recovery<=0&&pending==null,380,"actual Pulse Reel ready");
                    var f=LivePatrol();
                    await AimAt(f,2.5f,"live Power bracelet proof");Tap(Key.Key2);await Wait(35);
                    Check(j.Attunement(Keepsake.Bracelet)==before+1,"actual accepted Pulse Reel increments bracelet attunement");
                }
                Check(j.PlatformLeadReady&&j.PlatformPending&&j.Platform==PlatformStage.Blank&&j.Errands[0]==0,
                    "actual original Power route qualifies without Aya shortcut");
                await InReach(mentorPos,"safe for two-note announcement");

                // Read the actual existing eight-player PCM ownership order,
                // with no mock audio system or production instrumentation.
                var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                var order=(ulong[])audio.GetType().GetField("_voiceOrder",flags)!.GetValue(audio)!;
                var streams=(System.Collections.Generic.Dictionary<BleachRpg.GodotGame.Audio.AnimeSfxKind,AudioStreamWav>)
                    audio.GetType().GetField("_streams",flags)!.GetValue(audio)!;
                var chime=streams[BleachRpg.GodotGame.Audio.AnimeSfxKind.KidoChime];
                var pool=audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
                Check(pool.Length==order.Length&&chime.Data.Length>0&&chime.Format==AudioStreamWav.FormatEnum.Format16Bits,
                    "actual existing baked PCM and pool");
                ulong cursor=order.Max();
                void ClearNotes()
                {
                    foreach(var p in pool){p.Stop();p.Stream=null;}
                    cursor=order.Max();
                }
                int Notes()
                {
                    int count=Enumerable.Range(0,order.Length).Count(i=>order[i]>cursor&&
                        pool[i].Stream==chime&&Mathf.Abs(pool[i].PitchScale-1.15f)<.001f);
                    cursor=order.Max();return count;
                }
                void Note(int expected,string label)=>Check(Notes()==expected,"actual PCM owner count "+label);
                ClearNotes();
                stage="actual once-only keepsake announcement";
                await Until(()=>heardPlatform&&autoPlatformPulse,600,"actual ambient note begins after safe mastery");
                Note(1,"announcement first onset");
                float ambient=autoPulseAt;
                await Until(()=>time-ambient>=.30f,45,"actual first pause");Note(0,"no premature announcement second");
                await Until(()=>time-ambient>=.37f,25,"actual second onset");
                Note(1,"announcement second onset");
                await Until(()=>!autoPlatformPulse,30,"announcement sequence ends");await Wait(45);
                Note(0,"announcement does not repeat");

                stage="actual physical Q note windows";
                await InReach(PlatformSite,"power panel");ClearNotes();
                Check(AtPlatform&&Prompt()=="E Inspect the rail panel","actual Power receiver arrival");
                KeyState(Key.Q,true);
                await Until(()=>nearSignal&&panelLight.Visible,12,"actual first Q flash");
                Note(1,"first Q flash audio");float began=firstPulse;
                await Until(()=>!panelLight.Visible,25,"actual first dark interval");
                Check(time-began>=.16f&&time-began<.25f,"actual first dark edge at "+(time-began));
                Note(0,"first dark silence");
                await Until(()=>panelLight.Visible,30,"actual second Q flash");
                Check(time-began>=.34f&&time-began<.43f,"actual second bright edge at "+(time-began));
                Note(1,"second Q flash audio");
                await Until(()=>!panelLight.Visible,25,"actual second dark interval");Note(0,"second dark silence");
                await Until(()=>panelLight.Visible,100,"actual repeat first Q flash");
                Check(time-began>=1.79f&&time-began<1.90f,"actual repeated pair timer");
                Note(1,"repeat first onset");
                KeyState(Key.Q,false);await Wait(45);
                Check(!nearSignal&&panelLight.Visible,"actual Q release restores idle panel");
                Note(0,"Q release cancels second note");

                // The in-world Q owner must be retired when the solo
                // menu pauses physics, even if Q remains held.
                ClearNotes();KeyState(Key.Q,true);
                await Until(()=>nearSignal&&panelLight.Visible,12,"new explicit Q");
                Note(1,"fresh Q first onset");
                Tap(Key.E);await Wait(5);Check(panel!=null&&!nearSignal,"actual receiver menu cancels field cue");
                KeyState(Key.Q,false);await Wait(45);Note(0,"no field ghost while menu open");
                var archive=File.ReadAllBytes(characterPath!);
                int xp=j.Xp,coins=j.Coins;

                stage="actual receiver replay";
                ClearNotes();Click("Replay the announcement");await Wait(3);
                Note(1,"replay first note");
                await Wait(10);Note(0,"replay first gap");
                await Wait(14);Note(1,"replay second note");
                await Wait(36);Note(0,"replay does not repeat");
                Click("Back");await Wait(4);
                ClearNotes();Click("Replay the announcement");await Wait(3);Note(1,"canceled replay first");
                Click("Back");await Wait(45);Note(0,"closed replay no ghost second");
                Check(j.Platform==PlatformStage.Blank&&archive.SequenceEqual(File.ReadAllBytes(characterPath!)),
                    "actual listening/replay never saves or grants proof");
                Click("—  ·");await Wait(4);
                Check(j.Platform==PlatformStage.Blank&&j.PlatformPending,"actual wrong long-short signal still rejected");
                Click("·  ·");await Wait(4);
                Check(j.Platform==PlatformStage.Found&&j.PlatformPending,"actual original short-short answer reveals Platform Zero");
                Click("Four pulls.");await Wait(4);Click("Send four pulls");await Wait(4);
                var receipt=ExistingCharacters().Single(x=>x.Path==characterPath).Journey;
                Check(j.Platform==PlatformStage.Joke&&!j.PlatformPending&&receipt.Platform==PlatformStage.Joke&&
                    j.Xp==xp&&j.Coins==coins&&receipt.Xp==xp&&receipt.Coins==coins,
                    "actual unchanged permanent Neri memory and no extra reward");
                GD.Print("PLATFORM PULSES PASS actual Power/bracelet live proof; auto pair, field Q light/audio pair and repeat, release/menu suppression, replay and cancellation, wrong/accepted answer and saved Neri branch");
                Close();await Wait(30);
                SetPhysicsProcess(false);
                await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
                foreach(var voice in pool){voice.Stop();voice.Stream=null;}
                ulong retiredAt=Time.GetTicksMsec();int retiredFrames=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);retiredFrames++;}
                while(retiredFrames<4||Time.GetTicksMsec()-retiredAt<250);
                audio.QueueFree();await Wait(6);
                Check(!GodotObject.IsInstanceValid(audio),"actual isolated audio pool retired");
                GetTree().Quit();return;
            }
            if(early||firstGuidance){GD.Print($"FIRST REALM OPENING-ONLY COMPLETE route={route}");GetTree().Quit();return;}

            stage="Aya request and pickup";
            await InReach(courierPos,"Aya");Tap(Key.E);await Wait(3);Click("Accept request");await Wait(4);
            await InReach(memoryPos,"paper crane");Tap(Key.E);await Wait(4);
            Check(j.Errands[0]==2,"actual pickup");
            await InReach(courierPos,"return crane");Tap(Key.E);await Wait(3);Click("Return the");await Wait(4);
            Check(j.Errands[0]==3,"actual errand credit");
            if(route==4)
            {
                stage="actual Fullbring rail puzzle";
                Close();await InReach(PlatformSite,"east rail sign");Tap(Key.E);await Wait(4);
                Click("Turn the stamp toward me");await Wait(4);Click("Two pulls. I’m safe.");await Wait(4);
                Click("Send two pulls");await Wait(4);Check(j.PlatformAnswered,"actual rail answer");Close();
            }
            // Optional dedicated native alternative tests. The default smoke
            // and all existing --campaign routes retain their old hunt path.
            bool inverseRoute7=args.Contains("--route7-inverse");
            bool route7=inverseRoute7||args.Contains("--route7");
            if(route7)
            {
                stage="actual Route 7 guardian alternative";
                Check(j.KarakuraTrailQualified&&j.NeedsClue&&j.Kills<j.Goal&&!j.BusRestored&&!j.BossReady,
                    "Actual first release, chapter and unfinished hunt qualify alternate, clue still required");
                var before=(j.Kills,j.Jobs[0],j.HollowKills,j.PatrolCount,j.StoryChapter,j.OriginStep,j.Errands[0]);
                int coins=j.Coins;
                if(inverseRoute7)
                {
                    stage="inverse Route 7 western clue first";
                    await InReach(CluePos,"cracked bell");Tap(Key.E);await Wait(4);
                    Check(!j.NeedsClue&&j.Examined[0]&&j.Coins==coins+5&&j.NextBusSite==BusSite.Crossing&&
                        !j.BossReady&&Guardian==null,"Actual bell receipt precedes the alternate; no guardian yet");
                    Click("Follow the last bus");await Wait(4);
                    Click("Mark Crossing");await Wait(4);
                    GD.Print("ROUTE7 INVERSE actual cracked bell → Follow the last bus");
                }
                else
                {
                    await InReach(mentorPos,"Route 7 local guide");Tap(Key.J);await Wait(4);
                    Click("Local story   ·   Route 7");await Wait(4);Click("Mark Crossing");await Wait(4);
                }
                Check(townPin?.Point==BusPoints[0],"Actual local guide marks current crossing stop");
                foreach(var site in new[]{BusSite.Crossing,BusSite.School,BusSite.Tea,BusSite.Clinic})
                {
                    stage="actual Route 7 "+site;
                    await InReach(BusPoints[(int)site],stage);
                    Check(NearbyBusSite()==site&&j.NextBusSite==site,"Actual reached authored Route 7 stop "+site+" at "+body.Position);
                    bool sensed=site is BusSite.School or BusSite.Clinic;
                    if(inverseRoute7&&site==BusSite.Clinic)
                    {
                        Check(busDriver is {Root.Visible:false}&&Prompt()=="Hold Q   ·   E Read the timetable",
                            "Actual clinic Isao hidden without Q");
                        Tap(Key.E);await Wait(4);
                        Check(Buttons().All(b=>!b.Text.StartsWith("Share the tea"))&&j.NextBusSite==BusSite.Clinic,
                            "Actual unsensed clinic timetable cannot offer tea or award restoration");
                        Click("Leave");await Wait(4);
                    }
                    if(sensed)
                    {
                        KeyState(Key.Q,true);await Wait(4);
                        Check(busDriver is {Root.Visible:true}&&Prompt()=="E Speak with Isao","Actual Q manifestation at "+site);
                    }
                    Tap(Key.E);await Wait(4);
                    if(sensed)KeyState(Key.Q,false);
                    Click(site switch{BusSite.Crossing=>"Take the ticket",BusSite.School=>"Ask about his usual drink",BusSite.Tea=>"Cold barley tea",_=>"Share the tea and see him off"});
                    await Wait(4);
                    bool receiptReady=inverseRoute7&&site==BusSite.Clinic;
                    Check((int)j.NextBusSite==(int)site+1&&j.BossReady==receiptReady&&(Guardian!=null)==receiptReady,
                        "Actual next Route 7 receipt; guardian only when both prerequisites are earned");
                    if(receiptReady)
                    {
                        var summoned=Guardian!;
                        Check(j.Examined[0]&&summoned is {Hp:380,Max:380,WorldId:7}&&summoned.Home==new Vector3(0,0,-24),
                            "Actual Isao's final receipt summons full-health Tollkeeper at the authored north road");
                        Check(Buttons().All(b=>!b.Text.StartsWith("Mark the cracked bell")),
                            "Actual final receipt does not send player back to the bell");
                        Click("Mark the north road");await Wait(4);
                        Check(townPin?.Point==summoned.Home&&ReferenceEquals(Guardian,summoned),
                            "Actual final receipt marks the real summoned guardian home");
                        GD.Print($"ROUTE7 INVERSE actual final receipt pin={townPin?.Point} guardian={summoned.Home} health={summoned.Hp}, hunts={j.Kills}/{j.Goal}");
                    }
                    else{Click("Continue");await Wait(4);}
                    Log("ROUTE7 "+site+" complete");
                    if(inverseRoute7&&site==BusSite.School)
                    {
                        stage="inverse Route 7 archive reload at tea";
                        var actual=ExistingCharacters().Single(x=>x.Path==characterPath);
                        Check(!actual.Legacy&&!ReferenceEquals(actual.Journey,j)&&actual.Journey.NextBusSite==BusSite.Tea&&
                            actual.Journey.Examined[0]&&actual.Journey.Coins==coins+5&&actual.Journey.KarakuraTrailQualified&&
                            !actual.Journey.BossReady&&actual.Journey.Kills==before.Item1,
                            "Actual isolated archive read preserves bell and exactly two bus clues");
                        EnterJourney(actual.Path,actual.Journey,actual.Wardrobe);await Wait(8);
                        Check(j.NextBusSite==BusSite.Tea&&!j.NeedsClue&&Guardian==null&&townPin==null,
                            "Actual world reload reconstructs correct unfinished alternate, without a stale pin");
                        await InReach(mentorPos,"resumed local Route 7 guide");Tap(Key.J);await Wait(4);
                        Click("Local story   ·   Route 7   /   2 of 4");await Wait(4);
                        Check(Buttons().All(b=>!b.Text.StartsWith("Mark Crossing")&&!b.Text.StartsWith("Mark School")),
                            "Actual resumed J local guide does not send player to completed stops");
                        Click("Mark West road vending");await Wait(4);
                        Check(townPin?.Point==BusPoints[(int)BusSite.Tea],
                            "Actual resumed J pins the next unfinished Tea stop");
                        GD.Print("ROUTE7 INVERSE actual two-clue archive reload → J 2/4 → West road vending");
                    }
                }
                Check(j.BusRestored&&j.KarakuraTrailComplete&&j.Coins==coins+8+(inverseRoute7?5:0)&&
                    before==(j.Kills,j.Jobs[0],j.HollowKills,j.PatrolCount,j.StoryChapter,j.OriginStep,j.Errands[0]),
                    "Actual Route 7 restored original 8 coins, no fake hunt, quest or mastery/progression credit");
                var receipt=ExistingCharacters().Single(x=>x.Path==characterPath).Journey;
                Check(receipt.BusRestored&&receipt.KarakuraTrailComplete&&receipt.BossReady==inverseRoute7&&
                    receipt.Examined[0]==inverseRoute7,"Actual restored bus and independent bell archived");
            }
            if(!inverseRoute7)
            {
                stage="clue and hunt";
                await InReach(CluePos,"cracked bell");Tap(Key.E);await Wait(4);Click("Continue");await Wait(4);
                Check(!j.NeedsClue,"actual clue interaction");
            }
            if(route7)Check(j.Kills<j.Goal&&j.KarakuraTrailComplete&&j.BossReady&&Guardian is {Hp:380,Max:380},
                "Actual both prerequisites call original full-health Tollkeeper without four hunts");
            while(!route7&&j.Kills<j.Goal)
            {
                var f=LivePatrol();int old=j.Kills;
                await AimAt(f,2.1f,"hunt encounter");await Fight(f,()=>j.Kills>old,2100);
                Log("hunt credit");
                if(route==3&&j.CanEvolve)
                {
                    await InReach(mentorPos,"Hollow evolution safety");
                    await Until(()=>!Released,800,"release ended normally");
                    OpenMastery();await Wait(3);Click("Evolve into");await Wait(5);Close();
                    Log("actual evolution earned");
                }
            }
            Check(j.BossReady&&Guardian!=null,"actual first guardian unlocked");
            stage="actual Tollkeeper fight";
            int guardianCoins=j.Coins,priorHunts=j.Kills;
            var boss=Guardian!;await AimAt(boss,6,"first Tollkeeper");
            await Fight(boss,()=>j.Cleared==1,7200);
            Check(j.Cleared==1&&j.StoryReady,"guardian defeated, next chapter ready");
            if(route7)
            {
                Check(j.Coins==guardianCoins+40+(j.Goal-priorHunts)*5&&j.Kills==0&&
                    !j.KarakuraTrailAvailable&&!j.KarakuraTrailComplete&&!j.BossReady&&j.BusRestored,
                    "Actual first guardian exact hunt-parity coin total, no repeat frontier call or fictitious rematch credit");
                var receipt=ExistingCharacters().Single(x=>x.Path==characterPath).Journey;
                Check(receipt.Cleared==1&&receipt.BusRestored&&!receipt.KarakuraTrailComplete&&!receipt.BossReady,
                    "Actual saved guardian aftermath and ordinary rematch gate");
                GD.Print($"ROUTE7 GUARDIAN PASS order={(inverseRoute7?"bell first / archive resumed":"bus first")} genuine full-health Tollkeeper defeated, actual prior hunts={priorHunts}, coins={guardianCoins}->{j.Coins}, bus preserved, chapter ready, rematch unchanged");
            }
            Log("TOLLKEEPER DEFEATED");

            stage="chapter and first realm gate";
            await InReach(mentorPos,"safe story reading");
            JourneyOverview();await Wait(4);
            var ready=Buttons().Single(b=>b.Text==j.StoryLabel||b.Text.StartsWith("Read chapter 3"));
            ready.EmitSignal(Godot.Button.SignalName.Pressed);await Wait(4);
            Click(j.SceneAt(2).First);await Wait(4);
            Check(j.StoryChapter==3&&j.GuideStep().Target==StoryTarget.Gate,"real chapter fork");
            await InReach(gatePos,"Seireitei gate");Tap(Key.E);await Wait(4);
            Click("Soul Society  /  Seireitei");await Wait(7);
            Check(j.Realm==1&&j.Cleared==1,"actual realm traversal");
            Close();
            stage="Ren request";
            await InReach(courierPos,"Ren");Tap(Key.E);await Wait(4);Click("Accept request");await Wait(4);
            Check(j.Errands[1]==1&&j.StoryChapter==3&&j.GuideStep().Target==StoryTarget.Relic,
                "actual next realm objective");
            Log("NEXT REALM REN REQUEST");
            if(args.Contains("--campaign"))
            {
                await Campaign();
            }
            GD.Print($"FIRST REALM SMOKE COMPLETE route={route} release={j.ReleaseTitle} hollow={j.HollowTitle} next={j.NextUnlock().Title}");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError($"FIRST REALM SMOKE FAILED stage={stage} : {ex}");GetTree().Quit(1);}
        finally{Move(Key.None);Guard(false);}
    }
}
