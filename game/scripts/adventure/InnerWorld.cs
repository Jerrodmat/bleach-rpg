using Godot;
using System;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    void OpenInnerWorld()
    {
        if (duel || Form != 1) return;
        if (Released || foes.Exists(f => f != practice && f.Hp > 0 && Engaged(f)))
        {
            Close();
            Notify("Return to safety before meditating.");
            return;
        }
        Close();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        var lake = new InnerWorld();
        panel = lake;
        menus.AddChild(lake);
        lake.Open(j, CurrentLook, swordStyle, audio, Close, ()=>{
            if(j.ShowShikai)
            {
                // Stage the demonstration in the clear aisle, away from the class banners.
                body.Position=OpeningStart;
                body.Velocity=Vector3.Zero;
                body.ResetPhysicsInterpolation();
                ShowOpeningStep();
                Notify("Shikai learned   ·   Bloom, Bellflower");
            }
            RefreshSkills();
            SaveJourney();
        }, j.TwinZangetsuSelected && !Online && !OnlineBusy && !inDojo ? j.FieldReleasePath(release,true) : null);
    }

    void ApplySpiritBond(int slot)
    {
        if (slot != 0 || duel) return;
        var reward = j.BellflowerEffect(flow.Step == 3, flow.Countering);
        if (reward.Spirit == 0) return;
        energy = Mathf.Min(100, energy + reward.Spirit);
        cooldown[1] = Mathf.Max(0, cooldown[1] - reward.SweepSeconds);
        if (reward.WardSeconds > 0)
        {
            ward = Mathf.Max(ward, reward.WardSeconds);
            Pulse(body.Position,1.4f,SpiritTone);
        }
        hud.TrainingHint = reward.WardSeconds > 0 ? "Bellflower   ·   Counter ward" : "Bellflower   ·   +8 SP";
        trainingHintUntil = time + 1.3f;
    }
}

internal sealed partial class InnerWorld : Control
{
    static readonly Color Ink=new("101822"), Paper=new("fff3d9"), Gold=new("ffce85"), Mint=new("82e8d2");
    readonly Control sheet = new() { Size = new(1120,676) };
    readonly Label[] ranks = new Label[3];
    Label preview=null!,dialogue=null!, prompt=null!, bond=null!;
    Button action=null!;
    ColorRect zone=null!, needle=null!;
    Journey journey=null!;
    ProceduralAnimeAudio sound=null!;
    Action save=null!;
    BellflowerTrial? trial;
    bool swinging;

    Label Text(string text,int y,int h,int size,Color tint)
    {
        var item=new Label { Text=text, Position=new(638,y), Size=new(442,h), Modulate=tint,
            VerticalAlignment=VerticalAlignment.Center, AutowrapMode=TextServer.AutowrapMode.WordSmart };
        item.AddThemeFontSizeOverride("font_size",size);
        sheet.AddChild(item);
        return item;
    }
    Button Choice(string text,int x,int w,Action invoke)
    {
        var item=new Button { Position=new(x,586), Size=new(w,52), Text=text, FocusMode=FocusModeEnum.None,
            MouseDefaultCursorShape=CursorShape.PointingHand };
        item.AddThemeFontSizeOverride("font_size",16);
        item.Pressed+=invoke;
        sheet.AddChild(item);
        return item;
    }
    ColorRect Paint(float y,float width,float height,Color color)
    {
        var bar=new ColorRect { Position=new(638,y),Size=new(width,height),Color=color };
        sheet.AddChild(bar);
        return bar;
    }

    string? soloPath;
    public void Open(Journey state,Look look,int style,ProceduralAnimeAudio audio,Action back,Action persist,string? twinPath=null)
    {
        soloPath=twinPath;
        journey=state;
        sound=audio;
        save=persist;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var bg=new ColorRect { Color=Ink };
        AddChild(bg);
        bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(sheet);
        void Fit()
        {
            sheet.Scale=Vector2.One*Mathf.Min(Size.X/1120,Size.Y/676);
            sheet.Position=(Size-sheet.Size*sheet.Scale)/2;
        }
        Resized+=Fit;
        Fit();
        MakeLake(look,style);
        Text("JINZEN     /     LAKE OF RETURNING VOICES",32,24,15,Gold);
        Text("Bellflower",68,55,42,Paper).AddThemeFontOverride("font",new SystemFont {
            FontNames=["Georgia","Times New Roman"],FontWeight=700 });
        dialogue=Text("",138,112,19,Paper);
        bond=Text("",263,28,15,Gold);
        ranks[0]=Text("Finishers restore 8 spirit",300,30,17,Paper);
        ranks[1]=Text("Finishers shorten Bell Sweep recovery by 1.5 s",334,30,17,Paper);
        ranks[2]=Text("Counters grant a two-second ward",368,30,17,Paper);
        preview=Text("",402,40,14,Mint);
        Paint(453,442,8,new("33445c"));
        zone=Paint(449,100,16,Gold);
        needle=Paint(442,5,30,Paper);
        prompt=Text("",486,86,17,Mint);
        Choice("Esc   Leave",638,139,back);
        action=Choice("",791,289,Answer);
        action.AddThemeStyleboxOverride("normal",new StyleBoxFlat { BgColor=Gold });
        action.AddThemeColorOverride("font_color",Ink);
        Present();
    }

