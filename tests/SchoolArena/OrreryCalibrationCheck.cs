using Godot;
using System.IO;

namespace Adventure;

public partial class OrreryCalibrationCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/orrery-calibration-smoke"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Orrery Calibration profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        base._Ready();Callable.From(()=>{_=CheckOrreryCalibration();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckOrreryCalibration()
    {
        bool assisted=OS.GetCmdlineUserArgs().Contains("--assisted"),walking=false;
        string stage="start";
        static void Need(bool pass,string why){if(!pass)throw new InvalidOperationException(why);}
        static void KeyState(Key key,bool pressed)=>Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=pressed});
        static void Tap(Key key){KeyState(key,true);KeyState(key,false);}
        void Walk(bool yes){if(walking==yes)return;walking=yes;KeyState(Key.W,yes);}
        async Task Wait(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> done,int n,string why)
        {for(int i=0;i<n&&!done();i++)await Wait(1);Need(done(),why);}
        void Turn(Vector3 point){var d=Flat(point-body.Position);if(d.LengthSquared()>.01f)yaw=Facing(d);}
        void Approach(Vector3 point,string why)
        {
            Walk(false);if(focus!=null)ToggleFocus();
            body.Position=point;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            GD.Print("NAVIGATION-ONLY "+why+" "+point);
        }
        async Task WalkTo(Vector3 pos,float tolerance=.55f,int frames=600)
        {
            for(int i=0;i<frames&&Flat(body.Position-pos).Length()>tolerance;i++)
            {Turn(pos);Walk(true);await Wait(1);}
            Walk(false);await Wait(8);
            Need(Flat(body.Position-pos).Length()<=tolerance+.45f&&body.IsOnFloor(),
                "actual ground navigation to "+pos+" reached "+body.Position);
        }
        Button[] Buttons(string prefix)=>panel==null?[]:panel.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.Disabled&&b.Text.StartsWith(prefix,StringComparison.Ordinal)).ToArray();
        void Click(string prefix)
        {
            var choices=Buttons(prefix);Need(choices.Length==1,"single actual button "+prefix);
            choices[0].EmitSignal(Godot.Button.SignalName.Pressed);
        }
        async Task Vela()
        {
            var center=Center(District.Station);
            await WalkTo(center,1.0f);
            for(int i=0;i<180&&NearFieldSite()!=0;i++)
            {Turn(worker.Pos);Walk(true);await Wait(1);}
            Walk(false);await Wait(8);
            Need(NearFieldSite()==0&&Prompt()=="E Speak with Vela"&&CanReadHere&&body.IsOnFloor(),
                "actual nearby Vela interaction, prompt "+Prompt());
            Tap(Key.E);await Wait(4);
            Need(panel!=null,"actual Vela menu");
        }
        async Task Start()
        {
            Need(Buttons("Align the broken star").Length==1,"original assisted option preserved before optional path");
            Click("Calibrate the rings by hand");await Wait(4);
            Click("Begin hand calibration");await Wait(8);
            Need(OrreryActive&&orreryStep==0&&!j.HasDeed(0)&&panel==null,"actual optional hand calibration starts with no deed");
        }
        async Task Read(int dial)
        {
            await WalkTo(OrreryDialPoint(dial));
            Need(NearOrreryDial()==dial&&OrreryGround&&OrreryStill,"actual floor dial and stopped motion");
            KeyState(Key.Q,true);
            await Until(()=>orreryReadDial==dial&&orreryReadHeld>=OrreryReadSeconds,90,
                "actual sustained Q reads engraved dial");
            KeyState(Key.Q,false);await Wait(3);
            Need(orreryReadDial==dial&&orreryReadHeld>=OrreryReadSeconds&&
                (Prompt()=="E Align "+OrreryNames[dial]||Prompt()=="◆ Aligned "+OrreryNames[dial]),
                "actual current physical dial is identified");
        }
        async Task Hazard(float expected)
        {
            // Only the long overland approach is staged. Field physics and
            // the actual two living Maw Basin guards remain unchanged.
            Approach(Center(District.Danger)+Vector3.Back*10.8f,"Maw Basin hazard rim");
            await Wait(8);
            Need(InDanger(body.Position)&&!Calm&&hunter.Hp>0&&flanker.Hp>0&&
                Mathf.IsEqualApprox(FieldAtPlayer().Drain,expected),"actual unchanged danger and field drain "+expected);
            float hp=life;float before=time;
            await Wait(12);
            float measured=hp-life;
            Need(Mathf.Abs(measured-expected*(time-before))<.10f&&life>MaxLife*.25f,
                "actual per-frame environmental HP drain "+measured+" expected "+expected*(time-before));
            GD.Print($"ORRERY ACTUAL HAZARD drain={expected}/s measured={measured:0.000} over {time-before:0.000}s");
        }
        try
        {
            var saved=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Journey.Route==1&&
                x.Journey.Cleared==3&&x.Journey.StoryChapter==Journey.StoryLength&&!x.Legacy);
            EnterJourney(saved.Path,saved.Journey,saved.Wardrobe);await Wait(12);
            Need(j.Awakened&&!j.HasDeed(0),"actual earned pre-deed profile");
            if(j.Realm!=2)
            {
                Approach(gatePos+Vector3.Back*1.8f,"real realm gate");await Wait(8);
                Tap(Key.E);await Wait(4);Click("Hueco Mundo");await Wait(10);Close();
            }
            Need(j.Realm==2&&!j.HasDeed(0),"actual Hueco realm before deed");
            var prior=(j.Level,j.Xp,j.Coins,j.Kills,j.Cleared,j.StoryChapter);
            stage="actual old hazard";await Hazard(4);
            stage="original Vela approach";
            Approach(Center(District.Station)+Vector3.Back*6.2f,"existing observatory approach");await Wait(16);
            await Vela();
            var original=world.GetNode<StaticBody3D>("Block_0_1");
            var axis=Center(District.Station)+new Vector3(0,16,1);
            var rings=original.GetChildren().OfType<MeshInstance3D>().Where(x=>x.Mesh is TorusMesh&&
                x.Position.DistanceTo(axis)<.001f).ToArray();
            Need(rings.Length==3&&rings.Select(x=>((TorusMesh)x.Mesh!).Rings).All(x=>x==112),
                "actual original three precessing instrument rings");
            if(assisted)
            {
                stage="old assisted Vela choice";
                Click("Align the broken star");await Wait(10);
                Need(!OrreryActive&&j.HasDeed(0),"actual assisted deed remains immediate");
            }
            else
            {
                stage="cancel at Vela";await Start();
                Need(orreryCalibration!.GetChildCount()==3&&
                    orreryCalibration.FindChildren("*","CollisionShape3D",true,false).Count==0,
                    "actual three new temporary owners, no collider");
                for(int i=0;i<3;i++)
                {
                    var pos=OrreryDialPoint(i);
                    Need(Mathf.Abs(Flat(pos-Center(District.Station)).Length()-8.67f)<.001f&&
                        orreryCalibration.GetChild<Node3D>(i).Position.DistanceTo(pos)<.001f,
                        "actual engraved 72-division radius and dial geometry");
                }
                await Vela();Click("Cancel hand calibration");await Wait(8);
                Need(!OrreryActive&&!j.HasDeed(0),"actual Vela cancel with no receipt");
                stage="leave observatory cancel";
                await Vela();await Start();
                await WalkTo(Center(District.Station)+Vector3.Back*26,.6f);
                Need(!OrreryActive&&!j.HasDeed(0),"actual departure cancels unproved ritual");
                await Vela();await Start();

                stage="premature and airborne dial";
                await WalkTo(OrreryDialPoint(1));
                Need(NearOrreryDial()==1&&OrreryGround&&Prompt().StartsWith("Hold Q"),"actual unread moon engraving");
                Tap(Key.E);await Wait(4);
                KeyState(Key.Q,true);await Wait(8);KeyState(Key.Q,false);Tap(Key.E);await Wait(4);
                Need(orreryStep==0&&!j.HasDeed(0),"both premature E and short Q rejected");
                await Read(1);
                Tap(Key.F);await Wait(3);KeyState(Key.Space,true);await Wait(10);KeyState(Key.Space,false);
                Need(Flying&&!OrreryGround,"actual admitted flight over dial");
                Tap(Key.E);await Wait(4);
                Need(orreryStep==0&&!j.HasDeed(0)&&orreryReadHeld<OrreryReadSeconds,
                    "actual airborne E clears read and never aligns");
                Tap(Key.F);await Until(()=>!Flying&&body.IsOnFloor(),180,"actual physical landing");
                await Read(1);Tap(Key.E);await Wait(6);
                Need(orreryStep==1&&orrerySeals[1]!.Visible&&!j.HasDeed(0),"actual correct first moon alignment");
                await Read(1);Tap(Key.E);await Wait(5);
                Need(orreryStep==1&&!j.HasDeed(0),"actual repeated dial never advances");

                stage="wrong physical dial";
                await Read(2);Tap(Key.E);await Wait(8);
                Need(orreryStep==0&&orrerySeals.All(x=>x!=null&&!x.Visible)&&!j.HasDeed(0),
                    "actual out-of-order star resets only transient sequence");
                stage="actual correct complete ritual";
                for(int i=0;i<3;i++)
                {
                    int dial=new[]{1,0,2}[i];
                    await Read(dial);Tap(Key.E);await Wait(8);
                    if(i<2)Need(orreryStep==i+1&&orrerySeals[dial]!.Visible&&!j.HasDeed(0),
                        "partial physical alignment, no permanent deed");
                }
                Need(j.HasDeed(0)&&!OrreryActive,"actual three physical alignments earn original permanent deed");
            }
            Need(j.NextDeed==1&&townPin?.Point==Center(District.Danger)&&!j.HasDeed(1)&&
                prior==(j.Level,j.Xp,j.Coins,j.Kills,j.Cleared,j.StoryChapter),"original next field action, no XP/coins/hunts/story changes");
            stage="actual halved hazard";await Hazard(2);
            stage="repeat Vela no stacking";
            Approach(Center(District.Station)+Vector3.Back*6.2f,"return to original observatory");await Wait(16);
            await Vela();
            Need(Buttons("Align the broken star").Length==0&&Buttons("Calibrate the rings by hand").Length==0&&j.HasDeed(0),
                "actual completed quest offers neither assisted nor manual deed again");
            Click("Leave");await Wait(4);
            var loaded=characters.List(()=>Wardrobe.Starter(1)).Single(x=>x.Path==saved.Path);
            Need(loaded.Journey.HasDeed(0)&&!loaded.Journey.HasDeed(1)&&
                prior==(loaded.Journey.Level,loaded.Journey.Xp,loaded.Journey.Coins,loaded.Journey.Kills,
                    loaded.Journey.Cleared,loaded.Journey.StoryChapter),"same original saved deed, no extra rewards");
            GD.Print($"ORRERY {(assisted?"ASSISTED":"MANUAL")} PASS actual original geometry, Vela interaction, same hazard 4->2, saved original deed and no extra rewards");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError("ORRERY FAILED "+stage+": "+e);GetTree().Quit(1);}
        finally{Walk(false);KeyState(Key.Q,false);KeyState(Key.Space,false);}
    }
}
