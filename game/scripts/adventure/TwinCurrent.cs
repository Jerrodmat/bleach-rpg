using Godot;

namespace Adventure;

public partial class Expedition
{
    internal static readonly bool TwinCurrentEnabled =
        System.Array.IndexOf(OS.GetCmdlineUserArgs(),"--world-twin-current") >= 0;

    // Session only. StopCourse owns the primary ring and, through it, the
    // optional second ring. No second map objective, timer, save or wallet.
    sealed class TwinRun
    {
        internal int High, Low;
        internal Vector3 Last;
        internal float Clock;
        internal MeshInstance3D? Upper;
        internal bool Both => High < 2 && Low < 2;
        internal bool Balanced => High == 2 && Low == 2;
    }
    TwinRun? twin;
    const float TwinRise = 20;
    bool TwinFork => checkpoint is 1 or 2 or 4 or 5;
    bool TwinAllowed => TwinCurrentEnabled && j.Realm == 0 && j.Awakened &&
        !j.OpeningActive && !j.IsDraftRehearsal && !j.LocalRift &&
        !duel && !inDojo && dojo == null && life > 0 && !Online && !OnlineBusy &&
        !PartyJoined && PartyMembers.Count <= 1 && !Participating && clash == null &&
        !WarActive && !RaidActive && !ContractActive && trackedPost == null &&
        practice == null && invader == null && !MovementCombat;

    void StartTwinCurrent()
    {
        if (!TwinAllowed || !body.Position.IsFinite() || !float.IsFinite(time)) return;
        StartCourse();
        if (courseGate == null) return;
        twin = new TwinRun { Last = body.Position, Clock = time };
        Notify("Twin current · Take two high rings and two low, in any order");
    }

    void PositionTwinFork(TwinRun run, MeshInstance3D gate)
    {
        if (run.Upper != null) run.Upper.Hide();
        if (!TwinFork) return;
        if (run.Low == 2)
        {
            // Keep the gold objective on the only remaining legal level.
            gate.Position += Vector3.Up * TwinRise;
            return;
        }
        if (!run.Both) return;
        if (run.Upper == null)
        {
            run.Upper = new MeshInstance3D {
                Name = "TwinHighRing", Mesh = gate.Mesh, MaterialOverride = Glow(new Color("72f4ff")),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
            gate.AddChild(run.Upper);
        }
        run.Upper.Position = gate.Basis.Inverse() * (Vector3.Up * TwinRise);
        run.Upper.Show();
        run.Upper.ResetPhysicsInterpolation();
    }

    bool TickTwin(TwinRun run, Vector3 before, float dt)
    {
        // Only adjacent post-slide samples can advance a gate. Travel steps
        // have a larger instantaneous range than ordinary boosted flight.
        var after = body.Position;
        float limit = dodge > 0 ? j.Mobility.StepRange + 2 : 3 + 130*dt;
        if (!TwinAllowed || !before.IsFinite() || !after.IsFinite() ||
            !float.IsFinite(dt) || dt <= 0 || dt > .25f ||
            !float.IsFinite(time) || time < run.Clock || (after != before && time == run.Clock) ||
            before.DistanceSquaredTo(run.Last) > .01f || before.DistanceTo(after) > limit)
        {
            StopCourse();
            Notify("Twin current interrupted · N to restart solo outside combat");
            return false;
        }
        run.Last = after;
        run.Clock = time;
        return true;
    }

    string TwinDirections(TwinRun run, string tip)
    {
        if (checkpoint == 0) return "Take 2 high and 2 low · F to fly";
        if (!TwinFork) return tip;
        string choice = run.Both ? "Low 2 m or high 22 m · F + Space" :
            run.Low == 2 ? "High only · F + Space to 22 m" : "Low only · Ctrl to 2 m";
        bool railAhead = checkpoint == 2 && body.Position.X < 51 || checkpoint == 5 && body.Position.X > 45;
        return railAhead ? choice + "\nRail · Go under or fly above 16 m" : choice;
    }
}
