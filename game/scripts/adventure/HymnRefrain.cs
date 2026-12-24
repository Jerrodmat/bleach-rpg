using Godot;

namespace Adventure;

public partial class Expedition
{
    HymnRefrainRun? hymnRefrain;
    bool OfferHymnRefrain=>j.Realm==2&&!RaidActive&&!duel&&!Online&&!OnlineBusy&&
        !PartyJoined&&PartyMembers.Count<=1&&DreadLock==null&&
        OS.GetCmdlineUserArgs().Contains("hymn-refrain");
    bool LocalHymnRefrain=>RaidActive&&HymnPreviewMode&&!duel&&!Guest&&j.Movement.Footwork>0;

    void OpenHymnRefrain()
    {
        if(!OfferHymnRefrain)return;
        var list=Menu("The Hollow Hymn   /   Violet Refrain",
            "Hold any violet mark at the wave. Follow its mark into mint for the echo. "+
            "Below half, wait for the first echo to hit before moving to the gold destination.\n\n"+
            "Complete the line to aim one W + Shift step back at the boss. It costs normal spirit and needs Footwork 1. "+
            "Missing a mark only loses the step assist. Red still hits at every height.\n\n"+DreadRules);
        if(j.Movement.Footwork>0)Button(list,"Begin solo Refrain",StartHymnRefrain);
        Button(list,"Back to Dread",OpenDread);
    }

    void StartHymnRefrain()
    {
        if(!OfferHymnRefrain||j.Movement.Footwork<1)return;
        StartRaid(true);
        if(LocalHymnRefrain)hymnRefrain=new(raidArena);
    }

    sealed class HymnRefrainRun
    {
        internal const float Radius=.86f;
        internal readonly MeshInstance3D[] Marks=new MeshInstance3D[3];
        internal int Choice=-1;
        internal float ReturnUntil;

        // Broken line with three inward teeth. No filled area, no collision.
        internal HymnRefrainRun(Node3D arena)
        {
            var plane=new PlaneMesh{Size=Vector2.One*(2*Radius)};
            var ink=new Shader{Code="""
                shader_type spatial;
                render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
                uniform float progress;
                uniform bool held;
                void fragment(){
                    vec2 p=UV*2.0-1.0;
                    float r=length(p);
                    if(r>1.0 || r<0.38)discard;
                    float a=atan(p.y,p.x);
                    float edge=smoothstep(0.88,0.93,r)*(1.0-smoothstep(0.97,1.0,r));
                    float tooth=abs(fract(a*0.47746483+0.5)-0.5);
                    float tip=0.70-0.25*progress;
                    float cut=1.0-smoothstep(0.036,0.084,abs(r-tip-tooth*2.9));
                    float line=max(edge*smoothstep(0.06,0.11,tooth),cut*(1.0-smoothstep(0.76,0.86,r)));
                    if(line<0.01)discard;
                    vec3 color=held?vec3(0.96,0.77,1.0):vec3(0.51,0.16,0.96);
                    ALBEDO=color;
                    EMISSION=color*(held?0.85:0.4);
                    ALPHA=line*0.96;
                }
                """};
            for(int i=0;i<Marks.Length;i++)
            {
                Marks[i]=new MeshInstance3D{Name="RefrainMark"+i,Visible=false,Mesh=plane,
                    MaterialOverride=new ShaderMaterial{Shader=ink},
                    CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
                arena.AddChild(Marks[i]);
            }
        }

        internal void Hide(){foreach(var m in Marks)m.Hide();}
    }

    // Three choices are wholly inside the existing wave safety region.
    // Echo one answers in the same lane. Echo two lands exactly on the
    // established gold destination, only once its real paint has rotated.
    Vector3 RefrainPoint(int i)
    {
        var p=SignatureProgress.Refuge(RaidBeat,i);
        var axis=new Vector3(p.X,0,p.Y);
        return RaidSite+(raidView.Phase switch
        {
            RaidPhase.Retreat=>axis.Normalized()*6.5f,
            RaidPhase.Gather=>axis.Normalized()*1.35f,
            _ when raidView.Echo==0=>axis.Normalized()*4.05f,
            _=>axis
        });
    }

    int RefrainStanding(HymnRefrainRun run)
    {
        if(life<=0||!InRaid(body.Position)||DreadThreat(raidView.Phase,RaidBeat,body.Position))return -1;
        for(int i=0;i<3;i++)
        {
            if(raidView.Phase==RaidPhase.Echo&&run.Choice!=i)continue;
            if(Flat(body.Position-RefrainPoint(i)).LengthSquared()<=
                HymnRefrainRun.Radius*HymnRefrainRun.Radius)return i;
        }
        return -1;
    }

