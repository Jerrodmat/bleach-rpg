using System;
using System.Linq;
using Godot;

namespace Adventure;

internal sealed partial class SkillBook : Control
{
    static readonly Color Ink=new("101926"), Tile=new("1b293b"), Edge=new("3a4b63"),
        Paper=new("f8f5e9"), Gold=new("f4ca82"), Muted=new("b3c4d9");
    readonly Font heading=new SystemFont{ FontNames=["Georgia","Times New Roman"],FontWeight=700 };
    readonly Control sheet=new(){ Size=new(1120,678) };
    readonly Button[] slots=new Button[Journey.BarSize], choices=new Button[Journey.SkillCount+1];
    Label title=null!, detail=null!, hint=null!, message=null!, current=null!, collection=null!;
    Button remove=null!, companion=null!;
    int[] layout=[];
    int selected;
    CoreArtDiscoveries? coreDiscoveries;
    Color tint;
    Journey j=null!;
    Func<bool> busy=null!;
    Func<int,string> roost=null!, petName=null!;
    Func<int,bool> routeToRoost=null!;
    Func<Talent,bool> routeToCourier=null!;
    Action save=null!, exit=null!;

    static StyleBoxFlat Skin(Color fill,Color line) => new(){BgColor=fill,BorderColor=line,BorderWidthBottom=2};
    Label Copy(string value,int x,int y,int w,int h,int size,Color color,bool display=false)
    {
        var label=new Label{Position=new(x,y),Size=new(w,h),Text=value,Modulate=color,
            VerticalAlignment=VerticalAlignment.Center,AutowrapMode=TextServer.AutowrapMode.WordSmart,
            MouseFilter=MouseFilterEnum.Ignore};
        label.AddThemeFontSizeOverride("font_size",size);
        if(display)label.AddThemeFontOverride("font",heading);
        (library??sheet).AddChild(label);
        return label;
    }

    Button Add(string caption,int x,int y,int w,int h,Action action,int size=16)
    {
        var b=new Button{Text=caption,Position=new(x,y),Size=new(w,h),MouseDefaultCursorShape=CursorShape.PointingHand,
            ClipText=true,FocusMode=FocusModeEnum.None};
        b.AddThemeFontSizeOverride("font_size",size);
        b.AddThemeStyleboxOverride("normal",Skin(Tile,Edge));
        b.AddThemeStyleboxOverride("hover",Skin(Tile.Lightened(.1f),tint));
        b.AddThemeStyleboxOverride("pressed",Skin(Ink,Gold));
        b.AddThemeStyleboxOverride("disabled",Skin(Ink,Edge));
        b.Pressed+=action;
        (library??sheet).AddChild(b);
        return b;
    }

