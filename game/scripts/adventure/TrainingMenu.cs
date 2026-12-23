using Godot;
using System;

namespace Adventure;

public partial class Expedition
{
    void OpenTraining()
    {
        if (duel) return;
        Close();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        var menu = new TrainingMenu();
        panel = menu;
        menus.AddChild(menu);
        bool Fighting() => foes.Exists(f => f != practice && f.Hp > 0 && Engaged(f));
        int tier = ContractActive ? contractTier : j.ContractTier;
        var rival = Contracts.Enemy(tier,Contracts.Get(tier).Wave(2)[0]);
        int rivalHp = ContractHealth(rival,Math.Max(1,PartyMembers.Count));
        menu.Open(j, Fighting(), swordStyle, $"Lv {tier} {rival.Name}", rivalHp, Close, (a,b,useB,trainingA,trainingB) =>
        {
            if (Fighting() || !j.EquipPlans(a,b,useB,trainingA,trainingB)) return;
            Close();
            Progress($"Build {(useB ? "B" : "A")} equipped · {j.MaxHp} HP · {j.Stats.DodgeCost} SP per dodge");
        });
    }

}

/// <summary>Both sheets are drafts until the player equips the selected build.</summary>
public partial class TrainingMenu : Control
{
    static readonly Color Ink = new("101722"), Panel = new("1b2533"), Edge = new("39495b"),
        Paper = new("f5f0e4"), Muted = new("bbc7d5"), Gold = new("ffda91"), Mint = new("95e5cf");
    static readonly Color[] Tints = [new("ffb388"), new("96d9ff"), Mint, new("d2b3ff")];
    static readonly string[] Lessons = ["Land a grounded strike", "Air hit or perfect dodge",
        "Block, parry or counter", "Hit with an offensive art"];
    static readonly string[] Techniques = ["Ground finishers refresh your first art", "Perfect dodges reset dash",
        "Counters restore health", "Linked attack arts get half cooldown on hit"];
    static readonly string[] Trials = ["Ground finishers", "Air finishers", "Counters", "Linked art hits"];
    static string Effect(TrainingSignature signature) => signature switch
    {
        TrainingSignature.Breaker => "After a ground finisher, hit with an art within 2 s to interrupt a winding-up elite.",
        TrainingSignature.Pursuit => "After a perfect dodge, start an aerial chain within 2 s to gain 4 m of reach.",
        TrainingSignature.Shelter => "Perfect parry grants a 1 s ward. Party leaders instead protect the closest ally within 4 m from the swing.",
        TrainingSignature.Flow => "Linked art hits refund 5 SP once every 3 s.",
        TrainingSignature.Anchor => "Finishers keep small foes in place instead of knocking them away.",
        TrainingSignature.Echo => "Perfect dodge leaves a decoy for 1 s. Committed attacks keep their aim.",
        TrainingSignature.Shatter => "Counters break frontal guards for 2 s for the whole party.",
        TrainingSignature.Vortex => "Linked art hits draw nearby small foes up to 2 m toward the target.",
        _ => "Invest 8 training points in one discipline to select a signature. Equip one per build."
    };
    readonly Font serif = new SystemFont { FontNames = ["Georgia","Times New Roman"], FontWeight = 700 };
    readonly Control sheet = new() { Size = new(1160,704) };
    readonly Button[] tabs = new Button[2], minus = new Button[4], plus = new Button[4];
    readonly Button[] refund = new Button[4], invest = new Button[4], signature = new Button[4];
    Button reset = null!, apply = null!;
    Journey journey = null!;
    string previewName = "";
    int previewHp, style;
    Build a,b;
    TrainingPlan planA,planB;
    bool useB, fighting;
    Action close = null!;
    Action<Build,Build,bool,TrainingPlan,TrainingPlan> equip = null!;
    Build Selected => useB ? b : a;
    TrainingPlan Plan => useB ? planB : planA;
    bool Advanced => journey.TrainingBudget > 0;
    int Unspent => journey.Focus - Selected.Spent;
    int Remaining => journey.TrainingBudget - Plan.Points.Spent;

