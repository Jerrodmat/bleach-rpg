using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class OriginEquipmentSetCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/origin-equipment-set-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated origin-equipment-set-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckOriginEquipmentSets();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckOriginEquipmentSets()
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
        async Task Click(Func<Button,bool> match)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion()&&!n.Disabled&&match(n));
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        async Task GroundAt(Vector3 point)
        {
            Close();ResetFlow();ResetReiatsu();time+=8;guard=false;ward=recovery=dodge=dash=0;
            world.Stream(point,Vector3.Zero);body.Position=point+Vector3.Up*.22f;body.ResetPhysicsInterpolation();
            for(int i=0;i<12;i++){await Frames(1);body.Velocity=Vector3.Down*4;body.MoveAndSlide();}
            body.Velocity=Vector3.Zero;
            foreach(var f in foes){f.Hp=0;f.A.Root.Hide();ClearWarning(f);}
            Need(body.IsOnFloor()&&!InFlight&&!Flying,"Actual grounded safe lane");
            UpdateHud();
        }
        async Task Safe()=>await GroundAt(mentorPos+Vector3.Back*1.3f);
        async Task Ledger()
        {
            await Press(Key.J);Need(panel?.Name=="JourneyOverview","Actual J");
            await Click(b=>b.Text.Contains("Battle sets"));Need(panel?.Name=="BattleSets","Actual battle sets");
        }
        async Task Record(int index,bool origin)
        {
            var expected=j.CurrentBattleSet(origin);
            await Click(b=>b.Name==(origin?"RecordBattleSetOrigin":"RecordBattleSet")+index);
            // The immediately remounted ledger can receive Godot's temporary
            // sibling name while its prior same-name instance is queued free.
            // Verify the live actual inscription card and saved choice instead.
            var stored=j.SavedBattleSet(index-1);
            var archived=ExistingCharacters().Single(s=>s.Path==characterPath).Journey.SavedBattleSet(index-1);
            GD.Print($"ORIGIN EQUIPMENT RECORD {index} include={origin} panel={panel?.Name} live={stored?.OriginGear} archived={archived?.OriginGear}");
            Need(panel!=null&&stored!=null&&archived!=null&&stored.OriginGear==expected.OriginGear&&
                archived.OriginGear==expected.OriginGear&&Journey.BattleSetChanges(expected,stored).Length==0&&
                Journey.BattleSetChanges(expected,archived).Length==0,"Actual record persists exact current kit and explicit equipment choice");
            Need(Find<PanelContainer>("BattleSetCard"+index)!=null&&Find<Label>("BattleSetMatch"+index).GetMeta("changes").AsInt32()==0,
                "Actual remounted visible inscription card matches recorded kit");
        }
        async Task Equip(int index,string side)
        {
            await Click(b=>b.Name=="EquipBattleSet"+index+side);
            Need(panel==null,"Actual explicit kit equip closes ledger");
        }
        async Task Layout(int width,int height)
        {
            panel!.Size=new(width,height);await Frames(8);
            var scroll=Find<ScrollContainer>("LedgerScroll");var area=scroll.GetGlobalRect();
            var grid=Find<GridContainer>("LedgerColumns");
            Need(grid.Columns==(width>=1000?2:1),"Actual responsive equipment kit grid");
            foreach(int slot in new[]{1,2,3})
            {
                var b=Find<Button>("RecordBattleSetOrigin"+slot);var rect=b.GetGlobalRect();
                Need(rect.Position.X>=area.Position.X-.5f&&rect.End.X<=area.End.X+.5f&&b.Size.Y>=42&&
                    b.GetThemeFont("font").GetStringSize(b.Text,fontSize:b.GetThemeFontSize("font_size")).X<=b.Size.X-8,
                    "Actual explicit opt-in action fits width without clipping");
            }
            GD.Print($"ORIGIN EQUIPMENT SET {width}x{height} columns {grid.Columns}");
        }
        async Task<string> Load(string suffix,string seed,int route)
        {
            string file=ProjectSettings.GlobalizePath("user://origin-equipment-"+suffix+".json");
            File.WriteAllText(file,seed);
            var next=Journey.Load(file);Need(next.Route==route&&next.CanCaptureOriginGear&&next.CanManageBattleSets,"Legal isolated profile "+suffix);
            var look=Wardrobe.Starter(route);look.Name="Gear Set "+suffix;
            string path=characters.Create(next,look)??throw new InvalidOperationException("Isolated character");
            EnterJourney(path,next,look);await Frames();await Safe();return path;
        }
        async Task FullbringChoice(Keepsake gear)
        {
            await Press(Key.M);
            await Click(b=>b.Text.StartsWith(Journey.KeepsakeName(gear),StringComparison.Ordinal));
            Need(panel==null&&j.Treasure==gear,"Actual M keepsake "+gear);
        }
        async Task QuincyChoice(Schrift gear)
        {
            await Press(Key.M);
            await Click(b=>b.Name=="SchriftEquip"+gear);
            Need(panel==null&&j.CurrentSchrift==gear,"Actual M inscription "+gear);
        }
        async Task<Foe> Aim(float range)
        {
            await GroundAt(new(0,0,-10));
            var p=body.Position;
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(v=>ClearTownPath(p,p+range*v));
            Need(axis!=Vector3.Zero,"Actual clear ordinary attack lane");
            var f=foes.Single(x=>x.WorldId==2);
            f.Recover();f.Hp=f.Max=100000;f.A.Root.Show();f.A.Pos=p+axis*range;f.Delay=100;
            focus=f;yaw=Facing(axis);energy=100;Array.Clear(cooldown);Array.Clear(extraCooldowns);
            return f;
        }
        async Task<int> Core(int id,Foe f)
        {
            Need(int.TryParse(j.KeyForArt(id),out int key),"Actual bound core "+id);
            recovery=0;time+=.25f;int hp=f.Hp;
            await Press((Key)((int)Key.Key0+key));
            Need(f.Hp<hp&&cooldown[id-1]>0,"Actual accepted core art "+id);
            return hp-f.Hp;
        }
        void AdvancePausedCombat(float targetTime)
        {
            // This fixture deliberately pauses AI/movement. Advance only
            // the original recovery and cooldown clocks to authored input
            // and contact times, using their actual physics countdown.
            float dt=Mathf.Max(0,targetTime-time);time+=dt;
            recovery=Mathf.Max(0,recovery-dt);
            for(int i=0;i<cooldown.Length;i++)cooldown[i]=Mathf.Max(0,cooldown[i]-dt);
            for(int i=5;i<extraCooldowns.Length;i++)extraCooldowns[i]=Mathf.Max(0,extraCooldowns[i]-dt);
        }
        float Punch(Foe f,int step)
        {
            GD.Print($"ORIGIN EQUIPMENT PUNCH pre {step}: recovery={recovery:0.000} dodge={dodge:0.000} ground={body.IsOnFloor()} "+
                $"range={body.Position.DistanceTo(f.A.Pos):0.00} los={ClearTownPath(body.Position,f.A.Pos)} focus={focus==f}");
            _UnhandledInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true});
            GD.Print($"ORIGIN EQUIPMENT PUNCH post {step}: pending={pending?.Step} target={pending?.Target.WorldId} "+
                $"flow={flow.Step} aerial={flow.Aerial} counter={flow.Countering}");
            Need(pending!=null&&pending.Target==f&&flow.Step==step&&!flow.Aerial&&!flow.Countering,"Actual native grounded fist chain "+step);
            int hp=f.Hp;AdvancePausedCombat(pending!.At+.001f);
            float beforeContact=cooldown[1];Contact();
            Need(f.Hp<hp&&flow.Confirmed,"Actual confirmed native fist "+step);
            float rewind=beforeContact-cooldown[1];
            AdvancePausedCombat(flow.Started+flow.Beat.Recovery+.005f);
            return rewind;
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string fb=await Load("fullbring","""{"Route":4,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":2,"Realm":0}""",4);
            int xp=j.Xp,coins=j.Coins;var originalBar=j.EquippedSkills();
            Need(j.Treasure==Keepsake.Bracelet,"Default real bracelet");
            await Ledger();await Record(1,false);await Record(2,true);
            Need(j.SavedBattleSet(0)!.OriginGear==null&&j.SavedBattleSet(1)!.OriginGear==new OriginEquipment(4,(int)Keepsake.Bracelet),
                "Actual opt-in only captures equipment");
            await Press(Key.Escape);await FullbringChoice(Keepsake.Watch);
            await Ledger();await Record(3,true);
            Need(Find<Label>("BattleSetMatch1").GetMeta("changes").AsInt32()==0&&
                Find<Label>("BattleSetChanges2").Text=="Origin equipment"&&
                Find<Label>("BattleSetOriginGear2").Text.Contains(Journey.KeepsakeName(Keepsake.Bracelet))&&
                Find<Label>("BattleSetOriginGear3").Text.Contains(Journey.KeepsakeName(Keepsake.Watch)),
                "Actual legacy match and opt-in change accurately distinguish same training kits");
            await Layout(1280,720);await Layout(820,620);
            await Equip(1,"A");Need(j.Treasure==Keepsake.Watch,"Actual ordinary kit leaves current Watch");
            await Ledger();await Equip(2,"B");
            Need(j.Treasure==Keepsake.Bracelet&&j.UsingB&&keepsake!=null&&
                keepsake.GetChildren().OfType<MeshInstance3D>().Count(m=>m.Mesh is TorusMesh)==3,"Actual captured bracelet equips and refits visible charm");
            var f=await Aim(2.1f);await Core(2,f);
            Need(ward>=1&&j.Attunement(Keepsake.Bracelet)==1,"Real bracelet Pulse Reel actually wards and earns original shared attunement");
            await Safe();await Ledger();await Equip(3,"A");
            Need(j.Treasure==Keepsake.Watch&&!j.UsingB&&j.Attunement(Keepsake.Bracelet)==1&&keepsake!=null&&
                keepsake.GetChildren().OfType<MeshInstance3D>().Count(m=>m.Mesh is BoxMesh)==2,
                "Actual Watch restore refits charm and retains earned Bracelet progress");
            f=await Aim(2.1f);await Core(2,f);
            Need(ward<=0,"Real Watch does not apply Bracelet ward");
            Need(recovery>0&&cooldown[1]>recovery,"Actual core art still in its original action recovery");
            GD.Print($"ORIGIN EQUIPMENT CORE2 recovery={recovery:0.000} cooldown={cooldown[1]:0.000}");
            AdvancePausedCombat(time+recovery+.005f);
            float before=cooldown[1],chainStart=time;
            float firstRewind=Punch(f,1),secondRewind=Punch(f,2),thirdRewind=Punch(f,3);
            GD.Print($"ORIGIN EQUIPMENT WATCH per-contact rewind {firstRewind:0.000}/{secondRewind:0.000}/{thirdRewind:0.000}; "+
                $"cooldown {before:0.000}->{cooldown[1]:0.000}, elapsed={time-chainStart:0.000}");
            Need(Mathf.IsZeroApprox(firstRewind)&&Mathf.IsZeroApprox(secondRewind)&&Mathf.IsEqualApprox(thirdRewind,.8f)&&
                Mathf.Abs(cooldown[1]-Mathf.Max(0,before-(time-chainStart)-.8f))<.002f&&j.Attunement(Keepsake.Watch)==1,
                "Actual Watch third accepted ground contact rewinds .8 seconds beyond ordinary elapsed cooldown; no earlier activation");
            await Safe();await Ledger();await Equip(2,"A");
            Need(j.Treasure==Keepsake.Bracelet&&j.Attunement(Keepsake.Bracelet)==1&&j.Attunement(Keepsake.Watch)==1&&
                j.Xp==xp&&j.Coins==coins&&j.EquippedSkills().SequenceEqual(originalBar),"No progress reset, new reward or automatic hotbar");
            var saved=ExistingCharacters().Single(s=>s.Path==fb).Journey;
            Need(saved.Treasure==Keepsake.Bracelet&&saved.Attunement(Keepsake.Watch)==1&&saved.SavedBattleSet(0)!.OriginGear==null&&
                saved.SavedBattleSet(2)!.OriginGear==new OriginEquipment(4,(int)Keepsake.Watch),"Actual saved optional and ordinary inscriptions with shared earned ranks");
            // Actual replace confirmation cancellation and ordinary replacement
            // must not change the currently carried origin equipment.
            await Ledger();await Click(b=>b.Name=="RecordBattleSetOrigin1");await Click(b=>b.Text=="Keep existing set");
            Need(j.SavedBattleSet(0)!.OriginGear==null,"Declined opt-in replacement keeps old set");
            await Click(b=>b.Name=="RecordBattleSet2");await Click(b=>b.Text=="Replace set");
            Need(j.SavedBattleSet(1)!.OriginGear==null&&j.Treasure==Keepsake.Bracelet,"Explicit ordinary replacement removes only optional snapshot");
            await Press(Key.Escape);
            GD.Print($"ORIGIN EQUIPMENT FULLBRING real ward and Watch third contact −{thirdRewind:0.0} s beyond recast countdown, earned memories retained");

            string quincy=await Load("quincy","""{"Route":2,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":2,"Realm":0,"LongShots":3,"Uses":[0,0,0,5],"Casts":[1,0,0,0]}""",2);
            xp=j.Xp;coins=j.Coins;originalBar=j.EquippedSkills();
            Need(j.CurrentSchrift==Schrift.Anchor&&j.SchriftCount(Schrift.Horizon)==3,"Legal previously earned Horizon, active Anchor");
            await Ledger();await Record(1,false);await Record(2,true);await Press(Key.Escape);
            await QuincyChoice(Schrift.Horizon);await Ledger();await Record(3,true);
            await Equip(1,"A");Need(j.CurrentSchrift==Schrift.Horizon,"Actual legacy kit leaves selected Horizon");
            await Ledger();await Equip(2,"B");Need(j.CurrentSchrift==Schrift.Anchor,"Actual opt-in Anchor");
            f=await Aim(15);int raw=await Core(1,f);Need(Mathf.IsEqualApprox(energy,90),"Actual Anchor normal shot cost");
            await Safe();await Ledger();await Equip(3,"A");Need(j.CurrentSchrift==Schrift.Horizon,"Actual opt-in Horizon");
            f=await Aim(15);int horizon=await Core(1,f);
            Need(horizon==raw+(raw*40+50)/100&&Mathf.IsEqualApprox(energy,100)&&j.SchriftCount(Schrift.Horizon)==3&&
                j.SchriftCount(Schrift.Tithe)==0&&!j.FinalFormUnlocked,
                "Actual equipped Horizon +40% and full SP refund at 15m, no new proof or form");
            await Safe();await Ledger();await Equip(2,"A");
            saved=ExistingCharacters().Single(s=>s.Path==quincy).Journey;
            Need(saved.CurrentSchrift==Schrift.Anchor&&saved.SavedBattleSet(0)!.OriginGear==null&&
                saved.SavedBattleSet(2)!.OriginGear==new OriginEquipment(2,(int)Schrift.Horizon)&&
                saved.SchriftCount(Schrift.Horizon)==3&&saved.Xp==xp&&saved.Coins==coins&&saved.EquippedSkills().SequenceEqual(originalBar),
                "Actual saved choice independent of learned proofs/other equipment");
            GD.Print($"ORIGIN EQUIPMENT QUINCY actual Anchor {raw} / Horizon {horizon} and 10 SP refund");
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(audio),"Actual isolated audio owner retired");
            GD.Print("ORIGIN EQUIPMENT SET PASS actual legacy and opt-in Fullbring/Quincy kits, genuine ward/rewind/long arrow and spirit, earned ranks and archive unchanged, explicit replacement, two layouts");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
