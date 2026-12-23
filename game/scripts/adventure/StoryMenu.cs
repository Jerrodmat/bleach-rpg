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
        var list = Menu(scene.Title,$"{Journey.RouteName(j.Route)}    /    Chapter {page+1} of {Journey.StoryLength}");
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
            Say(list,"Your choice stays with this journey.    /    " + reward,"f1c883",15);
            if(page==0 && j.OpeningActive)Say(list,"Your first passive equips now. Switch it in F1 after the crossing.", "75e2d3",15);
            Button(list,scene.First,() => Answer(false));
            void Outcome(bool second)
            {
                var perk=Passive.Book[(int)(page==0 ? second?Talent.Edge:Talent.Mercy : second?Talent.Patrol:Talent.Archive)];
                Say(list,j.StoryConsequence(page,second)+$"\n{perk.Name}   /   {perk.Effect}","bdcfe4",15);
            }
            Outcome(false);
            Button(list,scene.Second,() => Answer(true));
            Outcome(true);
        }
        else Button(list,(page == Journey.StoryLength-1 ? "Finish" : "Continue") + "   /   " + reward,() => Answer(false));
        Button(list,j.OpeningActive?"Later   /   E at the "+j.OpeningRelic:"Later   /   J to return",Close);
    }
}
