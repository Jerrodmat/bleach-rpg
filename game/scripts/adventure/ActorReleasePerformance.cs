using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Native authored local joint silhouettes. These are original
    // interpretations of identities, not copied motion capture or show assets.
    // All values are radians/metres on the current rig, applied through the
    // existing gather/open envelope and relinquished to the authored attack.
    readonly record struct ReleaseGesture(
        Vector3 GatherR,Vector3 GatherL,Vector3 OpenR,Vector3 OpenL,
        Vector2 GatherElbow,Vector2 OpenElbow,Vector3 GatherSpine,Vector3 OpenSpine,
        float GatherShift,float OpenShift,float Strength=1)
    {
        internal Vector3 Spine(float gathering,float opening)=>
            (GatherSpine*gathering+OpenSpine*opening)*Strength;
        internal float Shift(float gathering,float opening)=>
            (GatherShift*gathering+OpenShift*opening)*Strength;
    }

    static ReleaseGesture? ReleasePerformance(ReleaseRegalia? regalia,float gather,float spread)
    {
        if(regalia==null||regalia.Ending||gather+spread<.0001f)return null;
        var visual=regalia.Visual;
        var name=visual.Equipped?.Name;
        // The small set of bespoke leading forms gets authored posture
        // choreography. Unlisted schools retain their established animation.
        ReleaseGesture? profile=name switch
        {
            // Zangetsu: compress across the lead side, then proudly open the
            // weapon arm. True twins open both independent grips.
            "Night Arc" when visual.IsTrueTwin =>new ReleaseGesture(
                new(1.35f,.48f,-.36f),new(1.38f,-.48f,.37f),new(.74f,-.44f,1.48f),new(.74f,.45f,-1.45f),
                new(1.18f,1.18f),new(.24f,.24f),new(.11f,.12f,0),new(-.12f,.08f,0),-.018f,.018f),
            "Night Arc"=>new ReleaseGesture(
                new(1.42f,.41f,-.25f),new(.75f,-.14f,-.32f),new(.96f,-.40f,1.17f),new(-.22f,.30f,-.78f),
                new(1.15f,.91f),new(.28f,.36f),new(.10f,.26f,-.10f),new(-.10f,-.23f,.08f),-.055f,.07f),
            // Sode no Shirayuki: stately, controlled white silhouette.
            "Winter Veil"=>new ReleaseGesture(
                new(.68f,.25f,.30f),new(1.16f,-.32f,.09f),new(.26f,-.18f,1.08f),new(.12f,.26f,-1.03f),
                new(.79f,1.08f),new(.23f,.29f),new(.01f,-.22f,.05f),new(-.12f,.22f,-.05f),.04f,-.04f),
            // Hihiō's broad brace and the true Sōō's dominant gauntlet side
            // are different silhouettes, without creating new lore or moves.
            "Spine Whip" when visual.IsLegacyZabimaru=>new ReleaseGesture(
                new(1.28f,.48f,-.19f),new(1.51f,-.48f,.12f),new(.68f,-.39f,1.51f),new(.92f,.25f,-1.33f),
                new(1.22f,1.37f),new(.39f,.43f),new(.14f,.25f,.05f),new(-.03f,-.28f,-.04f),-.055f,.065f),
            "Spine Whip"=>new ReleaseGesture(
                new(1.03f,.31f,.12f),new(1.48f,-.23f,.38f),new(.35f,-.39f,1.10f),new(1.46f,.14f,-1.47f),
                new(1.13f,1.40f),new(.42f,.66f),new(.13f,-.23f,.13f),new(.07f,.30f,-.15f),.055f,-.079f),
            // Senbonzakura: the released edge falls into the petal field;
            // an elegant raised free hand directs the blades, not a sword swing.
            "Orchid Rain"=>new ReleaseGesture(
                new(.67f,.40f,.22f),new(1.40f,-.16f,-.26f),new(-.37f,-.18f,.81f),new(1.46f,.25f,-.50f),
                new(.88f,1.30f),new(.32f,.78f),new(.02f,-.10f,-.03f),new(-.07f,.27f,.07f),.035f,-.055f),
            // Benihime's giant form remains the background focus while its
            // master directs it with one reaching hand and the blade held low.
            "Red Loom"=>new ReleaseGesture(
                new(.40f,.33f,.44f),new(.92f,-.48f,.22f),new(-.20f,-.35f,.73f),new(.86f,.55f,-1.17f),
                new(.87f,1.26f),new(.49f,.45f),new(.06f,-.26f,.09f),new(-.02f,.35f,-.10f),.052f,-.070f),
            // Kyōka Suigetsu: quiet poised command. If the game-original
            // advanced presentation is equipped, do not invent a canon Bankai.
            "Still Mirror"=>new ReleaseGesture(
                new(.95f,.40f,.16f),new(.69f,-.29f,-.20f),new(.36f,-.30f,.75f),new(-.10f,.35f,-.42f),
                new(1.21f,.83f),new(.47f,.42f),new(.02f,.11f,.04f),new(-.10f,-.15f,-.03f),-.025f,.023f),
            // Shinso: compressed and deliberate lead hand. Blade extension
            // belongs to the real skill's existing cosmetic rig and is not
            // triggered by this release posture.
            "Viper Reed"=>new ReleaseGesture(
                new(1.08f,.29f,.35f),new(.38f,-.18f,-.32f),new(1.37f,-.17f,.67f),new(.08f,.12f,-.27f),
                new(1.27f,.81f),new(.15f,.29f),new(.03f,.16f,-.07f),new(.11f,-.34f,.10f),-.045f,.07f),
            // Ryūjin Jakka opens out explosively; Zanka no Tachi instead
            // compresses power into its charred blade and an immovable stance.
            "Ember Compass" when !visual.Bankai=>new ReleaseGesture(
                new(1.52f,.48f,-.34f),new(1.48f,-.45f,.35f),new(1.19f,-.25f,1.55f),new(.96f,.30f,-1.49f),
                new(1.24f,1.27f),new(.24f,.32f),new(.17f,.10f,0),new(-.13f,-.11f,.02f),-.045f,.04f),
            "Ember Compass"=>new ReleaseGesture(
                new(.37f,.50f,.40f),new(.75f,-.25f,-.15f),new(-.38f,-.30f,.60f),new(-.25f,0,-.46f),
                new(1.05f,.93f),new(.45f,.48f),new(.07f,-.10f,0),new(-.12f,.12f,0),-.018f,.018f),
            // Daiguren's real wings and completed armor frame a wide lifted
            // chest, with the hands held just below the wing silhouette.
            "Rime Crown"=>new ReleaseGesture(
                new(1.24f,.42f,-.18f),new(1.28f,-.42f,.20f),new(.30f,-.12f,1.56f),new(.24f,.18f,-1.53f),
                new(1.06f,1.09f),new(.28f,.28f),new(.12f,.07f,.02f),new(-.17f,-.08f,-.02f),-.025f,.034f),
            // Uryū family: the bow-bearing arm draws outward while the free
            // hand stays at the prepared draw; this does not fire an arrow.
            "Polar Shift" or "Broken Glove" or "Silver Kite"=>new ReleaseGesture(
                new(.79f,.39f,.32f),new(1.33f,-.32f,.19f),new(.82f,-.38f,1.24f),new(.42f,.48f,-.98f),
                new(.85f,1.36f),new(.23f,1.02f),new(.08f,.25f,.04f),new(-.09f,-.29f,-.04f),-.055f,.065f),
            // Almighty: unlike the bow-draw archetype, a regal open authority.
            "Forked Future"=>new ReleaseGesture(
                new(.68f,.28f,.25f),new(.71f,-.32f,-.18f),new(1.39f,-.22f,.90f),new(.41f,.19f,-1.18f),
                new(.95f,.96f),new(.41f,.37f),new(.04f,-.10f,.04f),new(-.14f,.19f,-.03f),.026f,-.034f),
            // Pantera fights from a forward, shoulder-led claw crouch.
            "Blue Prowler"=>new ReleaseGesture(
                new(.88f,.49f,.45f),new(.93f,-.49f,-.41f),new(1.23f,-.31f,1.13f),new(1.30f,.28f,-1.19f),
                new(1.28f,1.31f),new(.21f,.25f),new(.19f,.11f,.04f),new(.12f,-.14f,-.03f),-.045f,.045f),
            // Tiburón: flow from a coiled blade side to a long diagonal reach.
            "Flood Shark"=>new ReleaseGesture(
                new(1.31f,.47f,.02f),new(.83f,-.36f,.19f),new(.38f,-.29f,1.55f),new(.18f,.29f,-.91f),
                new(1.13f,.98f),new(.30f,.40f),new(.06f,.32f,-.12f),new(-.09f,-.34f,.14f),-.055f,.069f),
            // Murciélago and Segunda share actual black wings but differ in
            // presentation. Segunda reveals with an unsettling stillness.
            "Dark Pinion" when !visual.Segunda=>new ReleaseGesture(
                new(1.36f,.40f,-.23f),new(1.29f,-.41f,.19f),new(.61f,-.25f,1.52f),new(.59f,.25f,-1.49f),
                new(1.14f,1.13f),new(.26f,.25f),new(.11f,.04f,0),new(-.15f,-.04f,0),-.018f,.018f),
            "Dark Pinion" or "Black Antlers"=>new ReleaseGesture(
                new(.91f,.29f,.29f),new(1.04f,-.31f,-.28f),new(-.16f,-.33f,1.24f),new(-.18f,.34f,-1.23f),
                new(1.09f,1.07f),new(.26f,.24f),new(.13f,.08f,0),new(-.15f,-.09f,0),-.018f,.018f),
            // Chad: brace the armored forearm, then drive the shoulders apart.
            "Giant Cuff"=>new ReleaseGesture(
                new(1.50f,.39f,-.11f),new(1.08f,-.28f,.27f),new(1.11f,-.36f,1.39f),new(.24f,.23f,-.76f),
                new(1.40f,1.02f),new(.44f,.52f),new(.16f,.21f,-.11f),new(.02f,-.27f,.10f),-.064f,.079f),
            // Book of the End: precise lead-blade line, not an invented power.
            "Folded Page"=>new ReleaseGesture(
                new(.81f,.34f,.27f),new(.54f,-.26f,-.27f),new(1.44f,-.30f,.84f),new(-.12f,.25f,-.58f),
                new(1.10f,.76f),new(.23f,.42f),new(.04f,.15f,-.05f),new(.08f,-.28f,.09f),-.040f,.058f),
            _ when visual.Race==3=>new ReleaseGesture(
                new(1.08f,.44f,.13f),new(1.14f,-.46f,-.13f),new(1.32f,-.37f,1.34f),new(1.25f,.34f,-1.30f),
                new(1.30f,1.31f),new(.23f,.25f),new(.15f,.08f,.04f),new(.12f,-.08f,-.04f),-.045f,.045f),
            _ when visual.Race==4=>new ReleaseGesture(
                new(1.20f,.40f,.16f),new(1.38f,-.30f,.02f),new(.91f,-.29f,1.34f),new(.70f,.28f,-1.28f),
                new(1.26f,1.20f),new(.33f,.36f),new(.14f,.12f,-.05f),new(-.02f,-.18f,.06f),-.045f,.055f),
            _=>null
        };
        if(profile is not {} authored)return null;
        // Ordinary releases retain some of the shared low-power unveiling;
        // true twins and Ryūjin Jakka are intentionally complete silhouettes.
        float strength=visual.Bankai||visual.Vollstandig||visual.Segunda||visual.IsTrueTwin||name=="Ember Compass"
            ?1f:.68f+.32f*visual.BurstPower;
        return authored with{Strength=strength};
    }

    static void ReleasePerformanceArms(int race,ReleaseGesture? profile,float gather,float spread,
        ref Vector3 right,ref Vector3 left)
    {
        Vector3 gatherR=new(1.09f,.42f,-.16f),gatherL=new(1.14f,-.42f,.21f);
        Vector3 openR=race==1?new(.74f,-.24f,1.29f):new(1.27f,-.31f,1.03f);
        Vector3 openL=race==2?new(.81f,-.44f,-.56f):new(.45f,.17f,-1.12f);
        if(profile is {} pose){
            gatherR=gatherR.Lerp(pose.GatherR,pose.Strength);gatherL=gatherL.Lerp(pose.GatherL,pose.Strength);
            openR=openR.Lerp(pose.OpenR,pose.Strength);openL=openL.Lerp(pose.OpenL,pose.Strength);
        }
        right=right.Lerp(gatherR,gather).Lerp(openR,spread);
        left=left.Lerp(gatherL,gather).Lerp(openL,spread);
    }
}
