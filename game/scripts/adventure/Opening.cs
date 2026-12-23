using BleachRpg.GodotGame.Audio;
using Godot;

namespace Adventure;

public partial class Expedition
{
    readonly List<Actor> openingCast = [];
    OpeningStep shownStep;
    Foe? bladeShadow;
    bool AcademyCombat => j.OpeningFight || j.AcademySpar;
    Node3D beacon = null!;
    Node3D relic = null!;
    Node3D passage = null!;
    Vector3 OpeningStart => j.Realm == 0 ? new(-159,0,-124) : new(0,0,8);
    Vector3 OpeningTarget => j.Opening switch
    {
        OpeningStep.Briefing => openingCast[0].Pos,
        OpeningStep.Echo => relic.Position,
        OpeningStep.Crossing when j.AcademySpar => bladeShadow!.A.Pos,
        OpeningStep.Crossing when j.AcademyLesson => openingCast[0].Pos,
        OpeningStep.Crossing => passage.Position,
        _ => foes[^1].A.Pos
    };

    void BuildOpening()
    {
        drain=null;
        bladeShadow=null;
        body.Position = OpeningStart;
        body.ResetPhysicsInterpolation();
        world.Stream(body.Position,Vector3.Zero);
        hud.Controls = ["WASD Move","E Interact","J Journal","Shift Dodge","LMB Strike","RMB Guard","Tab Target"];
        hud.TrainingHint = hud.Message = "";
        zoom = SmallHollow ? 5 : 6;
        if (j.Route != 3)
        {
            int form = j.Route switch { 1 => 1, 2 => 2, 4 => 0, _ => 5 };
            var look = j.Route == 4 ? Wardrobe.Starter(4).Forms[0] with { Female=true, Hair=2 }
                : Look.Portrait(form,j.Route != 2).Style;
            var actor = new Actor(worldActors,form,j.OpeningGuide,look:look) { Pos=OpeningStart+new Vector3(-2,0,-6) };
            actor.Root.Rotation = Vector3.Up*Mathf.Pi;
            openingCast.Add(actor);
        }
        if (j.Route == 1) AcademyYard();

        beacon = new Node3D();
        worldActors.AddChild(beacon);
        var gold = Glow(new Color("ffcf67"));
        var ring = new TorusMesh { InnerRadius=.84f, OuterRadius=.89f, Rings=36, RingSegments=6 };
        beacon.AddChild(new MeshInstance3D { Mesh=ring, MaterialOverride=gold, Position=Vector3.Up*.06f });
        relic = new Node3D { Position=OpeningStart+new Vector3(2,0,-9) };
        worldActors.AddChild(relic);
        Actor.Label(relic,"◆   "+j.OpeningRelic,2, new Color("ffe298"));
        BuildRelic();
        passage = new Node3D { Position=OpeningStart+new Vector3(0,0,-13) };
        worldActors.AddChild(passage);
        if(j.Route==1)
        {
            OpeningCrossingArt.Senkaimon(passage);
            Actor.Label(passage,"◆   Senkaimon   /   Karakura",4.45f,cyan);
        }
        else
        {
            Actor.Label(passage,"◆   Karakura crossing",3.7f,cyan);
            for(int i=0;i<3;i++)
                passage.AddChild(new MeshInstance3D { Mesh=ring, MaterialOverride=i==0?gold:Glow(cyan),
                    Position=new(0,1.62f,-i*.19f), Scale=new(1.47f-.09f*i,1,1.92f-.14f*i),
                    RotationDegrees=new(90,0,0) });
        }
        ShowOpeningStep();
        if(j.Route==3 && j.Opening==OpeningStep.Hunt)
        {
            Notify("You wake beneath a white moon. The scent of a Hollow fills your mask.");
            var veil = new ColorRect { Color=Colors.Black, MouseFilter=Control.MouseFilterEnum.Ignore };
            hud.AddChild(veil);
            veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            var fade=veil.CreateTween();
            fade.TweenProperty(veil,"modulate:a",0f,1.1);
            fade.TweenCallback(Callable.From(veil.QueueFree));
        }
    }

