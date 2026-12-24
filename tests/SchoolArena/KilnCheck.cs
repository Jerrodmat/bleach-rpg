using Godot;
using System.IO;

namespace Adventure;

public partial class KilnCheck:Expedition
{
    public override void _Ready()
    {
        var safe=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/kiln-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://"))
            .StartsWith(safe+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {GD.PrintErr("Use isolated kiln-test profile.");SetPhysicsProcess(false);GetTree().Quit(1);return;}
        base._Ready();Callable.From(()=>{_=CheckKiln();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckKiln()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("Kiln · "+why);}
        // Prepare the existing commission through its actual progression methods.
        // No serialization shortcut. The final claim and live V/V are player actions.
        static Journey Ready()
        {
            var q=Journey.Begin(5);
            q.AcceptOpening();q.FinishOpeningFight();q.ReadStory(0,true);
            q.OriginHit(1,1,false,false,3);q.OriginHit(2,1,false,false,3);q.OriginHit(0,1,true,false,3);
            q.FinishOpeningFight();q.CrossOpening();q.ReadStory(1);
            Need(q.BeginArrancarQuest()&&q.RecordArrancarHit(1,false,false,false,8,new())&&
                q.RecordArrancarHit(0,false,true,false,2,new())&&q.ClaimArrancarQuest(),"first commission");
            for(int r=0;r<3;r++)
            {
                q.Travel(r);q.Investigate();for(int i=0;i<4;i++)q.Defeat();q.Defeat(true);
            }
            Need(q.BeginArrancarQuest(),"second commission");
            foreach(var (aspect,id) in new[]{(ArrancarAspect.Halcon,0),(ArrancarAspect.Escorpion,1),(ArrancarAspect.Toro,2)})
            {
                var first=new ReleaseState();first.Land(true,false,false,false);
                Need(q.EquipAspect(aspect)&&first.Start(q)&&q.RecordArrancarHit(id,id==0,false,false,2,first),"signature "+aspect);
            }
            Need(q.ArrancarQuestReady&&q.Realm==2&&!q.SegundaEtapa,"ready, unclaimed");
            return q;
        }
        var held=new HashSet<Key>();
        void KeyDown(Key key,bool down)
        {
            if(down?!held.Add(key):!held.Remove(key))return;
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=down});
        }
        void Stop(){foreach(var key in held.ToArray())KeyDown(key,false);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Tap(Key key){KeyDown(key,true);await Frames(1);KeyDown(key,false);await Frames();}
        Godot.Button[] Actions()=>panel!.FindChildren("*","Button",true,false).OfType<Godot.Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&!b.Disabled).ToArray();
        bool Has(string prefix)=>Actions().Any(b=>b.Text.StartsWith(prefix,StringComparison.Ordinal));
        async Task Click(string prefix)
        {
            Need(panel!=null,"menu missing · "+prefix);
            var buttons=Actions().Where(b=>b.Text.StartsWith(prefix,StringComparison.Ordinal)||b.Name.ToString()==prefix).ToArray();
            Need(buttons.Length==1,"button "+prefix+" among "+string.Join(", ",Actions().Select(b=>b.Text)));
            buttons[0].EmitSignal(Godot.Button.SignalName.Pressed);await Frames(6);
        }
        Journey Saved(string slot)=>ExistingCharacters().Single(s=>s.Path==slot).Journey;
        async Task LoadSlot(string slot)
        {
            var data=ExistingCharacters().Single(s=>s.Path==slot);
            EnterJourney(slot,data.Journey,data.Wardrobe);Close();
            foreach(var f in foes){f.Hp=0;f.Respawn=10000;ClearWarning(f);f.A.Root.Hide();}
            await Frames(12);
        }
        // Only long approaches are staged. No teleport to either observation.
        async Task Stage(Vector3 point)
        {
            Stop();Close();ResetFlow();ResetReiatsu();guard=false;recovery=0;
            world.Stream(point,Vector3.Zero);
            body.Position=point+Vector3.Up*.2f;body.Velocity=Vector3.Zero;
            body.ResetPhysicsInterpolation();await Frames(18);
            Need(body.IsOnFloor()&&Near(point),"staged ground "+point+" got "+body.Position);
        }
        async Task Tavi()
        {
            Need(Prompt()=="E Speak with Tavi","Tavi prompt "+Prompt());
            await Tap(Key.E);Need(panel!=null,"Tavi menu");
        }
        async Task Rise(float target)
        {
            await Tap(Key.F);Need(Flying,"F takeoff");
            KeyDown(Key.Space,true);
            for(int n=0;n<450&&body.Position.Y<target;n++)await Frames(1);
            KeyDown(Key.Space,false);await Frames(30);
            Need(Flying&&MathF.Abs(body.Position.Y-target)<2,"hover height "+body.Position.Y);
        }
        async Task Approach(Vector3 to,float stop)
        {
            for(int i=0;i<1600&&Flat(to-body.Position).Length()>stop;i++)
            {
                yaw=Facing(Flat(to-body.Position));KeyDown(Key.W,true);await Frames(1);
            }
            KeyDown(Key.W,false);await Frames(25);
            Need(Flat(to-body.Position).Length()<stop+1,"physical approach "+to+" got "+body.Position);
        }
        async Task GateApproach()
        {
            var origin=ChroniclePoint(SpiritChronicle.All[7],0);
            await Stage(origin);Need(origin.DistanceTo(KilnSlab)>40,"start at Pale Bell intersection");
            await Rise(5);await Approach(KilnSlab,2.2f);
            Need(!KilnAtSlab&&Flying,"air cannot press the tile");
            await Tap(Key.F);
            for(int n=0;n<350&&!body.IsOnFloor();n++)await Frames(1);
            await Frames(12);
            Need(KilnAtSlab,"landed on gate apron "+body.Position);
        }
        async Task Finish()
        {
            Stop();SetPhysicsProcess(false);
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            await ToSignal(GetTree().CreateTimer(.3),SceneTreeTimer.SignalName.Timeout);
            audio.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(audio),"retire test audio");
            GetTree().Quit();
        }
        try
        {
            var look=Wardrobe.Starter(5);look.Name="Kiln QA";
            string slot=characters.Create(Ready(),look)??throw new InvalidOperationException("isolated character");
            var approach=KilnShop+Vector3.Back*2;
            await LoadSlot(slot);await Stage(approach);await Tavi();
            await Click("Close both pipes");Need(!j.Settled(5),"incorrect repair");
            await Click("Open only the upper pipe");
            Need(j.Settled(5)&&j.SupplyPacked&&j.PackedSupply==FieldSupply.For(5)&&!j.KilnAvailable&&!Has(KilnTitle),
                "real repair preserves native item, no unclaimed-form access");
            Close();await Tap(Key.M);await Click("MaskCommissionButton");await Click("Claim Segunda Etapa");
            Need(j.SegundaEtapa&&j.KilnAvailable&&release.Charge==100,"existing M claim supplies the only charge");
            var economy=(j.Level,j.Xp,j.Coins,j.SettlementCount,j.SupplyPacked,j.PackedSupply,j.Aspect,j.Memories,j.Cleared);
            await Tavi();Need(Has(KilnTitle)==KilnRequested,"opt-in");
            if(!KilnRequested)
            {
                Need(kilnArt==null&&!File.ReadAllText(slot).Contains("KilnMark"),"off means no new archive member or art");
                GD.Print("KILN OFF PASS");await Finish();return;
            }
            Close();await Tap(Key.V);Need(Released&&!release.Segunda,"actual first release");
            await Tavi();await Click(KilnTitle);Need(!Has("Lift the impression"),"first form rejected");
            await Click("Return to the field");await Tap(Key.V);
            Need(release.Segunda&&release.Charge==0,"second V");
            await Tavi();await Click(KilnTitle);await Click("Lift the impression");
            Need(Saved(slot).Kiln==KilnStage.Impression&&townPin?.Point==KilnSlab&&release.Active&&release.Segunda&&release.Charge==0,
                "impression retained without changing release");
            await LoadSlot(slot);Need(!Released&&j.Kiln==KilnStage.Impression,"after release and reload");
            await Tap(Key.I);await Click("Settlements");await Click(KilnTitle);
            Need(townPin?.Point==KilnSlab,"district tracker");
            await GateApproach();Need(Prompt()=="E Compare the impression","tile E");
            await Tap(Key.E);await Click("Press the clay");
            Need(Saved(slot).Kiln==KilnStage.Foot&&townPin?.Point==KilnHigh,"tile proof saved");
            await Tap(Key.E);Need(panel==null&&j.Kiln==KilnStage.Foot,"no ground shortcut");
            await Rise(12.5f);Need(!KilnHover,"wrong horizontal position");
            await Approach(KilnHigh,1.6f);Need(KilnHover&&Prompt()=="E Read the reverse seal","actual settled hover "+body.Position);
            byte[] pending=File.ReadAllBytes(slot);
            await Tap(Key.E);await Click("A whole three-tooth comb");
            Need(j.Kiln==KilnStage.Foot&&panel!=null&&pending.SequenceEqual(File.ReadAllBytes(slot)),"wrong reading no save");
            combatUntil=time+1;await Click("A comb missing");
            Need(j.Kiln==KilnStage.Foot&&panel==null&&pending.SequenceEqual(File.ReadAllBytes(slot)),"combat during stale menu");
            combatUntil=0;await Tap(Key.E);await Click("A comb missing");
            Need(Saved(slot).Kiln==KilnStage.Read&&townPin?.Point==KilnShop,"read over actual arch");
            string alternate=characters.Create(Saved(slot),look)??throw new InvalidOperationException("second outcome");
            foreach(var ending in new[]{KilnStage.Workshop,KilnStage.Beacon})
            {
                string file=ending==KilnStage.Workshop?slot:alternate;
                await LoadSlot(file);await Stage(approach);await Tavi();await Click(KilnTitle);
                string answer=ending==KilnStage.Workshop?"Open Ila":"Fire the beacon";
                byte[] before=File.ReadAllBytes(file);
                body.Position+=Vector3.Right*7;await Click(answer);
                Need(j.Kiln==KilnStage.Read&&before.SequenceEqual(File.ReadAllBytes(file)),"stale keeper range refused");
                await Approach(approach,.7f);await Tavi();await Click(KilnTitle);await Click(answer);
                Need(Saved(file).Kiln==ending&&townPin?.Point==KilnIla(ending),"chose "+ending);
                await LoadSlot(file);await Stage(approach);await Tavi();await Click(KilnTitle);
                Need(!Has("Open Ila")&&!Has("Fire the beacon"),"keeper remembers the choice");
                await Click(KilnTitle);
                Need(townPin?.Point==KilnIla(ending),"persistent home pin");
                if(ending==KilnStage.Workshop)await Approach(KilnIla(ending),1.75f);else await GateApproach();
                Need(kilnArt?.Name.ToString()=="Kiln"+ending&&kilnArt.GetNodeOrNull<MeshInstance3D>("Enamel")?.Mesh.GetSurfaceCount()==1&&
                    kilnIla?.Pos==KilnIla(ending)&&kilnIla.Root.IsVisibleInTree()&&Prompt()=="E Speak with Ila","visible installation and resident "+ending);
                byte[] final=File.ReadAllBytes(file);
                await Tap(Key.E);Need(panel!=null&&Has("Return to the field"),"speak with Ila");await Click("Return to the field");
                Need(final.SequenceEqual(File.ReadAllBytes(file))&&!j.FireKiln(KilnStage.Workshop)&&!j.FireKiln(KilnStage.Beacon),"no repeat firing");
                Online=true;try{Need(!KilnLive&&KilnPrompt()=="","local admission guard");}finally{Online=false;}
                Need(economy==(j.Level,j.Xp,j.Coins,j.SettlementCount,j.SupplyPacked,j.PackedSupply,j.Aspect,j.Memories,j.Cleared)&&
                    j.SegundaEtapa&&j.RealmVisitStep(2)==0&&j.ChronicleStage(7)==0,"no payout, counterfeit progress or supply consumption");
                GD.Print("KILN BRANCH PASS · "+ending);
            }
            GD.Print("KILN PASS · Tavi repair, M claim, V/V, flight, grounded and airborne evidence, exclusive homes and reload");
            await Finish();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
        finally{Stop();}
    }
}
