using Godot;
using System;
using Slot = Adventure.CharacterArchive<Adventure.Wardrobe>.Slot;

namespace Adventure;

public partial class Expedition
{
    readonly CharacterArchive<Wardrobe> characters = new(ProjectSettings.GlobalizePath("user://"), Wardrobe.ValidateSave);
    string? characterPath;

    bool SaveAppearance(Wardrobe look) =>
        characterPath != null && characters.Write(characterPath, j, look);

    bool SaveCharacter() => SaveAppearance(wardrobe);

    void SaveAndQuit()
    {
        if (SaveCharacter()) { saveAt = 0; GetTree().Quit(); return; }
        var list = Menu("Could not save", "Check disk access and try again. Quitting now will lose unsaved progress.");
        Button(list, "Try again", SaveAndQuit);
        Button(list, "Back", MainMenu);
        Button(list, "Quit without saving", () => { saveAt = 0; GetTree().Quit(); });
    }

    bool JourneyMenuBack()
    {
        if (panel is Studio { CreationRoute: > 0 } studio) { ChooseJourney(studio.CreationRoute); return true; }
        if (panel is not OriginMenu picker) return false;
        picker.Back();
        return true;
    }

    OriginMenu Picker()
    {
        Close();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        var picker = new OriginMenu();
        menus.AddChild(picker);
        panel = picker;
        return picker;
    }

    List<Slot> ExistingCharacters() => characters.List(() =>
        Wardrobe.Read(ProjectSettings.GlobalizePath("user://wardrobe-v1.json")) ?? new Wardrobe());

    void OpenJourneys()
    {
        if (duel || j.IsTestRun) return;
        if (Online || OnlineBusy) { OpenOnline(); return; }
        var slots = ExistingCharacters();
        if (slots.Count == 0 && characterPath == null) { ChooseJourney(1, false); return; }
        Picker().ShowCharacters(slots, characterPath, characters.Unreadable, Close,
            () => ChooseJourney(Math.Max(1, j.Route), true), slot =>
            {
                if (slot.Path == characterPath) { Close(); return true; }
                if (characterPath != null && !SaveCharacter()) return false;
                if (slot.Legacy && !characters.Write(slot.Path, slot.Journey, slot.Wardrobe, false)) return false;
                EnterJourney(slot.Path, slot.Journey, slot.Wardrobe);
                return true;
            });
    }

    void ChooseJourney(int highlight, bool? returnToSaves = null)
    {
        bool canReturn = returnToSaves ?? (characterPath != null || ExistingCharacters().Count > 0);
        Picker().ShowOrigins(highlight, characters.Unreadable, canReturn ? OpenJourneys : null, route =>
        {
            Close();
            Input.MouseMode = Input.MouseModeEnum.Visible;
            var studio = new Studio { SwordStyle = swordStyle, CreationRoute = route };
            panel = studio;
            menus.AddChild(studio);
            studio.Open(Wardrobe.Starter(route), Journey.StartForm(route), updated =>
            {
                if (panel != studio || characterPath != null && !SaveCharacter()) return false;
                var next = Journey.Begin(route);
                if (characters.Create(next, updated) is not {} path) return false;
                EnterJourney(path, next, updated);
                return true;
            }, () => ChooseJourney(route, canReturn));
        });
    }

    void EnterJourney(string path, Journey next, Wardrobe appearance)
    {
        Close();
        saveAt = trainingHintUntil = 0;
        hud.TrainingHint = "";
        j = next;
        wardrobe = appearance;
        characterPath = path;
        Build();
        if (j.OpeningActive) return;
        Notify("Journey loaded   ·   " + wardrobe.Name);
        if (j.InTraining) Practice();
        if (j.StoryChapter == 0) OpenStory();
    }
}

