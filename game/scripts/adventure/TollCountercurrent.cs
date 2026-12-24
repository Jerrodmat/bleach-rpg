using Godot;

namespace Adventure;

public partial class Expedition
{
    // A single ground route after the Bell. The bow's scheduled Skyfall,
    // next normal Arrow and next eligible Volley own all three turn slots.
    static readonly bool TollCountercurrentEnabled =
        OS.GetCmdlineUserArgs().Contains("--toll-countercurrent");

    enum BowBeat { None, Fall, AfterFall, Arrow, AfterArrow, Rain, Breach }

    sealed partial class Foe
    {
        public BowBeat Countercurrent;
        public bool CountercurrentSpent;
        public int CountercurrentHp, CountercurrentFirstTurn;
        public float CountercurrentEnd;
        public MeshInstance3D? CountercurrentGuide;
        public string CountercurrentTag = "";

        public void EndCountercurrent(bool reset = false)
        {
            if (GodotObject.IsInstanceValid(CountercurrentGuide))
            {
                CountercurrentGuide!.Hide();
                CountercurrentGuide.QueueFree();
            }
            CountercurrentGuide = null;
            if (Windup > 0 && CountercurrentTag.Length > 0 && A.Tag.Text.EndsWith(CountercurrentTag, StringComparison.Ordinal))
                A.Tag.Text = CountercurrentTag;
            CountercurrentTag = "";
            Countercurrent = BowBeat.None;
            if (reset) CountercurrentSpent = false;
        }
    }

    bool CountercurrentOwner(Foe f, bool descending = false) =>
        TollCountercurrentEnabled && j.Realm == 0 && !Online && !OnlineBusy &&
        !PartyJoined && PartyMembers.Count <= 1 && !Participating && !duel && !inDojo &&
        !j.OpeningActive && !ContractActive && !WarActive && !RaidActive &&
        f.Boss && f == Guardian && f.Hp > 0 && life > 0 && Engaged(f) &&
        f.Hp <= SignatureProgress.Gate(f.Max) && f.SignatureUntil == 0 &&
        !Released && !guard && dodge <= 0 && time >= evadeUntil && ward <= 0 &&
        !(counterTarget == f && perfectUntil > time) &&
        !InFlight && !Flying && !AirWalking && !WallRunning && body.IsOnFloor() &&
        body.Position.Y < .8f && (descending || !f.A.InAir && !f.A.Flying && f.A.Pos.Y < .8f) &&
        f.CastUntil <= 0 && !f.Repositioning && f.Echo == null && f.Notes == 0 &&
        f.Mind.Toll != TollOutcome.Hit && f.MeleeClashRestUntil <= time && f.ParriedUntil <= time &&
        ClearTownPath(descending ? f.Takeoff : f.A.Pos, body.Position);

    // The boss physically leaves the floor during a normal Skyfall.
    // Only that committed leap may use the takeoff visibility test.
    void CheckCountercurrent(Foe f)
    {
        var beat = f.Countercurrent;
        if (beat == BowBeat.None) return;
        bool live = beat is BowBeat.Fall or BowBeat.Arrow or BowBeat.Rain;
        if (f.Hp != f.CountercurrentHp || live != (f.Windup > 0) ||
            (!live && (time > f.CountercurrentEnd || f.Delay <= 0)) ||
            !CountercurrentOwner(f, beat == BowBeat.Fall))
            f.EndCountercurrent();
    }

    // The player's native capsule has a .34 m radius. Sample its sides
    // at the same heights as the game's strict motion sweep. The player
    // still moves exclusively via their own collision controller.
    bool CountercurrentPath(Vector3 start, Vector3 bow, Vector3 tip)
    {
        if (Mathf.Abs(tip.X) >= WorldArt.Limit - .35f ||
            Mathf.Abs(tip.Z) >= WorldArt.Limit - .35f || !ClearTownPath(bow, tip))
            return false;
        var edge = Flat(tip-start).Normalized().Cross(Vector3.Up) * .35f;
        return ClearPhysicalMovementSegment(start, tip) &&
            ClearPhysicalMovementSegment(start + edge, tip + edge) &&
            ClearPhysicalMovementSegment(start - edge, tip - edge);
    }

    bool CountercurrentRainRoute(Foe f)
    {
        var aim = Flat(body.Position) + Vector3.Up * f.A.Pos.Y;
        var inward = Flat(f.A.Pos - aim).Normalized();
        return CountercurrentPath(aim, f.A.Pos,
            aim + inward * (GuardianAttack.For(GuardianMove.Rain).Width + .78f));
    }

    bool OfferCountercurrentRain(Foe f, float gap, bool dive) =>
        f.Countercurrent == BowBeat.AfterArrow && !dive && gap is >= 4.5f and <= 10f &&
        f.Mind.Turns == f.CountercurrentFirstTurn + 1 && f.Mind.Last == GuardianMove.Arrow &&
        f.Hp == f.CountercurrentHp && time <= f.CountercurrentEnd && CountercurrentOwner(f) &&
        CountercurrentRainRoute(f);

