using Godot;
using System.IO;
namespace Adventure;

public partial class QaReleaseWarmupCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/qa-release-warmup-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated headless qa-release-warmup-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        base._Ready();SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckQaReleaseWarmup();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckQaReleaseWarmup()
    {
        static void Need(bool ok,string why){if(!ok)throw new Exception(why);}
        async Task Frames(int n=3){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        try
        {
            string name="BleachRPG-CloudPreview-v64-PIPE01",path=Path.Combine(Path.GetTempPath(),name);
            string[] a=[QaCapture.Switch,QaReleaseWarmup.CoverSwitch],b=[QaCapture.Switch,QaReleaseWarmup.WaveSwitch];
            bool Gate(string[] args,string display="Windows",bool render=true,bool custom=true,string preview="BleachRPG-CloudPreview-v64-PIPE01",
                string? dir=null,string renderer="forward_plus",string school="Night Arc",bool attached=true,bool busy=false,bool art=true)
                =>QaReleaseWarmup.Eligible(args,display,render,custom,preview,dir??path,renderer,school,attached,busy,art);
            Need(Gate(a)&&Gate(b)&&Gate(b,renderer:"mobile")&&
                QaReleaseWarmup.SelectArm(a)==QaReleaseWarmup.Arm.Cover&&QaReleaseWarmup.SelectArm(b)==QaReleaseWarmup.Arm.Wave,
                "pure gate did not accept exact real preview configurations");
            Need(!Gate([])&&!Gate([QaReleaseWarmup.WaveSwitch])&&
                !Gate([QaCapture.Switch,QaReleaseWarmup.WaveSwitch,QaReleaseWarmup.CoverSwitch])&&
                !Gate(b,display:"headless")&&!Gate(b,render:false)&&!Gate(b,custom:false)&&!Gate(b,preview:"production")&&
                !Gate(b,dir:"relative/path")&&!Gate(b,renderer:"gl_compatibility")&&!Gate(b,school:"Winter Veil")&&
                !Gate(b,attached:false)&&!Gate(b,busy:true)&&!Gate(b,art:false),
                "strict opt-in, no ordinary/headless/ambiguous/busy/non-Night Arc gate");
            // Gate tests above are argument-policy tests only; never
            // pretending the synthetic Windows value is a real renderer.
            string file=ProjectSettings.GlobalizePath("user://qa-release-warmup-synthetic.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Pages":1,"Cleared":3,"SurveyRank":2,"Remembered":7,"BellflowerRank":3,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true}""");
            byte[] disk=File.ReadAllBytes(file);
            var character=Journey.Load(file);character.StartTestRun();
            int index=Array.FindIndex(character.Schools,s=>s.Name=="Night Arc");
            Need(index>=0&&character.Study(index)&&character.BankaiUnlocked,"actual isolated Night Arc profile");
            var look=Wardrobe.Starter(1);look.Name="PIPE01 native";
            EnterJourney("",character,look);await Frames();
            TrySchool(index);await Frames(5);
            Need(dojo!=null&&dojo.inDojo&&dojo.j.ActiveSchool?.Name=="Night Arc"&&dojo.GetViewport() is SubViewport,
                "actual Mirror Lake rehearsal");
            var rehearsal=dojo!;
            var room=(SubViewport)rehearsal.GetViewport();
            Need(dojoWarmup==null&&!panel!.FindChildren("*","Node",true,false).OfType<QaReleaseWarmup>().Any()&&
                rehearsal.IsPhysicsProcessing()&&room.RenderTargetUpdateMode==SubViewport.UpdateMode.Always,
                "actual headless opt-in incorrectly installed or paused graphical preparation");
            var portraits=FindChildren("*","SubViewport",true,false).OfType<SoulIcon>().Where(p=>!p.IsQueuedForDeletion()).ToArray();
            Need(portraits.Length>=1,"native actual portrait viewports not enumerated");
            GD.Print($"PIPE01 native CPU settings root={GetTree().Root.Msaa3D} dojo={room.Msaa3D} portraits={string.Join(",",portraits.Select(p=>p.Msaa3D))}; NOT a target GPU measurement");
            // This isolated direct factory audit intentionally bypasses the
            // graphical controller, never FramePostDraw or success telemetry.
            // Freeze real rehearsal physics; test exact state before/after
            // render-only sample and ordinary visual factory.
            rehearsal.SetPhysicsProcess(false);
            object Snapshot()=>new {
                rehearsal.j.Level,rehearsal.j.Route,rehearsal.j.SchoolIndex,rehearsal.time,
                rehearsal.life,rehearsal.energy,rehearsal.recovery,rehearsal.ward,
                rehearsal.dash,rehearsal.dodge,rehearsal.release.Active,rehearsal.release.Bankai,rehearsal.release.Remaining,
                rehearsal.dojoDamage,rehearsal.dojoCombos,rehearsal.dojoDuel,
                rehearsal.body.Position,rehearsal.body.Velocity,
                TargetHp=rehearsal.foes[0].Hp,TargetPos=rehearsal.foes[0].A.Pos,
                rehearsal.saveAt,ParentLevel=j.Level,ParentSchool=j.SchoolIndex,ParentHp=life,ParentEnergy=energy,
                ParentPos=body.Position
            };
            var state=Snapshot();
            var cooldowns=rehearsal.cooldown.ToArray();var extras=rehearsal.extraCooldowns.ToArray();
            int actorsBefore=rehearsal.worldActors.GetChildCount(),tweensBefore=GetTree().GetProcessedTweens().Count;
            var from=new Vector3(0,0,4);var target=from+Vector3.Up*1.10f;
            var sample=ZanInkCinematics.MountBlackWaveWarmSample(rehearsal.worldActors,target,Vector3.Forward);
            Need(sample!=null&&sample.Mesh is ArrayMesh mesh&&sample.GetViewport()==room&&
                sample.GetParent()==rehearsal.worldActors&&sample.GetChildCount()==0&&sample.Name=="QaBlackWaveWarmSample"&&
                sample.ProcessMode==ProcessModeEnum.Disabled&&sample.GlobalPosition.DistanceTo(target)<.002f&&
                rehearsal.worldActors.GetChildCount()==actorsBefore+1&&GetTree().GetProcessedTweens().Count==tweensBefore,
                "actual one render-only mesh mount; no caster, action owner or tween");
            var array=(ArrayMesh)sample!.Mesh!;
            Need(array.SurfaceGetArrayIndexLen(0)==5640&&array.SurfaceGetArrayLen(0)==1387,"actual normal geometry/index budget");
            var material=(ShaderMaterial)sample.MaterialOverride;
            Need(material.GetShaderParameter("canonical_geometry").AsBool()&&!material.GetShaderParameter("moving").AsBool()&&
                Mathf.IsEqualApprox(material.GetShaderParameter("phase").AsSingle(),.25f),"actual render-only phase");
            Need(state.Equals(Snapshot())&&extras.SequenceEqual(rehearsal.extraCooldowns)&&cooldowns.SequenceEqual(rehearsal.cooldown)&&
                File.ReadAllBytes(file).SequenceEqual(disk),"direct preparation changed actual rehearsal or parent combat/save state");
            SchoolSignatures.Draw(rehearsal.worldActors,"Night Arc",from,from,Vector3.Forward,Vector3.Back,0,true,true,false);
            var live=rehearsal.worldActors.GetChildren().OfType<MeshInstance3D>()
                .Single(m=>m.Name.ToString().StartsWith("ZanBlackGetsugaWave",StringComparison.Ordinal));
            var liveMat=(ShaderMaterial)live.MaterialOverride;
            Need(live.Mesh==sample.Mesh&&liveMat!=material&&liveMat.Shader==material.Shader&&
                live.GlobalTransform.IsEqualApprox(sample.GlobalTransform)&&live.CustomAabb.IsEqualApprox(sample.CustomAabb)&&
                live.CastShadow==sample.CastShadow&&live.ExtraCullMargin==sample.ExtraCullMargin&&
                liveMat.GetShaderParameter("phase").AsSingle()==0f,
                "actual shared normal cache resource and exact production shader/transform/culling");
            foreach(string k in new[]{"flight","moving","canonical_geometry","wave_right","wave_width","wave_up","wave_forward"})
                Need(material.GetShaderParameter(k).Equals(liveMat.GetShaderParameter(k)),"production material drift "+k);
            sample.Hide();
            // Actual existing visual effect tween completes, sample is
            // immutable/no tween and hidden under room ownership.
            await ToSignal(GetTree().CreateTimer(1.18f),SceneTreeTimer.SignalName.Timeout);await Frames();
            Need(!GodotObject.IsInstanceValid(live)&&GodotObject.IsInstanceValid(sample)&&!sample.IsVisibleInTree()&&
                rehearsal.worldActors.GetChildCount()==actorsBefore+1&&
                Mathf.IsEqualApprox(material.GetShaderParameter("phase").AsSingle(),.25f),
                "ordinary visual expires, hidden warm sample remains without simulation");
            Need(state.Equals(Snapshot())&&extras.SequenceEqual(rehearsal.extraCooldowns)&&cooldowns.SequenceEqual(rehearsal.cooldown)&&
                File.ReadAllBytes(file).SequenceEqual(disk),"actual render-only lifecycle changed combat/progression/save");
            DojoInput(new InputEventKey{Keycode=Key.Escape,Pressed=true});await Frames(6);
            Need(dojo==null&&!GodotObject.IsInstanceValid(sample)&&!GodotObject.IsInstanceValid(room)&&
                panel is PathBook&&File.ReadAllBytes(file).SequenceEqual(disk),"actual Escape room/cache/sample retirement");
            GD.Print("PASS PIPE01 gate, real headless skip, actual normal mesh/material/no-tween parity, unchanged rehearsal and parent state, Esc cleanup. NO GPU rendering or warm success asserted.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
