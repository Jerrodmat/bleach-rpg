using Godot;
using System;

namespace Adventure;

/// <summary>A mouse-transparent gameplay layer. The controller owns all values and timers.</summary>
public partial class AdventureHud : CanvasLayer
{
    public string PlayerName = "", Race = "", Zone = "", QuestTitle = "", Objective = "";
    internal StoryGuide? Tracked;
    internal string Bearing = "";
    internal string PendingReleaseQuest = "";
    internal int NewTechniqueCount;
    internal string NewCoreArtLabel="";
    internal bool OpeningScene, AcademyArrival, Fighting, Rehearsing;
    internal string Stakes="",Reward="";
    internal void Track(StoryGuide step,string bearing)
    {
        Tracked=step;
        QuestTitle=step.Heading;
        Objective=step.Instruction;
        Bearing=bearing;
    }
    public string Prompt = "", TargetName = "", Message = "", CombatHint = "", BuildHint = "", TrainingHint = "";
    public int Level = 1;
    public int ArtRoute;
    internal Motif? SchoolIcon, DisciplineIcon;
    internal string RecastName="";
    internal bool SchoolLinkReady;
    public float StepCharge;
    public bool TravelStep;
    public float Stamina;
    public string MovementLine = "";
    public string ReleaseLabel = "";
    public string MasteryLabel = "";
    public string PressureHint = "";
    public string FieldNotice = "";
    public bool FieldAlert;
    public string GuardianHint = "";
    public string GuardianSealHint = "";
    public bool GuardianEncounter;
    public int SealedSlot,PrimedSealSlot;
    public float ReleaseFraction, ReleaseSeconds;
    public int StepCost;
    readonly SoulIcon portrait=new();
    TextureRect? badge;
    public void SetPortrait(int route,Look look){
        badge?.QueueFree();
        badge=SoulIcon.Badge(portrait.Render(route,look),68,look.AuraColor);
        _canvas.AddChild(badge);badge.Position=new(18,17);
    }
    public Color ArtTint;
    public float Hp, MaxHp, Energy, MaxEnergy, Xp, NextXp, TargetHp, TargetMaxHp;
    internal float TargetDistance=-1;
    public string[] SkillNames = [];
    public int[] SkillIds = [];
    public float[] ExtraCooldowns = [];
    public float[] Cooldowns = [];
    public string[] Controls = ["LMB Strike", "RMB Guard", "Shift Dash", "E Interact", "J Journal", "P Multiplayer"];

    private static readonly Color Ink = new("0b1c24");
    private static readonly Color Wash = new("0a1824bd");
    private static readonly Color Paper = new("f5faf9");
    private static readonly Color Muted = new("d3dede");
    private static readonly Color Red = new("ff9181");
    private static readonly Color Spirit = new("a9f6dc");
    private static readonly Color Gold = new("ffe0a1");
    private static readonly Color[] Tints = [Spirit, Gold, new("b5e3ff"), Gold];
    private readonly Node2D _canvas = new() { Name = "Ink" };
    private Font _body = null!, _heading = null!;
    private int _lastHash;
    private float _width, _height;

