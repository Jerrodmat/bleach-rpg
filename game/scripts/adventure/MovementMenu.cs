using Godot;
using System;

namespace Adventure;

public partial class Expedition
{
    void OpenMovement()
    {
        if (duel) return;
        Close();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        var menu = new MovementMenu { TwinAvailable = TwinAllowed };
        panel = menu;
        menus.AddChild(menu);
        bool Fighting() => RaidActive || WarActive || (practice==null && CommittedToCombat) ||
            foes.Exists(f => f != practice && f.Hp > 0 && Engaged(f));
        menu.Open(j, Fighting(), Online, Close, (draft, run) =>
        {
            // Party play can continue while the menu is open.
            if (run==3 && !TwinAllowed) return;
            if (duel || Fighting() || (run!=0 && Online) || (run==2&&j.Realm!=0) || !j.EquipMovement(draft)) return;
            Close();
            Progress($"{j.Mobility.Title}   ·   {j.Mobility.TravelSpeed:0.#} m/s travel   ·   Chain limit {j.Mobility.Steps}");
            if (run==3) StartTwinCurrent();
            else if (run!=0) StartCourse(run==2);
        });
    }
}

public partial class MovementMenu : Control
{
    static readonly Color Ink = new("101722"), Panel = new("1b2533"), Edge = new("39495b"),
        Paper = new("f5f0e4"), Muted = new("bbc7d5"), Gold = new("ffda91"), Mint = new("95e5cf");
    static readonly Color[] Tints = [new("ffb388"), new("96d9ff"), Mint];
    static readonly string[] Paths = ["Velocity", "Control", "Footwork"];
    static readonly string[] Styles = ["Elegant", "Predatory", "Acrobatic", "Disciplined", "Effortless"];
    static readonly string[][] Lessons =
    [
        ["+10% of maximum speed per point", "Faster acceleration per point", "Less exertion per meter per point"],
        ["Wall run and rebound", "Sharper braking and faster ascent", "Sustained air walk outside combat"],
        ["Pursue launches and air counters", "Cheaper step chains", "Rapid steps and extra afterimages"]
    ];
    readonly Font serif = new SystemFont { FontNames = ["Georgia", "Times New Roman"], FontWeight = 700 };
    readonly Control sheet = new() { Size = new(1160,704) };
    readonly Button[] minus = new Button[3], plus = new Button[3], styles = new Button[5];
    Button refund = null!, apply = null!, course = null!, rail = null!;
    internal bool TwinAvailable { get; init; }
    Journey journey = null!;
    MovementBuild draft;
    bool fighting, online;
    Action close = null!;
    Action<MovementBuild, int> save = null!;
    int Available => journey.MovementRank - draft.Spent;
    int Points(int i) => i == 0 ? draft.Velocity : i == 1 ? draft.Control : draft.Footwork;