    // Host publication before raidView changes. Sample the player on the
    // impact frame. Guarding red or crossing a mark early earns nothing.
    void CommitHymnRefrain(RaidView next)
    {
        var run=hymnRefrain!;
        run.Hide();
        run.ReturnUntil=0;
        if(!LocalHymnRefrain||next!=CurrentRaidView){hymnRefrain=null;return;}
        int index=DreadImpactDue(raidView,next)&&raidView.Round>0?RefrainStanding(run):-1;
        run.Choice=-1;
        if(index<0)return;
        if(next.Phase==RaidPhase.Exposed)
        {
            run.ReturnUntil=Mathf.Min(next.Until-Footwork.Duration,time+AerialProgress.PursuitWindow(j.Movement.Footwork));
            return;
        }
        if(next.Phase!=RaidPhase.Echo)return;
        if(next.Echo==0){run.Choice=index;return;}
        // Respect the stock nearest legal gold target, including its stable
        // tie break. Refresh once for entry on the final physics frame.
        DrawHymnRoutePreview();
        if(HymnNextCue() is {} dest&&HymnDestinationLegal(dest))run.Choice=hymnPreviewChoice;
    }

    void DrawHymnRefrain()
    {
        var run=hymnRefrain!;
        if(!LocalHymnRefrain){run.Hide();hymnRefrain=null;return;}
        if(life<=0||!InRaid(body.Position)){run.Hide();run.Choice=-1;run.ReturnUntil=0;return;}
        if(raidView.Phase is not (RaidPhase.Retreat or RaidPhase.Gather or RaidPhase.Echo))return;
        bool echoing=raidView.Phase==RaidPhase.Echo;
        int held=RefrainStanding(run);
        float window=echoing?RaidProgress.EchoTime(j.Realm):RaidProgress.Warning;
        float progress=Mathf.Clamp(1-(raidView.Until-WorldTime)/window,0,1);
        for(int i=0;i<3;i++)
        {
            var marker=run.Marks[i];
            marker.Visible=!echoing||run.Choice==i;
            if(!marker.Visible)continue;
            marker.Position=RefrainPoint(i)+Vector3.Up*(body.Position.Y+.16f);
            var ink=(ShaderMaterial)marker.MaterialOverride;
            ink.SetShaderParameter("held",held==i);
            ink.SetShaderParameter("progress",progress);
        }
    }

    bool HymnReturnReady(HymnRefrainRun run)=>
        time<run.ReturnUntil&&LocalHymnRefrain&&RaidVulnerable(body.Position)&&
        raidBoss is {Hp:>0} boss&&foes.Contains(boss)&&Form!=0&&life>0&&
        panel==null&&!Participating&&clash==null&&practice==null&&
        (focus==null||focus==boss&&Mathf.Abs(boss.A.Pos.Y-body.Position.Y)<=1)&&
        !CanPursue&&(pursuitTarget==null||time>=pursuitUntil)&&
        perfectUntil<=time&&flow.CounterUntil<=time&&
        Flat(boss.A.Pos-body.Position).Length()>2&&
        boss.A.Pos.DistanceTo(body.Position)<=AerialProgress.PursuitRange(j.Movement.Footwork)&&
        (body.IsOnFloor()?ClearTownPath(body.Position,boss.A.Pos):ClearFlightPath(body.Position,boss.A.Pos));

    // PreparePursuit calls this only after the normal paid, forward-only
    // step and higher-priority pursuit gates. Use the existing swept height
    // step without arming chase rewards, a new target, or a free counter.
    bool TakeHymnReturn(out Vector3 end,out float range)
    {
        end=default;range=0;
        if(hymnRefrain is not {} run||dodge<=0||!HymnReturnReady(run))return false;
        end=raidBoss!.A.Pos;
        range=AerialProgress.PursuitRange(j.Movement.Footwork);
        run.ReturnUntil=0;
        return true;
    }

    string HymnRefrainHint(string action)
    {
        if(hymnRefrain is not {} run||!LocalHymnRefrain||life<=0)return action;
        if(raidView.Phase==RaidPhase.Exposed&&HymnReturnReady(run)&&dash<=0&&dodge<=0&&energy>=StepCost)
            return action+$" · W + Shift return {run.ReturnUntil-time:0.0}s";
        if(raidView.Phase is not (RaidPhase.Retreat or RaidPhase.Gather or RaidPhase.Echo)||
            DreadThreat(raidView.Phase,RaidBeat,body.Position))return action;
        if(raidView.Phase==RaidPhase.Echo&&run.Choice<0)return action;
        if(HymnNextCue()!=null)
            return RefrainStanding(run)>=0?action:action.Replace("Hold now","Aim violet now");
        return action+(RefrainStanding(run)>=0?" · Hold violet":" · Aim for violet");
    }
}