internal sealed partial class OriginMenu : Control
{
    static readonly Color Ink = new("0e1622"), Paper = new("fff4db"), Gold = new("f1c883"), Muted = new("bccbde");
    static readonly string[] Styles = ["", "Swordplay  /  counters", "Archery  /  precision", "Predation  /  sustain",
        "Brawling  /  control", "Swordplay  /  ranged bursts"];
    static readonly string[] Mentors = ["", "Parry with Bellflower in your Inner World.",
        "Earn four Schrifts through trick shots.", "Hunt and mutate on the way to Vasto Lorde.",
        "Master a keepsake tied to your past.", "Shape your release with three beast aspects."];
    readonly Control page = new() { Size = new(1280, 800) };
    readonly Font serif = new SystemFont { FontNames = ["Georgia", "Times New Roman"], FontWeight = 700 };
    readonly SubViewport stage = new() { OwnWorld3D=true, TransparentBg=true, Msaa3D=Viewport.Msaa.Msaa4X };
    readonly Camera3D lens = new() { Projection=Camera3D.ProjectionType.Orthogonal, Current=true };
    readonly Node3D mount = new();
    readonly ShaderMaterial backdrop = new() { Shader=GD.Load<Shader>("res://shaders/origin.gdshader") };
    Actor? preview;
    float clock, angle, turn;
    bool dragging;

    Label Caption(Control parent, string text, float x, float y, float w, float h, int size, Color color, bool title = false)
    {
        var label = new Label { Text = text, Position = new(x,y), Size = new(w,h),
            MouseFilter = MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = color };
        label.AddThemeFontSizeOverride("font_size", size);
        if (title) label.AddThemeFontOverride("font", serif);
        parent.AddChild(label);
        return label;
    }
    static StyleBoxFlat Plate(Color fill, Color accent) => new() {
        BgColor = fill, BorderWidthLeft = 3, BorderColor = accent
    };
    void SetPreview(int id, Look look, int origin)
    {
        if (preview != null) { mount.RemoveChild(preview.Root); preview.Root.QueueFree(); }
        preview = new Actor(mount,id,"",look:look);
        angle = .23f;
        turn = -.28f;
        preview.AttachPressure();
        lens.Size = id==3 ? 3.45f : 3.12f;
        lens.Position = new(0,id==3 ? 1.14f : 1.01f,5);
        backdrop.SetShaderParameter("sun", new Color(new[]{"","b5362c","346597","9c3338","99622e","65478f"}[origin]));
        _Process(0);
    }
    public override void _Process(double delta)
    {
        clock += (float)delta;
        turn = Mathf.Lerp(turn,angle,1-Mathf.Exp(-12*(float)delta));
        if (preview == null) return;
        preview.Root.Rotation = Vector3.Up*(Mathf.Pi+turn);
        preview.Pose(clock,(float)delta,false);
    }

    void Layout(string heading)
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade = new ColorRect { Color = Ink };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(page);
        void Fit() {
            page.Scale = Vector2.One * Mathf.Min(Size.X / 1280, Size.Y / 800);
            page.Position = (Size - page.Size * page.Scale) / 2;
            stage.Size = (Vector2I)(new Vector2(670,800)*Mathf.Clamp(page.Scale.X*1.4f,1,2));
        }
        Resized += Fit;
        Fit();
        page.AddChild(new ColorRect { Material=backdrop, Size=new(670,800) });
        AddChild(stage);
        stage.AddChild(lens);
        stage.AddChild(mount);
        stage.PhysicsInterpolationMode=PhysicsInterpolationModeEnum.Off;
        stage.AddChild(new DirectionalLight3D{RotationDegrees=new(-36,-28,0),LightColor=new Color("fff1d9"),LightEnergy=1.08f});
        stage.AddChild(new DirectionalLight3D{RotationDegrees=new(-24,155,0),LightColor=new Color("adcffa"),LightEnergy=.75f});
        var render = new TextureRect { ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize, Texture=stage.GetTexture(), Size=new(670,800),
            MouseDefaultCursorShape=CursorShape.Drag };
        page.AddChild(render);
        render.GuiInput += e => {
            if (e is InputEventMouseButton { ButtonIndex:MouseButton.Left } b) dragging=b.Pressed;
            if (dragging && e is InputEventMouseMotion motion) angle-=motion.Relative.X*.012f;
        };

