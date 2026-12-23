namespace Adventure;

internal sealed partial class Actor
{
    // Each group follows the journey form order. The controller moves the root.
    // Hip drive here only shifts weight between the feet.
    static readonly Key[][] DodgeClips=[
        // Human: cover the chin, slip under the punch and roll back up outside it.
        [
            new(0,     new(-8,9,-4),   new(-4,0,12),   new(21,22,7),   new(34,-26,-8),  new(84,67)),
            new(.044f, new(-18,-11,17),new(-12,-3,21), new(32,25,2),   new(42,-38,-9),  new(92,78)),
            new(.104f,new(-38,-38,29),new(-24,6,35),new(48,29,5),new(11,-17,-43),new(89,73)),
            new(.155f, new(-23,2,-9),  new(-18,9,31),  new(17,10,13),  new(21,-24,-11), new(99,84)),
            new(.19f,  new(-12,20,-16),new(-11,5,24),  new(8,13,21),   new(41,-27,-3),  new(91,67)),
            new(.26f,  new(-6,10,-3),  new(-4,1,15),   new(17,20,10),  new(37,-21,-7),  new(79,61))
        ],
        // Soul Reaper: turn edge-on, stream the blade behind the sword hip, brake low.
        [
            new(0,     new(-6,-8,0),   new(-5,0,13),   new(10,-7,21),  new(12,-16,-21), new(31,39), new(19,-34,0)),
            new(.038f, new(-13,-27,7), new(-14,1,26),  new(-9,-16,32), new(32,-26,-14), new(26,53), new(8,-83,0)),
            new(.088f,new(-34,-51,17),new(-13,13,37),new(-53,-13,54),new(67,-12,-13),new(8,29),new(-4,-152,0)),
            new(.144f, new(-24,-52,6), new(-8,15,38),  new(-49,0,38),  new(51,-17,-11), new(8,30),  new(-11,-154,0)),
            new(.19f,  new(-20,-34,-3),new(-17,9,32),  new(-23,-6,33), new(31,-26,-19), new(20,45), new(-15,-119,0)),
            new(.26f,  new(-8,-15,0),  new(-6,1,18),   new(5,-9,23),   new(14,-27,-17), new(38,55), new(5,-55,0))
        ],
        // Quincy: lean away, sweep the bow flat above the shoulder, land bow-side first.
        [
            new(0,     new(0,24,-3),   new(-5,0,-13),  new(18,-19,14), new(27,-19,-15), new(28,47), new(0,0,-24)),
            new(.048f, new(13,35,-14), new(-13,-6,-26),new(53,-26,22), new(8,-7,-49),   new(26,31), new(0,0,-54)),
            new(.103f,new(26,62,-32),new(1,-14,-37),new(92,-43,17),new(-29,3,-93),new(7,16),new(0,0,-105)),
            new(.15f,  new(15,65,-17), new(-2,-13,-36),new(74,-56,14), new(-19,-8,-64), new(11,23), new(0,0,-82)),
            new(.19f,  new(3,52,-5),   new(-15,-8,-32),new(48,-41,20), new(12,-14,-36), new(23,46), new(0,0,-50)),
            new(.26f,  new(0,30,1),    new(-5,-1,-17), new(24,-22,17), new(28,-26,-21), new(33,58), new(0,0,-22))
        ],
        // Hollow: compress into a four-point start, bound forward and catch on the other claw.
        [
            new(0,     new(-21,13,-6), new(-12,4,-15), new(3,0,43),    new(-11,0,-42),  new(31,25)),
            new(.039f, new(-44,28,-15),new(-28,10,-29),new(22,-4,18),  new(-39,0,-56),  new(13,20)),
            new(.088f,new(-54,19,-13),new(-19,21,-23),new(-33,-8,76),new(-73,9,-53),new(42,10)),
            new(.14f,  new(-46,-24,11),new(-14,22,19), new(-61,0,67),  new(37,-5,-24),  new(17,13)),
            new(.19f,  new(-49,-34,17),new(-30,14,33), new(-32,0,51),  new(19,-5,-19),  new(29,11)),
            new(.26f,  new(-24,-12,6), new(-14,6,19),  new(4,0,36),    new(16,-4,-28),  new(38,41))
        ]
    ];

