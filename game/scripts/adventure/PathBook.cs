using Godot;

namespace Adventure;

public partial class Expedition
{
    bool PathBusy() => Released || MovementCombat || foes.Exists(f=>f!=practice && f.Hp>0 && Engaged(f));

    void FirstSchool()
    {
        if(duel||j.Route==0||j.OpeningActive||!j.ReleaseUnlocked)return;
        var choices=new List<int>();
        if(j.PinIndex>=0 && j.PinnedSchool is {} pin && j.CanStudy(pin))choices.Add(j.PinIndex);
        foreach(int index in j.FirstSchools)
            if(!choices.Contains(index))choices.Add(index);

        var list=LedgerShell("FirstSchoolChoice",j.FirstRelease+"   /   Choose a style",
            $"Your first release opens {j.SchoolsAt(0)} schools. You can switch for free with G outside combat; your story choices remain.",out var surface);
        LedgerText(list,$"Charge V with live hits. Use the opener, then its release finale within {SchoolSequence.Window:0} seconds. The conditions below earn extra finale damage.",16,"d8e4ee");
        if(PathBusy())LedgerText(list,"Finish combat and release before equipping. You can still compare schools.",15,"f4c574");
        var grid=LedgerColumns(list,surface);grid.Name="FirstSchoolGrid";
        void Fit()=>grid.Columns=surface.Size.X>=1200 && choices.Count==3?3:surface.Size.X>=1000?2:1;
        surface.Resized+=Fit;Fit();

        void Offer(int index)
        {
            var school=j.Schools[index];
            bool pinned=index==j.PinIndex;
            string color=pinned?"f4c574":"89dfd4";
            var card=LedgerCard(grid,(pinned?"PINNED   /   ":"")+Journey.PlayStyle(school.Pattern).ToUpperInvariant(),
                color,school.Motif,"FirstSchoolCard"+index);
            LedgerText(card,school.Title,22,"fff4df").Name="FirstSchoolTitle"+index;
            var stat=LedgerText(card,$"{school.Stat}   ·   +{j.Stats.Bonus(school.Stat)}% in release",16,color);
            stat.Name="FirstSchoolStat"+index;
            void Move(string caption,int id,Technique move)
            {
                var art=move.AtHealth(j.BaseHp);
                LedgerText(card,caption+"   /   "+art.Name,17,"fff4df").Name=$"FirstSchoolMove{index}_{id}";
                LedgerText(card,art.AreaGuide(school.Play.AreaFor(id)),15,"b9c9dc").Name=$"FirstSchoolDetail{index}_{id}";
            }
            Move("Opener",11,school.Starter);
            Move("V finale",12,school.Finale);
            LedgerText(card,$"QUALIFIED PAIR   /   +{school.Bonus}% FINALE",14,color);
            LedgerText(card,school.Condition,16,"fff4df").Name="FirstSchoolCondition"+index;
            var payoff=school.Payoff.Describe(j.Route);
            if(payoff.Length>0)LedgerText(card,payoff,15,"89dfd4").Name="FirstSchoolPayoff"+index;
            card.AddChild(new Control{SizeFlagsVertical=Control.SizeFlags.ExpandFill});
            Button(card,!j.CanStudy(school)?"View requirements":PathBusy()?"View school / finish combat to equip":
                (pinned?"Pinned":Journey.PlayStyle(school.Pattern))+"   /   Equip",()=>{
                if(PathBusy() || !j.Study(index)){OpenPath(index);return;}
                Close();
                ClearSetup();
                Progress($"{school.Title}    /    V   →   {j.KeyForArt(11)}   →   {j.KeyForArt(12)}    ·    {school.Condition}");
            });
            card.GetChild<Button>(-1).Name="FirstSchoolEquip"+index;
        }
        foreach(int index in choices)Offer(index);
        LedgerText(list,"Your first qualified solo pair on a live foe earns "+(j.Level<100?$"{Journey.ProofXp} XP + ":"")+
            $"{Journey.ProofCoins} coins per school. No school choice is required to continue your story.",15,"b9c9dc");
        Button(list,"Compare all schools & practice   /   G",()=>OpenPath(j.PinIndex>=0?j.PinIndex:j.FirstSchools[0]));
        Button(list,"Keep "+j.ReleaseTitle,Close);
    }

