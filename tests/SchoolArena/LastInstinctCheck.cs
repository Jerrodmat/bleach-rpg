using Godot;
using System.IO;

namespace Adventure;

public partial class LastInstinctCheck:Expedition
{
    public override void _Ready()
    {
        string root=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/last-instinct-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(root+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {
            SetPhysicsProcess(false);GD.PrintErr("Use an isolated last-instinct-test profile.");GetTree().Quit(1);return;
        }
        base._Ready();SetPhysicsProcess(false);Callable.From(()=>{_=CheckLastInstinct();}).CallDeferred();
    }
}

public partial class Expedition
{
    // Build only through Adjuchas using the same ordered Journey actions.
    static Journey InstinctHunter()
    {
        var q=Journey.Begin(3);
        q.ConsumeHollow(false);q.FinishOpeningFight();q.ReadStory(0,true);
        q.ConsumeHollow(false);q.FinishOpeningFight();q.CrossOpening();q.ReadStory(1);
        q.EvolveHollow();q.RecordHollowHit(1,false,false,false,false);q.EvolveHollow();
        q.OriginHit(0,1,true,false,2);q.OriginHit(0,1,false,false,2);q.OriginHit(2,0,false,false,2);
        q.Investigate();
        for(int i=0;i<q.Goal;i++){q.ConsumeHollow(false);q.Defeat();}
        q.RecordHollowHit(0,false,true,false,false);q.EvolveHollow();
        q.ToggleMutation(HollowMutation.Talons);
        q.RecordHollowHit(2,false,false,false,true);q.RecordHollowHit(0,true,false,false,true);
        q.ConsumeHollow(true);q.Defeat(true);q.EvolveHollow();
        q.ToggleMutation(HollowMutation.Marrow);
        for(int realm=1;realm<=2;realm++)
        {
            q.Travel(realm);q.Investigate();
            for(int i=0;i<q.Goal;i++){q.ConsumeHollow(false);q.Defeat();}
            q.ConsumeHollow(false);q.Defeat(true);
        }
        q.Travel(0);
        return q;
    }

