using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class HollowMutationLoadoutCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/hollow-mutation-loadout-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated hollow-mutation-loadout-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckHollowMutationLoadout();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckHollowMutationLoadout()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        T Find<T>(string name) where T:Control=>panel!.FindChildren(name,"",true,false).OfType<T>()
            .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion());
        async Task Click(Func<Button,bool> pred)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion()&&!n.Disabled&&pred(n));
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        void Totals(int basic,int arts,int hp,int sp)
        {
            Need(Find<Label>("HollowMutationDamage").Text==$"Basic damage +{basic}%   ·   Damaging core arts +{arts}%"&&
                Find<Label>("HollowMutationRecovery").Text==$"Basic finisher +{hp} HP   ·   Air strike / counter +{sp} SP"&&
                j.MutatedDamage(100,0)==100+basic&&j.MutatedDamage(100,1)==100+arts&&
                j.MutationRecovery(0,3,false,false).Health==hp&&j.MutationRecovery(0,1,true,false).Spirit==sp,
                "Actual current Hollow-specific damage and recovery component");
        }
        async Task Layout(int width,int height,int columns)
        {
            panel!.Size=new(width,height);await Frames(8);
            var grid=Find<GridContainer>("HollowMutationGrid");var scroll=Find<ScrollContainer>("LedgerScroll");
            Need(grid.Columns==columns&&scroll.HorizontalScrollMode==ScrollContainer.ScrollMode.Disabled,"Actual response grid");
            var bounds=scroll.GetGlobalRect();Rect2? prior=null;int n=0;
            foreach(var mutation in Enum.GetValues<HollowMutation>())
            {
                var c=Find<PanelContainer>("HollowMutation"+mutation).GetGlobalRect();
                Need(c.Position.X>=bounds.Position.X-.5f&&c.End.X<=bounds.End.X+.5f,"Native mutation card fits width");
                if(prior is {} before)Need(columns==1||n%columns==0?c.Position.Y>=before.End.Y:c.Position.X>=before.End.X,"Native card no overlap");
                n++;prior=c;
                var effect=Find<Label>("HollowMutationEffect"+mutation);var btn=Find<Button>("HollowMutationAction"+mutation);
                Need(effect.GetThemeFontSize("font_size")>=16&&effect.GetGlobalRect().End.Y<=btn.GetGlobalRect().Position.Y&&
                    btn.GetThemeFont("font").GetStringSize(btn.Text,fontSize:btn.GetThemeFontSize("font_size")).X<=btn.Size.X-8,
                    "Actual effect readable before Equip/Remove");
            }
            GD.Print($"HOLLOW MUTATION GRID {width}x{height} columns {columns}");
        }
        void Safe()
        {
            ResetFlow();ResetReiatsu();time+=5;guard=false;recovery=dodge=dash=0;
            body.Position=mentorPos+Vector3.Back;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            world.Stream(body.Position,Vector3.Zero);UpdateHud();
            Need(!HollowMasteryBusy(),"Actual safety gate");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://hollow-mutation-loadout-source.json");
            // Legal Large Hollow returning with actual required lifetime
            // hunts earned, missing this form's final claw proof.
            File.WriteAllText(file,"""{"Route":3,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":2,"Realm":0,"Consumed":3,"Evolved":2,"EvolutionSchema":1}""");
            var next=Journey.Load(file);Need(next.HollowEvolutionStage==2&&next.HollowKills==3&&next.HollowNeedsTechnique&&
                !next.CanEvolve&&next.MutationSlots==0&&next.ReleaseUnlocked,"Legal post-release Large checkpoint");
            var look=Wardrobe.Starter(3);look.Name="Hollow mutation QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated character slot");
            EnterJourney(slot,next,look);await Frames();Safe();
            await Press(Key.M);Need(!panel!.FindChildren("*","Button",true,false).OfType<Button>().Any(b=>b.Text.StartsWith("Mutations")||
                b.Text.StartsWith("Evolve into")),"No unearned slot or evolution action");
            await Press(Key.Escape);

            var target=foes[2];foreach(var other in foes.Where(f=>f!=target)){other.Hp=0;other.A.Root.Hide();}
            var origin=new Vector3(0,0,-8);var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}
                .FirstOrDefault(v=>ClearTownPath(origin,origin+v*2.1f));
            Need(axis!=Vector3.Zero,"Actual clear claw contact line");
            async Task Ground()
            {
                ResetFlow();time+=2;guard=false;ward=dodge=dash=recovery=0;
                world.Stream(origin,Vector3.Zero);body.Position=origin+Vector3.Up*.22f;body.ResetPhysicsInterpolation();
                for(int i=0;i<12;i++){await Frames(1);body.Velocity=Vector3.Down*4;body.MoveAndSlide();}
                body.Velocity=Vector3.Zero;Need(body.IsOnFloor()&&!InFlight,"Actual grounded native melee");
                target.Recover();ClearWarning(target);target.Hp=target.Max=100000;
                target.A.Pos=body.Position+axis*2.1f;target.Delay=100;focus=target;energy=100;yaw=Facing(axis);
            }
            int Claw(int step)
            {
                // Real mouse-input handler; advance the paused fixture only
                // through the authored contact and recovery times.
                _UnhandledInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true});
                Need(pending!=null&&flow.Step==step&&!flow.Aerial,"Actual real combo admits grounded step "+step);
                int raw=j.Stats.Damage(pending!.Power,Discipline.Zanjutsu);
                int expected=j.MutatedDamage(raw,0);int hp=target.Hp;
                time=pending.At+.001f;Contact();
                Need(target.Hp<hp&&hp-target.Hp==expected,"Actual accepted claw damage uses the Hollow multiplier");
                time=flow.Started+flow.Beat.Recovery+.005f;recovery=0;
                return expected;
            }
            await Ground();Claw(1);Claw(2);
            Need(!j.CanEvolve&&j.HollowNeedsTechnique,"Earlier actual combo steps do not satisfy final claw proof");
            Claw(3);Need(j.CanEvolve&&!j.HollowNeedsTechnique,"Real ground finisher earns current evolution proof");
            Safe();int xp=j.Xp,coins=j.Coins;
            await Press(Key.M);await Click(b=>b.Text=="Evolve into Menos Grande");
            Need(j.HollowEvolutionStage==3&&j.MutationSlots==1&&j.EquippedMutations==0&&
                j.Xp==xp&&j.Coins==coins&&Find<Button>("HollowMutationReward")!=null,
                "Actual earned mutation slot and explicit optional result action");
            await Click(b=>b.Name=="HollowMutationReward");
            Need(panel?.Name=="HollowMutationLoadout","Actual evolution reward shortcut");
            Totals(4,4,0,0);
            await Layout(1280,720,2);await Layout(820,620,1);
            Need(j.EquippedMutations==0&&j.Xp==xp&&j.Coins==coins,"Viewing mutation loadout grants no mutation or reward");
            await Click(b=>b.Name=="HollowMutationActionTalons");
            Need(j.HasMutation(HollowMutation.Talons)&&j.EquippedMutations==1,"Actual explicit earned slot equipped");
            Totals(14,4,0,0);
            Need(Find<Button>("HollowMutationActionGlands").Disabled&&Find<Button>("HollowMutationActionGlands").Text=="Slots full",
                "Real slot cap visible");
            Find<Button>("HollowMutationActionGlands").EmitSignal(Godot.Button.SignalName.Pressed);
            Need(j.EquippedMutations==1&&!j.HasMutation(HollowMutation.Glands),"Actual slot cap still authoritative on signal");
            var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.HasMutation(HollowMutation.Talons)&&saved.HollowEvolutionStage==3,"Actual evolved and equipped save");
            await Press(Key.Escape);
            await Ground();Claw(1);
            // Real previous build remains until explicit remove, then spend
            // the same slot on a different actual route perk.
            Safe();xp=j.Xp;coins=j.Coins;await Press(Key.M);
            await Click(b=>b.Text.StartsWith("Mutations"));
            Need(j.HasMutation(HollowMutation.Talons)&&Find<Button>("HollowMutationActionTalons").Text.StartsWith("Remove"),"Actual M route and current equip");
            await Click(b=>b.Name=="HollowMutationActionTalons");Totals(4,4,0,0);
            await Click(b=>b.Name=="HollowMutationActionMarrow");Totals(4,4,9,0);
            Need(j.HasMutation(HollowMutation.Marrow)&&!j.HasMutation(HollowMutation.Talons)&&j.EquippedMutations==1&&
                j.Xp==xp&&j.Coins==coins,"Explicit real replacement not free extra slot or added reward");
            await Press(Key.Escape);
            await Ground();life=MaxLife-30;float priorLife=life;
            Claw(1);Claw(2);Need(Mathf.IsEqualApprox(life,priorLife),"Living marrow does not heal earlier attacks");
            Claw(3);Need(Mathf.IsEqualApprox(life,priorLife+9),"Actual accepted third claw heals precisely earned mutation effect");
            saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.HasMutation(HollowMutation.Marrow)&&!saved.HasMutation(HollowMutation.Talons)&&saved.MutationSlots==1&&
                saved.HollowEvolutionStage==3,"Actual replacement persists and next form not granted");
            // Allow the real hit FX/tweens and Dummy audio playback to retire.
            // This is only disposable QA teardown, after all gameplay/save checks.
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"actual isolated audio owner retired");
            GD.Print("HOLLOW MUTATION LOADOUT PASS real Large claw proof, Menos evolution/reward, true cap, actual claw bonus and marrow heal, two layouts + archive");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
