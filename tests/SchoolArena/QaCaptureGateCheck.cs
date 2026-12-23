using Godot;
using System.IO;
using Adventure;

public partial class QaCaptureGateCheck : Node
{
    static void Need(bool ok,string message){if(!ok)throw new Exception(message);}
    public override void _Ready()
    {
        try
        {
            const string preview="BleachRPG-CloudPreview-v51";
            string safe=Path.Combine(Path.GetTempPath(),preview);
            string[] enable={"--qa-capture"};
            Need(QaCapture.Allowed(enable,"Windows",true,true,preview,safe),"explicit preview gate");
            Need(!QaCapture.Allowed([],"Windows",true,true,preview,safe),"default launch must not attach");
            Need(!QaCapture.Allowed(["--qa-capture=anything"],"Windows",true,true,preview,safe),"unknown path-bearing CLI flag");
            Need(!QaCapture.Allowed(enable,"headless",true,true,preview,safe),"headless must never capture");
            Need(!QaCapture.Allowed(enable,"Windows",false,true,preview,safe),"renderer disabled must never capture");
            Need(!QaCapture.Allowed(enable,"Windows",true,false,preview,safe),"ordinary save namespace");
            Need(!QaCapture.Allowed(enable,"Windows",true,true,"Bleach RPG",safe),"ordinary named save namespace");
            Need(!QaCapture.Allowed(enable,"Windows",true,true,preview+"/../other",safe),"path traversal preview name");
            Need(!QaCapture.Allowed(enable,"Windows",true,true,preview,"qa-evidence"),"relative path");
            Need(!QaCapture.Allowed(enable,"Windows",true,true,preview,Path.Combine(Path.GetTempPath(),"other")),"wrong effective save namespace");
            var known=QaCapture.Summarize(new ulong[]{1000,2000,3000,4000,0});
            Need(known.FrameIntervals==4 && Math.Abs(known.DurationSeconds-.01)<1e-9 &&
                Math.Abs(known.AverageFps-400)<1e-9 && Math.Abs(known.MedianMs-2.5)<1e-9 &&
                known.P95Ms==4&&known.P99Ms==4&&known.WorstMs==4,"known monotonic intervals summary");
            Need(QaCapture.Summarize(new ulong[]{0}).FrameIntervals==0,"zero intervals not fabricated");
            Need(DisplayServer.GetName()=="headless","fixture must run headless");
            Need(OS.GetCmdlineUserArgs().Contains("--qa-capture"),"explicit opt-in fixture command absent");
            var root=Path.Combine(OS.GetUserDataDir(),"qa-evidence");
            var before=Directory.Exists(root)?Directory.GetDirectories(root).Order().ToArray():[];
            Need(!QaCapture.Attach(this),"actual native headless attach must fail");
            var after=Directory.Exists(root)?Directory.GetDirectories(root).Order().ToArray():[];
            Need(before.SequenceEqual(after)&&GetChildCount()==0,"headless creates evidence node/folder");
            Need(!QaPhaseTape.IsArmed,"headless or ordinary game armed timing tape");
            using(QaPhaseTape.Measure(QaPhase.ReleaseAccepted)) { }
            Need(!QaPhaseTape.IsArmed,"disabled span armed anything");
            // Synthetic tape: no Arm(), clock sampling, renderer, files or global state.
            var tape=new QaPhaseTape(2);
            tape.RecordCompleted(new(QaPhase.RegaliaWear,950,1100,32,0,0,0));
            tape.RecordCompleted(new(QaPhase.InkMeshSpawn,1160,1400,64,1,0,0));
            tape.RecordCompleted(new(QaPhase.AbilityEffect,1500,1600,0,0,0,0));
            var counts=tape.Stop();
            Need(counts.Count==2 && counts.Dropped==1 && counts.Incomplete==0,"phase tape cap");
            tape.RecordCompleted(new(QaPhase.DojoReset,1600,1700,0,0,0,0));
            var phases=tape.Csv(1000,new ulong[]{100,250,500});
            Need(phases.Contains("RegaliaWear,-50,100,150,1,100,32,0,0,0") &&
                 phases.Contains("InkMeshSpawn,160,400,240,3,500,64,1,0,0") &&
                 !phases.Contains("AbilityEffect,") && !phases.Contains("DojoReset,"),"bounded timestamp correlation exact CSV");
            Need(QaPhaseTape.NextDraw(-1,new ulong[]{100})==0 &&
                 QaPhaseTape.NextDraw(101,new ulong[]{100})==-1 &&
                 QaPhaseTape.NextDraw(250,new ulong[]{100,250,500})==2,"edge/no next draw");
            Need(!QaPhaseTape.IsArmed && before.SequenceEqual(after),"synthetic tape must be private and non-armed");
            GD.Print("PASS QA capture opt-in/no default, exact isolated save namespace, headless/renderer denial, known timing summary and native headless no evidence writes.");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