    public void Open(Journey state, bool inCombat, bool inParty, Action cancel, Action<MovementBuild, int> equip)
    {
        (journey,draft,fighting,online,close,save) = (state,state.Movement,inCombat,inParty,cancel,equip);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new("050b14d9") };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(sheet);
        sheet.Draw += Paint;
        Resized += Fit;
        Fit();
        for (int i=0;i<3;i++)
        {
            int branch = i, x = 38+i*366;
            minus[i] = Btn("−",x+196,235,42,()=>Adjust(branch,-1));
            plus[i] = Btn("+",x+292,235,42,()=>Adjust(branch,1));
        }
        for (int i=0;i<styles.Length;i++)
        {
            int style = i;
            styles[i] = Btn(Styles[i],186+189*i,450,178,()=>UpdateDraft(draft with { Style = style }));
        }
        course = Btn("Start course",904,534,216,Run);
        rail = Btn("Rail circuit",904,582,216,RunRail);
        rail.TooltipText="Karakura only · Same movement XP, original best time unchanged. Board and ride the real moving train before its gold gate.";
        if (Expedition.TwinCurrentEnabled)
        {
            var twin = Btn("Twin current",500,628,198,()=>{ if (TwinAvailable && !course.Disabled) save(draft,3); });
            twin.Disabled = !TwinAvailable || fighting || online || !journey.Awakened;
            twin.TooltipText = "Equip and run solo in Karakura outside combat. Take two high and two low rings in any order. Same XP, no best time.";
        }
        refund = Btn("Refund all",38,628,148,()=>UpdateDraft(new(0,0,0,draft.Style)));
        Btn("Esc    Cancel",714,628,174,close);
        apply = Btn("Enter    Equip",904,628,216,Confirm);
        Highlight(apply,true);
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
    Button Btn(string text, int x, int y, int width, Action action)
    {
        var b = new Button { Text = text, Position = new(x,y), Size = new(width,42),
            MouseDefaultCursorShape = CursorShape.PointingHand, FocusMode = FocusModeEnum.None };
        b.AddThemeFontSizeOverride("font_size",width==42 ? 24 : 16);
        b.AddThemeStyleboxOverride("hover",Box(new("354456"),Gold));
        b.AddThemeStyleboxOverride("pressed",Box(Ink,Gold));
        b.AddThemeStyleboxOverride("disabled",Box(Ink,Edge));
        b.AddThemeColorOverride("font_disabled_color",new Color("8896a9"));
        b.AddThemeColorOverride("font_hover_color",Paper);
        Highlight(b,false);
        b.Pressed += action;
        sheet.AddChild(b);
        return b;
    }
    static void Highlight(Button b, bool on)
    {
        b.AddThemeStyleboxOverride("normal",Box(on ? Gold : Panel,on ? Gold : Edge));
        b.AddThemeColorOverride("font_color",on ? Ink : Paper);
    }