    void ShowOpeningStep()
    {
        shownStep = j.Opening;
        relic.Visible = j.Opening == OpeningStep.Echo;
        passage.Visible = j.Opening == OpeningStep.Crossing && !j.AcademySpar && !j.AcademyLesson && !j.ShowShikai;
        beacon.Visible = !AcademyCombat && !j.ShowShikai;
        if(openingCast.Count>0)openingCast[0].Tag.Visible = j.Opening == OpeningStep.Briefing || j.AcademyLesson;
        if(j.ShowShikai)release.Land(true,false,false,false);
        if(j.AcademySpar)
        {
            var pos=OpeningStart+new Vector3(4,0,-7);
            var echo=new Actor(worldActors,1,j.OpeningEnemy,true,look:CurrentLook){Pos=pos};
            bladeShadow=new Foe(echo,pos,180,false){WorldId=1};
            foes.Add(bladeShadow);
            life=MaxLife;
            energy=100;
            Array.Clear(cooldown);
            Pulse(pos,2,SpiritTone);
        }
        else if(j.OpeningFight)
        {
            bool ambush=j.Opening==OpeningStep.Ambush;
            bool power=ambush && j.SecondAnswer(0);
            var pos=OpeningStart+(ambush?new Vector3(-11,0,-6):new Vector3(1,0,-12));
            var look=Look.Default(3) with { Detail=power?2:ambush?1:0, Skin=ambush?2:0, Fabric=power?1:0 };
            var enemy=new Actor(worldActors,3,j.OpeningEnemy,true,look:look){ Pos=pos };
            enemy.Root.Rotation=Vector3.Up*Facing(body.Position-pos);
            if(ambush)enemy.Root.Scale=Vector3.One*1.46f;
            // The paper trail draws a fast hunter. Following the voice draws a sentry with a wider swing.
            foes.Add(new Foe(enemy,pos,ambush?136:Form==0?42:60,false){WorldId=power?3:ambush?4:1});
            if(ambush)
            {
                BeginAmbush();
                life=MaxLife;
                energy=100;
                Array.Clear(cooldown);
                audio.Play(AnimeSfxKind.BankaiBurst);
                Pulse(body.Position,2,SpiritTone);
            }
            Pulse(pos,1.8f,ember);
        }
        else
        {
            beacon.Position=OpeningTarget;
            Pulse(OpeningTarget,1.1f,cyan);
            if (j.Opening!=OpeningStep.Briefing) audio.Play(AnimeSfxKind.KidoChime);
        }
        FaceOpeningTarget();
    }

    void FinishAcademySpar()
    {
        if(bladeShadow==null || !j.AcademyLesson)return;
        if(focus==bladeShadow){focus=null;reticle?.Hide();}
        ClearWarning(bladeShadow);
        bladeShadow.Hp=0;
        bladeShadow.A.Root.Hide();
        bladeShadow=null;
        ShowOpeningStep();
    }

    void FaceOpeningTarget()
    {
        var offset=Flat(OpeningTarget-body.Position);
        if(offset.LengthSquared()>.25f)yaw=Facing(offset);
        // Frame the instructor beside the player while keeping a straight walk in range.
        if(j.Opening==OpeningStep.Briefing && body.Position.DistanceTo(OpeningStart)<.5f)yaw=0;
        pitch=.16f;
        player.Root.Rotation=Vector3.Up*yaw;
        ClearCamera();
    }

    void TickOpening(float dt)
    {
        if(j.Realm==0)world.TickTown(WorldTime,body.Position,false);
        else world.TickSpiritRealm(body.Position);
        for(int i=0;i<openingCast.Count;i++)
        {
            var actor=openingCast[i];
            if(i>0 && Mathf.PosMod(time+.33f*i,2.4f)<dt)actor.BeginStrike(1);
            actor.Pose(time,dt,false);
        }
        foreach(var foe in foes)TickFoe(foe,dt);
        beacon.Scale=Vector3.One*(1+.09f*Mathf.Sin(time*3));
        keepsakeModel.Position=Vector3.Up*(1.05f+.08f*Mathf.Sin(time*3));
        if(Flat(body.Position-OpeningStart).Length()>45 || body.Position.Y>22)
        {
            body.Position=OpeningStart;
            body.Velocity=Vector3.Zero;
            body.ResetPhysicsInterpolation();
            FaceOpeningTarget();
            Notify("Finish the opening mission to reach the crossing.");
        }
    }

    void RetryOpening()
    {
        Close();
        Build();
        Notify("Checkpoint restored   ·   "+j.OpeningGoal);
    }