    protected async Task CheckLastInstinct()
    {
        string step="start",path="";
        var args=OS.GetCmdlineUserArgs();
        bool air=args.Contains("--air"),cancel=args.Contains("--cancel");
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static void Edge(Key k,bool down)=>Input.ParseInputEvent(new InputEventKey{Keycode=k,PhysicalKeycode=k,Pressed=down});
        async Task Wait(int n=5){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tap(Key key){Edge(key,true);await Wait(1);Edge(key,false);await Wait();}
        Button[] Actions()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()).ToArray();
        bool Has(string name)=>Actions().Any(b=>b.Text.StartsWith(name,StringComparison.Ordinal));
        async Task Select(string name)
        {
            Need(panel!=null&&Has(name),"No action "+name);
            var b=Actions().Single(b=>b.Text.StartsWith(name,StringComparison.Ordinal));
            Need(!b.Disabled,"Disabled "+name);b.EmitSignal(Godot.Button.SignalName.Pressed);await Wait();
        }
        Journey Saved()=>ExistingCharacters().Single(s=>s.Path==path).Journey;
        static (int,int,int,int,int,int,int) Money(Journey q)=>
            (q.Coins,q.Xp,q.Level,q.Reputation(Banner.Home),q.Reputation(Banner.Lantern),q.Cleared,q.StoryChapter);
        var site=new Vector3(0,0,-8);
        async Task Ground()
        {
            ResetFlow();ResetReiatsu();time+=5;guard=false;recovery=ward=dodge=dash=0;
            foreach(var f in foes){f.Hp=0;f.A.Root.Hide();}
            world.Stream(site,Vector3.Zero);body.Position=site+Vector3.Up*.22f;body.ResetPhysicsInterpolation();
            for(int k=0;k<12;k++){await Wait(1);body.Velocity=Vector3.Down*4;body.MoveAndSlide();}
            body.Velocity=Vector3.Zero;
            Need(body.IsOnFloor()&&!InFlight&&!MovementCombat,"physical ground");
        }
        async Task Reload()
        {
            var data=ExistingCharacters().Single(x=>x.Path==path);
            EnterJourney(path,data.Journey,data.Wardrobe);await Wait(8);await Ground();
            Need(panel==null&&instinctPair==null,"no session on load");
        }
        Foe Place()
        {
            var axis=new[]{Vector3.Forward,Vector3.Right,Vector3.Left,Vector3.Back}
                .First(v=>ClearTownPath(site,site+v*2.1f));
            var t=foes[2];t.Recover();ClearWarning(t);t.A.Root.Show();
            t.Hp=t.Max=100000;t.Delay=100;t.A.Pos=body.Position+axis*2.1f;
            focus=t;energy=100;yaw=Facing(axis);return t;
        }
        // As in stock HollowMutationLoadoutCheck, pause normal enemy movement,
        // dispatch the actual mouse handler, then step the authored contact.
        void Claw(Foe t,int index,bool aerial=false)
        {
            int hp=t.Hp;
            _UnhandledInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true});
            Need(pending?.Target==t&&flow.Step==index&&flow.Aerial==aerial,"input at "+index);
            time=pending!.At+.001f;Contact();Need(t.Hp<hp,"landed claw");
            time=flow.Started+flow.Beat.Recovery+.005f;recovery=0;
        }
        async Task Mutations(){await Tap(Key.M);await Select("Mutations");}
        async Task Begin()
        {
            await Mutations();await Select("Field test");await Select("Compare Talons");
            Need(instinctPair==null&&Has("Begin field test"),"preview only");
            await Select("Begin field test");
            Need(panel==null&&instinctPair?.Step==0,"started");
        }
        try
        {
            var look=Wardrobe.Starter(3);look.Name="Instinct";
            path=characters.Create(InstinctHunter(),look)??throw new InvalidOperationException("slot");
            await Reload();
            Need(j.HollowEvolutionStage==4&&j.Cleared==3&&j.HollowKills==12&&j.HuntedInRelease&&
                !j.CanEvolve&&j.EquippedMutations==2,"older released hunt does not count");
            await Mutations();Need(!Has("Field test"),"no Adjuchas test");await Select("Return to the hunt");

            step="earn both final marks";
            var victim=Place();
            for(int n=0;n<6;n++)Claw(victim,1+n%3);
            Need(release.Charge==100&&!j.CanEvolve,"two live combos");
            await Tap(Key.V);Need(Released,"V");
            victim.Hp=1;
            await Tap(Key.Key1);
            Need(victim.Hp<=0&&j.CanEvolve&&j.HollowEvolutionStage==4&&Saved().CanEvolve,"lethal released Fang Shot");
            await Tap(Key.M);Need(!Has("Evolve into"),"release lock");await Tap(Key.Escape);
            TickRelease(ReleaseState.Duration+.1f);await Ground();
            var earned=Money(j);
            await Tap(Key.M);await Select("Evolve into Vasto Lorde");await Select("Choose a mutation");
            Need(j.HollowEvolutionComplete&&j.MutationSlots==3&&!Has("Field test"),"no empty-slot offer");
            await Select(air?"Equip Venom glands":"Equip Siphon");
            Need(j.EquippedMutations==3&&Money(j)==earned&&Saved().EquippedMutations==3,"paid nothing for mastery");
            if(args.Contains("--off"))
            {
                Need(!Has("Field test")&&Has("Slots full"),"stock full");
                GD.Print("RPG58 STOCK PASS");GetTree().Quit();return;
            }
            step="preview";
            var before=j.CurrentOriginGear();
            await Select("Return to the hunt");await Begin();
            Need(before==j.CurrentOriginGear()&&Saved().CurrentOriginGear()==before,"no early swap");
            if(cancel)
            {
                await Mutations();await Select("Last Instinct");await Select("Keep my build");
                Need(instinctPair==null&&Has("Field test"),"cancel");
                await Select("Return to the hunt");await Begin();
                var previous=instinctPair!;
                await Reload();
                Need(!previous.Current(j)&&before==j.CurrentOriginGear(),"stale profile rejected");
                GD.Print("RPG58 CANCEL PASS");GetTree().Quit();return;
            }
            step="first move";
            var dummy=Place();practice=dummy;
            _UnhandledInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true});
            Need(pending?.Target==dummy,"real dummy target");
            time=pending!.At+.001f;Contact();
            Need(flow.Confirmed&&dummy.Hp==dummy.Max&&instinctPair?.Step==0,"dummy does not count");
            practice=null;await Ground();
            var target=Place();
            // Spend the ward. This core input is neither an opener nor a damaging art.
            await Tap(Key.Key3);Need(ward>0&&instinctPair?.Step==0,"ward ignored");
            time+=1;recovery=0;
            Claw(target,1);Need(instinctPair?.Step==1,"outgoing contact");
            Claw(target,2);Need(instinctPair?.Step==1,"wrong next beat");
            if(air)
            {
                await Tap(Key.Space);Need(InFlight,"Space");
                Claw(target,1,true);
            }
            else
            {
                int hp=target.Hp;
                await Tap(Key.Key2);Need(cooldown[1]>0&&target.Hp<hp,"paid Rend");
            }
            Need(instinctPair?.Step==2&&j.CurrentOriginGear()==before,"both contacts without preview buff");
            step="locked";
            await Mutations();await Select("Review the exchange");
            var locked=Actions().Single(b=>b.Text.StartsWith("Exchange ",StringComparison.Ordinal));
            Need(locked.Disabled,"combat lock");locked.EmitSignal(Godot.Button.SignalName.Pressed);await Wait();
            Need(j.CurrentOriginGear()==before,"forced signal rejected");
            await Select("Return to the hunt");await Ground();

            step="exchange";
            var paid=Money(j);var timers=cooldown.ToArray();int charge=release.Charge;
            await Mutations();await Select("Review the exchange");
            var commit=Actions().Single(b=>b.Text.StartsWith("Exchange ",StringComparison.Ordinal));
            Need(!commit.Disabled,"ready at rest");
            inDojo=true;
            try{commit.EmitSignal(Godot.Button.SignalName.Pressed);}
            finally{inDojo=false;}
            Need(j.CurrentOriginGear()==before&&instinctPair?.Step==2,"invalidated solo context rejected");
            await Select("Exchange ");
            Need(instinctPair==null&&j.EquippedMutations==3&&!j.HasMutation(HollowMutation.Talons)&&
                j.HasMutation(air?HollowMutation.Siphon:HollowMutation.Glands),"new three");
            Need(cooldown.SequenceEqual(timers)&&release.Charge==charge&&Money(j)==paid,"unchanged clocks and economy");
            var after=j.CurrentOriginGear();Need(Saved().CurrentOriginGear()==after,"one final save");
            await Reload();
            Need(j.CurrentOriginGear()==after&&Money(j)==paid&&j.HollowEvolutionComplete&&!j.CanEvolve,"reload");
            GD.Print(air?"RPG58 AIR PASS":"RPG58 REND PASS");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr("RPG58 "+step+" "+e);GetTree().Quit(1);}
    }
}
