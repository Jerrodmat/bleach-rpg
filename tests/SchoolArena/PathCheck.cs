// Optional engine fixture. Run in an isolated profile as described in README.md.
using Godot;
namespace Adventure;

public partial class PathCheck : Expedition
{
    public override void _Ready()
    {
        if(!ProjectSettings.GlobalizePath("user://").Replace('\\','/').Contains("/.godot/path-test/"))
            throw new InvalidOperationException("Use the disposable path-test profile.");
        base._Ready();
        Callable.From(CheckPath).CallDeferred();
    }
}

public partial class Expedition
{
    protected async void CheckPath()
    {
        async Task Wait(int frames)
        {
            for(int i=0;i<frames;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        async Task Shot(string name)
        {
            await Wait(5);
            if(DisplayServer.GetName()=="headless")return;
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var image=GetViewport().GetTexture().GetImage();
            image.SavePng(ProjectSettings.GlobalizePath("res://.godot/path-test/"+name+".png"));
        }
        static void KeyPress(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=true});
            Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=false});
        }
        void Click(string caption)
        {
            var button=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .First(b=>b.IsVisibleInTree() && !b.Disabled && b.Text.StartsWith(caption));
            button.EmitSignal(Godot.Button.SignalName.Pressed);
        }
        static void Check(bool result,string msg)
        {
            if(!result)throw new Exception(msg);
        }
        try
        {
            var student=Journey.Begin(1);
            var look=Wardrobe.Starter(1);
            look.Name="Kaede";
            EnterJourney(characters.Create(student,look)!,student,look);
            await Shot("opening");
            KeyPress(Key.G);
            await Shot("path");
            Click("+");
            Check(j.Available==0,"Focus");
            Click("Explore");
            await Shot("arsenal");
            var query=panel!.FindChildren("*","LineEdit",true,false).OfType<LineEdit>().First();
            query.Text="Hyorinmaru";
            query.EmitSignal(LineEdit.SignalName.TextChanged,query.Text);
            await Shot("search");
            Click("Pin goal");
            Check(j.PinnedSchool!=null,"Pin");
            int index=j.Schools.ToList().FindIndex(s=>s.Name=="Hornet Moon");
            OpenPath(index);
            await Wait(3);
            Click("Try at");
            await Shot("lake");
            KeyPress(Key.V);
            await Wait(12);
            Check(dojo!.Released,"V failed");
            KeyPress((Key)((int)Key.Key0+int.Parse(dojo.j.KeyForArt(11))));
            await Shot("opener");
            await Wait(21);
            KeyPress((Key)((int)Key.Key0+int.Parse(dojo.j.KeyForArt(12))));
            await Shot("finale");
            GD.Print($"PAIR count {dojo.dojoCombos}, damage {dojo.dojoDamage}, hint {dojo.hud.Message}");
            Check(dojo.dojoCombos==1,"Pair failed");
            KeyPress(Key.R);
            await Wait(4);
            Check(!dojo.Released && dojo.dojoDamage==0,"Reset");
            KeyPress(Key.F);
            await Wait(92);
            Check(dojo.dojoDuel,"Rival");
            KeyPress(Key.Escape);
            await Wait(6);
            Check(dojo==null && panel is PathBook && j==student && j.Level==1 && !j.ReleaseUnlocked && j.ActiveSchool==null,"Escape");
            KeyPress(Key.Escape);
            await Wait(5);
            body.Position=OpeningTarget+Vector3.Back*1.9f;
            KeyPress(Key.E);
            await Wait(5);
            Click("Protect the class");
            await Wait(5);
            var enemy=foes[^1];
            body.Position=enemy.A.Pos+Vector3.Back*2;
            KeyPress(Key.Tab);
            await Wait(4);
            KeyPress(Key.Key1);
            await Wait(52);
            for(int i=0;i<4 && enemy.Hp>0;i++)
            {
                InputStrike(0);
                await Wait(46);
            }
            Check(j.Opening==OpeningStep.Echo,"First hunt");
            await Shot("echo");
            body.Position=OpeningTarget+Vector3.Back*1.8f;
            await Wait(4);
            KeyPress(Key.E);
            await Wait(5);
            Click("Search her school papers");
            await Wait(12);
            Check(j.Opening==OpeningStep.Ambush,"Opening choice");
            await Shot("ambush");
            Check(j.ActiveTalent==Talent.Mercy,"Choice perk");
            var hunter=foes[^1];
            body.Position=hunter.A.Pos+Vector3.Back*2.2f;
            KeyPress(Key.Tab);
            await Wait(4);
            KeyPress(Key.Key1);
            await Wait(19);
            if(!drain!.Active){InputStrike(0);await Wait(31);}
            Check(drain.Active,"Ambush drain");
            await Shot("drain");
            KeyPress(Key.Key2);
            await Wait(22);
            Check(drain.Stage==DrainStage.Broken,"Interrupt");
            for(int i=0;i<8 && (j.OpeningFight||j.AcademySpar);i++)
            {
                body.Position=foes[^1].A.Pos+Vector3.Back*1.8f;
                if(focus==null)ToggleFocus();
                InputStrike(j.AcademySpar && j.OriginStep==1 ? 1 : 0);
                await Wait(33);
            }
            Check(j.AcademyLesson,"Sword forms");
            var bell=new BellflowerTrial(1);
            while(!bell.Won){bell.Tick(bell.Impact);bell.Answer();}
            Check(j.AcceptBellflower(bell),"Lesson");
            ShowOpeningStep();
            KeyPress(Key.V);
            await Wait(5);
            body.Position=OpeningTarget+Vector3.Back*1.5f;
            KeyPress(Key.E);
            await Wait(4);
            Click("Enter Karakura");
            await Wait(5);
            Click("Continue");
            await Shot("choice");
            Check(release.Charge==100,"Graduation charge");
            Click("Keep distance");
            Check(j.ActiveSchool?.Title=="Senbonzakura","Recommended style");
            await Wait(6);
            await Shot("field");
            OpenPath();
            await Shot("after");
            OpenPath(index);
            await Wait(3);
            Click("Equip");
            Check(j.ActiveSchool==j.Schools[index],"Equip");
            await Shot("equipped");
            KeyPress(Key.Escape);
            await Wait(5);
            body.Position=foes[2].A.Pos+Vector3.Back*2.8f;
            KeyPress(Key.Tab);
            await Wait(4);
            KeyPress(Key.V);
            await Wait(10);
            KeyPress((Key)((int)Key.Key0+int.Parse(j.KeyForArt(11))));
            await Wait(23);
            KeyPress((Key)((int)Key.Key0+int.Parse(j.KeyForArt(12))));
            await Shot("proof");
            Check(j.Proven(j.Schools[index]),"Live pair reward");
            foreach(int route in new[]{2,3,4,5})
            {
                var journey=Journey.Begin(route);
                journey.StartTestRun();
                EnterJourney("",journey,Wardrobe.Starter(route));
                await Wait(5);
                OpenPath();
                await Wait(4);
                TrySchool(j.Schools.Length-1);
                await Wait(6);
                KeyPress(Key.V);
                await Wait(15);
                Check(dojo!.Released && dojo.j.Route==route,"Origin "+route);
                KeyPress(Key.Escape);
                await Wait(4);
            }
            GD.Print("PATH CHECK COMPLETE");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
    }
}