    public void Open(Journey state, bool combat, int swordStyle, string target, int hp, Action cancel,
        Action<Build,Build,bool,TrainingPlan,TrainingPlan> save)
    {
        journey = state;
        (style,previewName,previewHp) = (swordStyle,target,hp);
        (a,b,useB) = (state.BuildA,state.BuildB,state.UsingB);
        (planA,planB) = (state.TrainingA,state.TrainingB);
        (fighting,close,equip) = (combat,cancel,save);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new("050b14d9") };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(sheet);
        sheet.Draw += Paint;
        Resized += Fit;
        Fit();
        tabs[0] = Btn("Build A",824,36,142,()=>SelectBuild(false));
        tabs[1] = Btn("Build B",978,36,142,()=>SelectBuild(true));
        for (int i=0;i<4;i++)
        {
            var d = (Discipline)i;
            int y = 201+i*100;
            minus[i] = Btn("−",Advanced?716:927,y,Advanced?36:46,()=>Adjust(d,-1));
            plus[i] = Btn("+",Advanced?796:1072,y,Advanced?36:46,()=>Adjust(d,1));
            if (!Advanced) continue;
            refund[i] = Btn("−",852,y,36,()=>SetPlan(Plan.Adjust(d,-1,journey.TrainingBudget)));
            invest[i] = Btn("+",932,y,36,()=>SetPlan(Plan.Adjust(d,1,journey.TrainingBudget)));
            signature[i] = Btn("",988,y-7,132,()=>SetPlan(Plan.Cycle(d,journey.AlternateUnlocked(d))));
        }
        reset = Btn("Refund all",38,626,148,()=>{SetDraft(default); SetPlan(default);});
        Btn("Esc    Cancel",711,626,176,close);
        apply = Btn("",901,626,219,Confirm);
        Refresh();
    }

    void Fit()
    {
        float scale = Mathf.Min(Size.X/1200,Size.Y/744);
        sheet.Position = (Size-sheet.Size*scale)/2;
        sheet.Scale = Vector2.One*scale;
    }

    static StyleBoxFlat Box(Color fill, Color edge)
    {
        var style = new StyleBoxFlat { BgColor = fill, BorderColor = edge };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(3);
        return style;
    }

    Button Btn(string text, int x, int y, int w, Action action)
    {
        var button = new Button { Text = text, Position = new(x,y), Size = new(w,44),
            MouseDefaultCursorShape = CursorShape.PointingHand, FocusMode = FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size",w<=46 ? 24 : 16);
        button.AddThemeStyleboxOverride("hover",Box(new("354456"),Gold));
        button.AddThemeStyleboxOverride("pressed",Box(Ink,Gold));
        button.AddThemeStyleboxOverride("disabled",Box(Ink,Edge));
        button.AddThemeColorOverride("font_hover_color",Paper);
        Highlight(button,false);
        button.Pressed += action;
        sheet.AddChild(button);
        return button;
    }
    static void Highlight(Button button,bool on)
    {
        button.AddThemeStyleboxOverride("normal",Box(on ? Gold : Panel,on ? Gold : Edge));
        button.AddThemeColorOverride("font_color",on ? Ink : Paper);
    }

    void SelectBuild(bool second) { useB = second; Refresh(); }
    void Adjust(Discipline d, int delta) => SetDraft(Selected.Adjust(d,delta,journey.Focus));
    void SetDraft(Build next)
    {
        if (useB) b = next; else a = next;
        Refresh();
    }
    void SetPlan(TrainingPlan next)
    {
        if (useB) planB = next; else planA = next;
        Refresh();
    }
    void Refresh()
    {
        for (int i=0;i<4;i++)
        {
            var d = (Discipline)i;
            int points = Selected[d];
            minus[i].Disabled = points == 0;
            plus[i].Disabled = Unspent == 0 || points == Build.Limit;
            if (!Advanced) continue;
            int n = Plan.Points[d];
            refund[i].Disabled = n == 0;
            invest[i].Disabled = Remaining == 0 || n == TrainingPlan.Limit;
            invest[i].TooltipText = "Up to 20 points. Each of the first 10 adds 2% damage, then 1%." +
                (d==Discipline.Hakuda ? " Gain half this percentage as additional base HP." : "");
            signature[i].Disabled = n < TrainingPlan.Required;
            signature[i].Text = Plan.Uses(d) ? Plan.Signature.ToString() : signature[i].Disabled ? "Needs 8" : "Select";
            signature[i].TooltipText = $"{TrainingPlan.First(d)}   ·   {Effect(TrainingPlan.First(d))}\n" +
                $"{TrainingPlan.Alternate(d)}   ·   {Effect(TrainingPlan.Alternate(d))}\n" +
                $"Level 60 trial   ·   Invest 8 here and land 5 {Trials[i].ToLowerInvariant()} in battle.\nClick to cycle available options.";
            Highlight(signature[i],Plan.Uses(d));
        }
        Highlight(tabs[0],!useB);
        Highlight(tabs[1],useB);
        Highlight(apply,true);
        apply.Text = $"Enter    Equip {(useB ? "B" : "A")}";
        apply.Disabled = fighting || journey.Focus == 0;
        reset.Disabled = Selected.Spent == 0 && Plan.Points.Spent == 0;
        sheet.QueueRedraw();
    }
    void Confirm()
    {
        if (!apply.Disabled) equip(a,b,useB,planA,planB);
    }
    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey { Pressed:true, Echo:false } key || IsQueuedForDeletion()) return;
        if (key.Keycode == Key.Enter) Confirm();
        else if (key.Keycode is Key.Escape or Key.B) close();
        else if (key.Keycode == Key.Tab) SelectBuild(!useB);
        else return;
        GetViewport().SetInputAsHandled();
    }

    void Fill(int x,int y,int w,int h,Color c) => sheet.DrawRect(new(x,y,w,h),c);
    void Text(string value,int x,int baseline,int size,Color color,int width,bool heading=false)
    {
        Font font = heading ? serif : ThemeDB.FallbackFont;
        while (size>12 && font.GetStringSize(value,fontSize:size).X>width) size--;
        sheet.DrawString(font,new(x,baseline),value,HorizontalAlignment.Left,width,size,color);
    }
    void Paint()
    {
        bool synced = journey.CombatLevel < journey.Level;
        var projection = synced ? Plan.AtLevel(journey.CombatLevel) : Plan;
        var stats = journey.Stats with { Points = Selected, Training = projection.Points };
        Fill(0,0,1160,704,Ink);
        Fill(0,0,1160,4,Gold);
        Text("Training & builds",38,57,35,Paper,410,true);
        Text($"LEVEL {journey.Level}    /    {journey.Race.ToUpperInvariant()}    /    {(journey.Awakened?$"V   {journey.ReleaseStat}  +{stats.Bonus(journey.ReleaseStat)}%":"ADVENTURE")}",40,88,14,Gold,440);
        Text(Advanced ? $"{Unspent} focus   ·   {Remaining} training left" : $"{Unspent} / {journey.Focus} focus available",492,56,23,Gold,308,true);
        Text($"{journey.BaseHp+stats.Health} HP     ·     {stats.DodgeCost} SP per dodge",492,86,16,Muted,308);
        Text($"Equipped   {(journey.UsingB ? "B" : "A")}       ·       Tab to compare",828,104,14,Muted,300);
        Fill(38,120,1082,1,Edge);
        Text("DISCIPLINE",40,153,14,Gold,215);
        int masteryX=Advanced?232:272, bonusX=Advanced?420:532, bonusWidth=Advanced?285:374;
        Text(Advanced?"MASTERY":"MASTERY   /   LIVE COMBAT",masteryX,153,14,Gold,226);
        Text("BONUS   /   TECHNIQUE AT 2 FOCUS",bonusX,153,14,Gold,bonusWidth);
        Text("FOCUS",Advanced?750:996,153,14,Gold,102);
        if (Advanced)
        {
            Text("TRAINING",878,153,14,Gold,98);
            Text("SIGNATURE",1013,153,14,Gold,110);
        }
        for (int i=0;i<4;i++)
        {
            var d = (Discipline)i;
            int y = 175+100*i;
            var tint = Tints[i];
            Fill(26,y,1108,94,Panel);
            Fill(26,y,3,94,tint);
            sheet.DrawCircle(new(80,y+47),30,Ink);
            ArtIcons.Draw(sheet,new(80,y+47),24,1,i,tint);
            Text(d.ToString(),126,y+43,23,Paper,Advanced?98:139,true);
            bool release=journey.Awakened&&d==journey.ReleaseStat;
            Text($"Rank {journey.Rank(d)}"+(release?"   ·   V":""),127,y+68,15,release?Gold:tint,Advanced?98:130);
            int count=journey.Count(d), goal=journey.NextRank(d);
            int bar = Advanced?102:142;
            Text(Lessons[i],masteryX,y+34,16,Paper,Advanced?176:236);
            Fill(masteryX,y+59,bar,5,Edge);
            if(count>0)Fill(masteryX,y+59,bar*count/goal,5,tint);
            Text(count==goal?"MAX":$"{count} / {goal}",masteryX+bar+13,y+67,14,tint,70);
            string bonus = d switch
            {
                Discipline.Zanjutsu => $"+{stats.Bonus(d)}% ground damage",
                Discipline.Hoho => $"+{stats.Bonus(d)}% air damage   ·   −{15-stats.DodgeCost} SP per dodge",
                Discipline.Hakuda => $"+{stats.Bonus(d)}% counter damage   ·   +{stats.Health} HP",
                _ => $"+{stats.Bonus(d)}% art damage"
            };
            Text(bonus,bonusX,y+37,18,Paper,bonusWidth);
            bool active=stats.Technique(d);
            string effect = d == Discipline.Hakuda ? $"Counters heal {stats.CounterHealAmount} HP in battle" : d==Discipline.Zanjutsu?$"Finishers refresh {journey.Skill(1)}":Techniques[i];
            Text((active?"◆  ":"◇  ")+effect,bonusX,y+66,16,active?Mint:Muted,bonusWidth);
            if (!Advanced)
            {
                for (int k=0;k<Build.Limit;k++)Fill(989+k*25,y+42,19,10,k<Selected[d]?Gold:Edge);
                continue;
            }
            Text($"{Selected[d]}",768,y+54,19,Gold,28);
            Text($"{Plan.Points[d]}",Plan.Points[d]>9?898:904,y+54,19,tint,30);
            string trial = journey.AlternateUnlocked(d) ? $"{TrainingPlan.Alternate(d)} ready" :
                journey.Level < Journey.TrialLevel ? "Trial at Lv 60" : $"{Trials[i]}  {journey.SignatureCount(d)}/{Journey.SignatureGoal}";
            Text(trial,992,y+82,13,tint,128);
        }
        string tip = journey.Focus==0?"Speak with Nao at the crossing to choose a path and earn your first focus.":
            fighting?"Finish the fight or return to Nao to equip a build. You can still preview changes.":
            synced?$"Synced level {journey.CombatLevel}   ·   {projection.Points.Zanjutsu} ground   /   {projection.Points.Hoho} air   /   {projection.Points.Hakuda} counter   /   {projection.Points.Arts} arts     ·     Signature   {projection.Signature}":
            Advanced?Effect(Plan.Signature):
            "Each rank adds 2% damage. Each focus adds 6%. Earn one focus per level through level 6.";
        Text(tip,40,600,17,Muted,1080);
        if (Advanced)
        {
            var preview = TrainingPlan.Preview(stats,previewHp,journey.Power,journey.Route,style);
            Text($"{previewName}   ·   {preview.Hits} ground hits before buffs or guards",209,642,16,Paper,482);
            string hint = synced ? "Bonuses use synced points. Edits affect your saved build." :
                preview.Spare > 0 ? $"Refund up to {preview.Spare} Zanjutsu training without adding a hit." :
                Plan.Points.Zanjutsu > 0 ? "Refunding 1 Zanjutsu training adds a hit." :
                "Free refunds. Gain 1 training point every even level through 100.";
            Text(hint,209,665,15,Mint,482);
        }
        else Text("Free refunds. Training points start at level 8.",209,654,16,Paper,482);
    }
}