    static readonly Key[][] ParryClips=[
        // Human: brush the attack past the lead shoulder, keep the rear fist beside the jaw.
        [
            new(0,    new(-7,9,1),   new(-5,0,13),  new(18,19,13), new(32,-19,-9),  new(77,62)),
            new(.04f, new(-9,18,-3), new(-8,2,18),  new(24,21,8),  new(50,-37,6),   new(91,63)),
            new(.07f, new(-5,-18,9), new(-11,5,26), new(21,27,5),  new(69,4,-34),   new(94,31)),
            new(.11f,new(5,-37,16),new(-18,-4,34),new(23,26,17),new(71,9,-56),new(103,41)),
            new(.18f, new(-4,-23,7), new(-12,1,26), new(15,18,13), new(52,2,-36),   new(96,51)),
            new(.28f, new(-6,6,1),   new(-6,0,16),  new(18,16,12), new(35,-22,-12), new(78,63))
        ],
        // Soul Reaper: catch on the strong of the blade and turn the point off line.
        [
            new(0,    new(-6,4,-2),  new(-6,0,13),  new(24,11,14), new(8,-22,-19),  new(38,43), new(35,-27,0)),
            new(.04f, new(-9,17,-5), new(-9,4,21),  new(41,23,2),  new(34,-35,-3),  new(46,55), new(72,23,0)),
            new(.07f, new(-7,27,-12),new(-12,7,30), new(64,16,-6), new(52,-25,5),   new(27,44), new(43,78,0)),
            new(.11f,new(8,43,-22),new(-22,-7,36),new(61,16,-12),new(48,-15,6),new(53,57),new(32,111,0)),
            new(.18f, new(-4,28,-9), new(-14,2,30), new(59,15,-4), new(48,-26,2),   new(32,52), new(39,83,0)),
            new(.28f, new(-7,12,-3), new(-7,1,18),  new(29,15,10), new(18,-22,-14), new(48,50), new(54,36,0))
        ],
        // Quincy: set the bow diagonally across the chest, twist the upper limb outward.
        [
            new(0,    new(0,26,1),   new(-5,0,-12), new(22,-16,17),new(21,-26,-17), new(35,51), new(0,0,-23)),
            new(.04f, new(-6,17,9),  new(-9,2,-21), new(43,4,10),  new(48,-29,-12), new(49,57), new(0,0,11)),
            new(.07f, new(-8,41,15), new(-13,7,-32),new(63,-28,14),new(53,-13,-34), new(14,62), new(0,0,53)),
            new(.11f,new(7,59,17),new(-19,-8,-36),new(57,-40,20),new(37,-13,-57),new(39,62),new(0,0,79)),
            new(.18f, new(-2,47,8),  new(-12,-1,-31),new(55,-34,17),new(47,-18,-39),new(23,69), new(0,0,51)),
            new(.28f, new(0,32,2),   new(-6,0,-17), new(28,-21,15),new(31,-25,-22), new(39,60), new(0,0,-9))
        ],
        // Hollow: slam the forearms into an X, absorb the blow and start prying apart.
        [
            new(0,    new(-20,6,-4), new(-12,5,14), new(14,0,41),  new(9,0,-47),    new(36,30)),
            new(.04f, new(-28,-9,6), new(-19,8,22), new(48,12,21), new(63,-16,-25), new(61,59)),
            new(.07f, new(-15,-4,1), new(-17,13,32),new(72,25,-19),new(54,-26,20),  new(38,51)),
            new(.11f,new(-37,17,-11),new(-32,5,41),new(72,19,-23),new(38,-27,9),new(64,76)),
            new(.18f, new(-23,4,-2), new(-24,9,35), new(69,21,-8), new(50,-24,9),   new(42,54)),
            new(.28f, new(-19,13,-6),new(-13,5,21), new(25,0,46),  new(16,0,-48),   new(39,38))
        ]
    ];

