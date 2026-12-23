using Godot;
using System;
using System.IO;
using System.Linq;
namespace Adventure;

public partial class QaRenderMetricsCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/qa-render-metrics-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PushError("Use isolated headless qa-render-metrics-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        base._Ready();SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckQaRenderMetrics();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckQaRenderMetrics()
    {
        static void Need(bool pass,string why){if(!pass)throw new Exception(why);}
        async Task Frames(int n=3){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        try
        {
            const string preview="BleachRPG-CloudPreview-v103-PIPE03";
            string safe=Path.Combine(Path.GetTempPath(),preview);
            string[] args=[QaCapture.Switch,QaRenderMetricsTape.Switch];
            bool Gate(string[] flags,string display="Windows",bool render=true,bool custom=true,string name=preview,
                string? path=null,string method="forward_plus",string driver="vulkan",bool device=true,
                string adapter="GeForce RTX 5060 Ti",string type="DiscreteGpu")
                =>QaRenderMetricsTape.Eligible(flags,display,render,custom,name,path??safe,method,driver,device,adapter,type);
            // Synthetic policy checks, not actual GPU timing measurements.
            Need(Gate(args)&&Gate(args,method:"mobile")&&Gate(args,driver:"d3d12")&&
                Gate(args,display:"macOS",driver:"metal",adapter:"Apple M4",type:"IntegratedGpu"),
                "real backend types admitted by explicit isolated gate");
            Need(!Gate([])&&!Gate([QaCapture.Switch])&&!Gate([QaRenderMetricsTape.Switch])&&
                !Gate([QaCapture.Switch,"--qa-render-metrics=anything"])&&
                !Gate([QaCapture.Switch,QaRenderMetricsTape.Switch,QaRenderMetricsTape.Switch])&&
                !Gate([QaCapture.Switch,QaRenderMetricsTape.Switch,"--qa-render-metrics=bad"])&&
                !Gate(args,display:"headless")&&!Gate(args,display:"dummy")&&!Gate(args,display:"")&&
                !Gate(args,render:false)&&!Gate(args,custom:false)&&!Gate(args,name:"production")&&
                !Gate(args,path:"relative/path")&&!Gate(args,method:"gl_compatibility",driver:"opengl3")&&
                !Gate(args,driver:"dummy")&&!Gate(args,device:false)&&!Gate(args,adapter:"")&&
                !Gate(args,adapter:"llvmpipe (LLVM)")&&!Gate(args,adapter:"lavapipe")&&
                !Gate(args,adapter:"SwiftShader")&&!Gate(args,adapter:"Microsoft Basic Render Driver")&&
                !Gate(args,type:"Cpu"),"headless/dummy/software/invalid-flag/non-preview rejection");
            var known=QaRenderMetricsTape.Summarize(new double?[]{null,0,-1,double.NaN,double.PositiveInfinity,1,2,3,4});
            Need(known.Valid==4&&known.MedianMs==2.5&&known.P95Ms==4&&known.P99Ms==4&&known.WorstMs==4,
                "synthetic percentile calculation omits invalid/unavailable ms");
            var absent=QaRenderMetricsTape.Summarize(new double?[]{null,0,double.NaN});
            Need(absent.Valid==0&&absent.MedianMs==null&&absent.P95Ms==null&&absent.P99Ms==null&&absent.WorstMs==null,
                "synthetic unavailable measures cannot appear as zero-time frames");
            var passes=new QaRenderMetricsTape.Counts(10,11,12,13,14,15,16);
            var root=new QaRenderMetricsTape.Row(10,100000,QaRenderMetricsTape.View.Root,0,1280,720,.75f,0,2,
                null,null,passes,.7,1000,700,200);
            var child=new QaRenderMetricsTape.Row(10,100000,QaRenderMetricsTape.View.MirrorLake,1,800,600,1,0,0,
                1.25,3.5,passes,null,null,null,null);
            var lines=QaRenderMetricsTape.Csv([root,child]).Split('\n',StringSplitOptions.RemoveEmptyEntries);
            var a=lines[1].Split(',');var b=lines[2].Split(',');
            Need(lines.Length==3&&lines[0].Split(',').Length==22&&a.Length==22&&b.Length==22&&
                a[2]=="Root"&&a[9]==""&&a[10]==""&&a[19]=="1000"&&b[2]=="MirrorLake"&&b[3]=="1"&&
                b[9]=="1.25"&&b[10]=="3.5"&&b.Skip(18).All(v=>v==""),
                "synthetic CSV distinguishes view/epoch/blank unavailable timing/global-only memory");
            Need(OS.GetCmdlineUserArgs().Contains(QaCapture.Switch)&&OS.GetCmdlineUserArgs().Contains(QaRenderMetricsTape.Switch)&&
                !QaRenderMetricsTape.EligibleCurrent(),"actual native headless rejects even explicit flags");
            var detached=new QaCapture();
            Need(QaRenderMetricsTape.TryStart(detached)==null,"actual headless cannot allocate/render-measure");
            detached.Free();
            var evidencePath=Path.Combine(OS.GetUserDataDir(),"qa-evidence");
            var evidenceBefore=Directory.Exists(evidencePath)?Directory.GetDirectories(evidencePath).Order().ToArray():[];

            string file=ProjectSettings.GlobalizePath("user://qa-render-metrics-seed.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Pages":1,"Cleared":3,"SurveyRank":2,"Remembered":7,"BellflowerRank":3,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true}""");
            byte[] disk=File.ReadAllBytes(file);
            var character=Journey.Load(file);character.StartTestRun();
            int index=Array.FindIndex(character.Schools,s=>s.Name=="Night Arc");
            Need(index>=0&&character.Study(index)&&character.BankaiUnlocked,"actual Night Arc profile");
            var look=Wardrobe.Starter(1);look.Name="PIPE03 native control";
            EnterJourney("",character,look);await Frames();
            var rootView=GetTree().Root;
            var settings=(rootView.Msaa3D,rootView.Msaa2D,rootView.Scaling3DScale,rootView.Scaling3DMode,rootView.ScreenSpaceAA,rootView.UseTaa,rootView.UseHdr2D);
            object Parent()=>new {j.Level,j.Route,j.SchoolIndex,j.BankaiUnlocked,life,energy,time,body.Position,body.Velocity};
            var before=Parent();
            var portraits=FindChildren("*","SubViewport",true,false).OfType<SoulIcon>().Where(p=>!p.IsQueuedForDeletion()).ToArray();
            Need(portraits.Length>=1&&QaMirrorLakeViewport()==null&&
                !GetChildren().OfType<QaCapture>().Any()&&!QaPhaseTape.IsArmed,"ordinary real portraits not mistaken for rehearsal; headless capture absent");
            ulong priorId=0;
            for(int i=0;i<2;i++)
            {
                TrySchool(index);await Frames(5);
                Need(dojo!=null&&dojo.inDojo&&dojo.GetViewport() is SubViewport,"actual mounted Mirror Lake");
                var rehearsal=dojo!;var room=(SubViewport)rehearsal.GetViewport();
                Need(QaMirrorLakeViewport()==room&&rehearsal.QaMirrorLakeViewport()==null&&room.GetInstanceId()!=priorId&&
                    room.OwnWorld3D&&room.RenderTargetUpdateMode==SubViewport.UpdateMode.Always&&room.Size.X>1&&room.Size.Y>1&&
                    room.Msaa3D==Viewport.Msaa.Disabled&&!rehearsal.GetChildren().OfType<QaCapture>().Any()&&
                    !QaPhaseTape.IsArmed,"exact real room identity, no fake profiling or settings change");
                priorId=room.GetInstanceId();
                rehearsal.SetPhysicsProcess(false);
                rehearsal.ActivateRelease();Need(rehearsal.release.Active&&!rehearsal.release.Bankai,"actual ordinary Shikai");
                rehearsal.ActivateRelease();Need(rehearsal.release.Active&&rehearsal.release.Bankai,"actual ordinary Bankai");
                Need(before.Equals(Parent())&&File.ReadAllBytes(file).SequenceEqual(disk),"parent save/game state unchanged");
                DojoInput(new InputEventKey{Keycode=Key.Escape,Pressed=true});await Frames(6);
                Need(dojo==null&&QaMirrorLakeViewport()==null&&!GodotObject.IsInstanceValid(room)&&
                    settings.Equals((rootView.Msaa3D,rootView.Msaa2D,rootView.Scaling3DScale,rootView.Scaling3DMode,rootView.ScreenSpaceAA,rootView.UseTaa,rootView.UseHdr2D))&&
                    FindChildren("*","SubViewport",true,false).OfType<SoulIcon>().Where(p=>!p.IsQueuedForDeletion()).All(p=>p.Msaa3D==Viewport.Msaa.Msaa4X),
                    "room ownership retires cleanly; existing root/portrait settings unchanged");
            }
            var evidenceAfter=Directory.Exists(evidencePath)?Directory.GetDirectories(evidencePath).Order().ToArray():[];
            Need(evidenceBefore.SequenceEqual(evidenceAfter)&&File.ReadAllBytes(file).SequenceEqual(disk)&&!QaPhaseTape.IsArmed,
                "native headless wrote no evidence or user state");
            GD.Print("PASS PIPE03 synthetic gate/CSV/percentiles, actual headless denied, real two distinct Mirror Lake ownership lifetimes and Shikai/Bankai, existing settings/save unchanged. NO GPU samples claimed.");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
