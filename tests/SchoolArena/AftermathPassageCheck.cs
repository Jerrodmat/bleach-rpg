using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class AftermathPassageCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/aftermath-passage-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated aftermath-passage-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckAftermathPassage();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckAftermathPassage()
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
        bool HasButton(string prefix)=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Any(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&b.Text.StartsWith(prefix));
        string Text()=>string.Join("\n",panel!.FindChildren("*","Label",true,false).OfType<Label>().Select(l=>l.Text));
        void Place(Vector3 pos)
        {
            ResetFlow();ResetReiatsu();time+=5;guard=false;recovery=dodge=dash=0;
            world.Stream(pos,Vector3.Zero);body.Position=pos;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            RefreshAftermathPassageArt();UpdateHud();
        }
        void NoReward()
        {
            RefreshAftermathPassageArt();
            Need(j.LocalPassage==Passage.None&&AftermathPassageStop()==null&&
                (!GodotObject.IsInstanceValid(aftermathPassageSeals)||aftermathPassageSeals!.IsQueuedForDeletion()),
                "No unearned route or visible passage seal");
        }
        async Task Layout(int width,int height,Vector3 goal)
        {
            panel!.Size=new(width,height);await Frames(8);
            var marker=Find<Control>("EarnedPassageMapMarker");var pin=Find<Button>("MapPassagePin");
            var bounds=Find<Control>("TownMapSheet").GetGlobalRect();
            Need(marker.GetMeta("world_goal").AsVector3()==goal&&bounds.Encloses(marker.GetGlobalRect())&&
                bounds.Encloses(pin.GetGlobalRect())&&
                pin.GetThemeFont("font").GetStringSize(pin.Text,fontSize:pin.GetThemeFontSize("font_size")).X<=pin.Size.X-8,
                "Native map actual earned world destination and readable pin action");
            GD.Print($"EARNED PASSAGE MAP {width}x{height} goal={goal}");
        }
        async Task OpenTrail(int index)
        {
            Place(RealmVisits.For(2)[index].Point);
            Need(RealmVisitPrompt().Contains("Shelter in the ribs"),"Real aftermath landmark prompt");
            await Press(Key.E);await Click(b=>b.Text=="Optional   ·   Shelter in the ribs");
        }
        async Task WalkShadow(int row,int side)
        {
            Vector3 goal=ShadowPoint(row,side);
            // Fixture owns controlled movement while physics loop is paused;
            // the normal CharacterBody collision movement and actual world
            // shadow trigger own every accepted/rejected step.
            for(int frame=0;frame<180&&shadowRow==row;frame++)
            {
                var delta=Flat(goal-body.Position);
                body.Velocity=(delta.Length()>.02f?delta.Normalized()*10:Vector3.Zero)+Vector3.Down*1.4f;
                await Frames(1);body.MoveAndSlide();
                TickRealmAftermath(1f/60);
            }
            body.Velocity=Vector3.Zero;
            Need(shadowRow!=row,"Actual physical traversal reached current shadow "+row+"/"+side);
        }
        async Task Branch(bool cleared,bool decoy,int index)
        {
            string file=ProjectSettings.GlobalizePath("user://aftermath-passage-"+index+".json");
            string json=cleared?
                """{"Route":4,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":5,"Realm":2,"Cleared":3,"Examined":[true,true,true],"DuneSong":3,"MemoriesOfHome":[5,0,0]}""":
                """{"Route":4,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":4,"Realm":2,"Cleared":2,"Examined":[true,true,false],"DuneSong":3,"MemoriesOfHome":[5,0,0]}""";
            File.WriteAllText(file,json);
            var state=Journey.Load(file);
            Need(state.Realm==2&&state.HasRealmAftermath&&state.Scouts==ScoutPack.Missing&&state.Cleared==(cleared?3:2),
                "Legal isolated completed local song, before/after guardian checkpoint");
            var look=Wardrobe.Starter(4);look.Name="Aftermath QA "+index;
            string slot=characters.Create(state,look)??throw new InvalidOperationException("Isolated character slot");
            EnterJourney(slot,state,look);await Frames();
            foreach(var enemy in foes){enemy.Hp=0;enemy.A.Root.Hide();}
            NoReward();int xp=j.Xp,coins=j.Coins,guardians=j.Cleared;
            await OpenTrail(0);await Click(b=>b.Text=="Scatter wet sand into the hunter’s call");
            Need(j.Scouts==ScoutPack.Tracked,"Actual Quartz Hollow interaction starts scout trail");
            await Click(b=>b.Text.StartsWith("Pin Leviathan Ribs"));
            Need(townPin?.Point==RealmVisits.For(2)[1].Point,"Real scout route pin");
            await OpenTrail(1);await Click(b=>b.Text=="Lead the scouts south through the shadows");
            Need(shadowRow==0&&ribWinds.Count==6&&j.Scouts==ScoutPack.Tracked,"Actual native traversal started");
            if(index==0)
            {
                await WalkShadow(0,-RibShadows.SafeSide(0));
                Need(shadowRow==-1&&j.Scouts==ScoutPack.Tracked,"Actual wrong wind resets route, no completion");
                await OpenTrail(1);await Click(b=>b.Text=="Lead the scouts south through the shadows");
            }
            for(int row=0;row<3;row++)
            {
                Need(shadowRow==row,"Actual sequential shadow "+row);
                await WalkShadow(row,RibShadows.SafeSide(row));
            }
            Need(j.Scouts==ScoutPack.Sheltered&&shadowRow==-1&&body.Position.DistanceTo(LastShadow)<3.6f,
                "Actual three falling showers bring the scouts to last shadow");
            NoReward();Need(j.Xp==xp&&j.Coins==coins&&j.Cleared==guardians,"Traversal itself does not grant economy/guardian credit");
            await Press(Key.E);
            string choice=Text();
            Need(choice.Contains("Your choice is permanent")&&choice.Contains("Echo cairns   /   Moonwell")&&
                choice.Contains("Scout escort   /   Leviathan Ribs")&&choice.Contains(cleared?"Available now":"Available after defeating"),
                "Actual irreversible choice discloses both real free passage consequences and guardian gate");
            await Click(b=>b.Text==(decoy?"Throw the shard beyond the ridge":"Stand with the pack and roar"));
            var expected=decoy?Passage.Moonwell:Passage.Ribs;
            Need(j.Scouts==(decoy?ScoutPack.Decoy:ScoutPack.Defended)&&!HasButton("Throw the shard")&&!HasButton("Stand with the pack"),
                "Explicit branch remains permanent after actual decision");
            await Press(Key.Escape);RefreshAftermathPassageArt();await Frames();
            Need(j.Xp==xp&&j.Coins==coins&&j.Cleared==guardians,"No added or duplicated economy reward");
            if(!cleared)
            {
                NoReward();Place(gatePos);await Press(Key.E);Need(!HasButton("Free ride"),"Actual gate cannot offer reward before guardian");
                await Press(Key.Escape);await Press(Key.Z);
                Need(!panel!.FindChildren("MapPassagePin","",true,false).Any(),"No unearned map action");
                await Press(Key.Z);
                var before=ExistingCharacters().Single(s=>s.Path==slot).Journey;
                Need(before.Scouts==j.Scouts&&before.LocalPassage==Passage.None,"Actual locked branch persists");
                return;
            }
            var destination=decoy?MoonTrail.Point:RealmVisits.For(2)[1].Point;
            string name=decoy?"Echo cairns   /   Moonwell":"Scout escort   /   Leviathan Ribs";
            Need(j.LocalPassage==expected&&AftermathPassageStop() is {} earned&&earned.Point==destination,
                "Real branch selects exactly its own passage");
            Need(aftermathPassageSeals!=null&&aftermathPassageSeals.GetParent()==worldActors&&
                aftermathPassageSeals.GetNode<Node3D>("PassageGateSeal").Position==gatePos+Vector3.Right*1.8f&&
                aftermathPassageSeals.GetNode<Node3D>("PassageStopSeal").Position==destination+Vector3.Right*1.8f&&
                !aftermathPassageSeals.FindChildren("*","CollisionObject3D",true,false).Any(),"Actual small world route landmark endpoints and no collision changes");
            Place(gatePos);Need(Prompt().Contains("Free ride"),"Actual gate E advertises earned reward");
            await Press(Key.Z);await Layout(1280,720,destination);await Layout(820,620,destination);
            var pos=body.Position;await Click(b=>b.Name=="MapPassagePin");
            Need(townPin?.Point==destination&&body.Position==pos,"Actual map pin is navigation, NOT remote teleport");
            // Starting an actual movement course must still lock free ride;
            // cancel and board through the unchanged existing E interaction.
            if(index==1)
            {
                await Press(Key.N);await Click(b=>b.Text=="Start course");
                Need(courseGate!=null,"Actual course active");
                await Press(Key.E);await Click(b=>b.Text=="Free ride   ·   "+name);
                Need(body.Position==pos&&courseGate!=null,"Existing activity lock prevents taking the ride");
                await Press(Key.Backspace);Need(courseGate==null,"Actual course canceled");
            }
            await Press(Key.E);Need(HasButton("Free ride   ·   "+name),"Actual gate menu offers precisely chosen passage");
            await Click(b=>b.Text=="Free ride   ·   "+name);
            Need(body.Position.DistanceTo(destination+Vector3.Back*1.9f)<.1f&&j.Realm==2&&!townPin.HasValue&&
                Prompt().Contains("Free ride"),"Actual ride arrives at chosen location and clears valid pin");
            await Press(Key.E);await Click(b=>b.Text=="Free ride   ·   Realm gate");
            Need(body.Position.DistanceTo(gatePos+Vector3.Back*1.9f)<.1f&&j.Coins==coins&&j.Xp==xp&&j.Realm==2,
                "Actual free return ride, no economy or realm changes");
            // Staged online flag only checks the real existing solo guard;
            // no network connection or packets are created by this fixture.
            Online=true;RefreshAftermathPassageArt();
            Need(AftermathPassageStop()==null&&!Prompt().Contains("Free ride")&&
                (!GodotObject.IsInstanceValid(aftermathPassageSeals)||aftermathPassageSeals!.IsQueuedForDeletion()),
                "Existing online lock also hides new affordances");
            Online=false;RefreshAftermathPassageArt();
            var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.Scouts==j.Scouts&&saved.LocalPassage==expected&&saved.Coins==coins&&saved.Xp==xp,
                "Actual branch archive retains chosen reward without farming");
            GD.Print($"AFTERMATH PASSAGE actual branch {expected} rides both ways saved, guardian={guardians}");
        }
        async Task Seireitei()
        {
            string file=ProjectSettings.GlobalizePath("user://aftermath-passage-seireitei.json");
            File.WriteAllText(file,"""{"Route":4,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":4,"Realm":1,"Cleared":2,"Examined":[true,true,false],"WatchLetter":3,"MemoriesOfHome":[5,0,0]}""");
            var state=Journey.Load(file);Need(state.Realm==1&&state.HasRealmAftermath&&state.Dispatch==DispatchCase.Unread&&state.Cleared==2,
                "Legal completed letter and prior guardian checkpoint");
            var look=Wardrobe.Starter(4);look.Name="Seireitei passage QA";
            string slot=characters.Create(state,look)??throw new InvalidOperationException("Isolated character slot");
            EnterJourney(slot,state,look);await Frames();
            foreach(var enemy in foes){enemy.Hp=0;enemy.A.Root.Hide();}
            NoReward();int xp=j.Xp,coins=j.Coins;
            Place(RealmVisits.For(1)[0].Point);await Press(Key.E);await Click(b=>b.Text=="Optional   ·   The wrong seal");
            await Click(b=>b.Text=="Rub charcoal across both impressions");
            Need(j.Dispatch==DispatchCase.Copied,"Actual courtyard inspection");
            await Click(b=>b.Text.StartsWith("Pin Rukongai Dye Wharf"));
            Place(DyeRack.Point);await Press(Key.E);
            await Click(b=>b.Text=="The relief order   ·   three diamonds");
            Need(j.Dispatch==DispatchCase.Copied,"Actual incorrect clue does not unlock a route");
            await Click(b=>b.Text=="The withdrawal   ·   one disc");
            Need(j.Dispatch==DispatchCase.Forgery,"Actual correct dye clue");
            await Click(b=>b.Text=="Pin North gate");
            Place(RealmVisits.For(1)[2].Point);await Press(Key.E);await Click(b=>b.Text=="Optional   ·   The wrong seal");
            string choice=Text();
            Need(choice.Contains("Your choice is permanent")&&choice.Contains("Relief watch   /   North gate")&&
                choice.Contains("Courier   /   Sōkyoku approach")&&choice.Contains("Available now"),"Actual distinct Seireitei route outcomes");
            await Click(b=>b.Text=="Warn the courier in private   ·   keep watch");await Press(Key.Escape);
            RefreshAftermathPassageArt();await Frames();
            var destination=RealmVisits.For(1)[1].Point;
            Need(j.Dispatch==DispatchCase.Confidential&&j.LocalPassage==Passage.Approach&&
                aftermathPassageSeals?.GetNode<Node3D>("PassageStopSeal").Position==destination+Vector3.Right*1.8f,
                "Actual distinct confidential branch and Sōkyoku landmark");
            Place(gatePos);await Press(Key.E);await Click(b=>b.Text=="Free ride   ·   Courier   /   Sōkyoku approach");
            Need(body.Position.DistanceTo(destination+Vector3.Back*1.9f)<.1f&&Prompt().Contains("Free ride"),"Actual Seireitei outbound");
            await Press(Key.E);await Click(b=>b.Text=="Free ride   ·   Realm gate");
            Need(body.Position.DistanceTo(gatePos+Vector3.Back*1.9f)<.1f&&j.Xp==xp&&j.Coins==coins,"Actual Seireitei return");
            var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.Dispatch==DispatchCase.Confidential&&saved.LocalPassage==Passage.Approach,"Actual Seireitei branch archive");
            GD.Print("AFTERMATH PASSAGE actual Seireitei dye puzzle, confidential choice, free rides both ways");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            await Branch(false,true,0);
            await Branch(true,true,1);
            await Branch(true,false,2);
            await Seireitei();
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(audio),"Actual isolated audio owner retired");
            GD.Print("AFTERMATH PASSAGE PASS actual quartz/rib walk + wrong shadow retry, irreversible alternatives, preguardian lock, real outbound/return rides, map no teleport, course/solo guards and archive");GetTree().Quit();
        }
        catch(Exception e){Online=false;GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
