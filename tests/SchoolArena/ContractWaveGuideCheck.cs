using Godot;
using System.IO;
using System.Text.Json;
namespace Adventure;

public partial class ContractWaveGuideCheck:Expedition
{
    public override void _Ready()
    {
        string safe=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/contract-wave-guide-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            safe+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated contract wave guide profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckContractWaveGuide();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckContractWaveGuide()
    {
        const int tier=8;string stage="old legal profile";
        bool enabled=OS.GetCmdlineUserArgs().Contains("--contract-wave-guide");
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Contract wave guide: "+why);}
        static float[] V(Vector3 p)=>[p.X,p.Y,p.Z];
        var pressed=new HashSet<Key>();
        void KeyState(Key key,bool active)
        {
            if(active?!pressed.Add(key):!pressed.Remove(key))return;
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=active});
        }
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tap(Key key){KeyState(key,true);await Frames(1);KeyState(key,false);await Frames(4);}
        Button[] Buttons()=>panel==null?[]:panel.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&!b.Disabled).ToArray();
        async Task Click(string text)
        {
            var b=Buttons().Single(x=>x.Text==text);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames(6);
        }
        void Turn(Vector3 p){var d=Flat(p-body.Position);if(d.LengthSquared()>.01f)yaw=Facing(d);}
        async Task Until(Func<bool> ok,int max,string why)
        {for(int n=0;n<max&&!ok();n++)await Frames(1);Need(ok(),why);}
        Foe[] Pack()=>foes.Where(f=>f.ContractKind>=0&&f.Hp>0).OrderBy(f=>f.WorldId).ToArray();
        bool SignalAt(Foe f,Color tone,bool strong)
        {
            var local=Flat(f.A.Pos-body.Position).Rotated(Vector3.Up,-yaw);
            return hud.Signals.Any(s=>s.Tint==tone&&s.Strong==strong&&s.Offset.DistanceTo(new Vector2(local.X,local.Z))<.025f);
        }
        try
        {
            Need(ContractWaveGuideRequested==enabled,"actual opt-in flag and default off");
            // Legal existing post-guardian saved profile. No contract
            // receipts, victim HP or simulated combat clocks are injected.
            string seed=ProjectSettings.GlobalizePath("user://contract-transition-old.json");
            File.WriteAllText(seed,"{\"Route\":1,\"Awakened\":true,\"Level\":60,\"Training\":3,\"OriginStep\":3,\"Pages\":5,\"Realm\":0,\"Cleared\":3,\"Examined\":[true,true,true]}");
            var old=Journey.Load(seed);
            Need(old.Realm==0&&old.Cleared==3&&old.ContractUnlocked(tier)&&old.ContractStep(tier)==0&&old.ContractTier==tier,
                "actual old first post-guardian contract");
            var look=Wardrobe.Starter(1);look.Name="Contract transition QA";
            string slot=characters.Create(old,look)??throw new InvalidOperationException("isolated character slot");
            EnterJourney(slot,old,look);await Frames(16);Close();await Frames(6);
            Need(ContractWaveGuideTarget()==null,"actual ordinary field has no contract wave guide");
            stage="actual F2 ordinary deployment";
            await Tap(Key.F2);Need(Buttons().Any(b=>b.Text=="Deploy   /   Karakura Town"),"actual ordinary F2 deploy button");
            await Click("Deploy   /   Karakura Town");
            await Until(()=>ContractActive&&contractStep==0&&body.IsOnFloor(),90,"actual deployment at original first wave");
            var wave0=Pack();var first=wave0.Single();
            Need(wave0.Length==1&&first.ContractKind==0&&first.Hp==first.Max&&first.Max==ContractHealth(Contracts.Enemy(tier,0),1)&&
                first.Home==ContractSite(tier,0)&&first.Home==new Vector3(-128,0,128),
                "actual full-health original authored first pack and site");
            int hp0=first.Hp;int tokens=j.ContractTokens(0);int kills=j.Kills;
            Need(!Flying&&!AirWalking&&body.IsOnFloor(),"actual original grounded deployment");
            Need(enabled?ContractWaveGuideTarget()==first&&trackedMapGoal is Vector3 firstGoal&&firstGoal.DistanceTo(first.A.Pos)<.3f:ContractWaveGuideTarget()==null,
                "actual original full-health first wave alone owns optional guide");
            stage="actual full-health wave 1 normal combat";
            Need(int.TryParse(j.KeyForArt(1),out int artKey),"actual existing core art binding");
            var key=(Key)((int)Key.Key0+artKey);
            int accepted=0;
            for(int attempts=0;attempts<20&&first.Hp>0;attempts++)
            {
                // The original 12m deployment is within normal 20m art
                // range. If target backs away, follow via genuine input.
                for(int motion=0;motion<240&&first.Hp>0&&
                    (body.Position.DistanceTo(first.A.Pos)>17||!ClearTownPath(body.Position,first.A.Pos));motion++)
                {Turn(first.A.Pos);KeyState(Key.W,true);await Frames(1);}
                KeyState(Key.W,false);await Frames(3);
                if(first.Hp<=0)break;
                Need(body.IsOnFloor()&&body.Position.DistanceTo(first.A.Pos)<20&&ClearTownPath(body.Position,first.A.Pos)&&life>0,
                    "actual grounded clear eligible ordinary art lane");
                if(focus!=first)
                {
                    if(focus!=null)await Tap(Key.Tab);
                    Turn(first.A.Pos);await Tap(Key.Tab);
                    Need(focus==first,"actual Tab selects the deployed contract target");
                }
                await Until(()=>cooldown[0]<=0&&recovery<=0&&dodge<=0&&!guard&&energy>=10,420,
                    "actual real cooldown/resource recovery");
                int before=first.Hp;float sp=energy;Turn(first.A.Pos);await Tap(key);
                for(int n=0;n<55&&first.Hp==before&&first.Hp>0;n++)await Frames(1);
                if(first.Hp<before)
                {
                    accepted++;GD.Print($"CONTRACT TRANSITION actual accepted art HP {before}->{first.Hp} SP {sp:F2}->{energy:F2} at={body.Position}");
                }
                else GD.Print($"CONTRACT TRANSITION actual unaccepted/missed cast HP={before}, retry natural cooldown");
            }
            Need(first.Hp<=0&&accepted>0,"actual full-health first ordinary foe defeated via genuine input");
            await Until(()=>ContractActive&&contractStep==1&&j.ContractStep(tier)==1,100,"actual original paid checkpoint and automatic wave 2");
            var pack=Pack();var target=foes.Find(f=>f.ContractKind>=0&&f.Hp>0);
            Need(target!=null&&pack.Select(f=>f.ContractKind).SequenceEqual(Contracts.Get(tier).Wave(1))&&
                pack.All(f=>f.Hp==f.Max&&f.Home.DistanceTo(ContractSite(tier,1))<4)&&
                ContractSite(tier,1)==new Vector3(0,0,128)&&!contractChoicePending&&j.ContractTokens(0)==tokens&&j.Kills==kills,
                "actual next original wave, no final token or unrelated story credit");
            var site=ContractSite(tier,1);var point=target!.A.Pos;
            float actualGap=Flat(point-body.Position).Length(),tagRange=target.A.Tag.VisibilityRangeEnd;
            Need(actualGap>50&&actualGap>tagRange&&townPin==null,
                $"actual new wave out of ordinary Q/name tag range gap={actualGap} tag={tagRange}");
            stage="actual active checkpoint HUD and next-wave authority";
            Need(hud.QuestTitle.Contains("Last train out")&&hud.Objective.Contains("Wave 2 / 3")&&
                hud.Objective.Contains(FoeName(target))&&hud.Objective.Contains(BearingTo(target.A.Pos)),
                "actual existing wave HUD bearing and title preserved");
            void ActualGuide()
            {
                if(enabled)
                {
                    Need(ContractWaveGuideTarget()==target&&CurrentContractHudTarget()==target&&
                        trackedMapGoal==target.A.Pos&&trackedMapName==ContractWaveGuideName(target)&&
                        IsInstanceValid(storyMarker)&&storyMarker!.Visible&&storyMarker.VisibilityRangeEnd==ContractWaveMarkerRange&&
                        Flat(storyMarker.Position-target.A.Pos).Length()<.025f,
                        "actual same live wave target, resolved map and visible 3D gold marker x/z/range");
                }
                else Need(ContractWaveGuideTarget()==null&&trackedMapGoal==null&&
                    (!IsInstanceValid(storyMarker)||!storyMarker!.Visible),
                    "actual old default-off missing map/3D wave objective unchanged");
            }
            void ActualMap(bool manual)
            {
                Need(panel?.Name=="KarakuraMap","actual live Z map");
                var marker=panel!.FindChild("TrackedObjectiveMapMarker",true,false) as Control;
                var caption=panel.FindChild("TrackedObjectiveMapCaption",true,false) as Label;
                var hint=panel.FindChild("MapHeaderHint",true,false) as Label;
                if(enabled)
                {
                    Need(marker!=null&&marker.GetMeta("world_goal").AsVector3().DistanceTo(target.A.Pos)<.025f&&
                        caption!=null&&caption.Text.Contains(ContractWaveGuideName(target))&&hint!=null&&hint.Text.Contains("Gold wave")&&
                        (!manual||hint.Text.Contains("Green pin")),"actual map gold marker world_goal and visible wave caption coexist with explicit pin");
                }
                else Need(marker==null&&caption==null,"actual old Z map still has no wave objective");
            }
            ActualGuide();
            string hudTitle=hud.QuestTitle,hudObjective=hud.Objective;
            KeyState(Key.Q,true);await Frames(6);
            Need(hud.Sensing&&SignalAt(target,enabled?ContractWaveGuideGold:new Color("ff886d"),enabled)&&
                foes.Any(f=>f.ContractKind<0&&f!=practice&&f.Hp>0&&!Friendly(f)&&SignalAt(f,new("ff886d"),false)),
                "actual Q exact live next-wave target distinct gold only when enabled, ambient hostile stays generic red");
            if(enabled)Need(!SignalAt(target,new("ff886d"),false),"actual guided target not duplicated as generic red");
            int normalSignals=hud.Signals.Count(s=>s.Tint==new Color("ff886d")&&!s.Strong);
            KeyState(Key.Q,false);await Frames(4);
            stage="actual Z current wave and unrelated pin";
            await Tap(Key.Z);ActualMap(false);
            await Click("Field sites");ActualMap(false);
            await Click("Central map");ActualMap(false);
            Need(Buttons().Any(b=>b.Text=="1    Nao  /  Crossing"),"actual ordinary destinations remain");
            await Click("1    Nao  /  Crossing");
            Need(townPin?.Point==mentorPos&&contractStep==1&&j.ContractStep(tier)==1,
                "actual unrelated destination and old wave/checkpoint unaffected");
            ActualGuide();
            KeyState(Key.Q,true);await Frames(5);
            var manual=Flat(mentorPos-body.Position).Rotated(Vector3.Up,-yaw);
            Need(hud.Sensing&&hud.Signals.Any(s=>s.Tint==new Color("96ffac")&&s.Strong&&
                s.Offset.DistanceTo(new Vector2(manual.X,manual.Z))<.025f)&&
                SignalAt(target,enabled?ContractWaveGuideGold:new Color("ff886d"),enabled),
                "actual green manual pin and exact current wave Q cue coexist");
            KeyState(Key.Q,false);await Frames(4);
            await Tap(Key.Z);ActualMap(true);
            await Click("Field sites");ActualMap(true);
            await Click("Esc    Return");
            Need(panel==null&&townPin?.Point==mentorPos,"actual map close preserves unrelated pin");
            stage="actual F2 map action and original leave checkpoint";
            await Tap(Key.F2);
            var actions=Buttons().Select(b=>b.Text).ToArray();
            Need(actions.Contains("Return to the hunt")&&actions.Contains("Leave hunt   ·   Keep cleared waves")&&
                actions.Contains("Show current wave on map")==enabled,
                "actual active F2 optional locate action and original controls");
            if(enabled)
            {
                await Click("Show current wave on map");ActualMap(true);
                Need(townPin?.Point==mentorPos&&j.ContractStep(tier)==1&&contractStep==1,
                    "actual F2 locate only opens map, not teleport or pin or reward");
                await Click("Esc    Return");await Tap(Key.F2);
            }
            await Click("Leave hunt   ·   Keep cleared waves");
            Need(!ContractActive&&ContractWaveGuideTarget()==null&&CurrentContractHudTarget()==null&&
                j.ContractStep(tier)==1&&j.ContractTokens(0)==tokens&&j.Kills==kills&&townPin?.Point==mentorPos,
                "original leave preserves exactly paid checkpoint/unrelated pin and removes guide");
            Need(trackedMapGoal==mentorPos&&trackedMapName=="Map pin"&&IsInstanceValid(storyMarker)&&
                storyMarker!.VisibilityRangeEnd==85f,"actual ordinary pin marker regained old range and no lingering wave target");
            var archive=characters.List(()=>Wardrobe.Starter(1)).Single(s=>s.Path==slot);
            Need(archive.Journey.ContractStep(tier)==1&&archive.Journey.ContractTokens(0)==tokens,
                "actual isolated original checkpoint on disk");
            stage="actual original checkpoint reload";
            EnterJourney(slot,archive.Journey,archive.Wardrobe);await Frames(16);Close();await Frames(5);
            Need(!ContractActive&&ContractWaveGuideTarget()==null&&j.ContractStep(tier)==1&&j.ContractTokens(0)==tokens&&
                townPin==null,"actual reload preserves paid checkpoint only, no stale active guide or pin");
            await Tap(Key.F2);
            Need(Buttons().Any(b=>b.Text=="Resume at wave 2   /   Karakura Town")&&
                !Buttons().Any(b=>b.Text=="Show current wave on map"),
                "actual inactive saved checkpoint resume still original and no ghost wave locate");
            GD.Print($"WORLD55 CONTRACT WAVE GUIDE {(enabled?"ON":"OFF")} PASS genuine full HP {hp0} first wave accepted casts={accepted}, next wave gap={actualGap:F1}m, actual Q/Z/F2 + 3D guide, unrelated pin, leave/reload original paid checkpoint no extra token.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr("WORLD55 "+stage+" "+e);GetTree().Quit(1);}
        finally{foreach(var key in pressed.ToArray())KeyState(key,false);}
    }
}
