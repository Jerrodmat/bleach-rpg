using BleachRpg.GodotGame.Audio;
using Godot;
using System;

namespace Adventure;

public partial class Expedition
{
    private bool hunted, recovered;
    private Node3D? hollowCrest, hollowMask;

    int HollowPower(int power, int slot) =>
        !duel && Form == 3 ? j.MutatedDamage(power, slot) : power;

    void ObserveHollow(Foe foe, int slot)
    {
        // During a sweep Journey may awaken before the last victim is resolved.
        // Only strikes that started with an actual Hollow rig count as hunts.
        if (duel || hud.ArtRoute != 3 || Form != 3 || foe == practice) return;
        if (!recovered)
        {
            var gain = j.MutationRecovery(slot, flow.Step, flow.Aerial, flow.Countering);
            if (gain.Health > 0) life = Mathf.Min(MaxLife, life + gain.Health);
            if (gain.Spirit > 0) energy = Mathf.Min(100, energy + gain.Spirit);
            recovered = true;
        }
        if (foe.Hp <= 0) hunted |= j.ConsumeHollow(Released);
    }

    void FinishHunt(ref string reward)
    {
        recovered = false;
        if (!hunted) return;
        hunted = false;
        // Opening kills are saved, but M is not available until the crossing.
        if (j.OpeningActive) return;
        string progress = j.CanEvolve ? j.HollowQuestHint :
            j.HollowEvolutionComplete ? j.HollowTitle : $"{j.HollowQuestName}   ·   {j.HollowQuestHint}";
        reward = reward.Length == 0 ? progress : reward + "   /   " + progress;
        // Learn receives this message, causing the entire action to be saved once.
    }

    string HollowReleaseHelp => j.OriginComplete ? j.ReleasePreview(j.HollowStage) : "Release trial   /   " + j.OriginHint;

    void OpenHollowEvolution()
    {
        if (duel || Form != 3 || j.OpeningActive) return;
        bool fighting = Released || foes.Exists(f => f != practice && f.Hp > 0 && Engaged(f));
        int stage = j.HollowEvolutionStage;
        string tale = stage switch
        {
            0 => "“I remember that first hunt in the sand. You had enough for one. Why did you leave half for me?”",
            1 => "“A scout has our scent. Put a fang through its shadow. The cubs used to follow those little white teeth all the way home.”",
            2 => "“Four little paws. Five little paws. What comes next? I used to know it by the rhythm of your claws. Give me that last beat.”",
            3 => "“A thousand mouths know our rhyme now. Silence the Tollkeeper. Tear the chorus apart with Rend, then let me hear your claws above it.”",
            4 => "“Beyond the three guardians there’s a bowl in the sand. Send a fang ahead so they know it’s you. Bring back one last meal to share.”",
            _ => "“The pack knows your voice, even when you whisper. Sit down. You get the first bite today.”"
        };
        string next = j.HollowEvolutionComplete ? "All five evolutions complete." :
            $"NEXT FORM   /   {j.NextStage}\n{j.HollowGoal}\n"+
            (j.CanEvolve ? "Maw is waiting for your answer." :
             !j.HollowNeedsTechnique ? j.HollowQuestHint :
             stage<3 ? "Land the marked moves on live enemies in your current form." :
             !j.OriginComplete ? "Complete the release trial before using V." :
             "Press V at full charge. Hits can span releases.")+
            "\n"+j.HollowFormEffect(stage+1);
        var list = Menu(j.HollowQuestName,
            $"EVOLUTION   {stage+1}/6     /     {j.HollowTitle}\nMaw   ·   {tale}\n\n"+next+
            (fighting ? "\nLeave combat and let your release end before evolving or changing mutations." : ""));
        if (j.CanEvolve && !fighting)
            Button(list, "Evolve into " + j.NextStage, () =>
            {
                string completed=j.HollowQuestName;
                int previousSlots = j.MutationSlots;
                if (!j.EvolveHollow()) return;
                ApplyHollowForm();
                spirit.Burst();
                audio.Play(AnimeSfxKind.BankaiBurst, .74f, -8);
                Pulse(body.Position, 3.7f, SpiritTone, .42f);
                string message = j.HollowTitle + (j.MutationSlots > previousSlots ? "   /   One mutation slot gained" : "   /   Form evolved");
                Close();
                Progress(message);
                string memory=stage switch
                {
                    0 => "A tiny jaw closes over the half you saved. A second set of teeth grows beneath your mask.",
                    1 => "You follow the white trail back to the dunes in a dream. Something small has stepped inside each of your footprints.",
                    2 => "The last stroke draws a thousand voices into your throat. One whispers the missing verse. “The biggest eats last.”",
                    3 => "The chorus breaks. You call for the pack in your own voice. A small howl answers from beyond the dunes.",
                    _ => "You lay the last meal beside the bowl. A line of little paw prints circles back to you. For the first time, your hunger falls silent."
                };
                var result=Menu(j.HollowTitle,$"QUEST COMPLETE   /   {completed}\n\n{memory}\n\n"+
                    j.HollowFormEffect(stage+1)+"\n"+HollowReleaseHelp+
                    (j.HollowEvolutionComplete ? "\n\nAll five evolutions complete." :
                     $"\n\nNEXT QUEST   /   {j.HollowQuestName}\n{j.HollowQuestHint}"));
                Button(result,"Return to the hunt",Close);
                Button(result,j.HollowEvolutionComplete ? "Mutations" : "Read the next quest",OpenHollowEvolution);
            });

        var current=new Label { AutowrapMode=TextServer.AutowrapMode.WordSmart, Modulate=cyan,
            Text=$"CURRENT FORM   /   {j.HollowTitle}\n{j.HollowFormEffect(stage)}\n{HollowReleaseHelp}\n"+
                (j.MutationSlots==0 ? "Mutation slots unlock at Menos Grande." :
                 $"Mutations   {j.EquippedMutations}/{j.MutationSlots}   ·   Select a mutation to equip or remove it.") };
        list.AddChild(current);
        if(j.MutationSlots==0){Button(list,"Return",Close);return;}
        foreach (var mutation in Enum.GetValues<HollowMutation>())
        {
            string label = mutation switch
            {
                HollowMutation.Talons => "Serrated talons    /    +10% basic damage",
                HollowMutation.Glands => "Venom glands    /    +12% art damage",
                HollowMutation.Marrow => "Living marrow    /    Finishers restore 9 HP",
                _ => "Siphon    /    Air strikes and counters restore 8 SP"
            };
            bool active = j.HasMutation(mutation);
            Button(list, (active ? "[x]   " : "[ ]   ") + label, () =>
            {
                if (!j.ToggleMutation(mutation)) return;
                ApplyHollowForm();
                SaveJourney();
                OpenHollowEvolution();
            });
            var button = list.GetChild<Godot.Button>(-1);
            button.Disabled = fighting || (!active && j.EquippedMutations >= j.MutationSlots);
            if (active) button.AddThemeColorOverride("font_color", cyan);
        }
        Button(list, "Return", Close);
    }