    void Adjust(int branch, int delta)
    {
        int n = Points(branch)+delta;
        UpdateDraft(branch switch
        {
            0 => draft with { Velocity = n },
            1 => draft with { Control = n },
            _ => draft with { Footwork = n }
        });
    }
    void UpdateDraft(MovementBuild next)
    {
        if (!next.Valid(journey.MovementRank)) return;
        draft = next;
        Refresh();
    }
    void Refresh()
    {
        for (int i=0;i<3;i++)
        {
            minus[i].Disabled = Points(i)==0;
            plus[i].Disabled = Available==0 || Points(i)==MovementBuild.Limit;
        }
        for (int i=0;i<styles.Length;i++)
        {
            bool locked = !(draft with { Style=i }).Valid(journey.MovementRank);
            styles[i].Disabled = locked;
            styles[i].Text = locked ? $"{Styles[i]}   ·   R{i+1}" : Styles[i];
            Highlight(styles[i],draft.Style==i);
        }
        refund.Disabled = draft.Spent==0;
        apply.Disabled = fighting || !journey.Awakened;
        course.Disabled = apply.Disabled || online;
        rail.Disabled=course.Disabled||journey.Realm!=0;
        rail.Text=journey.Realm!=0?"Rail · Karakura":online?"Solo rail circuit":draft==journey.Movement?"Rail circuit":"Equip & rail circuit";
        course.Text = online ? "Solo course" : draft==journey.Movement ? "Start course" : "Equip & run course";
        sheet.QueueRedraw();
    }
    void Confirm() { if (!apply.Disabled) save(draft,0); }
    void Run() { if (!course.Disabled) save(draft,1); }
    void RunRail() { if (!rail.Disabled) save(draft,2); }
    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey { Pressed:true, Echo:false } key || IsQueuedForDeletion()) return;
        if (key.Keycode == Key.Enter) Confirm();
        else if (key.Keycode is Key.Escape or Key.N) close();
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
    void Metric(int x,string label,float value,float equipped,string unit)
    {
        Text(label,x,149,14,Muted,230);
        Text($"{value:0.#}{unit}",x,185,27,Paper,145,true);
        float delta = value-equipped;
        if (delta!=0) Text($"{delta:+0.#;-0.#}",x+154,183,17,delta>0?Mint:Tints[0],75);
    }
    void Paint()
    {
        var stats = journey.PreviewMovement(draft);
        var equipped = journey.Mobility;
        Fill(0,0,1160,704,Ink);
        Fill(0,0,1160,4,Gold);
        Text("Movement",38,57,35,Paper,320,true);
        Text($"RANK {stats.Rank}    /    {stats.Title.ToUpperInvariant()}    /    {journey.Race.ToUpperInvariant()}",40,88,14,Gold,335);
        int score = journey.MovementScore, next = journey.NextMovementXp;
        Text(next==0?"Awaken to earn movement XP":score==next?"Maximum mastery":$"{score} / {next} movement XP",385,48,18,Paper,370);
        Fill(385,61,370,5,Edge);
        if (next>0) Fill(385,61,370*score/next,5,Mint);
        Text($"Includes {journey.HohoCredit} XP from Hohō mastery",385,89,15,Muted,370);
        Text($"{Available} / {stats.Rank} available",810,55,24,Gold,310,true);
        Text("Each rank grants one point",810,88,16,Muted,310);
        Fill(38,113,1082,1,Edge);
        Metric(40,"SPRINT",stats.SprintSpeed,equipped.SprintSpeed," m/s");
        Metric(315,"TRAVEL",stats.TravelSpeed,equipped.TravelSpeed," m/s");
        Metric(590,"TRAVEL STEP",stats.StepRange,equipped.StepRange," m");
        Metric(865,"CHAIN LIMIT",stats.Steps,equipped.Steps,stats.Steps==1?" step":" steps");
        for (int i=0;i<3;i++)
        {
            int x = 38+i*366;
            Color tint = Tints[i];
            Fill(x,215,350,209,Panel);
            Fill(x,215,350,3,tint);
            Text(Paths[i],x+18,264,24,Paper,169,true);
            Text(Points(i).ToString(),x+257,264,22,tint,24);
            for (int k=0;k<3;k++)
            {
                bool active = i==0 ? Points(i)>0 : k<Points(i);
                int y = 317+k*38;
                Fill(x+18,y-12,10,10,active?tint:Edge);
                Text(Lessons[i][k],x+41,y,16,active?Paper:Muted,298);
            }
        }
        Text("Style",40,478,22,Paper,132,true);
        Fill(38,517,1082,1,Edge);
        if(journey.Awakened)
        {
            var hints=new (string icon,string label)[]{
                ("flight","F Fly / drop"),("ascend","Space Rise"),("descend","Ctrl Descend"),
                ("air-dash","Shift Air step"),("hover","Hold Shift + W to boost")
            };
            int x=40;
            foreach(var controlHint in hints)
            {
                MovementHudAssets.Draw(sheet,controlHint.icon,new Rect2(x,524,23,23),Colors.White);
                Text(controlHint.label,x+28,542,14,Paper,145);
                x+=168;
            }
        }
        else Text("Flight unlocks after awakening",40,542,16,Muted,848);
        string flight = journey.Awakened ?
            $"Climb   {TraversalState.Ascent(stats,journey.Route):0.#} m/s     /     Combat flight   {FlightProgress.SpiritDrain(stats.Control)} SP/s     /     Tap Shift to step in the air" :
            "Awaken to unlock flight. Invest in Control to reduce the cost of boost and combat flight.";
        Text(flight,40,570,16,Mint,848);
        string best=journey.BestCircuitMs>0?$"    /    Best here   {journey.BestCircuitMs/1000f:0.00} s":"";
        Text("Earn XP from the circuit, step chains, wall runs and fast travel."+best,40,598,16,Muted,848);
        string hint = !journey.Awakened ? "Complete Nao’s drills and hunt to awaken." :
            fighting ? "You can preview changes during combat. Equip after the fight." :
            "Refunds are free. Both combat builds share these choices.";
        if (Expedition.TwinCurrentEnabled && journey.Awakened && !fighting)
            Text(TwinAvailable ? "2 high + 2 low · Solo circuit" : "Solo in Karakura outside combat",207,655,15,Muted,278);
        else if (Expedition.TwinCurrentEnabled)
            Text(fighting ? "Equip after combat" : "Finish Nao’s drills and hunt",207,655,15,Muted,278);
        else Text(hint,207,655,16,Muted,492);
    }
}
