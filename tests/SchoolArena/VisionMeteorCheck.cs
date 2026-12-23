using Godot;
using System.IO;

namespace Adventure;

// Real Meteor Sketch opener and paired finale, exact ordinary and peak V.
// Baseline flag exercises the old actual disc and same combat footprint;
// no direct synthetic damage or new hitboxes.
public partial class VisionMeteorCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/vision-meteor-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Meteor test.");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckVisionMeteor();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckVisionMeteor()
    {
        const float dt=1f/60;
        const int hp=100000;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        Journey Profile()
        {
            string file=ProjectSettings.GlobalizePath("user://vision-meteor.json");
            File.WriteAllText(file,"""
                {"Route":2,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Realm":1,"Cleared":3,"SurveyRank":2}
                """);
            var state=Journey.Load(file);state.StartTestRun();
            int index=Array.FindIndex(state.Schools,s=>s.Name=="Meteor Sketch");
            Need(index>=0&&state.Study(index)&&state.ReleaseUnlocked&&state.VollstandigUnlocked&&
                state.EquipTalent(Talent.None)&&state.PatrolIdentity.Side==Banner.None,"Actual earned Meteor Sketch profile");
            return state;
        }

        void MeshCheck(MeshInstance3D cue,Vector3 origin,Vector3 target,bool finale,bool peak)
        {
            Need(cue.Mesh!=null&&cue.Mesh.GetSurfaceCount()==1&&cue.MaterialOverride is ShaderMaterial,
                "One actual named meteor mesh and native surface");
            var mat=(ShaderMaterial)cue.MaterialOverride!;
            var hit=target-origin;
            Need(cue.GlobalPosition.DistanceTo(origin+Vector3.Up*1.10f)<.002f&&
                mat.GetShaderParameter("impact_position").AsVector3().DistanceTo(hit)<.002f&&
                mat.GetShaderParameter("travel").AsVector3().DistanceTo(-Vector3.Up*(finale?3.1f:1.75f))<.002f&&
                Mathf.Abs(mat.GetShaderParameter("phase").AsSingle())<.001f,
                "Exact original contact, falling direction and immediate cast phase");
            using var data=cue.Mesh!.SurfaceGetArrays(0);
            var v=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var uv=data[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var motion=data[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            var color=data[(int)Mesh.ArrayType.Color].AsColorArray();
            Need(v.Length==uv.Length&&v.Length==motion.Length&&v.Length==color.Length&&v.Length<=1300&&
                v.All(p=>float.IsFinite(p.X+p.Y+p.Z)),"Bounded finite native render payload");
            var axis=Flat(hit).Normalized();
            if(axis.LengthSquared()<.01f)axis=Vector3.Forward;
            if(baseline)
            {
                var disc=v.Where((_,i)=>Mathf.Abs(motion[i].X-2)<.01f).ToArray();
                Need(disc.Length==(finale?150:105),"Baseline actual camera-facing stone/line vertices");
                float depth=disc.Max(p=>p.Dot(axis))-disc.Min(p=>p.Dot(axis));
                Need(depth<.47f,"Baseline old disc has near-zero stone depth");
                GD.Print($"VISION METEOR BASELINE peak={peak} finale={finale} vertices={v.Length} depth={depth:F3}");
                return;
            }
            Need(v.Length==(finale?1098:741),"Exact bounded new geometry budget "+v.Length);
            var center=mat.GetShaderParameter("core_center").AsVector3();
            float radius=mat.GetShaderParameter("core_radius").AsSingle();
            Need(center.DistanceTo(hit+Vector3.Up*(finale?1.50f:.86f))<.002f&&
                Mathf.IsEqualApprox(radius,finale?(peak?1.43f:1.25f):(peak?.68f:.59f)),
                "Actual full rock center and distinct stage power");
            var sectors=Enumerable.Range(0,v.Length).Where(i=>motion[i].X<.5f)
                .GroupBy(i=>motion[i].Y).Select(g=>g.ToArray()).ToArray();
            Need(sectors.Length==(finale?8:5)&&sectors.All(g=>g.Length==60),
                "Solid rock separated into real sector meshes, not planar rays");
            // Each sector must have closed topology: every edge exactly
            // twice, including the common apex/axis interior cut planes.
            (Vector3,Vector3) EdgeKey(Vector3 a,Vector3 b)
            {
                int x=a.X.CompareTo(b.X);if(x!=0)return x<0?(a,b):(b,a);
                int y=a.Y.CompareTo(b.Y);if(y!=0)return y<0?(a,b):(b,a);
                return a.Z<=b.Z?(a,b):(b,a);
            }
            foreach(var sector in sectors)
            {
                var edges=new Dictionary<(Vector3,Vector3),int>();
                for(int i=0;i<sector.Length;i+=3)
                {
                    var a=v[sector[i]];var b=v[sector[i+1]];var c=v[sector[i+2]];
                    Need((b-a).Cross(c-a).LengthSquared()>1e-12f,"Degenerate rock wedge face");
                    foreach(var e in new[]{EdgeKey(a,b),EdgeKey(b,c),EdgeKey(c,a)})
                        edges[e]=edges.GetValueOrDefault(e)+1;
                }
                Need(edges.Values.All(n=>n==2),"A meteor wedge is not a closed volume");
            }
            var stone=sectors.SelectMany(g=>g.Select(i=>v[i])).ToArray();
            float xspan=stone.Max(p=>p.X)-stone.Min(p=>p.X);
            float yspan=stone.Max(p=>p.Y)-stone.Min(p=>p.Y);
            float zspan=stone.Max(p=>p.Z)-stone.Min(p=>p.Z);
            Need(new[]{xspan,yspan,zspan}.All(s=>s>radius*1.50f&&s<radius*2.1f),
                "Stone must fill all three axes, not another thin painted plane");
            var instant=Enumerable.Range(0,v.Length).Where(i=>Mathf.Abs(motion[i].X-3)<.01f).ToArray();
            Need(instant.Length>100&&instant.All(i=>uv[i].X<0)&&instant.All(i=>v[i].DistanceTo(hit)<2.6f),
                "True immediate mark retained at original impact without a fabricated remote second event");
            Need(motion.Count(m=>Mathf.Abs(m.X-2)<.01f)==(finale?144:72),
                "Closed small dimensional after-fracture debris");
            GD.Print($"VISION METEOR PASS peak={peak} finale={finale} vertices={v.Length} "+
                $"closedWedges={sectors.Length} size={xspan:F2}/{yspan:F2}/{zspan:F2}");
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;j=Profile();wardrobe=Wardrobe.Starter(2);Build();SetupNetwork();await Frames(4);
            foreach(bool peak in new[]{false,true})
            {
                j=Profile();Close();ResetFlow();ResetReiatsu();release=new();EndRegalia();Refit();
                time=20+(peak?20:0);life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes){f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Hp=0;f.A.Root.Hide();}
                var primary=foes[2];var inner=foes[3];var excluded=foes[4];
                var origin=new Vector3(0,0,-10);
                Vector3[] Positions(Vector3 a)
                {
                    var p=origin+a*8;return [p,p+a.Cross(Vector3.Up)*1.65f,p+a.Cross(Vector3.Up)*3.3f];
                }
                Vector3 axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    Positions(a).All(p=>ClearTownPath(origin,p))&&Positions(a).Skip(1).All(p=>ClearTownPath(Positions(a)[0],p)));
                Need(axis!=Vector3.Zero,"Real open Meteor lane");
                var spots=Positions(axis);
                Foe[] foesHere=[primary,inner,excluded];
                for(int i=0;i<3;i++)
                {
                    var f=foesHere[i];f.A.Pos=spots[i];f.Hp=f.Max=hp;f.A.Root.Show();
                    Need(!f.Heavyweight&&!Friendly(f)&&!Shielded(f),"Eligible true Burst foe");
                }
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;focus=primary;
                await Frames(2);
                for(int i=0;i<3;i++){await Frames(1);body.Velocity=Vector3.Down*2;body.MoveAndSlide();}
                Need(body.IsOnFloor()&&!InFlight,"Actual grounded Siege requirement");
                release.Land(true,false,false,false);ActivateRelease();
                if(peak){ActivateRelease();ActivateRelease();}
                Need(Released&&release.Vollstandig==peak,"Actual release stage");
                energy=90;var school=j.ActiveSchool!;
                int Raw(int basis)
                {
                    int damage=j.Stats.Damage(basis,j.AttackStat(school.Stat,Released,release.Segunda));
                    if(release.FinalForm)damage+=damage/5;
                    if(release.Vollstandig)damage+=damage*3/10;
                    return damage;
                }
                MeshInstance3D Meteor()
                {
                    var matching=worldActors.GetChildren().OfType<MeshInstance3D>().Where(m=>
                        m.Name.ToString().StartsWith("QuincySignature_MeteorSketch")&&!m.IsQueuedForDeletion()).ToArray();
                    Need(matching.Length==1,"No missing/doubled signature");return matching.Single();
                }
                async Task Settle(MeshInstance3D cue)
                {
                    var paint=(ShaderMaterial)cue.MaterialOverride!;
                    var saved=foesHere.Select(f=>f.Hp).ToArray();
                    for(int i=0;i<60;i++)
                    {
                        await Frames(1);time+=dt;recovery=Mathf.Max(0,recovery-dt);
                        for(int id=5;id<extraCooldowns.Length;id++)extraCooldowns[id]=Mathf.Max(0,extraCooldowns[id]-dt);
                        body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                        if(i==7||i==23)Need(GodotObject.IsInstanceValid(cue)&&
                            paint.GetShaderParameter("phase").AsSingle()>(i==7?.03f:.28f),
                            "Native meteor phase must actually advance");
                    }
                    Need(!GodotObject.IsInstanceValid(cue)&&saved.SequenceEqual(foesHere.Select(f=>f.Hp)),
                        "Same .82s native cleanup and zero duplicate damage while visual animates");
                }
                var open=j.TechniqueFor(11);
                int one=j.FactionStrike((int)open.Shape,Raw(open.Damage(j.Power)),false);
                Need(school.Play.AreaFor(11)==Area.Point&&school.Play.AreaFor(12)==Area.Burst&&
                    open.Cost==16&&open.Range==12,"Existing authored school profile");
                var before=body.Position;var aim=primary.A.Pos;
                CastTechnique(11);
                Need(hp-primary.Hp==one&&inner.Hp==hp&&excluded.Hp==hp&&
                    Mathf.Abs(energy-(90-open.Cost))<.002f&&Mathf.Abs(extraCooldowns[11]-open.Cooldown)<.002f&&
                    Mathf.Abs(recovery-.28f)<.002f,"Actual point opener HP/cost/range unchanged");
                MeshInstance3D cue=Meteor();MeshCheck(cue,before,aim,false,peak);
                await Settle(cue);

                var ending=j.TechniqueFor(12);
                Need(body.IsOnFloor()&&!InFlight&&sequence.Marked(primary,time)&&CurrentPlay?.Trick==Adventure.Trick.Focus&&
                    ending.Range==20&&ending.Cost==27,"Actual grounded paired Burst and existing Focus window");
                Need(SchoolSplash(Area.Burst,body.Position,primary,ending.Range).SetEquals(new[]{inner}),
                    "Exact existing 2.6m Burst includes only one inside victim");
                float sp=energy;int savedPrimary=primary.Hp;
                int power=Raw(SchoolSequence.Damage(school,12,j.Power,
                    new SchoolCast(time,body.Position.DistanceTo(primary.A.Pos),false,ward>0,
                        life/MaxLife,(float)primary.Hp/primary.Max,sp-ending.Cost,j.Stats),school.Bonus));
                int main=j.FactionStrike((int)ending.Shape,power,false);
                int splash=j.FactionStrike((int)ending.Shape,SchoolPlay.Splash(Area.Burst,ending,power,1),false);
                before=body.Position;aim=primary.A.Pos;
                CastTechnique(12);
                Need(savedPrimary-primary.Hp==main&&hp-inner.Hp==splash&&excluded.Hp==hp&&
                    Mathf.Abs(energy-(sp-ending.Cost+12))<.002f&&Mathf.Abs(extraCooldowns[12]-ending.Cooldown)<.002f&&
                    Mathf.Abs(recovery-.28f)<.002f,"Actual paired Burst damage, original Focus SP, cooldown/recovery unchanged");
                GD.Print($"VISION METEOR ACTUAL peak={peak} opener={one} finale={main}/{splash}/0 SP={energy:F2}");
                cue=Meteor();MeshCheck(cue,before,aim,true,peak);
                await Settle(cue);
            }
            GD.Print("VISION METEOR COMPLETE 4 actual cue stages");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
