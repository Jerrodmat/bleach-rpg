using Godot;
using System;

namespace Adventure;

public partial class Expedition
{
    void OpenKendo()
    {
        if (duel) return;
        Close();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        var dojo = new KendoMenu();
        panel = dojo;
        menus.AddChild(dojo);
        dojo.Open(wardrobe.Forms[1], swordStyle, EquipStyle, Close);
    }
}

/// <summary>Isolated rehearsal stage. Previewing a stance never changes the field actor.</summary>
public partial class KendoMenu : Control
{
    static readonly Color Ink = new("10151f"), Ivory = new("f3ecdc"), Gold = new("f1c883"),
        Muted = new("b8c2d1"), Tile = new("222b39"), Edge = new("39475b"),
        Gain = new("9debc7"), Loss = new("ffab92"), Vermilion = new("ac3326");
    readonly Font serif = new SystemFont { FontNames = ["Georgia","Times New Roman"], FontWeight = 700 };
    readonly Control sheet = new() { Size = new(1280,800) };
    readonly SubViewport stage = new() { OwnWorld3D = true, TransparentBg = true,
        Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
    readonly Button[] styles = new Button[Kendo.Styles.Length];
    readonly Label[] names = new Label[3], values = new Label[4], differences = new Label[4];
    readonly ColorRect[] progress = new ColorRect[3], contacts = new ColorRect[3];
    readonly AttackBeat[] beats = new AttackBeat[3];
    Label title = null!, description = null!, duration = null!;
    Button apply = null!, pause = null!, speed = null!;
    Actor fighter = null!;
    Action<int> equip = null!;
    Action dismiss = null!;
    int selected, equipped, step;
    float clock, elapsed, heading = .62f;
    bool paused, slow, dragging;

    public void Open(Look look, int current, Action<int> save, Action close)
    {
        equip = save;
        dismiss = close;
        equipped = Kendo.Valid(current) ? current : 0;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var background = new ColorRect { Color = Ink, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(background);
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(sheet);
        AddChild(stage);
        Resized += Fit;
        Fit();
        BuildStage(look);
        BuildSheet();
        SelectStyle(equipped);
    }

    void Fit()
    {
        float scale = Mathf.Min(Size.X / sheet.Size.X, Size.Y / sheet.Size.Y);
        sheet.Position = (Size - sheet.Size * scale) / 2;
        sheet.Scale = Vector2.One * scale;
        float res = Mathf.Clamp(scale * 1.25f, 1, 2);
        stage.Size = new((int)(736 * res), (int)(540 * res));
    }

    T Place<T>(T item, float x, float y, float width, float height) where T : Control
    {
        sheet.AddChild(item);
        item.Position = new(x,y);
        item.Size = new(width,height);
        return item;
    }

    ColorRect Fill(Color c, float x, float y, float w, float h)
        => Place(new ColorRect { Color = c, MouseFilter = MouseFilterEnum.Ignore }, x,y,w,h);

    Label Text(string text, float x, float y, float w, float h, int size, Color color, bool headingFont = false)
    {
        var item = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore, ClipText = true };
        item.AddThemeFontSizeOverride("font_size", size);
        item.AddThemeColorOverride("font_color", color);
        if (headingFont) item.AddThemeFontOverride("font", serif);
        return Place(item,x,y,w,h);
    }

    static StyleBoxFlat Box(Color fill, Color border)
    {
        var style = new StyleBoxFlat { BgColor = fill, BorderColor = border, ContentMarginLeft = 14, ContentMarginRight = 14 };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(3);
        return style;
    }

    static void Highlight(Button button, bool active)
    {
        button.AddThemeStyleboxOverride("normal", Box(active ? Gold : Tile, active ? Gold : Edge));
        button.AddThemeStyleboxOverride("hover", Box(active ? Ivory : new Color("344257"), Gold));
        button.AddThemeColorOverride("font_color", active ? Ink : Ivory);
        button.AddThemeColorOverride("font_hover_color", active ? Ink : Ivory);
    }

    Button Btn(string text, float x, float y, float width, float height, Action press)
    {
        var button = new Button { Text = text, MouseDefaultCursorShape = CursorShape.PointingHand, FocusMode = FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size",16);
        button.AddThemeStyleboxOverride("pressed",Box(Ink,Gold));
        button.AddThemeColorOverride("font_pressed_color",Gold);
        Highlight(button,false);
        button.Pressed += press;
        return Place(button,x,y,width,height);
    }

    void BuildStage(Look look)
    {
        Fill(Ivory,0,0,736,800).Material = new ShaderMaterial { Shader = new Shader { Code = """
            shader_type canvas_item;
            void fragment(){
                vec2 p = (UV - vec2(.5,.445)) * vec2(.92,1.);
                float grain = fract(sin(dot(floor(UV*920.), vec2(35.7,73.12)))*10491.);
                float a = atan(p.y,p.x);
                float r = length(p) + .003*sin(9.*a) + .0015*sin(38.*a) + .002*grain;
                vec3 paper = mix(vec3(.98,.96,.91),vec3(.69,.72,.74),smoothstep(.07,.78,r));
                vec3 ink = mix(paper,vec3(.76,.24,.17),.93*(1.-smoothstep(.213,.215,r)));
                if(abs(r-.237)<.005 && cos(2.5*a)>.07) ink *= .4;
                if(abs(length(p)-.26)<.0008) ink *= .7;
                float d = length((UV-vec2(.5,.663))*vec2(6.,50.));
                COLOR = vec4(ink*(1.-.33*exp(-d*d))+.04*(grain-.5),1.);
            }
            """ }};
        var root = new Node3D { PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
        stage.AddChild(root);
        stage.AddChild(new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Current = true,
            Size = 4.12f, Position = new(0,1.43f,6) });
        stage.AddChild(new WorldEnvironment { Environment = new Godot.Environment {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Transparent,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new("c9d8fa"), AmbientLightEnergy = .63f } });
        stage.AddChild(new DirectionalLight3D { RotationDegrees = new(-38,-28,0), LightColor = new("fff1d9"), LightEnergy = 1.08f });
        stage.AddChild(new DirectionalLight3D { RotationDegrees = new(-24,155,0), LightColor = new("adcffa"), LightEnergy = .75f });
        fighter = new Actor(root,1,"",look:look);
        var view = Place(new TextureRect { Texture = stage.GetTexture(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseDefaultCursorShape = CursorShape.Drag },0,74,736,540);
        view.GuiInput += input => {
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left } b) dragging = b.Pressed;
            if (dragging && input is InputEventMouseMotion m) heading -= m.Relative.X * .011f;
        };
        Text("SOUL REAPER    /    KENDO",36,24,450,22,13,Ink);
        title = Text("",34,46,500,54,34,Ink,true);
        Text("DRAG TO ROTATE",535,24,165,22,13,Ink).HorizontalAlignment = HorizontalAlignment.Right;
        Text("GROUND COMBO",36,574,192,24,14,Ink);
        duration = Text("",230,574,470,24,14,Ink);
        duration.HorizontalAlignment = HorizontalAlignment.Right;
        for (int i = 0; i < 3; i++)
        {
            int x = 36 + i*226;
            names[i] = Text("",x,607,214,34,18,Ink,true);
            Fill(new Color("a1a39f"),x,657,212,5);
            progress[i] = Fill(Vermilion,x,657,0,5);
            contacts[i] = Fill(Ink,x,652,3,15);
        }
        Btn("Replay",36,706,150,48,Replay);
        pause = Btn("Pause",198,706,150,48,TogglePause);
        speed = Btn("Half speed",360,706,164,48,()=>{
            slow = !slow;
            speed.Text = slow ? "Normal speed" : "Half speed";
        });
        Btn("Reset view",536,706,164,48,()=>heading=.62f);
    }

    void BuildSheet()
    {
        Fill(new("131a25"),736,0,544,800);
        Text("Sword styles",772,27,464,50,33,Ivory,true);
        Text("Choose a style with 1–5 or click to preview.",773,82,476,25,16,Muted);
        for (int i = 0; i < styles.Length; i++)
        {
            int index = i;
            int y = 126 + i*53;
            var button = Btn($"0{i+1}      {Kendo.Styles[i].Name}",772,y,472,45,()=>SelectStyle(index));
            button.Alignment = HorizontalAlignment.Left;
            styles[i] = button;
            if (i == equipped)
            {
                Fill(Ink,1120,y+9,111,27);
                Text("EQUIPPED",1120,y+9,111,27,12,Gold).HorizontalAlignment = HorizontalAlignment.Center;
            }
        }
        description = Text("",773,394,468,68,17,Ivory);
        description.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Text("GROUND ATTACKS",773,471,220,22,13,Gold);
        Text("VS. EQUIPPED",1094,471,150,22,13,Gold).HorizontalAlignment = HorizontalAlignment.Right;
        string[] keys = ["Damage per hit", "Combo duration", "Reach", "Parry window"];
        for (int i = 0; i < keys.Length; i++)
        {
            int y = 500+i*34;
            Fill(Edge,773,y,471,1);
            Text(keys[i],773,y,180,34,16,Muted);
            values[i] = Text("",965,y,119,34,16,Ivory);
            differences[i] = Text("",1090,y,154,34,16,Muted);
            differences[i].HorizontalAlignment = HorizontalAlignment.Right;
        }
        Text("Only Soul Reapers use sword styles. You can equip one before awakening.",773,645,470,47,15,Muted)
            .AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Btn("Esc    Back",772,706,152,48,dismiss);
        apply = Btn("Equip style",936,706,308,48,Confirm);
        Highlight(apply,true);
    }

    void Confirm()
    {
        if (selected == equipped) dismiss();
        else equip(selected);
    }

    void SelectStyle(int index)
    {
        selected = index;
        fighter.SwordStyle = index;
        var style = Kendo.Styles[index];
        var current = Kendo.Styles[equipped];
        for (int i = 0; i < styles.Length; i++) Highlight(styles[i],i == index);
        title.Text = style.Name;
        description.Text = style.Description;
        apply.Text = index == equipped ? "Keep current style" : "Equip " + style.Name;
        float total = 0, baseline = 0;
        for (int i = 0; i < 3; i++)
        {
            var beat = beats[i] = AttackBeat.Sword(index,i+1);
            total += beat.Recovery;
            baseline += AttackBeat.Sword(equipped,i+1).Recovery;
            names[i].Text = $"0{i+1}   {beat.Name}";
            contacts[i].Position = new(36+i*226+212*beat.Contact/beat.Recovery,652);
        }
        duration.Text = $"{total:0.00} s    /    Black ticks mark hits";
        Compare(0,$"{style.Damage}%",style.Damage-current.Damage," pts");
        Compare(1,$"{total:0.00} s",total-baseline," s",true);
        Compare(2,$"{style.Range:0.##} m",style.Range-current.Range," m");
        Compare(3,$"{style.Parry*1000:0} ms",Mathf.Round(1000*(style.Parry-current.Parry))," ms");
        Replay();
    }

    void Compare(int i, string text, float delta, string unit, bool lowerBetter = false)
    {
        values[i].Text = text;
        bool same = Mathf.Abs(delta) < .001f;
        differences[i].Text = same ? "—" : delta.ToString("+0.##;-0.##") + unit;
        differences[i].AddThemeColorOverride("font_color",same ? Muted : (delta < 0) == lowerBetter ? Gain : Loss);
    }

    void TogglePause()
    {
        paused = !paused;
        pause.Text = paused ? "Resume" : "Pause";
    }

    void Replay()
    {
        if (paused) TogglePause();
        fighter.CancelStrike();
        SwitchBeat(-1);
        elapsed = 0;
    }

    void SwitchBeat(int next)
    {
        step = next;
        if (step is >= 0 and < 3) fighter.BeginStrike(step+1);
        for (int i = 0; i < beats.Length; i++)
        {
            progress[i].Size = new(i < step ? 212 : 0,5);
            names[i].AddThemeColorOverride("font_color",step == i ? Vermilion : Ink);
        }
    }

    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey { Pressed:true, Echo:false } key || IsQueuedForDeletion()) return;
        int index = (int)key.Keycode - (int)Key.Key1;
        if (Kendo.Valid(index)) SelectStyle(index);
        else if (key.Keycode == Key.Space) TogglePause();
        else if (key.Keycode == Key.Enter) Confirm();
        else if (key.Keycode == Key.Escape) dismiss();
        else return;
        GetViewport().SetInputAsHandled();
    }

    public override void _Process(double delta)
    {
        fighter.Root.Rotation = Vector3.Up * (Mathf.Pi + heading);
        if (paused) return;
        float dt = Mathf.Min(.05f,(float)delta) * (slow ? .5f : 1f);
        // Split a frame at the recovery boundary so the hit ticks and the actor use the same clock.
        float length = step < 0 ? .26f : step == 3 ? 1.1f : beats[step].Recovery;
        if (elapsed + dt >= length)
        {
            float tail = length - elapsed;
            clock += tail;
            fighter.Pose(clock,tail,false);
            dt = Mathf.Max(0,dt-tail);
            elapsed = 0;
            SwitchBeat((step+1)%4);
        }
        clock += dt;
        elapsed += dt;
        fighter.Pose(clock,dt,false);
        if (step is >= 0 and < 3) progress[step].Size = new(212 * elapsed / beats[step].Recovery,5);
    }
}
