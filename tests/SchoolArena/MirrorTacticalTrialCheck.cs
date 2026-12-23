using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class MirrorTacticalTrialCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/mirror-tactical-trial-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated mirror-tactical-trial-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();SetPhysicsProcess(false);Callable.From(()=>{_=CheckMirrorTacticalTrial();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class AdventureHud
{
    internal bool TacticalLessonCaptionFits()=>Width(_heading,BuildHint,14)<=240&&
        Width(_heading,QuestTitle,20)<=316;
}

public partial class Expedition
{
    protected async Task CheckMirrorTacticalTrial()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> condition,int max,string label)
        {
            for(int i=0;i<max&&!condition();i++)await Frames(1);
            Need(condition(),label);
        }
        void Tap(Key key)
        {
            _UnhandledInput(new InputEventKey{Keycode=key,Pressed=true});
            _UnhandledInput(new InputEventKey{Keycode=key,Pressed=false});
        }
        void Basic()=>_UnhandledInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true});
        void Art(int id)
        {
            Need(int.TryParse(dojo!.j.KeyForArt(id),out int key),"Actual bound rehearsal move "+id);
            Tap((Key)((int)Key.Key0+key));
        }
        async Task Click(Func<Button,bool> pred)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion()&&!n.Disabled&&pred(n));
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        try
        {
            // Legitimate early returning Soul Reaper, before any guardian or
            // Bankai. Mirror Lake already previews the selected school's forms.
            string file=ProjectSettings.GlobalizePath("user://mirror-tactical-parent.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":6,"Training":3,"OriginStep":3,"Pages":2,"Realm":0,"BellflowerRank":1}""");
            var state=Journey.Load(file);var school=state.Schools.Single(s=>s.Name=="Night Arc");
            Need(state.ShikaiUnlocked&&!state.BankaiUnlocked&&state.Cleared==0&&state.Study(Array.IndexOf(state.Schools,school)),
                "Legal first-release character with real school");
            var look=Wardrobe.Starter(1);look.Name="Mirror trial QA";
            string slot=characters.Create(state,look)??throw new InvalidOperationException("Isolated actual character");
            EnterJourney(slot,state,look);await Frames();
            body.Position=mentorPos+Vector3.Back;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            time=20;focus=null;recovery=dodge=0;UpdateHud();
            byte[] archive=File.ReadAllBytes(slot);var bar=j.EquippedSkills();
            int xp=j.Xp,coins=j.Coins;Vector3 position=body.Position;int charge=release.Charge;
            Tap(Key.G);await Frames();Need(panel is PathBook,"Actual G arsenal");
            await Click(b=>b.Text.StartsWith("Explore ",StringComparison.Ordinal));
            await Click(b=>b.Text.Contains("Try at Mirror Lake",StringComparison.Ordinal));
            await Frames(10);
            Need(dojo!=null&&dojo.inDojo&&dojo.GetViewport() is SubViewport&&dojo.j.ActiveSchool?.Name=="Night Arc",
                "Actual isolated mirror rehearsal");
            var r=dojo!;var room=(SubViewport)r.GetViewport();var foe=r.foes[0];int hp=foe.Hp;
            Need(r.dojoTrial.Mode==DojoTrialMode.Free&&!r.dojoDuel&&r.hud.Bearing.Contains("No saves"),"Actual initial free rehearsal unchanged");
            async Task Layout(Vector2I size)
            {
                room.Size=size;await Frames(4);
                var viewport=room.GetVisibleRect().Size;var hud=r.hud;
                Need(viewport.IsEqualApprox(new(size.X,size.Y))&&hud.Rehearsing&&
                    hud.Tracked is {Total:DojoTrialProgress.Goal} step&&step.Done==r.dojoTrial.Step&&
                    hud.TrainingHint.Contains("Damage")&&hud.TrainingHint.Contains("Pairs")&&
                    hud.Bearing.Contains("No saves")&&hud.TacticalLessonCaptionFits(),
                    "Actual responsive rehearsal lesson count, full damage/pair and readable selected controls");
                GD.Print($"MIRROR TACTICAL {size} {hud.QuestTitle} {r.dojoTrial.Step}/{DojoTrialProgress.Goal}: {hud.Objective}");
            }
            Tap(Key.H);await Frames();
            Need(r.dojoTrial.Mode==DojoTrialMode.Counter&&r.dojoDuel&&r.dojoTrial.Step==0,"Actual H starts live counter lesson");
            await Layout(new(1280,720));await Layout(new(1440,900));
            int before=r.dojoDamage;Basic();
            await Until(()=>r.dojoDamage>before,90,"Actual premature basic hits the real reflection");
            Need(r.dojoTrial.Step==0&&foe.Hp==hp,"Premature hit is not a precision proof");
            // Let the actual living reflection AI paint a fresh warning. No
            // direct Perfect(), fake counter flags or virtual proof calls.
            await Until(()=>foe.Windup>0&&foe.Windup<=Footwork.Duration-.01f&&r.InsideAttack(foe)&&
                r.dash<=0&&r.dodge<=0,420,"Actual live reflection telegraph reaches perfect-dodge timing");
            Tap(Key.Shift);
            Need(r.dojoTrial.Step==1&&r.precision=="Perfect dodge"&&r.counterTarget==foe&&r.flow.CounterUntil>r.time,
                "Actual timed player dodge earns real defense event");
            await Until(()=>r.dodge<=0&&r.recovery<=0,30,"Original dodge/recovery ends within real counter lease");
            before=r.dojoDamage;Basic();
            await Until(()=>r.dojoTrial.Step==2&&r.dojoDamage>before,90,"Actual same-rival accepted counter within original lease");
            Need(foe.Hp==hp&&r.flow.Countering,"Real rehearsal damage, not synthetic HP drop");
            GD.Print($"MIRROR COUNTER accepted damage {before}->{r.dojoDamage} precision={r.precision} step={r.dojoTrial.Step}");
            // Stable fixture geometry for the familiar school-pair witness;
            // the live AI remains enabled, only its next attack is delayed.
            r.ResetFlow();ClearWarning(foe);foe.Recover();foe.Delay=100;
            r.body.Position=new(0,0,4);r.body.Velocity=Vector3.Zero;r.body.ResetPhysicsInterpolation();
            foe.A.Pos=r.body.Position+Vector3.Forward*2.9f;r.focus=foe;r.yaw=0;
            Tap(Key.V);await Frames();Tap(Key.V);await Frames(6);
            Need(r.Released&&r.release.Bankai,"Actual V/V in existing preview");
            before=r.dojoDamage;Art(11);await Frames(29);
            Need(r.dojoDamage>before&&r.dojoTrial.Step==2&&r.sequence.Marked(foe,r.time),"Actual opener does not fake finale");
            Art(1);await Frames(16);Need(r.hud.SchoolLinkReady,"Real linked core makes pair ready");
            before=r.dojoDamage;Art(12);await Frames(2);
            Need(r.dojoDamage>before&&r.dojoTrial.Complete&&r.dojoCombos==1&&foe.Hp==hp,
                "Actual qualified accepted school finale completes counter lesson");
            await Layout(new(1280,720));await Layout(new(820,620));
            Tap(Key.R);await Frames();
            Need(r.dojoTrial.Mode==DojoTrialMode.Counter&&r.dojoTrial.Step==0&&r.dojoDuel,"Original R restarts selected lesson");
            Tap(Key.H);await Frames();Need(r.dojoTrial.Mode==DojoTrialMode.Air&&r.dojoDuel&&r.dojoTrial.Step==0,
                "Actual H selects aerial lesson");
            Tap(Key.Space);await Frames(5);
            Need(r.InFlight&&r.dojoTrial.Step==0,"Ordinary actual jump without linked launch is not proof");
            Tap(Key.R);await Frames();
            Tap(Key.F);await Frames();Need(!r.dojoDuel,"Actual original F pauses rival");
            before=r.dojoDamage;Basic();await Until(()=>r.dojoDamage>before,90,"Actual free paused-rival hit");
            Need(r.dojoTrial.Step==0,"Paused rival cannot earn actual tactical lesson proof");
            Tap(Key.F);Tap(Key.R);await Frames();
            Need(r.dojoDuel&&r.dojoTrial.Step==0,"Actual F resume and R reset");
            foe=r.foes[0];foe.Delay=100;
            Basic();await Until(()=>r.dojoTrial.Step==1&&r.flow.CanLink(r.time),90,
                "Actual confirmed grounded opener and legal link window");
            Tap(Key.Space);await Until(()=>r.dojoTrial.Step==2&&r.InFlight,30,
                "Actual Jump-linked Lift of the same rival, not a raw jump");
            Need(foe.Vertical>0,"Actual reflection has upward launch motion");
            // Use native airborne contacts. Controlled horizontal spacing
            // only if the actual shove has sent the targets out of reach;
            // actual vertical movement, chain step and contact remain native.
            for(int step=1;step<=3;step++)
            {
                await Until(()=>r.recovery<=0&&r.InFlight,60,"Actual next airy beat available "+step);
                if(Flat(foe.A.Pos-r.body.Position).Length()>2.5f)
                {
                    r.body.Position=new Vector3(foe.A.Pos.X,r.body.Position.Y,foe.A.Pos.Z+1.5f);
                    r.body.ResetPhysicsInterpolation();
                }
                before=r.dojoDamage;Basic();
                await Until(()=>r.dojoDamage>before,60,"Actual airborne basic contact "+step);
                Need(r.flow.Aerial&&r.flow.Step==step&&!r.flow.Countering,"Actual separate air-chain step "+step);
                if(step<3)Need(r.dojoTrial.Step==2,"Earlier air contacts do not count as finisher");
            }
            Need(r.dojoTrial.Complete&&foe.Hp==hp,"Actual third airborne accepted contact completes lesson");
            await Layout(new(1280,720));await Layout(new(1440,900));
            Tap(Key.H);await Frames();
            Need(r.dojoTrial.Mode==DojoTrialMode.Free&&r.dojoTrial.Step==0&&r.hud.QuestTitle==r.j.ActiveSchool!.Title,
                "Actual H returns to ordinary free rehearsal");
            if(r.dojoDuel)Tap(Key.F);await Frames();
            before=r.dojoDamage;Basic();await Until(()=>r.dojoDamage>before,90,"Actual normal free spar still works");
            Need(r.dojoTrial.Step==0,"Free spar cannot accumulate trial proof");
            // Retire rehearsal audio before normal G removes the isolated
            // world. Stop/null only this disposable child's voices after all
            // actual movement/damage/UI checks; parent owner stays intact.
            r.SetPhysicsProcess(false);
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in r.audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            Tap(Key.G);await Frames(6);
            Need(dojo==null&&panel is PathBook,"Actual G leaves rehearsal and restores arsenal");
            Need(File.ReadAllBytes(slot).SequenceEqual(archive)&&j.Xp==xp&&j.Coins==coins&&
                j.EquippedSkills().SequenceEqual(bar)&&j.ActiveSchool==school&&body.Position==position&&
                release.Charge==charge&&!j.BankaiUnlocked&&j.Cleared==0,
                "Parent real saved character, position, school, keys, gauge and progression unchanged");
            GD.Print("MIRROR TACTICAL TRIAL PASS actual isolated live AI, timed dodge and same-foe counter, qualified pair, linked launch and three native air contacts, F/R/H/G, three native sizes and untouched archive");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
