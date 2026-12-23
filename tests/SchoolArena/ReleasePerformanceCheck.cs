using Godot;
using System;
using System.IO;
namespace Adventure;

public partial class ReleasePerformanceCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            string sandbox=ProjectSettings.GlobalizePath("res://.godot/release-performance-test");
            if(DisplayServer.GetName()!="headless"||
                !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                    Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Use isolated release performance test profile.");
            await Actor.CheckReleasePerformances(this,OS.GetCmdlineUserArgs().Contains("--baseline"));
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

internal sealed partial class Actor
{
    readonly record struct PerformancePose(Quaternion Right,Quaternion Left,Vector2 Elbows,Vector3 Torso)
    {
        internal float Distance(PerformancePose b)=>
            (Right.AngleTo(b.Right)+Left.AngleTo(b.Left))*.5f+Elbows.DistanceTo(b.Elbows)*.2f+Torso.DistanceTo(b.Torso)*.15f;
    }
    readonly record struct PerformanceTrial(PerformancePose Coil,PerformancePose Open);

    PerformancePose SamplePerformance()=>new(Rig.RightArmPivot.Quaternion,Rig.LeftArmPivot.Quaternion,
        new(elbows[1].Rotation.X,elbows[0].Rotation.X),Rig.UpperBodyPivot.Rotation);
    static void PerformanceNeed(bool ok,string detail){if(!ok)throw new InvalidOperationException(detail);}
    static async Task<PerformanceTrial> InspectPerformance(Node3D scene,int race,string name,
        bool peak,bool legacy=false,bool twin=false,bool contact=false)
    {
        var look=Look.Default(race);
        var live=new Actor(scene,race,"Performance QA",look:look);
        var steady=new Actor(scene,race,"Mature QA",look:look);
        const float dt=1f/60f;
        try
        {
            int index=Array.FindIndex(SchoolCatalog.Routes[race],x=>x.Name==name);
            PerformanceNeed(index>=0,"Unknown actual school "+name);
            var school=SchoolCatalog.Routes[race][index];
            var visual=new ReleaseVisual(race,school.Motif,school.Pattern,0,index,
                Bankai:race==1&&peak,Vollstandig:race==2&&peak,Segunda:race==5&&peak,
                Progress:race is 3 or 4&&peak?5:0,LegacyZabimaru:legacy,TrueTwin:twin);
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            PerformanceNeed(live.useSkeleton&&steady.useSkeleton&&
                live.bones.GetBoneCount()==steady.bones.GetBoneCount()&&
                (race==3?live.bones.GetBoneCount()==20&&live.claws is {Length:2}&&steady.claws is {Length:2}&&
                    live.claws.All(p=>GodotObject.IsInstanceValid(p.Wrist)&&p.Tip.All(t=>GodotObject.IsInstanceValid(t)))&&
                    steady.claws.All(p=>GodotObject.IsInstanceValid(p.Wrist)&&p.Tip.All(t=>GodotObject.IsInstanceValid(t))):
                    live.bones.GetBoneCount()>20),"Native rig missing");
            int count=live.bones.GetBoneCount();
            for(int k=0;k<60;k++){
                float time=k*dt;
                live.Pose(time,dt,false);steady.Pose(time,dt,false);
            }
            live.WearRelease(visual,0);steady.WearRelease(visual,3);
            var tie=live.RegaliaFx;
            PerformanceNeed(tie!=null&&tie.Visual==visual&&tie.Stage==steady.RegaliaFx!.Stage,"Wrong actual release stage");
            PerformancePose coil=default,open=default;float lastGather=0,lastSpread=0;
            bool acted=false,hit=false;
            for(int k=1;k<=76;k++)
            {
                float age=k*dt,time=1+age;
                live.AdvanceRelease(dt);steady.AdvanceRelease(dt);
                if(contact&&!acted&&age>=.13f)
                {
                    live.BeginStrike(1);steady.BeginStrike(1);acted=true;
                }
                live.Pose(time,dt,false);steady.Pose(time,dt,false);
                PerformanceNeed(live.RegaliaFx==tie&&live.bones.GetBoneCount()==count&&live.Root.Position==steady.Root.Position&&
                    live.Rig.WeaponSocket.GetParent()==live.wrist&&steady.Rig.WeaponSocket.GetParent()==steady.wrist,
                    "Unexpected movement, stage or weapon/rig ownership");
                var pose=live.SamplePerformance();
                if(tie.Gather>lastGather){lastGather=tie.Gather;coil=pose;}
                if(tie.Spread>lastSpread){lastSpread=tie.Spread;open=pose;}
                if(contact&&acted&&!hit&&live.attackAge>=live.attackBeat.Contact)
                {
                    hit=true;
                    PerformanceNeed(live.attackBeat==steady.attackBeat&&live.attackAge==steady.attackAge&&
                        pose.Distance(steady.SamplePerformance())<.035f&&
                        live.Rig.WeaponSocket.GlobalPosition.DistanceTo(steady.Rig.WeaponSocket.GlobalPosition)<.025f,
                        "Existing authored hit did not win over release gesture");
                }
                PerformanceNeed(float.IsFinite(pose.Right.X)&&float.IsFinite(pose.Left.X)&&float.IsFinite(pose.Torso.Y)&&
                    live.Rig.LeftArmPivot.Scale.IsEqualApprox(steady.Rig.LeftArmPivot.Scale)&&
                    live.Rig.RightArmPivot.Scale.IsEqualApprox(steady.Rig.RightArmPivot.Scale),
                    "Non-finite or resized rig joint");
            }
            PerformanceNeed(lastGather>.97f&&lastSpread>.97f,"Actual gather/open rhythm missing");
            PerformanceNeed(!contact||hit,"Actual combat contact not sampled");
            PerformanceNeed(live.SamplePerformance().Distance(steady.SamplePerformance())<.026f,
                "Theatrical motion failed to return to ordinary stance");
            tie.Fold();steady.RegaliaFx!.Fold();
            live.AdvanceRelease(1);steady.AdvanceRelease(1);
            PerformanceNeed(live.RegaliaFx==null&&steady.RegaliaFx==null,"Release fold leaked");
            GD.Print($"RELEASE PERFORMANCE {race} {name} peak={peak} legacy={legacy} twin={twin} contact={contact} coil-to-open={coil.Distance(open):F3}");
            return new(coil,open);
        }
        finally{
            live.ClearRelease();steady.ClearRelease();live.Root.QueueFree();steady.Root.QueueFree();
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
        }
    }

    internal static async Task CheckReleasePerformances(Node3D scene,bool baseline)
    {
        var keys=new[]{"Night Arc","Winter Veil","Spine Whip","Orchid Rain","Red Loom","Still Mirror","Viper Reed","Ember Compass","Rime Crown"};
        var zan=new Dictionary<string,PerformanceTrial>();
        foreach(string key in keys)zan[key]=await InspectPerformance(scene,1,key,true);
        void Distinct(PerformanceTrial a,PerformanceTrial b,string label,float post)
        {
            float coil=a.Coil.Distance(b.Coil),open=a.Open.Distance(b.Open);
            float score=(coil+open)*.5f;
            if(baseline)PerformanceNeed(score<.040f,"Baseline generic gesture no longer reproduced: "+label+" "+score);
            else PerformanceNeed(score>post,"Authored forms still share the same silhouette: "+label+" "+score);
            GD.Print($"RELEASE SILHOUETTE {(baseline?"OLD":"NEW")} {label} gather={coil:F3} open={open:F3} mean={score:F3}");
        }
        Distinct(zan["Night Arc"],zan["Ember Compass"],"Zangetsu / Zanka no Tachi",.30f);
        Distinct(zan["Orchid Rain"],zan["Rime Crown"],"Senbonzakura / Daiguren",.30f);
        Distinct(zan["Winter Veil"],zan["Spine Whip"],"Hakka no Togame / Soo Zabimaru",.30f);
        Distinct(zan["Red Loom"],zan["Viper Reed"],"Benihime / Shinso",.25f);
        Distinct(zan["Still Mirror"],zan["Night Arc"],"Kyoka / Zangetsu",.24f);
        var emberShikai=await InspectPerformance(scene,1,"Ember Compass",false);
        Distinct(emberShikai,zan["Ember Compass"],"Ryujin Jakka / Zanka no Tachi",.50f);
        var legacy=await InspectPerformance(scene,1,"Spine Whip",true,legacy:true);
        Distinct(legacy,zan["Spine Whip"],"Hihio / Soo",.25f);
        // Twin posture uses real independent left weapon mount and does not
        // share a generic comparison because its old guard is already unique.
        await InspectPerformance(scene,1,"Night Arc",false,twin:true);
        var polar=await InspectPerformance(scene,2,"Polar Shift",true);
        var future=await InspectPerformance(scene,2,"Forked Future",true);
        Distinct(polar,future,"Antithesis / Almighty",.25f);
        var pantera=await InspectPerformance(scene,5,"Blue Prowler",false);
        var tiburon=await InspectPerformance(scene,5,"Flood Shark",false);
        var wing=await InspectPerformance(scene,5,"Dark Pinion",false);
        var segunda=await InspectPerformance(scene,5,"Black Antlers",true);
        Distinct(pantera,tiburon,"Pantera / Tiburon",.24f);
        Distinct(wing,segunda,"Murcielago / Segunda",.20f);
        await InspectPerformance(scene,3,"Caustic Coil",true);
        var cuff=await InspectPerformance(scene,4,"Giant Cuff",true);
        var book=await InspectPerformance(scene,4,"Folded Page",true);
        Distinct(cuff,book,"Giant Cuff / Book of End",.25f);
        await InspectPerformance(scene,1,"Night Arc",true,contact:true);
        await InspectPerformance(scene,2,"Polar Shift",true,contact:true);
        await InspectPerformance(scene,5,"Black Antlers",true,contact:true);
        GD.Print($"RELEASE PERFORMANCE CHECK {(baseline?"BASELINE":"POST")} COMPLETE 24 authored native pairs");
    }
}
