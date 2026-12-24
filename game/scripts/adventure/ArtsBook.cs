using Godot;
using System;

namespace Adventure;

internal sealed partial class ArtsBook : Control
{
    static readonly Color Ink = new("101926"), Panel = new("1b293b"), Paper = new("fff4dc"),
        Gold = new("f1c883"), Muted = new("c4d2e3"), Edge = new("405168");
    readonly Font heading = new SystemFont { FontNames = ["Georgia","Times New Roman"], FontWeight = 700 };
    readonly Control sheet = new() { Size = new(1100,660) };
    readonly Control detail = new() { Position = new(475,128), Size = new(575,425) };
    readonly Button[] tabs = new Button[4];
    Journey state = null!;
    Action<int> openSkill = null!;
    Button hotbar = null!;
    int selected;
    Color accent;

    internal static string Lesson(Journey state, int slot) => (state.Route,slot) switch
    {
        (1,1) => "Cut from up to 20 m. Link it right after a grounded sword hit for the second step of your release trial.",
        (1,2) => "Sweep enemies within 6 m. After your second lesson with Bellflower, land a ground finisher to shorten the wait between sweeps.",
        (2,1) => "Lock on and back away. Three hits from 10 m or farther earn Horizon. Your arrow reaches 30 m.",
        (2,2) => "Step into a group before firing. Each enemy within 6 m counts toward Tithe, even on the same cast.",
        (3,1) => "Tag an enemy from up to 20 m to draw it closer. Jump and strike from above when it reaches you.",
        (3,2) => "Rend foes within 6 m. During Ravenous Instinct, finishing an enemy readies Rend and your step again.",
        (4,1) => "Catch an ordinary foe within 20 m. Let the chain pull it close before you punch, then use Pulse Reel.",
        (4,2) => "Reel in ordinary foes within 6 m. Carry the bracelet and link from a punch for a longer ward.",
        (5,1) => "Bala reaches 20 m. Fire within 5 m to start the release trial. In Escorpión, follow your mark with a sword hit.",
        (5,2) => "Hit a group within 6 m. In Toro, follow with sword hits while Crescent’s ward holds.",
        (_,3) => state.CoreWardLesson,
        (5,4) => "Line up targets within 30 m for a piercing beam. Collect all three beast memories to use Gran Rey Cero during release.",
        (_,4) => "Draw enemies within 9 m before casting. Attack after a dodge to punish a missed swing without taking a hit.",
        _ => ""
    };

    string NameOf(int slot) => Journey.ArtName(state.Route,slot-1);
    bool Learned(int slot) => state.Awakened && state.Unlocked(slot);
    string Gate(int slot) => slot <= 2 ? "Awakening" : $"Level {(slot == 3 ? 4 : 6)}";

    static StyleBoxFlat Style(Color fill, Color line) =>
        new() { BgColor=fill, BorderColor=line, BorderWidthLeft=3 };

    static ColorRect Fill(Control parent, Color color, float x, float y, float w, float h)
    {
        var box = new ColorRect { Color=color, Position=new(x,y), Size=new(w,h), MouseFilter=MouseFilterEnum.Ignore };
        parent.AddChild(box);
        return box;
    }