    void ShowPathHud(bool main)
    {
        if(j.Route==0)return;
        hud.Stakes=main?j.Stakes:"";
        hud.Reward=main?j.NextReward:"";
        hud.BuildHint=j.Available>0 ? $"G   My path   ·   {j.Available} focus to spend" :
            $"G   My path   /   {Journey.ArsenalTitle(j.Route)}";
        if(hud.TrainingHint.Length>0)return;
        hud.TrainingHint=j.PinnedSchool is {} pin?
            (j.CanStudy(pin) && !j.OpeningActive?"Ready   ·   ":"Goal   ·   ")+pin.Title:
            j.OpeningActive ? $"Try {j.Schools.Length} styles   ·   Mirror Lake" :
            j.TrainingAvailable>0?$"B   ·   {j.TrainingAvailable} training available":
            j.ReleaseUnlocked && j.ActiveSchool==null ? "Choose a school   ·   G" :
            j.ActiveSchool is {} s ? $"{s.Title}   /   {s.Stat} +{j.Stats.Bonus(s.Stat)}%" : "";
    }

    void OpenPath(int? school=null)
    {
        if(duel || inDojo)return;
        if(j.Route==0){OpenJourneys();return;}
        Close();
        Input.MouseMode=Input.MouseModeEnum.Visible;
        var book=new PathBook();
        panel=book;
        menus.AddChild(book);
        // Keep a route back to the story while a map pin or form quest owns
        // the HUD. The journal still shows the currently tracked objective.
        var step=hud.Tracked??new StoryGuide(hud.QuestTitle,hud.Objective);
        string heading=step.Total>1 && j.Opening!=OpeningStep.Ambush?step.Title:hud.QuestTitle;
        string instruction=hud.Objective+(hud.Bearing.Length>0?"   ·   "+hud.Bearing:"");
        if(hud.Stakes.Length==0 && !j.OpeningActive)
        {
            var main=j.GuideStep(Guest);
            heading=main.Title;
            instruction=main.Instruction;
        }
        bool read=!j.OpeningActive && CanReadInField;
        bool resume=!HasFieldActivity && !j.OpeningActive && hud.Stakes.Length==0 && step.Target!=StoryTarget.Invader &&
            (townPin!=null || trackingLights || !j.StoryFirst && j.SharedTask is not (PartyTask.Release or PartyTask.Master or PartyTask.Finished));
        void ResumeStory()
        {
            if(!j.StoryFirst){j.ToggleStoryFirst();SaveJourney();}
            townPin=null;
            trackingLights=false;
            Close();
        }
        string caption=resume?"Follow story":read?"Read next chapter":"Journey   /   J";
        book.Open(j,wardrobe.Name,school,heading,instruction,PathBusy,SaveJourney,()=>{
            ClearSetup();
            RefreshSkills();
            life=Math.Min(life,MaxLife);
            SaveJourney();
        },Online || OnlineBusy ? null : TrySchool,resume ? ResumeStory : read ? OpenStory : JourneyOverview,caption,
            j.OpeningActive ? OpeningJournal : OpenCoach,OpenSkills,OpenTraining,Close);
    }
}

internal partial class PathBook : Control
{
    static readonly Color Paper=new("fff5df"), Gold=new("ffce80"), Jade=new("79e4cc"),
        Faint=new("a8bbd1"), Ink=new("0d1522"), PanelInk=new("162439"), Line=new("344660");
    readonly Font serif=new SystemFont{FontNames=["Georgia","Times New Roman"],FontWeight=700};
    readonly Control sheet=new(){Size=new(1120,692)};
    Control page=null!, cards=null!;
    LineEdit? search;
    Journey j=null!;
    Action save=null!,pinSave=null!,close=null!,mission=null!,lessons=null!,skills=null!,builds=null!;
    Func<bool> busy=null!;
    Action<int>? trySchool;
    string player="",objective="",instruction="";
    string missionLabel="";
    bool ready;
    int chosen;
    Discipline? filter;

