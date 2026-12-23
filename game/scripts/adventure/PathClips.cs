using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Each path carries its own full set. The two arcs of every strike meet
    // at the simulation's contact key, even if its recovery is retuned.
    sealed record PathMotion(Key[][] Ground, Key[][] Air, Key[] Counter,
        Key[] Dodge, Key[] Deflect, Key[][] Arts);

    Key[]? PathClip(bool art, bool attacking)
    {
        var path = race == 4 ? ChainMotion : FangMotion;
        if (defense == Defense.Evade) return path.Dodge;
        if (defense == Defense.Deflect) return path.Deflect;
        if (art) return GinjoNamedCast?GinjoMotion:ForniNamedCast?ForniMotion:WolfPairedCast?StarrkPairMotion:path.Arts[Skill - 1];
        if (!attacking) return null;
        if (countering) return path.Counter;
        return (AirStrike ? path.Air : path.Ground)[StrikeStep - 1];
    }

    static Key[] Blow(AttackBeat beat, Key ready, Key coil, Key hit, Key follow, Key rest)
    {
        float at = beat.Contact;
        return [ready, coil with { At = at * .51f }, hit with { At = at },
            follow with { At = Mathf.Lerp(at, beat.Recovery, .32f) }, rest with { At = beat.Recovery }];
    }

    static Key[] Cast(Key start, Key windup, Key release, Key hold, Key rest) =>
        [start, windup with { At = .044f }, release with { At = .095f },
            hold with { At = .181f }, rest with { At = .34f }];

    static Key[] Slip(Key start, Key lean, Key evade, Key brake, Key rest) =>
        [start, lean with { At = .04f }, evade with { At = .082f },
            brake with { At = .172f }, rest with { At = .28f }];

    static readonly PathMotion ChainMotion = CreateChainMotion();
    static readonly PathMotion FangMotion = CreateFangMotion();

    static PathMotion CreateChainMotion()
    {
        static Key Pose(Vector3 spine, Vector3 hips, Vector3 right, Vector3 left, Vector2 bend) =>
            new(0, spine, hips, right, left, bend);
        var ready = Pose(new(-9,-22,4),new(-8,1,21),new(11,18,12),new(29,-9,-11),new(98,78));
        var shell = Pose(new(-22,8,-8),new(-21,1,29),new(37,11,5),new(42,-12,-6),new(101,99));
        var jab = Pose(new(-12,-44,8),new(-10,14,33),new(15,8,9),new(77,41,-11),new(99,4));
        var coil = Pose(new(-27,-55,21),new(-26,-2,33),new(-22,8,43),new(43,-10,-27),new(91,57));
        var hook = Pose(new(-24,26,-14),new(-22,16,35),new(77,3,35),new(12,-15,-27),new(41,98));
        var twist = Pose(new(-19,63,-21),new(-16,14,32),new(83,15,-28),new(-11,-20,-34),new(53,87));
        var drive = Pose(new(-15,39,-8),new(-13,22,39),new(81,-34,8),new(-36,-12,-41),new(5,33));
        var recoil = Pose(new(11,61,-11),new(-9,-2,33),new(97,-55,6),new(-23,-19,-59),new(26,21));
        var spread = Pose(new(5,0,0),new(-4,5,26),new(67,1,91),new(67,-1,-91),new(11,11));
        var high = Pose(new(21,-18,14),new(-4,-1,19),new(127,-5,17),new(55,-12,-63),new(45,37));
        var low = Pose(new(-48,14,8),new(-24,22,38),new(93,-2,5),new(-35,8,-65),new(6,18));
        return new(
            Ground: [
                Blow(AttackBeat.For(4,1),ready,shell,jab,
                    Pose(new(-13,-49,8),new(-11,17,34),new(8,10,19),new(80,44,-11),new(101,10)),ready),
                Blow(AttackBeat.For(4,2),ready,coil,hook,twist,shell),
                Blow(AttackBeat.For(4,3),shell,
                    Pose(new(-37,-48,14),new(-28,-8,39),new(-48,9,41),new(67,-9,-29),new(88,22)),
                    drive,recoil,ready)
            ],
            Air: [
                Blow(AttackBeat.Air(4,1),ready,
                    Pose(new(-24,28,-12),new(-7,3,24),new(39,14,29),new(-17,-15,-44),new(61,67)),
                    Pose(new(-3,-27,7),new(3,12,17),new(-16,17,39),new(75,29,-11),new(53,28)),
                    Pose(new(17,-53,19),new(8,8,17),new(-34,6,48),new(114,37,-9),new(36,29)),ready),
                Blow(AttackBeat.Air(4,2),ready,twist,
                    Pose(new(-11,-5,-2),new(1,16,27),new(85,12,-4),new(39,-23,-31),new(13,59)),
                    Pose(new(-14,-52,21),new(-2,10,23),new(79,-12,78),new(13,2,-74),new(15,32)),high),
                Blow(AttackBeat.Air(4,3),high,
                    Pose(new(34,-29,21),new(6,-6,14),new(143,8,19),new(49,-12,-81),new(48,18)),
                    low,low with { Hips = new(-35,23,43), Right = new(73,9,-13) },ready)
            ],
            Counter: Blow(AttackBeat.Counter(4),shell,coil,
                Pose(new(-4,19,-9),new(-9,18,32),new(72,-14,15),new(-28,-15,-24),new(24,46)),
                high with { Spine = new(12,38,-11) },ready),
            Dodge: Slip(ready,coil,
                Pose(new(-40,18,-12),new(-19,17,34),new(54,11,12),new(-66,-9,-42),new(74,17)),
                shell,ready),
            Deflect: Slip(ready,shell,
                Pose(new(-11,28,-17),new(-12,9,34),new(55,9,-19),new(9,-11,-17),new(71,97)),
                twist,ready),
            Arts: [
                Cast(ready,coil,drive,recoil,ready),       // Chain Snare
                Cast(ready,spread,
                    Pose(new(-16,2,0),new(-14,15,35),new(82,12,7),new(82,-12,-7),new(5,5)),
                    Pose(new(13,-7,3),new(-17,-11,32),new(-29,8,38),new(-31,-9,-33),new(97,95)),ready),
                Cast(ready,spread,shell,shell,ready),      // Iron Promise
                Cast(ready,shell,spread,spread with { Spine = new(17,0,0) },ready)
            ]);
    }

    static PathMotion CreateFangMotion()
    {
        static Key Pose(Vector3 spine, Vector3 hips, Vector3 right, Vector3 left, Vector2 bend, Vector3 grip) =>
            new(0, spine, hips, right, left, bend, grip);
        // Right hand keeps the edge clear of the left palm during Bala and Cero.
        var ready = Pose(new(-4,22,-6),new(-5,0,-17),new(2,-13,39),new(7,-27,-14),new(21,49),new(-19,-62,0));
        var open = Pose(new(-17,-52,26),new(-18,1,-32),new(41,-12,97),new(53,-15,-12),new(24,68),new(13,-146,0));
        var sweep = Pose(new(-15,11,1),new(-12,17,-36),new(85,-6,2),new(-37,-3,-67),new(8,17),new(-5,0,0));
        var across = Pose(new(-22,74,-31),new(-21,15,-36),new(61,18,-37),new(-51,2,-74),new(21,18),new(-7,134,0));
        var chamber = Pose(new(-9,-17,12),new(-16,-5,-26),new(-23,4,31),new(42,-29,-17),new(95,41),new(8,4,0));
        var point = Pose(new(-9,41,-7),new(-13,23,-41),new(75,-37,7),new(-51,5,-61),new(5,11),new(1,0,0));
        var high = Pose(new(16,-29,24),new(-8,-4,-27),new(123,-16,49),new(65,-17,-14),new(41,33),new(108,-87,0));
        var low = Pose(new(-41,49,-18),new(-27,21,-41),new(65,18,-21),new(-42,7,-65),new(12,28),new(-19,76,0));
        var guard = Pose(new(-8,31,-8),new(-9,8,-28),new(42,14,-5),new(36,-23,-15),new(34,71),new(49,77,0));
        var palm = Pose(new(-9,-48,7),new(-11,13,-31),new(-45,-9,49),new(75,42,-12),new(12,7),new(-19,-131,0));
        return new(
            Ground: [
                Blow(AttackBeat.For(5,1),ready,open,sweep,across,guard),
                Blow(AttackBeat.For(5,2),guard,chamber,point,
                    point with { Hips = new(-19,26,-43), Spine = new(-18,48,-11) },chamber),
                Blow(AttackBeat.For(5,3),chamber,high,
                    sweep with { Spine = new(-26,10,1), Grip = new(-13,0,0) },low,ready)
            ],
            Air: [
                Blow(AttackBeat.Air(5,1),ready,low,
                    sweep with { Spine = new(4,5,-4), Grip = new(16,0,0) },high,open),
                Blow(AttackBeat.Air(5,2),open,open with { Grip = new(38,-137,0) },
                    sweep,across,guard),
                Blow(AttackBeat.Air(5,3),guard,
                    high with { Right = new(137,9,11), Grip = new(141,-18,0) },
                    Pose(new(-39,4,2),new(-15,21,-28),new(103,4,7),new(-28,-12,-77),new(6,11),new(-38,0,0)),
                    low,ready)
            ],
            Counter: Blow(AttackBeat.Counter(5),guard,across,
                sweep with { Grip = new(12,0,0) },open,ready),
            Dodge: Slip(ready,chamber,
                Pose(new(-34,24,-14),new(-20,16,-39),new(-57,-11,59),new(-29,-15,-33),new(12,39),new(-9,-152,0)),
                open,ready),
            Deflect: Slip(ready,guard,guard with { Grip = new(29,108,0), Hips = new(-17,5,-29) },
                across,ready),
            Arts: [
                Cast(ready,open,palm,palm with { Spine = new(6,-51,11) },ready),
                Cast(ready,open,sweep,across,ready),
                Cast(ready,chamber,guard,guard with { Spine = new(6,38,-14) },ready),
                Cast(ready,high,palm,palm with { Hips = new(-22,-11,-41), Spine = new(15,-63,12) },ready)
            ]);
    }
}
