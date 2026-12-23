using Godot;

namespace Adventure;

// PIPE01: strictly opt-in, isolated graphical QA. This prepares exactly
// one existing render resource, never a real or simulated combat action.
public partial class QaReleaseWarmup : Node
{
    internal enum Arm { Off,Cover,Wave }
    internal const string CoverSwitch="--qa-release-warmup=off",WaveSwitch="--qa-release-warmup=wave";
    internal static Arm SelectArm(IEnumerable<string> args)
    {
        bool cover=args.Contains(CoverSwitch,StringComparer.Ordinal),wave=args.Contains(WaveSwitch,StringComparer.Ordinal);
        return cover==wave||QaDojoMsaa.HasRequest(args)?Arm.Off:wave?Arm.Wave:Arm.Cover;
    }
    internal static bool Eligible(IEnumerable<string> args,string display,bool renderLoop,bool customUserDir,
        string name,string path,string renderer,string? school,bool captureAttached,bool captureBusy,bool normalArt)
        => SelectArm(args)!=Arm.Off&&captureAttached&&!captureBusy&&normalArt&&school=="Night Arc"&&
            renderer is ("forward_plus" or "mobile")&&QaCapture.Allowed(args,display,renderLoop,customUserDir,name,path);

    readonly record struct Pipelines(long Mesh,long Surface,long Draw,long Specialization,long Canvas);
    readonly record struct ViewportFrame(long Draws,long Primitives);
    enum Beat { Cover,MountPending,Sample,HidePending,Clear,FinishPending,Done }
    Beat beat;
    Arm arm;
    TextureRect frame=null!;
    SubViewport room=null!;
    Expedition parentExpedition=null!,rehearsal=null!;
    Node3D worldActors=null!;
    Camera3D camera=null!;
    ColorRect? cover;
    MeshInstance3D? sample;
    QaCapture[] captures=[];
    Action? abortToPath;
    bool subscribed,physicsWas,finished;
    ulong started;
    int expectedTriangles;
    Pipelines beforeMount,afterSample,afterClear;
    ViewportFrame coverFrame,sampleFrame,clearFrame;
    Vector3 samplePosition;

