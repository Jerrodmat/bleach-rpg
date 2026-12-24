using Godot;
using System.IO;
namespace Adventure;
public partial class MawChoiceCheck:Expedition
{
    public override void _Ready()
    {
        string safe=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/maw-choice-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            safe+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Maw choice QA profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckMawChoice();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckMawChoice()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        var args=OS.GetCmdlineUserArgs();bool enabled=MawChoiceBook.Enabled,walking=false,wrong=args.Contains("--wrong-order"),air=args.Contains("--airborne");
        var mode=args.Contains("--clear")?MawChoice.Clear:MawChoice.Shelter;
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed});
        static void Tap(Key key){KeyState(key,true);KeyState(key,false);}
        void Walk(bool yes){if(walking==yes)return;walking=yes;KeyState(Key.W,yes);}
        void Turn(Vector3 point){var d=Flat(point-body.Position);if(d.LengthSquared()>.01f)yaw=Facing(d);}
        async Task Wait(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int n,string why){for(int i=0;i<n&&!done();i++)await Wait(1);Need(done(),why);}
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>().Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()).ToArray();
        async Task Click(string name)
        {
            var b=Buttons().Single(b=>b.Name.ToString()==name);Need(!b.Disabled,"Actual available button "+name);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Wait(4);
        }
        async Task Stage(Vector3 p,string why)
        {
            Walk(false);Close();if(focus!=null)Tap(Key.Tab);
            Need(!Flying&&!MovementCombat&&!foes.Exists(f=>f.Hp>0&&Engaged(f)),"No staging in active encounter");
            world.Stream(p,Vector3.Zero);body.Position=p+Vector3.Up*.22f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            await Wait(16);Need(body.IsOnFloor(),"Actual existing grounded navigation-only "+why);
            GD.Print("MAW CHOICE navigation-only "+why+" "+body.Position);
        }
        async Task WalkTo(Vector3 p,float close=.65f,int max=700)
        {
            for(int i=0;i<max&&Flat(body.Position-p).Length()>close;i++){Turn(p);Walk(true);await Wait(1);}
            Walk(false);await Wait(6);Need(Flat(body.Position-p).Length()<close+.7f&&body.IsOnFloor(),"Actual W reaches "+p+" at "+body.Position);
        }
        async Task Nima()
        {
            await Stage(Center(District.Haven)+Vector3.Forward*7,"original Moonwell");
            for(int i=0;i<260&&NearFieldSite()!=2;i++){Turn(keeper.Pos);Walk(true);await Wait(1);}
            Walk(false);await Wait(8);Need(NearFieldSite()==2&&Prompt()=="E Speak with Nima"&&body.IsOnFloor(),"Actual Nima physical E");
            Tap(Key.E);await Wait(4);
        }
        async Task Choose(MawChoice choice)
        {
            await Click("MawChoiceOffer");Need(panel?.Name=="MawChoice","Actual Nima epilogue");
            foreach(var size in new[]{new Vector2(1280,720),new Vector2(820,620)})
            {
                panel!.Size=size;await Wait(6);
                var scroll=panel.FindChild("LedgerScroll",true,false) as ScrollContainer;
                Need(scroll!=null&&scroll.HorizontalScrollMode==ScrollContainer.ScrollMode.Disabled,"Actual responsive choice");
                foreach(var name in new[]{"MawChoiceShelter","MawChoiceClear"})
                {
                    var b=Buttons().Single(x=>x.Name==name);var r=b.GetGlobalRect();
                    Need(r.Position.X>=scroll!.GetGlobalRect().Position.X&&r.End.X<=scroll.GetGlobalRect().End.X+1&&
                        b.GetThemeFont("font").GetStringSize(b.Text,fontSize:b.GetThemeFontSize("font_size")).X<=b.Size.X-8,"Actual readable choice");
                }
            }
            await Click("MawChoice"+choice);
            Need(mawChoiceRun?.Choice==choice&&mawChoiceRun.Phase==MawChoicePhase.Waiting&&townPin?.Point==Center(District.Danger),"Actual explicit choice and real field pin");
        }
        async Task Lock(Foe f)
        {
            if(focus==f&&allyFocus==null)return;
            if(focus!=null)Tap(Key.Tab);
            Turn(f.A.Pos);Tap(Key.Tab);await Wait(1);
            Need(focus==f&&allyFocus==null,"Actual tab selects intended guard "+f.WorldId+" got "+focus?.WorldId);
        }
        async Task Defeat(Foe f)
        {
            for(int attempt=0;attempt<4&&f.Hp>0;attempt++)
            {
                await Until(()=>extraCooldowns[7]<=0&&recovery<=0&&dodge<=0&&energy>=j.TechniqueFor(7).Cost&&!guard,
                    450,"Actual available learned shot");
                await Lock(f);Need(InDanger(body.Position)&&!Shielded(f)&&!Friendly(f)&&
                    body.Position.DistanceTo(f.A.Pos)<=j.TechniqueFor(7).Range&&ClearTownPath(body.Position,f.A.Pos),"Actual clear eligible hostile");
                int before=f.Hp;string key=j.KeyForArt(7);
                Need(int.TryParse(key,out int k)&&hud.SkillIds[SkillBook.Index((Key)((int)Key.Key0+k))]==7,"Actual learned Ink Needle hotbar binding");
                Tap((Key)((int)Key.Key0+k));
                await Until(()=>f.Hp<before,40,"Actual accepted hostile art damage");
                GD.Print($"MAW CHOICE actual normal art target={f.WorldId} HP {before}->{f.Hp} SP={energy:F2}");
            }
            Need(f.Hp<=0,"Actual guard lethal from genuine input");
        }
        async Task Retreat(Vector3 center)
        {
            if(focus!=null)Tap(Key.Tab);
            await WalkTo(center+Vector3.Forward*14.5f,.9f);
            Need(!InDanger(body.Position),"Actual grounded physical exit");
            await Until(()=>!MovementCombat&&!foes.Exists(f=>f.Hp>0&&Engaged(f)),400,"Actual natural combat disengagement");
        }
        string stage="legacy";
        try
        {
            string seed=ProjectSettings.GlobalizePath("user://maw-choice-legacy.json");
            // Legal progressed old character, including the existing single
            // target roost shot, not injected power or enemy HP/clock.
            File.WriteAllText(seed,"{\"Route\":1,\"Realm\":2,\"Cleared\":3,\"Awakened\":true,\"Level\":60,\"Training\":3,\"OriginStep\":3,\"Pages\":4,\"Coins\":80,\"Xp\":37,\"DistrictDeeds\":448,\"RoostFlags\":4,\"SelectedSpirit\":2}");
            var legacy=Journey.Load(seed);
            Need(legacy.Route==1&&legacy.Realm==2&&legacy.Level==60&&legacy.MawChoiceAvailable&&legacy.MawRemembrance==MawChoice.None&&
                legacy.NextDeed==3&&legacy.LearnedSkill(7)&&legacy.Coins==80&&legacy.Xp==37,"Actual legitimate old completed rescue and learned art");
            var appearance=Wardrobe.Starter(1);appearance.Name="Maw choices QA";
            string slot=characters.Create(legacy,appearance)??throw new InvalidOperationException("Isolated archive");
            CharacterArchive<Wardrobe>.Slot Reload()=>characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==slot);
            EnterJourney(slot,legacy,appearance);await Wait(14);Close();
            stage="real Nima choice";
            await Nima();Need(Buttons().Any(b=>b.Name=="MawChoiceOffer")==enabled,"Actual optional flag at original dialogue");
            Need(j.NextDeed==3&&j.MawRemembrance==MawChoice.None&&(!enabled?!IsInstanceValid(mawRemembrance):mawRemembrance!=null&&!mawRemembrance.Visible),
                "Original old rescue, no unearned remembrance");
            if(!enabled)
            {GD.Print("WORLD51 MAW CHOICE DEFAULT-OFF PASS old Nima and rescue authority");GetTree().Quit();return;}
            await Choose(mode);
            stage="actual fresh entry and first lethal order";
            var center=Center(District.Danger);
            var last=mode==MawChoice.Shelter?hunter:flanker;
            var first=last==hunter?flanker:hunter;
            var victim=wrong?last:first;
            float sign=victim==flanker?1:-1;
            await Stage(center+new Vector3(sign*8,0,-13),"original open north approach outside basin");
            Need(!InDanger(body.Position)&&hunter.Hp==hunter.Max&&flanker.Hp==flanker.Max,"Actual untouched original guards");
            await WalkTo(center+new Vector3(sign*5,0,-5),.5f);
            Need(InDanger(body.Position)&&mawChoiceRun?.Phase==MawChoicePhase.First,"Actual grounded crossing starts fresh pair");
            await Defeat(victim);
            if(wrong)
            {
                Need(mawChoiceRun?.Phase==MawChoicePhase.Failed&&j.MawRemembrance==MawChoice.None&&first.Hp>0,"Actual wrong first death fails only optional run");
                await Retreat(center);await Nima();await Choose(mode==MawChoice.Shelter?MawChoice.Clear:MawChoice.Shelter);
                Need(mawChoiceRun?.Phase==MawChoicePhase.Waiting&&j.MawRemembrance==MawChoice.None,"Actual explicit retry may change choice");
                GD.Print("WORLD51 MAW CHOICE WRONG-ORDER PASS true lethal, old guards unchanged, actual E retry");
                GetTree().Quit();return;
            }
            Need(first.Hp<=0&&last.Hp>0&&!Calm&&(mawChoiceRun?.Phase is MawChoicePhase.AwaitWarning or MawChoicePhase.Warning),
                "Actual first order and still living chosen survivor: "+mawChoiceRun?.Phase+" "+mawChoiceRun?.Failure);
            stage="actual committed red shape";
            await Until(()=>last.MawMove!=MawPattern.None&&last.Windup>0||mawChoiceRun?.Phase==MawChoicePhase.Failed,380,"Actual surviving guard commits original pattern");
            var pattern=MawBasinProgress.Pattern(last.WorldId);var red=body.Position;
            Need(last.MawMove==pattern&&mawChoiceRun?.Phase==MawChoicePhase.Warning&&MawThreat(last,red)&&body.IsOnFloor()&&
                last.Warning?.Mesh is PlaneMesh mesh&&mesh.Size.IsEqualApprox(Vector2.One*21)&&Mathf.Abs(last.Duration-1.45f)<.002f,
                "Actual original committed warning and grounded red shape: "+mawChoiceRun?.Failure+" position="+red);
            if(air)
            {
                Tap(Key.Space);await Until(()=>!body.IsOnFloor(),40,"Actual native airborne rejection");
                await Until(()=>mawChoiceRun?.Phase==MawChoicePhase.Failed,80,"Actual airborne warning cannot prove");
                Need(j.MawRemembrance==MawChoice.None,"No optional credit from actual jump");
                GD.Print("WORLD51 MAW CHOICE AIRBORNE PASS real jump during warning, no receipt");
                GetTree().Quit();return;
            }
            stage="actual move into safe sector before original impact";
            var safe=mode==MawChoice.Shelter?center:center+new Vector3(-6,0,0);
            if(focus!=null)Tap(Key.Tab);
            Turn(safe);Walk(true);Tap(Key.Shift);await Wait(2);Walk(false);
            Need(dodge>0,"Actual combat step inside committed warning");
            await Until(()=>dodge<=0,60,"Actual grounded step completes");
            if(!MawChoiceBook.Safe(mode,MawChoicePoint(body.Position)))await WalkTo(safe,.5f);
            Need(MawChoiceBook.Safe(mode,MawChoicePoint(body.Position))&&body.IsOnFloor()&&!MawThreat(last,body.Position)&&
                last.Windup>0,"Actual safe sector reached BEFORE committed impact, "+body.Position+" time="+last.Windup);
            var safeAt=body.Position;
            await Until(()=>last.MawMove==MawPattern.None,150,"Actual original impact resolves");
            Need(mawChoiceRun?.Phase==MawChoicePhase.Safe&&last.MawRecovering&&last.Hp>0&&first.Hp<=0&&!Calm,
                "Actual missed committed warning and genuine safe choice proof "+mawChoiceRun?.Failure);
            GD.Print($"MAW CHOICE actual {pattern} red={red} safe={safeAt} physical={Flat(safeAt-red).Length():F3} surviving guard={last.WorldId}:{last.Hp}");
            stage="actual distinct chosen consequence";
            if(mode==MawChoice.Clear)
            {
                await Defeat(last);Need(Calm&&mawChoiceRun?.Phase==MawChoicePhase.Return,"Actual old two-guard Calm and proven clear");
                GD.Print($"MAW CHOICE actual clear Calm={Calm} remaining={last.Hp} oldPeace={PeaceLeft}s");
                await Retreat(center);
            }
            else
            {
                await Retreat(center);Need(last.Hp>0&&mawChoiceRun?.Phase==MawChoicePhase.Return&&!Calm,
                    "Actual physical escape with living Hunter, not a kill");
                GD.Print($"MAW CHOICE actual shelter living Hunter={last.Hp} outside={body.Position}");
            }
            stage="actual Nima memory and archive";
            var before=(j.Coins,j.Xp,j.Cleared,j.StoryChapter,j.NextDeed,j.Level,j.Kills);
            await Nima();await Click("MawChoiceOffer");await Click("MawChoiceRemember");
            Need(j.MawRemembrance==mode&&before==(j.Coins,j.Xp,j.Cleared,j.StoryChapter,j.NextDeed,j.Level,j.Kills)&&
                j.NextDeed==3&&mawRemembrance!.Visible&&mawRemembrance.Position==MawMemoryPoint&&
                mawRing!.Visible==(mode==MawChoice.Shelter)&&mawCrossA!.Visible==(mode==MawChoice.Clear)&&
                mawCrossB!.Visible==(mode==MawChoice.Clear)&&mawRemembrance.GetChildren().All(n=>n is not CollisionObject3D),
                "Actual E records only remembrance and selected original art without added reward/collision");
            Need(!Buttons().Any(b=>b.Name=="MawChoiceRemember"),"Actual no repeat claim");
            var saved=Reload();Need(saved.Journey.MawRemembrance==mode&&saved.Journey.NextDeed==3&&saved.Journey.Coins==before.Item1&&saved.Journey.Xp==before.Item2,"Actual saved receipt with original proof");
            MawChoiceBook.Enabled=false;var old=Reload();
            Need(old.Journey.MawRemembrance==mode&&characters.Write(slot,old.Journey,old.Wardrobe),"Actual disabled rewrite preserves remembrance");
            MawChoiceBook.Enabled=true;var back=Reload();
            Need(back.Journey.MawRemembrance==mode&&back.Journey.NextDeed==3&&back.Journey.Coins==saved.Journey.Coins,"Actual archive roundtrip");
            EnterJourney(slot,back.Journey,back.Wardrobe);await Wait(14);Close();await Nima();
            Need(mawRemembrance!.Visible&&mawChoiceRun==null&&j.MawRemembrance==mode,"Actual world rebuild shows only selected remembrance");
            GD.Print($"WORLD51 MAW CHOICE {mode} PASS actual Nima, normal combat and order, native shape movement, chosen aftermath, exact old story and archive");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr("WORLD51 "+stage+" "+e);GetTree().Quit(1);}
        finally{Walk(false);KeyState(Key.Space,false);KeyState(Key.Shift,false);}
    }
}
