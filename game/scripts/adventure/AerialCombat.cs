using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    Foe? pursuitTarget;
    float pursuitUntil;
    Vector3 pursuitOffset;
    bool chasing,groundPrecisionPursuit;
    bool HeightStep => dodge > 0 && pursuitOffset != Vector3.Zero;
    bool Pursuing => HeightStep && chasing;
    bool CanPursue => !duel && pursuitTarget is { Hp: > 0 } enemy &&
        time < pursuitUntil && foes.Contains(enemy) && (focus == null || focus == enemy) &&
        j.Movement.Footwork > 0 &&
        enemy.A.Pos.DistanceTo(body.Position) <= AerialProgress.PursuitRange(j.Movement.Footwork)&&
        (!groundPrecisionPursuit||counterTarget==enemy&&perfectUntil>time&&flow.CounterUntil>time&&
            !enemy.SignatureLocked&&ClearTownPath(body.Position,enemy.A.Pos));

    void OfferPursuit(Foe enemy)
    {
        if (duel || enemy.Heavyweight || enemy.Hp <= 0 || j.Movement.Footwork == 0) return;
        pursuitTarget = enemy;
        groundPrecisionPursuit=false;
        pursuitUntil = time + AerialProgress.PursuitWindow(j.Movement.Footwork);
    }

    void PreparePursuit()
    {
        pursuitOffset = Vector3.Zero;
        chasing = false;
        if (Form == 0 || MovementInput() != System.Numerics.Vector2.UnitY ||
            Input.IsKeyPressed(Key.Ctrl) || Input.IsKeyPressed(Key.Space)) return;
        Vector3 end;
        float range = 0;
        if (CanPursue)
        {
            var enemy = pursuitTarget!;
            pursuitTarget = null;
            groundPrecisionPursuit=false;
            chasing = true;
            end = enemy.A.Pos;
            if (!enemy.Heavyweight)
            {
                end += enemy.Shove * AerialProgress.ShoveTravel;
                end.Y = AerialProgress.InterceptHeight(enemy.A.Pos.Y, enemy.Vertical);
            }
            range = AerialProgress.PursuitRange(j.Movement.Footwork);
        }
        else if (TakeHymnReturn(out end,out range)) chasing = false; // Height step only, no pursuit XP.
        else if (focus is { Hp: >0 } target && Mathf.Abs(target.A.Pos.Y - stepOrigin.Y) > 1)
            end = target.A.Pos;
        else return;

        var along = Flat(end - stepOrigin);
        var direction = along.Length() > .1f ? along.Normalized() : Forward;
        var travel = Footwork.ElevatedApproach(Form, along.Length(), end.Y - stepOrigin.Y, range);
        pursuitOffset = direction * travel.X + Vector3.Up * travel.Y;
        player.Root.Rotation = Vector3.Up * Facing(direction);
    }

    Vector3 PursuitVelocity(float dt, Vector3 normalMotion)
    {
        if (!HeightStep) return normalMotion;
        var (from, to) = footwork.ProgressInterval(dodge, dt);
        return pursuitOffset * ((to - from) / dt);
    }

    sealed partial class Foe
    {
        public bool Tracking;
        public float BurstUntil, NextBurst;
    }

    static bool InHuntRange(Foe f, Vector3 target, float radius)
    {
        var delta = target-f.A.Pos;
        return AerialProgress.InRange(f.Heavyweight, f.Tracking, f.Hp<f.Max, radius,
            Flat(delta).LengthSquared(), delta.Y, Flat(target-f.Home).LengthSquared());
    }

    static void BossMotion(Foe f, Vector3 velocity)
    {
        var a = f.A;
        a.Flying = a.InAir = a.Pos.Y > f.Home.Y+.05f;
        a.FastTravel = a.Flying && velocity.LengthSquared()>16*16;
        a.VerticalSpeed = velocity.Y;
        a.LocalMotion = Flat(velocity).Rotated(Vector3.Up,-a.Root.Rotation.Y);
    }

    // Bosses have no physics body. Sweep both feet and chest along each
    // displacement so approaching from above cannot cut through a rooftop.
    bool ClearFlightPath(Vector3 from, Vector3 to) =>
        ClearTownPath(from,to) && ClearTownPath(from-Vector3.Up*.87f,to-Vector3.Up*.87f);

    // Consume the tick only while closing a large gap. In reach, hand control
    // back to the encounter's own attacks, recoveries and footwork.
    bool PursueInAir(Foe f, Vector3 target, bool aggro, float dt, float spacing,float narrowVerticalBand=0)
    {
        if (!f.Heavyweight || f.Windup>0 || f.CastUntil>0) return false;
        var a = f.A;
        var start = a.Pos;
        f.Tracking = aggro;
        if (!aggro) target = f.Home;
        target.Y = Mathf.Clamp(target.Y,f.Home.Y,TraversalCeiling);
        BossMotion(f,Vector3.Zero);
        // An explicitly narrow-band attack may need to line up with a
        // sustained hover beneath the usual jump-ignore threshold. The
        // existing swept movement and all ordinary callers remain intact.
        bool narrow=narrowVerticalBand>0 && aggro;
        if (!AerialProgress.Pursue(f.Heavyweight,start.Y-f.Home.Y,target.Y-f.Home.Y) &&
            !(narrow&&target.Y-f.Home.Y>narrowVerticalBand))
        {
            if (start.Y!=f.Home.Y) a.Pos=new(start.X,f.Home.Y,start.Z);
            return false;
        }

        var delta = target-start;
        var flat = Flat(delta);
        float gap = flat.Length();
        if (gap>.01f) a.Root.Rotation = Vector3.Up*Facing(flat);
        float verticalTolerance=narrow?Mathf.Max(.05f,narrowVerticalBand-.15f):1.4f;
        bool closing = !aggro || Mathf.Abs(delta.Y)>verticalTolerance || gap>spacing+4;
        var offset = Vector3.Up*delta.Y;
        if (closing && gap>.01f)
            offset += flat.Normalized()*Mathf.Max(0,gap-(aggro?spacing:0));
        float distance = offset.Length();
        if (aggro && distance>6 && time>=f.NextBurst)
        {
            f.BurstUntil=time+.24f;
            f.NextBurst=time+.82f;
            Pulse(start,.8f,GuardianAccent,.18f);
            audio.PlayTraversalAccent(a.MovementAudioForm,.88f,-12);
        }
        bool burst = aggro && time<f.BurstUntil;
        float step = AerialProgress.ChaseDistance(distance,dt,burst);
        var next = start.MoveToward(start+offset,step);
        if (ClearFlightPath(start,next)) a.Pos=next;
        else if (!aggro)
        {
            // Return above the roof before trying to descend at home.
            var homeward = start.MoveToward(start+flat,step);
            if (ClearFlightPath(start,homeward)) a.Pos=homeward;
            else if (start.Y<TraversalCeiling && ClearFlightPath(start,start+Vector3.Up*step))
                a.Pos=start+Vector3.Up*Mathf.Min(step,TraversalCeiling-start.Y);
        }
        BossMotion(f,(a.Pos-start)/dt);
        if (!closing) return false;
        f.Delay-=dt;
        a.Tag.Text = aggro ? (delta.Y < -1.4f ? "DIVING" : "PURSUIT") : (f.Boss ? j.BossName : FoeName(f));
        a.Pose(time,dt,a.LocalMotion.LengthSquared()>.01f);
        return true;
    }
}
