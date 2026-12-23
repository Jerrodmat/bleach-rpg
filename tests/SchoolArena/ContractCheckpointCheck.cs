using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class ContractCheckpointCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/contract-checkpoint-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated contract-checkpoint-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckContractCheckpoints();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckContractCheckpoints()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});await Frames();
        }
        T Find<T>(string name) where T:Control=>panel!.FindChildren(name,"",true,false).OfType<T>()
            .Single(n=>n.IsVisibleInTree()&&!n.IsQueuedForDeletion());
        async Task Click(Func<Button,bool> pred)
        {
            var button=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&!b.Disabled&&pred(b));
            button.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        bool LabelHas(string s)=>panel!.FindChildren("*","Label",true,false).OfType<Label>()
            .Any(l=>l.IsVisibleInTree()&&!l.IsQueuedForDeletion()&&l.Text.Contains(s));
        void Safe()
        {
            ResetFlow();guard=false;recovery=dodge=dash=0;time+=5;
            body.Position=mentorPos+Vector3.Back;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            world.Stream(body.Position,Vector3.Zero);UpdateHud();
        }
        async Task Layout(int width,int height,int columns)
        {
            panel!.Size=new(width,height);await Frames(8);
            var grid=Find<GridContainer>("ContractCheckpointGrid");var scroll=Find<ScrollContainer>("LedgerScroll");
            Need(grid.Columns==columns&&scroll.HorizontalScrollMode==ScrollContainer.ScrollMode.Disabled,
                "Actual responsive shared ink-ledger grid");
            var first=Find<PanelContainer>("Checkpoint8").GetGlobalRect();
            var second=Find<PanelContainer>("Checkpoint10").GetGlobalRect();
            var clip=scroll.GetGlobalRect();
            Need(grid.GetGlobalRect().Size.X<=clip.Size.X+1&&first.Position.X>=clip.Position.X-.5f&&
                first.End.X<=clip.End.X+.5f&&second.Position.X>=clip.Position.X-.5f&&second.End.X<=clip.End.X+.5f,
                "Native checkpoint cards fit viewport without horizontal scroll");
            Need(columns==2?second.Position.X>=first.End.X:second.Position.Y>=first.End.Y,"Cards do not overlap");
            foreach(int tier in new[]{8,10})
            {
                var label=Find<Label>("CheckpointReward"+tier);var b=Find<Button>("CheckpointReview"+tier);
                Need(label.GetThemeFontSize("font_size")>=15&&label.Size.X<=b.Size.X+1&&
                    b.GetThemeFont("font").GetStringSize(b.Text,fontSize:b.GetThemeFontSize("font_size")).X<=b.Size.X-8,
                    "Native reward and resume controls fit at "+width);
            }
            GD.Print($"CONTRACT CHECKPOINT GRID {width}x{height} columns {columns} first={first} second={second}");
        }
        async Task ClearWave(int expected)
        {
            var pack=foes.Where(f=>f.ContractKind>=0&&f.Hp>0).ToArray();
            Need(pack.Select(f=>f.ContractKind).SequenceEqual(Contracts.Get(8).Wave(expected)),"Actual authored tier8 wave "+expected);
            foreach(var f in pack)
            {
                world.Stream(f.A.Pos,Vector3.Zero);
                var direction=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}
                    .FirstOrDefault(v=>ClearTownPath(f.A.Pos+v*2.2f,f.A.Pos));
                Need(direction!=Vector3.Zero,"Actual contact lane");
                body.Position=f.A.Pos+direction*2.2f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                focus=f;yaw=Facing(-direction);f.Hp=1;guard=false;recovery=dodge=0;energy=100;cooldown[0]=0;
                // Actual combat hit; only terminal health is shortened for QA.
                Attack(1);Need(f.Hp<=0&&cooldown[0]>0,"Actual accepted core art defeats contract foe");
                focus=null;
            }
            time+=2;TickContracts();await Frames();
        }
        int Earned()=> (j.Level-1)*(10*j.Level+40)+j.Xp;
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://contract-checkpoint-source.json");
            // Return from all three story guardians, with existing first clear
            // of tier8 and one real paid wave of the next tier.
            var receipts=new int[Contracts.Count];receipts[0]=3;receipts[1]=1;
            File.WriteAllText(file,System.Text.Json.JsonSerializer.Serialize(new{
                Route=1,Awakened=true,Level=20,Training=3,OriginStep=3,Pages=5,Cleared=3,Realm=0,
                Examined=new[]{true,true,true},ContractReceipts=receipts
            }));
            var next=Journey.Load(file);Need(next.ContractTier==10&&next.ContractCleared(8)&&next.ContractStep(8)==0&&next.ContractStep(10)==1,
                "Valid post-story campaign and partial current hunt");
            var look=Wardrobe.Starter(1);look.Name="Contract checkpoint QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated character slot");
            EnterJourney(slot,next,look);await Frames();Safe();
            int tokens0=j.ContractTokens(0),tokens1=j.ContractTokens(1),initialXp=Earned();
            int total=j.ContractXp(8),advance=(total+2)/5;
            // Actual earlier rematch selected from the normal browse route.
            await Press(Key.F2);Need(LabelHas(Contracts.Get(10).Name),"Actual F2 default follows current tier");
            await Click(b=>b.Text.StartsWith("Browse contracts"));
            await Click(b=>b.Text.Contains(Contracts.Get(8).Name));
            await Click(b=>b.Text.StartsWith("Deploy"));
            Need(ContractActive&&contractTier==8&&contractStep==0,"Actual rematch deployed");
            await ClearWave(0);
            Need(ContractActive&&contractStep==1&&j.ContractStep(8)==1&&Earned()==initialXp+advance&&
                j.ContractTokens(0)==tokens0,"Actual wave receipt grants only original rematch XP");
            await Press(Key.F2);await Click(b=>b.Text.StartsWith("Leave hunt"));
            Need(!ContractActive&&j.ContractStep(8)==1&&hud.Message.Contains("Saved checkpoints")&&j.ContractTokens(0)==tokens0,
                "Pause retains actual earlier receipt and precise F2 route");
            Safe();
            var saved=ExistingCharacters().Single(s=>s.Path==slot);
            Need(saved.Journey.ContractStep(8)==1&&saved.Journey.ContractStep(10)==1&&saved.Journey.ContractTier==10,
                "Actual archive has both incomplete receipts, no default progression shift");
            EnterJourney(slot,saved.Journey,saved.Wardrobe);await Frames();Safe();
            await Press(Key.F2);
            Need(LabelHas(Contracts.Get(10).Name)&&Find<Button>("ContractSavedCheckpoints").Text.EndsWith("2"),
                "Actual F2 default still current but two recovered saved checkpoints visible");
            await Click(b=>b.Name=="ContractSavedCheckpoints");
            Need(panel?.Name=="ContractCheckpoints"&&Find<Label>("CheckpointWave8").Text.Contains("Wave 2 of 3")&&
                Find<Label>("CheckpointWave10").Text.Contains("Wave 2 of 3")&&
                Find<Label>("CheckpointReward8").Text.StartsWith($"{total-advance} XP")&&
                Find<Label>("CheckpointReward10").Text.StartsWith($"{j.ContractRemainingXp(10,1)} XP"),
                "Accurate two checkpoint cards from persisted actual ledger");
            foreach(int tier in new[]{8,10})
            {
                var progress=Find<Control>("CheckpointProgress"+tier);
                Need(progress.GetMeta("done").AsInt32()==1&&progress.GetMeta("total").AsInt32()==3,"Actual saved-wave visual progress");
            }
            await Layout(1280,720,2);await Layout(820,620,1);
            await Click(b=>b.Name=="CheckpointReview8");
            Need(LabelHas(Contracts.Get(8).Name)&&LabelHas("Rematch")&&!ContractActive&&j.ContractStep(8)==1,"Review selects exact earlier hunt, no auto deploy");
            await Click(b=>b.Text.StartsWith("Resume at wave 2"));
            Need(ContractActive&&contractTier==8&&contractStep==1&&Earned()==initialXp+advance&&j.ContractTokens(0)==tokens0,
                "Actual resume starts second wave; no replayed credit");
            await ClearWave(1);Need(contractStep==2&&j.ContractStep(8)==2&&Earned()==initialXp+2*advance,"Second genuine receipt");
            await ClearWave(2);Need(!ContractActive&&j.ContractStep(8)==0&&Earned()==initialXp+total&&
                j.ContractTokens(0)==tokens0+1&&j.ContractTokens(1)==tokens1&&j.ContractStep(10)==1&&j.ContractTier==10,
                "Only one rematch token and exact original total XP; current hunt untouched");
            TickContracts();Need(j.ContractTokens(0)==tokens0+1,"No duplicate reward");
            Safe();await Press(Key.F2);await Click(b=>b.Name=="ContractSavedCheckpoints");
            Need(!panel!.FindChildren("Checkpoint8","",true,false).Any()&&Find<PanelContainer>("Checkpoint10")!=null,
                "Completed rematch naturally disappears; still-partial current hunt remains");
            saved=ExistingCharacters().Single(s=>s.Path==slot);
            Need(saved.Journey.ContractTokens(0)==tokens0+1&&saved.Journey.SavedContractCheckpoints().SequenceEqual(new[]{10}),"Actual final archive receipts");
            GD.Print("CONTRACT CHECKPOINT PASS native F2 rematch resume after reload, real waves and exact rewards, current route unchanged; two native layouts");GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
