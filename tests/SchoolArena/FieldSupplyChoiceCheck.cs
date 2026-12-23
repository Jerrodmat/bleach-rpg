using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class FieldSupplyChoiceCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/field-supply-choice-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated field-supply-choice-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckFieldSupplyChoice();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckFieldSupplyChoice()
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
        bool HasChoice(int id)=>panel!.FindChildren("SupplyChoice"+id,"",true,false).OfType<Button>()
            .Any(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion());
        string Copy()=>string.Join("\n",panel!.FindChildren("*","Label",true,false).OfType<Label>().Select(l=>l.Text));
        void Place(Vector3 pos)
        {
            ResetFlow();ResetReiatsu();time+=6;guard=false;ward=recovery=dodge=dash=0;
            body.Position=pos;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();world.Stream(pos,Vector3.Zero);
            foreach(var f in foes){f.Hp=0;f.A.Root.Hide();ClearWarning(f);}
            UpdateHud();
        }
        async Task Layout(int width,int height,int id)
        {
            panel!.Size=new(width,height);await Frames(8);
            var button=Find<Button>("SupplyChoice"+id);
            var scroll=panel.FindChildren("*","ScrollContainer",true,false).OfType<ScrollContainer>().Single();
            var bounds=scroll.GetGlobalRect();var r=button.GetGlobalRect();
            Need(r.Position.X>=bounds.Position.X-.5f&&r.End.X<=bounds.End.X+.5f&&button.Size.Y>=42&&
                button.GetThemeFontSize("font_size")>=14&&button.Text.Contains(FieldSupply.For(id).Description),
                "Actual existing keeper choice fits width and displays exact effect");
            GD.Print($"FIELD SUPPLY CHOICE {width}x{height} {button.Text}");
        }
        Foe Opponent(float gap,bool reset)
        {
            var f=foes.Single(enemy=>enemy.WorldId==2);
            if(reset)f.Recover();
            f.Hp=f.Max=100000;f.A.Root.Show();f.Delay=100;f.CastUntil=0;
            var p=body.Position;
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(v=>ClearTownPath(p,p+v*gap));
            Need(axis!=Vector3.Zero,"Actual clear ordinary enemy lane");
            f.A.Pos=p+axis*gap;focus=f;yaw=Facing(axis);
            return f;
        }
        float HurtReal()
        {
            // Control only the ordinary enemy's initial position and elapsed
            // tell; the actual foe/InsideAttack/Hurt path owns damage and
            // establishes the existing combat timer.
            var f=Opponent(1.8f,true);
            guard=false;ward=dodge=evadeUntil=0;
            ClearWarning(f);Warn(f);Need(f.Windup>0&&InsideAttack(f)&&Engaged(f),"Actual ordinary committed attack");
            float hp=life;f.Windup=.01f;time+=.03f;TickFoe(f,.03f);
            Need(life>0&&life<hp&&combatUntil>time,"Actual hostile hit establishes existing combat threshold context");
            return life;
        }
        async Task Restore(Settlement site)
        {
            Place(PostPosition(site));
            Need(Prompt().Contains(site.Keeper),"Actual E near native restored-candidate keeper");
            await Press(Key.E);
            if(site.Origin==2)
            {
                await Click(b=>b.Text=="A short stitch");
                Need(!j.Settled(2)&&!j.SupplyRecipe(2)&&!HasChoice(2),"Actual wrong puzzle does not grant recipe");
            }
            await Click(b=>b.Text==site.Answers[site.Correct]);
            Need(j.Settled(site.Origin)&&j.SupplyRecipe(site.Origin)&&j.SupplyPacked&&j.SupplyOrigin==j.Route,
                "Actual restoration grants native default exactly as before, not another origin automatically");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://field-supply-choice-source.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":6,"Training":3,"OriginStep":3,"Pages":2,"Realm":0,"BellflowerRank":1}""");
            var next=Journey.Load(file);var look=Wardrobe.Starter(1);look.Name="Field supplies QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated character slot");
            EnterJourney(slot,next,look);await Frames();
            Need(j.Awakened&&j.ShikaiUnlocked&&!j.SupplyPacked&&j.SettlementCount==0,"Legal early native profile");
            int xp=j.Xp,coins=j.Coins;
            var silver=Settlement.All.Single(s=>s.Origin==2);var brass=Settlement.All.Single(s=>s.Origin==4);
            await Restore(silver);
            Need(j.SupplyOrigin==1&&Copy().Contains("Reed charm")&&!HasChoice(4),"Actual original packed item, unopened recipe invisible");
            await Layout(1280,720,2);await Layout(820,620,2);
            await Click(b=>b.Name=="SupplyChoice2");
            Need(j.SupplyPacked&&j.SupplyOrigin==2&&Copy().Contains("Silver spool")&&!HasChoice(4),"Explicit replacement, exactly one item");
            var saved=ExistingCharacters().Single(s=>s.Path==slot);
            Need(saved.Journey.SupplyPacked&&saved.Journey.SupplyOrigin==2,"Actual chosen recipe archive");
            // Real stale keeper action after an ordinary hostile hit must not
            // bypass the same combat lock. Stay above half HP for this check.
            var stale=Find<Button>("SupplyChoice1");life=MaxLife;HurtReal();
            stale.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
            Need(j.SupplyPacked&&j.SupplyOrigin==2&&panel==null,"Actual combat-time callback cannot swap the one supply");
            EnterJourney(slot,saved.Journey,saved.Wardrobe);await Frames();
            Need(j.SupplyOrigin==2&&j.SupplyPacked,"Actual reload restores chosen recipe");
            Place(new(0,0,-10));life=MaxLife*.5f+2;energy=20;
            TickSettlements(.03f);Need(j.SupplyPacked,"No activation merely near threshold without combat");
            float injured=HurtReal();Need(injured<=MaxLife*.5f,"Real hostile hit crosses actual half-health trigger");
            float sp=energy;TickSettlements(.03f);
            Need(!j.SupplyPacked&&Mathf.IsEqualApprox(life,Mathf.Min(MaxLife,injured+25))&&
                Mathf.IsEqualApprox(energy,Mathf.Min(100,sp+45))&&ward==0,
                "Actual Silver spool existing heal/SP effect, not native ward");
            float after=life,afterSp=energy;TickSettlements(.03f);
            Need(life==after&&energy==afterSp&&!j.SupplyPacked,"No repeat charge by extra tick");
            Need(!ExistingCharacters().Single(s=>s.Path==slot).Journey.SupplyPacked,"Actual spent pack archive");
            await Restore(brass);
            Need(j.SettlementCount==2&&j.SupplyOrigin==1&&HasChoice(2)&&HasChoice(4),
                "Second actual outpost unlocks another choice, native repair reward retained");
            await Click(b=>b.Name=="SupplyChoice4");
            Need(j.SupplyOrigin==4&&j.PackedSupply.RefreshArts&&j.SupplyPacked,"Actual explicit Brass token choice");
            await Press(Key.Escape);Place(new(0,0,-10));var foe=Opponent(2.1f,true);
            energy=100;Array.Clear(cooldown);
            async Task Cast(int id)
            {
                recovery=0;time+=.25f;
                int hp=foe.Hp;Need(int.TryParse(j.KeyForArt(id),out int key),"Real equipped core key");
                await Press((Key)((int)Key.Key0+key));
                Need(foe.Hp<hp&&cooldown[id-1]>0,"Actual core attack starts cooldown "+id);
            }
            await Cast(1);await Cast(2);Need(cooldown[0]>0&&cooldown[1]>0,"Both real existing cooldowns active");
            life=MaxLife*.5f+2;float brassInjured=HurtReal();Need(brassInjured<=MaxLife*.5f,"Real hit triggers second chosen pack");
            float brassSp=energy;TickSettlements(.03f);
            Need(!j.SupplyPacked&&Mathf.IsEqualApprox(life,Mathf.Min(MaxLife,brassInjured+25))&&energy==brassSp&&
                cooldown[0]==0&&cooldown[1]==0&&ward==0,"Actual Brass cooldown reset/heal, no Silver SP or Reed ward");
            TickSettlements(.03f);Need(!j.SupplyPacked&&j.Xp==xp&&j.Coins==coins,"No added reward economy or charge");
            // Original empty quick refill still grants precisely the native
            // recipe at ANY restored outpost; actual older save fallback is
            // additionally covered by the pure test.
            Place(PostPosition(silver));await Press(Key.E);await Click(b=>b.Text=="Pack a supply");
            Need(j.SupplyPacked&&j.SupplyOrigin==1&&j.PackedSupply.Ward==4,"Original native refill still works");
            saved=ExistingCharacters().Single(s=>s.Path==slot);
            Need(saved.Journey.SettlementCount==2&&saved.Journey.SupplyPacked&&saved.Journey.SupplyOrigin==1&&
                saved.Journey.Xp==xp&&saved.Journey.Coins==coins,"Final actual unchanged reward and single bag archive");
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(audio),"Actual isolated audio owner retired");
            GD.Print("FIELD SUPPLY CHOICE PASS real keeper puzzles, unlocked recipes and replacement/reload, hostile threshold hits exact Silver/Brass effects, actual cooldown refresh, no double charge/combat swap, native refill and two viewport layouts");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
