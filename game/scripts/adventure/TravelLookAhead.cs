using Godot;

namespace Adventure;

public partial class Expedition
{
    // QA-only. All angles in radians. No steering, orbit translation, lens
    // zoom, new rays or input reads. ClearCamera resets this on realm changes.
    bool travelLookAheadEnabled=OS.GetCmdlineUserArgs().Contains("travel-look-ahead");
    Vector2 travelLook;

    static Vector2 TravelTurn(Vector2 current,Vector2 wanted,float dt)
    {
        if(!float.IsFinite(dt)||dt<=0)return current;
        dt=Mathf.Min(dt,.10f);
        float gap=current.DistanceTo(wanted);
        if(gap<.00001f)return wanted;
        // Integrate a speed-limited exponential along the shortest segment.
        // Reversals cannot overshoot and letting go recenters more quickly.
        float rate=wanted==Vector2.Zero?17f:12f;
        const float speed=1.35f;
        float linearTime=Mathf.Max(0,(gap-speed/rate)/speed);
        float remaining=dt<=linearTime ? gap-speed*dt :
            (gap-speed*linearTime)*Mathf.Exp(-rate*(dt-linearTime));
        return current.Lerp(wanted,Mathf.Clamp(1-remaining/gap,0,1));
    }

    // Called on a freshly aimed camera, after the arm ray and before roll.
    // Use actual displacement velocity, never intended velocity into a wall.
    void FrameTravelLookAhead(Vector3 aim,float dt)
    {
        if(!travelLookAheadEnabled||!cinematic||duel||Online||OnlineBusy||inDojo||
            j.OpeningActive||life<=0||Participating||clash!=null||focus!=null||
            guard||pending!=null||dodge>0||bossView>0||warningCameraWeight>.001f||
            time<impactAt+.24f||time<defendedAt+.46f||time<counterAt+.51f||
            (Released&&releaseRevealPower>=0&&ReleaseAge-releaseRevealAt<.87f))
        {
            travelLook=Vector2.Zero;
            return;
        }
        if(!Traveling&&travelLook==Vector2.Zero)return;
        float distance=camera.Position.DistanceTo(aim);
        // Traverse caps combat sprints at 10 m/s. Reuse its result rather than
        // scanning foes again or asking CanPursue to cast another sightline.
        if(distance<=3f||time<combatUntil||recovery>0||flow.ChainUntil>time||
            InsideRaid(body.Position)||(pursuitTarget!=null&&time<pursuitUntil)||
            (Traveling&&traversal.SpeedLimit<=10f))
        {
            travelLook=Vector2.Zero;
            return;
        }
        Basis orbit=camera.Basis;
        Vector2 wanted=Vector2.Zero;
        if(Traveling&&panel==null)
        {
            var velocity=body.GetRealVelocity()-FloorMotion;
            float side=velocity.Dot(orbit.X);
            float rise=Flying?velocity.Y:0;
            if(float.IsFinite(side)&&float.IsFinite(rise))
            {
                // Idle drift, ordinary walking and elevator motion earn no turn.
                wanted=new Vector2(.165f*Mathf.Sign(side)*Mathf.SmoothStep(10,40,Mathf.Abs(side)),
                    .10f*Mathf.Sign(rise)*Mathf.SmoothStep(6,26,Mathf.Abs(rise))).LimitLength(.17f);
            }
        }
        travelLook=TravelTurn(travelLook,wanted,panel==null?dt:0);
        if(travelLook==Vector2.Zero)return;
        // Fade at steep camera poles and under a shortened wall arm. Turning
        // about world up before local pitch keeps the original level horizon.
        var turn=travelLook*(Mathf.SmoothStep(3,5.6f,distance)*Mathf.SmoothStep(.34f,.88f,orbit.Y.Y));
        camera.Basis=new Basis(Vector3.Up,-turn.X)*orbit*new Basis(Vector3.Right,turn.Y);
    }
}
