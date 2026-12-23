using Godot;
using System.Globalization;
using System.Text;

namespace Adventure;

// PIPE03: explicitly requested private F9 companion. This is sparse
// real-renderer telemetry, not a replacement for full FramePostDraw timing
// or a claim that renderer CPU and GPU work add up to presented frametime.
internal sealed class QaRenderMetricsTape : IDisposable
{
    internal const string Switch="--qa-render-metrics";
    internal const ulong SampleUsec=100_000;
    const int WarmDraws=4,Limit=256;

    internal static bool HasRequest(IEnumerable<string> args)=>
        args.Any(a=>a.StartsWith(Switch,StringComparison.Ordinal));
    internal static bool Requested(IEnumerable<string> args)
    {
        var switches=args.Where(a=>a.StartsWith(Switch,StringComparison.Ordinal)).ToArray();
        return switches.Length==1&&switches[0]==Switch;
    }

    static bool HardwareCandidate(string adapter,string type)
    {
        if(string.IsNullOrWhiteSpace(adapter)||string.IsNullOrWhiteSpace(type)||
            type.Equals("cpu",StringComparison.OrdinalIgnoreCase))return false;
        string[] software=["dummy","llvmpipe","lavapipe","swiftshader","software","Microsoft Basic Render"];
        return !software.Any(name=>adapter.Contains(name,StringComparison.OrdinalIgnoreCase));
    }

    internal static bool Eligible(IEnumerable<string> args,string display,bool renderLoop,bool custom,string name,string path,
        string method,string driver,bool hasDevice,string adapter,string deviceType)
        =>Requested(args)&&QaCapture.Allowed(args,display,renderLoop,custom,name,path)&&
            !string.IsNullOrWhiteSpace(display)&&!display.Contains("dummy",StringComparison.OrdinalIgnoreCase)&&
            (method is "forward_plus" or "mobile")&&(driver is "vulkan" or "d3d12" or "metal")&&
            hasDevice&&HardwareCandidate(adapter,deviceType);

    internal static bool EligibleCurrent()
    {
        var args=OS.GetCmdlineUserArgs();
        if(!Requested(args))return false;
        var display=DisplayServer.GetName();
        var render=RenderingServer.RenderLoopEnabled;
        var custom=ProjectSettings.GetSetting("application/config/use_custom_user_dir",false).AsBool();
        var name=ProjectSettings.GetSetting("application/config/custom_user_dir_name","").AsString();
        var path=OS.GetUserDataDir();
        // Reject before asking the dummy rendering server for a device.
        if(!QaCapture.Allowed(args,display,render,custom,name,path)||
            string.IsNullOrWhiteSpace(display)||display.Contains("dummy",StringComparison.OrdinalIgnoreCase))return false;
        return Eligible(args,display,render,custom,name,path,RenderingServer.GetCurrentRenderingMethod().ToString(),
            RenderingServer.GetCurrentRenderingDriverName().ToString(),RenderingServer.GetRenderingDevice()!=null,
            RenderingServer.GetVideoAdapterName(),RenderingServer.GetVideoAdapterType().ToString());
    }

    internal enum View { Root,MirrorLake }
    internal readonly record struct Counts(long VisibleObjects,long VisibleDraws,long VisiblePrimitives,
        long ShadowDraws,long ShadowPrimitives,long CanvasDraws,long CanvasPrimitives);
    internal readonly record struct Row(int Interval,ulong Elapsed,View Kind,int Epoch,int Width,int Height,float Scale,
        int Msaa,int ScalingMode,double? CpuMs,double? GpuMs,Counts Passes,
        double? GlobalSetupCpuMs,long? VideoBytes,long? TextureBytes,long? BufferBytes);
    internal sealed record Distribution(int Valid,double? MedianMs,double? P95Ms,double? P99Ms,double? WorstMs);
    internal sealed record ViewSummary(string View,int Epoch,int Rows,Distribution Cpu,Distribution Gpu);
    internal sealed record Report(string Renderer,string Driver,string Adapter,string Api,string DeviceType,
        int Rows,int Dropped,int Errors,ViewSummary[] Views);

    readonly Expedition owner;
    readonly Viewport root;
    SubViewport? room;
    ulong roomId;
    int roomEpoch,roomArmedAt;
    ulong nextUsec=SampleUsec;
    readonly List<Row> rows=new(Limit);
    readonly string renderer,driver,adapter,api,deviceType;
    int dropped,errors;
    bool stopped;