    internal bool Searching=>IsInstanceValid(search) && search!.HasFocus();
    internal void Open(Journey journey,string name,int? index,string heading,string step,Func<bool> locked,
        Action pin,Action commit,Action<int>? trial,Action journal,string caption,Action coach,Action hotbar,Action training,Action exit)
    {
        j=journey;player=name; objective=heading;instruction=step; busy=locked;save=commit;trySchool=trial;
        mission=journal;missionLabel=caption;lessons=coach;skills=hotbar;builds=training;close=exit;
        pinSave=pin;
        chosen=index??(j.PinIndex>=0?j.PinIndex:j.SchoolIndex>=0?j.SchoolIndex:j.FirstSchools[0]);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var veil=new ColorRect{Color=new("030913ce")};
        AddChild(veil);veil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(sheet);
        void Fit()
        {
            sheet.Scale=Vector2.One*Math.Min(Size.X/1160,Size.Y/730);
            sheet.Position=((Size-sheet.Size*sheet.Scale)/2).Round();
        }
        Resized+=Fit; Fit();
        if(index.HasValue)Arsenal();else Overview();
    }

    static void Fill(Control parent,int x,int y,int w,int h,Color color)
    {
        parent.AddChild(new ColorRect{Position=new(x,y),Size=new(w,h),Color=color,MouseFilter=MouseFilterEnum.Ignore});
    }

    Label Write(Control root,string text,int x,int y,int w,int h,int size,Color color,bool title=false,bool wrap=false)
    {
        Font font=title?serif:ThemeDB.FallbackFont;
        if(!wrap)while(size>12 && font.GetStringSize(text,fontSize:size).X>w)size--;
        var label=new Label{Position=new(x,y),Size=new(w,h),Text=text,Modulate=color,
            VerticalAlignment=VerticalAlignment.Center,MouseFilter=MouseFilterEnum.Ignore,
            TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis,
            AutowrapMode=wrap?TextServer.AutowrapMode.WordSmart:TextServer.AutowrapMode.Off,
            ClipText=true};
        label.AddThemeFontSizeOverride("font_size",size);
        if(title)label.AddThemeFontOverride("font",font);
        root.AddChild(label);
        return label;
    }

    static StyleBoxFlat Skin(Color fill,Color edge)=>new(){BgColor=fill,BorderWidthBottom=2,BorderColor=edge};
    Button Act(Control root,string text,int x,int y,int w,int h,Action click,bool primary=false,bool disabled=false)
    {
        var b=new Button{Position=new(x,y),Size=new(w,h),Text=text,Disabled=disabled,ClipText=true,
            FocusMode=FocusModeEnum.None,MouseDefaultCursorShape=disabled?CursorShape.Arrow:CursorShape.PointingHand};
        Color bg=primary?Gold:new("233650");
        b.AddThemeStyleboxOverride("normal",Skin(bg,primary?new("bc8246"):Line.Lightened(.13f)));
        b.AddThemeStyleboxOverride("hover",Skin(bg.Lightened(.12f),primary?Paper:Jade));
        b.AddThemeStyleboxOverride("pressed",Skin(bg.Darkened(.12f),Paper));
        b.AddThemeStyleboxOverride("disabled",Skin(PanelInk.Darkened(.25f),Line));
        foreach(string state in new[]{"font_color","font_hover_color","font_pressed_color"})
            b.AddThemeColorOverride(state,primary?Ink:Paper);
        b.AddThemeColorOverride("font_disabled_color",Faint);
        b.AddThemeFontSizeOverride("font_size",w<=44?20:16);
        b.Pressed+=click;
        root.AddChild(b);
        return b;
    }

