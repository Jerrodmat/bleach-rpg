using Godot;
using System.IO;
namespace Adventure;

public partial class IndigoFormsCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/indigo-smoke"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Indigo forms profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        base._Ready();Callable.From(()=>{_=CheckIndigoForms();}).CallDeferred();
    }
}
public partial class Expedition
{
    int indigoQaGrants;
    float indigoQaBeforeWard,indigoQaAfterWard,indigoQaBeforeSpirit,indigoQaAfterSpirit,indigoQaTime;
    Journey.ArtPerk indigoQaPerk;

    // Read the existing shared timer; never assign or invoke the tracker.
    float IndigoQaReady() => (float)(typeof(PassiveTracker).GetField("ready",
        System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)?.GetValue(passive)
        ?? throw new InvalidOperationException("existing passive timer unavailable"));

    partial void ObserveIndigoPerkForQa(Journey.ArtPerk perk,bool before)
    {
        if(j.ActiveTalent is not (Talent.StillThread or Talent.WindThread))return;
        if(before)
        {
            indigoQaBeforeWard=ward;indigoQaBeforeSpirit=energy;
            return;
        }
        indigoQaGrants++;indigoQaPerk=perk;indigoQaTime=time;
        indigoQaAfterWard=ward;indigoQaAfterSpirit=energy;
    }

