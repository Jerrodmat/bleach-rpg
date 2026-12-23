using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // Body and shoulder angles in degrees. Hips = vertical offset, drive, signed stance in cm.
    // Grip = blade elevation and bearing relative to facing, or bow cant in Z.
    readonly record struct Key(float At, Vector3 Spine, Vector3 Hips, Vector3 Right, Vector3 Left,
        Vector2 Bend, Vector3 Grip = default);

    static readonly Key[][] Clips=[
        // Quincy. Right arm anchors the bow, left elbow pulls through the release.
        [
            new(0,new(0,24,1),new(-2,0,-10),new(17,-18,12),new(37,-27,-18),new(38,51),new(0,0,-35)),
            new(.084f,new(-9,43,13),new(-12,2,-25),new(50,-33,18),new(61,-42,-18),new(29,66),new(0,0,-18)),
            new(.13f,new(-6,64,5),new(-9,4,-26),new(65,-58,11),new(55,-36,-56),new(6,97),new(0,0,-6)),
            new(.15f,new(-3,68,1),new(-7,3,-26),new(66,-60,10),new(51,-30,-68),new(6,94),new(0,0,-6)),
            new(.183f,new(4,76,-5),new(-6,-2,-25),new(67,-66,8),new(24,-24,-101),new(5,65),new(0,0,-5)),
            new(.202f,new(7,79,-9),new(-6,-4,-25),new(71,-68,9),new(8,-16,-110),new(7,44),new(0,0,-2)),
            new(.25f,new(6,68,-6),new(-4,-1,-22),new(59,-59,13),new(12,-11,-85),new(13,50),new(0,0,-22)),
            new(.32f,new(1,49,-4),new(-5,0,-18),new(35,-38,29),new(36,-24,-36),new(28,76),new(0,0,-43))
        ],
        // Cant the bow almost horizontal during the retreat.
        [
            new(0,new(0,49,-5),new(-6,0,-20),new(36,-36,25),new(36,-30,-38),new(28,73),new(0,0,-38)),
            new(.088f,new(16,31,-29),new(-22,-12,-34),new(38,-15,37),new(45,-44,-16),new(28,62),new(0,0,-98)),
            new(.144f,new(17,48,-24),new(-17,-14,-37),new(57,-42,18),new(49,-37,-47),new(11,85),new(0,0,-96)),
            new(.183f,new(9,60,-12),new(-10,-12,-38),new(64,-58,14),new(52,-23,-62),new(4,88),new(0,0,-78)),
            new(.218f,new(16,75,-15),new(-9,-14,-37),new(70,-69,9),new(25,-12,-96),new(7,66),new(0,0,-74)),
            new(.247f,new(18,78,-12),new(-12,-12,-34),new(67,-73,8),new(4,-3,-112),new(11,39),new(0,0,-69)),
            new(.289f,new(13,69,-7),new(-15,-10,-33),new(60,-58,10),new(7,-8,-93),new(13,47),new(0,0,-44)),
            new(.37f,new(-4,38,6),new(-9,-3,-21),new(28,-30,19),new(34,-31,-38),new(41,71),new(0,0,-16))
        ],
        // Sink, sight down the string, and hold the line after the shot.
        [
            new(0,new(-4,38,6),new(-10,0,-23),new(32,-30,15),new(40,-31,-36),new(40,61),new(0,0,-18)),
            new(.122f,new(-18,29,21),new(-27,3,-38),new(31,-24,34),new(57,-38,-24),new(32,60),new(0,0,42)),
            new(.18f,new(-17,52,16),new(-26,6,-42),new(60,-44,20),new(68,-47,-34),new(10,78),new(0,0,22)),
            new(.249f,new(-8,71,5),new(-18,7,-39),new(70,-62,11),new(53,-27,-62),new(6,90),new(0,0,3)),
            new(.29f,new(-5,74,2),new(-16,6,-39),new(72,-66,9),new(47,-18,-74),new(3,98),new(0,0,1)),
            new(.317f,new(-4,74,1),new(-15,6,-39),new(71,-65,8),new(44,-16,-76),new(3,99),default),
            new(.356f,new(8,82,-8),new(-13,-6,-38),new(76,-70,8),new(25,-17,-109),new(5,56),new(0,0,-6)),
            new(.38f,new(13,85,-13),new(-14,-8,-37),new(79,-75,6),new(3,-7,-123),new(6,34),new(0,0,-11)),
            new(.45f,new(11,78,-10),new(-14,-7,-35),new(73,-67,9),new(-11,0,-107),new(9,25),new(0,0,-17)),
            new(.56f,new(3,52,-2),new(-7,0,-22),new(40,-46,18),new(11,-13,-33),new(17,49),new(0,0,-26))
        ],
        // Hollow. Cut from below with the left claws, winding the other shoulder back.
        [
            new(0,new(-21,26,-8),new(-15,6,-17),new(24,0,38),new(-21,0,-37),new(51,18)),
            new(.053f,new(-39,57,-24),new(-26,8,-34),new(45,2,32),new(-46,-13,-83),new(51,12)),
            new(.084f,new(-42,43,-16),new(-27,15,-37),new(18,14,61),new(6,-16,-84),new(45,15)),
            new(.117f,new(-23,-18,12),new(-17,19,-32),new(-46,0,48),new(86,0,-6),new(23,9)),
            new(.153f,new(-14,-52,23),new(-10,17,-31),new(-62,-9,79),new(104,-14,26),new(12,17)),
            new(.178f,new(-8,-65,27),new(-8,13,-29),new(-54,3,80),new(111,-18,31),new(10,27)),
            new(.217f,new(-14,-55,20),new(-14,7,-26),new(-41,12,71),new(83,-31,19),new(24,63)),
            new(.28f,new(-25,-31,11),new(-17,5,-23),new(-24,0,54),new(51,-20,11),new(31,44))
        ],
        [
            new(0,new(-16,-39,9),new(-16,4,20),new(-21,0,64),new(49,-16,9),new(31,32)),
            new(.046f,new(-13,-61,27),new(-16,4,29),new(52,-12,103),new(33,-7,8),new(28,57)),
            new(.071f,new(-18,-39,25),new(-18,12,36),new(89,-11,62),new(-4,-4,-32),new(13,39)),
            new(.1f,new(-33,18,-8),new(-23,20,39),new(104,0,3),new(-41,0,-54),new(6,18)),
            new(.137f,new(-47,52,-24),new(-30,21,41),new(85,12,-26),new(-52,-9,-69),new(12,9)),
            new(.164f,new(-52,63,-29),new(-34,19,41),new(53,16,-39),new(-71,-8,-74),new(21,12)),
            new(.196f,new(-46,58,-22),new(-32,13,38),new(19,35,-22),new(-65,-4,-59),new(41,11)),
            new(.26f,new(-34,27,-11),new(-21,9,24),new(23,0,11),new(-31,0,-54),new(23,16))
        ],
        // Compress, spring with both feet tucked, slam and absorb the landing.
        [
            new(0,new(-33,29,-11),new(-23,8,24),new(18,0,17),new(-25,0,-54),new(21,19)),
            new(.063f,new(-48,21,-6),new(-34,4,35),new(-57,6,41),new(-36,-3,-64),new(32,19)),
            new(.083f,new(-56,17,-7),new(-38,-2,37),new(-72,9,55),new(-67,2,-79),new(11,8)),
            new(.132f,new(6,-12,14),new(9,8,22),new(15,11,88),new(72,-16,-91),new(37,26)),
            new(.171f,new(2,-26,18),new(22,16,17),new(117,7,69),new(132,-5,-44),new(46,31)),
            new(.207f,new(-12,-24,16),new(15,21,23),new(133,16,54),new(131,-11,-43),new(31,22)),
            new(.25f,new(-47,0,0),new(-11,24,33),new(109,0,6),new(109,0,-6),new(8,8)),
            new(.294f,new(-61,9,-9),new(-36,25,44),new(89,13,18),new(69,-9,-32),new(6,20)),
            new(.309f,new(-62,16,-9),new(-39,25,43),new(82,5,22),new(57,-15,-43),new(9,28)),
            new(.367f,new(-58,22,-15),new(-38,24,41),new(70,9,27),new(48,-18,-58),new(14,22)),
            new(.415f,new(-47,14,-8),new(-29,16,37),new(44,2,59),new(27,-13,-77),new(19,14)),
            new(.58f,new(-22,8,-7),new(-15,5,22),new(1,0,42),new(-12,0,-39),new(27,24))
        ]
    ];

    static Key Sample(Key[] clip,float age){
        int i=1;
        while(i<clip.Length-1&&clip[i].At<age)i++;
        var a=clip[i-1]; var b=clip[i];
        var p=clip[Mathf.Max(0,i-2)]; var n=clip[Mathf.Min(i+1,clip.Length-1)];
        float t=Mathf.Clamp((age-a.At)/(b.At-a.At),0,1);
        Vector3 Curve(Vector3 pre,Vector3 start,Vector3 end,Vector3 post)
            =>start.CubicInterpolate(end,pre,post,t);
        // A rapid extension followed by a held strike can carry a cubic
        // tangent past the straight elbow between two positive bend keys.
        var bend=a.Bend.CubicInterpolate(b.Bend,p.Bend,n.Bend,t).Max(Vector2.Zero);
        return new(age,Curve(p.Spine,a.Spine,b.Spine,n.Spine),Curve(p.Hips,a.Hips,b.Hips,n.Hips),
            Curve(p.Right,a.Right,b.Right,n.Right),Curve(p.Left,a.Left,b.Left,n.Left),
            bend,Curve(p.Grip,a.Grip,b.Grip,n.Grip));
    }
}