    public override void _Ready()
    {
        Layer = 5;
        _body = new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = 0.1f };
        _heading = new FontVariation { BaseFont = ThemeDB.FallbackFont, VariationEmbolden = .32f };
        _canvas.Draw += Paint;
        AddChild(portrait);
        AddChild(_canvas);
        _Process(0);
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        // Cache the draw list between changes, including edits to arrays made in place.
        var viewport = GetViewport().GetVisibleRect().Size;
        if (viewport.X <= 0 || viewport.Y <= 0) return;
        var hash = new HashCode();
        hash.Add(viewport);
        hash.Add(HashCode.Combine(PlayerName, Race, Zone, QuestTitle, Objective, Prompt, TargetName, Message));
        hash.Add(HashCode.Combine(Tracked,Bearing,OpeningScene,Fighting,Rehearsing,Stakes,Reward,AcademyArrival));
        hash.Add(PendingReleaseQuest);
        hash.Add(NewTechniqueCount);
        hash.Add(NewCoreArtLabel);
        hash.Add(HashCode.Combine(Hp, MaxHp, Energy, MaxEnergy, Xp, NextXp, TargetHp, TargetMaxHp));
        hash.Add(TargetDistance);
        hash.Add(LockMark);
        hash.Add(Level);
        hash.Add(ArtTint);
        hash.Add(ArtRoute);
        hash.Add(SchoolIcon);
        hash.Add(RecastName);
        hash.Add(SchoolLinkReady);
        hash.Add(DisciplineIcon);
        hash.Add(StepCharge);
        hash.Add(TravelStep);
        hash.Add(MovementLine);
        hash.Add(MovementCue);
        hash.Add(FlightFuel);
        hash.Add(AirWalkTime);
        hash.Add(Mathf.RoundToInt(Stamina));
        hash.Add(ReleaseFraction);
        hash.Add(ReleaseLabel);
        hash.Add(MasteryLabel);
        hash.Add(PressureHint);
        hash.Add(FieldNotice);
        hash.Add(FieldAlert);
        hash.Add(GuardianHint);
        hash.Add(GuardianSealHint);
        hash.Add(GuardianEncounter);
        hash.Add(IdentityLine);
        hash.Add(SealedSlot);
        hash.Add(PrimedSealSlot);
        hash.Add(ReleaseSeconds);
        hash.Add(Sensing);
        if (Sensing)
        {
            hash.Add(NearestRoost);
            foreach (var point in Signals) hash.Add(point);
        }
        hash.Add(StepCost);
        hash.Add(CombatHint);
        hash.Add(BuildHint);
        hash.Add(TrainingHint);
        foreach (string s in Controls) hash.Add(s);
        foreach (string s in SkillNames) hash.Add(s);
        foreach (int id in SkillIds) hash.Add(id);
        foreach (float t in ExtraCooldowns) hash.Add(Mathf.CeilToInt(t * 10));
        foreach (float t in Cooldowns) hash.Add(Mathf.CeilToInt(t * 10));
        int next = hash.ToHashCode();
        if (next == _lastHash && _width > 0) return;
        _lastHash = next;
        float scale = HudScale(viewport);
        _canvas.Scale = Vector2.One * scale;
        _width = viewport.X / scale;
        _height = viewport.Y / scale;
        SyncDefenseReadout();
        _canvas.QueueRedraw();
    }

    private void Origin(float x, float y) => _canvas.DrawSetTransform(new(Mathf.Round(x), Mathf.Round(y)));
    private void Box(float x, float y, float w, float h, Color c) => _canvas.DrawRect(new(x, y, w, h), c);
    private void Line(float x, float y, float u, float v, Color c, float weight = 1)
        => _canvas.DrawLine(new(x, y), new(u, v), c, weight, true);
    private void Shape(Color c, params ReadOnlySpan<float> xy)
    {
        Span<Vector2> points = stackalloc Vector2[xy.Length / 2];
        for (int i = 0; i < points.Length; i++) points[i] = new(xy[2 * i], xy[2 * i + 1]);
        _canvas.DrawColoredPolygon(points, c, ReadOnlySpan<Vector2>.Empty, null);
    }
    private void Diamond(float x, float y, float r, Color c)
        => Shape(c, x, y-r, x+r, y, x, y+r, x-r, y);

    private static float Width(Font font, string text, int size) => font.GetStringSize(text, fontSize: size).X;
    private void Text(string value, float x, float y, int size, Color color, float width,
        HorizontalAlignment align = HorizontalAlignment.Left, bool heading = false)
    {
        if (string.IsNullOrEmpty(value)) return;
        var font = heading ? _heading : _body;
        while (size > 12 && Width(font, value, size) > width) size--;
        if (Width(font, value, size) > width)
        {
            int end = value.Length;
            while (end > 0 && Width(font, value[..end] + "…", size) > width) end--;
            value = value[..end] + "…";
        }
        _canvas.DrawStringOutline(font, new(x, y), value, align, width, size, 3, new Color(Ink,.55f));
        _canvas.DrawString(font, new(x, y), value, align, width, size, color);
    }

    // Soft transitions over the playfield, leaving the center clear.
    private void Fade(float x, float y, float w, float h, Color start, Color end, bool vertical = false)
    {
        ReadOnlySpan<Vector2> corners = [new(x,y), new(x+w,y), new(x+w,y+h), new(x,y+h)];
        ReadOnlySpan<Color> colors = [start, vertical ? start : end, end, vertical ? end : start];
        _canvas.DrawPolygon(corners, colors, ReadOnlySpan<Vector2>.Empty, null);
    }

    private void Ribbon(float x, float y, float w, float h, float fade = 48)
    {
        Fade(x-fade, y, fade, h, new Color(Wash, 0), Wash);
        Box(x, y, w, h, Wash);
        Fade(x+w, y, fade, h, Wash, new Color(Wash, 0));
    }

    // The active direction takes precedence over flavor and generic advice.
    // Keep the resolved objective untouched for the journal and party credit.
    private bool Directing => GuardianEncounter &&
        (GuardianHint.Length>0||GuardianSealHint.Length>0) && !OpeningScene;

    private void Paint()
    {
        // The first character load can reveal the layer before it has a viewport size.
        if (_width <= 0 || _height <= 0) return;
        Origin(0,0);
        _compactLayout=CompactField?BuildCompactField(GetViewport().GetVisibleRect().Size):null;
        float top=_compactLayout!=null?96:AcademyArrival?134:168;
        float bottomWash=_compactLayout!=null?116:150;
        Fade(0,0,_width,top,new Color(Ink,AcademyArrival?.53f:.69f),new Color(Ink,0),true);
        if(!AcademyArrival) Fade(0,_height-bottomWash,_width,bottomWash,new Color(Ink,0),new Color(Ink,.7f),true);
        DrawFocusLockMark();
        DrawPlayer();
        if(!Directing && _compactLayout==null) DrawIdentity();
        DrawQuest();
        DrawLocation();
        if (!OpeningScene || Fighting) DrawSkills();
        DrawControls();
        if (Sensing) DrawSense();
        float guardianY=FieldNotice.Length>0?136:113;
        if(GuardianHint.Length>0)Notice(GuardianHint,guardianY,new("efcaff"),16);
        if(GuardianSealHint.Length>0)
            Notice(GuardianSealHint,guardianY+(GuardianHint.Length>0?35:0),
                PrimedSealSlot>0?Gold:new Color("efcaff"),15);
        // Anchor timing cues above the skills. Other notices stack upward.
        float bottom = _height - 112;
        if (CombatHint.Length > 0 && !Directing)
        {
            bottom -= 35;
            if (defenseReadout?.Visible != true)
                Notice(CombatHint, bottom, Gold, 17);
        }
        if (Prompt.Length > 0) DrawPrompt(bottom -= 44);
        if (Message.Length > 0 && !Directing)
        {
            int split = Width(_heading,Message,16)>_width-472 ? Message.IndexOf('·',Message.Length/2) : -1;
            if(split>0)
            {
                Notice(Message[..split].Trim(),bottom-70,Paper,16);
                Notice(Message[(split+1)..].Trim(),bottom-38,Gold,16);
            }
            else Notice(Message, bottom - 38, Paper, 16);
        }
    }

    private void Notice(string value, float y, Color color, int size)
    {
        float w = Mathf.Clamp(Width(_heading, value, size) + 32, 132, _width - 440);
        Origin(_width / 2, y);
        Ribbon(-w/2, 0, w, 32);
        Diamond(-w/2,16,3,Gold);
        Diamond(w/2,16,3,Gold);
        Text(value, -w/2+12, 22, size, color, w-24, HorizontalAlignment.Center, true);
    }

    private void DrawPlayer()
    {
        Origin(24, 23);
        if(_compactLayout==null && !Directing && !Sensing && (BuildHint.Length>0 || TrainingHint.Length>0))
        {
            int height=ReleaseLabel.Length>0?79:AcademyArrival && TrainingHint.Length==0?24:48;
            Fade(54,81,28,height,new Color(Ink,0),new Color(Ink,.67f));
            Fade(82,81,312,height,new Color(Ink,.67f),new Color(Ink,0));
        }
        if (PlayerName.Length > 0)
        {
            Text(PlayerName, 73, 16, 19, Paper, 126, heading: true);
            Text(Race.ToUpperInvariant(), 200, 15, 12, Gold, 117, HorizontalAlignment.Right);
        }
        else Text(Race, 73, 16, 19, Paper, 235, heading: true);
        Gauge(27, "HP", Hp, MaxHp, Hp < MaxHp * .25f ? Red : Spirit, 6);
        Gauge(46, "SP", Energy, MaxEnergy, new("a2d6ff"), 4);
        Gauge(65, "XP", Xp, NextXp, Gold, 3);

        Vector2 center = new(28,39);
        _canvas.DrawCircle(center,29,Wash,true,-1,true);
        _canvas.DrawCircle(center,29,new Color(Gold,.55f),false,1,true);
        _canvas.DrawArc(center,32,.4f,Mathf.Pi-.4f,32,Gold,1,true);
        _canvas.DrawArc(center,32,Mathf.Pi+.4f,Mathf.Tau-.4f,32,Gold,1,true);
        Diamond(28,7,4,Gold);
        Diamond(28,71,3,Gold);
        Box(-1,62,58,19,Ink);
        Text("LV "+Level, -1,76,13,Gold,58,HorizontalAlignment.Center,true);
        if(_compactLayout is {} compact){DrawCompactPlayerDetails(compact);return;}
        if(!Directing)Text(BuildHint, 79, 98, 14, Gold, 240, heading:true);
        if (!Sensing) Text(PressureHint, 79, 193, 14, Spirit, 293, heading:true);
        if(!Directing)Text(TrainingHint, 79, 120, 14, Spirit, 270, heading:true);
        if (ReleaseLabel.Length > 0)
        {
            var tint = ArtTint.Lightened(.5f);
            string status = ReleaseSeconds > 0 ? $"{Mathf.CeilToInt(ReleaseSeconds)} s" :
                ReleaseFraction >= 1 ? "READY" : $"{Mathf.RoundToInt(ReleaseFraction*100)}%";
            Text("V   " + ReleaseLabel, 79, 144, 14, tint, 185, heading:true);
            Text(status, 264, 144, 13, Gold, 53, HorizontalAlignment.Right);
            Meter(79, 151, 238, 4, ReleaseFraction, 1, tint);
        }
    }

    private void Gauge(float y, string label, float current, float max, Color tint, int height)
    {
        Text(label, 79, y + 10, 12, tint, 23);
        float top = y + (10 - height) / 2f;
        Meter(105, top, 132, height, current, max, tint);
        Text($"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}", 239, y+10, 12, Paper, 78, HorizontalAlignment.Right);
    }

    private void Meter(float x, float y, float width, float height, float current, float max, Color tint)
    {
        float fill = width * Mathf.Clamp(current / Mathf.Max(max, 1), 0, 1);
        Box(x-1, y-1, width+2, height+2, new Color(Ink,.68f));
        if (fill <= 0) return;
        Fade(x,y,fill,height,tint.Darkened(.2f),tint);
        Box(x+fill-1,y-1,1,height+2,Paper);
    }

    private void DrawQuest()
    {
        if (QuestTitle.Length == 0 && Objective.Length == 0) return;
        Origin(_width - 332, 22);
        System.Collections.Generic.List<string> Wrap(string text,int width,int size)
        {
            var result=new System.Collections.Generic.List<string>();
            foreach (string paragraph in text.Split('\n'))
            {
                string line = "";
                foreach (string word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    string next = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && Width(_body, next, size) > width)
                    {
                        result.Add(line);
                        line = word;
                    }
                    else line = next;
                }
                if (line.Length > 0) result.Add(line);
            }
            return result;
        }
        var lines=Wrap(Objective,Tracked!=null?316:266,15);
        if (Tracked is {} step)
        {
            if(_compactLayout is {} compact){DrawCompactQuest(compact,step);return;}
            if(AcademyArrival)
            {
                // Keep both standards and the blossom bough visible before the first fight.
                Origin(_width-306,18);
                Fade(-64,0,370,80,new Color(Ink,0),new Color(Ink,.8f));
                Text(step.Heading,0,23,19,Paper,278,HorizontalAlignment.Right,true);
                Line(71,32,274,32,new Color(Gold,.65f));
                Diamond(278,32,4,Gold);
                Text(Objective,0,52,16,Spirit,278,HorizontalAlignment.Right,true);
                Text(Bearing+"     ·     J   Journey",0,72,14,Gold,278,HorizontalAlignment.Right,true);
                return;
            }
            Origin(_width-362,22);
            if(Directing)
            {
                // Keep the range/assist status in view for party guardian credit.
                string status=lines.Find(s=>s.StartsWith("Guardian",StringComparison.Ordinal)) ?? "";
                Fade(-16,0,354,status.Length>0?63:38,new Color(Ink,.56f),new Color(Ink,.88f));
                Diamond(7,19,5,Gold);
                Text(step.Title,21,25,16,Paper,295,heading:true);
                if(status.Length>0)Text(status,2,49,15,Spirit,316);
                return;
            }
            bool story=Stakes.Length>0;
            var context=Wrap(Fighting?"":Stakes,316,14);
            int extra=context.Count>0?context.Count*19+9:0;
            float footer = 76+extra+lines.Count*22+(story?25:0);
            Fade(-16,0,354,footer+29,new Color(Ink,.64f),new Color(Ink,.94f));
            Box(-16,0,3,footer+29,Gold);
            Diamond(7,21,6,Gold);
            Diamond(7,21,3,Ink);
            Text(Rehearsing?"MIRROR LAKE":story?"STORY":"OBJECTIVE",21,26,12,Gold,165,heading:true);
            Text($"{step.Done} / {step.Total}",224,27,16,Gold,94,HorizontalAlignment.Right,true);
            Text(step.Heading,2,54,20,Paper,316,heading:true);
            for(int i=0;i<context.Count;i++)Text(context[i],2,77+i*19,14,Muted,316);
            for(int i=0;i<lines.Count;i++)Text(lines[i],2,78+extra+i*22,15,story?Spirit:Muted,316);
            if(story)Text(Reward,2,footer-19,14,Gold,316,heading:true);
            Line(2,footer-8,318,footer-8,new Color(Paper,.23f));
            DrawTrackedBearing(_width-362,22,2,footer+15,174,16);
            bool offer = !Rehearsing && !OpeningScene && !Fighting && !Sensing && PendingReleaseQuest.Length>0;
            string journal = Rehearsing?"Esc   Return":
                offer ? $"J  →  {PendingReleaseQuest}" : "J   Journey";
            Text(journal,183,footer+15,14,offer?Spirit:Gold,135,HorizontalAlignment.Right,true);
            return;
        }
        float h = 41 + lines.Count * 21;
        Fade(-42, -6, 374, h, new Color(Ink,0), new Color(Ink,.56f));
        Diamond(15, 13, 11, Gold);
        Diamond(15, 13, 9, Ink);
        Diamond(15, 13, 5, Gold);
        Line(15, 28, 15, h-12, new Color(Gold,.62f));
        Text(QuestTitle, 36, 19, 19, Gold, 273, heading: true);
        for (int i = 0; i < lines.Count; i++)
            Text(lines[i], 36, 45+i*21, 15, lines[i].StartsWith("◆") ? Spirit : Paper, 266);
    }

    private void DrawLocation()
    {
        Origin(_width / 2, 19);
        if (Zone.Length > 0)
        {
            Fade(-118, 31, 112, 1, new Color(Gold,0), Gold);
            Fade(6, 31, 112, 1, Gold, new Color(Gold,0));
            Diamond(0, 31, 4, Gold);
            Text(Zone, -128, 20, 18, Paper, 256, HorizontalAlignment.Center, true);
        }
        if(FieldNotice.Length>0){
            Ribbon(-151,36,302,26,24);
            Text(FieldNotice,-148,54,14,FieldAlert?Red:Spirit,296,HorizontalAlignment.Center,true);
        }
        if (TargetName.Length == 0) return;
        Origin(_width / 2, FieldNotice.Length>0?86:Zone.Length == 0 ? 24 : 61);
        Ribbon(-132,0,264,41,42);
        int healthWidth=TargetMaxHp>=10000?102:82;
        int distanceWidth=TargetDistance>=0?53:0;
        Text(TargetName, -129, 20, 16, Paper, 258-healthWidth-distanceWidth, heading:true);
        if(distanceWidth>0)Text($"{TargetDistance:0.0} m",127-healthWidth-distanceWidth,20,13,Spirit,distanceWidth,HorizontalAlignment.Right);
        Text($"{Mathf.CeilToInt(TargetHp)} / {Mathf.CeilToInt(TargetMaxHp)}", 129-healthWidth, 20, 13, Muted, healthWidth, HorizontalAlignment.Right);
        Meter(-129, 28, 258, 4, TargetHp, TargetMaxHp, Red);
    }

    private void DrawSkills()
    {
        int count = SkillNames.Length;
        var bar=BuildSkillBar(GetViewport().GetVisibleRect().Size);
        float pitch=bar.Pitch;
        bool field=count==Journey.BarSize;
        for (int i = 0; i < count; i++)
        {
            Vector2 center = bar.Center(i,count);
            Origin(center.X,center.Y);
            string name = SkillNames[i] ?? "";
            int id = field ? SkillIds[i] : i+1;
            if (id==0)
            {
                _canvas.DrawCircle(Vector2.Zero,23,new Color(Ink,.5f),true,-1,true);
                _canvas.DrawArc(Vector2.Zero,23,-2.05f,3.58f,40,new Color(Paper,.42f),1,true);
                Text(Journey.KeyLabel(i),-28,-11,13,Muted,20,HorizontalAlignment.Center);
                Line(-6,0,6,0,Muted); Line(0,-6,0,6,Muted);
                continue;
            }
            float timer=id<=4 ? Cooldowns[id-1] : ExtraCooldowns[id];
            bool again=id==11 && RecastName.Length>0 && timer>0;
            if(again)name=RecastName;
            bool locked = name.StartsWith("Locked", StringComparison.OrdinalIgnoreCase);
            Color tint = locked ? new("9c9fa8") : id==12 ? Gold : ArtTint.A > 0 ? ArtTint : Tints[(id-1)%4];
            _canvas.DrawCircle(Vector2.Zero, 30, new Color(Ink, .9f), true, -1, true);
            _canvas.DrawCircle(Vector2.Zero, 30, tint, false, 1.4f, true);
            _canvas.DrawArc(Vector2.Zero, 33, -.7f, 1.1f, 24, new Color(tint,.7f), 1, true);
            if (!locked) SkillGlyph.Draw(_canvas,Vector2.Zero,25,ArtRoute,id,tint,id==14?DisciplineIcon:SchoolIcon);
            if (locked)
            {
                _canvas.DrawArc(new(0,-4), 7, Mathf.Pi, Mathf.Tau, 16, Paper, 3, true);
                Box(-8,-4,3,6,Paper);
                Box(5,-4,3,6,Paper);
                Box(-11,0,22,15,Paper);
                _canvas.DrawCircle(new(0,6), 2, Ink);
                Box(-1,6,2,6,Ink);
            }
            else if (SealedSlot == id)
            {
                _canvas.DrawCircle(Vector2.Zero,29,new Color("321845ef"),true,-1,true);
                Text("Sealed", -29, 6, 15, new("efcaff"), 58, HorizontalAlignment.Center);
            }
            else if(again)
            {
                _canvas.DrawCircle(Vector2.Zero,31,Gold,false,3,true);
                Text("Again",-32,22,12,Gold,64,HorizontalAlignment.Center);
            }
            else if (timer > 0)
            {
                _canvas.DrawCircle(Vector2.Zero,29,new Color(Ink,.77f),true,-1,true);
                float remaining = Mathf.Ceil(timer * 10) / 10;
                Text($"{remaining:0.0}", -32, 10, 24, Paper, 64, HorizontalAlignment.Center);
            }
            if(!locked&&PrimedSealSlot==id)
            {
                // Priming highlights the actual still-usable core art, not
                // a lock. Keep any real cooldown number visible underneath.
                _canvas.DrawArc(Vector2.Zero,33,0,Mathf.Tau,48,Gold,2,true);
                Text("Primed",-29,25,12,Gold,58,HorizontalAlignment.Center);
            }
            if (id==12)
            {
                // Confirmation ring comes from the live accepted-link preview,
                // not simply from an active school mark or an unlocked skill.
                if(SchoolLinkReady && timer<=0 && SealedSlot!=id)
                    _canvas.DrawArc(Vector2.Zero,35,0,Mathf.Tau,48,Gold,2,true);
                if (ReleaseSeconds<=0) _canvas.DrawCircle(Vector2.Zero,29,new Color(Ink,.48f),true,-1,true);
                _canvas.DrawCircle(new(23,-20),10,ReleaseSeconds>0?Gold:Ink,true,-1,true);
                Text("V",13,-15,13,ReleaseSeconds>0?Ink:Gold,20,HorizontalAlignment.Center);
            }
            _canvas.DrawCircle(new(-24,-20), 11, Ink, true, -1, true);
            _canvas.DrawCircle(new(-24,-20), 11, tint, false, 1, true);
            Text(Journey.KeyLabel(i), -34,-15,14,Paper,20,HorizontalAlignment.Center);
            string caption=locked?name.Replace("Locked · ",""):name;
            if(bar.Wrapped)
            {
                var label=CompactSkillCaption(caption,pitch-2);
                // Only captions are horizontally condensed when necessary.
                // The local center, vertical size and outer cell bounds stay
                // exactly the same as the native measured layout.
                _canvas.DrawSetTransform(center,0,new Vector2(label.XScale,1));
                for(int row=0;row<label.Lines.Length;row++)
                    Text(label.Lines[row],(-pitch/2+1)/label.XScale,47+row*16,label.Size,
                        locked?Muted:Paper,(pitch-2)/label.XScale,HorizontalAlignment.Center);
            }
            else Text(caption,-pitch/2+1,49,14,locked?Muted:Paper,pitch-2,HorizontalAlignment.Center);
        }
    }

    private void DrawControls()
    {
        if (OpeningScene && !Fighting) return;
        DrawMovementCards();
        if (MovementLine.Length > 0 && !Sensing)
        {
            Origin(24,_height-178);
            Ribbon(-12,-4,298,30);
            KeyCap("N",36);
            string statusGlyph=MovementStatusGlyph();
            float left=46;
            if(statusGlyph.Length>0)
            {
                MovementIcon(statusGlyph,new Rect2(43,-1,23,23),AirWalkTime.Active&&AirWalkTime.Low?Red:Colors.White);
                left=69;
            }
            if(FlightFuel.Flying)
            {
                // Same ribbon, two reserved non-overlapping columns.
                // Height is actual clearance below, not world altitude.
                Text(MovementLine,left,16,14,Spirit,204-left);
                Color fuelTint=FlightFuel.Low?Red:FlightFuel.CombatDrain?Gold:Spirit;
                Text(FlightFuel.Label,206,16,14,fuelTint,78,HorizontalAlignment.Right,true);
                Meter(46,21,219,3,FlightFuel.Amount,100,fuelTint);
            }
            else if(AirWalkTime.Active)
            {
                // Same compact ribbon, now displaying actual support time
                // rather than the unrelated exertion reserve in combat.
                Text(MovementLine,left,16,14,Spirit,204-left);
                Color timeTint=AirWalkTime.Low?Red:Gold;
                Text(AirWalkTime.Label,206,16,14,timeTint,78,HorizontalAlignment.Right,true);
                Meter(46,21,219,3,AirWalkTime.Remaining,AirWalkTime.Duration,timeTint);
            }
            else
            {
                Text(MovementLine,left,16,14,Spirit,284-left);
                Meter(46,21,219,3,Stamina,100,Stamina < 20 ? Red : Spirit);
            }
        }
        if (MasteryLabel.Length > 0 && !Sensing && !Directing)
        {
            Origin(24,_height-148);
            KeyCap("M",36);
            Text(MasteryLabel,46,16,14,Gold,165);
        }
        if (SkillNames.Length==Journey.BarSize && !Rehearsing && !Sensing && !Directing)
        {
            Origin(_width-166,_height-148);
            string label=NewCoreArtLabel.Length>0?NewCoreArtLabel:
                NewTechniqueCount>0?$"{NewTechniqueCount} new {(NewTechniqueCount==1?"art":"arts")}":"Skills";
            bool fresh=NewCoreArtLabel.Length>0||NewTechniqueCount>0;
            // The unbound core badge can reach into the otherwise unused
            // space immediately left of this right-aligned existing control.
            // Keep the normal optional-art label and key cap at their old positions.
            if(NewCoreArtLabel=="New core · Unbound")
            {
                Origin(_width-202,_height-148);KeyCap("F1",49);
                Text(label,59,16,14,Spirit,136,heading:true);
            }
            else
            {
                KeyCap("F1",49);Text(label,59,16,14,fresh?Spirit:Gold,100,heading:fresh);
            }
        }
        if (BuildHint.Length > 0 && !OpeningScene && !Rehearsing && !Directing)
        {
            Origin(24,_height-122);
            KeyCap("Q",36);
            Text("Hold to sense",46,16,14,Sensing ? Spirit : Paper,114);
        }
        int count = Math.Min(7, Controls.Length);
        for (int i = 0; i < count; i++)
        {
            if (Tracked!=null && (i<3 || !Fighting && TargetName.Length==0)) continue;
            var parts = Controls[i].Split(' ', 2);
            bool right = i >= 3;
            int row = (right ? count : Math.Min(count, 3)) - i;
            Origin(right ? _width - 166 : 24, _height - 18 - row * 26);
            float keyWidth = right ? 49 : parts[0].Length > 2 ? 54 : 36;
            bool step = parts[0] == "Shift";
            if(step && MovementCue.Show && !Sensing && !OpeningScene && !Directing)continue;
            KeyCap(parts[0], keyWidth);
            bool low = step && (TravelStep ? Stamina : Energy) < StepCost;
            if (step) Box(0, 20, keyWidth * StepCharge, 2, low ? Red : Spirit);
            if (parts.Length > 1)
            {
                Text(low ? (TravelStep ? "Recover" : $"Need {StepCost} SP") : parts[1], keyWidth+10,16,14,
                    low ? Red : step && StepCharge < 1 ? Muted : Paper,100);
            }
        }
    }

    private void KeyCap(string key, float width)
    {
        Box(0,0,width,22,Wash);
        _canvas.DrawRect(new Rect2(0,0,width,22), new Color(Paper,.55f),false,1);
        Text(key, 1,16,13,Paper,width-2,HorizontalAlignment.Center);
    }

    private void DrawPrompt(float y)
    {
        var parts = Prompt.Split(' ', 2);
        float keyWidth = Mathf.Max(32, Width(_body,parts[0],14)+18);
        string action = parts.Length > 1 ? parts[1].TrimStart() : "";
        float w = Mathf.Min(_width - 130, keyWidth + Width(_body,action,17)+14);
        Origin((_width-w)/2, y + 8);
        Ribbon(-8,-8,w+16,38);
        KeyCap(parts[0],keyWidth);
        Text(action, keyWidth+12,17,17,Paper,w-keyWidth-12);
    }
}
