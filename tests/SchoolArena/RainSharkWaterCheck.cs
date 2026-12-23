using Godot;
using System.IO;

namespace Adventure;

public partial class RainSharkWaterCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/rain-shark-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Rain Shark test");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckRainSharkWater();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckRainSharkWater()
    {
        const int hp=100000;
        bool baseline=OS.GetCmdlineUserArgs().Contains("--rain-old");
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        async Task Frames(int n=2){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Wait(float seconds)=>await ToSignal(GetTree().CreateTimer(seconds),SceneTreeTimer.SignalName.Timeout);

        static void Closed(Vector3[] v)
        {
            (Vector3,Vector3) Edge(Vector3 a,Vector3 b)
            {
                int n=a.X.CompareTo(b.X);if(n!=0)return n<0?(a,b):(b,a);
                n=a.Y.CompareTo(b.Y);if(n!=0)return n<0?(a,b):(b,a);
                return a.Z<=b.Z?(a,b):(b,a);
            }
            var edges=new Dictionary<(Vector3,Vector3),int>();
            for(int i=0;i<v.Length;i+=3)
            {
                var a=v[i];var b=v[i+1];var c=v[i+2];
                Need((b-a).Cross(c-a).LengthSquared()>1e-14f,"Degenerate water shell face");
                foreach(var pair in new[]{Edge(a,b),Edge(b,c),Edge(c,a)})
                    edges[pair]=edges.GetValueOrDefault(pair)+1;
            }
            Need(edges.Values.All(count=>count==2),"Water darts/pressure channels not closed volumes");
        }

        void ReadCue(MeshInstance3D cue,Vector3 origin,Vector3 aim,int id,float range)
        {
            bool finale=id==12;var axis=(aim-origin).Normalized();
            var side=axis.Cross(Vector3.Up).Normalized();var up=side.Cross(axis).Normalized();
            var mat=cue.MaterialOverride as ShaderMaterial;
            Need(cue.Mesh!=null&&cue.Mesh.GetSurfaceCount()==1&&mat!=null&&
                cue.GlobalPosition.DistanceTo(origin+Vector3.Up*1.1f)<.002f&&
                Near(mat.GetShaderParameter("phase").AsSingle(),0),"one real source-aligned water art");
            using var d=cue.Mesh!.SurfaceGetArrays(0);
            var v=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var uv=d[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var ch=d[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            Need(v.All(x=>float.IsFinite(x.X+x.Y+x.Z)), "finite actual source");
            if(baseline)
            {
                if(finale)
                {
                    float max=v.Max(p=>p.Dot(axis)),lateral=v.Max(p=>Mathf.Abs(p.Dot(side)));
                    Need(max<range*.72f,"Old actual dominant drops are not clustered short");
                    GD.Print($"RAIN OLD actual fan={range:F1} m, aim={aim.DistanceTo(origin):F1}, max travel={max:F2}, side={lateral:F2}");
                }
                return;
            }
            Need(v.Length==(finale?2856:564)&&uv.Length==v.Length&&ch.Length==v.Length&&
                Near(mat!.GetShaderParameter("cast_range").AsSingle(),range)&&
                mat.GetShaderParameter("finale").AsBool()==finale,
                "Actual bounded native single mesh / correct game cast range");
            Vector3[] Group(float channel)=>v.Where((_,i)=>Near(ch[i].X,channel)).ToArray();
            var drops=Group(0);var jets=Group(1);var rim=Group(2);var primary=Group(3);
            Need(primary.Length==48&&primary.All(p=>(p-(aim-origin)).Length()<.28f),
                "Only actual primary aim gets immediate local water ripple");
            if(finale)
            {
                Need(drops.Length==7*168&&jets.Length==7*204&&rim.Length==204&&
                    v.All(p=>p.Length()<=range+.025f),"seven complete streams/darts and true fan extent");
                Closed(drops);Closed(jets);
                Need(v.All(p=>{
                    float along=p.Dot(axis);
                    return along>0&&(p-axis*along).Length()<=along*.57735f+.025f;
                }),"Visual water extends outside actual 3D fan");
                Need(rim.Max(p=>p.Length())>range-.002f&&
                    rim.Max(p=>p.Dot(side))>range*.499f&&rim.Min(p=>p.Dot(side))< -range*.499f&&
                    jets.Max(p=>p.Dot(side))>range*.33f&&jets.Min(p=>p.Dot(side))< -range*.33f,
                    "Real broad fan both sides, not a narrow target cluster");
                for(int i=0;i<7;i++)
                {
                    var drop=drops.Skip(i*168).Take(168).ToArray();
                    Need(drop.Max(p=>p.Dot(up))-drop.Min(p=>p.Dot(up))>.19f&&
                        drop.Max(p=>p.Length())>range*.90f,"true substantial closed droplet, not flat triangles");
                }
            }
            else
            {
                Need(drops.Length==504&&jets.Length==12&&rim.Length==0&&
                    v.All(p=>(p-axis*p.Dot(axis)).Length()<.18f&&p.Dot(axis)>=-.002f&&p.Length()<=range+.025f),
                    "One point aim remains narrow; no false radius");
                Closed(drops);
            }
            GD.Print($"RAIN CUE id={id}, raw={v.Length}, drops={drops.Length}, perimeter={rim.Length}");
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string file=ProjectSettings.GlobalizePath("user://rain-shark.json");
            File.WriteAllText(file,"{\"Route\":5,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Realm\":1,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            j=Journey.Load(file);int index=Array.FindIndex(j.Schools,s=>s.Name=="Rain Shark");
            Need(index>=0&&j.Study(index)&&j.ReleaseUnlocked&&j.SegundaEtapa&&j.EquipTalent(Talent.None)&&j.Save(file),
                "actual earned Rain Shark school");
            byte[] saved=File.ReadAllBytes(file);j=Journey.Load(file);j.StartTestRun();
            var school=j.ActiveSchool!;
            Need(school.Name=="Rain Shark"&&school.Starter.Range==16&&school.Starter.Cost==15&&
                school.Finale.Range==19&&school.Finale.Cost==24&&school.Play.AreaFor(11)==Area.Point&&
                school.Play.AreaFor(12)==Area.Fan,"original real catalog footprint/resources");
            wardrobe=Wardrobe.Starter(5);Build();SetupNetwork();await Frames(4);
            int cases=0;
            foreach(bool peak in new[]{false,true})
            foreach(int id in new[]{11,12})
            {
                release=new();EndRegalia();ResetFlow();ResetReiatsu();
                guard=false;ward=dodge=dash=recovery=0;time=20+cases*20;life=MaxLife;energy=100;saveAt=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes)
                {f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;f.Hp=0;f.A.Root.Hide();}
                body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                var origin=body.Position;
                float gap=peak?10f:7.5f;
                Vector3 Inside(Vector3 a)=>origin+a.Rotated(Vector3.Up,Mathf.DegToRad(24f))*8.2f;
                Vector3 Outside(Vector3 a)=>origin+a.Rotated(Vector3.Up,Mathf.DegToRad(-36f))*8f;
                var axis=Enumerable.Range(0,8).Select(i=>Vector3.Forward.Rotated(Vector3.Up,i*Mathf.Tau/8))
                    .FirstOrDefault(a=>ClearTownPath(origin,origin+a*gap)&&ClearTownPath(origin,Inside(a))&&ClearTownPath(origin,Outside(a)));
                Need(axis!=Vector3.Zero,"actual open arena and both angular candidates");
                var main=foes[2];var inner=foes[3];var excluded=foes[4];
                var group=new[]{main,inner,excluded};
                foreach(var f in group)
                {
                    f.Hp=f.Max=hp;f.A.Root.Show();f.CastUntil=0;
                    Need(!f.Heavyweight&&!f.ContractElite&&!f.FieldGuard&&!Friendly(f)&&!Shielded(f),"actual ordinary Rain Shark targets");
                }
                main.A.Pos=origin+axis*gap;inner.A.Pos=Inside(axis);excluded.A.Pos=Outside(axis);
                focus=main;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                release.Land(true,false,false,false);ActivateRelease();if(peak)ActivateRelease();
                Need(Released&&release.Segunda==peak,"actual Resurreccion/Segunda stage");
                player.AdvanceRelease(1f);await Frames();
                ClearSetup();focus=main;recovery=0;energy=70;
                var art=j.TechniqueFor(id);var area=school.Play.AreaFor(id);
                Need(SchoolSplash(area,origin,main,art.Range).SetEquals(id==12?new[]{inner}:Array.Empty<Foe>()),
                    "actual same authoritative Point/Fan accepted target set");
                int raw=j.Stats.Damage(art.Damage(j.Power),j.AttackStat(school.Stat,Released,release.Segunda));
                int expected=j.FactionStrike((int)art.Shape,raw,false);
                int splash=id==12?j.FactionStrike((int)art.Shape,SchoolPlay.Splash(area,art,raw,1),false):0;
                var aim=main.A.Pos;CastTechnique(id);
                Need(hp-main.Hp==expected&&hp-inner.Hp==splash&&excluded.Hp==hp&&
                    Near(energy,70-art.Cost)&&Near(extraCooldowns[id],art.Cooldown)&&Near(recovery,.28f),
                    $"Actual same damage/footprint/SP/CD {id}: {hp-main.Hp}/{expected} {hp-inner.Hp}/{splash}");
                var cues=worldActors.GetChildren().OfType<MeshInstance3D>()
                    .Where(m=>m.Name.ToString().StartsWith("AQSupplemental_RainShark_"+id,StringComparison.Ordinal)).ToArray();
                Need(cues.Length==1,"Exactly one own actual water cast");
                var cue=cues[0];ReadCue(cue,origin,aim,id,art.Range);
                int[] after=group.Select(f=>f.Hp).ToArray();
                await Wait(.20f);
                Need(GodotObject.IsInstanceValid(cue)&&((ShaderMaterial)cue.MaterialOverride!).GetShaderParameter("phase").AsSingle()>.08f,
                    "same real advancing effect clock");
                await Wait(id==12?.75f:.51f);await Frames();
                Need(!GodotObject.IsInstanceValid(cue)&&group.Select(f=>f.Hp).SequenceEqual(after),
                    "Original transient retirement no new late hit");
                GD.Print($"RAIN ACTUAL peak={peak} id={id} damage={hp-main.Hp}/{hp-inner.Hp}, excluded=0");
                cases++;
            }
            Need(cases==4&&File.ReadAllBytes(file).SequenceEqual(saved),"all actual stage cases; original save unchanged");
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            GD.Print($"RAIN SHARK COMPLETE {cases} actual same Point/Fan attacks");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
