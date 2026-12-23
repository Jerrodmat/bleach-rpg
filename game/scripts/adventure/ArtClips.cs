namespace Adventure;

internal sealed partial class Actor
{
    // Arts resolve immediately in combat. Snap to the silhouette on the first
    // few display frames, then hold the accent and let the arms finish last.
    // Time is in seconds on the existing .34 s Swing clock.
    static readonly Key[][] ArtClips=[
        // Palm Bolt. Send the palm out, recoil through the shoulder.
        [
            new(0,new(-8,-21,6),new(-12,0,19),new(-12,4,23),new(23,-18,-13),new(84,71)),
            new(.043f,new(-14,42,-7),new(-15,14,30),new(72,-38,8),new(-26,-6,-41),new(3,79)),
            new(.115f,new(-8,48,-11),new(-12,11,29),new(80,-40,3),new(-39,8,-48),new(6,62)),
            new(.176f,new(-15,54,-17),new(-19,17,34),new(78,-44,9),new(-44,11,-60),new(8,41)),
            new(.252f,new(-6,13,-4),new(-5,1,17),new(28,-14,21),new(-6,7,-19),new(63,49))
        ],
        // Pulse. Unfold a crossed guard in both directions.
        [
            new(0,new(-24,-11,4),new(-19,3,19),new(28,38,-7),new(32,-41,5),new(99,91)),
            new(.061f,new(5,8,-9),new(-7,3,29),new(24,-14,76),new(42,13,-67),new(21,16)),
            new(.132f,new(10,16,-14),new(-6,-1,27),new(-12,-5,85),new(9,4,-91),new(8,9)),
            new(.186f,new(4,26,-21),new(-13,2,33),new(-31,7,78),new(17,4,-107),new(19,9)),
            new(.276f,new(-6,3,5),new(-11,3,19),new(-28,6,36),new(-12,9,-41),new(23,32))
        ],
        // Focus. Draw the lead palm in and lift the other to guard.
        [
            new(0,new(1,-19,1),new(-7,0,16),new(-11,2,29),new(43,-13,-48),new(22,16)),
            new(.071f,new(-12,-14,4),new(-16,0,25),new(6,34,8),new(18,-36,-9),new(103,92)),
            new(.169f,new(-3,-25,6),new(-10,2,21),new(12,27,12),new(26,-25,-16),new(112,91)),
            new(.213f,new(4,-33,12),new(-8,-3,22),new(9,24,14),new(33,-26,-19),new(113,87)),
            new(.285f,new(3,-19,4),new(-6,0,19),new(-12,30,26),new(6,-29,-16),new(84,88))
        ],
        // Surge. A rising double strike from a low stance.
        [
            new(0,new(-26,17,7),new(-25,3,24),new(-38,-11,32),new(-28,-9,-41),new(77,78)),
            new(.052f,new(-4,9,-7),new(-12,11,31),new(77,13,8),new(66,-17,-9),new(6,11)),
            new(.121f,new(13,5,-10),new(-7,13,31),new(103,21,16),new(89,-16,-24),new(9,7)),
            new(.176f,new(17,21,-17),new(-7,15,32),new(119,18,31),new(87,-11,-48),new(17,9)),
            new(.266f,new(-13,-7,9),new(-21,3,27),new(34,17,34),new(20,-8,-51),new(42,21))
        ],
        // Wind Cut. A draw across the waist, then stop just beyond the hip.
        [
            new(0,new(-16,38,12),new(-13,5,-16),new(14,15,-12),new(7,-11,-27),new(66,42),new(-13,93,6)),
            new(.048f,new(-6,-8,-7),new(-17,17,-32),new(72,1,8),new(-22,11,-41),new(9,24),new(1,-6,-8)),
            new(.115f,new(-11,-57,-21),new(-19,19,-31),new(47,21,43),new(-39,3,-64),new(13,18),new(19,-109,4)),
            new(.172f,new(-19,-65,-25),new(-23,21,-34),new(38,8,58),new(-52,4,-67),new(12,16),new(12,-127,6)),
            new(.25f,new(-4,-24,-5),new(-8,3,-24),new(14,5,32),new(-16,3,-28),new(21,24),new(-15,-63,0))
        ],
        // Bell Sweep. Turn from the ribs into a low, wide arc.
        [
            new(0,new(-7,-53,-17),new(-11,3,25),new(45,2,63),new(19,-9,-26),new(37,62),new(21,-124,2)),
            new(.055f,new(-27,9,11),new(-27,14,34),new(71,-4,6),new(-34,7,-46),new(7,11),new(-8,2,3)),
            new(.143f,new(-18,71,24),new(-25,18,37),new(57,12,-28),new(-46,-4,-59),new(9,15),new(-15,131,-6)),
            new(.19f,new(-21,78,26),new(-29,18,39),new(45,14,-37),new(-58,-11,-66),new(14,19),new(-12,148,-9)),
            new(.259f,new(-9,41,12),new(-12,4,28),new(44,19,-11),new(-19,-9,-32),new(42,47),new(9,78,9))
        ],
        // Spirit Ward. Hang the edge vertically outside the face.
        [
            new(0,new(-7,-22,3),new(-8,0,13),new(9,8,32),new(21,-20,-26),new(42,66),new(7,-45,0)),
            new(.069f,new(-8,24,-8),new(-17,1,28),new(21,29,6),new(55,-26,-12),new(73,25),new(78,9,0)),
            new(.161f,new(-5,29,-9),new(-15,4,29),new(26,24,1),new(62,-26,-16),new(65,16),new(84,12,0)),
            new(.202f,new(2,36,-14),new(-16,1,31),new(29,17,8),new(69,-28,-25),new(61,12),new(87,18,0)),
            new(.274f,new(2,21,-4),new(-8,0,19),new(11,9,22),new(30,-22,-28),new(58,43),new(54,-17,0))
        ],
        // Dawnfall. Two-handed overhead drive and a long low finish.
        [
            new(0,new(17,19,-7),new(-7,-6,-21),new(131,12,3),new(111,-23,-2),new(32,48),new(114,-8,0)),
            new(.055f,new(-33,5,4),new(-22,20,-38),new(93,17,1),new(86,-14,-7),new(6,10),new(-11,3,0)),
            new(.13f,new(-43,-7,9),new(-27,22,-39),new(84,8,3),new(78,-22,-8),new(6,14),new(-29,11,4)),
            new(.19f,new(-41,-17,14),new(-29,21,-40),new(77,4,6),new(66,-25,-7),new(12,17),new(-22,19,7)),
            new(.263f,new(-14,17,-4),new(-16,9,-28),new(47,4,16),new(49,-16,-9),new(28,46),new(-14,-13,0))
        ],
        // Star Arrow. Bow arm stays level while the other elbow snaps back.
        [
            new(0,new(-6,37,3),new(-9,2,-17),new(46,-39,12),new(43,-29,-22),new(24,77),new(0,0,-25)),
            new(.034f,new(-4,66,5),new(-7,5,-28),new(69,-59,9),new(47,-27,-66),new(6,91),new(0,0,4)),
            new(.107f,new(5,79,-6),new(-9,-3,-28),new(75,-68,5),new(22,-18,-106),new(6,51),new(0,0,12)),
            new(.165f,new(8,75,-13),new(-13,-7,-34),new(71,-63,11),new(-7,-14,-109),new(9,32),new(0,0,14)),
            new(.24f,new(0,42,-4),new(-4,-2,-19),new(34,-28,24),new(2,2,-37),new(24,36),new(0,0,-31))
        ],
        // Arrow Rain. Sweep a canted bow into the sky.
        [
            new(0,new(-8,25,-19),new(-13,3,-23),new(42,-18,31),new(44,-18,-42),new(36,78),new(0,0,-62)),
            new(.06f,new(20,46,-11),new(-15,-5,-32),new(99,-34,14),new(33,-24,-56),new(5,85),new(24,4,-74)),
            new(.151f,new(26,57,-6),new(-12,-8,-31),new(108,-43,5),new(9,-5,-89),new(7,36),new(35,8,-96)),
            new(.2f,new(26,63,-14),new(-15,-9,-35),new(113,-45,9),new(-14,-2,-95),new(12,23),new(39,7,-101)),
            new(.27f,new(3,37,3),new(-8,0,-18),new(56,-31,27),new(-21,7,-34),new(18,31),new(8,4,-51))
        ],
        // Silver Veil. Pass the bow across the chest, palm guarding the far side.
        [
            new(0,new(-12,16,5),new(-9,0,-18),new(26,-12,31),new(8,-21,-33),new(34,43),new(0,0,-25)),
            new(.071f,new(4,-27,12),new(-13,-2,-28),new(37,28,2),new(53,-8,-31),new(57,27),new(-3,4,-57)),
            new(.158f,new(1,-33,8),new(-10,1,-28),new(43,37,4),new(59,4,-39),new(47,12),new(-6,7,-72)),
            new(.204f,new(-7,-41,17),new(-16,5,-32),new(44,39,-2),new(65,9,-48),new(44,17),new(-3,11,-81)),
            new(.28f,new(3,9,-3),new(-6,0,-19),new(13,-16,34),new(18,-11,-22),new(26,49),new(0,0,-34))
        ],
        // Nova. Spring open, then let the bow fall back on a diagonal.
        [
            new(0,new(-22,6,5),new(-23,2,-25),new(23,18,4),new(31,-27,-5),new(67,74),new(0,5,-82)),
            new(.055f,new(3,54,21),new(-8,4,-31),new(73,-45,41),new(42,8,-68),new(8,14),new(8,13,-38)),
            new(.122f,new(14,74,14),new(-6,1,-32),new(94,-51,35),new(17,-5,-98),new(8,7),new(21,17,-11)),
            new(.179f,new(16,81,19),new(-8,-6,-35),new(106,-53,39),new(-14,-11,-103),new(13,9),new(27,17,-3)),
            new(.268f,new(-7,43,-7),new(-15,-4,-24),new(27,-21,45),new(-15,6,-53),new(24,42),new(0,7,-46))
        ],
        // Fang Shot. Stab the mask forward and drive the talons behind.
        [
            new(0,new(-9,21,3),new(-14,-5,24),new(34,-11,48),new(26,6,-51),new(51,57)),
            new(.046f,new(-39,-8,9),new(-22,17,32),new(-44,5,54),new(-52,-7,-69),new(17,8)),
            new(.131f,new(-29,-16,13),new(-19,13,34),new(-63,-9,62),new(-61,-14,-78),new(9,12)),
            new(.188f,new(-34,-29,22),new(-25,17,37),new(-41,-19,81),new(-73,-3,-55),new(26,11)),
            new(.26f,new(-23,13,-8),new(-14,2,21),new(-11,9,39),new(5,6,-41),new(25,22))
        ],
        // Rend. Break from crossed claws into an open rake.
        [
            new(0,new(-29,-33,17),new(-18,8,25),new(55,18,-17),new(71,-28,19),new(61,43)),
            new(.058f,new(-31,7,-8),new(-25,19,34),new(89,3,6),new(83,-4,-11),new(11,11)),
            new(.125f,new(-38,47,-28),new(-29,22,38),new(4,5,94),new(-41,3,-87),new(9,11)),
            new(.18f,new(-47,63,-33),new(-32,17,41),new(-29,7,98),new(-47,-14,-81),new(17,9)),
            new(.27f,new(-21,32,-14),new(-15,5,21),new(-19,12,64),new(-34,-7,-56),new(24,22))
        ],
        // Devour. Scoop with both hands, then coil around the catch.
        [
            new(0,new(-44,-18,-7),new(-31,16,29),new(57,7,44),new(63,-7,-48),new(7,8)),
            new(.079f,new(-38,-5,9),new(-32,13,31),new(67,8,8),new(65,-12,-6),new(18,21)),
            new(.164f,new(-11,21,18),new(-14,1,27),new(27,12,23),new(33,-16,-18),new(101,96)),
            new(.211f,new(-6,31,21),new(-9,-4,26),new(15,24,23),new(30,-21,-14),new(112,102)),
            new(.275f,new(-25,-4,3),new(-22,5,22),new(5,4,49),new(14,-2,-45),new(66,57))
        ],
        // Rupture. Throw the shoulders back and hammer both hands down.
        [
            new(0,new(16,-9,6),new(-9,2,22),new(105,8,78),new(99,-6,-71),new(22,21)),
            new(.065f,new(-49,8,-5),new(-29,24,38),new(98,3,14),new(93,-7,-18),new(7,11)),
            new(.128f,new(-61,17,-8),new(-39,19,42),new(76,11,24),new(62,-13,-36),new(4,7)),
            new(.192f,new(-58,26,-17),new(-38,22,44),new(65,8,32),new(25,-13,-61),new(9,17)),
            new(.26f,new(-37,9,5),new(-28,11,29),new(14,12,63),new(-8,-12,-57),new(19,22))
        ]
    ];
}
