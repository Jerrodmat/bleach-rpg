using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class CoreWardGuideCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/core-ward-guide-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated core ward guide test.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckCoreWardGuide();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckCoreWardGuide()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool pass,string detail)
        {
            if(!pass)throw new InvalidOperationException(detail);
        }
        async Task Frames(int n=3)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});
            await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});
            await Frames(2);
        }
        async Task Click(Vector2 location)
        {
            var button=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Single(x=>!x.IsQueuedForDeletion()&&x.IsVisibleInTree()&&!x.Disabled&&x.Position.IsEqualApprox(location));
            button.EmitSignal(Godot.Button.SignalName.Pressed);
            await Frames();
        }
        Label WardLabel()
        {
            return panel!.FindChildren("*","Label",true,false).OfType<Label>()
                .Single(l=>!l.IsQueuedForDeletion()&&l.IsVisibleInTree()&&l.Text.Contains("Restore ")&&
                    l.Text.Contains("halve incoming damage",StringComparison.OrdinalIgnoreCase));
        }
        void CheckLabel(Label label,int heal,int duration,float boxHeight)
        {
            Need(label.Size.Y<=boxHeight+.1f,"Ward text overflowed the original detail area");
            if(baseline)
                Need(label.Text.Contains("Restore 40 HP")&&label.Text.Contains($"for {duration} seconds"),
                    "Expected fixed baseline heal text");
            else
                Need(label.Text.Contains($"Restore up to {heal} HP")&&
                    label.Text.Contains("12% base HP; min 40")&&label.Text.Contains($"for {duration} s"),
                    "Actual ward lesson does not match live effective ward");
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            foreach(int route in new[]{4,5})
            {
                string seed=ProjectSettings.GlobalizePath($"user://ward-{route}.json");
                Directory.CreateDirectory(Path.GetDirectoryName(seed)!);
                File.WriteAllText(seed,System.Text.Json.JsonSerializer.Serialize(new{
                    Route=route,Awakened=true,Level=100,Training=3,OriginStep=3,Pages=1,Cleared=3,Remembered=7
                }));
                j=Journey.Load(seed);j.StartTestRun();wardrobe=Wardrobe.Starter(route);Build();
                if(route==4)SetupNetwork();
                await Frames(4);
                body.Position=mentorPos+Vector3.Back;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                Need(Form==route&&j.Unlocked(3)&&!Online&&FieldAtPlayer().Incoming==1,
                    "Valid high-level solo ward fixture");
                foreach(int tier in new[]{0,8})
                {
                    j.SyncContract(tier);time+=20;ResetFlow();
                    life=MaxLife-Mathf.Min(200,MaxLife-20);energy=100;
                    guard=false;recovery=dash=dodge=ward=0;Array.Clear(cooldown);
                    int heal=j.Stats.WardHeal,duration=route==5?8:5;
                    Need(heal==(tier==8?40:157),"Existing scaling authority");

                    await Press(Key.F1);
                    Need(panel is SkillBook,"Actual F1 opened");
                    await Click(new Vector2(34,278)); // core ward, third collection entry
                    var f1=WardLabel();
                    CheckLabel(f1,heal,duration,119);
                    await Press(Key.F1);Need(panel==null,"Close F1");
                    await Press(Key.L);Need(panel is ArtsBook,"Actual L opened");
                    await Click(new Vector2(40,348)); // slot3 in ArtsBook
                    CheckLabel(WardLabel(),heal,duration,89);
                    await Press(Key.Escape);Need(panel==null,"Close L");

                    // Directly use the actual core art dispatch in the existing
                    // effective sync state, not a hypothetical damage formula.
                    float before=life;
                    Attack(3);
                    Need(Mathf.Abs(life-(before+heal))<.001f&&ward==duration&&
                        energy==70&&cooldown[2]==12,"Actual heal / ward / spirit / cooldown");
                    float wardedHp=life;
                    Hurt(20);
                    Need(Mathf.Abs(life-(wardedHp-10))<.001f,"Actual ward halves incoming damage");
                    GD.Print($"CORE WARD GUIDE {(baseline?"BASELINE":"PASS")} route={route} level={j.CombatLevel} displayed={(baseline?40:heal)} actualHeal={heal} seconds={duration}");
                }
            }
            GD.Print($"CORE WARD GUIDE {(baseline?"BASELINE":"CHECK")} COMPLETE actual F1/L labels; live heal 157/40; exact 5s/8s, SP, cooldown, incoming damage");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