    void Head(bool browsing)
    {
        if(IsInstanceValid(page)){page.Hide();page.QueueFree();}
        page=new Control{Size=sheet.Size};sheet.AddChild(page);
        Fill(page,0,0,1120,692,Ink);
        Fill(page,0,0,1120,3,Gold);
        Write(page,$"{Journey.RouteName(j.Route).ToUpperInvariant()}     /     LEVEL {j.Level}",32,16,360,22,14,Gold);
        Write(page,player,31,36,373,43,29,Paper,true);
        Act(page,"My path",437,24,146,44,Overview,!browsing);
        Act(page,$"{Journey.ArsenalTitle(j.Route)}   ·   {j.Schools.Length}",595,24,259,44,Arsenal,browsing);
        Act(page,"Esc    Return to field",866,24,222,44,close);
        Fill(page,32,87,1056,1,Line);
    }

    void Overview()
    {
        Head(false);
        bool locked=busy();
        Fill(page,32,108,512,221,PanelInk);
        Fill(page,32,108,3,221,Gold);
        Write(page,j.ChapterHeading.ToUpperInvariant(),54,121,465,23,14,Gold);
        Write(page,j.Stakes,54,146,465,56,18,Paper,true,true);
        Fill(page,54,212,465,1,Line);
        Write(page,objective,54,219,465,27,17,Jade);
        Write(page,instruction.Replace('\n',' '),54,247,465,46,16,Paper,wrap:true);
        Write(page,j.NextReward,54,295,465,25,15,Gold);

        // Show exactly which guardian opens each tier, including the next realm.
        Write(page,"THE CROSSINGS",33,345,240,24,14,Gold);
        Write(page,"New schools",425,345,117,24,14,Faint);
        for(int n=0;n<3;n++)
        {
            int y=376+37*n;
            var color=n<j.Cleared?Jade:n==j.Cleared?Gold:Faint;
            if(n<2)Fill(page,47,y+16,2,37,Line);
            int id=n;
            var marker=new Control{Position=new(48,y+16),MouseFilter=MouseFilterEnum.Ignore};
            page.AddChild(marker);
            marker.Draw+=()=>{
                marker.DrawCircle(Vector2.Zero,7,color);
                if(id>=j.Cleared)marker.DrawCircle(Vector2.Zero,4,Ink);
            };
            Write(page,Journey.GuardianAt(n),69,y,171,30,17,color);
            Write(page,Journey.RealmLabel(n),246,y,164,30,15,Faint);
            Write(page,$"+{j.SchoolsAt(n+1)}"+(n<j.Cleared?"    ✓":""),448,y,84,30,16,color);
        }
        Fill(page,32,503,512,89,PanelInk);
        var school=j.PinnedSchool??j.ActiveSchool;
        var accent=school!=null?Tone(school.Motif):Jade;
        Emblem(page,78,547,30,school?.Motif??Motif.Bell,accent);
        string caption=j.PinnedSchool!=null ? "PINNED GOAL"+(j.ActiveSchool is {} equipped?"   /   Using "+equipped.Title:"") :
            j.ActiveSchool!=null?"EQUIPPED":Journey.ArsenalTitle(j.Route).ToUpperInvariant();
        Write(page,caption,126,509,383,20,13,accent);
        Write(page,school?.Title??$"Try {j.Schools.Length} schools at Mirror Lake",126,529,395,30,21,Paper,true);
        string hint=school==null ? j.ReleaseUnlocked ? $"{j.FirstRelease} earned. Equip a school for free in Karakura." : $"Earn {j.FirstRelease} to open your first {j.SchoolsAt(0)} choices." :
            j.PinnedSchool!=null ? j.SchoolRequirement(school) : $"{school.Stat}  +{j.Stats.Bonus(school.Stat)}%   ·   {school.Condition}";
        Write(page,hint,126,559,395,23,15,Faint);
        Act(page,"Explore "+Journey.ArsenalTitle(j.Route),32,606,269,47,Arsenal,true);
        Act(page,missionLabel,313,606,231,47,mission);

        Fill(page,566,108,522,113,PanelInk);
        Write(page,"POWER    "+j.Power+"      /      HP    "+j.MaxHp,588,122,272,25,16,Paper);
        Write(page,j.Level>=100?"MAX LEVEL":$"{j.Xp}  /  {j.NextXp}  XP",905,122,162,25,16,Jade);
        Fill(page,588,157,476,5,Line);
        Fill(page,588,157,j.Level>=100?476:(int)(476f*j.Xp/j.NextXp),5,Jade);
        Write(page,j.LevelReward,588,174,476,32,17,Gold);

        Write(page,$"Build {(j.UsingB?"B":"A")}    /    {j.Available} focus left",567,239,505,37,24,Paper,true);
        Write(page,"+6% damage per point. Spend two to unlock the perk.",568,279,515,24,16,Faint);
        var preferred=school?.Stat??j.ReleaseStat;
        string[] actions=["Ground strikes","Air strikes","Counters","Core arts"];
        for(int i=0;i<4;i++)
        {
            var d=(Discipline)i;
            int y=316+i*61;
            int pts=j.ActiveBuild[d];
            Fill(page,567,y,521,56,d==preferred?new("1c3342"):PanelInk);
            if(d==preferred)Fill(page,567,y,3,56,Jade);
            Write(page,$"{d}    +{j.Stats.Bonus(d)}%     /     {actions[i]}",583,y+2,343,25,16,d==preferred?Jade:Paper);
            Write(page,(pts>=2?"✓   ":"2   ·   ")+j.FocusPerk(d),583,y+26,344,24,14,pts>=2?Gold:Faint);
            void Change(int amount)
            {
                if(!busy() && j.ShiftFocus(d,amount))save();
                Overview();
            }
            Act(page,"−",935,y+8,40,40,()=>Change(-1),disabled:locked||pts==0);
            Write(page,$"{pts} / 3",984,y+8,48,40,16,Paper);
            Act(page,"+",1036,y+8,40,40,()=>Change(1),disabled:locked||pts==Build.Limit||j.Available==0);
        }
        Write(page,locked?"End combat and release to change your build.":
            $"{preferred} powers {(j.PinnedSchool!=null?"your pinned school":"your release")}. Changes save instantly. Refunds are free.",567,560,521,34,15,locked?Gold:Jade);
        if(j.OpeningActive)
        {
            Act(page,"Mission & checkpoint",567,606,232,47,lessons);
            Write(page,"Karakura opens hotbar editing and a second build.",818,602,270,54,15,Faint,wrap:true);
        }
        else
        {
            Act(page,"Hotbar   /   F1",567,606,151,47,skills);
            Act(page,j.TrainingAvailable>0?$"B   ·   {j.TrainingAvailable} training":"Builds   /   B",729,606,177,47,builds);
            Act(page,"Coach",917,606,171,47,lessons);
        }
    }

