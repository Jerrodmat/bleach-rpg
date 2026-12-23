using Godot;
using System.IO;

namespace Adventure;

public partial class LanzaVisualCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/lanza-visual-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Lanza visual test");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckLanzaVisual();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckLanzaVisual()
    {
        const int hp=100000;
        bool baseline=OS.GetCmdlineUserArgs().Contains("--lanza-visual-old");
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        async Task Frames(int n=2){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Wait(float seconds)=>await ToSignal(GetTree().CreateTimer(seconds),SceneTreeTimer.SignalName.Timeout);

        void ReadCue(MeshInstance3D cue,Vector3 origin,Vector3 aim,float range,bool edge)
        {
            var hit=aim-origin;var axis=hit.Normalized();
            var side=axis.Cross(Vector3.Up).Normalized();var up=side.Cross(axis).Normalized();
            var mat=cue.MaterialOverride as ShaderMaterial;
            Need(cue.Mesh!=null&&cue.Mesh.GetSurfaceCount()==1&&mat!=null&&
                cue.GlobalPosition.DistanceTo(origin+Vector3.Up*1.1f)<.002f&&
                mat.GetShaderParameter("impact_position").AsVector3().DistanceTo(hit)<.002f&&
                Near(mat.GetShaderParameter("phase").AsSingle(),0),"one real mesh born at admitted primary, same instant contact");
            using var d=cue.Mesh!.SurfaceGetArrays(0);
            var v=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var uv=d[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var ch=d[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            Need(v.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&uv.Length==v.Length&&ch.Length==v.Length,
                "finite real cast geometry");
            // Keep the exact existing audio/cue regression contract: both
            // authored contact rings are already born at actual damage t0.
            var rings=Enumerable.Range(0,uv.Length).Where(i=>
                ch[i].X>2.5f&&Mathf.Abs(uv[i].X+.04f)<.0002f&&
                (Mathf.Abs(uv[i].Y-.81f)<.0002f||Mathf.Abs(uv[i].Y-.33f)<.0002f)).ToArray();
            Need(rings.Length==288&&rings.All(i=>-uv[i].X/Mathf.Max(.02f,uv[i].Y-uv[i].X)>=.045f&&
                (v[i]-hit).Length()<1.9f),"immediate real rings intact on actual target");
            if(baseline)
            {
                float far=v.Where((_,i)=>ch[i].X>2.5f).Max(p=>(p-hit).Length());
                float back=v.Min(p=>p.Dot(axis));
                Need(far>2.9f&&back<-.35f,"actual old long brush/stretched above real target-local radius");
                GD.Print($"LANZA VISUAL OLD range={hit.Length():F2} pressure max={far:F2} source tail={back:F2}");
                return;
            }
            Need(v.Length<=1704&&Near(mat!.GetShaderParameter("cast_range").AsSingle(),range),
                "one bounded actual mesh / actual range");
            Vector3[] Group(float channel)=>v.Where((_,i)=>Near(ch[i].X,channel)).ToArray();
            var spear=Group(0);var trail=Group(1);var debris=Group(2);var ring=Group(3);var floor=Group(4);
            Need(spear.Length==372&&trail.Length==384&&ring.Length==288&&
                debris.Length>=12&&debris.Length<=276&&floor.Length>0&&floor.Length<=384,
                "physical spear / after-trace / actual immediate rings and volumetric pressure");
            // Actual closed source mesh, not several planar disconnected
            // ribbons. The visible directional length is compact, not an
            // energy line filling the whole lane.
            (Vector3,Vector3) Edge(Vector3 a,Vector3 b)
            {
                int n=a.X.CompareTo(b.X);if(n!=0)return n<0?(a,b):(b,a);
                n=a.Y.CompareTo(b.Y);if(n!=0)return n<0?(a,b):(b,a);
                return a.Z<=b.Z?(a,b):(b,a);
            }
            var edges=new Dictionary<(Vector3,Vector3),int>();
            for(int i=0;i<spear.Length;i+=3)
            {
                var a=spear[i];var b=spear[i+1];var c=spear[i+2];
                Need((b-a).Cross(c-a).LengthSquared()>1e-13f,"nondegenerate physical spear face");
                foreach(var e in new[]{Edge(a,b),Edge(b,c),Edge(c,a)})edges[e]=edges.GetValueOrDefault(e)+1;
            }
            float w=spear.Max(p=>p.Dot(side))-spear.Min(p=>p.Dot(side));
            float h=spear.Max(p=>p.Dot(up))-spear.Min(p=>p.Dot(up));
            float z=spear.Max(p=>p.Dot(axis))-spear.Min(p=>p.Dot(axis));
            Need(edges.Values.All(n=>n==2)&&w>.43f&&h>.43f&&z>2.65f&&z<=2.81f&&
                spear.Max(p=>(p-hit).Dot(axis))<.001f&&
                spear.Any(p=>(p-hit).Length()<.005f)&&
                v.Where((_,i)=>ch[i].X<3.5f).All(p=>p.Length()<=range+.025f),
                $"actual closed dimensional spear width={w:F2} height={h:F2} length={z:F2}, real range");
            Need(debris.All(p=>(p-hit).Length()<=2.6f)&&debris.Any(p=>p.DistanceTo(hit)<.002f),
                "true immediately born primary flash and bounded 3D pressure fragments");
            Need(floor.All(p=>{
                var q=p+Vector3.Up;
                return SchoolPlay.Contains(Area.Burst,new(hit.X,hit.Y,hit.Z),new(q.X,q.Y,q.Z),range,.004f);
            }),"actual clipped 2.6m target burst");
            Need(edge?floor.Length<384:floor.Length==384,"real total range clips only extreme rim");
            Need(cue.GetChildCount()==0,"no new physical hit object or moving collider");
            GD.Print($"LANZA VISUAL NEW range={hit.Length():F2} spear dimensions {w:F2}/{h:F2}/{z:F2}, pressure={debris.Length}, rim={floor.Length}");
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string file=ProjectSettings.GlobalizePath("user://lanza-visual.json");
            File.WriteAllText(file,"{\"Route\":5,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            j=Journey.Load(file);int index=Array.FindIndex(j.Schools,s=>s.Name=="Black Antlers");
            Need(index>=0&&j.Study(index)&&j.ResurreccionUnlocked&&j.SegundaEtapa&&j.EquipTalent(Talent.None)&&j.Save(file),
                "actual Black Antlers progression");
            byte[] saved=File.ReadAllBytes(file);j=Journey.Load(file);j.StartTestRun();
            var school=j.ActiveSchool!;
            Need(school.Name=="Black Antlers"&&school.Finale.Name=="Lanza del Relámpago"&&
                school.Finale.Range==20&&school.Finale.Cost==26&&school.Play.AreaFor(12)==Area.Burst,
                "original actual Segunda-only Lanza catalog");
            wardrobe=Wardrobe.Starter(5);Build();SetupNetwork();await Frames(4);
            int cases=0;
            foreach(var test in new[]{(Distance:3.7f,Height:0f,Air:false,Edge:false),
                (Distance:9f,Height:2.2f,Air:true,Edge:false),(Distance:19.96f,Height:-1.4f,Air:true,Edge:true)})
            {
                release=new();EndRegalia();ResetFlow();ResetReiatsu();
                guard=false;ward=dodge=dash=recovery=0;time=20+cases*20;life=MaxLife;energy=100;saveAt=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes)
                {f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;f.Hp=0;f.A.Root.Hide();}
                var origin=new Vector3(0,test.Air?5.8f:0,-10);
                float flat=Mathf.Sqrt(test.Distance*test.Distance-test.Height*test.Height);
                Vector3 Primary(Vector3 a)=>origin+a*flat+Vector3.Up*test.Height;
                Vector3 Inside(Vector3 a)=>Primary(a)-a*.76f+a.Cross(Vector3.Up)*1.5f;
                Vector3 Outside(Vector3 a)=>Primary(a)-a*3.1f+a.Cross(Vector3.Up)*1.1f;
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                var axis=Enumerable.Range(0,16).Select(i=>Vector3.Forward.Rotated(Vector3.Up,i*Mathf.Tau/16))
                    .FirstOrDefault(a=>ClearTownPath(origin,Primary(a))&&ClearTownPath(origin,Inside(a))&&
                        ClearTownPath(origin,Outside(a))&&ClearTownPath(Primary(a),Inside(a)));
                Need(axis!=Vector3.Zero,$"actual clear ground/elevated lanes at {test.Distance}");
                var main=foes[2];var inner=foes[3];var excluded=foes[4];
                var group=new[]{main,inner,excluded};
                foreach(var f in group)
                {
                    f.Hp=f.Max=hp;f.A.Root.Show();f.CastUntil=0;
                    Need(!f.Heavyweight&&!f.ContractElite&&!f.FieldGuard&&!Friendly(f)&&!Shielded(f),"actual ordinary targets");
                }
                main.A.Pos=Primary(axis);inner.A.Pos=Inside(axis);excluded.A.Pos=Outside(axis);
                focus=main;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                release.Land(true,false,false,false);ActivateRelease();
                Need(Released&&!release.Segunda,"actual first V stage");
                float before=energy;CastTechnique(12);
                Need(main.Hp==hp&&inner.Hp==hp&&energy==before&&extraCooldowns[12]==0,"first V still cannot cast Lanza");
                ActivateRelease();
                Need(Released&&release.Segunda&&player.RegaliaFx?.Stage==Manifestation.Segunda,"actual second V stage");
                player.AdvanceRelease(1f);await Frames();
                ClearSetup();focus=main;recovery=0;energy=70;
                var art=j.TechniqueFor(12);var area=school.Play.AreaFor(12);
                Need(SchoolSplash(area,origin,main,art.Range).SetEquals(new[]{inner}),
                    "actual Burst authority accepts only true inside secondary");
                int raw=j.Stats.Damage(art.Damage(j.Power),j.AttackStat(school.Stat,Released,release.Segunda));
                int expected=j.FactionStrike((int)art.Shape,raw,false);
                int splash=j.FactionStrike((int)art.Shape,SchoolPlay.Splash(area,art,raw,1),false);
                var aim=main.A.Pos;CastTechnique(12);
                Need(hp-main.Hp==expected&&hp-inner.Hp==splash&&excluded.Hp==hp&&
                    Near(energy,70-art.Cost)&&Near(extraCooldowns[12],art.Cooldown)&&Near(recovery,.28f),
                    $"Actual unchanged Lanza damage/SP/CD: {hp-main.Hp}/{expected} {hp-inner.Hp}/{splash}");
                var cues=worldActors.GetChildren().OfType<MeshInstance3D>()
                    .Where(m=>m.Name.ToString().StartsWith("ArrancarSignature_BlackAntlers",StringComparison.Ordinal)).ToArray();
                Need(cues.Length==1,"exactly one Lanza cast cue");
                var cue=cues[0];ReadCue(cue,origin,aim,art.Range,test.Edge);
                int[] after=group.Select(f=>f.Hp).ToArray();float sp=energy;
                recovery=0;CastTechnique(12);
                Need(group.Select(f=>f.Hp).SequenceEqual(after)&&Near(energy,sp),"actual cooldown still blocks second cast");
                await Wait(.20f);
                Need(GodotObject.IsInstanceValid(cue)&&((ShaderMaterial)cue.MaterialOverride!).GetShaderParameter("phase").AsSingle()>.08f,
                    "same actual advancing contact aftermath");
                await Wait(.85f);await Frames();
                Need(!GodotObject.IsInstanceValid(cue)&&group.Select(f=>f.Hp).SequenceEqual(after),
                    "same .96 s retirement; no extra delayed damage");
                GD.Print($"LANZA VISUAL ACTUAL distance={test.Distance} height={test.Height} actual damage={hp-main.Hp}/{hp-inner.Hp}");
                cases++;
            }
            Need(cases==3&&File.ReadAllBytes(file).SequenceEqual(saved),"all actual ground/elevated range cases; original save unchanged");
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            GD.Print($"LANZA VISUAL COMPLETE {cases} actual Segunda-only casts baseline={baseline}");GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