    public void Open(Journey journey,Color tone,Func<bool> locked,Action commit,
        Func<int,string> location,Func<int,string> spirit,Func<int,bool> trackRoost,Func<Talent,bool> trackCourier,
        Action arts,Action builds,Action close,int? selectedCore=null)
    {
        j=journey; busy=locked; save=commit; exit=close; roost=location; petName=spirit;routeToRoost=trackRoost;routeToCourier=trackCourier;
        tint=tone.Lightened(.45f);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        sheet.Name="SkillHotbarSheet";
        var mask=new ColorRect{Color=new("040a14dd")};
        AddChild(mask);mask.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(sheet);
        sheet.AddChild(new ColorRect{Color=Ink,Size=sheet.Size});
        sheet.AddChild(new ColorRect{Color=tint,Size=new(1120,3)});
        void Fit()
        {
            sheet.Scale=Vector2.One*Mathf.Min(Size.X/1160,Size.Y/710);
            sheet.Position=(Size-sheet.Size*sheet.Scale)/2;
        }
        Resized+=Fit;Fit();
        Copy($"{Journey.RouteName(j.Route).ToUpperInvariant()}     /     LV {j.Level}",34,17,335,22,14,Gold);
        Copy("Skills & hotbar",32,39,335,44,32,Paper,true);
        current=Copy("",350,19,398,28,17,tint);
        current.Name="ReleaseStageSummary";
        Copy("Each V stage uses its shown stat for strikes and arts.",350,49,398,26,15,Muted);
        Add("Schools & perks",760,27,170,44,()=>Library(0));
        Add("Esc   Return",944,27,142,44,exit);
        for(int i=0;i<slots.Length;i++)
        {
            int n=i;
            var b=slots[i]=Add("",34+106*i,98,98,81,()=>Assign(n));
            b.Draw+=()=>{
                int id=layout[n];
                bool learned=j.LearnedSkill(id);
                b.DrawString(ThemeDB.FallbackFont,new(8,18),Journey.KeyLabel(n),fontSize:15,modulate:Gold);
                if(id!=0)SkillGlyph.Draw(b,new(49,31),21,j.Awakened?j.Route:0,id,learned?tint:Muted.Darkened(.45f),Icon(id));
                else b.DrawString(ThemeDB.FallbackFont,new(0,40),"+",HorizontalAlignment.Center,98,25,Muted);
                string name=id==0?"Empty":!learned?Gate(id):NameOf(id);
                var font=ThemeDB.FallbackFont;
                int size=14;
                while(size>11&&font.GetStringSize(name,fontSize:size).X>95)size--;
                b.DrawString(font,new(0,70),name,HorizontalAlignment.Center,98,size,learned?Paper:Muted);
            };
        }
        collection=Copy("",34,192,538,28,14,Gold);
        int[] order=[1,2,3,4,11,12,13,14,5,6,7,8,9,10];
        for(int i=0;i<order.Length;i++)
        {
            int id=order[i];
            var b=choices[id]=Add("",34+267*(i%2),230+48*(i/2),257,41,()=>Select(id));
            b.Name="SkillChoice"+id;
            if(id is >=5 and <=10)b.TooltipText=NameOf(id);
            b.Draw+=()=>{
                bool learned=j.LearnedSkill(id);
                SkillGlyph.Draw(b,new(24,20),15,j.Route,id,learned?tint:Muted.Darkened(.45f),Icon(id));
                var font=ThemeDB.FallbackFont;
                b.DrawString(font,new(50,26),NameOf(id),HorizontalAlignment.Left,145,16,learned?Paper:Muted);
                int n=Array.IndexOf(layout,id);
                string key=learned?(n<0?"–":Journey.KeyLabel(n)):"Locked";
                b.DrawString(font,new(198,25),key,HorizontalAlignment.Center,52,14,learned?Gold:Muted);
            };
        }
        Add("Reset layout",905,617,181,39,()=>{if(CanEdit()){j.ResetBar(); Commit("Default layout restored.");}});
        Copy("SELECTED SKILL",603,192,470,28,14,Gold);
        title=Copy("",602,227,485,39,27,Paper,true);title.Name="SelectedSkillTitle";
        detail=Copy("",603,271,483,119,17,Paper);
        hint=Copy("",603,397,483,81,16,tint);hint.Name="SelectedSkillHint";
        remove=Add("Unequip",603,518,151,41,ContextAction);remove.Name="SkillContextAction";
        Add("Art mastery",764,518,154,41,arts);
        Add("Training",928,518,158,41,builds);
        message=Copy("",34,578,1052,32,17,Gold);message.Name="SelectedSkillMessage";
        companion=Add("",34,617,355,39,NextSpirit);
        Copy("Select a skill, then press 1–0 or click a slot to swap.",414,617,482,39,16,Muted);
        if(HotbarPairGuide.Enabled)BuildPairGuide();
        Refresh();
        bool schoolRequest=MasterReleaseGuide.Enabled && (selectedCore is 11 or 12) && j.LearnedSkill(selectedCore.Value);
        Select((selectedCore is >=1 and <=4) || schoolRequest ? selectedCore.GetValueOrDefault() : j.ReleaseUnlocked?12:j.Awakened?11:1);
    }