    QaRenderMetricsTape(Expedition expedition,Viewport main)
    {
        owner=expedition;root=main;
        renderer=RenderingServer.GetCurrentRenderingMethod().ToString();
        driver=RenderingServer.GetCurrentRenderingDriverName().ToString();
        adapter=RenderingServer.GetVideoAdapterName();api=RenderingServer.GetVideoAdapterApiVersion();
        deviceType=RenderingServer.GetVideoAdapterType().ToString();
    }

    internal static QaRenderMetricsTape? TryStart(QaCapture capture)
    {
        QaRenderMetricsTape? tape=null;
        try
        {
            if(!EligibleCurrent()||!capture.IsInsideTree()||capture.GetParent() is not Expedition owner||
                owner.GetViewport()!=capture.GetTree().Root)return null;
            tape=new QaRenderMetricsTape(owner,capture.GetTree().Root);
            RenderingServer.ViewportSetMeasureRenderTime(tape.root.GetViewportRid(),true);
            tape.RefreshRoom(0);
            return tape;
        }
        catch(Exception ex)
        {
            tape?.Dispose();
            GD.PushWarning("PIPE03 start unavailable: "+ex.GetType().Name);
            return null;
        }
    }

    static bool Live(GodotObject? obj)=>GodotObject.IsInstanceValid(obj);
    static void Disable(Viewport? view)
    {
        if(!Live(view))return; // a retired viewport owns no live RID
        RenderingServer.ViewportSetMeasureRenderTime(view!.GetViewportRid(),false);
    }
    void RefreshRoom(int interval)
    {
        var next=Live(owner)?owner.QaMirrorLakeViewport():null;
        ulong id=next?.GetInstanceId()??0UL;
        if(id==roomId)return;
        Disable(room);
        room=null;roomId=0;
        if(next==null)return;
        room=next;roomId=id;roomEpoch++;roomArmedAt=interval;
        RenderingServer.ViewportSetMeasureRenderTime(next.GetViewportRid(),true);
    }

    // Missing or unsupported measurements are blank, never a reported
    // zero-time frame. The headless fixture exercises this formatting
    // with explicitly synthetic samples only.
    internal static double? Positive(double value)=>double.IsFinite(value)&&value>0?value:null;
    static long? PositiveBytes(long bytes)=>bytes>0?bytes:null;