    static readonly Key[][] CounterClips=[
        // Human: pull back the checking hand and drive a straight right through center.
        [
            new(0,     new(-4,-23,7), new(-12,1,26), new(15,18,13),new(52,2,-36),   new(96,51)),
            new(.058f,new(-19,-49,17),new(-23,0,39),new(-21,13,35),new(61,-3,-53),new(113,31)),
            new(.098f, new(-13,-7,2), new(-12,11,36),new(39,12,9), new(24,-21,-19), new(67,68)),
            new(.133f, new(-11,25,-6),new(-9,18,37), new(77,-7,0), new(5,-21,-12),  new(4,97)),
            new(.177f,new(-17,42,-17),new(-17,22,39),new(81,-23,-3),new(-6,-17,-29),new(6,101)),
            new(.245f, new(-8,12,-2), new(-10,7,25), new(41,9,5),  new(26,-21,-11), new(61,85)),
            new(.34f,  new(-6,5,0),   new(-5,0,15),  new(15,16,14),new(32,-17,-13), new(72,61))
        ],
        // Soul Reaper: fold the hilt to the opposite hip, draw a rising backhand cut.
        [
            new(0,     new(-4,28,-9),  new(-14,2,30), new(59,15,-4),  new(48,-26,2),   new(32,52),new(39,83,0)),
            new(.065f,new(-23,57,-23),new(-24,-1,36),new(9,37,-35),new(-12,-2,-31),new(51,69),new(-14,139,0)),
            new(.119f, new(-16,35,-9), new(-17,9,37), new(28,33,-21), new(-16,0,-36),  new(37,45),new(-21,94,0)),
            new(.167f, new(-9,10,4),   new(-10,19,38),new(72,-2,4),   new(-36,9,-45),  new(9,19), new(1,0,0)),
            new(.221f,new(9,-47,24),new(-5,14,32),new(111,-28,49),new(-41,6,-56),new(15,18),new(51,-107,0)),
            new(.286f, new(3,-48,11),  new(-9,4,26),  new(89,-13,53), new(2,-15,-31),  new(29,43),new(54,-111,0)),
            new(.4f,   new(-6,-12,2),  new(-5,0,16),  new(19,-7,22),  new(16,-26,-12), new(39,52),new(23,-45,0))
        ],
        // Quincy: straighten the bow from the parry, draw to the cheek and release.
        [
            new(0,     new(-2,47,8),   new(-12,-1,-31),new(55,-34,17),new(47,-18,-39), new(23,69),new(0,0,51)),
            new(.058f,new(-11,25,19),new(-24,-1,-37),new(49,-17,29),new(59,-48,-6),new(36,52),new(0,0,42)),
            new(.126f, new(-9,57,8),   new(-17,5,-37), new(63,-49,9), new(55,-32,-51), new(13,86),new(0,0,16)),
            new(.183f, new(-5,69,4),   new(-13,7,-36), new(70,-61,8), new(49,-18,-73), new(4,98), new(0,0,9)),
            new(.224f,new(11,81,-8),new(-14,-6,-36),new(71,-68,7),new(19,-8,-112),new(5,45),new(0,0,5)),
            new(.302f, new(4,68,-6),   new(-10,-5,-29),new(61,-60,17),new(12,-4,-81),  new(13,43),new(0,0,-14)),
            new(.417f, new(0,30,-1),   new(-5,0,-16),  new(22,-21,16),new(24,-20,-22), new(32,55),new(0,0,-31))
        ],
        // Hollow: tear the crossed guard wide, then rake inward with both claws.
        [
            new(0,     new(-23,4,-2),new(-24,9,35), new(69,21,-8),new(50,-24,9),  new(42,54)),
            new(.055f,new(-39,23,-13),new(-36,3,41),new(47,-9,76),new(21,5,-99),new(41,16)),
            new(.099f, new(-14,3,-3),new(-13,12,36),new(82,0,61), new(103,0,-57), new(15,12)),
            new(.15f,  new(-32,0,0), new(-18,23,40),new(89,6,2),  new(108,-6,-2), new(7,8)),
            new(.196f,new(-53,-19,17),new(-32,19,42),new(54,22,-36),new(89,-23,23),new(31,16)),
            new(.258f, new(-41,-6,4),new(-25,11,34),new(25,17,-9),new(42,-14,9),  new(37,46)),
            new(.35f,  new(-21,6,-4),new(-14,5,19), new(11,0,41), new(4,0,-44),   new(35,29))
        ]
    ];
}