        Caption(page,"THE MISSING BELL     /     "+heading,38,30,566,26,15,Ink);
        nameLabel=Caption(page,"",36,52,610,74,48,Ink,true);
        Caption(page,"DRAG TO ROTATE",38,742,210,25,13,Ink);
        number=Caption(page,"",285,742,347,25,14,Ink);
        number.HorizontalAlignment=HorizontalAlignment.Right;
    }

    Label nameLabel=null!, number=null!;
    Action? goBack;
    public void Back() => goBack?.Invoke();

    Button ActionButton(string text, int x, int width, Action action, bool primary=false)
    {
        var button = new Button { Text=text, Position=new(x,690), Size=new(width,56), MouseDefaultCursorShape=CursorShape.PointingHand };
        button.AddThemeStyleboxOverride("normal",Plate(primary?Gold:new("192535"),primary?Paper:new("39495b")));
        button.AddThemeStyleboxOverride("hover",Plate(primary?Paper:new("29384c"),Gold));
        button.AddThemeColorOverride("font_color",primary?Ink:Paper);
        button.AddThemeColorOverride("font_hover_color",primary?Ink:Gold);
        button.Pressed += action;
        page.AddChild(button);
        return button;
    }

    void Card(Control parent, ButtonGroup group, int y, int form, Look look, string title, string detail,
        string state, bool active, Action select)
    {
        var tint = look.AuraColor.Lightened(.45f);
        var card = new Button { ToggleMode=true, ButtonGroup=group, Position=new(0,y), Size=new(515,70),
            MouseDefaultCursorShape=CursorShape.PointingHand };
        parent.AddChild(card);
        card.AddThemeStyleboxOverride("normal",Plate(new("192535"),new("39495b")));
        card.AddThemeStyleboxOverride("hover",Plate(new("29384c"),tint));
        card.AddThemeStyleboxOverride("pressed",Plate(new Color("202f44").Lerp(tint,.15f),tint));
        card.AddThemeStyleboxOverride("hover_pressed",Plate(new Color("202f44").Lerp(tint,.18f),tint));
        var icon = new SoulIcon();
        card.AddChild(icon);
        var badge = SoulIcon.Badge(icon.Render(form,look),56,tint);
        card.AddChild(badge);
        badge.Position = new(15,7);
        var name=Caption(card,title,86,6,280,32,21,Paper,true);
        name.AutowrapMode=TextServer.AutowrapMode.Off;
        name.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        Caption(card,detail,86,36,330,24,15,Muted);
        Caption(card,state,366,16,131,36,15,tint).HorizontalAlignment=HorizontalAlignment.Right;
        card.Pressed+=select;
        if (active) { card.ButtonPressed=true; select(); }
    }

    void Footer(int unreadable, string tip)
    {
        Caption(page,unreadable>0?$"Could not read {unreadable} save file(s). Originals kept on disk.":tip,
            716,751,528,35,14,unreadable>0?Gold:Muted);
    }

    public void ShowOrigins(int highlight, int unreadable, Action? back, Action<int> create)
    {
        goBack=back;
        Layout("ORIGINS");
        Caption(page,"01    /    CHOOSE YOUR PATH",715,31,505,22,14,Gold);
        var title=Caption(page,"",714,60,528,51,32,Paper,true);
        var story=Caption(page,"",716,113,519,79,17,Muted);
        var power=Caption(page,"",716,603,524,39,16,Gold);
        var mastery=Caption(page,"",716,637,524,34,16,Muted);
        int selected=highlight;
        var start=ActionButton("",873,358,()=>create(selected),true);
        ActionButton(back==null?"Quit game":"Characters",716,145,back??(()=>GetTree().Quit()));
        Footer(unreadable,"Each origin has its own story. Press G in the field to try its fighting styles.");
        var cards = new Control { Position=new(716,210), Size=new(515,390) };
        page.AddChild(cards);
        var group = new ButtonGroup();
        for (int route=1; route<=Journey.RouteCount; route++)
        {
            int id=route, form=Journey.StartForm(id);
            var item=Journey.Begin(id);
            var look=Wardrobe.Starter(id).Forms[form];
            Card(cards,group,(id-1)*78,form,look,Journey.RouteName(id),Styles[id],$"0{id}",id==highlight,()=>
            {
                selected=id;
                SetPreview(form,look,id);
                number.Text=item.OpeningPlace.ToUpperInvariant();
                nameLabel.Text=Journey.RouteName(id);
                title.Text=item.OpeningTitle;
                story.Text=Journey.OriginText(id);
                power.Text=(form==0?"Human start     /     Awaken to ":"First arts     /     ")+Journey.ArtName(id,0)+"    +    "+Journey.ArtName(id,1);
                mastery.Text=Mentors[id];
                start.Text="Create "+Journey.RouteName(id);
            });
        }
    }

    public void ShowCharacters(List<Slot> slots, string? current, int unreadable, Action close, Action create, Func<Slot,bool> play)
    {
        goBack=current==null?null:close;
        Layout("CHARACTERS");
        Caption(page,"CONTINUE    /    LOCAL SAVES",715,31,505,22,14,Gold);
        Caption(page,"Choose a character",714,60,528,51,32,Paper,true);
        var location=Caption(page,"",716,116,516,32,18,Gold);
        var objective=Caption(page,"",716,149,516,46,16,Muted);
        var info=Caption(page,"",716,599,518,35,16,Muted);
        Slot? selected=null;
        ActionButton(current==null?"Quit game":"Back",716,105,goBack??(()=>GetTree().Quit()));
        ActionButton("New character",831,170,create);
        var start=ActionButton("Load character",1011,220,()=>
        {
            if (selected!=null && !play(selected)) info.Text="Could not save. Check disk access and try again.";
        },true);
        Footer(unreadable,"Progress saves automatically. Loading returns you to the last checkpoint.");
        if (slots.Count==0)
        {
            start.Disabled=true;
            location.Text="No readable characters found";
            return;
        }
        var cards=new Control { Position=new(716,210), Size=new(515,390) };
        page.AddChild(cards);
        const int count=5;
        int pages=(slots.Count+count-1)/count;
        var position=Caption(page,"",716,638,220,35,15,Muted);
        var prev=new Button{Text="Previous",Position=new(987,638),Size=new(118,35)};
        var next=new Button{Text="Next",Position=new(1113,638),Size=new(118,35)};
        page.AddChild(prev);
        page.AddChild(next);
        prev.Visible=next.Visible=pages>1;
        int currentPage=0;
        int initial=Math.Max(0,slots.FindIndex(s=>s.Path==current));
        prev.Pressed+=()=>Populate(currentPage-1);
        next.Pressed+=()=>Populate(currentPage+1);
        Populate(initial/count);

        void Populate(int index)
        {
            currentPage=index;
            prev.Disabled=index==0;
            next.Disabled=index==pages-1;
            position.Text=pages>1?$"Page {index+1} of {pages}":"";
            foreach (var child in cards.GetChildren()) { cards.RemoveChild(child); child.QueueFree(); }
            var group=new ButtonGroup();
            int first=index*count;
            for (int i=first; i<Math.Min(slots.Count,first+count); i++)
            {
                var slot=slots[i];
                var journey=slot.Journey;
                int form=journey.Awakened?journey.Route:0;
                var look=slot.Wardrobe.Forms[form];
                string place=journey.OpeningActive?journey.OpeningPlace:journey.RealmName;
                bool active=slot.Path==current;
                string origin=Journey.RouteName(journey.Route);
                Card(cards,group,(i-first)*78,form,look,slot.Wardrobe.Name,origin+"    /    "+place,
                    active?"Playing now":$"Level {journey.Level}",i==(index==initial/count?initial:first),()=>
                {
                    selected=slot;
                    SetPreview(form,look,journey.Route);
                    nameLabel.Text=slot.Wardrobe.Name;
                    float width=serif.GetStringSize(nameLabel.Text,fontSize:48).X;
                    nameLabel.AddThemeFontSizeOverride("font_size",width>610?(int)(48*610/width):48);
                    number.Text=origin.ToUpperInvariant();
                    location.Text=(journey.OpeningActive?journey.OpeningTitle:journey.Title)+"    /    "+place;
                    objective.Text=journey.OpeningActive?journey.OpeningGoal:journey.Objective.Split('\n')[0];
                    info.Text=slot.Legacy?"Legacy journey    /    Loading creates a separate copy.":
                        $"Saved {slot.Modified:MMM d, yyyy · h:mm tt}    /    {journey.Coins} coins    /    Story {journey.StoryChapter} of {Journey.StoryLength}";
                    start.Text=active?"Resume":"Load character";
                });
            }
        }
    }
}
