using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class CourseWayfindingCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/course-wayfinding-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated course-wayfinding-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckCourseWayfinding();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckCourseWayfinding()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        async Task Click(string text)
        {
            var b=panel!.FindChildren("*","Button",true,false).OfType<Button>().Single(x=>
                x.IsVisibleInTree()&&!x.IsQueuedForDeletion()&&!x.Disabled&&x.Text.Contains(text,StringComparison.Ordinal));
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        T Find<T>(string name) where T:Node=>panel!.FindChild(name,true,false) as T??throw new InvalidOperationException("Missing "+name);
        void Current(int gate)
        {
            UpdateHud();Need(courseGate!=null&&checkpoint==gate&&trackedMapGoal==Course[gate]&&
                hud.Tracked is {Total:6} step&&step.Done==Math.Max(0,gate-1)&&hud.Bearing==BearingTo(Course[gate]),
                "Actual gate tracker and completed timed gate count");
            Need(hud.Objective.Contains("Z Map · Backspace Cancel")&&hud.Objective.Contains($"Gate height {Course[gate].Y:0} m"),"Actual next action and gate elevation");
            if(gate==0)Need(hud.Objective.Contains("begin the clock")&&hud.Objective.Contains("30 movement XP")&&!hud.QuestTitle.Contains(" s"),"Prestart timer and reward accurately labeled");
            else Need(hud.Objective.Contains($"Gate {gate} / 6")&&hud.QuestTitle.Contains(" s"),"Actual next timed gate and elapsed display");
        }
        async Task MapLayout(int width,int height,int gate)
        {
            Need(panel?.Name=="KarakuraMap","Actual Z map");panel!.Size=new(width,height);await Frames(6);
            var sheet=Find<Control>("TownMapSheet");var marker=Find<Control>("TrackedObjectiveMapMarker");
            var goal=Course[gate];var projected=new Vector2(324+goal.X*1.32f,368+goal.Z*1.32f).Clamp(new Vector2(41,120),new Vector2(711,556));
            Need(marker.GetMeta("world_goal").AsVector3()==goal&&marker.Position+new Vector2(14,14)==projected,
                "Native map diamond is exactly current gate and existing map projection");
            var caption=Find<Label>("TrackedObjectiveMapCaption");Need(caption.Text.StartsWith("◇ Circuit")&&caption.Text.Contains(gate==0?"Start ring":$"Gate {gate} / 6"),
                "Actual course map caption");
            var hint=Find<Label>("MapHeaderHint");Need(hint.Text.Contains("Gold gate")&&hint.GetThemeFont("font").GetStringSize(hint.Text,fontSize:hint.GetThemeFontSize("font_size")).X<=hint.Size.X-2,
                "Measured current gate header within bounds");
            if(townPin!=null)Need(hint.Text.Contains("Green pin"),"Explicit pin and current circuit distinguished");
            var r=marker.GetGlobalRect();Need(r.Position.X>=0&&r.Position.Y>=0&&r.End.X<=width&&r.End.Y<=height&&sheet.Scale.X>0,
                "Native actual map marker stays visible at tested viewport");
            GD.Print($"COURSE MAP {width}x{height} gate {gate} position {marker.Position} world {goal} pin {townPin?.Name??"none"}");
        }
        void Sweep()
        {
            var gate=courseGate??throw new InvalidOperationException("No current gate");
            var center=gate.Position;
            // Exact swept chest segment crosses the real ring. Native gate
            // trigger owns advancement/clock/reward; freeze AI and flight
            // physics only to supply deterministic motion sample endpoints.
            var before=center-Vector3.Up+Vector3.Left*6;
            body.Position=center-Vector3.Up+Vector3.Right*6;body.ResetPhysicsInterpolation();
            TickCourse(before);
        }
        async Task Begin()
        {
            await Press(Key.N);Need(panel is MovementMenu,"Actual N movement menu");
            await Click("Start course");Need(panel==null&&courseGate!=null&&checkpoint==0,"Actual existing Start course action");
            Current(0);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://course-wayfinding.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":1,"Cleared":3,"MovementXp":20}""");
            j=Journey.Load(file);j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();await Frames();
            body.Position=mentorPos+Vector3.Back;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();time=20;focus=null;recovery=dodge=0;UpdateHud();
            int movement=j.MovementScore;var saved=j.Movement;Need(j.BestCircuitMs==0&&movement==20,"Actual unspent novice fixture state");
            await Begin();
            // Both the existing J action and direct Z use the real current
            // course, not an accidentally re-resolved stale story objective.
            await Press(Key.J);Need(panel?.Name=="JourneyOverview","Actual J overview");
            var current=Find<Control>("CurrentObjective");Need(current.FindChildren("*","Label",true,false).OfType<Label>().Any(x=>x.Text.Contains("Cross the start ring")),"Actual J course objective");
            await Click("Course map");await MapLayout(1280,720,0);await MapLayout(820,620,0);
            await Click("River bridge");Need(panel==null&&townPin?.Name=="River bridge"&&checkpoint==0,"Actual distinct explicit pin preserved alongside course");
            time+=5;float start=time;Sweep();Need(checkpoint==1&&startedRun==start,"Timer starts only at actual first crossed gate");Current(1);
            await Press(Key.Z);await MapLayout(1280,720,1);await MapLayout(820,620,1);
            await Press(Key.Z);Need(panel==null&&townPin?.Name=="River bridge","Actual Z toggle preserves pin and course");
            time=startedRun+37;Current(1);Need(hud.Objective.Contains("Time target missed")&&hud.Objective.Contains("15 movement XP")&&j.MovementScore==movement,
                "Late course remains active, accurately advertises existing smaller reward");
            await Press(Key.Backspace);UpdateHud();Need(courseGate==null&&j.MovementScore==movement&&j.BestCircuitMs==0&&
                townPin?.Name=="River bridge"&&hud.Tracked?.Heading=="Map pin","Actual cancel restores prior pin without reward or timer commit");
            await Press(Key.Z);Need(panel!.FindChild("TrackedObjectiveMapMarker",true,false)==null,"Original explicit pin map resumes, no stale gold course marker");await Press(Key.Z);
            // Real new course and every existing swept gate. Completion still
            // writes exactly the ordinary time and nominal movement XP.
            body.Position=mentorPos+Vector3.Back;body.ResetPhysicsInterpolation();time+=10;UpdateHud();
            await Begin();Sweep();float started=startedRun;
            for(int gate=1;gate<Course.Length;gate++)
            {
                time=started+gate*4;Current(gate);Sweep();
            }
            UpdateHud();Need(courseGate==null&&j.MovementScore==movement+30&&j.BestCircuitMs==24000&&j.Movement==saved&&
                townPin?.Name=="River bridge"&&hud.Tracked?.Heading=="Map pin","Actual timely completion unchanged reward/best/gear and prior pin restored");
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int drainFrames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);drainFrames++;}
            while(drainFrames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            GD.Print($"COURSE WAYFINDING PASS real N/J/Z, actual swept gates, late/cancel and complete: {movement}->{j.MovementScore} XP best {j.BestCircuitMs}ms; no pixel claim");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