    static Color Tone(Motif motif)=>motif switch
    {
        Motif.Flame or Motif.Fang=>new("ff9b76"),
        Motif.Petal or Motif.Thorn=>new("f3a1c8"),
        Motif.Tide or Motif.Frost or Motif.Wing=>new("8fdcff"),
        Motif.Rift or Motif.Shadow or Motif.Storm=>new("c4aeff"),
        Motif.Star or Motif.Bell or Motif.Bone=>Gold,
        _=>Jade
    };

    static void Emblem(Control root,int x,int y,int r,Motif motif,Color color)
    {
        var art=new Control{Position=new(x,y),MouseFilter=MouseFilterEnum.Ignore};
        root.AddChild(art);
        art.Draw+=()=>{
            art.DrawCircle(Vector2.Zero,r,new Color(color,.07f));
            art.DrawCircle(Vector2.Zero,r,new Color(color,.45f),false,1,true);
            for(int i=0;i<4;i++)
            {
                float a=i*Mathf.Pi/2;
                art.DrawArc(Vector2.Zero,r*.88f,a+.16f,a+1.4f,28,color,1.4f,true);
                art.DrawCircle(Vector2.FromAngle(a)*r*.88f,r*.046f,color);
            }
            SchoolGlyph.Draw(art,Vector2.Zero,r*.63f,motif,color);
        };
    }
}
