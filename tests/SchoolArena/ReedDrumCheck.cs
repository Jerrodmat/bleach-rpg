using Godot;
using System.IO;

namespace Adventure;

public partial class ReedDrumCheck:Expedition
{
    public override void _Ready()
    {
        string safe=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/reed-drum-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            safe+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated reed-drum-test profile.");SetPhysicsProcess(false);GetTree().Quit(1);return;}
        base._Ready();Callable.From(()=>{_=CheckReedDrum();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckReedDrum()
    {
        bool full=OS.GetCmdlineUserArgs().Contains("--full");
        bool known=OS.GetCmdlineUserArgs().Contains("--known");
        bool stop=OS.GetCmdlineUserArgs().Contains("--stop");
        bool longRoute=OS.GetCmdlineUserArgs().Contains("--walk");
        bool walking=false;
        string stage="legacy";
        static void Need(bool test,string label){if(!test)throw new InvalidOperationException(label);}
        static void Hold(Key key,bool on)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=on});
        static void Tap(Key key){Hold(key,true);Hold(key,false);}
        void Walk(bool on){if(on!=walking){walking=on;Hold(Key.W,on);}}
        async Task Wait(int count=4){for(int i=0;i<count;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> ok,int frames,string why)
        {
            for(int n=0;n<frames&&!ok();n++)await Wait(1);
            Need(ok(),why+" at "+body.Position+" / "+Prompt());
        }
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&!b.Disabled).ToArray();
        async Task Click(string prefix)
        {
            var b=Buttons().Single(b=>b.Text.StartsWith(prefix,StringComparison.Ordinal));
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Wait();
        }
        async Task StageRoad(Vector3 point)
        {
            Need(reedDrum?.Pair!=true&&panel==null&&!HasFieldActivity&&!MovementCombat&&!Flying,"Navigation-only setup");
            world.Stream(point,Vector3.Zero);body.Position=point+Vector3.Up*.15f;
            body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();await Wait(16);
            Need(body.IsOnFloor()&&ReedQuiet,"Grounded approach "+point);
        }
        async Task WalkTo(Vector3 target,int frames=650)
        {
            for(int i=0;i<frames;i++)
            {
                var delta=Flat(target-body.Position);if(delta.Length()<.35f)break;
                yaw=Facing(delta);Walk(true);await Wait(1);
            }
            Walk(false);await Wait(12);
            Need(body.IsOnFloor()&&Flat(target-body.Position).Length()<.5f,"W route "+target+" actual "+body.Position);
        }
        try
        {
            Need(!known||!full,"Use one profile at a time");
            string file=ProjectSettings.GlobalizePath("user://reed-drum-legacy.json");
            int flags=known?8:full?55:0;
            string bar=full?"[1,2,3,4,5,6,7,9,10,11]":"[1,2,3,4,0,0,0,0,0,0]";
            File.WriteAllText(file,$$"""{"Route":1,"Realm":1,"Cleared":2,"Awakened":true,"Training":3,"OriginStep":3,"Pages":3,"Xp":21,"Coins":81,"Level":8,"Oath":1,"RoostFlags":{{flags}},"SelectedSpirit":{{(full?1:0)}},"Hotbar":{{bar}},"SeenSkills":{{(known?256:0)}}}""");
            var old=Journey.Load(file);var look=Wardrobe.Starter(1);look.Name="Reed QA";
            string slot=characters.Create(old,look)??throw new InvalidOperationException("Isolated character");
            CharacterArchive<Wardrobe>.Slot Reload()=>characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==slot);
            async Task Enter(){var saved=Reload();EnterJourney(slot,saved.Journey,saved.Wardrobe);await Wait(16);Close();}
            await Enter();
            Need(j.Realm==1&&j.LearnedSkill(8)==known&&!j.CanStudyTempleDrum&&!j.Settled(1),"Legacy roster");
            var keys=hud.SkillIds.ToArray();
            Need(!keys.Contains(8)&&(!full||keys.All(id=>id>0)),"Locked or previously removed art");
            stage="Chiyo's post";
            Tap(Key.I);await Wait();await Click("Settlements");
            Need(Buttons().Any(b=>b.Text.StartsWith("Temple Drum"))==(reedDrumEnabled&&!known),"Visible only on eligible routes");
            if(reedDrumEnabled&&!known){await Click("Temple Drum");Need(townPin?.Point==new Vector3(-52,0,4),"Original Reed Court pin");}
            else Close();
            await StageRoad(new(-44,0,4));await WalkTo(new(-50,0,4));
            Need(Prompt()=="E Speak with Chiyo"&&NearbyPost()?.Site.Origin==1,"Real keeper prompt");
            Tap(Key.E);await Wait();await Click("West");
            Need(!j.Settled(1)&&!Buttons().Any(b=>b.Text.Contains("Temple Drum")),"Wrong repair cannot start");
            await Click("East");
            Need(j.Settled(1)&&j.SupplyPacked&&j.CanStudyTempleDrum==!known,"Original repair earned exactly once");
            bool studying=reedDrumEnabled&&!known;
            Need(Buttons().Any(b=>b.Text.StartsWith("Study Temple Drum"))==studying,"Actual Chiyo opt-in");
            var stats=(j.Xp,j.Coins,j.Level,j.Kills,j.StoryChapter,j.SupplyPacked,j.SettlementCount,j.MovementXp);
            if(known)
            {
                Close();await Enter();
                Need(!j.CanStudyTempleDrum&&j.FoundRoost(3)&&!hud.SkillIds.Contains(8)&&reedDrum==null,"Old manual removal survives");
                GD.Print("RPG13 KNOWN PASS · no duplicate offer or re-equip");GetTree().Quit();return;
            }
            if(studying)
            {
                await Click("Study Temple Drum");
                Need(panel?.Name=="ReedDrumLesson"&&hud.SkillIds.SequenceEqual(keys),"Actual ledger, passive preview preserves keys");
                await Click("Mark the two amber");
                Need(townPin?.Point==ReedApproach&&reedDrum!=null&&!Reload().Journey.LearnedSkill(8),"No remote unlock");
            }
            else Close();

            stage="north gate";
            if(longRoute)
            {
                // Existing R suppresses the west patrol while walking by on
                // the 4 m shoulder. The northern watch is allied to Home.
                Tap(Key.R);await Wait();Need(reiatsu.Hidden>0,"Native suppression");
                await WalkTo(new(2,0,4),720);
                await WalkTo(new(2,0,-178),2000);
            }
            else await StageRoad(new(2,0,-178));
            await WalkTo(ReedCenter+Vector3.Back*11.65f);
            Need(!j.LearnedSkill(8)&&body.Position.Z< -192,"Walked through existing north gate");
            if(studying)
            {
                stage="physical lesson";
                Hold(Key.Q,true);await Wait();
                Need(reedReach.Visible&&ReedFootprint()==0&&((TorusMesh)reedReach.Mesh).OuterRadius==ReedWave.Range,"Real Q projects actual 6 m range");
                Tap(Key.E);await Wait();Need(reedDrum is {Pair:false}&&!j.LearnedSkill(8),"No answers outside range");
                await WalkTo(ReedApproach);
                Need(ReedFootprint()==3&&reedLabels.Count(l=>l.Text.EndsWith("IN"))==2,"Exactly two amber targets visible");
                Tap(Key.E);await Wait();
                Need(reedDrum is {Pair:true}&&!Reload().Journey.LearnedSkill(8),"First reading is transient");
                Tap(Key.Space);await Until(()=>!body.IsOnFloor(),40,"Real jump");
                await Until(()=>body.IsOnFloor()&&reedDrum is {Pair:false},180,"Air breaks the reading");
                await WalkTo(ReedCenter+Vector3.Back);
                Tap(Key.E);await Wait();
                Need(!j.LearnedSkill(8)&&NearbyRoost()==3&&ReedFootprint()==7,"Q + E at actual roost cannot skip first beat");
                Tap(Key.Space);await Until(()=>body.Position.Y>.25f,30,"Jump within stock interaction sphere");
                Need(NearbyRoost()==3&&!ReedQuiet,"Airborne inside ordinary E radius");
                Tap(Key.E);await Wait();Need(!j.LearnedSkill(8)&&panel==null,"Airborne E cannot bypass the lesson");
                await Until(()=>body.IsOnFloor(),150,"Return to the lane");
                if(stop)
                {
                    Hold(Key.Q,false);await Wait();Tap(Key.E);await Wait();await Click("Stop the lesson");
                    Need(reedDrum==null&&!j.LearnedSkill(8)&&Prompt()=="E Learn Temple Drum","Explicit ordinary fallback");
                }
                else
                {
                    await WalkTo(ReedApproach);Tap(Key.E);await Wait();
                    Need(reedDrum is {Pair:true},"New first reading");
                    await WalkTo(ReedCenter+Vector3.Back);
                    Need(reedDrum is {Pair:true}&&ReedFootprint()==7&&NearbyRoost()==3&&
                        reedLabels.All(l=>l.Text.EndsWith("IN")),"Walked both readings with all sight lines open");
                }
            }
            else
            {
                await WalkTo(ReedCenter+Vector3.Back);
                Need(reedDisplay==null&&Prompt()=="E Learn Temple Drum","Stock default-off route");
            }
            stage="native discovery";
            Tap(Key.E);await Wait();Hold(Key.Q,false);
            Need(j.FoundRoost(3)&&j.LearnedSkill(8)&&!j.CanStudyTempleDrum&&reedDrum==null&&
                j.Companion==(full?1:2)&&!j.DiscoverRoost(3),"One original grant with existing companion rule");
            Need(stats==(j.Xp,j.Coins,j.Level,j.Kills,j.StoryChapter,j.SupplyPacked,j.SettlementCount,j.MovementXp),"No lesson payout");
            Need(full?keys.SequenceEqual(hud.SkillIds):hud.SkillIds.Count(id=>id==8)==1,"Original first free key or full bar");
            if(studying&&!stop)await Click("Return to the field");
            var receipt=Reload().Journey;
            Need(receipt.FoundRoost(3)&&receipt.Companion==j.Companion&&receipt.EquippedSkills().SequenceEqual(hud.SkillIds),"Actual archive");
            await Enter();
            Need(j.FoundRoost(3)&&!j.CanStudyTempleDrum&&reedDisplay==null,"Persistent discovery");
            if(full)
            {
                Need(!hud.SkillIds.Contains(8),"No hotbar eviction");
                Tap(Key.F1);await Wait();
                var choice=(Button)panel!.FindChild("SkillChoice8",true,false);
                choice.EmitSignal(Godot.Button.SignalName.Pressed);await Wait();
                Tap(Key.Key0);await Wait();Tap(Key.F1);await Wait();
                Need(hud.SkillIds[9]==8&&Reload().Journey.EquippedSkills()[9]==8,"Intentional F1 assignment persisted");
            }
            stage="live cast";
            int slotIndex=Array.IndexOf(hud.SkillIds,8);
            Need(slotIndex>=0,"Physical key");
            Key key=slotIndex==9?Key.Key0:(Key)((int)Key.Key1+slotIndex);
            Tap(key);await Wait();Need(extraCooldowns[8]==0&&energy==100,"No target cannot pay");
            var enemy=foes.Single(f=>f.WorldId==4);
            Need(!Friendly(enemy)&&enemy.Hp==enemy.Max,"Original hostile patrol");
            yaw=Facing(enemy.A.Pos-body.Position);Walk(true);
            await Until(()=>body.Position.DistanceTo(enemy.A.Pos)<5.4f&&ClearTownPath(body.Position,enemy.A.Pos),270,"Reach hostile with W");
            Walk(false);int hp=enemy.Hp;float spiritBefore=energy;
            Tap(key);await Until(()=>extraCooldowns[8]>0,10,"Actual keyed Temple Drum");
            float elapsed=ReedWave.Cooldown-extraCooldowns[8];
            Need(enemy.Hp<hp&&enemy.Hp>0&&elapsed>=0&&elapsed<.16f&&
                MathF.Abs(energy-(spiritBefore-ReedWave.Cost+ReedWave.Spirit+11*elapsed))<.35f,"Actual wave damage, 19 SP cost, 7 SP return and 7 s cooldown");
            int after=enemy.Hp;await Wait(19);Tap(key);await Wait(3);
            Need(enemy.Hp==after&&extraCooldowns[8]<6.9f,"Cooldown cannot double cast");
            GD.Print($"RPG13 PASS enabled={reedDrumEnabled} full={full} stop={stop} walk={longRoute} original roost, archive, native hotbar wave {hp}->{after}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr("RPG13 "+stage+" "+e);GetTree().Quit(1);}
        finally{Walk(false);Hold(Key.Q,false);}
    }
}
