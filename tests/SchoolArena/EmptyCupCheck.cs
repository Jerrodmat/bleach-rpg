using Godot;
using System.IO;

namespace Adventure;

public partial class EmptyCupCheck:Expedition
{
    public override void _Ready()
    {
        string root=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/empty-cup-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(root+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {GD.PrintErr("Isolated empty-cup-test profile required.");SetPhysicsProcess(false);GetTree().Quit(1);return;}
        base._Ready();Callable.From(()=>{_=CheckEmptyCup();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckEmptyCup()
    {
        var args=OS.GetCmdlineUserArgs();
        bool first=args.Contains("--first"),cancel=args.Contains("--cancel"),anchor=args.Contains("--anchor");
        bool cold=args.Contains("--cold"),returning=args.Contains("--returning");
        const string offer="The Empty Cup   /   Luz",take="Take the empty cup";
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static void Tap(Key key)
        {
            foreach(bool down in new[]{true,false})
                Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down});
        }
        async Task Wait(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int max,string why)
        {
            for(int i=0;i<max&&!done();i++)await Wait(1);
            Need(done(),why+" at "+body.Position+" / "+Prompt());
        }
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.Disabled&&!b.IsQueuedForDeletion()).ToArray();
        bool Has(string label)=>Buttons().Any(b=>b.Text==label);
        async Task Click(string label)
        {
            Buttons().Single(b=>b.Text==label).EmitSignal(Godot.Button.SignalName.Pressed);await Wait();
        }
        async Task Ledger(string fragment)
        {
            Tap(Key.M);await Wait();
            var cues=panel!.FindChildren("EmptyCupCue","Label",true,false).OfType<Label>().ToArray();
            Need(fragment==""?cues.Length==0:cues.Single().Text.Contains(fragment),"Echo card · "+fragment);
        }
        async Task Stage(Vector3 p)
        {
            Need(panel==null&&life>0,"Live field");
            world.Stream(p,Vector3.Zero);body.Position=p;body.Velocity=Vector3.Zero;
            body.ResetPhysicsInterpolation();await Wait(8);
        }
        async Task Luz()
        {
            var luz=walkers[0];
            Need(j.Realm==2&&luz.Person.Name=="Luz"&&luz.Person.Work=="Water carrier","Existing resident");
            for(int n=0;n<16;n++)
            {
                await Stage(luz.Spot+Vector3.Left*1.45f);
                if(!InFlight&&CanReadHere&&Prompt()=="E Speak with Luz")break;
            }
            Need(!InFlight&&CanReadHere&&Prompt()=="E Speak with Luz","Real E interaction");
            Tap(Key.E);await Wait();
        }
        async Task<Foe> Aim()
        {
            var foe=foes.Single(f=>f.WorldId==6);
            Need(!Friendly(foe)&&foe.Hp==230,"Ordinary Hueco opponent");
            await Stage(foe.A.Pos+Vector3.Right*11);
            yaw=Facing(Flat(foe.A.Pos-body.Position));
            Need(!InFlight&&Closest(18,true)==foe&&Closest(30,true)==foe,"Clear actual lane");
            return foe;
        }
        async Task Air(Foe foe,bool timed)
        {
            await Until(()=>!InFlight&&recovery<=0&&pending==null,95,"Natural recovery");
            Tap(Key.Space);await Wait(4);
            for(int n=1;n<=3;n++)
            {
                await Until(()=>recovery<=0&&pending==null,35,"Air recovery "+n);
                int hp=foe.Hp;
                yaw=Facing(Flat(foe.A.Pos-body.Position));
                Need(InFlight&&hp>0&&Closest(18,true)==foe,"Reachable airborne enemy "+n);
                if(timed)Need(cooldown[0]>0,"Star Arrow still recovering before contact");
                foreach(bool down in new[]{true,false})
                    Input.ParseInputEvent(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=down});
                await Until(()=>foe.Hp<hp,27,"Confirmed air hit "+n);
                Need(flow.Aerial&&flow.Step==n&&!flow.Countering,"Air chain "+n);
                if(n<3)Need(emptyCup is {Answered:false},"No early answer");
            }
        }
        try
        {
            // A prior Tithe qualifies. The one opening aerial contact remains.
            string path=ProjectSettings.GlobalizePath("user://luz-legacy.json");
            File.WriteAllText(path,$$"""{"Route":2,"Level":6,"Training":3,"OriginStep":3,"Pages":4,"Awakened":true,"Realm":2,"Cleared":2,"Oath":1,"Examined":[true,true,true],"AirShots":{{(returning?3:1)}},"RainHits":{{(first?1:3)}},"LongShots":1,"Inscription":{{(returning?4:1)}} }""");
            var look=Wardrobe.Starter(2);look.Name="Cup reader";
            var slot=characters.Create(Journey.Load(path),look)??throw new InvalidOperationException("QA slot");
            CharacterArchive<Wardrobe>.Slot Saved()=>characters.List(()=>Wardrobe.Starter(2)).Single(s=>s.Path==slot);
            async Task Enter()
            {
                var s=Saved();EnterJourney(slot,s.Journey,s.Wardrobe);await Wait(18);
                Need(j.Realm==2&&j.Cleared==2&&j.KeyForArt(1)=="1"&&emptyCup==null,"World clears cup only");
            }
            bool Walker()=>j.Disciplines.Single(d=>d.Name=="Thread Walker").Learned(j);
            await Enter();
            bool enabled=args.Contains("empty-cup")&&!first;
            await Ledger(enabled?"Meet Luz":"");Tap(Key.Escape);await Wait();
            await Luz();Need(Has(offer)==enabled,"Independent opt-in and earlier letter");
            if(!enabled){GD.Print(first?"CUP FIRST PASS":"CUP OFF PASS");GetTree().Quit();return;}
            await Click(offer);await Click(take);
            Need(emptyCup is {Answered:false}&&Walker()==returning,"No grant");
            if(cancel)
            {
                await Luz();await Click(offer);await Click("Set down the cup");
                Need(emptyCup==null&&!Walker()&&j.SchriftCount(Schrift.Echo)==1,"Cancelled without credit");
                GD.Print("CUP CANCEL PASS");GetTree().Quit();return;
            }
            if(!returning)
            {
                await Ledger("1/3");Tap(Key.Escape);await Wait();
                var lesson=await Aim();await Air(lesson,false);
                Need(Walker()&&j.SurveyLetters==2&&j.CurrentSchrift==Schrift.Anchor&&
                    j.ActiveDiscipline==null&&emptyCup is {Answered:false},"Earned Echo and Thread Walker, no automatic choice");
                await Ledger("Thread Walker");Need(!Has("Equip   /   "+SchriftBook.Title(Schrift.Echo)),"Combat lock");
                Tap(Key.Escape);await Wait();
                await Stage(mentorPos+Vector3.Back);
                await Until(()=>saveAt==0&&!SchriftBusy(),180,"Saved field contacts and safe area");
                if(!anchor)
                {
                    await Ledger("Thread Walker");await Click("Equip   /   "+SchriftBook.Title(Schrift.Echo));
                }
                await Enter();
                Need(Walker()&&j.CurrentSchrift==(anchor?Schrift.Anchor:Schrift.Echo),"Archive keeps earned choice");
                await Until(()=>!MovementCombat,180,"Settle at crossing");
                await Luz();await Click(offer);await Click(take);
            }
            if(!anchor){await Ledger("Hit with Star Arrow");Tap(Key.Escape);await Wait();}
            var target=await Aim();
            if(!cold)
            {
                int hp=target.Hp;Tap(Key.Key1);
                await Until(()=>target.Hp<hp,24,"Native Star Arrow");
                Need(cooldown[0]>1&&energy<100,"Real paid shot");
            }
            await Air(target,!cold);
            if(anchor||cold)
            {
                Need(emptyCup is {Answered:false},"No answer without paid setup and equipped Echo");
                GD.Print(anchor?"CUP ANCHOR PASS":"CUP COLD PASS");GetTree().Quit();return;
            }
            Need(emptyCup is {Answered:true}&&cooldown[0]<=0&&!Released,"Echo actually readied Star Arrow");
            await Until(()=>recovery<=0,60,"Finisher recovery");
            if(target.Hp>0)
            {
                yaw=Facing(Flat(target.A.Pos-body.Position));Tap(Key.Key1);
                await Until(()=>target.Hp<=0,32,"Use the rearmed arrow");
            }
            await Stage(mentorPos+Vector3.Back);await Until(()=>!MovementCombat,190,"Safe again");
            int coins=j.Coins,xp=j.Xp;
            await Ledger("Cup answered");Tap(Key.Escape);await Wait();
            await Luz();await Click(offer);await Click("Play another echo");
            Need(emptyCup is {Answered:false}&&j.Coins==coins&&j.Xp==xp,"Replay gives no payout");
            await Enter();Need(j.CurrentSchrift==Schrift.Echo&&Walker()&&j.SurveyCount==0&&!j.SurveyActive&&
                !j.FinalFormUnlocked&&!j.VollstandigUnlocked,"Inscription durable and unrelated forms untouched");
            GD.Print(returning?"CUP RETURN PASS":"CUP ECHO PASS");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr("CUP FAIL "+e);GetTree().Quit(1);}
    }
}
