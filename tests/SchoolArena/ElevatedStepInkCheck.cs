using Godot;
using System;
using System.IO;
namespace Adventure;

public partial class ElevatedStepInkCheck : Expedition
{
    public override void _Ready(){
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/elevated-step-ink-test");
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)){
            GD.PrintErr("Use isolated elevated step ink test profile.");GetTree().Quit(1);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckElevatedStepInk).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async void CheckElevatedStepInk()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{
            Keycode=key,PhysicalKeycode=key,Pressed=pressed});
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        MeshInstance3D[] NewInk()=>worldActors.GetChildren().OfType<MeshInstance3D>()
            .Where(n=>n.Name.ToString().StartsWith("ElevatedStepInkFx")&&!n.IsQueuedForDeletion()).ToArray();
        try
        {
            AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            worldActors=new Node3D();AddChild(worldActors);
            var start=new Vector3(0,12,0);
            int trials=0;
            async Task Setup(int race)
            {
                if(player!=null){player.Root.QueueFree();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
                j=new Journey();j.Choose(race);
                for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
                Need(j.Awakened&&Form==race,"Real awakened origin");
                j.StartTestRun();wardrobe=Wardrobe.Starter(race);
                player=new Actor(body,race,"Step QA",look:Look.Default(race));spirit=player.AttachPressure();
                ConfigureFootwork();
            }
            async Task Trial(int race,int sign,bool blocked,bool horizontal,bool travelTilt=false,bool heightPursuit=false)
            {
                ResetMovement();footwork=new();flow=new();focus=null;guard=false;recovery=0;
                pursuitTarget=null;pursuitOffset=Vector3.Zero;
                time+=4;life=MaxLife;energy=100;dash=dodge=0;ward=0;
                body.Position=start;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=0;pitch=travelTilt?-.8f:.14f;player.Dashing=false;
                var plane=new Vector3(0,0,-6);
                Foe? opponent=null;
                if(heightPursuit)
                {
                    var a=new Actor(worldActors,3,"Pursuit QA",true,true);
                    a.Pos=start+plane+Vector3.Up*4;
                    opponent=new Foe(a,a.Pos,1000,true);
                    foes.Add(opponent);focus=opponent;
                }
                combatUntil=travelTilt?0:time+2;
                ToggleFlight();Need(Flying,"Actual F flight did not start");
                StaticBody3D? ceiling=null;
                if(blocked)
                {
                    ceiling=new StaticBody3D{CollisionLayer=1,Position=start+Vector3.Up*2.075f};
                    ceiling.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(4,.4f,4)}});
                    AddChild(ceiling);
                }
                await Frames(3);
                if(horizontal||heightPursuit||travelTilt)KeyState(Key.W,true);
                else KeyState(sign>0?Key.Space:Key.Ctrl,true);
                await Frames(1);
                float cost=StepCost,beforeResource=TravelStep?Exertion:energy;
                Dodge();
                Need(dodge>0&&Mathf.Abs((TravelStep?Exertion:energy)-(beforeResource-cost))<.001f,
                    "Actual step resource or admission changed");
                if(!horizontal)
                    Need(elevatedStepInkPending&&NewInk().Length==0,"No positional ink before the actual sweep");
                else
                    Need(!elevatedStepInkPending&&NewInk().Length==0,"Ordinary immediate step unexpectedly changed");
                int emitted=0,vertices=0;
                const float dt=1f/60f;
                for(int i=0;i<12&&dodge>dt;i++)
                {
                    await Frames(1);
                    dodge-=dt;time+=dt;
                    var prior=body.Position;
                    var input=MovementInput();
                    var motion=StepVelocity(dt,input);
                    motion=MoveAdventure(motion,WorldMotion(input,yaw).Normalized(),dt);
                    body.Velocity=motion;body.MoveAndSlide();
                    var after=body.Position;
                    int priorCount=NewInk().Length;
                    AfterMovement(prior,dt);
                    var inks=NewInk();
                    if(inks.Length>priorCount)
                    {
                        Need(++emitted==1&&!horizontal&&!blocked,"Unexpected/duplicate 3D cue");
                        var ink=inks.Last();
                        var swept=after-prior;
                        var axis=swept.Normalized();
                        Need(swept.Length()>=.07f&&ink.GlobalPosition.IsEqualApprox(prior+Vector3.Up*(race==3?.8f:1.04f)),
                            "3D ink did not anchor at actual first swept displacement");
                        var points=ink.Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                        vertices=points.Length;
                        Need(vertices>=72&&vertices<=450,"Unexpected native ink vertex budget");
                        float lo=points.Min(p=>p.Dot(axis)),hi=points.Max(p=>p.Dot(axis));
                        Need(lo<-.35f&&hi>swept.Length()*.48f&&hi<=swept.Length()+.012f,
                            "Geometry doesn't follow actual swept axis or exaggerates endpoint");
                        Need(points.Max(p=>(p-axis*p.Dot(axis)).Length())<.85f,"Movement silhouette too large");
                        if(!travelTilt&&!heightPursuit)
                            Need(Mathf.Sign(axis.Y)==sign&&Mathf.Abs(axis.Y)>.99f,"Actual vertical step direction");
                        else Need(Mathf.Abs(axis.Y)>.15f&&Flat(axis).Length()>.2f,"Actual diagonal step direction");
                    }
                    player.Dashing=dodge>0;
                }
                if(horizontal)Need(emitted==0,"Ordinary step added new geometry");
                else if(blocked)Need(emitted==0&&(body.Position-start).Length()<.07f,"Blocked ceiling produced fake movement ink");
                else Need(emitted==1&&body.Position.DistanceTo(start)>2.5f,"Native step failed or missing swept cue");
                if(!travelTilt&&!heightPursuit&&!horizontal&&!blocked)
                    Need(Mathf.Abs(body.Position.Y-start.Y-sign*5)<.075f&&Flat(body.Position-start).Length()<.03f,
                        "Actual vertical step displacement changed");
                KeyState(Key.W,false);KeyState(Key.Space,false);KeyState(Key.Ctrl,false);
                if(ceiling!=null)ceiling.QueueFree();
                if(opponent!=null){foes.Remove(opponent);opponent.A.Root.QueueFree();focus=null;}
                await ToSignal(GetTree().CreateTimer(.29f),SceneTreeTimer.SignalName.Timeout);
                Need(NewInk().Length==0,"3D movement ink leaked");
                GD.Print($"ELEVATED STEP race={race} dir={sign} blocked={blocked} horizontal={horizontal} steer={travelTilt} pursuit={heightPursuit} displacement={body.Position-start} vertices={vertices}");
                trials++;
            }
            for(int race=1;race<=5;race++)
            {
                await Setup(race);
                await Trial(race,1,false,false);
                await Trial(race,-1,false,false);
            }
            await Setup(1);
            await Trial(1,1,true,false);
            await Trial(1,1,false,true);
            await Trial(1,1,false,false,travelTilt:true);
            await Trial(1,1,false,false,heightPursuit:true);
            GD.Print($"ELEVATED STEP INK CHECK COMPLETE {trials} actual controller sweeps");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{
            KeyState(Key.W,false);KeyState(Key.Space,false);KeyState(Key.Ctrl,false);audio.Free();
        }
    }
}
