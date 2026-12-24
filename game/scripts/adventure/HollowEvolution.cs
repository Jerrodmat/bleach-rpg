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

    string HollowReleaseHelp => CurrentHollowReleaseLine(j);

    internal static string CurrentHollowReleaseLine(Journey hero)
    {
        if (!hero.OriginComplete) return "Release trial   /   " + hero.OriginHint;
        if (hero.ActiveSchool is not {} school) return hero.ReleasePreview(hero.HollowStage);
        return $"V   /   {school.Name} replaces the form perk   ·   {hero.ReleaseStat}   ·   {hero.TechniqueName(12)}   ·   {school.Style.Cue}";
    }

    bool HollowMasteryBusy()=>Released || foes.Exists(f=>f!=practice&&f.Hp>0&&Engaged(f));

    void OpenHollowEvolution()
    {
        if (duel || Form != 3 || j.OpeningActive) return;
        bool fighting = HollowMasteryBusy();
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
                if (HollowMasteryBusy() || !j.EvolveHollow()) return;
                ApplyHollowForm();
                spirit.Burst();
                HollowInkEffects.Reveal(worldActors, body.Position, j.HollowEvolutionStage, SpiritTone);
                if(!audio.PlayHollowEvolution(j.HollowEvolutionStage))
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
                bool gainedSlot=j.MutationSlots>previousSlots;
                var result=Menu(j.HollowTitle,$"QUEST COMPLETE   /   {completed}\n\n{memory}\n\n"+
                    j.HollowFormEffect(stage+1)+"\n"+HollowReleaseHelp+
                    (gainedSlot?$"\nNew mutation slot   ·   {j.EquippedMutations}/{j.MutationSlots} filled. Choose one now or keep hunting.":"")+
                    (j.HollowEvolutionComplete ? "\n\nAll five evolutions complete." :
                     $"\n\nNEXT QUEST   /   {j.HollowQuestName}\n{j.HollowQuestHint}"));
                if(gainedSlot)
                {
                    Button(result,"Choose a mutation",OpenHollowMutations);
                    result.GetChild<Button>(-1).Name="HollowMutationReward";
                }
                Button(result,"Return to the hunt",Close);
                if(!j.HollowEvolutionComplete)Button(result,"Read the next quest",OpenHollowEvolution);
                else if(!gainedSlot)Button(result,"Mutations",OpenHollowMutations);
            });

        var current=new Label { AutowrapMode=TextServer.AutowrapMode.WordSmart, Modulate=cyan,
            Text=$"CURRENT FORM   /   {j.HollowTitle}\n{j.HollowFormEffect(stage)}\n{HollowReleaseHelp}\n"+
                (j.MutationSlots==0 ? "Mutation slots unlock at Menos Grande." :
                 $"Mutations   {j.EquippedMutations}/{j.MutationSlots}   ·   Customize your unlocked slots.") };
        if(j.MutationSlots>0)
            Button(list,$"Mutations   /   {j.EquippedMutations}/{j.MutationSlots}",OpenHollowMutations);
        list.AddChild(current);
        Button(list, "Return", Close);
    }

    void OpenHollowMutations()
    {
        if(duel||Form!=3||j.OpeningActive||j.MutationSlots==0)return;
        bool fighting=HollowMasteryBusy();
        var list=LedgerShell("HollowMutationLoadout",j.HollowTitle+"   /   Mutations",
            $"Slots   {j.EquippedMutations}/{j.MutationSlots}   ·   "+
            (fighting?"Finish combat and release before changing mutations.":"Equip and remove freely outside combat."),out var surface);
        var current=LedgerCard(list,"CURRENT FORM + EQUIPPED MUTATIONS","f4c574",Motif.Bone,"HollowMutationTotals");
        // Raw 100 makes the existing integer damage multiplier a clear
        // percentage. These are only this component, not a DPS prediction.
        int basic=j.MutatedDamage(100,0)-100,arts=j.MutatedDamage(100,1)-100;
        int hp=j.MutationRecovery(0,3,false,false).Health,sp=j.MutationRecovery(0,1,true,false).Spirit;
        LedgerText(current,$"Basic damage +{basic}%   ·   Damaging core arts +{arts}%",21,"fff4df").Name="HollowMutationDamage";
        LedgerText(current,$"Basic finisher +{hp} HP   ·   Air strike / counter +{sp} SP",16,"89dfd4").Name="HollowMutationRecovery";
        LedgerText(current,"This is only the Hollow-specific multiplier, not total hit damage. Stats, release and target still matter; school techniques do not gain this multiplier.",14,"b9c9dc");
        LedgerProgress(current,"HollowMutationSlots",j.EquippedMutations,j.MutationSlots,new Color("f4c574"));

        if(LastInstinctRequested)InstinctRow(list);
        var grid=LedgerColumns(list,surface);grid.Name="HollowMutationGrid";
        foreach(var mutation in Enum.GetValues<HollowMutation>())
        {
            string name=mutation switch
            {
                HollowMutation.Talons=>"Serrated talons",
                HollowMutation.Glands=>"Venom glands",
                HollowMutation.Marrow=>"Living marrow",
                _=>"Siphon"
            };
            string effect=mutation switch
            {
                HollowMutation.Talons=>$"+{Journey.TalonDamageBonus}% basic damage",
                HollowMutation.Glands=>$"Damaging core arts +{Journey.GlandDamageBonus}%",
                HollowMutation.Marrow=>$"Basic finishers and counters restore {Journey.MarrowHealth} HP",
                _=>$"Basic air strikes and counters restore {Journey.SiphonSpirit} SP"
            };
            bool active=j.HasMutation(mutation),full=!active&&j.EquippedMutations>=j.MutationSlots;
            string color=active?"f4c574":"89dfd4";
            var card=LedgerCard(grid,active?"EQUIPPED":full?"SLOTS FULL":"AVAILABLE",color,
                mutation switch {HollowMutation.Talons=>Motif.Fang,HollowMutation.Glands=>Motif.Tide,
                    HollowMutation.Marrow=>Motif.Bone,_=>Motif.Wing},"HollowMutation"+mutation);
            LedgerText(card,name,22,"fff4df");
            LedgerText(card,effect,16,"d8e4ee").Name="HollowMutationEffect"+mutation;
            if(full)LedgerText(card,"Remove another mutation first.",14,"b9c9dc");
            Button(card,active?"Remove "+name:full?"Slots full":"Equip "+name,()=>{
                if(HollowMasteryBusy()||!j.ToggleMutation(mutation))return;
                ApplyHollowForm();
                SaveJourney();
                OpenHollowMutations();
            });
            var button=card.GetChild<Button>(-1);button.Name="HollowMutationAction"+mutation;
            button.Disabled=fighting||full;
        }
        Button(list,"Back to evolution   /   M",OpenHollowEvolution);
        Button(list,"Return to the hunt",Close);
    }

    // Joint-local growths follow the existing animation rig, including gliding and air attacks.
    // Collision, hit range, movement and save independent outfit choices remain unchanged.
    bool SmallHollow => !duel && Form == 3 && j.HollowEvolutionStage == 0;
    void ApplyHollowForm()
    {
        instinctPair=null;
        bool oldMenosV4=player.MenosV4Concealed;
        // Restore exact original owner visibility before any mutation refit,
        // transition, or missing-art fallback. Preserve default queue behavior.
        player.RestoreMenosV4Concealment();
        if (IsInstanceValid(hollowCrest))
        {
            hollowCrest!.QueueFree();
            if(oldMenosV4)hollowCrest.GetParent()?.RemoveChild(hollowCrest);
        }
        if (IsInstanceValid(hollowMask))
        {
            hollowMask!.QueueFree();
            if(oldMenosV4)hollowMask.GetParent()?.RemoveChild(hollowMask);
        }
        hollowCrest = hollowMask = null;
        player.Root.Scale = Vector3.One;
        player.SetMenosBaseSilhouette(!duel && Form==3 && j.HollowEvolutionStage==3);
        if (duel || Form != 3) return;
        int stage = j.HollowEvolutionStage;
        var dimensions = j.HollowFormScale;
        player.Root.Scale = new Vector3(dimensions.Width, dimensions.Height, dimensions.Depth);
        hollowCrest = new Node3D { Name = "HollowCrest" };
        player.Rig.UpperBodyPivot.AddChild(hollowCrest);
        hollowMask = new Node3D { Name = "HollowMaskEvolution" };
        player.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot").AddChild(hollowMask);
        HollowInkCarapace.Fit(hollowCrest, hollowMask, stage,
            new Color(Look.Bone[CurrentLook.Skin]), SpiritTone,
            j.EquippedMutations, j.HasMutation(HollowMutation.Talons),player);
    }
}
