using Godot;

namespace Adventure;

public partial class Expedition
{
    void JourneyOverview()
    {
        var list=Menu("Journey",j.ChapterHeading);
        panel!.Name="JourneyOverview";
        var info=new HBoxContainer();
        info.AddThemeConstantOverride("separation",12);
        list.AddChild(info);
        var face=new SoulIcon();
        info.AddChild(face);
        var portrait=SoulIcon.Badge(face.Render(Form,CurrentLook),58,SpiritTone);
        portrait.CustomMinimumSize=portrait.Size;
        portrait.SizeFlagsVertical=Control.SizeFlags.ShrinkCenter;
        info.AddChild(portrait);
        var identity=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        info.AddChild(identity);
        Copy(identity,wardrobe.Name+"   /   Lv "+j.Level,19,"fff0d2");
        string path=Form==3 ? j.HollowTitle : Journey.RouteName(j.Route);
        Copy(identity,$"{path}    ·    {(j.OpeningActive?j.OpeningPlace:j.RealmName)}    ·    {j.Coins} coins",15,"becfe0");

        static void Copy(VBoxContainer box,string text,int size,string color)
        {
            var label=new Label{Text=text,Modulate=new Color(color),AutowrapMode=TextServer.AutowrapMode.WordSmart};
            label.AddThemeFontSizeOverride("font_size",size);
            label.AddThemeConstantOverride("line_spacing",3);
            box.AddChild(label);
        }
        VBoxContainer Section(string caption,string title,string body,string color)
        {
            var frame=new PanelContainer();
            frame.AddThemeStyleboxOverride("panel",new StyleBoxFlat{
                BgColor=new Color("192638"),BorderColor=new Color(color),BorderWidthLeft=3,
                ContentMarginLeft=17,ContentMarginRight=16,ContentMarginTop=13,ContentMarginBottom=14});
            list.AddChild(frame);
            var section=new VBoxContainer();
            section.AddThemeConstantOverride("separation",5);
            frame.AddChild(section);
            Copy(section,caption,13,color);
            Copy(section,title,20,"fff4df");
            Copy(section,body,16,"d8e4ee");
            return section;
        }

        // Activities replace the story objective on the HUD. Use exactly that
        // resolved objective, including co-op targets and current key bindings.
        var step=hud.Tracked;
        string counter=step is {} task ? $"     {task.Done} / {task.Total}" : "";
        var current=Section("ACTIVE OBJECTIVE"+counter,hud.QuestTitle,hud.Objective,"f4c574");
        if(hud.Bearing.Length>0)Copy(current,hud.Bearing,16,"9de9da");
        Button(list,"My path   ·   "+Journey.ArsenalTitle(j.Route)+" & focus   /   G",()=>OpenPath());
        var unlock=j.NextUnlock();
        var next=Section(unlock.Complete ? "ADVENTURE" : "NEXT UNLOCK",
            unlock.Title,unlock.Requirement,"89dfd4");
        if(j.ReleaseUnlocked)
            Copy(next,$"V   {(Released?ReleaseVisual.Label(CurrentVisual.At(ReleaseAge)):j.ReleaseTitle)}    ·    "+(Released ? "Active" : release.Charge>=100 ? "Ready" :
                $"Charge with live hits   {release.Charge}%"),15,"9de9da");
        if(j.ReleasePath.Length>0)Copy(next,j.ReleasePath,15,"f4d49f");

        if(j.OpeningActive)
        {
            Button(list,"Face the objective",()=>{Close();FaceOpeningTarget();});
            Button(list,"Mission details & checkpoint",OpeningJournal);
        }
        else
        {
            if(j.StoryChapter<Journey.StoryLength)
                Button(list,j.StoryFirst?"Show optional form goals on HUD":"Prioritize the story over optional form goals",()=>{
                    j.ToggleStoryFirst();
                    SaveJourney();
                    Close();
                });
            if(j.ShikaiUnlocked && !j.BankaiUnlocked)
                Button(list,(j.BankaiQuestStarted?"Bankai quest":"Begin Bankai quest")+"   /   "+Journey.BankaiQuestName,BankaiQuest);
            if(j.CanSurvey && !j.VollstandigUnlocked)
                Button(list,j.SurveyForm+"   /   "+j.SurveyTitle,QuincyQuest);
            if(Form==5 && !j.SegundaEtapa)
                Button(list,(j.ResurreccionUnlocked?"Segunda Etapa":"Resurrección")+"   /   "+j.ArrancarQuestTitle,ArrancarQuest);
            if(Form==3 && !j.HollowEvolutionComplete)Button(list,"Evolution   ·   M   /   "+j.HollowQuestName,OpenMastery);
            AddPlatformJournal(list);
            AddEchoJournal(list);
            Button(list,j.StoryReady ? j.StoryLabel : "Story & chapter history",OpenStory);
            AddLocalStory(list);
            if(j.Cleared==3)Button(list,$"Contracts   ·   Lv {j.ContractTier}   /   F2",OpenContracts);
            Button(list,"Map, skills & activities",JournalTools);
        }
        Button(list,"Resume   ·   J",Close);
    }
}
