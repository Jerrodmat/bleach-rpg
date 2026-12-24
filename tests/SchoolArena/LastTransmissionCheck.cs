using Godot;
using System.IO;
namespace Adventure;
public partial class LastTransmissionCheck:Expedition
{
    public override void _Ready()
    {
        string safe=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/last-transmission-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            safe+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated last transmission QA profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();Callable.From(()=>{_=CheckLastTransmission();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckLastTransmission()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        bool enabled=LastTransmissionBook.Enabled,hill=!OS.GetCmdlineUserArgs().Contains("--freight"),walking=false;
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed});
        static void Tap(Key key){KeyState(key,true);KeyState(key,false);}
        void Walk(bool yes){if(walking==yes)return;walking=yes;KeyState(Key.W,yes);}
        void Turn(Vector3 p){var d=Flat(p-body.Position);if(d.LengthSquared()>.01f)yaw=Facing(d);}
        async Task Wait(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int n,string why){for(int i=0;i<n&&!done();i++)await Wait(1);Need(done(),why);}
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()).ToArray();
        async Task Click(string name)
        {
            var b=Buttons().Single(b=>b.Name.ToString()==name);
            Need(!b.Disabled,"Actual available button "+name);b.EmitSignal(Godot.Button.SignalName.Pressed);await Wait();
        }
        async Task Stage(Vector3 pos,string why)
        {
            Walk(false);Close();if(focus!=null)Tap(Key.Tab);
            Need(!Flying&&!MovementCombat&&!foes.Exists(f=>f.Hp>0&&Engaged(f)),"No relocation during combat/flight");
            world.Stream(pos,Vector3.Zero);body.Position=pos+Vector3.Up*.22f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            await Wait(16);Need(body.IsOnFloor(),"Actual existing grounded approach "+why);
            GD.Print("TRANSMISSION navigation-only "+why+" "+body.Position);
        }
        async Task WalkTo(Vector3 p,float close=.7f,int limit=900)
        {
            for(int i=0;i<limit&&Flat(body.Position-p).Length()>close;i++){Turn(p);Walk(true);await Wait(1);}
            Walk(false);await Wait(9);Need(Flat(body.Position-p).Length()<close+.7f&&body.IsOnFloor(),"Actual W reaches "+p+" at "+body.Position);
        }
        async Task Site(Vector3 p,string why)
        {
            await Stage(p+Vector3.Back*5,"actual south approach "+why);
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
            {
                var point=p+new Vector3(x,0,z);
                using var ray=PhysicsRayQueryParameters3D.Create(point+Vector3.Up*2,point-Vector3.Up,1,[body.GetRid()]);
                using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
                Need(hit.Count>0&&hit["collider"].AsGodotObject() is StaticBody3D&&Mathf.Abs(hit["position"].AsVector3().Y)<.035f,
                    "Actual existing native level floor "+point);
            }
            await WalkTo(p+Vector3.Back*1.2f,.5f);
            Need(Near(p)&&!InDanger(body.Position)&&ClearTownPath(body.Position,p)&&TransmissionGround,"Actual 9 rays and grounded clear physical path "+why);
            GD.Print("TRANSMISSION actual floor/approach "+why+" "+body.Position);
        }
        string stage="legacy";
        try
        {
            string path=ProjectSettings.GlobalizePath("user://last-transmission-legacy.json");
            File.WriteAllText(path,"{\"Route\":1,\"Realm\":0,\"Cleared\":3,\"Awakened\":true,\"Level\":8,\"Training\":3,\"OriginStep\":3,\"Pages\":4,\"Coins\":80,\"Xp\":37,\"DistrictDeeds\":7,\"RepairedPosts\":2,\"Provisioned\":true,\"MovementXp\":100}");
            var legacy=Journey.Load(path);
            Need(legacy.Route==1&&legacy.Realm==0&&legacy.LastTransmissionAvailable&&legacy.LastTransmission==TransmissionStage.Offered&&
                legacy.NextDeed==3&&legacy.SettlementCount==1&&legacy.SupplyPacked&&legacy.SupplyOrigin==1&&legacy.StoryChapter==4&&
                legacy.Coins==80&&legacy.Xp==37,"Actual compatible old rescued profile and existing one supply");
            var appearance=Wardrobe.Starter(1);appearance.Name="Last transmission QA";
            string slot=characters.Create(legacy,appearance)??throw new InvalidOperationException("Isolated archive");
            CharacterArchive<Wardrobe>.Slot Reload()=>characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==slot);
            EnterJourney(slot,legacy,appearance);await Wait(14);Close();
            var stats=(j.Cleared,j.StoryChapter,j.Coins,j.Xp,j.Kills,j.Level,j.NextDeed,j.SettlementCount);
            stage="Mio physical E";
            await Stage(Center(District.Haven)+Vector3.Back*6,"original Iris garden");
            for(int i=0;i<240&&NearFieldSite()!=2;i++){Turn(keeper.Pos);Walk(true);await Wait(1);}
            Walk(false);await Wait(9);Need(NearFieldSite()==2&&Prompt()=="E Speak with Mio"&&body.IsOnFloor(),"Actual original Mio E prompt");
            Tap(Key.E);await Wait();
            Need(Buttons().Any(b=>b.Name=="LastTransmissionOffer")==enabled,"Actual optional offer respects flag");
            Need(j.NextDeed==3&&j.SupplyPacked&&stats==(j.Cleared,j.StoryChapter,j.Coins,j.Xp,j.Kills,j.Level,j.NextDeed,j.SettlementCount),"Original completed story untouched");
            if(!enabled)
            {
                Need(!j.ChooseTransmission(hill)&&!IsInstanceValid(transmissionCache),"Default off no added cache/receipt");
                GD.Print("WORLD49 LAST TRANSMISSION DEFAULT-OFF PASS actual original Mio and old archive");
                GetTree().Quit();return;
            }
            await Click("LastTransmissionOffer");Need(panel?.Name=="LastTransmission","Actual epilogue choice ledger");
            foreach(var size in new[]{new Vector2(1280,720),new Vector2(820,620)})
            {
                panel!.Size=size;await Wait(7);
                var scroll=panel.FindChild("LedgerScroll",true,false) as ScrollContainer;
                Need(scroll!=null&&scroll.HorizontalScrollMode==ScrollContainer.ScrollMode.Disabled,"Actual responsive ledger");
                foreach(var name in new[]{"TransmissionHill","TransmissionFreight"})
                {
                    var b=Buttons().Single(x=>x.Name==name);var r=b.GetGlobalRect();
                    Need(r.Position.X>=scroll!.GetGlobalRect().Position.X&&r.End.X<=scroll.GetGlobalRect().End.X+1&&
                        b.GetThemeFont("font").GetStringSize(b.Text,fontSize:b.GetThemeFontSize("font_size")).X<=b.Size.X-8,"Actual readable branch control");
                }
            }
            await Click(hill?"TransmissionHill":"TransmissionFreight");
            Need(LastTransmissionBook.Listening(j.LastTransmission)&&LastTransmissionBook.Hill(j.LastTransmission)==hill&&
                townPin?.Point==TransmissionReceiver&&!j.ChooseTransmission(!hill),"Actual committed choice and receiver pin");
            stage="actual receiver Q";
            await Stage(TransmissionReceiver+Vector3.Back*9,"outside original radio receiver");
            KeyState(Key.Q,true);await Wait(95);KeyState(Key.Q,false);await Wait(3);
            Need(LastTransmissionBook.Listening(j.LastTransmission)&&transmissionListen.Held==0,"Actual remote Q cannot progress");
            await WalkTo(TransmissionReceiver,.65f);
            Need(body.Position.DistanceTo(TransmissionReceiver)<2.4f&&TransmissionQuiet,"Actual original receiver physical approach");
            KeyState(Key.Q,true);await Wait(37);Need(transmissionListen.Held>.2f&&LastTransmissionBook.Listening(j.LastTransmission),"Real incomplete sensed hold");
            KeyState(Key.Q,false);await Wait(3);Need(transmissionListen.Held==0,"Actual Q release resets");
            // Real flight toggle and ascend, hovering at receiver may not
            // accumulate proof even while Q is held over the old site.
            Tap(Key.F);KeyState(Key.Space,true);await Until(()=>Flying&&body.Position.Y>2.7f,180,"Actual flight above receiver");
            KeyState(Key.Space,false);KeyState(Key.Q,true);await Wait(95);KeyState(Key.Q,false);await Wait(3);
            Need(Flying&&LastTransmissionBook.Listening(j.LastTransmission)&&transmissionListen.Held==0,"Actual airborne Q rejected");
            KeyState(Key.Ctrl,true);await Until(()=>body.IsOnFloor()&&!Flying,240,"Actual grounded landing");
            KeyState(Key.Ctrl,false);await Wait(10);
            await WalkTo(TransmissionReceiver,.65f);
            KeyState(Key.Q,true);await Until(()=>LastTransmissionBook.Delivering(j.LastTransmission),120,"Actual continuous grounded Q completion");
            KeyState(Key.Q,false);await Wait(4);
            Need(townPin?.Point==TransmissionPoint&&Reload().Journey.LastTransmission==j.LastTransmission,"Actual receiver proof saved chosen physical pin");
            stage="actual both candidate floors and selected charter";
            var chosen=hill?TransmissionHill:TransmissionFreight;var other=hill?TransmissionFreight:TransmissionHill;
            await Site(other,"unchosen "+other);Need(!TransmissionNearCache&&Prompt()!="E Deliver the supply charter","Other location cannot open");
            Tap(Key.E);await Wait(3);Close();Need(LastTransmissionBook.Delivering(j.LastTransmission),"Wrong site E does not deliver");
            await Site(chosen,"chosen "+chosen);
            Need(TransmissionCacheHere&&Prompt()=="E Deliver the supply charter"&&transmissionCache!.Visible&&transmissionCache.Position==chosen,"Actual exact chosen visible cache");
            Tap(Key.E);await Wait(4);Need(LastTransmissionBook.Open(j.LastTransmission)&&j.SupplyPacked&&j.SupplyOrigin==1,"Actual E delivers only, old supply unchanged");
            Tap(Key.E);await Wait(4);Need(panel?.Name=="TransmissionCache"&&!Buttons().Any(b=>b.Name.ToString().StartsWith("TransmissionPack")),"Actual occupied slot cannot stack/replace");
            Close();await Wait(4);
            stage="existing actual earned supply consumption";
            var danger=Center(District.Danger);
            await Stage(danger+Vector3.Back*14.3f,"outside original freight yard combat");
            await WalkTo(danger+Vector3.Back*4.5f,.7f);Need(InDanger(body.Position)&&j.SupplyPacked,"Actual live combat field entry");
            float full=life;await Until(()=>!j.SupplyPacked||life<=0,2200,"Actual natural hostile hits consume existing one charge");
            Need(life>0&&!j.SupplyPacked&&life<full&&combatUntil>time,"Actual existing half-HP combat use");
            GD.Print($"TRANSMISSION genuine field injury and spent original charge HP {full:F3}->{life:F3}");
            await WalkTo(danger+Vector3.Back*20,.8f,600);
            Need(!InDanger(body.Position),"Actual retreat from existing guards");
            await Until(()=>!MovementCombat&&!foes.Exists(f=>f.Hp>0&&Engaged(f)),300,"Actual natural combat disengagement");
            stage="actual chosen refill";
            if(hill)await Site(chosen,"return to chosen hill");
            else await WalkTo(chosen+Vector3.Back*1.2f,.55f);
            Need(TransmissionCacheHere&&Prompt()=="E Supply cache","Actual safe selected refill E");
            Tap(Key.E);await Wait(4);
            Need(Buttons().Any(b=>b.Name=="TransmissionPack1")&&Buttons().Any(b=>b.Name=="TransmissionPack2")&&
                !Buttons().Any(b=>b.Name=="TransmissionPack3"),"Actual only native/previously earned recipes");
            await Click("TransmissionPack2");
            Need(j.SupplyPacked&&j.SupplyOrigin==2&&j.PackedSupply.Spirit==45&&stats==
                (j.Cleared,j.StoryChapter,j.Coins,j.Xp,j.Kills,j.Level,j.NextDeed,j.SettlementCount),"Actual old recipe single refill, unchanged reward and story");
            var receipt=Reload();Need(receipt.Journey.LastTransmission==j.LastTransmission&&receipt.Journey.SupplyPacked&&receipt.Journey.SupplyOrigin==2,"Actual chosen receipt archive");
            LastTransmissionBook.Enabled=false;var old=Reload();Need(!old.Journey.PackTransmissionSupply(hill,1)&&characters.Write(slot,old.Journey,old.Wardrobe),"Actual disabled rewrite preserves old choices");
            LastTransmissionBook.Enabled=true;var re=Reload();
            Need(re.Journey.LastTransmission==receipt.Journey.LastTransmission&&re.Journey.SupplyOrigin==2&&re.Journey.NextDeed==3,"Actual archive roundtrip");
            EnterJourney(slot,re.Journey,re.Wardrobe);await Wait(14);Close();await Site(chosen,"rebuild selected cache");
            Need(TransmissionCacheHere&&transmissionCache!.Visible&&j.SupplyPacked&&transmissionCache.Position==chosen,"Actual rebuild keeps only chosen cache");
            GD.Print($"WORLD49 LAST TRANSMISSION {(hill?"HILL":"FREIGHT")} PASS actual Mio/J/Q interruptions/air and both native floor paths, genuine combat use, exact refill and archive");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr("WORLD49 "+stage+" "+e);GetTree().Quit(1);}
        finally{Walk(false);KeyState(Key.Q,false);KeyState(Key.Space,false);KeyState(Key.Ctrl,false);}
    }
}