    internal bool BlocksInput=>!finished;
    internal static QaReleaseWarmup? TryStart(Expedition owner,TextureRect frame,SubViewport room,
        Expedition rehearsal,Node3D worldActors,Camera3D camera,string? school,Action abortToPath)
    {
        var args=OS.GetCmdlineUserArgs();
        if(SelectArm(args)==Arm.Off)return null; // normal launch does not mount, log or pause anything
        var rootCapture=owner.GetChildren().OfType<QaCapture>().FirstOrDefault();
        var captures=owner.FindChildren("QaCapture","Node",true,false).OfType<QaCapture>()
            .Concat(rootCapture==null?Array.Empty<QaCapture>():new[]{rootCapture}).Distinct().ToArray();
        string renderer=RenderingServer.GetCurrentRenderingMethod().ToString();
        if(!Eligible(args,DisplayServer.GetName(),RenderingServer.RenderLoopEnabled,
            ProjectSettings.GetSetting("application/config/use_custom_user_dir",false).AsBool(),
            ProjectSettings.GetSetting("application/config/custom_user_dir_name","").AsString(),
            OS.GetUserDataDir(),renderer,school,rootCapture!=null,
            captures.Any(c=>c.TimingBusy||c.PreparingReleaseVisuals),
            ZanInkCinematics.BlackWaveArtEnabled&&ZanInkCinematics.BlackWaveCacheEnabled))
            return null;
        var ticket=new QaReleaseWarmup{
            Name="QaReleaseWarmup",ProcessMode=ProcessModeEnum.Always,
            arm=SelectArm(args),frame=frame,room=room,parentExpedition=owner,rehearsal=rehearsal,
            worldActors=worldActors,camera=camera,captures=captures,abortToPath=abortToPath
        };
        // Actual configured root/dojo/portrait viewport settings before any
        // warm geometry is constructed. They are observations, not toggles.
        ticket.started=Time.GetTicksUsec();
        ticket.physicsWas=rehearsal.IsPhysicsProcessing();
        try
        {
            ticket.Diagnostics("begin");
            rehearsal.SetPhysicsProcess(false);
            foreach(var capture in captures)capture.PreparingReleaseVisuals=true;
            ticket.cover=new ColorRect{Name="QaNightArcPreparing",Color=new Color("090f1c"),
                MouseFilter=Control.MouseFilterEnum.Ignore,ZIndex=100};
            frame.AddChild(ticket.cover);
            ticket.cover.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            var label=new Label{
                Text="Preparing Night Arc visuals…\nG / Esc to return",
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,
                MouseFilter=Control.MouseFilterEnum.Ignore
            };
            label.AddThemeFontSizeOverride("font_size",22);
            ticket.cover.AddChild(label);label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            frame.AddChild(ticket);
            if(!ticket.IsInsideTree())throw new InvalidOperationException("QA ticket not mounted");
            return ticket;
        }
        catch(Exception e)
        {
            ticket.Finish(true,false,"setup failed: "+e.GetType().Name);
            if(ticket.IsInsideTree())ticket.QueueFree();else ticket.Free();
            return null;
        }
    }
    void Diagnostics(string stage)
    {
        string Info(Viewport vp)=>$"{vp.Msaa3D}/{vp.Scaling3DScale:F2}/{vp.ScreenSpaceAA}";
        string Portraits()=>string.Join(",",parentExpedition.FindChildren("*","SubViewport",true,false)
            .OfType<SoulIcon>().Where(p=>!p.IsQueuedForDeletion())
            .Select(p=>$"{Info(p)}:{p.RenderTargetUpdateMode}"));
        GD.Print($"PIPE01 {stage} arm={arm} renderer={RenderingServer.GetCurrentRenderingMethod()} "+
            $"driver={RenderingServer.GetCurrentRenderingDriverName()} gpu={RenderingServer.GetVideoAdapterName()} "+
            $"api={RenderingServer.GetVideoAdapterApiVersion()} root={Info(parentExpedition.GetTree().Root)} "+
            $"dojo={Info(room)} portraits=[{Portraits()}] dojo_update={room.RenderTargetUpdateMode} size={room.Size}");
    }
    static Pipelines Counts()=>new(
        Convert.ToInt64(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsMesh)),
        Convert.ToInt64(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsSurface)),
        Convert.ToInt64(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsDraw)),
        Convert.ToInt64(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsSpecialization)),
        Convert.ToInt64(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.PipelineCompilationsCanvas)));
    ViewportFrame FrameStats()=>new(
        Convert.ToInt64(room.GetRenderInfo(Viewport.RenderInfoType.Visible,Viewport.RenderInfo.DrawCallsInFrame)),
        Convert.ToInt64(room.GetRenderInfo(Viewport.RenderInfoType.Visible,Viewport.RenderInfo.PrimitivesInFrame)));
    static string Diff(Pipelines a,Pipelines b)=>
        $"mesh={b.Mesh-a.Mesh} surface={b.Surface-a.Surface} draw={b.Draw-a.Draw} spec={b.Specialization-a.Specialization} canvas={b.Canvas-a.Canvas}";
    bool LiveTarget()=>!finished&&GodotObject.IsInstanceValid(frame)&&frame.IsVisibleInTree()&&
        GodotObject.IsInstanceValid(cover)&&cover!.IsVisibleInTree()&&cover.Color.A==1f&&
        cover.Size.IsEqualApprox(frame.Size)&&
        GodotObject.IsInstanceValid(room)&&room.IsInsideTree()&&!room.IsQueuedForDeletion()&&
        room.RenderTargetUpdateMode==SubViewport.UpdateMode.Always&&room.Size.X>1&&room.Size.Y>1&&
        GodotObject.IsInstanceValid(rehearsal)&&rehearsal.IsInsideTree()&&!rehearsal.IsQueuedForDeletion()&&
        GodotObject.IsInstanceValid(camera)&&camera.IsInsideTree()&&camera.GetViewport()==room&&room.GetCamera3D()==camera&&
        GodotObject.IsInstanceValid(worldActors)&&worldActors.GetViewport()==room&&
        frame.Texture!=null&&frame.Texture.GetRid()==room.GetTexture().GetRid()&&RenderingServer.RenderLoopEnabled;

    public override void _Ready()
    {
        beat=Beat.Cover;
        RenderingServer.FramePostDraw+=PostDraw;subscribed=true;
        SetProcess(true);
    }
    public override void _Process(double delta)
    {
        if(!finished&&Time.GetTicksUsec()-started>=700_000)Abort("timeout; rehearsal closed rather than expose a stale warmup frame");
    }
    void PostDraw()
    {
        if(finished)return;
        // All mutations are deferred out of the rendering notification.
        // Actual target viewport workload is a diagnostic, not per-mesh
        // GPU elapsed time or proof of a particular pipeline compilation.
        if(!LiveTarget()){beat=Beat.FinishPending;Callable.From(()=>Abort("target viewport unavailable")).CallDeferred();return;}
        switch(beat)
        {
            case Beat.Cover:
                coverFrame=FrameStats();beforeMount=Counts();
                beat=Beat.MountPending;Callable.From(Mount).CallDeferred();break;
            case Beat.Sample:
                sampleFrame=FrameStats();afterSample=Counts();
                beat=Beat.HidePending;Callable.From(HideSample).CallDeferred();break;
            case Beat.Clear:
                clearFrame=FrameStats();afterClear=Counts();
                beat=Beat.FinishPending;Callable.From(Complete).CallDeferred();break;
        }
    }
    void Mount()
    {
        if(beat!=Beat.MountPending||finished)return;
        if(!LiveTarget()||coverFrame.Draws<=0||coverFrame.Primitives<=0){Abort("cover frame had no actual dojo draw");return;}
        try
        {
            if(arm==Arm.Wave)
            {
                // Project into the ACTUAL rehearsal camera, not an offscreen
                // dummy viewport with a different MSAA or environment.
                samplePosition=camera.ProjectPosition(new(room.Size.X*.5f,room.Size.Y*.35f),4f);
                if(!camera.IsPositionInFrustum(samplePosition)){Abort("sample outside actual camera frustum");return;}
                sample=ZanInkCinematics.MountBlackWaveWarmSample(worldActors,samplePosition,-camera.GlobalBasis.Z);
                if(sample?.Mesh is not ArrayMesh mesh||sample.GetViewport()!=room||!sample.IsVisibleInTree()||
                    sample.GlobalPosition.DistanceTo(samplePosition)>.002f||mesh.SurfaceGetArrayIndexLen(0)!=5640)
                {Abort("actual normal wave mesh or target ownership unavailable");return;}
                expectedTriangles=mesh.SurfaceGetArrayIndexLen(0)/3;
            }
            beat=Beat.Sample;
        }
        catch(Exception e){Abort("render-only mount failed: "+e.GetType().Name);}
    }
    void HideSample()
    {
        if(beat!=Beat.HidePending||finished)return;
        if(!LiveTarget()){Abort("target lost before clear frame");return;}
        if(GodotObject.IsInstanceValid(sample))
        {
            if(!sample!.IsVisibleInTree()||!camera.IsPositionInFrustum(sample.GlobalPosition))
            {Abort("sample was not in active camera at its rendered boundary");return;}
            sample.Hide();
        }
        // Keep cover visible for another genuine viewport update. The player
        // never receives the previously captured sample behind the cover.
        beat=Beat.Clear;
    }
    void Complete()
    {
        if(beat!=Beat.FinishPending||finished)return;
        if(!LiveTarget()||clearFrame.Draws<=0||sampleFrame.Draws<=0||
            clearFrame.Primitives<=0||sampleFrame.Primitives<=0)
        {Abort("no verified target viewport clear frame");return;}
        bool validWave=arm!=Arm.Wave||GodotObject.IsInstanceValid(sample)&&!sample!.IsVisibleInTree()&&
            expectedTriangles==1880&&sampleFrame.Draws>Math.Max(coverFrame.Draws,clearFrame.Draws)&&
            sampleFrame.Primitives-Math.Max(coverFrame.Primitives,clearFrame.Primitives)>=expectedTriangles*.75;
        Diagnostics("end");
        GD.Print($"PIPE01 actual target viewport workload cover={coverFrame} sample={sampleFrame} clear={clearFrame} "+
            $"expected_wave_triangles={expectedTriangles} mount_sample_global_delta={Diff(beforeMount,afterSample)} "+
            $"full_global_delta={Diff(beforeMount,afterClear)}; no per-mesh pipeline attribution");
        // A positive aggregate viewport workload difference, exact visible
        // sample/frustum/normal mesh and real post-draw are conservative
        // eligibility evidence. They still do not prove shader causality.
        Finish(true,validWave,validWave?"completed-target-frames":"sample draw unverified; discarded");
    }
    void Abort(string reason)
    {
        if(finished)return;
        var goBack=abortToPath;
        Finish(false,false,reason);
        // Close the whole QA rehearsal rather than risk revealing the stale
        // sample texture when no genuine clear frame was observed.
        goBack?.Invoke();
    }
    internal void CancelForLeave()=>Finish(false,false,"user-canceled");
    void Finish(bool resume,bool keepSample,string reason)
    {
        if(finished)return;
        finished=true;beat=Beat.Done;SetProcess(false);
        if(subscribed){RenderingServer.FramePostDraw-=PostDraw;subscribed=false;}
        foreach(var capture in captures)
            if(GodotObject.IsInstanceValid(capture))capture.PreparingReleaseVisuals=false;
        if(GodotObject.IsInstanceValid(sample))
        {
            sample!.Hide();
            if(!keepSample){sample.QueueFree();sample=null;}
        }
        if(GodotObject.IsInstanceValid(cover)){cover!.Hide();cover.QueueFree();cover=null;}
        if(resume&&GodotObject.IsInstanceValid(rehearsal)&&!rehearsal.IsQueuedForDeletion())
            rehearsal.SetPhysicsProcess(physicsWas);
        GD.Print($"PIPE01 loading {arm} elapsed_ms={(Time.GetTicksUsec()-started)/1000d:F2} state={reason}");
        abortToPath=null;
    }
    public override void _ExitTree()
    {
        if(!finished)Finish(false,false,"room-exited");
        if(GodotObject.IsInstanceValid(sample)&&!sample!.IsQueuedForDeletion())sample.QueueFree();
        sample=null;
    }
}