    void Present()
    {
        var rank=journey.SpiritBond;
        preview.Text=(rank<3?"Next   ·   ":"")+journey.ReleasePreview(Math.Min(3,rank+1));
        bond.Text=$"ZANPAKUTŌ BOND     /     {rank} OF 3";
        for(int i=0;i<3;i++)
        {
            ranks[i].Modulate=i<rank?Mint:new Color("acb8cc");
            lanterns.GetChild<Node3D>(i).Visible=i<rank;
        }
        dialogue.Text=rank switch {
            0=>"“You hear a bell. I hear a name. Listen for the instant our blades meet, and answer me there.”",
            1=>"“I kept a promise to the child at the crossing. When the road went dark, I would be the sound that led them home.”",
            2=>"“The Warden tried to bury those voices under stone. Let me hear your answer in the space between two cuts.”",
            _=>"“I can hear the child calling from the far bank. When you stand between danger and another soul, I will stand with you.”"
        };
        action.Disabled=!journey.CanDeepenBond && rank<3;
        action.Text=action.Disabled?"Lesson locked":rank==3?"Spar again":"Begin lesson";
        prompt.Text=action.Disabled
            ? rank==1?"Complete your Shikai field trial to continue. Open J in the field for the three steps.":"Defeat Warden Shino in Seireitei to learn the final response."
            : "Press Space or click Guard when the white line enters the gold band. Each miss restarts this lesson.";
        if(journey.AcademyExam)
        {
            action.Disabled=journey.ShikaiUnlocked;
            action.Text=action.Disabled ? "Shikai learned" : "Begin Shikai exam";
            dialogue.Text=action.Disabled
                ? "“You heard me. Say it aloud when you return. Bloom, Bellflower! I’ll open the way to Karakura.”"
                : "“I carried the seventh voice to you. Meet my blade three times. On the last stroke, listen for my name.”";
            if(action.Disabled)prompt.Text="Esc   ·   Return to Nao. Press V to demonstrate Shikai and open the crossing.";
        }
        else if(journey.BankaiTrialReady)
        {
            dialogue.Text="“Shino’s bell went silent, yet you heard me. Now I will strike five times. Guard each blow and I’ll entrust my whole name to you.”";
            action.Text="Begin Bankai trial";
            preview.Text="The unstruck bell   /   Five guards in one exchange";
        }
        else if(journey.BankaiUnlocked && soloPath!=null)
        {
            dialogue.Text=soloPath;
            preview.Text="Bankai earned   ·   Solo Zangetsu path   /   J for live steps";
        }
        else if(journey.BankaiUnlocked)
        {
            dialogue.Text="“You kept my voice alive when the bell broke. Call me once for my blade. Call again, and every petal will answer.”";
            preview.Text="Bankai earned   ·   Press V again during Shikai";
        }
        else if(journey.ShikaiUnlocked && !journey.BankaiQuestStarted)
            preview.Text="J   ·   Start The unstruck bell to pursue Bankai";
        else if(journey.BankaiQuestStarted && rank>=2)
            preview.Text=$"Bankai   ·   Shikai hits {journey.BankaiProofCount}/3   ·   Warden Shino {(journey.Cleared>=2?1:0)}/1";
        zone.Visible=needle.Visible=false;
    }

    public override void _Input(InputEvent input)
    {
        if (input is not InputEventKey { Pressed:true, Echo:false, Keycode:Key.Space } || IsQueuedForDeletion()) return;
        GetViewport().SetInputAsHandled();
        Answer();
    }

    void Answer()
    {
        if (action.Disabled) return;
        if (trial==null)
        {
            trial=new BellflowerTrial(Math.Min(3,journey.SpiritBond+1));
            action.Text="Space   Guard";
            swinging=false;
            zone.Visible=needle.Visible=true;
            sound.Play(AnimeSfxKind.KidoChime);
            UpdateBeat();
            return;
        }
        if (!trial.Answer()) { Miss("Early"); return; }
        player.Parry(true);
        spirit.React(1,false);
        sound.Play(AnimeSfxKind.PerfectParry,1+trial.Hits*.07f,-8);
        swinging=false;
        if (!trial.Won) { UpdateBeat(); return; }
        bool pact=journey.CompleteBankai(trial);
        bool gained=pact || journey.AcceptBellflower(trial);
        trial=null;
        Present();
        if (gained) save();
        if(pact)
        {
            sound.Play(AnimeSfxKind.BankaiBurst);
            prompt.Text="Bankai unlocked   ·   Esc to return. Invoke it during Shikai for a fresh 12 s, +25% damage and an 8 m finisher.";
        }
        else if(!journey.AcademyExam)prompt.Text=(gained?"Bond deepened. ":"Perfect exchange. ")+prompt.Text;
    }

    void Miss(string timing)
    {
        player.React(-1,false);
        sound.Play(AnimeSfxKind.HitImpact,1,-11);
        trial=null;
        Present();
        action.Text="Try again";
        prompt.Text=timing+" · Aim for the gold band. Press Space to try again.";
    }

    void UpdateBeat()
    {
        if (trial==null) return;
        float speed=442/(trial.Impact+trial.Window*1.6f);
        zone.Position=new(638+(trial.Impact-trial.Window)*speed,449);
        zone.Size=new(2*trial.Window*speed,16);
        needle.Position=new(638+trial.Elapsed*speed,442);
        bool ready=trial.State==BellflowerTrial.Result.Ready;
        prompt.Text=$"Beat {trial.Hits+1} of {trial.Goal}     /     "+(ready?"Guard now!":"Wait for the gold band");
        if (!swinging && trial.Elapsed>=trial.Impact-.16f)
        {
            spirit.BeginStrike(trial.Hits%2+1);
            swinging=true;
        }
    }

    public override void _Process(double delta)
    {
        float dt=(float)delta;
        clock+=dt;
        if (trial!=null)
        {
            trial.Tick(dt);
            if (trial.State==BellflowerTrial.Result.Late) Miss("Late");
            else UpdateBeat();
        }
        lanterns.Position=Vector3.Up*(.054f*Mathf.Sin(clock*2));
        spirit.Pose(clock,dt,false);
        player.Pose(clock,dt,false);
    }
}
