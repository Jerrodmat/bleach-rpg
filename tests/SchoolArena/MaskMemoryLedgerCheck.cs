using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class MaskMemoryLedgerCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/mask-memory-ledger-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated mask-memory-ledger-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckMaskMemoryLedger();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckMaskMemoryLedger()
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
        void Mark(ArrancarAspect aspect,bool memory,bool signature,bool accepted)
        {
            string id=aspect.ToString();
            Need(Find<Label>("MaskMemory"+id).Text=="MEMORY   ·   "+(memory?"Restored":"Not restored")&&
                Find<Label>("MaskSignature"+id).Text=="SIGNATURE   ·   "+(signature?"Carved":accepted?"Not carved":"Accept commission first")&&
                j.HasArrancarSignature(aspect)==signature,"Independent authoritative memory/signature "+id);
        }
        void Totals(int memory,int signature)
        {
            Need(Find<Control>("MaskMemoriesProgress").GetMeta("done").AsInt32()==memory&&
                Find<Control>("MaskSignaturesProgress").GetMeta("done").AsInt32()==signature&&
                Find<Label>("MaskMemoriesCount").Text.Contains(memory+"/3")&&
                Find<Label>("MaskSignaturesCount").Text.Contains(signature+"/3")&&
                Find<Label>("MaskNextAction").Text==j.ArrancarQuestHint,"Actual independent progress and next gate");
        }
        async Task Layout(int width,int height,int columns)
        {
            panel!.Size=new(width,height);await Frames(8);
            var grid=Find<GridContainer>("MaskBeastGrid");var scroll=Find<ScrollContainer>("LedgerScroll");
            Need(grid.Columns==columns&&scroll.HorizontalScrollMode==ScrollContainer.ScrollMode.Disabled,"Native responsive grid");
            var bounds=scroll.GetGlobalRect();Rect2? prior=null;int n=0;
            foreach(var aspect in Enum.GetValues<ArrancarAspect>())
            {
                string id=aspect.ToString();var c=Find<PanelContainer>("MaskBeast"+id).GetGlobalRect();
                Need(c.Position.X>=bounds.Position.X-.5f&&c.End.X<=bounds.End.X+.5f,"Native card fits scroll width");
                if(prior is {} before)Need(columns==1||n%columns==0?c.Position.Y>=before.End.Y:c.Position.X>=before.End.X,"Native cards do not overlap");
                n++;prior=c;
                var label=Find<Label>("MaskAction"+id);var b=Find<Button>("MaskEquip"+id);
                Need(label.GetThemeFontSize("font_size")>=16&&label.GetGlobalRect().End.Y<=b.GetGlobalRect().Position.Y&&
                    b.GetThemeFont("font").GetStringSize(b.Text,fontSize:b.GetThemeFontSize("font_size")).X<=b.Size.X-8,
                    "Actual action and equipped beast controls readable");
            }
            GD.Print($"MASK MEMORY GRID {width}x{height} columns {columns}");
        }
        void Safe()
        {
            if(Released)TickRelease(ReleaseState.Duration+.1f);
            ResetFlow();ResetReiatsu();time+=5;guard=false;recovery=dodge=dash=0;
            body.Position=mentorPos+Vector3.Back;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            world.Stream(body.Position,Vector3.Zero);UpdateHud();
            Need(!MaskInCombat,"Actual safety gate");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            // Legal returning Arrancar after actual earlier first commission, with
            // no recovered memories or second-commission proofs yet.
            string file=ProjectSettings.GlobalizePath("user://mask-memory-ledger-source.json");
            File.WriteAllText(file,"""{"Route":5,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":2,"Realm":0,"ArrancarSchema":1,"MaskCarving":2,"PriceStrokes":2}""");
            var next=Journey.Load(file);var school=next.Schools.Single(s=>s.Name=="Blue Prowler");
            Need(next.ResurreccionUnlocked&&!next.SegundaEtapa&&!next.ArrancarQuestStarted&&next.Memories==Journey.Memory.None&&
                next.ArrancarQuestCount==0&&next.Study(Array.IndexOf(next.Schools,school)),"Legal post-release checkpoint with school");
            var look=Wardrobe.Starter(5);look.Name="Mask memory QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated character slot");
            EnterJourney(slot,next,look);await Frames();Safe();
            string finale=j.TechniqueFor(12,false).Name;
            int xp=j.Xp,coins=j.Coins;
            await Press(Key.F1);await Click(b=>b.Name=="SkillChoice1");await Click(b=>b.Name=="SkillContextAction");
            Need(j.KeyForArt(1)=="Equip via F1","Actual missing required core art key");
            var bar=j.EquippedSkills();await Press(Key.F1);await Press(Key.M);
            Need(panel?.Name=="MaskMemoryLedger","Actual M post-release ledger");
            Totals(0,0);Mark(ArrancarAspect.Halcon,false,false,false);Mark(ArrancarAspect.Escorpion,false,false,false);Mark(ArrancarAspect.Toro,false,false,false);
            Need(Find<Label>("MaskActionEscorpion").Text.StartsWith("Not on hotbar")&&
                Find<Label>("MaskReleaseContext").Text.Contains(school.Title)&&Find<Label>("MaskReleaseContext").Text.Contains(finale),
                "Existing school release precedence and missing actual art key");
            await Layout(1280,720,2);await Layout(820,620,1);
            Need(j.Aspect==ArrancarAspect.Halcon&&!j.ArrancarQuestStarted&&j.Xp==xp&&j.Coins==coins&&bar.SequenceEqual(j.EquippedSkills()),
                "Passive preview makes no loadout, quest or reward changes");
            await Click(b=>b.Name=="MaskBindEscorpion");
            Need(panel is SkillBook&&Find<Label>("SelectedSkillTitle").Text==j.Skill(1)&&bar.SequenceEqual(j.EquippedSkills()),
                "Real F1 selected Bala, no auto-bind");
            await Press(Key.Key0);Need(j.KeyForArt(1)=="0","Explicit actual key binding");
            await Press(Key.F1);

            var target=foes[2];foreach(var other in foes.Where(f=>f!=target)){other.Hp=0;other.A.Root.Hide();}
            var origin=new Vector3(0,0,-10);var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}
                .FirstOrDefault(v=>ClearTownPath(origin,origin+v*8));
            Need(axis!=Vector3.Zero,"Actual clear field cast lane");
            void Aim(float distance)
            {
                time+=2;ResetFlow();guard=false;ward=dodge=dash=recovery=0;energy=100;Array.Clear(cooldown);
                world.Stream(origin,Vector3.Zero);body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                target.Recover();ClearWarning(target);target.Hp=target.Max=100000;target.Delay=100;target.CastUntil=0;
                target.A.Pos=origin+axis*distance;focus=target;yaw=Facing(axis);
            }
            async Task Art(int art,float distance)
            {
                Aim(distance);int hp=target.Hp;
                Need(int.TryParse(j.KeyForArt(art),out int key),"Actual bound required art");
                await Press((Key)((int)Key.Key0+key));
                Need(target.Hp<hp,"Actual live core art damage "+art);
            }
            async Task Charge()
            {
                Need(!Released,"Charge only after release");
                for(int i=0;i<5&&release.Charge<100;i++)await Art(1,8);
                Need(release.Charge==100,"Gauge earned by actual unreleased Bala hits");
                await Press(Key.V);Need(Released&&!release.Segunda,"Actual first V");
            }
            await Charge();Need(j.Memories==Journey.Memory.None&&j.ArrancarQuestCount==0,"Unreleased hits do not restore memories");
            await Art(1,8);await Art(2,2.1f);
            Need(j.Aspect==ArrancarAspect.Halcon&&j.Memories==(Journey.Memory.Sting|Journey.Memory.Horn)&&
                !j.ArrancarQuestStarted&&j.ArrancarQuestCount==0,"Actual two restored memories under a different beast before accepting commission");
            // Real active release blocks aspect even if a callback is raised.
            await Press(Key.M);Need(Find<Button>("MaskEquipToro").Disabled,"Actual release lock");
            Find<Button>("MaskEquipToro").EmitSignal(Godot.Button.SignalName.Pressed);
            Need(j.Aspect==ArrancarAspect.Halcon,"Release lock enforced");
            await Press(Key.Escape);Safe();await Press(Key.M);Totals(2,0);
            Mark(ArrancarAspect.Escorpion,true,false,false);Mark(ArrancarAspect.Toro,true,false,false);
            Need(Find<Label>("MaskActionEscorpion").Text.StartsWith("0   ·"),"Actual rebound key seen in trial");
            await Click(b=>b.Name=="MaskCommissionButton");
            await Click(b=>b.Text=="Accept   ·   Let both voices speak");
            Need(j.ArrancarQuestStarted&&j.ArrancarQuestCount==0&&j.Memories==(Journey.Memory.Sting|Journey.Memory.Horn),
                "Actual commission accepted; prior memories not converted to signatures");
            await Press(Key.M);Totals(2,0);
            Mark(ArrancarAspect.Escorpion,true,false,true);Mark(ArrancarAspect.Toro,true,false,true);
            await Click(b=>b.Text=="Toro   ·   Equip");
            Need(j.Aspect==ArrancarAspect.Toro&&j.ActiveSchool==school,"Explicit beast choice; selected school retained");
            await Charge();await Art(1,8);
            Need(j.ArrancarQuestCount==0,"Actual mismatched Bala after acceptance does not carve Escorpión");
            await Art(2,2.1f);
            Need(j.ArrancarQuestCount==1&&j.HasArrancarSignature(ArrancarAspect.Toro)&&
                !j.HasArrancarSignature(ArrancarAspect.Escorpion)&&j.Memories==(Journey.Memory.Sting|Journey.Memory.Horn),
                "Real matched Crescent carves only Toro; memory total unchanged");
            Safe();await Press(Key.M);Totals(2,1);
            Mark(ArrancarAspect.Toro,true,true,true);Mark(ArrancarAspect.Escorpion,true,false,true);
            await Click(b=>b.Text=="Escorpión   ·   Equip");
            await Charge();await Art(1,8);
            Need(j.ArrancarQuestCount==2&&j.HasArrancarSignature(ArrancarAspect.Escorpion)&&!j.SegundaEtapa&&
                !j.ArrancarQuestReady&&j.ActiveSchool==school,"Actual matched Bala carves second independent signature; no premature Segunda");
            Safe();await Press(Key.M);Totals(2,2);Mark(ArrancarAspect.Halcon,false,false,true);
            Need(Find<Label>("MaskNextAction").Text.Contains("Halcón"),"Actual remaining aspect guidance");
            var saved=ExistingCharacters().Single(s=>s.Path==slot).Journey;
            Need(saved.Aspect==ArrancarAspect.Escorpion&&saved.ArrancarQuestStarted&&saved.ArrancarQuestCount==2&&
                saved.Memories==j.Memories&&saved.HasArrancarSignature(ArrancarAspect.Toro)&&
                saved.HasArrancarSignature(ArrancarAspect.Escorpion)&&!saved.HasArrancarSignature(ArrancarAspect.Halcon)&&
                saved.KeyForArt(1)=="0"&&saved.SchoolIndex==j.SchoolIndex&&!saved.SegundaEtapa,"Independent actual archive and remaining progression gate");
            // Retire transient hit FX and Dummy audio playback in this
            // disposable fixture only, after all gameplay/UI/save assertions.
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"actual isolated audio owner retired");
            GD.Print("MASK MEMORY LEDGER PASS real Bala/Crescent before commission, separate matched signatures after acceptance, V lock and equipped school, 1280/820 layouts and archive");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
