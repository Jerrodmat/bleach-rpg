using Godot;
using System.IO;
namespace Adventure;
public partial class DefenseReadoutCheck : Node
{
    public override void _Ready() => Callable.From(()=>{_=RunReadout();}).CallDeferred();
    static void Need(bool ok,string detail)
    {
        if(!ok)throw new InvalidOperationException("DEFENSE READOUT "+detail);
    }
    async Task RunReadout()
    {
        try
        {
            string root=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/defense-readout-test"));
            string data=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
            var args=OS.GetCmdlineUserArgs();
            bool enabled=args.Contains("defense-readout"), capture=args.Contains("defense-readout-capture");
            Need(data.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"use isolated profile");
            Need((DisplayServer.GetName()!="headless")==capture,"select capture only with a real renderer");
            if(capture)Directory.CreateDirectory(data);
            foreach(var size in new[]{new Vector2I(1280,720),new Vector2I(1920,1080)})
            {
                var view=new SubViewport{Size=size,RenderTargetUpdateMode=SubViewport.UpdateMode.Always};
                AddChild(view);
                var hud=new AdventureHud{Hp=70,MaxHp=100,Energy=44,MaxEnergy=100,NextXp=100,ArtRoute=1,
                    ArtTint=new Color("38dfcc"),SkillNames=["Shot","Wave","Ward","Burst","","","","","",""],
                    SkillIds=[1,2,3,4,0,0,0,0,0,0],Cooldowns=new float[4],StepCharge=1,StepCost=10,
                    PlayerName="Trial",QuestTitle="Practice",Objective="Watch for the next strike.",Fighting=true};
                view.AddChild(hud);
                async Task Wait()
                {
                    for(int i=0;i<3;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                }
                await Wait();
                var plate=hud.GetNodeOrNull<Control>("Ink/DefenseReadout");
                Need((plate!=null)==enabled,"unexpected flag state");
                async Task Check(string tag,string hint,string? mode)
                {
                    hud.CombatHint=hint;
                    await Wait();
                    Need(hud.CombatHint==hint&&hud.Hp==70&&hud.Energy==44&&hud.StepCharge==1,"mutated controller");
                    if(!enabled || mode==null)
                        Need(plate==null||!plate.IsVisibleInTree(),"stale overlay "+tag);
                    else
                    {
                        Need(plate!=null&&plate.IsVisibleInTree()&&plate.GetNode<Control>(mode).IsVisibleInTree()&&
                            !plate.GetNode<Control>(mode=="Center"?"Avoid":"Center").IsVisibleInTree(),"mode "+tag);
                        var rect=plate!.GetGlobalRect();
                        var bar=hud.BuildSkillBar(size);
                        Need(Mathf.Abs(rect.GetCenter().X-size.X*.5f)<1 &&
                            rect.End.Y<=(bar.CenterY-35)*bar.Scale+.01f,"skill bar clearance");
                        foreach(var c in plate.FindChildren("*","Control",true,false).OfType<Control>())
                        {
                            Need(c.MouseFilter==Control.MouseFilterEnum.Ignore,"captured pointer");
                            if(c.IsVisibleInTree()&&c is Label l)
                            {
                                int pt=l.GetThemeFontSize("font_size");
                                Need(l.GetThemeFont("font").GetStringSize(l.Text,fontSize:pt).X<=l.Size.X &&
                                    rect.Grow(.01f).Encloses(l.GetGlobalRect()),"clipped "+l.Name);
                            }
                        }
                    }
                    if(capture)
                    {
                        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                        using var image=view.GetTexture().GetImage();
                        Need(!image.IsEmpty()&&image.GetSize()==size&&
                            image.SavePng(Path.Combine(data,$"defense-{size.Y}-{tag}.png"))==Error.Ok,"capture");
                    }
                }
                await Check("idle","",null);
                await Check("warning","Dodge or parry","Avoid");
                await Check("counter","Perfect parry   ·   LMB  Counter",null);
                await Check("ring","Move inside the ring","Center");
                hud.GuardianEncounter=true;hud.GuardianHint="Step outside the disc";
                await Check("directing","Dodge or parry",null);
                hud.GuardianEncounter=false;hud.GuardianHint="";
                await Check("resume","Dodge or parry","Avoid");
                await Check("other","Dodge or parry first",null);
                await Check("clear","",null);
                view.QueueFree();await Wait();
            }
            GD.Print($"DEFENSE READOUT PASS enabled={enabled} states=16");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