    Motif? Icon(int id)=>id==14?j.ActiveDiscipline?.Motif:j.ActiveSchool?.Motif;
    string NameOf(int id)=>id<=4 ? j.Skill(id) : j.TechniqueName(id);
    string Gate(int id)=>id switch
    {
        2 or 11=>"Awaken",3=>"Level 4",4=>"Level 6",12 when j.Route==5=>"J   ·   Earn Resurrección",12=>"Finish your release trial",
        13=>"Defeat the Tollkeeper",14=>"Schools & perks   /   Techniques",>=5 and <=10=>roost(id-5),_=>""
    };
    static void Highlight(Button b,bool active,Color color)
    {
        b.AddThemeStyleboxOverride("normal",active?Skin(Tile.Lerp(color,.17f),color):Skin(Tile,Edge));
        b.QueueRedraw();
    }
    void Refresh()
    {
        layout=j.EquippedSkills();
        current.Text=j.ReleaseBuildCaption(j.Stats);
        int size=17;
        while(size>12 && ThemeDB.FallbackFont.GetStringSize(current.Text,fontSize:size).X>392)size--;
        current.AddThemeFontSizeOverride("font_size",size);
        int total=Enumerable.Range(1,Journey.SkillCount).Count(j.LearnedSkill);
        collection.Text=$"COLLECTION    /    {total} OF {Journey.SkillCount}        ·        PASSIVE    /    {Passive.Book[(int)j.ActiveTalent].Name}";
        companion.Text=Enumerable.Range(1,3).Any(j.HasCompanion)?
            "Companion   /   "+(j.Companion==0?"Off":petName(j.Companion))+"    ›":"Find a spirit at a roost   ·   Hold Q";
        companion.Disabled=!Enumerable.Range(1,3).Any(j.HasCompanion);
    }
    void Select(int id)
    {
        selected=id;
        title.Text=NameOf(id);
        detail.AddThemeFontSizeOverride("font_size",id==12 && j.ReleaseBuildStages().Split?15:17);
        detail.Text=id>4?j.TechniqueGuide(id):
            $"{10*id} SP   ·   {id switch{1=>2,2=>5,3=>12,_=>16}} s cooldown\n"+
            (id==1&&!j.Awakened?"Fire a bolt at an enemy up to 20 m away. On awakening this becomes "+Journey.ArtName(j.Route,0)+".":ArtsBook.Lesson(j,id));
        int n=Array.IndexOf(layout,id);
        hint.Text=!j.LearnedSkill(id)?"Unlock   /   "+Gate(id):id==14?"Discipline   /   Change in Schools & perks":
            id is 11 or 12 && j.ActiveSchool is {} school?$"{school.Starter.Name} → {school.Finale.Name} within 5 s\n{school.Combo}":id==12?
            $"This slot follows {j.ReleaseStyleName}.\n{ReleaseStyle.For(j).Cue} → {ReleaseStyle.For(j).Reward(j).Text(j)}":
            id is >=5 and <=10?"Spirit roost   /   "+petName((id-5)/2+1):
            id==11?Journey.RouteName(j.Route)+"   /   Awakening":id==13?"Guardian   /   The Tollkeeper":"Core art   /   L to view mastery bonuses";
        var route=id is >=5 and <=10&&!j.LearnedSkill(id)?j.RoostRoute(id-5):RoostRouteAction.None;
        remove.Text=route switch
        {
            RoostRouteAction.Here=>"Track roost",
            RoostRouteAction.RealmGate=>"Track realm gate",
            RoostRouteAction.Sealed=>"Realm sealed",
            RoostRouteAction.Opening=>"Finish opening",
            _=>"Unequip"
        };
        bool track=route is RoostRouteAction.Here or RoostRouteAction.RealmGate;
        remove.Disabled=route==RoostRouteAction.None?n<0:!track;
        remove.TooltipText=route switch
        {
            RoostRouteAction.Here=>"Set the green map pin to this roost. E beside the spirit learns the move. Replaces the current pin.",
            RoostRouteAction.RealmGate=>"Mark this realm's gate. Choose the destination with E, then open F1 there.",
            RoostRouteAction.Sealed=>"Follow story guardians to open the sealed realm.",
            RoostRouteAction.Opening=>"Complete the opening before exploring realm roosts.",
            _=>"Remove the equipped skill from its hotbar slot."
        };
        Highlight(remove,track,tint);
        message.Text=route switch
        {
            RoostRouteAction.Here=>"Track this roost · Q follows the green pin · E beside the spirit learns the move.",
            RoostRouteAction.RealmGate=>$"Use the realm gate to enter {Journey.RealmLabel((id-5)/2)}, then track the roost in F1.",
            RoostRouteAction.Sealed=>$"{Journey.RealmLabel((id-5)/2)} is sealed · Follow the story guardians to open it.",
            RoostRouteAction.Opening=>"Finish the opening to explore the realm and its spirit roosts.",
            _=>busy()?"Finish combat and wait for release to end before editing.":!j.LearnedSkill(id)?"Select a learned skill to equip it.":
                n<0?$"{title.Text}   /   Choose a slot to equip.":$"{title.Text}   /   Equipped on {Journey.KeyLabel(n)}"
        };
        for(int i=0;i<slots.Length;i++)Highlight(slots[i],i==n,Gold);
        for(int i=1;i<choices.Length;i++)Highlight(choices[i],i==id,tint);
        ReviewCore(id);
        if(pairGuide!=null)RefreshPairGuide();
    }
    internal void TrackCoreDiscoveries(CoreArtDiscoveries state,bool inspectNew)
    {
        coreDiscoveries=state;
        int next=state.Next(j);
        if(inspectNew&&next>0)Select(next);
        else ReviewCore(selected);
    }
    void ReviewCore(int id)
    {
        if(coreDiscoveries?.Review(j,id)!=true)return;
        int n=Array.IndexOf(layout,id);
        hint.Text="NEW CORE ART   /   L shows mastery bonuses";
        message.Text=n>=0?$"NEW CORE ART   ·   Equipped on {Journey.KeyLabel(n)}   ·   {title.Text}":
            busy()?"NEW CORE ART   ·   Unbound   ·   Finish combat to equip":
                "NEW CORE ART   ·   Unbound   ·   Choose a slot to equip";
    }
    bool CanEdit()
    {
        if(!busy())return true;
        message.Text="Finish combat and wait for release to end before editing.";
        return false;
    }
    void Commit(string result)
    {
        save();Refresh();Select(selected);message.Text=result;
    }
    void Assign(int index)
    {
        if(!CanEdit()||!j.LearnedSkill(selected))return;
        if(j.BindSkill(index,selected))Commit(NameOf(selected)+"   /   Equipped on "+Journey.KeyLabel(index));
    }
    void ContextAction()
    {
        // Only this explicit native button can change a waypoint. Numeric
        // assignment and Delete retain their existing learned-skill behavior.
        if(selected is >=5 and <=10&&!j.LearnedSkill(selected))
        {
            if(routeToRoost(selected-5))return;
            Select(selected);return;
        }
        Unbind();
    }
    void Unbind()
    {
        if(CanEdit()&&j.BindSkill(Array.IndexOf(layout,selected),0))Commit(NameOf(selected)+" removed from the hotbar.");
    }
    void NextSpirit()
    {
        for(int i=1;i<=4;i++)
            if(j.ChooseCompanion((j.Companion+i)%4)){save();Refresh();break;}
    }
    internal static int Index(Key key)=>key==Key.Key0?9:(int)key-(int)Key.Key1;
    internal bool Handle(Key key)
    {
        if(key==Key.F1)exit();
        else if(library!=null)return true;
        else if(key==Key.Tab)Library(0);
        else if(key is >=Key.Key0 and <=Key.Key9)Assign(Index(key));
        else if(key==Key.Delete)Unbind();
        else return false;
        return true;
    }
}
