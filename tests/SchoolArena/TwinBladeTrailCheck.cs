using Godot;

namespace Adventure;

public partial class TwinBladeTrailCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            await Actor.CheckTwinBladeTrails(this);
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

internal sealed partial class Actor
{
    static void TrailNeed(bool ok,string message)
    {
        if(!ok)throw new InvalidOperationException(message);
    }

    static (MeshInstance3D R,MeshInstance3D L,Vector3 RT,Vector3 LT,Vector3 RH,Vector3 LH)
        BladeEndpoints(Actor a,ReleaseVisual visual)
    {
        string rightName,leftName;
        Vector3 rt,lt,rh,lh;
        if(visual.IsTrueTwin)
        {
            rightName=visual.IsDemiHollow?"Canon_DemiHollow_Right":"Canon_Zangetsu_TrueTwin_Right";
            leftName="Canon_Zangetsu_TrueTwin_Left";
            rt=new(0,1.73f,.20f);lt=new(0,.89f,.16f);
            rh=new(0,.12f,0);lh=new(0,.13f,0);
        }
        else if(visual.Equipped?.Name=="Shadow Play")
        {
            rightName="Canon_KatenKyokotsu_Right";leftName="Canon_KatenKyokotsu_Left";
            rt=new(0,1.54f,.486f);lt=new(0,1.54f*.77f,.486f*.82f);
            rh=lh=new(0,.165f,0);
        }
        else
        {
            rightName="Canon_Sogyo_Right";leftName="Canon_Sogyo_Left";
            rt=lt=new(0,1.47f,.18f);rh=lh=new(0,.16f,0);
        }
        var right=a.Rig.WeaponSocket.GetNode<MeshInstance3D>("SpiritEdge/"+rightName);
        var left=a.TwinBladeSocket!.GetNode<MeshInstance3D>(leftName);
        bool ActualVertex(MeshInstance3D mesh,Vector3 point)
        {
            using var data=mesh.Mesh!.SurfaceGetArrays(0);
            var vertices=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            return vertices.Any(v=>v.DistanceTo(point)<.0001f);
        }
        TrailNeed(ActualVertex(right,rt)&&ActualVertex(left,lt),
            "Expected trail tip must be an actual forged blade vertex");
        return(right,left,rt,lt,rh,lh);
    }

    static float EdgeMotion(List<Edge> line)
    {
        float total=0;
        for(int i=1;i<line.Count;i++)total+=line[i].Tip.DistanceTo(line[i-1].Tip);
        return total;
    }

