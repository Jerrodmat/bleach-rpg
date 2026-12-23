using Godot;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Adventure;

public partial class PitchCatchCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/pitch-catch-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated pitch-catch-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckPitchCatch();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
    internal void LiveFrame(double dt)=>base._PhysicsProcess(dt);
}

public partial class Expedition
{
    protected async Task CheckPitchCatch()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        var held=new HashSet<Key>();
        void KeyState(Key key,bool pressed)
        {
            if(pressed?!held.Add(key):!held.Remove(key))return;
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=pressed});
        }
        void Stop(){foreach(Key key in held.ToArray())KeyState(key,false);}
        async Task Frames(int n=1,bool live=true)
        {
            for(int i=0;i<n;i++)
            {
                await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
                if(live)((PitchCatchCheck)this).LiveFrame(1f/60);
            }
        }
        async Task Tap(Key key){KeyState(key,true);await Frames();KeyState(key,false);await Frames(2);}
        async Task Until(Func<bool> done,int budget,string detail)
        {
            for(int n=0;n<budget&&!done();n++)await Frames();
            Need(done(),detail+" at "+body.Position+" phase="+pitchCatch?.Phase+" age="+pitchCatch?.Age);
        }
        Button[] Choices()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&!b.Disabled).ToArray();
        bool Has(string title)=>panel!=null&&Choices().Any(b=>b.Text==title);
        async Task Click(string title)
        {
            Need(Has(title),"Actual real choice "+title+" among "+string.Join(" | ",Choices().Select(b=>b.Text)));
            Choices().Single(b=>b.Text==title).EmitSignal(Godot.Button.SignalName.Pressed);await Frames(4);
        }
        void HideFoes()
        {
            foreach(var f in foes){f.Recover();ClearWarning(f);f.Hp=0;f.Respawn=10000;f.A.Root.Hide();}
        }
        async Task GroundAt(Vector3 point)
        {
            Stop();Close();ResetFlow();ResetReiatsu();time+=4;guard=false;recovery=dodge=dash=ward=0;focus=null;
            HideFoes();world.Stream(point,Vector3.Zero);body.Position=point+Vector3.Up*.22f;
            body.ResetPhysicsInterpolation();
            for(int i=0;i<15;i++){await Frames(1,false);body.Velocity=Vector3.Down*4;body.MoveAndSlide();}
            body.Velocity=Vector3.Zero;
            Need(body.IsOnFloor()&&!InFlight&&!Flying&&body.Position.DistanceTo(point)<.7f,"Actual native ground at "+point+" got "+body.Position);
            await Frames(3);
        }
        async Task WalkTo(Vector3 point)
        {
            var start=body.Position;
            for(int i=0;i<150&&Flat(point-body.Position).Length()>.28f;i++)
            {
                var prior=body.Position;
                yaw=Facing(Flat(point-prior));KeyState(Key.W,true);await Frames();
                Need(body.IsOnFloor()&&prior.DistanceTo(body.Position)<.32f&&PitchCatchActive,
                    "Actual W grounded swept catch movement");
            }
            Stop();await Frames(4);
            Need(Flat(point-body.Position).Length()<.65f&&start.DistanceTo(body.Position)>2,
                "Actual walked to authored catch circle "+start+" -> "+body.Position+" target "+point);
        }
        var club=new Vector3(149.5f,0,-22.4f);
        async Task OpenClub()
        {
            await GroundAt(club);
            world.LocalTimeOffset=Mathf.PosMod(14*60-840-WorldTime,1440);await Frames(5);
            Need(gathering=="Field"&&friends.All(a=>a.Root.Visible)&&NearStreetPair()&&
                Prompt()=="E Join the conversation","Actual visible afternoon club interaction "+gathering+" "+Prompt());
            await Tap(Key.E);Need(panel!=null&&Has("Ask for directions"),"Actual field club conversation");
        }
        async Task StartClub()
        {
            await OpenClub();Need(Has("Play catch with the club"),"Actual restored club offers optional activity");
            await Click("Play catch with the club");
            Need(PitchCatchActive&&pitchCatch!.Phase==PitchCatchPhase.Ready&&panel==null&&
                gathering=="Catch"&&pitchCatchRoot!.GetNode<Node3D>("ClubPracticeBall")==pitchCatchBall,
                "Actual local catch scene and original club pair taking part");
        }
        void VerifyArc(PitchCatchRun run)
        {
            var mark=CatchPoint(run.Mark);
            using var floorRay=PhysicsRayQueryParameters3D.Create(mark+Vector3.Up*3,mark-Vector3.Up,1,[body.GetRid()]);
            using var floor=GetWorld3D().DirectSpaceState.IntersectRay(floorRay);
            Need(floor.Count>0&&Mathf.Abs(floor["position"].AsVector3().Y)<.2f,"Actual clear field ground "+mark);
            Vector3 prior=CatchPoint(run.Source);
            for(int i=1;i<=16;i++)
            {
                Vector3 next=CatchPoint(PitchCatchRun.Arc(run.Source,run.Mark,i/16f));
                using var query=PhysicsRayQueryParameters3D.Create(prior,next,1,[body.GetRid()]);
                using var hit=GetWorld3D().DirectSpaceState.IntersectRay(query);
                Need(hit.Count==0,"Actual clear ball flight segment "+prior+" -> "+next);
                prior=next;
            }
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://pitch-catch-source.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":12,"Training":3,"OriginStep":3,"Pages":1,"Cleared":1,"Realm":0}""");
            var next=Journey.Load(file);
            Need(next.Awakened&&next.AtPitchRally&&next.TownVisits==0&&!next.SevenLit,"Legal original story state");
            var look=Wardrobe.Starter(1);look.Name="Catch club QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated actual character slot");
            EnterJourney(slot,next,look);HideFoes();await Frames(4);
            await OpenClub();
            Need(!Has("Play catch with the club"),"Actual pre-restoration club does not offer the after-story game");Close();
            for(int i=0;i<3;i++)
            {
                await GroundAt(StampSites[i].Point);
                Need(Prompt()=="E "+StampActions[i],"Actual stamp "+i);
                await Tap(Key.E);await Click(StampActions[i]);
                Need(j.VisitedTownSite(i),"Actual original stamp "+i+" collected");
            }
            await GroundAt(PitchBench.Point+Vector3.Back*2.7f);
            await Tap(Key.E);Need(Has("Call her from the stands"),"Actual original family solver");
            await Click("Call her from the stands");await Click("Middle seat   ·   Short, short, long");
            Need(j.SevenLit&&park!.Number.Visible,"Actual original family outcome earned");
            var earned=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(earned.SevenLit&&earned.TownVisits==3,"Actual family archive saved");
            byte[] archive=File.ReadAllBytes(slot);
            var saved=(j.Xp,j.Coins,j.StoryChapter,j.Kills,j.Cleared,j.TownVisits,j.SevenLit);

            await StartClub();
            var run=pitchCatch!;
            Need(pitchCatchSign!.Text.Contains("THROW 1/3")&&pitchCatchRing!.Visible,"Actual physical landing cue");
            VerifyArc(run);
            await Tap(Key.E);Need(run.Catches==0&&run.Phase==PitchCatchPhase.Ready,"Actual premature E cannot catch");
            await Until(()=>run.Window,280,"Actual ball descending into catch height");
            Need(pitchCatchBall!.Visible&&pitchCatchBall.Position.DistanceTo(CatchPoint(run.Ball))<.001f&&
                !run.Reach(CatchValue(body.Position)),"Actual visible ball and remote player outside catch range");
            await Tap(Key.E);Need(run.Catches==0,"Actual wrong position E cannot catch");
            await Until(()=>run.Phase==PitchCatchPhase.Miss,60,"Actual missed thrown ball reaches ground");
            Need(pitchCatchBall!.Position.DistanceTo(CatchPoint(run.Mark)+Vector3.Up*.16f)<.001f&&
                Prompt().StartsWith("E Retry throw"),"Actual missed ball and retry prompt");
            await Tap(Key.E);
            Need(run.Catches==0&&run.Phase==PitchCatchPhase.Ready,"Actual explicit retry of same throw");
            for(int i=0;i<3;i++)
            {
                Need(run.Catches==i&&run.Phase==PitchCatchPhase.Ready,"Actual next distinct throw starts");
                VerifyArc(run);
                var target=CatchPoint(run.Mark);
                await WalkTo(target);
                await Until(()=>run.Window&&run.Reach(CatchValue(body.Position)),280,"Actual legal descending ball in reach");
                Need(Prompt().StartsWith("E Catch")&&pitchCatchBall!.Position.DistanceTo(CatchPoint(run.Ball))<.001f&&
                    pitchCatchBall.Position.DistanceTo(body.Position+Vector3.Up*1.12f)<=1.2f,
                    "Actual displayed ball is the catch contact");
                var acceptedAt=pitchCatchBall.Position;
                await Tap(Key.E);
                Need(run.Catches==i+1&&run.Phase==(i==2?PitchCatchPhase.Complete:PitchCatchPhase.Ready),
                    "Actual E accepted exactly one catch, with physical ball position "+acceptedAt);
                GD.Print($"CLUB CATCH actual throw={i+1}/3, player={body.Position}, accepted ball={acceptedAt}");
            }
            Need(!pitchCatchBall!.Visible&&Prompt().StartsWith("E Play again")&&
                archive.SequenceEqual(File.ReadAllBytes(slot))&&saved==(j.Xp,j.Coins,j.StoryChapter,j.Kills,j.Cleared,j.TownVisits,j.SevenLit),
                "Actual completed catch unchanged archive/XP/coins and story");
            await Tap(Key.E);Need(pitchCatchActiveForFixture(),"Actual explicit replay begins fresh session");
            await Tap(Key.Backspace);Need(!PitchCatchActive&&pitchCatch==null,"Actual Backspace cancels without altering other activities");
            await StartClub();
            await Tap(Key.F);Need(!PitchCatchActive&&pitchCatch==null,"Actual takeoff cancels catch without blocking flight");
            Need(archive.SequenceEqual(File.ReadAllBytes(slot))&&saved==(j.Xp,j.Coins,j.StoryChapter,j.Kills,j.Cleared,j.TownVisits,j.SevenLit),
                "Actual replay/cancel/flight never save or grant rewards");
            GD.Print("PITCH CATCH PASS actual club before/after earned SevenLit, safe rays, miss/retry/three genuine moving catches, cancel, flight and exact unchanged archive");
            Stop();
            if(IsInstanceValid(pitchMoment))pitchMoment!.QueueFree();
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6,false);
            Need(!GodotObject.IsInstanceValid(audio),"Actual isolated audio owner retired");
            GetTree().Quit();
        }
        catch(Exception e){Stop();GD.PrintErr(e.ToString());GetTree().Quit(1);}
        bool pitchCatchActiveForFixture()=>PitchCatchActive&&pitchCatch!.Catches==0&&pitchCatch.Phase==PitchCatchPhase.Ready;
    }
}