    Label Text(Control parent, string value, float x, float y, float width, float height, int size, Color color, bool title=false)
    {
        var label = new Label { AutowrapMode=TextServer.AutowrapMode.WordSmart,
            Text=value, Position=new(x,y), Size=new(width,height), Modulate=color,
            MouseFilter=MouseFilterEnum.Ignore,
            VerticalAlignment=VerticalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size",size);
        if (title) label.AddThemeFontOverride("font",heading);
        parent.AddChild(label);
        return label;
    }

    Button Add(string caption, int x, int y, int w, int h, Action onPress)
    {
        var b = new Button { Text=caption, Position=new(x,y), Size=new(w,h), MouseDefaultCursorShape=CursorShape.PointingHand };
        b.AddThemeStyleboxOverride("normal",Style(Panel,Edge));
        b.AddThemeStyleboxOverride("hover",Style(new("34455b"),accent));
        b.AddThemeStyleboxOverride("pressed",Style(Ink,Gold));
        b.Pressed += onPress;
        sheet.AddChild(b);
        return b;
    }

    public void Open(Journey journey, Color tint, Action builds, Action mastery, Action<int> skills, Action journal, Action close)
    {
        state = journey;
        openSkill = skills;
        sheet.Name="ArtMasterySheet";
        accent = tint.Lightened(.46f);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade = Fill(this,new("050c16db"),0,0,0,0);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(sheet);
        void Fit()
        {
            sheet.Scale = Vector2.One * Mathf.Min(Size.X/1140,Size.Y/700);
            sheet.Position = (Size - sheet.Size*sheet.Scale)/2;
        }
        Resized += Fit;
        Fit();
        Fill(sheet,Ink,0,0,1100,660);
        Fill(sheet,accent,0,0,1100,3);
        Text(sheet,$"{Journey.RouteName(state.Route).ToUpperInvariant()}     /     LEVEL {state.Level}",40,25,404,24,15,Gold);
        var title=Text(sheet,"Art mastery",38,51,421,48,34,Paper,true);
        string next = !state.Awakened
            ? $"Start with Palm Bolt on {state.KeyForArt(1)}. Finish your drills ({state.Training}/3) and hunts ({state.Kills}/3) to learn your first two arts."
            : state.Level < 6
                ? $"Next art    /    {NameOf(state.Level<4?3:4)} at level {(state.Level<4?4:6)}. Earn XP from hunts, deliveries and the job board."
                : "All four arts unlocked. Invest two focus points in Arts to halve cooldowns on linked attack hits.";
        var hint=Text(sheet,next,475,22,573,76,18,Muted);
        string[]? keys=state.Awakened&&!state.OpeningActive&&!OS.GetCmdlineUserArgs().Contains("--legacy-art-overview")?new string[4]:null;
        Fill(sheet,Edge,40,112,1020,1);
        for (int i=0; i<4; i++)
        {
            int slot=i+1;
            var b = tabs[i] = Add("",40,134+i*107,387,94,()=>Inspect(slot));
            b.Name="ArtMasteryChoice"+slot;
            Color tintIcon = Learned(slot) ? accent : Muted;
            b.Draw += () => ArtIcons.Draw(b,new(50,47),30,state.Route,slot-1,tintIcon);
            string key=Learned(slot)?state.KeyForArt(slot):"—";
            if(keys!=null)keys[i]=key;
            string caption=$"{(key=="Equip via F1"?"UNBOUND":key)}    {NameOf(slot)}";
            int size=21;
            while(size>14 && heading.GetStringSize(caption,fontSize:size).X>274)size--;
            Text(b,caption,101,10,280,34,size,Paper,true).Name="ArtMasteryKey"+slot;
            int count=state.ArtUses(slot);
            var label = !Learned(slot) ? "Unlock   /   "+Gate(slot) : count == Journey.ArtMastered
                ? "Mastered" : $"Rank {state.ArtRank(slot)}    /    {count} of {Journey.ArtMastered} casts";
            Text(b,label,101,43,274,25,16,Learned(slot)?accent:Muted);
            Fill(b,Edge,101,76,255,4);
            Fill(b,accent,101,76,255f*count/Journey.ArtMastered,4);
            Fill(b,Ink,101+255f*Journey.ArtTrained/Journey.ArtMastered,75,3,6);
        }
        sheet.AddChild(detail);
        detail.Name="ArtMasteryDetail";
        Add("Training & builds",40,581,212,47,builds);
        if (state.Awakened) Add("Race mastery",265,581,191,47,mastery);
        hotbar=Add("F1   View selected",469,581,202,47,OpenSelectedSkill);
        hotbar.Name="ArtMasteryHotbar";
        Inspect(Math.Max(1,state.SuggestedArt));
        Add("Journal",684,581,173,47,journal);
        Add("Esc   Return",870,581,190,47,close);
        if(keys!=null)InstallArtOverview(title,hint,keys);
    }

    void OpenSelectedSkill()=>openSkill(selected);
    internal bool Handle(Key key)
    {
        if(key==Key.C&&overviewToggle!=null){ToggleArtOverview();return true;}
        if(key!=Key.F1)return false;
        OpenSelectedSkill();
        return true;
    }

    void Inspect(int slot)
    {
        if(overview?.Visible==true)ToggleArtOverview();
        selected=slot;
        string key=Learned(slot)?state.KeyForArt(slot):"";
        bool unbound=key=="Equip via F1";
        hotbar.Text=unbound?"F1   Bind selected":"F1   View selected";
        hotbar.TooltipText=$"Open the hotbar with {NameOf(slot)} selected. Choose a slot yourself; nothing is automatically equipped.";
        for (int i=0;i<tabs.Length;i++)
            tabs[i].AddThemeStyleboxOverride("normal",i==slot-1 ? Style(Panel.Lerp(accent,.14f),accent) : Style(Panel,Edge));
        foreach (Node n in detail.GetChildren()) { detail.RemoveChild(n); n.QueueFree(); }
        int uses=state.ArtUses(slot), rankNow=state.ArtRank(slot);
        string status = !Learned(slot) ? "Unlock   /   "+Gate(slot) :
            (unbound?"Not on hotbar":$"Key {key}")+"   /   "+
            (rankNow==2?"Mastered":$"Rank {rankNow+1} next");
        int seconds = slot switch {1=>2,2=>5,3=>12,_=>16};
        Text(detail,status,0,1,570,27,15,Gold).Name="ArtMasteryBinding";
        Text(detail,NameOf(slot),0,32,575,50,32,Paper,true);
        Text(detail,$"{slot*10} SP     /     {seconds} s base cooldown",0,87,575,30,18,accent);
        Text(detail,Lesson(state,slot),0,124,575,89,18,Paper);
        Fill(detail,Edge,0,232,575,1);
        Text(detail,slot==3 ? "Cast while a live enemy is engaging you." : "Hit live enemies. Each cast counts once.",0,245,575,38,18,Muted)
            .Name="ArtMasteryCondition";
        for (int rank=1;rank<=2;rank++)
        {
            bool earned=rank<=state.ArtRank(slot);
            int need=rank==1 ? Journey.ArtTrained : Journey.ArtMastered;
            int y=292+(rank-1)*65;
            string milestone=earned?"◆    Earned":Learned(slot)?$"◇    {need-uses} left\n{need} casts total":$"◇    {need} casts";
            Text(detail,milestone,0,y,134,52,16,earned?accent:Gold).Name="ArtMasteryRank"+rank;
            Text(detail,state.PreviewPerk(slot,rank).Describe(state.Route),137,y,438,52,18,earned?Paper:Muted)
                .Name="ArtMasteryPerk"+rank;
        }
    }
}
