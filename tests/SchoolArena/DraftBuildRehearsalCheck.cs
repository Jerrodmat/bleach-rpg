using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class DraftBuildRehearsalCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/draft-build-rehearsal-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated draft-build-rehearsal-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();SetPhysicsProcess(false);Callable.From(()=>{_=CheckDraftBuildRehearsal();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckDraftBuildRehearsal()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        void Tap(Key key)
        {
            _UnhandledInput(new InputEventKey{Keycode=key,Pressed=true});
            _UnhandledInput(new InputEventKey{Keycode=key,Pressed=false});
        }
        async Task Click(Func<Button,bool> match)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion()&&!n.Disabled&&match(n));
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        Button RehearseButton()=>panel!.FindChildren("BuildRehearseButton","",true,false).OfType<Button>().Single(n=>n.IsVisibleInTree());
        async Task Layout(int width,int height,string name)
        {
            panel!.Size=new(width,height);await Frames(6);
            var b=RehearseButton();var compare=panel.FindChildren("BuildDamageButton","",true,false).OfType<Button>().Single(n=>n.IsVisibleInTree());
            var rect=b.GetGlobalRect();
            Need(!b.Disabled&&b.Text==name&&!rect.Intersects(compare.GetGlobalRect())&&rect.Position.X>=0&&rect.End.X<=width&&rect.End.Y<=height&&
                b.GetThemeFont("font").GetStringSize(b.Text,fontSize:b.GetThemeFontSize("font_size")).X<=b.Size.X-8,
                "Actual accessible separate Compare and Draft controls");
        }
        async Task GroundAt(Vector3 point)
        {
            ResetFlow();ResetReiatsu();time+=4;guard=false;ward=recovery=dodge=dash=0;
            world.Stream(point,Vector3.Zero);body.Position=point+Vector3.Up*.22f;body.ResetPhysicsInterpolation();
            for(int i=0;i<12;i++){await Frames(1);body.Velocity=Vector3.Down*4;body.MoveAndSlide();}
            body.Velocity=Vector3.Zero;
            foreach(var f in foes){f.Hp=0;f.A.Root.Hide();ClearWarning(f);}
            Need(body.IsOnFloor()&&!InFlight&&!Flying,"Actual safe ground");
        }
        async Task<(int Damage,float Heal,float Step,float MaxHp)> HitProfile(Expedition r)
        {
            Need(r.j.ActiveSchool?.Name=="Night Arc"&&r.j.IsTestRun&&r.j.IsDraftRehearsal,
                "Real unsaveable current-school draft clone");
            var f=r.foes[0];int hp=f.Hp;
            // The real Dojo actor and hotbar accept the same first core art at
            // the same prescribed ground distance. Wait for the actual floor
            // sample; freeze just this fixture's timings around observation.
            for(int i=0;i<40&&!r.body.IsOnFloor();i++)await Frames(1);
            Need(r.body.IsOnFloor()&&r.focus==f&&!r.Friendly(f),"Actual reflection is an opponent even with Home pledge copied");
            r.SetPhysicsProcess(false);
            int before=r.dojoDamage;float lifeBefore=r.life;
            Need(int.TryParse(r.j.KeyForArt(1),out int k),"Actual copied core key");
            Tap((Key)((int)Key.Key0+k));await Frames(2);
            int damage=r.dojoDamage-before;
            Need(damage>0&&f.Hp==hp&&r.cooldown[0]>0,"Actual accepted primary rehearsal strike, not a fake HP decrement");
            Need(int.TryParse(r.j.KeyForArt(3),out k),"Actual copied ward key");
            r.recovery=0;r.time+=.25f;
            lifeBefore=r.life;
            Tap((Key)((int)Key.Key0+k));await Frames(2);
            float heal=r.life-lifeBefore;
            Need(heal>0&&r.ward>0&&r.cooldown[2]>0,"Actual ward key grants real heal and ward");
            float sp=r.energy;int cost=r.StepCost;
            Tap(Key.Shift);await Frames(2);
            float spent=sp-r.energy;
            Need(r.dodge>0&&Mathf.IsEqualApprox(spent,cost),"Actual real Shift dodge paid exactly the equipped draft's combat SP cost");
            GD.Print($"DRAFT BUILD real accepted hit {damage}, heal {heal:0.0}, maxHP {r.MaxLife}, actual dodge SP {spent}");
            return(damage,heal,spent,r.MaxLife);
        }
        async Task QuietChild(Expedition r)
        {
            // Drain only disposable child's dummy audio before its normal exit.
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in r.audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
        }
        try
        {
            string file=ProjectSettings.GlobalizePath("user://draft-build-source.json");
            // Real returning high-level Soul Reaper with legal earned school,
            // faction, art mastery, story passive and an existing A/B plan.
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":60,"Training":3,"OriginStep":3,"Pages":2,"Realm":0,"BellflowerRank":1,"Oath":1,"HomeRenown":2,"Errands":[3,0,0],"ChosenTalent":6,"Casts":[4,0,0,0],"Uses":[4,4,4,4],"SignatureTrials":[0,0,0,0]}""");
            var state=Journey.Load(file);var school=state.Schools.Single(s=>s.Name=="Night Arc");
            Need(state.Route==1&&state.Level==60&&state.ShikaiUnlocked&&state.HasTalent(Talent.Crane)&&
                state.ActiveTalent==Talent.Crane&&state.Allegiance==Banner.Home&&state.Study(Array.IndexOf(state.Schools,school)),
                "Legal current earned profile, actual selected school/passive/faction");
            var a=new TrainingPlan(new Build(0,0,0,8),TrainingSignature.Flow);
            var b=new TrainingPlan(new Build(0,0,8,0),TrainingSignature.Shelter);
            Need(state.EquipPlans(new Build(0,0,0,2),new Build(0,2,1,0),false,a,b),"Legal existing A/B plans");
            var look=Wardrobe.Starter(1);look.Name="Draft build QA";
            string slot=characters.Create(state,look)??throw new InvalidOperationException("Isolated character");
            EnterJourney(slot,state,look);await Frames();await GroundAt(mentorPos+Vector3.Back*1.3f);
            byte[] archive=File.ReadAllBytes(slot);var keys=j.EquippedSkills();
            var origA=j.BuildA;var origB=j.BuildB;int coins=j.Coins,xp=j.Xp,level=j.Level;
            Vector3 pos=body.Position;int charge=release.Charge;
            var equipped=j.Stats;
            // Rehearse unchanged A first, from the real native B menu.
            Tap(Key.B);await Frames();Need(panel is TrainingMenu,"Actual B menu");
            await Layout(1280,720,"Try draft A");await Layout(820,620,"Try draft A");
            await Click(x=>x.Name=="BuildRehearseButton");await Frames(8);
            Need(dojo!=null&&dojo.j.Stats==equipped&&dojo.j.Level==level&&dojo.j.ActiveTalent==j.ActiveTalent&&
                dojo.j.EquippedSkills().SequenceEqual(keys)&&!ReferenceEquals(dojo.j,j)&&!ReferenceEquals(dojo.wardrobe,wardrobe)&&
                dojo.GetViewport() is SubViewport,
                "Actual distinct deep clone preserves current identity, level and keys");
            var baseRoom=dojo!;
            var first=await HitProfile(baseRoom);
            Need(baseRoom.j.ArtUses(1)==4&&baseRoom.j.Count(Discipline.Arts)==4&&baseRoom.j.SignatureCount(Discipline.Arts)==0&&
                baseRoom.j.Xp==xp&&baseRoom.j.Coins==coins,"Draft combat uses earned perks but cannot advance mastery/trial or rewards");
            await QuietChild(baseRoom);
            Tap(Key.Escape);await Frames();
            Need(dojo==null&&panel is TrainingMenu&&RehearseButton().Text=="Try draft A"&&archive.SequenceEqual(File.ReadAllBytes(slot)),
                "Esc returns original draft without archive writes");
            // Choose B and invest a NEW Arts training point; no actual Equip.
            await Click(x=>x.Text=="Build B");
            await Click(x=>x.Position.IsEqualApprox(new Vector2(932,501)));
            await Layout(1280,720,"Try draft B");
            var draftPlan=b with{Points=b.Points with{Arts=1}};
            await Click(x=>x.Name=="BuildRehearseButton");await Frames(8);
            Need(dojo!=null&&dojo.j.UsingB&&dojo.j.ActivePlan==draftPlan&&dojo.j.ActiveBuild==origB&&
                dojo.j.ActiveSignature==TrainingSignature.Shelter&&j.ActivePlan==a&&!j.UsingB,
                "Actual rehearse uses selected pending B, original A stays equipped");
            var secondRoom=dojo!;
            var second=await HitProfile(secondRoom);
            Need(first.Damage>second.Damage&&equipped.Bonus(Discipline.Arts)>secondRoom.j.Stats.Bonus(Discipline.Arts)&&
                second.MaxHp>first.MaxHp&&second.Step<first.Step&&Mathf.IsEqualApprox(first.Heal,second.Heal),
                "Actual real draft offers damage versus survival/cheaper dodge trade-off; base-HP ward healing correctly unchanged");
            Need(secondRoom.j.ArtUses(1)==4&&secondRoom.j.Count(Discipline.Arts)==4&&
                secondRoom.j.SignatureCount(Discipline.Arts)==0&&secondRoom.j.Errands[0]==3&&secondRoom.j.Xp==xp&&secondRoom.j.Coins==coins,
                "Repeated combat still cannot grow or pay the isolated draft");
            Tap(Key.R);await Frames();
            Need(secondRoom.j.ActivePlan==draftPlan&&secondRoom.dojoDamage==0&&secondRoom.j.ArtUses(1)==4,
                "Actual R resets fight but preserves same uncommitted build and earned ranks");
            await QuietChild(secondRoom);
            Tap(Key.B);await Frames();
            Need(dojo==null&&panel is TrainingMenu&&RehearseButton().Text=="Try draft B"&&archive.SequenceEqual(File.ReadAllBytes(slot))&&
                j.BuildA==origA&&j.BuildB==origB&&j.TrainingA==a&&j.TrainingB==b&&!j.UsingB&&j.EquippedSkills().SequenceEqual(keys)&&
                j.Level==level&&j.Xp==xp&&j.Coins==coins&&j.ArtUses(1)==4&&j.Count(Discipline.Arts)==4&&j.Errands[0]==3&&
                body.Position==pos&&release.Charge==charge,"Actual B back retains all original state and pending selection");
            await Click(x=>x.Text.StartsWith("Enter")&&x.Text.EndsWith("B"));
            Need(panel==null&&j.UsingB&&j.ActivePlan==draftPlan&&j.TrainingA==a&&j.Xp==xp&&j.Coins==coins&&
                j.EquippedSkills().SequenceEqual(keys)&&!archive.SequenceEqual(File.ReadAllBytes(slot)),
                "Only deliberate original Equip commits exact rehearsed B plan");
            var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.UsingB&&saved.ActivePlan==draftPlan&&saved.TrainingA==a&&!saved.IsTestRun&&!saved.IsDraftRehearsal&&
                saved.Errands[0]==3&&saved.Xp==xp&&saved.Coins==coins,"Actual original archive persists only explicit legal draft commit");
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(audio),"Actual isolated audio owner retired");
            GD.Print("DRAFT BUILD REHEARSAL PASS actual B drafts, isolated earned same-school level, live hit and ward tradeoff, frozen mastery/no rewards, R reset and Esc/B restore same pending A/B, exact original byte archive until explicit Equip");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