    void OpeningHud()
    {
        hud.Zone=j.OpeningPlace;
        hud.BuildHint=hud.TrainingHint="";
        hud.FieldNotice=hud.IdentityLine=hud.MasteryLabel=hud.PressureHint=hud.MovementLine="";
        var step=j.GuideStep();
        var target=OpeningTarget;
        bool near=Near(target);
        hud.Track(step,j.ShowShikai?"":BearingTo(target));
        ShowPathHud(true);
        if(hud.AcademyArrival && j.PinnedSchool == null) hud.TrainingHint="";
        if(j.OpeningFight && j.Awakened && !j.TrialMovesComplete)
            hud.TrainingHint=$"Trial   {j.OriginStep}/3   ·   {j.OriginHint}";
        if(j.Opening==OpeningStep.Ambush && drain!=null)
        {
            if(drain.Active)
            {
                hud.TrainingHint="Interrupt before the Hollow heals";
                hud.Track(new($"Protect the {j.OpeningRelic}",BreakInstruction,StoryTarget.Opening,step.Done,step.Total),hud.Bearing);
                hud.Reward=$"Break the drain   ·   {drain.Left:0.0} s   ·   +15 coins";
                hud.CombatHint=drain.BreakArt==2 ? "Close in   ·   2   "+j.Skill(2) : "Aim at the Hollow   ·   1   "+j.Skill(1);
                return;
            }
            if(drain.Stage==DrainStage.Broken)hud.Reward="Relic saved   ·   70 XP + 30 coins on victory";
            else if(drain.Stage==DrainStage.Waiting)hud.Reward="Interrupt the drain for 15 extra coins";
        }
        hud.Prompt=!AcademyCombat && near && !j.ShowShikai?"E "+step.Instruction:"";
        if(j.ShowShikai){hud.CombatHint="V   ·   Release your blade";return;}
        if(j.AcademySpar)
        {
            if(j.PinnedSchool==null)hud.TrainingHint=$"Sword forms   {j.OriginStep}/3";
            // Keep the normal live timing, combo and perfect-counter cue
            // computed by UpdateHud. Only offer a next move when idle.
            if(hud.CombatHint.Length==0)
                hud.CombatHint=focus!=bladeShadow ? "Tab   ·   Lock on to Bellflower’s shadow" :
                    j.OriginStep==2 ? "Hold LMB   ·   Three-hit ground finisher" : j.OriginHint;
            hud.TargetName="Sword forms remaining";
            hud.TargetHp=3-j.OriginStep;
            hud.TargetMaxHp=3;
            return;
        }
        if(!j.OpeningFight)
        {
            hud.CombatHint=near ? "" : "WASD   ·   Walk to the gold ring";
            return;
        }
        if(hud.CombatHint.Length==0)
            hud.CombatHint=focus==null ? "Tab   ·   Lock on to "+j.OpeningEnemy :
                !near && Form!=2 ? $"W   ·   Close in     /     1   {j.Skill(1)}" :
                "Hold LMB to attack    /    RMB to guard";
    }

    bool OpeningInput(Key key)
    {
        switch(key)
        {
            case Key.E: InteractOpening(); return true;
            case Key.G: OpenPath(); return true;
            case Key.J: JourneyOverview(); return true;
            case Key.Key2 when !j.Awakened: Notify("Examine the "+j.OpeningRelic+" after the hunt to awaken."); return true;
            case Key.Tab: case Key.Space: case Key.Shift: case Key.Key1: case Key.Key2: case Key.V:
                return false;
            default: return true;
        }
    }

    string Briefing => j.Route switch
    {
        1 => "“Seven students came to class. Six answered roll call. Now a Hollow has broken its seal. Protect the class, then bring me the missing student’s blade. To graduate, you must hear your sword’s name and call forth Shikai.”",
        2 => "“Everyone else went home when the bell rang. You stayed because you could still hear it, didn’t you? Look at the school doors. That thing has my father’s cross between its teeth.”",
        4 => "“Your sister left her bracelet in my locker. It keeps pulling toward the station. When I tried to follow it, that mask came out of the wall.”",
        _ => "“A poacher stole a tooth from my bench. There’s a name cut into the enamel. Yours. Catch it before it grinds the last letter away.”"
    };

