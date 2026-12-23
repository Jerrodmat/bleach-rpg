using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // Normalized time. The first half leads to contact, the second half follows
    // through and recovers. Share each transition pose across the two clips.
    // Spine and shoulder Euler angles, hip displacement in cm, elbow bends,
    // then absolute blade elevation and bearing in the fighter's frame.
    static readonly Key TwoHandReady = new(0, new(-4,-8,1), new(-5,0,-14), new(29,20,3), new(22,-19,-5), new(49,56), new(22,-5,0));
    static readonly Key TwoHandLow = new(0, new(-12,27,-7), new(-13,6,-22), new(31,31,-9), new(25,-7,-13), new(31,38), new(-23,52,0));
    static readonly Key TwoHandHigh = new(0, new(4,-26,6), new(-6,1,-17), new(76,7,19), new(68,-31,7), new(45,55), new(55,-46,0));

    static readonly Key SingleReady = new(0, new(-6,-18,4), new(-4,0,-16), new(9,-13,24), new(-8,-5,-13), new(38,27), new(8,-58,0));
    static readonly Key SingleAcross = new(0, new(-5,30,-5), new(-7,4,-19), new(45,27,-17), new(-16,3,-23), new(45,21), new(22,76,0));
    static readonly Key SingleOutside = new(0, new(-12,-27,7), new(-12,0,-21), new(4,-17,37), new(26,-20,-16), new(43,56), new(-29,-68,0));

    static readonly Key PointReady = new(0, new(-4,24,-2), new(-8,0,-23), new(20,-6,9), new(14,-31,-23), new(69,48), new(6,9,0));
    static readonly Key PointAtHip = new(0, new(-11,8,6), new(-14,-2,-27), new(-5,0,14), new(35,-21,-16), new(85,54), new(16,6,0));
    static readonly Key PointAtTemple = new(0, new(-3,18,-7), new(-8,-1,-21), new(54,-1,22), new(47,-18,-21), new(85,44), new(-9,13,0));

    static readonly Key RaisedReady = new(0, new(4,-6,0), new(-4,0,16), new(115,15,3), new(106,-19,-4), new(47,53), new(113,-6,0));
    static readonly Key RaisedForward = new(0, new(-7,13,-2), new(-8,3,23), new(58,21,-4), new(49,-14,-9), new(27,35), new(16,18,0));
    static readonly Key RaisedOpposite = new(0, new(2,26,-7), new(-8,-1,20), new(88,33,-7), new(80,-6,-17), new(53,50), new(75,54,0));

    static readonly Key LowReady = new(0, new(-14,-13,5), new(-16,0,24), new(11,10,16), new(9,-26,-4), new(28,39), new(-31,-22,0));
    static readonly Key LowCross = new(0, new(-6,29,-9), new(-11,1,20), new(59,34,-15), new(53,-4,-18), new(36,42), new(41,58,0));
    static readonly Key LowWide = new(0, new(-21,-28,11), new(-22,-2,31), new(13,0,26), new(14,-39,9), new(35,38), new(-30,-57,0));

    static readonly Key[][] SwordClips =
    [
        // Two hands. Pull the cut from the right shoulder down across the belt.
        [
            TwoHandReady,
            new(.18f,new(1,-27,10),new(-13,-6,-22),new(52,3,24),new(47,-34,7),new(62,62),new(54,-63,0)),
            new(.32f,new(6,-41,16),new(-15,-4,-29),new(94,-5,35),new(81,-44,12),new(47,54),new(81,-85,0)),
            new(.415f,new(-6,-28,13),new(-13,11,-33),new(100,8,20),new(86,-27,2),new(16,30),new(55,-50,0)),
            new(.5f, new(-16,4,-2), new(-13,16,-33), new(80,16,0), new(72,-17,-2), new(9,18), new(-3,0,0)),
            new(.64f,new(-24,42,-16),new(-23,22,-37),new(63,32,-17),new(48,-3,-24),new(10,17),new(-24,67,0)),
            new(.72f,new(-24,45,-15),new(-22,19,-35),new(52,37,-21),new(39,-1,-27),new(13,24),new(-27,83,0)),
            new(.8f, new(-18,44,-10), new(-16,12,-29), new(32,36,-16), new(28,-2,-21), new(28,33), new(-29,73,0)),
            TwoHandLow with { At = 1 }
        ],
        // Turn the wrists at the left hip. Drive the reverse edge upward.
        [
            TwoHandLow,
            new(.22f,new(-27,43,-17),new(-25,-3,-31),new(13,37,-19),new(15,-5,-29),new(37,41),new(-27,81,0)),
            new(.36f,new(-25,32,-13),new(-19,7,-32),new(38,27,-13),new(34,-10,-17),new(13,26),new(-26,71,0)),
            new(.5f, new(-7,-3,5), new(-8,15,-29), new(70,18,3), new(63,-19,-3), new(11,18), new(6,0,0)),
            new(.61f,new(6,-27,16),new(-6,17,-24),new(89,12,15),new(78,-23,5),new(13,22),new(37,-48,0)),
            new(.69f,new(11,-38,18),new(-4,13,-21),new(107,3,26),new(94,-34,14),new(22,29),new(57,-70,0)),
            new(.84f,new(11,-42,15),new(-5,5,-18),new(96,-5,29),new(84,-39,11),new(42,50),new(73,-72,0)),
            TwoHandHigh with { At = 1 }
        ],
        // Shoulder-height Iron fall. Load on the back hip and keep the
        // blade coiled for a beat; drive through the contact, then show
        // a broad weighted follow-through before returning to guard.
        [
            TwoHandHigh,
            new(.18f,new(3,-46,17),new(-14,-8,-29),new(58,-3,43),new(54,-51,15),new(64,63),new(37,-109,0)),
            new(.37f,new(-16,-54,20),new(-22,0,-35),new(56,-7,42),new(49,-45,17),new(34,43),new(16,-120,0)),
            new(.43f,new(-20,-29,12),new(-22,14,-39),new(71,11,18),new(59,-28,7),new(17,23),new(7,-79,0)),
            new(.5f, new(-13,7,-3), new(-15,20,-39), new(77,17,-2), new(69,-17,-4), new(7,16), new(1,0,0)),
            new(.61f,new(-24,58,-15),new(-25,24,-43),new(71,35,-24),new(62,1,-29),new(13,23),new(-4,94,0)),
            new(.72f,new(-24,64,-18),new(-25,23,-43),new(60,39,-26),new(57,4,-31),new(20,30),new(-9,119,0)),
            new(.79f,new(-21,60,-15),new(-23,18,-39),new(47,42,-28),new(38,7,-31),new(38,40),new(-12,122,0)),
            new(.89f, new(-7,17,-2), new(-9,4,-24), new(31,27,-8), new(26,-11,-12), new(47,51), new(1,40,0)),
            TwoHandReady with { At = 1 }
        ],

        // One hand. The elbow leads a short snapping cut across the wrist line.
        [
            SingleReady,
            new(.24f,new(-1,-31,12),new(-10,-5,-24),new(28,-31,64),new(22,-14,-29),new(63,44),new(-19,-125,0)),
            new(.38f,new(-7,-19,7),new(-10,4,-25),new(50,-22,32),new(9,-12,-42),new(31,38),new(-14,-82,0)),
            new(.5f, new(-9,14,-2), new(-7,11,-24), new(69,6,-3), new(-21,1,-31), new(6,17), new(1,1,0)),
            new(.65f,new(-12,43,-11),new(-13,12,-29),new(69,29,-27),new(-42,5,-53),new(14,12),new(17,97,0)),
            new(.81f,new(-2,47,-8),new(-7,5,-23),new(48,38,-32),new(-35,4,-41),new(45,20),new(37,111,0)),
            SingleAcross with { At = 1 }
        ],
        // Roll over the forearm and slice out past the right knee.
        [
            SingleAcross,
            new(.19f, new(3,39,-8), new(-6,-3,-17), new(66,37,-29), new(-20,-2,-26), new(53,22), new(47,95,0)),
            new(.33f,new(4,44,-19),new(-12,1,-24),new(91,24,-32),new(3,-14,-41),new(40,35),new(59,101,0)),
            new(.5f, new(-15,8,5), new(-10,13,-28), new(77,9,-5), new(19,-27,-22), new(9,45), new(-5,0,0)),
            new(.66f,new(-23,-37,21),new(-19,12,-33),new(43,-26,52),new(46,-18,-17),new(10,48),new(-27,-94,0)),
            new(.82f,new(-17,-41,14),new(-16,3,-26),new(3,-25,65),new(46,-34,-11),new(31,54),new(-30,-112,0)),
            SingleOutside with { At = 1 }
        ],
        // Scoop underneath. Open the free arm to counterbalance the long rising finish.
        [
            SingleOutside,
            new(.22f,new(-31,-47,19),new(-26,-3,-34),new(-16,-33,55),new(54,-24,-9),new(27,48),new(-31,-113,0)),
            new(.36f,new(-26,-28,15),new(-24,7,-37),new(18,-19,44),new(33,-27,-27),new(17,24),new(-32,-78,0)),
            new(.5f, new(-7,18,-3), new(-8,20,-35), new(70,-1,2), new(-26,4,-57), new(5,14), new(11,0,0)),
            new(.65f,new(10,44,-18),new(-4,17,-31),new(121,21,-25),new(-46,9,-73),new(13,11),new(60,65,0)),
            new(.76f,new(13,36,-16),new(-6,11,-25),new(129,26,-19),new(-39,8,-64),new(27,17),new(91,74,0)),
            new(.825f,new(10,21,-14),new(-5,5,-23),new(111,17,7),new(-26,3,-50),new(58,25),new(101,39,0)),
            new(.9f, new(-2,-4,1), new(-5,2,-19), new(50,-6,20), new(-13,0,-25), new(53,26), new(48,-24,0)),
            SingleReady with { At = 1 }
        ],

        // Thrust. A short probe from center guard. Keep the point on line while
        // the sword shoulder goes forward and the other hand draws back.
        [
            PointReady,
            new(.22f,new(-5,2,8),new(-16,-9,-27),new(-8,-1,25),new(48,-26,-8),new(101,37),new(13,9,0)),
            new(.36f,new(-12,17,5),new(-15,3,-31),new(19,2,16),new(16,-22,-25),new(65,41),new(5,5,0)),
            new(.5f, new(-13,33,-4), new(-13,19,-36), new(79,-15,1), new(-33,-4,-42), new(4,17), new(1,-2,0)),
            new(.60f,new(-18,43,-7),new(-18,24,-39),new(84,-20,-1),new(-47,9,-59),new(5,8),new(0,-3,0)),
            new(.685f,new(-17,42,-7),new(-18,21,-38),new(75,-14,2),new(-42,9,-54),new(14,12),new(-1,-3,0)),
            new(.77f, new(-9,23,-2), new(-10,6,-29), new(36,-8,5), new(-12,-12,-31), new(47,32), new(2,1,0)),
            PointAtHip with { At = 1 }
        ],
        // Duck below an incoming cut and drive diagonally up from the belt.
        [
            PointAtHip,
            new(.19f, new(-17,-2,12), new(-21,-6,-32), new(-13,3,17), new(46,-24,-9), new(88,61), new(12,19,0)),
            new(.31f,new(-26,-9,21),new(-29,-4,-37),new(-11,1,21),new(61,-25,-15),new(83,40),new(11,21,0)),
            new(.41f,new(-25,9,19),new(-27,8,-39),new(37,-5,10),new(24,-22,-33),new(34,42),new(9,11,0)),
            new(.5f, new(-16,27,10), new(-21,19,-39), new(70,-10,3), new(-9,-18,-42), new(7,28), new(14,1,0)),
            new(.62f,new(-4,43,-3),new(-12,24,-40),new(89,-19,-3),new(-46,7,-59),new(4,11),new(28,-6,0)),
            new(.79f,new(8,33,-9),new(-7,12,-28),new(86,-11,7),new(-7,-4,-48),new(44,31),new(23,4,0)),
            PointAtTemple with { At = 1 }
        ],
        // Feint high, hold the elbow back, then commit all the way through
        // the center. Withdraw the blade before the body leaves the lunge.
        [
            PointAtTemple,
            new(.13f,new(-10,35,-13),new(-12,9,-29),new(78,-13,3),new(1,-17,-41),new(32,20),new(9,3,0)),
            new(.28f,new(7,-7,-17),new(-17,-13,-34),new(26,18,49),new(67,-19,-5),new(105,43),new(-9,18,0)),
            new(.39f,new(-7,8,-13),new(-19,1,-38),new(36,4,28),new(46,-14,-21),new(90,31),new(-6,9,0)),
            new(.5f, new(-24,39,-4), new(-23,28,-45), new(91,-22,0), new(-47,8,-46), new(4,12), new(-2,-1,0)),
            new(.61f,new(-28,47,-6),new(-27,31,-46),new(96,-28,-3),new(-58,14,-57),new(4,8),new(-3,-2,0)),
            new(.73f,new(-24,43,-8),new(-27,25,-44),new(89,-20,1),new(-49,9,-51),new(13,14),new(-2,-2,0)),
            new(.87f, new(-13,14,-3), new(-16,4,-33), new(9,4,16), new(10,-31,-21), new(83,55), new(5,12,0)),
            PointReady with { At = 1 }
        ],

        // High guard. Crisp vertical cut to head level. Catch the point in front.
        [
            RaisedReady,
            new(.23f,new(13,-14,8),new(-13,-8,29),new(131,16,8),new(115,-21,-1),new(56,61),new(149,-11,0)),
            new(.36f,new(8,-6,4),new(-7,8,29),new(127,16,4),new(118,-17,-4),new(27,34),new(111,-5,0)),
            new(.5f, new(-11,3,-1), new(-9,16,31), new(89,17,0), new(81,-18,-2), new(9,19), new(8,0,0)),
            new(.63f,new(-21,11,-7),new(-18,19,36),new(76,18,-1),new(67,-16,-3),new(11,17),new(-19,9,0)),
            new(.725f,new(-20,12,-8),new(-17,17,33),new(68,20,-4),new(60,-14,-7),new(16,26),new(-17,11,0)),
            new(.79f, new(-13,10,-4), new(-12,10,29), new(59,21,-4), new(54,-16,-8), new(22,31), new(-5,9,0)),
            RaisedForward with { At = 1 }
        ],
        // Raise the elbows outside the head. Roll a descending diagonal into
        // the high opposite guard without letting the shoulders square early.
        [
            RaisedForward,
            new(.17f, new(1,-16,5), new(-10,-1,24), new(83,7,14), new(76,-32,7), new(47,49), new(48,-28,0)),
            new(.31f,new(12,-37,18),new(-11,-7,29),new(119,-3,23),new(107,-34,9),new(46,51),new(115,-68,0)),
            new(.39f,new(9,-29,14),new(-7,4,34),new(121,1,17),new(106,-30,7),new(28,37),new(93,-54,0)),
            new(.5f, new(-14,7,-4), new(-13,17,35), new(84,15,2), new(75,-17,-2), new(9,20), new(3,1,0)),
            new(.65f,new(-21,42,-18),new(-22,21,39),new(66,36,-19),new(58,-3,-27),new(17,22),new(-15,79,0)),
            new(.75f,new(-16,47,-19),new(-19,15,36),new(47,38,-27),new(43,1,-34),new(42,47),new(-4,104,0)),
            new(.81f, new(-4,43,-11), new(-12,8,27), new(54,38,-20), new(50,0,-31), new(62,55), new(26,97,0)),
            RaisedOpposite with { At = 1 }
        ],
        // Long overhead finisher. Suspend the cut at the crown. Release the
        // wrists late and compress the knees through the stop, then rise.
        [
            RaisedOpposite,
            new(.16f, new(11,6,-3), new(-13,-9,27), new(124,22,1), new(116,-13,-5), new(56,59), new(131,16,0)),
            new(.29f,new(18,-11,7),new(-11,-9,33),new(136,12,9),new(123,-21,-3),new(52,60),new(158,-11,0)),
            new(.37f,new(15,-9,8),new(-6,1,36),new(143,14,8),new(135,-19,-1),new(36,42),new(153,-9,0)),
            new(.44f,new(-2,-4,5),new(-10,16,41),new(129,14,6),new(121,-17,-1),new(18,27),new(96,-5,0)),
            new(.5f, new(-24,2,-2), new(-19,23,43), new(91,17,0), new(83,-18,-2), new(7,16), new(-5,0,0)),
            new(.59f,new(-36,12,-9),new(-29,26,44),new(76,16,-2),new(68,-19,-3),new(12,21),new(-23,8,0)),
            new(.71f,new(-33,13,-8),new(-28,22,43),new(71,18,-3),new(63,-15,-6),new(16,26),new(-21,9,0)),
            new(.8f,new(-26,13,-7),new(-24,16,40),new(56,19,-1),new(48,-16,-5),new(33,41),new(-12,7,0)),
            new(.85f, new(-13,3,-2), new(-18,6,30), new(48,19,0), new(41,-18,-4), new(49,57), new(15,2,0)),
            RaisedReady with { At = 1 }
        ],

        // Low guard. Give ground under the opposing blade and lift it aside
        // with the strong part of the sword before cutting up the center.
        [
            LowReady,
            new(.14f, new(-9,6,-4), new(-17,-7,28), new(43,21,2), new(34,-18,-6), new(40,49), new(39,-11,0)),
            new(.28f,new(-18,-31,18),new(-25,-13,34),new(23,4,31),new(14,-36,8),new(35,41),new(12,-81,0)),
            new(.39f,new(-25,-28,16),new(-23,1,35),new(33,4,19),new(24,-29,11),new(18,25),new(-21,-61,0)),
            new(.5f, new(-12,1,1), new(-13,12,31), new(65,17,2), new(58,-16,-2), new(12,21), new(5,0,0)),
            new(.69f,new(8,42,-17),new(-5,12,25),new(99,37,-19),new(89,-3,-25),new(17,25),new(57,72,0)),
            new(.83f, new(1,38,-12), new(-8,6,22), new(76,38,-18), new(68,-2,-21), new(31,39), new(56,75,0)),
            LowCross with { At = 1 }
        ],
        // Catch on the left, fold behind the guard, then shear across the flank.
        [
            LowCross,
            new(.17f, new(2,22,-14), new(-17,-10,29), new(71,38,-11), new(63,-3,-20), new(61,55), new(77,31,0)),
            new(.31f,new(-13,51,-22),new(-25,-14,37),new(32,46,-29),new(33,6,-37),new(48,46),new(29,113,0)),
            new(.41f,new(-23,40,-15),new(-26,3,39),new(42,31,-23),new(34,-5,-25),new(21,28),new(-4,83,0)),
            new(.5f, new(-19,4,4), new(-22,13,38), new(73,18,2), new(64,-19,-1), new(9,19), new(-9,0,0)),
            new(.65f,new(-22,-45,19),new(-23,16,39),new(58,-8,32),new(49,-48,16),new(14,19),new(-10,-93,0)),
            new(.81f, new(-15,-44,13), new(-19,5,33), new(27,-8,33), new(25,-44,9), new(31,29), new(-19,-91,0)),
            LowWide with { At = 1 }
        ],
        // Deep retreat into a rising counter. Extend the legs before the
        // elbows, lift to the far shoulder, then lower the tip to guard.
        [
            LowWide,
            new(.16f, new(-15,-38,15), new(-26,-12,37), new(27,-2,28), new(23,-40,6), new(46,49), new(-8,-84,0)),
            new(.29f,new(-32,-46,23),new(-34,-11,44),new(11,-7,36),new(8,-44,13),new(33,37),new(-22,-84,0)),
            new(.4f,new(-29,-34,18),new(-26,8,43),new(36,2,19),new(28,-31,9),new(17,26),new(-25,-61,0)),
            new(.5f, new(-6,2,1), new(-9,22,37), new(74,17,2), new(67,-19,-2), new(8,17), new(14,1,0)),
            new(.62f,new(13,37,-17),new(-5,18,31),new(119,32,-8),new(111,-8,-16),new(11,19),new(76,43,0)),
            new(.73f,new(14,44,-21),new(-5,11,25),new(124,35,-9),new(114,-7,-19),new(29,36),new(107,57,0)),
            new(.8f,new(10,37,-15),new(-8,8,24),new(107,28,-4),new(99,-11,-14),new(43,49),new(91,48,0)),
            new(.87f, new(-3,7,-3), new(-11,2,22), new(56,24,-2), new(47,-11,-7), new(40,47), new(31,22,0)),
            LowReady with { At = 1 }
        ]
    ];
}