    // Joint-local growths follow the existing animation rig, including gliding and air attacks.
    // Collision, hit range, movement and save independent outfit choices remain unchanged.
    bool SmallHollow => !duel && Form == 3 && j.HollowEvolutionStage == 0;
    void ApplyHollowForm()
    {
        if (IsInstanceValid(hollowCrest)) hollowCrest!.QueueFree();
        if (IsInstanceValid(hollowMask)) hollowMask!.QueueFree();
        hollowCrest = hollowMask = null;
        player.Root.Scale = Vector3.One;
        if (duel || Form != 3) return;
        int stage = j.HollowEvolutionStage;
        var dimensions = j.HollowFormScale;
        player.Root.Scale = new Vector3(dimensions.Width, dimensions.Height, dimensions.Depth);
        if (stage == 0) return;

        hollowCrest = new Node3D { Name = "HollowCrest" };
        player.Rig.UpperBodyPivot.AddChild(hollowCrest);
        hollowMask = new Node3D { Name = "HollowMaskEvolution" };
        player.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot").AddChild(hollowMask);
        var bone = new StandardMaterial3D { AlbedoColor = new Color(Look.Bone[CurrentLook.Skin]), Roughness = .8f };
        var shade = new StandardMaterial3D { AlbedoColor = new Color("171720"), Roughness = .91f };
        var ivory = new StandardMaterial3D { AlbedoColor = new Color("e8e0cd"), Roughness = .8f };
        var core = Glow(SpiritTone.Lightened(.2f));
        var spike = new CylinderMesh { TopRadius = .002f, BottomRadius = .076f, Height = 1, RadialSegments = 6 };
        void Thorn(Node3D rootNode, Vector3 root, Vector3 tilt, float length, float width = 1, bool mutation = false)
        {
            var axis = Basis.FromEuler(tilt).Y;
            rootNode.AddChild(new MeshInstance3D { Mesh = spike, MaterialOverride = bone, Rotation = tilt,
                Position = root + axis*(length*.5f), Scale = new(width,length,width) });
            if (mutation)
                rootNode.AddChild(new MeshInstance3D { Mesh = spike, MaterialOverride = core, Rotation = tilt,
                    Position = root + axis*(length*.9f), Scale = new(.29f,length*.19f,.29f) });
        }
        void Plate(Node3D node, Vector3 pos, Vector3 size, Vector3 rotation, Material material)
        {
            node.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius=.5f, Height=1, RadialSegments=12, Rings=6 },
                MaterialOverride=material, Position=pos, Scale=size, Rotation=rotation });
        }

        // Each silhouette uses different proportions and a different arrangement of
        // armor/mask growths instead of just recoloring the original Hollow.
        switch (stage)
        {
            case 1: // Medium: compact claws/short shoulder growths.
                foreach (int s in new[]{-1,1})
                    Thorn(hollowCrest,new(s*.26f,.49f,.08f),new(.22f,0,-s*.8f),.24f,.7f);
                break;
            case 2: // Large: broad shoulders, jaw fangs and a heavier torso.
                foreach (int s in new[]{-1,1})
                {
                    Plate(hollowCrest,new(s*.30f,.52f,.015f),new(.34f,.22f,.36f),new(0,0,s*.35f),bone);
                    Thorn(hollowCrest,new(s*.34f,.52f,.04f),new(.27f,0,-s*.82f),.43f,1.15f);
                    Thorn(hollowMask,new(s*.14f,-.12f,-.24f),new(Mathf.Pi-.2f,0,s*.20f),.21f,.72f);
                }
                break;
            case 3: // Menos Grande (Gillian): tall dark body, tapered mask and collar.
                hollowCrest.AddChild(new MeshInstance3D {
                    Mesh=new CylinderMesh { TopRadius=.16f, BottomRadius=.37f, Height=1.05f, RadialSegments=10 },
                    MaterialOverride=shade, Position=new(0,-.39f,.02f), Scale=new(.91f,1,.91f)
                });
                Plate(hollowCrest,new(0,.65f,.06f),new(.70f,.22f,.49f),Vector3.Zero,shade);
                hollowMask.AddChild(new MeshInstance3D {
                    Mesh=new CylinderMesh { TopRadius=.08f, BottomRadius=.008f, Height=.41f, RadialSegments=6 },
                    MaterialOverride=ivory, Position=new(0,-.29f,-.30f), Rotation=new(.20f,0,0)
                });
                foreach (int s in new[]{-1,1})
                    Thorn(hollowCrest,new(s*.27f,.58f,.11f),new(.4f,0,-s*.42f),.31f,.8f,j.HasMutation(HollowMutation.Talons));
                break;
            case 4: // Adjuchas: wide predatory silhouette, armor and swept-back spikes.
                foreach (int s in new[]{-1,1})
                {
                    Plate(hollowCrest,new(s*.30f,.53f,-.02f),new(.38f,.25f,.38f),new(0,0,s*.22f),bone);
                    Thorn(hollowCrest,new(s*.34f,.53f,.13f),new(.9f,0,-s*.68f),.58f,1.27f,j.EquippedMutations>0);
                    Thorn(hollowCrest,new(s*.25f,.36f,.20f),new(.97f,0,-s*.91f),.42f,1.05f,j.EquippedMutations>1);
                    Thorn(hollowMask,new(s*.18f,.09f,.03f),new(.58f,0,-s*.59f),.37f,1.16f);
                }
                break;
            case 5: // Vasto Lorde: taller, lean humanoid with crown and white armor.
                foreach (int s in new[]{-1,1})
                {
                    Plate(hollowCrest,new(s*.14f,.42f,-.15f),new(.22f,.46f,.12f),new(.05f,0,s*.12f),ivory);
                    Plate(hollowCrest,new(s*.29f,.52f,.02f),new(.22f,.15f,.25f),new(0,0,s*.19f),ivory);
                    Thorn(hollowMask,new(s*.15f,.17f,.03f),new(.13f,0,-s*.43f),.51f,.94f,j.EquippedMutations>0);
                    Thorn(hollowCrest,new(s*.24f,.53f,.11f),new(.33f,0,-s*.67f),.35f,.79f,j.EquippedMutations>1);
                    Thorn(hollowCrest,new(s*.20f,.30f,.16f),new(.75f,0,-s*.52f),.24f,.67f,j.EquippedMutations>2);
                }
                break;
        }
    }
}
