using Godot;

namespace Adventure;

public partial class Expedition
{
    // An earned alternative to the automatic Art 1 intercept against
    // ordinary, fixed Hadō only. X remains the original elective challenge.
    static readonly bool QuincyCrossfireEnabled =
        OS.GetCmdlineUserArgs().Contains("--quincy-crossfire");

    enum CrossfireBeat { None, Orbit, Clear, Firing, Landed }

    sealed partial class Foe
    {
        public CrossfireBeat Crossfire;
        public float CrossfireDeadline, CrossfireStart, CrossfireSide;
        public int CrossfireSign;
        public void ForgetCrossfire()
        {
            Crossfire = CrossfireBeat.None;
            CrossfireDeadline = CrossfireStart = CrossfireSide = 0;
            CrossfireSign = 0;
        }
    }

    bool QuincyCrossfireOwner(Foe f) =>
        QuincyCrossfireEnabled && j.Route == 2 && Form == 2 && j.Awakened &&
        !Released && CombatStepBufferContext && !ContractActive && !RaidActive && !WarActive &&
        !guard && !InFlight && !Flying && !AirWalking && !WallRunning && !HeightStep &&
        f == focus && f.Hp > 0 && f.Stun <= 0 && f.Vertical == 0 &&
        !f.A.InAir && !f.A.Flying && FieldCastActor(f) && HadoSentry(f) &&
        f.CastUntil > time && f.HadoWarning != null && !Friendly(f) && Engaged(f) &&
        f.A.Pos.DistanceTo(body.Position) is >= 5f and <= 18f &&
        ClearTownPath(f.HadoOrigin,body.Position) && ClearTownPath(body.Position,f.A.Pos);

    bool OfferQuincyOrbit(Foe f) =>
        QuincyCrossfireEnabled && f.Crossfire == CrossfireBeat.None &&
        !TravelStep && dash <= 0 && dodge <= 0 && recovery <= 0 &&
        f.CastUntil-time > Footwork.Duration + .30f && energy >= StepCost + 10 &&
        QuincyCrossfireOwner(f) && OrdinaryCommittedCastThreat(f) && FieldCastCoreReady(f,1);

    // Called only after SpendStep succeeded. Explicit A/D required, even
    // though a neutral locked step uses a default rightward arc as well.
    void BeginQuincyCrossfire()
    {
        if (!QuincyCrossfireEnabled || focus is not {} f || f.HadoWarning == null) return;
        if (f.Crossfire is CrossfireBeat.Firing or CrossfireBeat.Landed) return;
        f.ForgetCrossfire();
        if (!QuincyCrossfireOwner(f) || !footwork.Orbiting || MovementInput().X == 0 ||
            verticalStep != 0 || TravelStep || dodge <= 0 || !InHado(f,stepOrigin) ||
            !OrdinaryCommittedCastThreat(f) || f.CastUntil-time <= Footwork.Duration + .30f) return;
        var side = f.HadoAxis.Cross(Vector3.Up);
        float projection = WorldMotion(footwork.Heading,stepYaw).Dot(side);
        if (Mathf.Abs(projection) < .7f) return;
        f.Crossfire = CrossfireBeat.Orbit;
        f.CrossfireStart = time;
        f.CrossfireDeadline = f.CastUntil;
        f.CrossfireSide = (stepOrigin-f.HadoOrigin).Dot(side);
        f.CrossfireSign = projection > 0 ? 1 : -1;
    }

    bool CrossfireExit(Foe f)
    {
        var delta = body.Position - f.HadoOrigin;
        float across = delta.Dot(f.HadoAxis.Cross(Vector3.Up));
        float along = delta.Dot(f.HadoAxis);
        return !InHado(f,body.Position) && Mathf.Abs(delta.Y) <= EnemyProgress.HadoHeight &&
            along >= 0 && along <= f.HadoReach &&
            across * f.CrossfireSign > EnemyProgress.HadoHalfWidth &&
            (across - f.CrossfireSide) * f.CrossfireSign >= 3f;
    }

    // Observe the actual post-collision result in TickCast. No predicted
    // destination, stored alternate target or charge across casts.
    void ObserveQuincyCrossfire(Foe f)
    {
        if (f.Crossfire == CrossfireBeat.None) return;
        if (f.Crossfire == CrossfireBeat.Landed)
        {
            if (f.CastUntil > time && QuincyCrossfireOwner(f))
                f.A.Tag.Text += " · SHOT LANDED";
            return;
        }
        if (!QuincyCrossfireOwner(f) || f.CastUntil != f.CrossfireDeadline ||
            f.CastUntil-time <= .30f || recovery > 0 || pending != null)
        {
            f.ForgetCrossfire();
            return;
        }
        if (f.Crossfire == CrossfireBeat.Orbit)
        {
            if (dodge > 0) return;
            if (time-f.CrossfireStart > Footwork.Duration+.08f)
            {
                f.ForgetCrossfire();
                return;
            }
        }
        if (!CrossfireExit(f)) { f.ForgetCrossfire(); return; }
        f.Crossfire = CrossfireBeat.Clear;
    }

    // Reserve at least .30 s of native cast time. A regular surviving
    // light hit may take the existing .095 s reaction. Its .41 s brace
    // and normal damage are untouched. The lane still resolves on time.
    // FollowUp can dispatch a buffered core command after MoveAndSlide
    // and before TickCast on the first legal frame. Both paths must see
    // real completed travel, never an assumed destination or an early spend.
    bool QuincyCrossfireReady(Foe f) =>
        (f.Crossfire == CrossfireBeat.Clear ||
         f.Crossfire == CrossfireBeat.Orbit && time-f.CrossfireStart >= Footwork.Duration-.001f &&
            time-f.CrossfireStart <= Footwork.Duration+.08f) &&
        f.CastUntil == f.CrossfireDeadline &&
        f.CastUntil-time > .30f && dodge <= 0 && pending == null &&
        QuincyCrossfireOwner(f) && CrossfireExit(f);

    bool TakeQuincyCrossfire(Foe f,int slot)
    {
        if (slot != 1 || !QuincyCrossfireReady(f)) return false;
        f.Crossfire = CrossfireBeat.Firing;
        return true;
    }

    // The original positive, post-defense, local primary is the only
    // confirmation. Preserve SIDESTEP/SAFE on the still-hostile lane.
    static void ConfirmQuincyCrossfire(Foe f)
    {
        if (f.Crossfire == CrossfireBeat.Firing)
            f.Crossfire = CrossfireBeat.Landed;
    }
}