    Row Read(Viewport v,View kind,int epoch,int interval,ulong elapsed)
    {
        var rid=v.GetViewportRid();
        var size=v is SubViewport sub?sub.Size:(Vector2I)v.GetVisibleRect().Size;
        long Count(Viewport.RenderInfoType pass,Viewport.RenderInfo field)=>Convert.ToInt64(v.GetRenderInfo(pass,field));
        var counts=new Counts(
            Count(Viewport.RenderInfoType.Visible,Viewport.RenderInfo.ObjectsInFrame),
            Count(Viewport.RenderInfoType.Visible,Viewport.RenderInfo.DrawCallsInFrame),
            Count(Viewport.RenderInfoType.Visible,Viewport.RenderInfo.PrimitivesInFrame),
            Count(Viewport.RenderInfoType.Shadow,Viewport.RenderInfo.DrawCallsInFrame),
            Count(Viewport.RenderInfoType.Shadow,Viewport.RenderInfo.PrimitivesInFrame),
            Count(Viewport.RenderInfoType.Canvas,Viewport.RenderInfo.DrawCallsInFrame),
            Count(Viewport.RenderInfoType.Canvas,Viewport.RenderInfo.PrimitivesInFrame));
        bool main=kind==View.Root;
        long? Mem(RenderingServer.RenderingInfo info)=>main?
            PositiveBytes(Convert.ToInt64(RenderingServer.GetRenderingInfo(info))):null;
        return new(interval,elapsed,kind,epoch,size.X,size.Y,v.Scaling3DScale,(int)v.Msaa3D,(int)v.Scaling3DMode,
            Positive(RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid)),
            Positive(RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid)),counts,
            main?Positive(RenderingServer.GetFrameSetupTimeCpu()):null,
            Mem(RenderingServer.RenderingInfo.VideoMemUsed),Mem(RenderingServer.RenderingInfo.TextureMemUsed),
            Mem(RenderingServer.RenderingInfo.BufferMemUsed));
    }
    void Add(Row row)
    {
        if(rows.Count>=Limit){dropped++;return;}
        rows.Add(row);
    }

    internal void Sample(int interval,ulong elapsed)
    {
        if(stopped||elapsed<nextUsec)return;
        nextUsec=elapsed+SampleUsec;
        try
        {
            if(!Live(root)||!Live(owner)||!RenderingServer.RenderLoopEnabled){Dispose();return;}
            RefreshRoom(interval);
            if(interval>=WarmDraws)Add(Read(root,View.Root,0,interval,elapsed));
            if(Live(room)&&interval-roomArmedAt>=WarmDraws)
                Add(Read(room!,View.MirrorLake,roomEpoch,interval,elapsed));
        }
        catch(Exception ex)
        {
            errors++;
            Dispose();
            GD.PushWarning("PIPE03 sampling stopped: "+ex.GetType().Name);
        }
    }

    public void Dispose()
    {
        if(stopped)return;stopped=true;
        try{Disable(room);}catch(Exception){errors++;}
        try{Disable(root);}catch(Exception){errors++;}
        room=null;roomId=0;
    }

    internal static Distribution Summarize(IEnumerable<double?> values)
    {
        var sorted=values.Where(v=>v.HasValue&&Positive(v.Value).HasValue).Select(v=>v!.Value).Order().ToArray();
        int n=sorted.Length;
        if(n==0)return new(0,null,null,null,null);
        double At(double p)=>sorted[Math.Clamp((int)Math.Ceiling(n*p)-1,0,n-1)];
        return new(n,(sorted[(n-1)/2]+sorted[n/2])/2,At(.95),At(.99),sorted[^1]);
    }

    internal Report Summary()
        =>new(renderer,driver,adapter,api,deviceType,rows.Count,dropped,errors,
            rows.GroupBy(v=>(v.Kind,v.Epoch)).Select(g=>new ViewSummary(g.Key.Kind.ToString(),g.Key.Epoch,g.Count(),
                Summarize(g.Select(r=>r.CpuMs)),Summarize(g.Select(r=>r.GpuMs)))).ToArray());

    internal static string Csv(IEnumerable<Row> values)
    {
        var csv=new StringBuilder("frame_interval,elapsed_us,viewport,epoch,width,height,scale,msaa_enum,scale_mode_enum,render_cpu_ms,render_gpu_ms,visible_objects,visible_draw_calls,visible_primitives,shadow_draw_calls,shadow_primitives,canvas_draw_calls,canvas_primitives,global_setup_cpu_ms,global_video_bytes,global_texture_bytes,global_buffer_bytes\n");
        foreach(var r in values)
            csv.Append(CultureInfo.InvariantCulture,
                $"{r.Interval},{r.Elapsed},{r.Kind},{r.Epoch},{r.Width},{r.Height},{r.Scale:R},{r.Msaa},{r.ScalingMode},{r.CpuMs},{r.GpuMs},{r.Passes.VisibleObjects},{r.Passes.VisibleDraws},{r.Passes.VisiblePrimitives},{r.Passes.ShadowDraws},{r.Passes.ShadowPrimitives},{r.Passes.CanvasDraws},{r.Passes.CanvasPrimitives},{r.GlobalSetupCpuMs},{r.VideoBytes},{r.TextureBytes},{r.BufferBytes}\n");
        return csv.ToString();
    }
    internal string Csv()=>Csv(rows);
}

public partial class Expedition
{
    // Direct actual rehearsal ownership. A nearby portrait, character
    // creator, another stale viewport or an exiting menu is not Mirror Lake.
    internal SubViewport? QaMirrorLakeViewport()
    {
        if(!GodotObject.IsInstanceValid(dojo)||dojo!.IsQueuedForDeletion()||!dojo.IsInsideTree()||!dojo.inDojo||
            dojo.GetViewport() is not SubViewport room||room.IsQueuedForDeletion()||!room.IsInsideTree()||
            !room.OwnWorld3D||room.RenderTargetUpdateMode!=SubViewport.UpdateMode.Always||
            room.Size.X<=1||room.Size.Y<=1||room.GetParent()!=panel||panel==null||panel.IsQueuedForDeletion())
            return null;
        return room;
    }
}