    void OpeningJournal()
    {
        string note = j.Opening switch
        {
            OpeningStep.Briefing => Briefing,
            OpeningStep.Hunt when j.Route==3 => "Cold sand fills the cracks in your mask. Another Hollow prowls between you and the sound of a heartbeat. Eat before it does.",
            OpeningStep.Hunt => "Close the distance and hold the left mouse button to chain strikes. Tap 1 for "+j.Skill(1)+".",
            OpeningStep.Echo => $"A voice is coming from the {j.OpeningRelic}. Move close and press E to answer it.",
            OpeningStep.Ambush => (j.SecondAnswer(0)?"The voice woke a sentry. Step out of its wide attack with Shift.":"A hunter has picked up the paper trail. Hold RMB to block its rush.")+
                $"\n\nWhen it drains the {j.OpeningRelic}, interrupt within {RelicDrain.Window} seconds. {BreakInstruction}. Save the relic for 15 extra coins. If it feeds, the Hollow heals.",
            _ when j.AcademySpar => "Your reflection has stepped out of the blade. Prove the three forms in order. Earlier hits count. The shadow will stand until you finish.\n\n"+j.OriginChecklist(),
            _ when j.AcademyLesson => "Return to Instructor Nao. Guard three strikes in the Inner World to learn your sword’s name.",
            _ when j.ShowShikai => "Press V to call Bellflower. Nao has filled your release gauge for this demonstration.",
            _ => "The fight tore a path through the veil. The sound of a crossing bell is coming through."
        };
        var list=Menu(j.OpeningTitle,j.OpeningPlace+"    /    "+j.OpeningGoal+"    "+BearingTo(OpeningTarget)+"\n\n"+note);
        Button(list,"Face the objective",()=>{Close();FaceOpeningTarget();});
        Button(list,"Return to checkpoint",RetryOpening);
        Button(list,"Resume",Close);
    }

    void InteractOpening()
    {
        if(j.ShowShikai){Notify(j.OpeningGoal);return;}
        if(AcademyCombat||!Near(OpeningTarget)){Notify(j.OpeningGoal+"   "+BearingTo(OpeningTarget));return;}
        if(j.AcademyLesson)
        {
            var exam=Menu("The name of the blade","Instructor Nao   /   Graduation exam\n\n“Your form is sound. Now listen. A child was calling from the blade when we found it. Can you tell her voice from the sound of steel?”\n\nEnter the Inner World. Guard three strikes with Space, then return and press V to show Nao your Shikai.");
            Button(exam,"Enter the Inner World",()=>OpenInnerWorld());
            Button(exam,"Give me a moment",Close);
            return;
        }
        if(j.Opening==OpeningStep.Echo){OpenStory();return;}
        if(j.Opening==OpeningStep.Briefing)
        {
            var list=Menu(j.OpeningGuide,Briefing+"\n\nHold LMB to chain strikes. Press 1 for "+j.Skill(1)+".");
            Button(list,j.Route==1?"Protect the class":"Go after the Hollow",()=>{
                if(!j.AcceptOpening())return;
                Close();
                Progress(j.OpeningGoal);
            });
            Button(list,"Wait",Close);
            return;
        }
        var travel=Menu(j.AcademyExam?"Graduation   /   First assignment":"Through the veil",j.Route switch
        {
            1=>"Nao bows as the last petal falls. “Bellflower. Your blade heard the child when none of us could. You’ve earned your Shikai, graduate. Follow her voice to Karakura.”\n\nThe hilt rings once more. Open J in Karakura to begin your Bankai quest, The unstruck bell.",
            2=>"The cross unfolds into a bow. One silver thread runs from its string to the crossing where Iori’s father disappeared.",
            3=>"The little mask bites down on your ear. “Hear that bell? Our pack is on the other side. Take me with you.”",
            4=>"Two short pulls. This time the bracelet draws your hand toward a train with no passengers.",
            _=>"Vela presses the tooth into your palm. “The other half of that name is on a bell in Karakura. Try to bring it back in one piece.”"
        });
        Button(travel,"Enter Karakura   ·   25 XP + 5 coins",()=>{
            string result=j.CrossOpening();
            if(result.Length==0)return;
            Close();
            Build();
            if(j.ReleaseUnlocked)release.Land(true,false,false,false);
            // Meet the first patrol outside Nao's interaction radius and beyond aggro range.
            body.Position=new(0,0,10.5f);
            body.ResetPhysicsInterpolation();
            yaw=Mathf.Pi;
            player.Root.Rotation=Vector3.Up*yaw;
            Progress(result);
            OpenStory();
        });
        Button(travel,"Stay here",Close);
    }
}
