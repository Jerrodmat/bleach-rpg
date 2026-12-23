using Godot;
using System.IO;
namespace Adventure;

public partial class QaDojoMsaaCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/qa-dojo-msaa-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated headless qa-dojo-msaa-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckQaDojoMsaa();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckQaDojoMsaa()
    {
        static void Need(bool ok,string why){if(!ok)throw new Exception(why);}
        async Task Frames(int n=3){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        try
        {
            const string name="BleachRPG-CloudPreview-v68-PIPE02";
            string path=Path.Combine(Path.GetTempPath(),name);
            string[] a=[QaCapture.Switch,QaDojoMsaa.LegacySwitch],b=[QaCapture.Switch,QaDojoMsaa.MatchSwitch];
            bool Gate(string[] args,string display="Windows",bool render=true,bool custom=true,string preview=name,
                string? dir=null,string renderer="forward_plus",string school="Night Arc",bool attached=true,bool art=true,
                Viewport.Msaa root=Viewport.Msaa.Msaa4X,int project=(int)Viewport.Msaa.Msaa4X,
                Viewport.Msaa room=Viewport.Msaa.Disabled,bool detached=true)
                =>QaDojoMsaa.Eligible(args,display,render,custom,preview,dir??path,renderer,school,attached,art,root,project,room,detached);
            Need(Gate(a)&&Gate(b)&&QaDojoMsaa.SelectArm(a)==QaDojoMsaa.Arm.Legacy&&
                QaDojoMsaa.SelectArm(b)==QaDojoMsaa.Arm.MatchRoot,"exact accepted arm gate");
            Need(!Gate([])&&!Gate([QaDojoMsaa.MatchSwitch])&&
                !Gate([QaCapture.Switch,QaDojoMsaa.LegacySwitch,QaDojoMsaa.MatchSwitch])&&
                !Gate([QaCapture.Switch,QaDojoMsaa.MatchSwitch,QaDojoMsaa.MatchSwitch])&&
                !Gate([QaCapture.Switch,"--qa-dojo-msaa=wrong"])&&
                !Gate([QaCapture.Switch,QaDojoMsaa.MatchSwitch,"--qa-dojo-msaa=wrong"])&&
                !Gate([QaCapture.Switch,QaDojoMsaa.MatchSwitch,QaReleaseWarmup.CoverSwitch])&&
                !Gate([QaCapture.Switch,QaDojoMsaa.MatchSwitch,QaReleaseWarmup.WaveSwitch])&&
                !Gate([QaCapture.Switch,QaDojoMsaa.MatchSwitch,"--qa-release-warmup=wrong"])&&
                QaReleaseWarmup.SelectArm([QaCapture.Switch,QaDojoMsaa.MatchSwitch,QaReleaseWarmup.WaveSwitch])==QaReleaseWarmup.Arm.Off&&
                !Gate(b,display:"headless")&&!Gate(b,render:false)&&!Gate(b,custom:false)&&
                !Gate(b,preview:"production")&&!Gate(b,dir:"relative/path")&&!Gate(b,renderer:"mobile")&&
                !Gate(b,renderer:"gl_compatibility")&&!Gate(b,school:"Winter Veil")&&!Gate(b,attached:false)&&!Gate(b,art:false)&&
                !Gate(b,root:Viewport.Msaa.Msaa2X)&&!Gate(b,project:0)&&
                !Gate(b,room:Viewport.Msaa.Msaa4X)&&!Gate(b,detached:false),
                "fail-closed argument/environment/matching/PIPE01 gate");
            // Synthetic gate checks above are policy checks, not real GPU tests.
            string file=ProjectSettings.GlobalizePath("user://qa-dojo-msaa-synthetic.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Pages":1,"Cleared":3,"SurveyRank":2,"Remembered":7,"BellflowerRank":3,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true}""");
            byte[] disk=File.ReadAllBytes(file);
            var character=Journey.Load(file);character.StartTestRun();
            int index=Array.FindIndex(character.Schools,s=>s.Name=="Night Arc");
            Need(index>=0&&character.Study(index)&&character.BankaiUnlocked,"actual isolated Night Arc profile");
            var look=Wardrobe.Starter(1);look.Name="PIPE02 native";
            EnterJourney("",character,look);await Frames();
            var root=GetTree().Root;
            const string setting="rendering/anti_aliasing/quality/msaa_3d";
            int project=ProjectSettings.GetSetting(setting,0).AsInt32();
            var rootSettings=(root.Msaa3D,root.Msaa2D,root.Scaling3DScale,root.Scaling3DMode,root.ScreenSpaceAA,root.UseTaa,root.UseHdr2D);
            object Parent()=>new {j.Level,j.Route,j.SchoolIndex,j.BankaiUnlocked,life,energy,time,body.Position,body.Velocity};
            var before=Parent();
            var portraits=FindChildren("*","SubViewport",true,false).OfType<SoulIcon>().Where(p=>!p.IsQueuedForDeletion()).ToArray();
            Need(portraits.Length>=1&&portraits.All(p=>p.Msaa3D==Viewport.Msaa.Msaa4X),"real existing portrait settings");
            Need(!GetChildren().OfType<QaCapture>().Any(),"actual headless capture did not attach");
            TrySchool(index);await Frames(5);
            Need(dojo!=null&&dojo.inDojo&&dojo.j.ActiveSchool?.Name=="Night Arc"&&dojo.GetViewport() is SubViewport,
                "actual Mirror Lake rehearsal");
            var rehearsal=dojo!;
            var room=(SubViewport)rehearsal.GetViewport();
            Need(room.Msaa3D==Viewport.Msaa.Disabled&&!room.HasMeta(QaDojoMsaa.AppliedMarker)&&
                room.RenderTargetUpdateMode==SubViewport.UpdateMode.Always&&room.OwnWorld3D&&
                rehearsal.IsPhysicsProcessing()&&dojoWarmup==null&&
                !rehearsal.GetChildren().OfType<QaCapture>().Any()&&!QaPhaseTape.IsArmed,
                "actual headless must retain ordinary room, no preparation or timing recorder");
            Need(rootSettings.Equals((root.Msaa3D,root.Msaa2D,root.Scaling3DScale,root.Scaling3DMode,root.ScreenSpaceAA,root.UseTaa,root.UseHdr2D))&&
                ProjectSettings.GetSetting(setting,0).AsInt32()==project&&
                FindChildren("*","SubViewport",true,false).OfType<SoulIcon>().Where(p=>!p.IsQueuedForDeletion()).All(p=>p.Msaa3D==Viewport.Msaa.Msaa4X),
                "actual global/project/portrait configuration changed");
            Need(before.Equals(Parent())&&File.ReadAllBytes(file).SequenceEqual(disk),"parent state or disk changed on entry");
            // Real ordinary release can still be invoked; no simulated pipeline telemetry.
            rehearsal.SetPhysicsProcess(false);
            rehearsal.ActivateRelease();
            Need(rehearsal.release.Active&&!rehearsal.release.Bankai,"ordinary Shikai activation");
            rehearsal.ActivateRelease();
            Need(rehearsal.release.Active&&rehearsal.release.Bankai,"ordinary Bankai activation");
            Need(before.Equals(Parent())&&File.ReadAllBytes(file).SequenceEqual(disk),"rehearsal released into parent state/save");
            DojoInput(new InputEventKey{Keycode=Key.Escape,Pressed=true});await Frames(6);
            Need(dojo==null&&!GodotObject.IsInstanceValid(room)&&panel is PathBook&&File.ReadAllBytes(file).SequenceEqual(disk)&&
                rootSettings.Equals((root.Msaa3D,root.Msaa2D,root.Scaling3DScale,root.Scaling3DMode,root.ScreenSpaceAA,root.UseTaa,root.UseHdr2D))&&
                ProjectSettings.GetSetting(setting,0).AsInt32()==project,"actual room retired; global configuration and save unchanged");
            GD.Print($"PASS PIPE02 argument gates + mutual exclusion, actual headless skip, normal Shikai/Bankai, no project/root/portrait/save mutation, Escape retirement. root={root.Msaa3D}; NO GPU claim.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
