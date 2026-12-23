using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // The flight path belongs to the character controller. Keys describe the body relative to it.
    static Key[] Flight(int form,int step) => form switch{
        1=>SwordFlight[step-1],
        2=>BowFlight[step-1],
        3=>ClawFlight[step-1],
        _=>BrawlFlight[step-1]
    };

    static readonly Key[][] SwordFlight=[
        // Cut from below on takeoff, then reverse the blade over the shoulder.
        [
            new(0,new(-17,33,-12),new(-12,3,19),new(16,24,-24),new(-7,0,-43),new(39,21),new(-47,81,0)),
            new(.057f,new(-26,57,-31),new(-9,6,29),new(9,37,-22),new(-39,9,-85),new(27,15),new(-40,113,0)),
            new(.117f,new(5,13,8),new(3,12,22),new(79,3,4),new(-31,0,-55),new(9,16),new(9,0,0)),
            new(.155f,new(14,-23,23),new(7,9,22),new(112,-9,23),new(-14,-1,-63),new(13,21),new(44,-66,0)),
            new(.18f,new(20,-49,30),new(7,6,24),new(129,-23,39),new(32,-9,-28),new(26,52),new(66,-101,0)),
            new(.26f,new(4,-48,11),new(0,0,32),new(76,-27,61),new(44,-25,-20),new(49,40),new(29,-117,0))
        ],
        [
            new(0,new(8,-45,17),new(0,0,29),new(91,-19,52),new(39,-21,-21),new(38,31),new(35,-105,0)),
            new(.061f,new(-13,-71,32),new(-8,1,39),new(53,-19,91),new(66,-6,-7),new(13,37),new(18,-153,0)),
            new(.102f,new(-18,-47,22),new(-6,13,36),new(82,-15,65),new(14,-9,-33),new(10,34),new(2,-94,0)),
            new(.133f,new(-16,13,-6),new(-3,19,31),new(90,4,1),new(-36,0,-64),new(6,13),new(-11,0,0)),
            new(.204f,new(-18,81,-39),new(-4,17,24),new(44,24,-42),new(-58,4,-79),new(17,13),new(-9,141,0)),
            new(.28f,new(2,38,-21),new(1,2,21),new(75,28,-21),new(17,-16,-33),new(51,38),new(29,101,0))
        ],
        // Fold into the plunge. The wrists meet above the brow before the edge falls.
        [
            new(0,new(5,33,-17),new(0,0,20),new(86,26,-8),new(44,-18,-17),new(42,55),new(34,98,0)),
            new(.083f,new(29,15,-18),new(-5,-7,18),new(114,14,7),new(101,-20,-4),new(56,58),new(144,21,0)),
            new(.145f,new(15,-9,8),new(3,5,24),new(139,14,5),new(132,-18,-2),new(34,42),new(134,-4,0)),
            new(.179f,new(-14,-13,11),new(1,15,29),new(127,10,5),new(115,-21,-1),new(18,27),new(84,-7,0)),
            new(.217f,new(-43,3,4),new(-16,20,36),new(90,14,0),new(82,-17,1),new(9,14),new(-36,1,0)),
            new(.276f,new(-51,16,13),new(-27,21,43),new(85,16,-4),new(73,-13,-8),new(12,19),new(-26,27,0)),
            new(.333f,new(-47,22,9),new(-25,19,43),new(74,23,-9),new(65,-11,-13),new(19,25),new(-22,33,0)),
            new(.42f,new(-17,29,-6),new(-11,8,29),new(40,17,-12),new(12,0,-48),new(20,29),new(-21,57,0))
        ]
    ];

    static readonly Key[][] BowFlight=[
        [
            new(0,new(4,19,13),new(-2,0,-12),new(24,-18,19),new(44,-27,-13),new(42,58),new(0,0,22)),
            new(.065f,new(8,42,27),new(1,-7,-26),new(54,-27,24),new(63,-51,-8),new(23,75),new(0,0,54)),
            new(.117f,new(-11,64,10),new(1,5,-34),new(75,-61,12),new(52,-19,-65),new(4,99),new(-8,0,39)),
            new(.149f,new(7,77,3),new(3,-2,-35),new(77,-66,10),new(28,-14,-95),new(7,72),new(-6,0,38)),
            new(.178f,new(14,83,-9),new(2,-8,-33),new(74,-69,7),new(8,-5,-112),new(8,39),new(-1,0,23)),
            new(.26f,new(8,54,-9),new(0,0,-21),new(49,-36,17),new(43,-30,-25),new(21,68),new(0,0,-17))
        ],
        [
            new(0,new(6,57,-7),new(0,0,-25),new(51,-32,24),new(39,-27,-31),new(29,65),new(0,0,-18)),
            new(.066f,new(24,30,-44),new(-4,-7,-35),new(41,-21,33),new(55,-44,-13),new(22,65),new(0,0,-82)),
            new(.133f,new(5,61,-29),new(1,-12,-39),new(57,-55,23),new(47,-28,-61),new(7,94),new(-13,0,-101)),
            new(.195f,new(26,82,-29),new(4,-12,-35),new(62,-68,15),new(1,-4,-121),new(9,37),new(-12,0,-103)),
            new(.231f,new(25,71,-19),new(3,-7,-31),new(53,-59,14),new(-7,1,-103),new(18,47),new(-11,0,-81)),
            new(.28f,new(7,48,2),new(0,-3,-21),new(54,-39,20),new(43,-28,-29),new(26,61),new(0,0,-39))
        ],
        [
            new(0,new(6,47,-5),new(0,0,-18),new(48,-30,17),new(31,-26,-36),new(35,63),new(0,0,-42)),
            new(.098f,new(-21,29,29),new(-9,8,-26),new(50,-19,28),new(74,-41,-23),new(33,58),new(-13,0,7)),
            new(.16f,new(-30,61,24),new(-6,14,-34),new(77,-50,15),new(59,-36,-59),new(6,87),new(-20,0,22)),
            new(.2f,new(-32,69,14),new(-4,14,-32),new(77,-58,8),new(49,-22,-76),new(4,98),new(-22,0,19)),
            new(.243f,new(-7,83,12),new(-2,5,-31),new(82,-65,8),new(27,-15,-104),new(5,67),new(-23,0,18)),
            new(.266f,new(16,87,6),new(2,-9,-27),new(74,-66,9),new(2,-3,-126),new(9,32),new(-16,0,12)),
            new(.329f,new(14,77,-5),new(0,-8,-29),new(64,-59,13),new(-7,4,-103),new(15,35),new(-10,0,1)),
            new(.415f,new(0,47,-7),new(-9,-2,-26),new(32,-29,26),new(9,0,-31),new(29,27),new(0,0,-31))
        ]
    ];

    // Start the Hollow attacks from outside the mask, so the empty space
    // between the talons closes on the enemy at each contact key.
    static readonly Key[][] ClawFlight=[
        // Snatch. Hook the near shoulder and drag the catch down.
        [
            new(0,new(-34,21,-9),new(-9,3,-24),new(-36,5,72),new(27,-3,-69),new(12,53)),
            new(.051f,new(-4,47,-31),new(6,1,-29),new(-69,7,52),new(111,-12,-83),new(7,26)),
            new(.1f,new(-27,-28,8),new(1,18,-31),new(-31,5,89),new(96,7,-3),new(7,8)),
            new(.155f,new(-48,-52,34),new(-12,15,-31),new(18,9,86),new(58,-22,27),new(19,71)),
            new(.217f,new(-27,-38,19),new(-5,6,-23),new(54,6,85),new(41,-19,15),new(21,84))
        ],
        // Tear. Reverse from the catch and rake through with the right arm.
        [
            new(0,new(-27,-38,19),new(-5,6,-23),new(54,6,85),new(41,-19,15),new(21,84)),
            new(.05f,new(-44,-63,39),new(-13,7,-30),new(31,12,117),new(19,-9,22),new(32,64)),
            new(.1f,new(-24,24,-13),new(2,19,33),new(91,-7,5),new(-36,7,-78),new(5,11)),
            new(.15f,new(11,74,-46),new(8,12,31),new(115,16,-38),new(-71,-11,-69),new(23,11)),
            new(.217f,new(9,41,-23),new(1,2,28),new(92,9,-5),new(-24,-4,-82),new(44,22))
        ],
        // Crater. Open up in the hang, scissor both arms inward, then
        // collapse onto the front knee before lifting the mask.
        [
            new(0,new(9,41,-23),new(1,2,28),new(92,9,-5),new(-24,-4,-82),new(44,22)),
            new(.068f,new(35,26,-21),new(9,-8,19),new(59,13,113),new(82,-16,-94),new(8,14)),
            new(.126f,new(-7,-22,19),new(3,15,34),new(131,3,56),new(120,-13,-79),new(18,14)),
            new(.183f,new(-56,-8,3),new(-21,23,35),new(99,5,8),new(103,-4,-9),new(5,4)),
            new(.245f,new(-65,24,-16),new(-35,24,41),new(76,-4,29),new(35,10,-61),new(10,15)),
            new(.296f,new(-58,29,-20),new(-32,19,39),new(49,-4,57),new(8,13,-75),new(28,13)),
            new(.383f,new(-29,6,8),new(-16,8,24),new(-9,9,54),new(-34,-6,-62),new(16,24))
        ]
    ];

    static readonly Key[][] BrawlFlight=[
        [
            new(0,new(-26,36,8),new(-9,3,-21),new(49,0,37),new(-34,0,-46),new(38,42)),
            new(.047f,new(-39,57,-28),new(-4,10,-33),new(57,-7,22),new(-31,-4,-77),new(65,39)),
            new(.1f,new(-16,-24,15),new(3,20,-34),new(-47,0,47),new(94,2,-3),new(21,7)),
            new(.16f,new(13,-63,34),new(6,10,-26),new(-19,-6,64),new(116,-16,22),new(69,31)),
            new(.23f,new(-12,-44,16),new(0,5,-32),new(7,0,74),new(58,-15,16),new(41,39))
        ],
        [
            new(0,new(-8,-49,23),new(0,2,22),new(-16,0,73),new(63,-16,18),new(27,31)),
            new(.046f,new(-25,-68,36),new(2,7,31),new(21,10,87),new(52,-2,7),new(67,52)),
            new(.1f,new(-24,21,-18),new(0,19,37),new(96,2,6),new(-47,0,-51),new(7,26)),
            new(.156f,new(-32,73,-39),new(-10,18,36),new(71,22,-31),new(-26,9,-77),new(23,39)),
            new(.224f,new(-16,26,-17),new(-7,3,27),new(46,4,7),new(-37,0,-62),new(29,21))
        ],
        [
            new(0,new(-17,22,-15),new(-8,3,25),new(39,0,39),new(-31,0,-57),new(16,21)),
            new(.072f,new(21,37,-18),new(3,-6,21),new(115,1,65),new(67,-8,-47),new(55,88)),
            new(.131f,new(-9,32,-19),new(5,11,24),new(141,3,28),new(107,-23,-11),new(45,63)),
            new(.152f,new(-24,20,-14),new(3,18,31),new(131,0,16),new(114,-19,-7),new(24,35)),
            new(.183f,new(-54,0,0),new(-18,26,32),new(91,0,7),new(91,0,-7),new(5,5)),
            new(.236f,new(-60,-17,11),new(-29,23,39),new(85,4,-3),new(66,-7,-31),new(9,21)),
            new(.299f,new(-55,-33,20),new(-27,21,38),new(67,12,-13),new(39,-8,-51),new(22,34)),
            new(.39f,new(-27,-12,12),new(-19,7,31),new(7,0,56),new(12,0,-41),new(23,21))
        ]
    ];
}
