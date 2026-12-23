using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class GuardianPatternGuideCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/guardian-pattern-guide-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated guardian-pattern-guide-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckGuardianPatternGuide();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckGuardianPatternGuide()
    {
        const float dt=1f/60;
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        T Find<T>(string name) where T:Control=>panel!.FindChildren(name,"",true,false).OfType<T>()
            .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion());
        async Task Click(string name)
        {
            var b=Find<Button>(name);Need(!b.Disabled,"Actual guide action");
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        async Task Layout(int realm,int width,int height,int columns)
        {
            panel!.Size=new(width,height);await Frames(8);
            var grid=Find<GridContainer>("GuardianBeatGrid");var scroll=Find<ScrollContainer>("LedgerScroll");
            Need(grid.Columns==columns&&scroll.HorizontalScrollMode==ScrollContainer.ScrollMode.Disabled,
                "Actual responsive guardian beat row");
            var bounds=scroll.GetGlobalRect();
            Rect2? previous=null;
            for(int beat=0;beat<SignatureProgress.Count(realm);beat++)
            {
                var card=Find<PanelContainer>("GuardianBeat"+beat).GetGlobalRect();
                var diagram=Find<GuardianSignatureDiagram>("GuardianDiagram"+beat);
                var cue=Find<Label>("GuardianBeatCue"+beat);
                Need(card.Position.X>=bounds.Position.X-.5f&&card.End.X<=bounds.End.X+.5f&&
                    diagram.Size.X>200&&diagram.Size.Y>=216&&cue.GetThemeFontSize("font_size")==19,
                    "Native diagram and readable text remain inside width");
                if(previous is {} before)
                    Need(columns==1?card.Position.Y>=before.End.Y:card.Position.X>=before.End.X,"Actual cards do not overlap");
                previous=card;
            }
            GD.Print($"GUARDIAN GUIDE GRID realm {realm} {width}x{height} columns {columns} actual diagram count {SignatureProgress.Count(realm)}");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            // Check all three actual realm guides including classic and
            // returning Toll geometry. This controlled headless test proves
            // real clue access, chart structure and accepted boss phases.
            for(int realm=0;realm<3;realm++)
            {
                string file=ProjectSettings.GlobalizePath($"user://guardian-guide-{realm}.json");
                var progress=Enumerable.Range(0,3).Select(i=>i<=realm?4:0).ToArray();var examined=Enumerable.Range(0,3).Select(i=>i<realm).ToArray();
                File.WriteAllText(file,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=2,Awakened=true,Level=8,Training=3,OriginStep=3,Realm=realm,Cleared=realm,
                    Pages=1,Examined=examined,Progress=progress
                }));
                var next=Journey.Load(file);Need(next.Realm==realm&&next.NeedsClue&&!next.BossReady,"Actual not-yet-read guardian clue "+realm);
                var look=Wardrobe.Starter(2);look.Name="Guardian pattern QA "+realm;
                string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated character slot");
                EnterJourney(slot,next,look);await Frames();
                void Place(Vector3 p){world.Stream(p,Vector3.Zero);body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();}
                Place(mentorPos+Vector3.Back);UpdateHud();await Press(Key.J);
                Need(!panel!.FindChildren("GuardianPatternButton","",true,false).Any(),"No guardian pattern before actual examined clue");
                await Press(Key.J);Need(panel==null,"Actual J toggle closes");
                Place(CluePos+Vector3.Back);UpdateHud();
                Need(hud.Prompt.StartsWith("E Examine"),"Actual clue interaction prompt");
                await Press(Key.E);
                Need(!j.NeedsClue&&j.BossReady&&Find<Button>("GuardianPatternButton")!=null,"Actual E clue opens guide and ready boss");
                int xp=j.Xp,coins=j.Coins;
                var boss=Guardian??throw new InvalidOperationException("Actual current guardian missing");
                int bossHp=boss.Hp;float lifeBefore=life;
                await Click("GuardianPatternButton");Need(panel?.Name=="GuardianPatternGuide"&&Find<Label>("GuardianGateLesson").Text.StartsWith("55% HP"),"Actual guide opens from clue");
                var pattern=Toll;int beats=SignatureProgress.Count(realm);
                var marks=new Vector2[beats][];
                for(int beat=0;beat<beats;beat++)
                {
                    var diagram=Find<GuardianSignatureDiagram>("GuardianDiagram"+beat);
                    Need(Find<Label>("GuardianBeatCue"+beat).Text==SignatureProgress.Cue(realm,beat,pattern)&&
                        Find<Label>("GuardianBeatTime"+beat).Text.StartsWith($"{SignatureProgress.Seconds(realm,beat):0.##} s")&&
                        diagram.GetMeta("pattern").AsInt32()==(int)pattern,"Actual chart cue, timing and selected pattern");
                    marks[beat]=diagram.SafeMarks();
                    Need(marks[beat].All(p=>!diagram.DangerAt(p)),"Every displayed mint marker lies outside authoritative danger");
                    // Verify distinct known geometry samples, not merely copy
                    // a shape from the label. Grid outlines use the same method.
                    if(realm==0)Need(diagram.DangerAt(new(0,beat==0?0:beat==1?6:9)),"Real Toll band");
                    else if(realm==1)Need(diagram.DangerAt(beat==0?new(0,5):new(3,3)),"Real cross/X bar");
                    else Need(diagram.DangerAt(Vector2.Zero)&&marks[beat].Length==3&&
                        marks[beat].All(m=>Mathf.Abs(m.Length()-5)<.01f),"Real three refuge circles");
                }
                await Layout(realm,1280,720,beats);await Layout(realm,820,620,1);
                Need(j.Xp==xp&&j.Coins==coins&&boss.Hp==bossHp&&life==lifeBefore&&boss.SignatureUntil==0,"Guide alone changes no progression or encounter");
                await Press(Key.Escape);Place(mentorPos+Vector3.Back);UpdateHud();
                await Press(Key.J);await Click("GuardianPatternButton");Need(panel?.Name=="GuardianPatternGuide","Actual J ready-objective shortcut");
                await Press(Key.Escape);Need(panel==null,"Escape returns to field");
                // One actual accepted art crosses existing 55% gate. No
                // signature-state/timer setters. Compare every represented
                // safe marker to the actual threat before sampling a clear one.
                foreach(var f in foes.Where(f=>f!=boss)){f.Hp=0;f.A.Root.Hide();}
                boss.A.Pos=boss.Home;boss.Delay=0;var origin=boss.A.Pos;
                var dir=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}.FirstOrDefault(v=>
                    ClearTownPath(origin,origin+v*8)&&ClearTownPath(origin,origin+v*12.5f));
                Need(dir!=Vector3.Zero,"Actual clear boss approach");
                Place(origin+dir*8);ResetFlow();time=10+realm*20;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                Array.Clear(cooldown);focus=boss;boss.Hp=SignatureProgress.Gate(boss.Max)+1;
                Attack(1);Need(boss.Hp==SignatureProgress.Gate(boss.Max)&&boss.SignatureLocked&&boss.SignatureBeat==0&&boss.Sigil!=null,
                    "Actual accepted hit starts existing 55% guardian gate");
                float hp=life;int ticks=0,lastBeat=-1;float stagger=0;
                while(boss.SignatureUntil!=0&&ticks++<700)
                {
                    if(boss.SignatureLocked)
                    {
                        int beat=boss.SignatureBeat;
                        if(beat!=lastBeat)
                        {
                            lastBeat=beat;
                            var candidates=marks[beat].Select(p=>boss.A.Pos+new Vector3(p.X,0,p.Y)).ToArray();
                            Need(candidates.All(p=>!SignatureThreat(p,boss.A.Pos,beat)),"Diagram safe positions agree with actual native threat");
                            var pos=candidates.FirstOrDefault(p=>ClearTownPath(boss.A.Pos,p));
                            Need(pos!=Vector3.Zero,"At least one displayed example accessible in actual arena");
                            Place(pos);
                        }
                        Need(!SignatureThreat(body.Position,boss.A.Pos,beat)&&boss.Hp==SignatureProgress.Gate(boss.Max),
                            "Actual player on indicated safe mark, protected boss HP unchanged");
                    }
                    else if(stagger==0)
                    {
                        stagger=-boss.SignatureUntil-time;
                        Need(Mathf.Abs(stagger-SignatureProgress.Recovery)<dt+.005f,"Actual full stagger matches guide");
                    }
                    Need(life==hp,"Following diagram avoids actual signature damage");
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);TickFoe(boss,dt);
                }
                Need(ticks<700&&lastBeat==beats-1&&stagger>0&&boss.SignatureUntil==0&&boss.Sigil==null&&life==hp,
                    "All actual beat impacts and full opening finish unmodified");
                GD.Print($"GUARDIAN FIELD RECORD PASS realm={realm} beats={beats} pattern={pattern} stagger={stagger:F2}");
            }
            // The existing network pattern chooser is still authoritative:
            // classic has a safe middle on final toll; returning does not.
            foreach(var pattern in new[]{TollPattern.Classic,TollPattern.Returning,TollPattern.FootprintOnly})
            {
                var diagram=new GuardianSignatureDiagram(0,2,pattern);
                Need(diagram.DangerAt(new(0,2))==(pattern!=TollPattern.Classic)&&diagram.SafeMarks().All(p=>!diagram.DangerAt(p)),
                    "Actual final diagram geometry for every Toll pattern");
                diagram.Free();
            }
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int drainFrames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);drainFrames++;}
            while(drainFrames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            GD.Print("GUARDIAN FIELD RECORD COMPLETE 3 realms · real E and J access, native readable layouts, actual gated strikes and full stagger, no progression changed by review");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
