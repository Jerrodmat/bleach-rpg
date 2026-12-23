using Godot;

namespace Adventure;

public partial class Expedition
{
    void OpenStory()
    {
        if (duel || j.Route == 0) return;
        if (j.StoryReady) { StoryPage(j.StoryChapter); return; }
        var title = j.StoryChapter == Journey.StoryLength ? "Story complete" : $"Next chapter   /   {j.StoryChapter+1}";
        var list = Menu($"{Journey.RouteName(j.Route)}   /   Story",title + "\n" +
            (j.StoryGoal.Length > 0 ? j.StoryGoal : "The crossing bell rings again. Revisit the choices you made along the way."));
        AddPlatformJournal(list);
        if (j.Awakened && !j.OriginComplete)
            Button(list, Journey.TrialName(j.Route) + "   /   Trial details", () => OriginJournal(OpenStory));
        else if (j.Awakened && !j.StoryMastery && (j.StoryChapter == 4 || j.StoryChapter == 2 && j.SecondAnswer(0)))
            Button(list,MasteryName + "   /   M",OpenMastery);
        if (j.StoryChapter == 3 && j.SecondAnswer(2) && j.RiftWins == 0)
            Button(list,"Factions   /   T",OpenFactions);
        for (int n = 0; n < j.StoryChapter; n++)
        {
            int page = n;
            Button(list,$"Read again    /    {page+1}   ·   {j.SceneAt(page).Title}",() => StoryPage(page));
        }
        Button(list,"Return to the field",Close);
    }

    void StoryPage(int page)
    {
        var scene = j.SceneAt(page);
        bool replay = page < j.StoryChapter;
        var gift = j.GiftAt(page);
        string chapter=$"{Journey.RouteName(j.Route)}    /    Chapter {page+1} of {Journey.StoryLength}";
        ColorRect? choiceSurface=null;
        VBoxContainer list;
        if(!replay && scene.First.Length>0)
        {
            list=LedgerShell("StoryChoice",scene.Title,chapter,out var surface);
            choiceSurface=surface;
        }
        else list=Menu(scene.Title,chapter);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation",16);
        list.AddChild(row);
        var face = new SoulIcon();
        row.AddChild(face);
        var look = j.Route == 1 ? new Look(13,5,3,0,2,0,6,2,7,6,3,true,Look.Lean) :
            Look.Portrait(j.Route, j.Route is 4 or 5).Style;
        var badge = SoulIcon.Badge(face.Render(j.Route,look),84,look.AuraColor);
        badge.CustomMinimumSize = Vector2.One * 84;
        badge.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(badge);
        var words = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        words.AddThemeConstantOverride("separation",6);
        row.AddChild(words);
        static void Say(VBoxContainer box, string text, string color, int size)
        {
            var label = new Label { Text=text, Modulate=new Color(color), AutowrapMode=TextServer.AutowrapMode.WordSmart };
            label.AddThemeFontSizeOverride("font_size",size);
            label.AddThemeConstantOverride("line_spacing",3);
            box.AddChild(label);
        }
        Say(words,scene.Speaker,"75e2d3",17);
        Say(words,"“"+scene.Line+"”","fff4da",18);
        if (replay)
        {
            if (scene.First.Length > 0)
                Say(list,"You   /   "+(j.SecondAnswer(page) ? scene.Second : scene.First),"f1c883",17);
            Button(list,"Back to story",OpenStory);
            return;
        }

        void Answer(bool second)
        {
            var result = j.ReadStory(page,second);
            if (result.Length == 0) return;
            if(page==0 && j.OpeningActive && j.ActiveTalent==Talent.None)
                j.EquipTalent(second?Talent.Edge:Talent.Mercy);
            Close();
            Progress(result);
            if (j.StoryReady) OpenStory();
            else if(page==1 && !Online && j.ReleaseUnlocked && j.ActiveSchool==null)
                FirstSchool();
        }

        var reward = gift.Xp > 0 ? $"+{gift.Xp} XP   ·   +{gift.Coins} coins" : $"+{gift.Coins} coins";
        if (scene.First.Length > 0)
        {
            LedgerText(list,"Either answer   ·   "+reward+"   /   Your story choice stays with this journey.",16,"f1c883").Name="StoryChoiceReward";
            bool autoEquip=page==0 && j.OpeningActive && j.ActiveTalent==Talent.None;
            LedgerText(list,autoEquip?"This first passive equips with your answer. Switch it in F1 after the crossing.":
                !j.Awakened && !j.OpeningActive?"Your chosen passive becomes available after awakening; equip it in F1.":
                "Your chosen passive becomes available in F1. Your current passive stays equipped.",15,"89dfd4").Name="StoryChoicePassiveRule";
            LedgerText(list,$"One optional passive at a time; its qualifying live-combat effect can trigger once every {PassiveTracker.Delay:0} s.",14,"b9c9dc");
            var grid=LedgerColumns(list,choiceSurface!);grid.Name="StoryChoiceGrid";
            void Offer(bool second)
            {
                int id=second?1:0;
                var talent=page==0?second?Talent.Edge:Talent.Mercy:second?Talent.Patrol:Talent.Archive;
                var perk=Passive.Book[(int)talent];
                string color=second?"89dfd4":"f4c574";
                string branch=page==0?second?"MASTERY":"PAPER TRAIL":second?"PATROL":"COURIER";
                var card=LedgerCard(grid,$"{(second?"II":"I")}   /   {branch}",color,
                    second?Motif.Star:Motif.Bell,"StoryChoiceCard"+id);
                LedgerText(card,second?scene.Second:scene.First,22,"fff4df");
                LedgerText(card,"YOUR NEXT PATH",13,color);
                LedgerText(card,j.StoryConsequence(page,second),16,"d8e4ee").Name="StoryConsequence"+id;
                LedgerText(card,"PASSIVE   /   "+perk.Name,18,color).Name="StoryPassive"+id;
                LedgerText(card,perk.Effect,16,"fff4df").Name="StoryPassiveEffect"+id;
                if(talent==Talent.Patrol&&!j.Unlocked(4))
                    LedgerText(card,"The effect can trigger once your fourth core art unlocks at level 6.",14,"b9c9dc");
                if(page==0 && j.Opening==OpeningStep.Echo)
                {
                    // The actual future ambush uses exactly this constructor
                    // and fixed opening art keys; the optional reward is equal.
                    int art=new RelicDrain(second).BreakArt;
                    LedgerText(card,"OPTIONAL RELIC RESCUE   /   +"+RelicDrain.Prize+" coins",13,color);
                    LedgerText(card,$"Break its drain within {RelicDrain.Window:0.#} s: {art}   {Journey.ArtName(j.Route,art-1)}"+
                        (art==2?" within 6 m":" on target")+", or a basic combo finisher or counter.",15,"d8e4ee").Name="StoryRescue"+id;
                }
                card.AddChild(new Control{SizeFlagsVertical=Control.SizeFlags.ExpandFill});
                Button(card,second?scene.Second:scene.First,()=>Answer(second));
                card.GetChild<Button>(-1).Name="StoryAnswer"+id;
            }
            Offer(false);Offer(true);
        }
        else Button(list,(page == Journey.StoryLength-1 ? "Finish" : "Continue") + "   /   " + reward,() => Answer(false));
        Button(list,j.OpeningActive?"Later   /   E at the "+j.OpeningRelic:"Later   /   J to return",Close);
    }
}
