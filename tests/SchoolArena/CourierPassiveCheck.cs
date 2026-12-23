using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class CourierPassiveCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/courier-passive-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated courier-passive-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckCourierPassive();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckCourierPassive()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        T? Visible<T>(string name) where T:Control=>panel!.FindChildren(name,"",true,false).OfType<T>()
            .SingleOrDefault(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion());
        T Find<T>(string name) where T:Control=>Visible<T>(name)??throw new InvalidOperationException("Actual visible "+name);
        async Task Click(Func<Button,bool> match)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion()&&!n.Disabled&&match(n));
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        async Task Select(Talent perk)
        {
            if(panel==null)await Press(Key.F1);
            Need(panel is SkillBook,"Actual F1 book");
            if(Visible<Button>("SkillLibraryTab2")==null)await Click(b=>b.Text=="Schools & perks");
            await Click(b=>b.Name=="SkillLibraryTab2");
            await Click(b=>b.Name=="PassiveOption"+(int)perk);
            Need(Find<Label>("PassiveEffect").Text==Passive.Book[(int)perk].Effect,"Actual selected passive exact live effect");
        }
        async Task Layout(int width,int height,string action)
        {
            panel!.Size=new(width,height);await Frames(6);
            var sheet=Find<Control>("SkillHotbarSheet");var button=Find<Button>("PassiveTrack");
            var route=Find<Label>("CourierMemoryHint");var effect=Find<Label>("PassiveEffect");
            float scale=Mathf.Min(width/1160f,height/710f);
            var r=button.GetGlobalRect();
            Need(button.Text==action&&!button.Disabled&&Mathf.IsEqualApprox(sheet.Scale.X,scale)&&
                r.Position.X>=0&&r.End.X<=width+.5f&&r.End.Y<=height+.5f&&
                button.GetThemeFont("font").GetStringSize(button.Text,fontSize:button.GetThemeFontSize("font_size")).X<=button.Size.X-8&&
                button.GetThemeFontSize("font_size")*scale>=11&&effect.Position.Y+effect.Size.Y<=route.Position.Y&&
                route.Position.Y+route.Size.Y<=button.Position.Y,"Actual responsive passive action and no overlap");
            GD.Print($"COURIER PASSIVE {width}x{height} {button.Text} scale {scale:0.000}");
        }
        async Task GroundAt(Vector3 p)
        {
            ResetFlow();ResetReiatsu();time+=4;guard=false;ward=recovery=dodge=dash=0;
            world.Stream(p,Vector3.Zero);body.Position=p+Vector3.Up*.22f;body.ResetPhysicsInterpolation();
            for(int k=0;k<12;k++){await Frames(1);body.Velocity=Vector3.Down*4;body.MoveAndSlide();}
            body.Velocity=Vector3.Zero;
            Need(body.IsOnFloor()&&!InFlight,"Actual physical ground at "+p);
            foreach(var f in foes){f.Hp=0;f.A.Root.Hide();ClearWarning(f);}
            UpdateHud();
        }
        async Task TalkCourier()
        {
            await GroundAt(courierPos+Vector3.Back*1.3f);
            Need(Prompt()=="E Speak with "+Courier,"Actual nearby courier E prompt");
            CheckTownPin();
            await Press(Key.E);
            Need(panel!=null&&Find<Label>("CourierPassiveReward").Text.Contains(LocalMemory.Reward.Name)&&
                Find<Label>("CourierPassiveEffect").Text.Contains(LocalMemory.Reward.Effect),
                "Actual courier discloses selected native passive reward and effect");
        }
        async Task Track(Talent perk,Vector3 destination,string name)
        {
            await Click(b=>b.Name=="PassiveTrack");UpdateHud();
            Need(panel==null&&townPin?.Point==destination&&townPin?.Name==name&&hud.Tracked?.Heading=="Map pin"&&
                hud.Bearing==BearingTo(destination)&&!j.HasTalent(perk),"Actual explicit tracked phase, without earning perk");
            Input.ParseInputEvent(new InputEventKey{Keycode=Key.Q,PhysicalKeycode=Key.Q,Pressed=true});await Frames(1);UpdateHud();
            var d=Flat(destination-body.Position).Rotated(Vector3.Up,-yaw);
            Need(hud.Sensing&&hud.Signals.Any(s=>s.Offset.IsEqualApprox(new Vector2(d.X,d.Z))&&s.Tint==new Color("96ffac")),
                "Actual Q highlights selected green memory route");
            Input.ParseInputEvent(new InputEventKey{Keycode=Key.Q,PhysicalKeycode=Key.Q,Pressed=false});await Frames();
        }
        async Task Art(int id,Foe foe)
        {
            Need(int.TryParse(j.KeyForArt(id),out int key),"Actual art bound "+id);
            recovery=0;time+=.25f;int hp=foe.Hp;
            await Press((Key)((int)Key.Key0+key));
            Need(foe.Hp<hp,"Actual key hits live ordinary foe "+id);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://courier-passive-source.json");
            File.WriteAllText(file,"""{"Route":4,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":2,"Cleared":1,"Realm":0}""");
            var next=Journey.Load(file);var look=Wardrobe.Starter(4);look.Name="Courier passive QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated character slot");
            EnterJourney(slot,next,look);await Frames();await GroundAt(mentorPos+Vector3.Back*1.3f);
            Need(j.CanTravel(1)&&!j.CanTravel(2)&&!j.HasTalent(Talent.Crane)&&j.ActiveTalent==Talent.None,
                "Legal returning player with one open realm and no courier memories");
            int xp=j.Xp,coins=j.Coins;
            await Select(Talent.Seal);await Layout(1280,720,"Track realm gate");
            Need(Find<Label>("CourierMemoryHint").Text.Contains(Journey.RealmLabel(1)),"Exact accessible foreign realm");
            await Track(Talent.Seal,gatePos,"Realm gate · "+Journey.RealmLabel(1));
            await Select(Talent.Feather);
            Need(Find<Button>("PassiveEquip") is {Disabled:true,Text:"Realm sealed"}&&
                Find<Label>("CourierMemoryHint").Text.Contains("preceding guardian")&&townPin?.Point==gatePos,"Sealed Hueco quest cannot track wrong realm");
            // Existing inactive story passives retain original lock/equip rules.
            await Click(b=>b.Name=="PassiveOption"+(int)Talent.Patrol);
            Need(Find<Button>("PassiveEquip").Disabled&&Visible<Label>("CourierMemoryHint")==null,"Non-courier passive unchanged");
            await Click(b=>b.Name=="PassiveOption"+(int)Talent.Crane);
            await Layout(1280,720,"Track Aya");await Layout(820,620,"Track Aya");
            await Track(Talent.Crane,courierPos,"Courier · Aya");
            await TalkCourier();
            Need(j.Errands[0]==0&&j.Xp==xp&&j.Coins==coins&&!j.HasTalent(Talent.Crane),"Visiting courier does not accept or award");
            await Click(b=>b.Text=="Accept request");
            Need(j.Errands[0]==1&&memory.Visible&&!j.HasTalent(Talent.Crane),"Actual explicit quest accept shows original relic");
            await Select(Talent.Crane);await Layout(820,620,"Track lost paper crane");
            await Track(Talent.Crane,memoryPos,"Lost paper crane");
            await GroundAt(memoryPos+Vector3.Back*1.3f);CheckTownPin();
            Need(Prompt()=="E Recover the paper crane","Actual routed native relic E prompt");
            await Press(Key.E);Need(j.Errands[0]==2&&!memory.Visible&&!j.HasTalent(Talent.Crane),"Actual recovered relic alone grants no passive");
            await Select(Talent.Crane);await Layout(1280,720,"Track Aya · Return memory");
            await Track(Talent.Crane,courierPos,"Return to Aya");
            await TalkCourier();await Click(b=>b.Text=="Return the paper crane");
            Need(j.Errands[0]==3&&j.HasTalent(Talent.Crane)&&j.ActiveTalent==Talent.None&&
                j.Xp==xp+50&&j.Coins==coins+25,"Actual return original reward teaches passive but never auto-equips");
            var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.Errands[0]==3&&saved.HasTalent(Talent.Crane)&&saved.ActiveTalent==Talent.None,"Actual reward archive before explicit equip");
            if(panel!=null)await Press(Key.Escape);await TalkCourier();
            Need(Find<Label>("CourierPassiveReward").Text.StartsWith("MEMORY RETURNED")&&
                !panel!.FindChildren("*","Button",true,false).OfType<Button>().Any(b=>b.Text=="Return the paper crane")&&
                j.Xp==xp+50&&j.Coins==coins+25,"Actual completed courier reward receipt, no second reward action");
            await Click(b=>b.Text=="View Paper crane in Passives");
            Need(panel is SkillBook&&Visible<Label>("CourierMemoryHint")!=null&&Find<Button>("PassiveEquip").Text=="Equip   /   Paper crane","Actual completed memory opens its exact passive, not an automatic choice");
            await Click(b=>b.Name=="PassiveEquip");Need(j.ActiveTalent==Talent.Crane&&panel is SkillBook,"Actual explicit F1 passive equip");
            await Press(Key.F1);Need(panel==null,"Actual F1 closes book");
            // Hit with actual second core art, then actual awakened technique
            // 11. No direct perk call and no synthetic cooldown assignment.
            await GroundAt(new(0,0,-10));var foe=foes.Single(f=>f.WorldId==2);
            foe.Recover();foe.Hp=foe.Max=10000;foe.A.Root.Show();
            var p=body.Position;var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}
                .First(v=>ClearTownPath(p,p+v*2.1f));
            foe.A.Pos=p+axis*2.1f;focus=foe;yaw=Facing(axis);energy=100;Array.Clear(cooldown);Array.Clear(extraCooldowns);
            await Art(2,foe);float before=cooldown[1];Need(before>1,"Actual core 2 cooldown before earned passive");
            await Art(11,foe);
            GD.Print($"COURIER PASSIVE actual art2 cooldown {before:0.00} -> {cooldown[1]:0.00}, {hud.TrainingHint}");
            Need(Mathf.IsEqualApprox(cooldown[1],before-1)&&hud.TrainingHint.Contains("Paper crane"),
                "Actual live awakened art activates earned Paper crane exact one-second cooldown reduction");
            saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.ActiveTalent==Talent.Crane&&saved.HasTalent(Talent.Crane)&&!saved.HasTalent(Talent.Seal)&&!saved.HasTalent(Talent.Feather),
                "Actual explicit chosen passive saved; other memories still locked");
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(audio),"Actual isolated audio owner retired");
            GD.Print("COURIER PASSIVE PASS real F1 route and Q signal, open/sealed realm, actual E accept/recover/return, original reward, explicit equip and exact live cooldown perk, archive and 1280/820 layouts");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