    protected async Task CheckIndigoForms()
    {
        bool wind=OS.GetCmdlineUserArgs().Contains("--wind"),walking=false,holdingGuard=false;
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=pressed});
        static void Tap(Key key){KeyState(key,true);KeyState(key,false);}
        static void Mouse(MouseButton b,bool pressed)=>Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=b,Pressed=pressed});
        void Lmb(){Mouse(MouseButton.Left,true);Mouse(MouseButton.Left,false);}
        void Guard(bool yes){if(holdingGuard==yes)return;holdingGuard=yes;Mouse(MouseButton.Right,yes);}
        void Walk(bool yes){if(walking==yes)return;walking=yes;KeyState(Key.W,yes);}
        void Turn(Vector3 point){var d=Flat(point-body.Position);if(d.LengthSquared()>.01f)yaw=Facing(d);}
        async Task Wait(int n){for(int k=0;k<n;k++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int n,string why)
        {for(int k=0;k<n&&!done();k++)await Wait(1);Need(done(),why);}
        void Approach(Vector3 point,string why)
        {
            Walk(false);Guard(false);if(focus!=null)ToggleFocus();
            body.Position=point;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            GD.Print("NAVIGATION-ONLY "+why+" "+point);
        }
        async Task WalkTo(Vector3 point,float close=1.1f,int frames=700)
        {
            for(int k=0;k<frames&&Flat(point-body.Position).Length()>close;k++)
            {Turn(point);Walk(true);await Wait(1);}
            Walk(false);await Wait(7);
            Need(Flat(point-body.Position).Length()<close+.55f,"actual W to "+point+" reached "+body.Position);
        }
        void Click(string text)
        {
            Need(panel!=null,"actual menu "+text);
            var choices=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Where(b=>b.IsVisibleInTree()&&!b.Disabled&&b.Text.StartsWith(text,StringComparison.Ordinal)).ToArray();
            Need(choices.Length==1,"actual unique button "+text);
            choices[0].EmitSignal(Godot.Button.SignalName.Pressed);
        }
        async Task TalkSuzu()
        {
            var point=Center(District.Haven);
            Approach(point+Vector3.Back*5.2f,"Fourth Division Spring approach");await Wait(12);
            for(int k=0;k<300&&NearFieldSite()!=2;k++)
            {Turn(keeper.Pos);Walk(true);await Wait(1);}
            Walk(false);await Wait(8);
            Need(NearFieldSite()==2&&IndigoQuiet&&body.IsOnFloor(),"actual grounded Suzu");
            Tap(Key.E);await Wait(4);Click("Optional mastery · Indigo forms");await Wait(4);
        }
        async Task EnterDojo()
        {
            var center=Center(District.Danger);
            Approach(center+Vector3.Back*14.3f,"outside existing Iron Bell field circle");await Wait(12);
            Need(!InDanger(body.Position),"outside the actual red circle");
            await WalkTo(center+Vector3.Back*4.5f,.6f);
            Need(InDanger(body.Position)&&body.IsOnFloor(),"entered actual Iron Bell danger");
        }
        void Target(Foe f)
        {
            // Native Tab creates the actual lock-on. Fix the intended live
            // target only if two guards overlap the selector; no hit or
            // timing flags are ever assigned by the fixture.
            if(focus==f)return;
            if(focus!=null)ToggleFocus();
            Turn(f.A.Pos);ToggleFocus();
            Need(focus!=null&&reticle!=null,"actual target lock created");
            if(focus!=f)focus=f;
        }
        async Task<Foe> Defense(bool dodgeInput)
        {
            Foe? candidate=null;
            for(int k=0;k<360;k++)
            {
                candidate=foes.FirstOrDefault(x=>x.FieldGuard&&x.Hp>0&&x.Windup>0&&
                    x.Windup<=.075f&&InsideAttack(x));
                if(candidate!=null){Walk(false);break;}
                var closest=foes.Where(x=>x.FieldGuard&&x.Hp>0).OrderBy(x=>x.A.Pos.DistanceSquaredTo(body.Position)).First();
                var gap=Flat(closest.A.Pos-body.Position).Length();
                if(gap>2.35f){Turn(closest.A.Pos);Walk(true);}else Walk(false);
                await Wait(1);
            }
            Walk(false);Need(candidate!=null,"real guard's committed threatened windup");
            if(dodgeInput)Tap(Key.Shift);else Guard(true);
            await Until(()=>precision==(dodgeInput?"Perfect dodge":"Perfect parry")&&
                perfectUntil>time&&counterTarget is {FieldGuard:true,Hp:>0},20,"actual timed live defense");
            Guard(false);await Wait(2);
            var source=counterTarget!;Need(source.FieldGuard&&InDanger(body.Position),"actual same-field defender");
            Target(source);
            GD.Print($"INDIGO ACTUAL DEFENSE {precision} guard={source.WorldId} at={body.Position}");
            return source;
        }
        async Task<float> StillCounter(Foe source)
        {
            int before=source.Hp;
            Lmb();await Wait(1);
            Need(flow.Countering&&pending?.Target==source,"actual basic counter on same guard");
            await Until(()=>source.Hp<before,65,"actual accepted counter damage");
            return ward;
        }
        async Task<Foe> WindFollow(Foe source)
        {
            for(int k=0;k<130&&(time<flow.CounterUntil||dodge>0||Flat(body.Position-source.A.Pos).Length()>2.6f);k++)
            {
                Need(indigoWitness==source,"same timed dodge witness must stay live");
                if(Flat(body.Position-source.A.Pos).Length()>2.5f){Turn(source.A.Pos);Walk(true);}else Walk(false);
                await Wait(1);
            }
            Walk(false);Need(time>=flow.CounterUntil&&dodge<=0&&InDanger(body.Position)&&
                body.IsOnFloor()&&indigoWitness==source,"actual ordinary air attack ready after counter window");
            int before=source.Hp;Tap(Key.Space);await Wait(3);Need(InFlight,"actual normal jump");
            Lmb();await Wait(1);
            Need(flow.Aerial&&!flow.Countering&&pending?.Target==source,"actual aerial opener same guard");
            await Until(()=>source.Hp<before,65,"actual accepted airborne contact");
            return source;
        }
        async Task LeaveDojo()
        {
            Walk(false);Guard(false);if(focus!=null)ToggleFocus();
            var center=Center(District.Danger);
            for(int k=0;k<450&&(InDanger(body.Position)||MovementCombat||!CanReadHere);k++)
            {
                var outwards=Flat(body.Position-center).Normalized();
                if(outwards==Vector3.Zero)outwards=Vector3.Back;
                Turn(body.Position+outwards);Walk(true);
                if(k%75==0)Tap(Key.Shift);
                await Wait(1);
            }
            Walk(false);await Wait(12);
            Need(!InDanger(body.Position)&&CanReadHere&&!MovementCombat,"actual disengagement before long return");
        }
        try
        {
            var saved=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Journey.Route==1&&
                x.Journey.Cleared==3&&x.Journey.StoryChapter==Journey.StoryLength&&!x.Legacy);
            EnterJourney(saved.Path,saved.Journey,saved.Wardrobe);await Wait(12);
            Need(j.IndigoAvailable&&j.IndigoStudy==IndigoLesson.None&&
                !j.HasTalent(Talent.StillThread)&&!j.HasTalent(Talent.WindThread),"actual legacy completed campaign before talent");
            if(j.Realm!=1)
            {
                Approach(gatePos+Vector3.Back*5,"existing realm gate");await Wait(10);await WalkTo(gatePos);
                Tap(Key.E);await Wait(4);Click("Soul Society");await Wait(10);Need(j.Realm==1,"actual realm crossing");Close();
            }
            var talent=wind?Talent.WindThread:Talent.StillThread;
            var lesson=wind?IndigoLesson.Wind:IndigoLesson.Still;
            var primary=(j.Cleared,j.StoryChapter);int beforeKills=j.Kills;
            stage="accept actual Suzu lesson";
            await TalkSuzu();Click("Accept drill · "+(wind?"Wind Thread":"Still Thread"));await Wait(6);
            Need(j.IndigoStudy==lesson&&townPin?.Point==Center(District.Danger)&&!j.HasTalent(talent),
                "actual lesson accepted, no early talent");
            stage="actual Iron Bell defense and follow-up";
            await EnterDojo();
            var witness=await Defense(wind);
            Need(indigoWitness==witness&&indigoMode==lesson&&!j.IndigoProven,"actual defense alone earns no talent");
            float baselineWard=0;
            if(wind)await WindFollow(witness);
            else
            {
                // Same character and real enemy counter before this talent is learned.
                Need(j.ActiveTalent!=Talent.StillThread&&ward<=0,"no prior Indigo or ward on matched counter");
                baselineWard=await StillCounter(witness);
                var innate=j.BellflowerEffect(true,true);
                Need(Mathf.Abs(baselineWard-innate.WardSeconds)<.06f&&indigoQaGrants==0,
                    $"actual matched innate-only counter ward={baselineWard:F3}, innate={innate.WardSeconds:F3}");
            }
            Need(j.IndigoProven&&!j.HasTalent(talent)&&primary==(j.Cleared,j.StoryChapter)&&
                (witness.Hp<=0||j.Kills==beforeKills),
                "actual same-guard positive-damage follow-up earns proof only");
            await LeaveDojo();
            stage="claim and equip actual Suzu reward";
            int coins=j.Coins;
            await TalkSuzu();Click("Learn "+(wind?"Wind Thread":"Still Thread"));await Wait(5);
            Need(j.HasTalent(talent)&&j.IndigoStudy==IndigoLesson.None&&j.Coins==coins,"actual one-time talent, no currency grant");
            Click("Equip "+(wind?"Wind Thread":"Still Thread"));await Wait(5);
            Need(j.ActiveTalent==talent,"actual equip in existing single passive slot");
            Click("Return to field");await Wait(5);
            Need(j.StoreBattleSet(2),"existing legal battle set stores learned talent");
            SaveJourney();
            var reload=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==saved.Path);
            Need(reload.Journey.HasTalent(talent)&&reload.Journey.ActiveTalent==talent&&
                reload.Journey.SavedBattleSet(2)?.Talent==talent&&reload.Journey.BattleSetAvailable(2),
                "actual private save and existing battle-set round trip");

            stage="actual learned passive effect";
            // Natural cooldown expiration. Still Thread uses the existing
            // ward grant; Wind Thread real air combo uses the same SP cap.
            Approach(Center(District.Danger)+Vector3.Back*14.3f,"outside Iron Bell before passive test");
            await Wait(365);
            Need(ward<=0&&!Released&&IndigoQaReady()<=time&&indigoQaGrants==0,
                "no preexisting ward, release, or pending shared passive cooldown");
            await WalkTo(Center(District.Danger)+Vector3.Back*4.5f,.6f);
            if(!wind)
            {
                var source=await Defense(false);
                float priorReady=IndigoQaReady();
                float granted=await StillCounter(source);
                var innate=j.BellflowerEffect(true,true);
                float expected=Mathf.Max(1.5f,innate.WardSeconds);
                Need(indigoQaGrants==1&&j.ActiveTalent==Talent.StillThread&&
                    indigoQaPerk==new Journey.ArtPerk(Ward:1.5f)&&indigoQaBeforeWard<=0&&
                    Mathf.Abs(indigoQaAfterWard-1.5f)<.001f,
                    $"actual Still GrantPerk at contact before innate ward: {indigoQaBeforeWard:F3} -> {indigoQaAfterWard:F3}");
                Need(priorReady<=indigoQaTime&&Mathf.Abs(IndigoQaReady()-(indigoQaTime+PassiveTracker.Delay))<.002f&&
                    IndigoQaReady()>time&&Mathf.Abs(granted-expected)<.06f,
                    $"actual shared cooldown and final max ward {granted:F3}, expected {expected:F3}, baseline {baselineWard:F3}");
                GD.Print($"INDIGO STILL actual perk={indigoQaAfterWard:F3}s final={granted:F3}s old={baselineWard:F3}s shared={IndigoQaReady()-indigoQaTime:F3}s");
            }
            else
            {
                var source=foes.Where(x=>x.FieldGuard&&x.Hp==x.Max&&x.Hp>0)
                    .OrderBy(x=>x.A.Pos.DistanceSquaredTo(body.Position)).First();
                Target(source);
                // Spend actual core ward's 30SP, not an injected energy value.
                Tap(Key.Key3);await Wait(3);Need(energy<86,"actual core ward spends SP before air combo");
                for(int k=0;k<150&&(recovery>0||Flat(body.Position-source.A.Pos).Length()>2.4f);k++)
                {
                    if(Flat(body.Position-source.A.Pos).Length()>2.4f){Turn(source.A.Pos);Walk(true);}else Walk(false);
                    await Wait(1);
                }
                Walk(false);Need(body.IsOnFloor()&&recovery<=0&&source.Hp==source.Max,"actual fresh guard for real air string");
                Tap(Key.Space);await Wait(3);Need(InFlight,"actual effect test launch");
                float gain=0,expectedGain=0;
                float priorReady=IndigoQaReady();
                for(int step=1;step<=3;step++)
                {
                    int before=source.Hp;Lmb();await Wait(1);
                    Need(flow.Aerial&&!flow.Countering&&flow.Step==step&&pending?.Target==source,
                        "actual aerial combo step "+step);
                    for(int k=0;k<70&&source.Hp==before;k++)
                    {
                        float oldEnergy=energy,oldTime=time;
                        Need(!Flying&&!guard&&!Released,"ordinary air contact with standard spirit regeneration");
                        float regenRate=11*FieldAtPlayer().Regen;
                        await Wait(1);
                        if(source.Hp<before)
                        {
                            gain=energy-oldEnergy;
                            float innate=j.BellflowerEffect(step==3,false).Spirit;
                            float afterRegen=Mathf.Min(100,oldEnergy+(time-oldTime)*regenRate);
                            float afterPassive=Mathf.Min(100,afterRegen+(step==3?6:0));
                            expectedGain=Mathf.Min(100,afterPassive+innate)-oldEnergy;
                            Need(Mathf.Abs(gain-expectedGain)<.08f&&energy<=100,
                                $"actual native air step {step} SP delta={gain:F3}, expected={expectedGain:F3}");
                        }
                    }
                    Need(source.Hp<before,"actual air combo contact "+step);
                    if(step<3)
                    {
                        Need(indigoQaGrants==0&&IndigoQaReady()==priorReady,"no passive or CD on openers");
                        await Until(()=>recovery<=0,60,"natural air link recovery");
                    }
                }
                Need(indigoQaGrants==1&&j.ActiveTalent==Talent.WindThread&&
                    indigoQaPerk==new Journey.ArtPerk(Spirit:6)&&indigoQaBeforeSpirit<=94&&
                    Mathf.Abs(indigoQaAfterSpirit-Mathf.Min(100,indigoQaBeforeSpirit+6))<.001f&&
                    Mathf.Abs(indigoQaAfterSpirit-indigoQaBeforeSpirit-6)<.001f,
                    $"actual Wind GrantPerk before innate finisher {indigoQaBeforeSpirit:F3} -> {indigoQaAfterSpirit:F3}");
                Need(priorReady<=indigoQaTime&&Mathf.Abs(IndigoQaReady()-(indigoQaTime+PassiveTracker.Delay))<.002f&&
                    IndigoQaReady()>time&&energy<=100,"actual air finisher consumes shared 5s passive cooldown");
                GD.Print($"INDIGO WIND actual perk={indigoQaAfterSpirit-indigoQaBeforeSpirit:F3} SP final delta={gain:F3} expected={expectedGain:F3} capped={energy:F3} shared={IndigoQaReady()-indigoQaTime:F3}s");
            }
            GD.Print($"WORLD-09 INDIGO COMPLETE {(wind?"WIND":"STILL")} actual proof, learned equip, save/set and passive effect");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError("INDIGO FAILED "+stage+": "+e);GetTree().Quit(1);}
        finally{Walk(false);Guard(false);KeyState(Key.Shift,false);}
    }
}
