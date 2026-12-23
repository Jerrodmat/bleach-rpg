using Godot;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Adventure;

/// <summary>Private, opt-in evidence from the game's own viewport only.
/// Never enabled for ordinary launches or the real character save namespace.</summary>
public partial class QaCapture : Node
{
    internal const string Switch="--qa-capture";
    const int MaxShots=48, MaxIntervals=30000;
    const ulong WindowUsec=10_000_000;
    const string PreviewPattern=@"\ABleachRPG-CloudPreview-v[0-9]+(?:-[A-Za-z0-9]+)?\z";
    readonly List<FrameInterval> intervals=new(2048);
    string output="";
    bool shotPending,recording;
    internal bool TimingBusy=>shotPending||recording;
    internal bool PreparingReleaseVisuals{get;set;}
    int shots,timingSessions;
    ulong startUsec,lastUsec;
    QaPhaseTape? phaseTape;
    PipelineCounters? pipelineStart;
    QaDojoMsaa.Evidence? msaaStart;
    QaRenderMetricsTape? renderTape;
    bool renderMetricsRequested;
    readonly record struct FrameInterval(ulong ElapsedUsec,ulong IntervalUsec);
    // Global cumulative render diagnostics only; never read during the timed
    // frame loop. Not GPU elapsed time or proof of why one frame hitch occurred.
    readonly record struct PipelineCounters(long Mesh,long Surface,long Draw,long Specialization)
    {
        internal PipelineCounters? Difference(PipelineCounters start)=>
            Mesh>=start.Mesh&&Surface>=start.Surface&&Draw>=start.Draw&&Specialization>=start.Specialization
                ?new PipelineCounters(Mesh-start.Mesh,Surface-start.Surface,Draw-start.Draw,Specialization-start.Specialization):null;
    }
    static PipelineCounters? ReadPipelines()
    {
        string method=RenderingServer.GetCurrentRenderingMethod().ToString();
        if(method is not ("forward_plus" or "mobile"))return null;
        return new(Convert.ToInt64(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsMesh)),
            Convert.ToInt64(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsSurface)),
            Convert.ToInt64(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsDraw)),
            Convert.ToInt64(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsSpecialization)));
    }
    internal readonly record struct TimingSummary(int FrameIntervals,double DurationSeconds,double AverageFps,
        double MedianMs,double P95Ms,double P99Ms,double WorstMs);

    internal static bool Allowed(IEnumerable<string> arguments,string display,bool renderLoop,bool customUserDir,
        string previewName,string userDirectory)
    {
        if(!arguments.Contains(Switch,StringComparer.Ordinal) || !renderLoop ||
            display.Equals("headless",StringComparison.OrdinalIgnoreCase) ||
            !customUserDir || !Regex.IsMatch(previewName,PreviewPattern) ||
            !Path.IsPathFullyQualified(userDirectory))return false;
        // A deliberately configured official preview namespace, not an arbitrary
        // user-provided path or an ordinary production/source game directory.
        return string.Equals(Path.GetFileName(Path.TrimEndingDirectorySeparator(userDirectory)),
            previewName,StringComparison.Ordinal);
    }

    internal static bool Attach(Node parent)
    {
        var args=OS.GetCmdlineUserArgs();
        if(!args.Contains(Switch,StringComparer.Ordinal))return false;
        // PIPE03 is one root capture that measures its actual child room
        // separately. Don't attach a second F9 owner inside that room.
        if(QaRenderMetricsTape.Requested(args)&&parent.GetViewport()!=parent.GetTree().Root)return false;
        var custom=ProjectSettings.GetSetting("application/config/use_custom_user_dir",false).AsBool();
        var name=ProjectSettings.GetSetting("application/config/custom_user_dir_name","").AsString();
        var userDir=OS.GetUserDataDir();
        if(!Allowed(args,DisplayServer.GetName(),RenderingServer.RenderLoopEnabled,custom,name,userDir))
        {
            GD.Print("QA capture disabled: requires real renderer and a separate cloud preview save namespace.");
            return false;
        }
        try
        {
            // No arbitrary path argument. New folder only, never an existing
            // save file: use a fresh unique session and refuse reparse points.
            var previewBase=new DirectoryInfo(userDir);
            if(previewBase.Exists && (previewBase.Attributes&System.IO.FileAttributes.ReparsePoint)!=0)
                throw new IOException("Preview namespace must not be a symlink/reparse point.");
            var root=Directory.CreateDirectory(Path.Combine(userDir,"qa-evidence"));
            if((root.Attributes&System.IO.FileAttributes.ReparsePoint)!=0)
                throw new IOException("Evidence root must not be a symlink/reparse point.");
            string run=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss",CultureInfo.InvariantCulture)
                +"-"+OS.GetProcessId()+"-"+Guid.NewGuid().ToString("N")[..8];
            var directory=Path.Combine(root.FullName,run);
            if(Directory.Exists(directory))throw new IOException("Evidence session already exists.");
            Directory.CreateDirectory(directory);
            parent.AddChild(new QaCapture{Name="QaCapture",ProcessMode=ProcessModeEnum.Always,output=directory});
            GD.Print("QA capture ready: F8 own viewport PNG; F9 10-second frame timing. user://qa-evidence/"+run);
            return true;
        }
        catch(Exception ex)
        {
            GD.PushWarning("QA capture not started: "+ex.Message);
            return false;
        }
    }

    public override void _Ready()=>RenderingServer.FramePostDraw+=OnDrawn;

    public override void _Input(InputEvent input)
    {
        if(input is not InputEventKey {Pressed:true,Echo:false} key ||
            key.Keycode is not (Key.F8 or Key.F9))return;
        GetViewport().SetInputAsHandled();
        if(PreparingReleaseVisuals)
        {
            GD.Print("QA capture waits until the explicit visual preparation completes.");
            return;
        }
        if(key.Keycode==Key.F8)
        {
            if(recording){GD.Print("QA screenshot unavailable while timing, to avoid GPU readback skew.");return;}
            if(shotPending||shots>=MaxShots)return;
            shotPending=true;
            return;
        }
        if(shotPending){GD.Print("QA timing waits for screenshot completion; press F9 again.");return;}
        if(recording){FinishTiming("manual-stop");return;}
        intervals.Clear();
        startUsec=lastUsec=0;
        pipelineStart=ReadPipelines(); // outside measured FramePostDraw intervals
        msaaStart=QaDojoMsaa.Observe(this);
        renderMetricsRequested=QaRenderMetricsTape.HasRequest(OS.GetCmdlineUserArgs());
        renderTape=renderMetricsRequested?QaRenderMetricsTape.TryStart(this):null;
        if(renderMetricsRequested&&renderTape==null)
            GD.Print("PIPE03 unavailable: requires exact opt-in and a real hardware rendering device; ordinary F9 continues.");
        phaseTape=new QaPhaseTape();
        if(!phaseTape.Arm()){phaseTape=null;GD.Print("QA phase tape unavailable: another sample is active.");}
        recording=true;
        GD.Print("QA timing started; render normally for ten seconds. F9 stops early.");
    }

    void OnDrawn()
    {
        if(shotPending)
        {
            shotPending=false;
            SaveViewport();
            return;
        }
        if(!recording)return;
        ulong now=Time.GetTicksUsec();
        if(lastUsec==0){startUsec=lastUsec=now;return;}
        if(now<=lastUsec)return;
        intervals.Add(new(now-startUsec,now-lastUsec));
        lastUsec=now;
        renderTape?.Sample(intervals.Count,now-startUsec);
        if(now-startUsec>=WindowUsec||intervals.Count>=MaxIntervals)
            FinishTiming(now-startUsec>=WindowUsec?"complete":"sample-limit");
    }

    void SaveViewport()
    {
        shots++;
        string filename=$"shot-{shots:D3}.png";
        try
        {
            // FramePostDraw guarantees this is the rendered GAME viewport,
            // including authored HUD; never an OS/window/desktop capture.
            using var image=GetViewport().GetTexture().GetImage();
            if(image==null||image.IsEmpty()||image.GetWidth()>8192||image.GetHeight()>8192)
                throw new IOException("No valid bounded viewport image.");
            var path=Path.Combine(output,filename);
            if(System.IO.File.Exists(path))throw new IOException("Evidence file exists.");
            if(image.SavePng(path)!=Error.Ok||!System.IO.File.Exists(path))
                throw new IOException("Viewport PNG could not be saved.");
            GD.Print($"QA viewport saved {filename} ({image.GetWidth()}x{image.GetHeight()}).");
        }
        catch(Exception ex){GD.PushWarning("QA viewport capture failed: "+ex.Message);}
    }

    internal static TimingSummary Summarize(IEnumerable<ulong> raw)
    {
        var sorted=raw.Where(v=>v>0).Order().ToArray();
        if(sorted.Length==0)return default;
        var elapsed=sorted.Sum(v=>(double)v);
        double At(double percentile)=>sorted[Math.Clamp((int)Math.Ceiling(percentile*sorted.Length)-1,0,sorted.Length-1)]/1000d;
        int n=sorted.Length;
        double median=((double)sorted[(n-1)/2]+sorted[n/2])/2000d;
        return new(n,elapsed/1_000_000d,n*1_000_000d/elapsed,median,At(.95),At(.99),sorted[^1]/1000d);
    }

    void FinishTiming(string reason)
    {
        recording=false;
        var marker=phaseTape;
        phaseTape=null;
        var markerCounts=marker?.Stop();
        var render=renderTape;
        renderTape=null;
        render?.Dispose(); // no render timing remains enabled outside F9
        bool requestedRender=renderMetricsRequested;
        renderMetricsRequested=false;
        var pipelineEnd=ReadPipelines(); // interval already ended
        var msaaEnd=QaDojoMsaa.Observe(this);
        var pipelineDelta=pipelineStart is {} before&&pipelineEnd is {} after?after.Difference(before):null;
        if(intervals.Count==0){GD.Print("QA timing ended without rendered intervals.");return;}
        timingSessions++;
        string prefix=$"timing-{timingSessions:D3}";
        try
        {
            var summary=Summarize(intervals.Select(v=>v.IntervalUsec));
            var csv=new StringBuilder("frame_interval,elapsed_us,interval_us\n");
            for(int i=0;i<intervals.Count;i++)
            {
                var v=intervals[i];
                csv.Append(CultureInfo.InvariantCulture,$"{i+1},{v.ElapsedUsec},{v.IntervalUsec}\n");
            }
            // File I/O occurs AFTER the measurement interval, not per frame.
            WriteNew(Path.Combine(output,prefix+".csv"),csv.ToString());
            if(marker!=null)
                WriteNew(Path.Combine(output,prefix+"-phases.csv"),
                    marker.Csv(startUsec,intervals.Select(v=>v.ElapsedUsec).ToArray()));
            var renderReport=render?.Summary();
            if(renderReport is {Rows:>0})
                WriteNew(Path.Combine(output,prefix+"-render.csv"),render!.Csv());
            string data=JsonSerializer.Serialize(new {
                Method="RenderingServer.FramePostDraw monotonic interval, not GPU-only time",
                Reason=reason, ViewportWidth=GetViewport().GetVisibleRect().Size.X,
                ViewportHeight=GetViewport().GetVisibleRect().Size.Y,
                Summary=summary,
                PhaseAvailable=marker!=null,
                PhaseCount=markerCounts?.Count??0,
                PhaseDropped=markerCounts?.Dropped??0,
                PhaseIncomplete=markerCounts?.Incomplete??0,
                PhaseMethod="Main-thread synchronous scopes; next FramePostDraw is not GPU time; GC deltas are process-wide.",
                PipelineAvailable=pipelineDelta!=null,PipelineBefore=pipelineStart,PipelineAfter=pipelineEnd,PipelineDelta=pipelineDelta,
                PipelineMethod="Global cumulative Forward+/Mobile mesh/surface/draw/specialization counters, sampled outside interval; no GPU timing or per-event attribution.",
                DojoMsaaBefore=msaaStart,DojoMsaaAfter=msaaEnd,
                DojoMsaaMethod=msaaStart!=null||msaaEnd!=null?"PIPE02 requested viewport settings and global allocation counters at capture boundaries; not effective hardware samples or GPU-only timing.":null,
                RenderMetricsRequested=requestedRender,RenderMetricsAvailable=renderReport?.Views.Any(v=>v.Gpu.Valid>0)==true,
                RenderMetricsFile=renderReport is {Rows:>0}?prefix+"-render.csv":null,RenderMetrics=renderReport,
                RenderMetricsMethod=requestedRender?"PIPE03 sparse approximately 10 Hz viewport last-render measurements after warm-up; blank means unavailable. Root/MirrorLake separately (MirrorLake epochs distinguish rooms); global setup CPU and engine video/texture/buffer allocations on root rows only. Visible/shadow/canvas draw and primitive counters are render passes, not unique model triangles. Renderer CPU excludes scripts; other portrait viewports are not measured, so these timings are not total GPU or presented-frame time. No forced synchronization or readback; instrumentation can add overhead. Compare ordinary F9 and this diagnostic arm separately.":null
            },new JsonSerializerOptions{WriteIndented=true});
            WriteNew(Path.Combine(output,prefix+"-summary.json"),data+"\n");
            GD.Print($"QA timing saved {prefix}: {summary.FrameIntervals} intervals, avg {summary.AverageFps:F1} FPS, p95 {summary.P95Ms:F2} ms.");
            if(msaaEnd is {} observation)
                GD.Print($"PIPE02 timing {prefix} requested={observation.Requested} applied={observation.Applied} root={observation.Root.Msaa} dojo={observation.Dojo?.Msaa??"None"} size={observation.Dojo?.Width??0}x{observation.Dojo?.Height??0} global_video_bytes={observation.VideoBytes}");
        }
        catch(Exception ex){GD.PushWarning("QA timing could not be saved: "+ex.Message);}
        finally{intervals.Clear();pipelineStart=null;msaaStart=null;}
    }

    static void WriteNew(string path,string text)
    {
        using var file=new FileStream(path,FileMode.CreateNew,System.IO.FileAccess.Write,FileShare.Read);
        using var output=new StreamWriter(file,new UTF8Encoding(false));
        output.Write(text);
    }

    public override void _ExitTree()
    {
        RenderingServer.FramePostDraw-=OnDrawn;
        if(recording)FinishTiming("scene-exit-partial");
        shotPending=false;
    }
}
