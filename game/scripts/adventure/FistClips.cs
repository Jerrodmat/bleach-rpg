using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Strike, cross, driving palm. Keep the supporting fist high on the jab,
    // pass the twist through the hips, then drop the guard on the long finish.
    static readonly Key[][] FistClips=[
        [
            new(0, new(-4,12,2), new(-4,0,-12), new(8,10,22), new(6,-10,-17), new(69,62)),
            new(.052f,new(-13,11,7),new(-14,-4,23),new(28,18,15),new(-7,-14,-19),new(95,101)),
            new(.081f,new(-14,-15,11),new(-15,6,27),new(21,12,13),new(29,-15,-12),new(97,61)),
            new(.109f, new(-14,-43,8), new(-13,13,30), new(7,17,12), new(78,40,-13), new(93,4)),
            new(.148f,new(-15,-51,12),new(-12,15,31),new(10,8,14),new(81,44,-15),new(104,8)),
            new(.189f,new(-11,-38,9),new(-10,8,28),new(17,5,20),new(45,4,-23),new(97,64)),
            new(.245f, new(-6,-24,4), new(-8,1,23), new(1,3,25), new(26,-8,-14), new(76,72))
        ],
        [
            new(0, new(-6,-24,4), new(-8,1,23), new(1,3,25), new(26,-8,-14), new(76,72)),
            new(.061f,new(-19,-53,16),new(-20,-6,32),new(-19,7,34),new(34,-12,-29),new(99,75)),
            new(.086f,new(-18,-22,9),new(-18,4,34),new(12,16,29),new(31,-13,-24),new(67,91)),
            new(.125f, new(-9,39,-5), new(-9,16,31), new(75,-38,14), new(-5,-11,-29), new(5,83)),
            new(.161f,new(-13,53,-14),new(-12,19,32),new(82,-43,10),new(-17,-16,-37),new(8,93)),
            new(.181f,new(-17,59,-16),new(-16,18,33),new(73,-31,3),new(-16,-9,-36),new(19,97)),
            new(.227f,new(-14,43,-10),new(-15,7,27),new(29,-3,-1),new(11,-25,-16),new(73,94)),
            new(.29f, new(-8,26,-6), new(-9,3,23), new(27,8,16), new(11,-15,-25), new(63,64))
        ],
        [
            new(0, new(-8,26,-6), new(-9,3,23), new(27,8,16), new(11,-15,-25), new(63,64)),
            new(.071f,new(-23,-19,9),new(-22,-6,31),new(-32,9,34),new(41,-24,-21),new(97,34)),
            new(.098f,new(-32,-43,17),new(-27,-7,34),new(-39,4,33),new(53,-11,-22),new(98,42)),
            new(.137f,new(-29,-26,12),new(-22,3,39),new(-18,4,29),new(33,-9,-27),new(87,71)),
            new(.183f, new(-14,42,-8), new(-15,22,38), new(72,-39,13), new(-29,-7,-42), new(6,30)),
            new(.217f,new(-18,54,-13),new(-19,26,41),new(79,-50,11),new(-49,-14,-63),new(3,17)),
            new(.245f,new(-23,60,-16),new(-23,26,42),new(81,-51,10),new(-54,-19,-73),new(5,12)),
            new(.298f,new(-23,57,-17),new(-22,23,40),new(77,-48,9),new(-50,-22,-65),new(10,15)),
            new(.339f,new(-17,41,-11),new(-17,11,33),new(46,-15,19),new(-21,0,-52),new(43,26)),
            new(.43f, new(-4,15,2), new(-6,1,15), new(11,9,20), new(5,-5,-15), new(66,62))
        ]
    ];

    // Shape the drawing cadence inside the combat beat. Hold the windup,
    // accelerate into the contact key, then linger on the follow-through.
    // Both sections meet at the exact hit time and end at the original recovery.
    float ActionTime(float age,AttackBeat beat){
        if(age<=beat.Contact){
            float t=age/beat.Contact;
            // A bow draws steadily. Claws hang open until the sudden rake.
            float delay=race switch{1=>.145f,2=>.055f,3=>.192f,4=>.088f,5=>.166f,_=>.127f};
            return age-beat.Contact*delay*Ramp(t,.31f,.68f)*(1-Ramp(t,.68f,1));
        }
        if(age>=beat.Recovery)return age;
        float span=beat.Recovery-beat.Contact;
        float u=(age-beat.Contact)/span;
        // Linger on a closed fist, then retract. The long edge and talons
        // instead pass through the target before the suspended finish.
        float finish=race switch{1=>.093f,2=>.061f,3=>.125f,5=>.088f,_=>-.068f};
        return age+span*finish*Ramp(u,0,.155f)*(1-Ramp(u,.155f,.54f));
    }

    // Initiate a cut from the legs. Roll the ribcage ahead of the arm, then
    // let the grip catch up. Both offsets vanish exactly at contact, on
    // recovery, and at the start of the next chain.
    Key LeadStrike(Key[] clip,Key key,float age,AttackBeat beat,bool sword){
        if(age==beat.Contact || age<=0 || age>=beat.Recovery)return key;
        bool draw=age<beat.Contact;
        float start=draw?0:beat.Contact;
        float span=draw?beat.Contact:beat.Recovery-beat.Contact;
        float phase=(age-start)/span;
        float pulse=4*phase*(1-phase);
        float advance=pulse*(draw?1:.62f);
        float cursor=(key.At-(sword?(draw?0:.5f):start))/(sword?.5f:span);
        Key Offset(float shift){
            float at=Mathf.Clamp(cursor+advance*shift,0,1);
            return Sample(clip,sword?(draw?0:.5f)+at*.5f:start+at*span);
        }
        var plant=Offset(.155f);
        var torso=Offset(.083f);
        var tip=Offset(-.079f);
        float force=(StrikeStep==3?1f:.66f)*pulse;
        float sink=(AirStrike?.8f:race==3?2.7f:5.6f)*force;
        float twist=Mathf.Clamp(torso.Spine.Y*.17f,-9,9)*force;
        var spine=torso.Spine+new Vector3((draw?-4:-7)*force,twist,-.41f*twist);
        return key with{
            Hips=plant.Hips+new Vector3(-sink,draw?-2*force:3*force,0),
            Spine=spine,Grip=tip.Grip,
            // On the release the bow hand stays high while the drawing
            // arm opens. Hollow claws swing on a wider, opposing arc.
            Left=race==2?torso.Left:race==3?key.Left+new Vector3(0,0,-13*force):key.Left,
            Right=race==3?key.Right+new Vector3(0,0,13*force):key.Right
        };
    }

    // Keep the chin on the opponent while the ribcage and pelvis oppose.
    // The silhouette is intentionally asymmetric even in a still portrait.
    readonly record struct Stance(float Yaw,float Lean,float Shift,float Split,
        Vector3 SwordArm,Vector3 FreeArm,Vector2 Elbows);
    static readonly Stance[] Stances=[
        new(-.24f,.042f,-.035f,.111f,new(-.35f,.02f,.24f),new(-.46f,-.30f,-.31f),new(.24f,.62f)),
        new(.28f,-.046f,.035f,-.137f,new(-.23f,-.07f,.31f),new(-.39f,-.19f,-.16f),new(.29f,.34f)),
        new(.22f,-.033f,.026f,-.095f,new(-.25f,-.13f,.37f),new(-.43f,-.43f,-.29f),new(.23f,.71f)),
        new(-.29f,.083f,-.036f,.158f,new(-.43f,.16f,.51f),new(-.05f,-.23f,-.63f),new(.22f,.46f)),
        new(-.43f,.066f,-.038f,.182f,new(.06f,.25f,.26f),new(.31f,-.15f,-.23f),new(1.45f,1.19f)),
        new(.39f,-.085f,.031f,-.157f,new(-.39f,-.21f,.57f),new(-.12f,-.41f,-.18f),new(.34f,.65f))
    ];

    float trailingYaw, trailingLean;
    bool posed;
}