    static async Task<(int contacts,int dual,float oldGap)> TrialTwinTrail(Node3D scene,ReleaseVisual visual,int fps)
    {
        var actor=new Actor(scene,1,"Paired trail QA",look:Look.Default(1) with{
            Female=fps==30,Build=fps==30?Look.Lean:Look.Broad});
        float dt=1f/fps,time=0;
        try
        {
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            actor.WearRelease(visual,.55f);
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            void Pose()
            {
                actor.AdvanceRelease(dt);
                actor.Pose(time+=dt,dt,false);
            }
            for(int n=0;n<fps/2;n++)Pose();
            var blade=BladeEndpoints(actor,visual);
            TrailNeed(actor.RegaliaFx!.TwinVisible&&actor.TwinIndependentGrip,"Actual paired blades not in independent grips");
            float oldGap=0;
            int dual=0,contacts=0,sampled=0;
            void Inspect(bool contact)
            {
                if(actor.edges.Count==0||Mathf.Abs(actor.edges[^1].Stamp-actor.trailTime)>.00001f)return;
                TrailNeed(actor.twinEdges.Count>0&&
                    Mathf.Abs(actor.twinEdges[^1].Stamp-actor.trailTime)<.00001f,
                    "Actual visible companion missing matching trail sample");
                var r=actor.edges[^1];var l=actor.twinEdges[^1];
                TrailNeed(r.Hilt.DistanceTo(blade.R.ToGlobal(blade.RH))<.002f&&
                    r.Tip.DistanceTo(blade.R.ToGlobal(blade.RT))<.002f&&
                    l.Hilt.DistanceTo(blade.L.ToGlobal(blade.LH))<.002f&&
                    l.Tip.DistanceTo(blade.L.ToGlobal(blade.LT))<.002f,
                    "Sampled streak detached from actual forged cutting vertices");
                var legacy=actor.Rig.WeaponSocket.ToGlobal(new Vector3(0,1.43f*actor.bladeLength,.106f));
                oldGap=Mathf.Max(oldGap,legacy.DistanceTo(r.Tip));
                sampled++;
                if(contact)contacts++;
                if(actor.edges.Count>=2)
                {
                    int surfaces=actor.ribbonMesh!.GetSurfaceCount();
                    bool moving=actor.twinEdges.Count>=2&&EdgeMotion(actor.twinEdges)>=.055f;
                    TrailNeed(surfaces==(moving?9:6),
                        "Primary alpha strip order changed, or companion drew a static/duplicate sheet");
                    if(moving)dual++;
                }
            }
            actor.BeginStrike(3);
            var beat=AttackBeat.Sword(0,3);
            TrailNeed(actor.attackBeat==beat&&Mathf.Abs(beat.Contact-19f/60f)<.00001f&&
                Mathf.Abs(beat.Recovery-37f/60f)<.00001f&&beat.Range==3.5f&&beat.Advance==1.6f,
                "Real basic combat timing/reach changed");
            for(int n=0;n<Mathf.CeilToInt((beat.Recovery+.15f)/dt);n++)
            {
                Pose();Inspect(Mathf.Abs(actor.currentPose.At-.5f)<.0001f);
            }
            TrailNeed(contacts>0&&sampled>=3&&oldGap>.045f&&dual>0,
                $"Missing material real dual motion/contact, old tip error={oldGap:F3}, dual={dual}, contacts={contacts}");
            var cache=actor.strikeRibbon!;
            actor.CancelStrike();
            TrailNeed(actor.edges.Count==0&&actor.twinEdges.Count==0&&actor.ribbonMesh!.GetSurfaceCount()==0,
                "Actual strike cancel left ghost trail");

            // This is the same native pose input as a true Jujisho cast.
            // Demi and ordinary paired schools intentionally do not gain
            // the true-Zangetsu cross cue, but still follow real steel.
            actor.StrikeStep=0;actor.Skill=1;actor.Swing=.34f;
            actor.TwinCrossCue=visual.IsTrueTwin&&!visual.IsDemiHollow;
            for(int n=0;n<Mathf.CeilToInt(.12f/dt);n++)
            {
                Pose();Inspect(false);
            }
            TrailNeed(actor.edges.Count>=2&&actor.twinEdges.Count>=2,
                "Actual skill draw window failed dual sample");
            // Same-frame form replacement must not join old points to
            // a different owner's blade, even when both remain paired.
            actor.WearRelease(visual,.55f);
            TrailNeed(actor.edges.Count==0&&actor.twinEdges.Count==0&&actor.ribbonMesh!.GetSurfaceCount()==0,
                "Replacing paired manifestation retained old streak");
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            actor.CancelStrike();actor.BeginStrike(3);
            blade=BladeEndpoints(actor,visual);
            for(int n=0;n<Mathf.CeilToInt((beat.Contact+.025f)/dt);n++)Pose();
            TrailNeed(actor.edges.Count>=2&&actor.twinEdges.Count>=2&&actor.strikeRibbon==cache,
                "Native cache duplicated or replacement did not trace");
            actor.RegaliaFx!.Fold();Pose();
            TrailNeed(actor.edges.Count==0&&actor.twinEdges.Count==0&&actor.ribbonMesh!.GetSurfaceCount()==0,
                "Fold kept a paired trail or drew a phantom sealed blade");
            actor.ClearRelease();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            actor.CancelStrike();actor.BeginStrike(3);
            bool ordinary=false;
            for(int n=0;n<Mathf.CeilToInt((beat.Contact+.08f)/dt);n++)
            {
                Pose();
                if(actor.edges.Count==0||Mathf.Abs(actor.edges[^1].Stamp-actor.trailTime)>.00001f)continue;
                var sample=actor.edges[^1];var socket=actor.Rig.WeaponSocket;
                TrailNeed(actor.twinEdges.Count==0&&sample.Hilt.DistanceTo(socket.GlobalPosition)<.002f&&
                    sample.Tip.DistanceTo(socket.ToGlobal(new Vector3(0,1.43f*actor.bladeLength,.106f)))<.002f&&
                    (actor.edges.Count==1||actor.ribbonMesh!.GetSurfaceCount()==6),
                    "Ordinary original right-blade path unexpectedly changed");
                ordinary=true;
            }
            TrailNeed(ordinary&&actor.strikeRibbon==cache,"Ordinary trail after fold missing or cache changed");
            actor.CancelStrike();
            return(contacts,dual,oldGap);
        }
        finally
        {
            actor.Root.QueueFree();
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
        }
    }

    internal static async Task CheckTwinBladeTrails(Node3D scene)
    {
        ReleaseVisual School(string key)
        {
            int index=Array.FindIndex(SchoolCatalog.Routes[1],s=>s.Name==key);
            var school=SchoolCatalog.Routes[1][index];
            return new(1,school.Motif,school.Pattern,0,index);
        }
        var twin=School("Night Arc") with{TrueTwin=true};
        var katen=School("Shadow Play");
        var sogyo=School("Twin Rivers");
        int checks=0;
        foreach(var form in new[]{twin,twin with{DemiActive=true},katen,katen with{Bankai=true},sogyo,sogyo with{Bankai=true}})
        foreach(int fps in new[]{30,60})
        {
            var result=await TrialTwinTrail(scene,form,fps);
            GD.Print($"PAIRED TRAIL PASS {form.Equipped!.Name} demi={form.DemiActive} bankai={form.Bankai} {fps}fps "+
                $"oldTipGap={result.oldGap:F3}m actualContact={result.contacts} dualFrames={result.dual}");
            checks++;
        }
        TrailNeed(checks==12,"Wrong paired-stage coverage");
        GD.Print($"PAIRED TRAIL COMPLETE {checks} real pose/cast/replacement/fold checks, actual mesh vertices, same trail cache");
    }
}