    void CountercurrentCommitted(Foe f, GuardianAttack attack, float gap, bool offered)
    {
        if (!TollCountercurrentEnabled || j.Realm != 0) return;
        if (f.Countercurrent == BowBeat.None)
        {
            if (f.CountercurrentSpent || attack.Move != GuardianMove.Skyfall ||
                f.Mind.Turns % 3 != 0 || gap is < 4f or > 12f || !CountercurrentOwner(f)) return;
            f.Countercurrent = BowBeat.Fall;
            f.CountercurrentSpent = true;
            f.CountercurrentHp = f.Hp;
            f.CountercurrentFirstTurn = f.Mind.Turns;
        }
        else if (f.Countercurrent == BowBeat.AfterFall &&
                 f.Mind.Turns == f.CountercurrentFirstTurn + 1 && gap is >= 5f and <= 12f &&
                 attack.Move == GuardianMove.Arrow && !f.Mind.TollCloseAnswer && CountercurrentOwner(f))
            f.Countercurrent = BowBeat.Arrow;
        else if (offered && attack.Move == GuardianMove.Rain)
            f.Countercurrent = BowBeat.Rain;
        else
        {
            f.EndCountercurrent();
            return;
        }
        PaintCountercurrent(f);
    }

    // The authoritative hit has already resolved. A free miss alone
    // never buys the next beat. Project travel against the original lock.
    void CountercurrentImpact(Foe f, bool inMark, bool visible, bool avoided)
    {
        if (f.Countercurrent == BowBeat.None) return;
        f.CountercurrentGuide = null; // the warning already owns its disposal
        f.CountercurrentTag = "";
        if (inMark || !visible || !avoided || f.Hp != f.CountercurrentHp || !CountercurrentOwner(f) ||
            !ClearTownPath(f.Takeoff, body.Position))
        {
            f.EndCountercurrent();
            return;
        }
        var attack = f.AttackPlan;
        var travel = Flat(body.Position - f.Aim);
        var toward = -travel.Dot(f.StrikeAxis);
        var remaining = Flat(body.Position - f.Takeoff).Length();
        var original = Flat(f.Aim - f.Takeoff).Length();
        f.Countercurrent = f.Countercurrent switch
        {
            BowBeat.Fall when attack.Move == GuardianMove.Skyfall && -toward > attack.Width =>
                BowBeat.AfterFall,
            BowBeat.Arrow when attack.Move == GuardianMove.Arrow &&
                Mathf.Abs(travel.Dot(f.StrikeAxis.Cross(Vector3.Up))) > attack.Width &&
                Mathf.Abs((body.Position - f.Mark).Dot(f.StrikeAxis)) <= attack.Depth &&
                toward >= 1.25f && remaining <= original - .75f => BowBeat.AfterArrow,
            BowBeat.Rain when attack.Move == GuardianMove.Rain &&
                toward > attack.Width && remaining <= original - 2f => BowBeat.Breach,
            _ => BowBeat.None
        };
        // An upper bound to prevent banking through a reaction or stall.
        // Delay still drives every decision. Only suppress the usual
        // backpedal during the existing .6 s tail of a clean Rain escape.
        f.CountercurrentEnd = time + attack.Recovery + .6f + .035f;
    }

    // Mint double chevrons point to example walking exits. The original
    // danger plane, countdown, guard cue and shader are never modified.
    void PaintCountercurrent(Foe f)
    {
        var warning = f.Warning!;
        var axis = f.StrikeAxis;
        var side = axis.Cross(Vector3.Up);
        var move = f.AttackPlan.Move;
        var width = f.AttackPlan.Width;
        var mesh = new ImmediateMesh();
        var mat = Glow(new Color("92f6d6"));
        mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        bool drawn = false;
        void Path(Vector3 delta)
        {
            var tip = f.Aim + delta;
            if (GuardianThreat(f, tip) || !CountercurrentPath(f.Aim, f.Takeoff, tip)) return;
            if (!drawn) mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles, mat);
            var nose = delta.Normalized();
            var wing = nose.Cross(Vector3.Up);
            Vector3 At(float back, float across) =>
                warning.ToLocal(tip + Vector3.Up * .115f - nose * back + wing * across);
            for (int i = 0; i < 2; i++)
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float n = i * .26f;
                mesh.SurfaceAddVertex(At(n, 0));
                mesh.SurfaceAddVertex(At(n + .26f, .21f * sign));
                mesh.SurfaceAddVertex(At(n + .14f, 0));
            }
            drawn = true;
        }
        if (move == GuardianMove.Arrow)
        {
            Path(-axis * 2f + side * (width + .8f));
            Path(-axis * 2f - side * (width + .8f));
        }
        else Path(axis * (width + .78f) * (move == GuardianMove.Skyfall ? 1 : -1));
        if (!drawn)
        {
            mesh.Dispose();
            mat.Dispose();
            f.EndCountercurrent(reset: f.Countercurrent == BowBeat.Fall);
            return;
        }
        mesh.SurfaceEnd();
        f.CountercurrentGuide = new MeshInstance3D
        {
            Name = "TollCountercurrent", Mesh = mesh,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        warning.AddChild(f.CountercurrentGuide);
        f.CountercurrentTag = f.A.Tag.Text;
        string cue = move switch
        {
            GuardianMove.Skyfall => "1/3 · BACK",
            GuardianMove.Arrow => "2/3 · CUT IN",
            _ => "3/3 · PUSH IN"
        };
        f.A.Tag.Text = $"{cue} · {f.CountercurrentTag}";
    }
}
