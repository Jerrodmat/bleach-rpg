using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class BookOfEndCueCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/book-of-end-cue-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Book of the End test.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckBookOfEndCue();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckBookOfEndCue()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool pass,string detail)
        {
            if(!pass)throw new InvalidOperationException(detail);
        }
        async Task Frames(int n)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        async Task Wait(float seconds)
        {
            await ToSignal(GetTree().CreateTimer(seconds),SceneTreeTimer.SignalName.Timeout);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        MeshInstance3D[] Cues()=>worldActors.GetChildren().OfType<MeshInstance3D>()
            .Where(n=>!n.IsQueuedForDeletion()&&n.Name.ToString().StartsWith("FullbringSignature_FoldedPage",StringComparison.Ordinal))
            .ToArray();
        (Vector3[] Vertices,int Red,ShaderMaterial Material) MeshData(MeshInstance3D cue)
        {
            Need(cue.Mesh is { } mesh&&mesh.GetSurfaceCount()==1&&cue.MaterialOverride is ShaderMaterial,
                "Exactly one transient timed mesh");
            using var arrays=cue.Mesh!.SurfaceGetArrays(0);
            var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var color=arrays[(int)Mesh.ArrayType.Color].AsColorArray();
            var uv=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            Need(vertices.Length==color.Length&&vertices.Length==uv.Length&&vertices.Length is >=60 and <=1800&&
                vertices.All(v=>float.IsFinite(v.X+v.Y+v.Z))&&uv.All(v=>v.X>=0&&v.Y<=1&&v.X<v.Y),
                "Bounded valid authored mesh and timing");
            return (vertices,color.Count(c=>c.R>.15f&&c.R>3*c.G&&c.R>2*c.B),
                (ShaderMaterial)cue.MaterialOverride!);
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string seed=ProjectSettings.GlobalizePath("user://book-source.json");
            Directory.CreateDirectory(Path.GetDirectoryName(seed)!);
            File.WriteAllText(seed,"""{"Route":4,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Pages":1,"Realm":0,"Cleared":3}""");
            j=Journey.Load(seed);j.StartTestRun();wardrobe=Wardrobe.Starter(4);Build();SetupNetwork();
            await Frames(4);
            var school=j.Schools.Single(s=>s.Name=="Folded Page");
            Need(j.Study(Array.IndexOf(j.Schools,school))&&school.Pattern==Pattern.Echo&&school.SameTarget&&
                school.Starter.Name=="Dog Ear"&&school.Finale.Name=="Rewrite","Actual authored school kit");
            var foe=foes.Single(f=>f.WorldId==1);
            foreach(var other in foes.Where(x=>x!=foe)){other.Hp=0;other.A.Root.Hide();}
            var origin=new Vector3(0,0,-10);
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Right,Vector3.Left}.FirstOrDefault(v=>
                ClearTownPath(origin,origin+v*3)&&!InsideRaid(origin+v*3));
            Need(axis!=Vector3.Zero,"Real clear target lane");

            async Task<(int Vertices,int Red,int Damage)> Cast(bool paired)
            {
                ResetFlow();EndRegalia();release=new();ResetReiatsu();
                time+=20;life=MaxLife;energy=100;guard=false;ward=dash=dodge=recovery=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                foe.A.Pos=origin+axis*3;foe.Recover();foe.Max=24000;foe.Hp=10000;foe.Delay=12;
                focus=foe;yaw=Facing(axis);
                release.Land(true,false,false,false);ActivateRelease();
                Need(Released&&!Online,"Actual Fullbring release");
                var reveal=Cues().Single();
                var releaseData=MeshData(reveal);
                Need(baseline||releaseData.Red>=6,"Release shows physical red bookmark");
                await Wait(1.02f);
                Need(Cues().Length==0,"Release cue cleanup");
                if(paired)
                {
                    CastTechnique(11);
                    Need(foe.Hp<10000&&sequence.Marked(foe,time),"Actual live Dog Ear prepares selected foe");
                    var first=Cues().Single();
                    Need(baseline||MeshData(first).Red>=6,"Actual opener bookmark cut");
                    await Wait(.63f);
                    Need(Cues().Length==0,"Opener cleanup");
                    // Isolate the next legal contact; no enemy or pose ticks
                    // are claimed. Keep the existing same-target time window.
                    recovery=0;time+=.63f;focus=foe;
                }
                int before=foe.Hp;
                float spiritBefore=energy;
                int raw=SchoolSequence.Damage(school,12,j.Power,
                    new SchoolCast(time,3,false,false,1,(float)foe.Hp/foe.Max,energy-school.Finale.Cost,j.Stats),
                    paired?school.Bonus:0);
                int expected=j.Stats.Damage(raw,j.AttackStat(school.Stat,true,release.Segunda));
                CastTechnique(12);
                Need(before-foe.Hp==expected&&expected>0&&foe.Hp>0,"Existing exact qualified/unqualified damage");
                Need(Mathf.Abs(energy-(spiritBefore-school.Finale.Cost))<.001f&&
                    Mathf.Abs(extraCooldowns[12]-school.Finale.Cooldown)<.001f&&
                    Mathf.Abs(recovery-.28f)<.001f,"Existing cost, cooldown and recovery");
                Need(!sequence.Marked(foe,time),"Same-target mark consumed");
                var cue=Cues().Single();var data=MeshData(cue);
                Need(cue.GlobalPosition.IsEqualApprox(origin+Vector3.Up*1.10f),"Existing caster-relative effect anchor");
                await Wait(.20f);
                Need(data.Material.GetShaderParameter("phase").AsSingle()>0,"Actual phase advances");
                await Wait(.65f);
                Need(Cues().Length==0,"Finale cleanup");
                return (data.Vertices.Length,data.Red,expected);
            }

            var ordinary=await Cast(false);
            var qualified=await Cast(true);
            Need(qualified.Damage>ordinary.Damage,"Actual same-target bonus retained");
            if(baseline)Need(qualified.Vertices==ordinary.Vertices,"Baseline payoff only scales existing geometry");
            else Need(qualified.Vertices>=ordinary.Vertices+60&&qualified.Red>ordinary.Red,
                "Qualified Rewrite must contain genuinely additional red branching geometry");
            GD.Print($"BOOK OF END {(baseline?"BASELINE":"PASS")} unpaired={ordinary.Vertices}/{ordinary.Damage} paired={qualified.Vertices}/{qualified.Damage} red={ordinary.Red}/{qualified.Red}");

            // Vertical/elevated presentation is separate from the real hit
            // fixture, to verify caster-relative target coordinates and bounds.
            FullbringSignatureEffects.Draw(worldActors,"Folded Page",new Vector3(1,3,2),new Vector3(1,6,-2),
                Vector3.Forward,Vector3.Back,0,12,true);
            var elevated=Cues().Single();var geometry=MeshData(elevated);
            Need(elevated.GlobalPosition.IsEqualApprox(new Vector3(1,4.1f,2))&&geometry.Vertices.Max(v=>v.Y)>3.4f,
                "Elevated accepted target preserved");
            if(!baseline)
            {
                Need(geometry.Vertices.Any(v=>v.X<-.65f&&v.Y>2.3f&&v.Z<-3.4f)&&
                    geometry.Vertices.Any(v=>v.X>.65f&&v.Y>2.3f&&v.Z<-3.4f),
                    "Both divergent leaves surround the actual elevated target");
            }
            await Wait(.86f);Need(Cues().Length==0,"Elevated cue cleanup");
            GD.Print($"BOOK OF END {(baseline?"BASELINE":"CHECK")} COMPLETE actual paired vs unpaired damage, visual branch, timing, elevated target and cleanup");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
