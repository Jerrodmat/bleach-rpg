using Godot;

namespace Adventure;

// PIPE02: controlled QA-only sample-format comparison. No warm-up effects,
// render-loop changes or global render settings. The real dojo is unchanged
// except the explicitly matched child viewport before it enters the tree.
internal static class QaDojoMsaa
{
    internal enum Arm { None,Legacy,MatchRoot }
    internal const string LegacySwitch="--qa-dojo-msaa=legacy", MatchSwitch="--qa-dojo-msaa=match-root";
    const string ProjectMsaa="rendering/anti_aliasing/quality/msaa_3d";
    internal const string AppliedMarker="qa_dojo_msaa_arm";

    internal static bool HasRequest(IEnumerable<string> args)=>
        args.Any(a=>a.StartsWith("--qa-dojo-msaa",StringComparison.Ordinal));

    internal static Arm SelectArm(IEnumerable<string> args)
    {
        var switches=args.Where(a=>a.StartsWith("--qa-dojo-msaa",StringComparison.Ordinal)).ToArray();
        if(switches.Length!=1||args.Any(a=>a.StartsWith("--qa-release-warmup",StringComparison.Ordinal)))return Arm.None;
        return switches[0] switch { LegacySwitch=>Arm.Legacy,MatchSwitch=>Arm.MatchRoot,_=>Arm.None };
    }

    internal static bool Eligible(IEnumerable<string> args,string display,bool renderLoop,bool customDir,
        string name,string path,string renderer,string? school,bool attached,bool normalArt,
        Viewport.Msaa root,int project,Viewport.Msaa existing,bool detached)
        => SelectArm(args)!=Arm.None&&renderer=="forward_plus"&&school=="Night Arc"&&attached&&normalArt&&
            root==Viewport.Msaa.Msaa4X&&project==(int)root&&existing==Viewport.Msaa.Disabled&&detached&&
            QaCapture.Allowed(args,display,renderLoop,customDir,name,path);

    internal static Arm Configure(Expedition owner,SubViewport room,string? school)
    {
        var args=OS.GetCmdlineUserArgs();
        var arm=SelectArm(args);
        if(arm==Arm.None)return arm;
        var root=owner.GetTree().Root;
        bool attached=owner.GetChildren().OfType<QaCapture>().Any(c=>c.IsInsideTree()&&!c.IsQueuedForDeletion());
        if(!Eligible(args,DisplayServer.GetName(),RenderingServer.RenderLoopEnabled,
            ProjectSettings.GetSetting("application/config/use_custom_user_dir",false).AsBool(),
            ProjectSettings.GetSetting("application/config/custom_user_dir_name","").AsString(),
            OS.GetUserDataDir(),RenderingServer.GetCurrentRenderingMethod().ToString(),school,attached,
            ZanInkCinematics.BlackWaveArtEnabled&&ZanInkCinematics.BlackWaveCacheEnabled,
            root.Msaa3D,ProjectSettings.GetSetting(ProjectMsaa,0).AsInt32(),room.Msaa3D,
            !room.IsInsideTree()&&room.GetParent()==null))
            return Arm.None;
        // A is the exact existing setting; do not even call its setter.
        if(arm==Arm.MatchRoot)room.Msaa3D=root.Msaa3D;
        // This marks the *actual* applied arm for capture boundaries, not a
        // statement about negotiated hardware samples or GPU elapsed time.
        room.SetMeta(AppliedMarker,arm.ToString());
        return arm;
    }

    internal readonly record struct ViewState(string Msaa,int Width,int Height,double Scaling,string ScalingMode,
        string ScreenSpaceAA,bool Taa,bool HDR2D,string Update,bool CurrentCamera,long Draws,long Primitives);
    internal sealed record Evidence(string Requested,string Applied,int Project3DMsaa,string Renderer,string Driver,
        string Adapter,string Api,ViewState Root,ViewState? Dojo,ViewState[] Portraits,
        long VideoBytes,long TextureBytes,long BufferBytes);

    static ViewState Read(Viewport vp)
    {
        Vector2I size=vp is SubViewport sv?sv.Size:(Vector2I)vp.GetVisibleRect().Size;
        return new(vp.Msaa3D.ToString(),size.X,size.Y,vp.Scaling3DScale,vp.Scaling3DMode.ToString(),
            vp.ScreenSpaceAA.ToString(),vp.UseTaa,vp.UseHdr2D,
            vp is SubViewport child?child.RenderTargetUpdateMode.ToString():"root",
            vp.GetCamera3D()!=null,Convert.ToInt64(vp.GetRenderInfo(Viewport.RenderInfoType.Visible,Viewport.RenderInfo.DrawCallsInFrame)),
            Convert.ToInt64(vp.GetRenderInfo(Viewport.RenderInfoType.Visible,Viewport.RenderInfo.PrimitivesInFrame)));
    }

    // Read only at existing timing boundaries, never in the timed frame loop
    // or casts. Root capture remains authoritative even when a room is mounted.
    internal static Evidence? Observe(QaCapture capture)
    {
        try{return ObserveCore(capture);}
        catch(Exception e){GD.PushWarning("PIPE02 boundary unavailable: "+e.GetType().Name);return null;}
    }
    static Evidence? ObserveCore(QaCapture capture)
    {
        var args=OS.GetCmdlineUserArgs();
        var arm=SelectArm(args);
        if(arm==Arm.None||!capture.IsInsideTree())return null;
        var root=capture.GetTree().Root;
        int project=ProjectSettings.GetSetting(ProjectMsaa,0).AsInt32();
        if(!Eligible(args,DisplayServer.GetName(),RenderingServer.RenderLoopEnabled,
            ProjectSettings.GetSetting("application/config/use_custom_user_dir",false).AsBool(),
            ProjectSettings.GetSetting("application/config/custom_user_dir_name","").AsString(),
            OS.GetUserDataDir(),RenderingServer.GetCurrentRenderingMethod().ToString(),"Night Arc",true,
            ZanInkCinematics.BlackWaveArtEnabled&&ZanInkCinematics.BlackWaveCacheEnabled,
            root.Msaa3D,project,Viewport.Msaa.Disabled,true))
            return null;
        var subs=root.FindChildren("*","SubViewport",true,false).OfType<SubViewport>()
            .Where(v=>v.IsInsideTree()&&!v.IsQueuedForDeletion()&&v.GetParent() is {} p&&!p.IsQueuedForDeletion()).ToArray();
        var rooms=subs.Where(v=>v.HasMeta(AppliedMarker)).ToArray();
        // An ambiguous transition must not be labelled as a valid room.
        var room=rooms.Length==1?rooms[0]:null;
        return new(arm.ToString(),room?.GetMeta(AppliedMarker).AsString()??"None",project,
            RenderingServer.GetCurrentRenderingMethod().ToString(),RenderingServer.GetCurrentRenderingDriverName().ToString(),
            RenderingServer.GetVideoAdapterName(),RenderingServer.GetVideoAdapterApiVersion(),Read(root),
            room==null?null:Read(room),subs.OfType<SoulIcon>().Select(Read).ToArray(),
            Convert.ToInt64(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed)),
            Convert.ToInt64(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TextureMemUsed)),
            Convert.ToInt64(RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.BufferMemUsed)));
    }
}
