using Godot;
using System.IO;

namespace Adventure;

// Actual live Flood Shark Line + qualified target Burst. The water art
// is checked after existing real cast damage/footprint, not synthetic hits.
public partial class TiburonCascadeCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/tiburon-cascade-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Tiburon water test");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckTiburonCascade();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckTiburonCascade()
    {
        const int hp=100000;const float dt=1f/60;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        Journey Profile()
        {
            string file=ProjectSettings.GlobalizePath("user://water.json");
            File.WriteAllText(file,"{\"Route\":5,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Realm\":1,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            var s=Journey.Load(file);s.StartTestRun();
            int index=Array.FindIndex(s.Schools,x=>x.Name=="Flood Shark");
            Need(index>=0&&s.Study(index)&&s.ReleaseUnlocked&&s.SegundaEtapa&&s.EquipTalent(Talent.None)&&
                s.PatrolIdentity.Side==Banner.None,"Actual earned Flood Shark profile");
            return s;
        }

        void CueCheck(MeshInstance3D cue,Vector3 origin,Vector3 target,bool finale,bool peak,float range)
        {
            Need(cue.Mesh!=null&&cue.Mesh.GetSurfaceCount()==1&&cue.MaterialOverride is ShaderMaterial,
                "One native water mesh");
            var mat=(ShaderMaterial)cue.MaterialOverride!;
            var hit=target-origin;var dir=hit.Normalized();
            var right=dir.Cross(Vector3.Up).Normalized();var up=right.Cross(dir).Normalized();
            Need(cue.GlobalPosition.DistanceTo(origin+Vector3.Up*1.1f)<.002f&&
                mat.GetShaderParameter("impact_position").AsVector3().DistanceTo(hit)<.002f&&
                Mathf.Abs(mat.GetShaderParameter("phase").AsSingle())<.001f,"Exact confirmed primary cast locus");
            using var data=cue.Mesh!.SurfaceGetArrays(0);
            var v=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var channel=data[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            var uv=data[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            Need(v.Length==channel.Length&&v.Length==uv.Length&&v.All(p=>float.IsFinite(p.X+p.Y+p.Z)),
                "Finite real native water geometry");
            if(baseline)
            {
                var sheet=v.Where((_,i)=>Mathf.Abs(channel[i].X-2)<.01f).ToArray();
                Need(sheet.Length>400,"Actual old dominant traveling sheet");
                float limit=sheet.Max(p=>p.Dot(dir));
                float half=sheet.Max(p=>Mathf.Abs(p.Dot(right)));
                if(finale)Need(limit<hit.Length()*.90f,"Baseline main sheet lands before target");
                GD.Print($"TIBURON OLD finale={finale} target={hit.Length():F2} sheet-end={limit:F2} half-width={half:F2}");
                return;
            }
            Need(v.Length==(finale?2304:1632)&&Mathf.IsEqualApprox(mat.GetShaderParameter("cast_range").AsSingle(),range)&&
                mat.GetShaderParameter("finale").AsBool()==finale&&v.All(p=>p.Length()<=range+.025f),
                "Bounded actual water geometry and existing reach: "+v.Length);
            var main=v.Where((_,i)=>channel[i].X<.5f).ToArray();
            Need(main.Length==(finale?1416:1368),"Actual closed water mass mesh");
            Need(main.All(p=>finale?(p-hit).Length()<2.6f:
                (p-dir*p.Dot(dir)).Length()<=.975f),"Water volume stays within exact Burst/Line");
            // The entire shell is real closed geometry: every raw edge is
            // shared twice, not several unrelated screen-facing ribbons.
            (Vector3,Vector3) Edge(Vector3 a,Vector3 b)
            {
                int n=a.X.CompareTo(b.X);if(n!=0)return n<0?(a,b):(b,a);
                n=a.Y.CompareTo(b.Y);if(n!=0)return n<0?(a,b):(b,a);
                return a.Z<=b.Z?(a,b):(b,a);
            }
            var edges=new Dictionary<(Vector3,Vector3),int>();
            for(int i=0;i<main.Length;i+=3)
                foreach(var e in new[]{Edge(main[i],main[i+1]),Edge(main[i+1],main[i+2]),Edge(main[i+2],main[i])})
                    edges[e]=edges.GetValueOrDefault(e)+1;
            Need(edges.Values.All(n=>n==2),"Closed water crest / longitudinal tube");
            float width=main.Max(p=>p.Dot(right))-main.Min(p=>p.Dot(right));
            float height=main.Max(p=>p.Dot(up))-main.Min(p=>p.Dot(up));
            float depth=main.Max(p=>p.Dot(dir))-main.Min(p=>p.Dot(dir));
            if(finale)
                Need(width>(peak?4.45f:4.08f)&&height>2.2f&&depth>1.10f&&
                    main.Min(p=>(p-hit).Dot(dir))<-.75f&&main.Max(p=>(p-hit).Dot(dir))>-.20f&&
                    v.Where((_,i)=>channel[i].X>1.5f).All(p=>(p-hit).Length()<2.6f),
                    "Actual thick curled crest reaches target (not .63x target distance)");
            else
                Need(width>1.2f&&height>.8f&&depth>range-.35f&&main.Max(p=>p.Dot(dir))<range,
                    "Actual full-reach narrow 3D water line");
            var instant=Enumerable.Range(0,v.Length).Where(i=>channel[i].X>2.5f).ToArray();
            Need(instant.Length==168&&instant.All(i=>uv[i].X<0)&&
                instant.Select(i=>v[i]).Any(p=>p.DistanceTo(hit)<.002f),"Immediate real contact cue");
            GD.Print($"TIBURON NEW peak={peak} finale={finale} target={hit.Length():F2} xyz={width:F2}/{height:F2}/{depth:F2} vertices={v.Length}");
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;j=Profile();wardrobe=Wardrobe.Starter(5);Build();SetupNetwork();await Frames(4);
            int checks=0;
            foreach(bool peak in new[]{false,true})
            foreach(float distance in new[]{3.0f,5.50f})
            {
                j=Profile();Close();ResetFlow();ResetReiatsu();release=new();EndRegalia();Refit();
                time=20+checks*20;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes){f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Hp=0;f.A.Root.Hide();}
                var primary=foes[2];var inner=foes[3];var excluded=foes[4];Foe[] group=[primary,inner,excluded];
                var origin=new Vector3(0,0,-10);
                Vector3[] Spots(Vector3 a,bool burst)
                {
                    var s=a.Cross(Vector3.Up);var p=origin+a*distance;
                    return !burst?[p,p+a*1.60f+s*.55f,p+s*1.65f]:
                        [p,p-a*.45f+s*1.55f,p-a*2.80f+s*1.10f];
                }
                Vector3 axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    Spots(a,false).Concat(Spots(a,true)).All(p=>ClearTownPath(origin,p))&&
                    Spots(a,true).Skip(1).All(p=>ClearTownPath(Spots(a,true)[0],p)));
                Need(axis!=Vector3.Zero,"Real open water lane");
                void Place(bool burst)
                {
                    var spots=Spots(axis,burst);
                    for(int n=0;n<group.Length;n++){group[n].A.Pos=spots[n];group[n].A.Root.Show();group[n].Shove=Vector3.Zero;}
                }
                Place(false);
                foreach(var f in group){f.Hp=f.Max=hp;Need(!f.Heavyweight&&!Friendly(f)&&!Shielded(f),"Eligible actual foe");}
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;focus=primary;await Frames(2);
                for(int n=0;n<3;n++){await Frames(1);body.Velocity=Vector3.Down*2;body.MoveAndSlide();}
                Need(body.IsOnFloor()&&!InFlight,"Real grounded cast");
                release.Land(true,false,false,false);ActivateRelease();if(peak)ActivateRelease();
                Need(Released&&release.Segunda==peak,"Actual existing release stage");
                energy=90;var school=j.ActiveSchool!;
                int Raw(int damage)=>j.Stats.Damage(damage,j.AttackStat(school.Stat,Released,release.Segunda));
                MeshInstance3D Cue()
                {
                    var active=worldActors.GetChildren().OfType<MeshInstance3D>()
                        .Where(m=>m.Name.ToString().StartsWith("ArrancarSignature_FloodShark")&&!m.IsQueuedForDeletion()).ToArray();
                    Need(active.Length==1,"No missing or doubled named cue");return active.Single();
                }
                async Task Settle(MeshInstance3D? cue,int n)
                {
                    var mat=cue?.MaterialOverride as ShaderMaterial;
                    var saved=group.Select(f=>f.Hp).ToArray();
                    for(int k=0;k<n;k++)
                    {
                        await Frames(1);time+=dt;recovery=Mathf.Max(0,recovery-dt);
                        for(int id=0;id<cooldown.Length;id++)cooldown[id]=Mathf.Max(0,cooldown[id]-dt);
                        for(int id=5;id<extraCooldowns.Length;id++)extraCooldowns[id]=Mathf.Max(0,extraCooldowns[id]-dt);
                        body.Velocity=Vector3.Down*2;body.MoveAndSlide();
                        if(cue!=null&&(k==7||k==20))Need(GodotObject.IsInstanceValid(cue)&&
                            mat!.GetShaderParameter("phase").AsSingle()>(k==7?.02f:.25f),"Actual native water phase");
                    }
                    Need((cue==null||!GodotObject.IsInstanceValid(cue))&&group.Select(f=>f.Hp).SequenceEqual(saved),
                        "Native cleanup and zero delayed/double damage");
                }
                var open=j.TechniqueFor(11);
                Need(open.Range==13&&open.Cost==15&&school.Play.AreaFor(11)==Area.Line&&
                    SchoolSplash(Area.Line,body.Position,primary,open.Range).SetEquals(new[]{inner}),
                    "Exact accepted one-metre Line includes only actual inside foe");
                int raw=Raw(open.Damage(j.Power));
                int main=j.FactionStrike((int)open.Shape,raw,false);
                int splash=j.FactionStrike((int)open.Shape,SchoolPlay.Splash(Area.Line,open,raw,1),false);
                var before=body.Position;var aim=primary.A.Pos;CastTechnique(11);
                Need(hp-primary.Hp==main&&hp-inner.Hp==splash&&excluded.Hp==hp&&
                    Mathf.Abs(energy-(90-open.Cost))<.002f&&extraCooldowns[11]==open.Cooldown&&Mathf.Abs(recovery-.28f)<.002f,
                    "Actual open line damage/energy/cooldown unchanged");
                var cue=Cue();CueCheck(cue,before,aim,false,peak,open.Range);await Settle(cue,48);
                // Qualify Weave through an actual damaging core art, not
                // setting the sequence flag directly. Keep other two foes
                // outside the unrelated core hit for exact finale accounting.
                int savedInner=inner.Hp,savedExcluded=excluded.Hp;
                inner.Hp=excluded.Hp=0;int beforeCore=primary.Hp;
                focus=primary;Attack(1);
                Need(primary.Hp<beforeCore&&sequence.Marked(primary,time),"Actual core art landed between pair");
                await Settle(null,25);
                inner.Hp=savedInner;excluded.Hp=savedExcluded;Place(true);focus=primary;
                var ending=j.TechniqueFor(12);
                Need(ending.Range==6&&ending.Cost==24&&school.Play.AreaFor(12)==Area.Burst&&
                    SchoolSplash(Area.Burst,body.Position,primary,ending.Range).SetEquals(new[]{inner}),
                    "Exact accepted 2.6m target Burst excludes other actual foe");
                float sp=energy;
                var cast=new SchoolCast(time,body.Position.DistanceTo(primary.A.Pos),InFlight,ward>0,
                    life/MaxLife,(float)primary.Hp/primary.Max,sp-ending.Cost,j.Stats);
                Need(sequence.Qualifies(school,primary,cast),"Actual Weave qualifying core art");
                raw=Raw(SchoolSequence.Damage(school,12,j.Power,cast,school.Bonus));
                main=j.FactionStrike((int)ending.Shape,raw,false);
                splash=j.FactionStrike((int)ending.Shape,SchoolPlay.Splash(Area.Burst,ending,raw,1),false);
                int[] saved=group.Select(f=>f.Hp).ToArray();float coreBefore=cooldown[0];
                before=body.Position;aim=primary.A.Pos;CastTechnique(12);
                Need(saved[0]-primary.Hp==main&&saved[1]-inner.Hp==splash&&excluded.Hp==saved[2]&&
                    Mathf.Abs(energy-(sp-ending.Cost))<.002f&&extraCooldowns[12]==ending.Cooldown&&
                    Mathf.Abs(recovery-.28f)<.002f&&Mathf.Abs(cooldown[0]-Mathf.Max(0,coreBefore-1))<.002f,
                    "Actual qualified Burst damage, SP and original Weave cooldown perk unchanged");
                cue=Cue();CueCheck(cue,before,aim,true,peak,ending.Range);await Settle(cue,62);
                GD.Print($"TIBURON ACTUAL peak={peak} distance={distance:F2} line/burst exact, outside=0, SP={energy:F1}");
                checks++;
            }
            // Dummy audio can still own native playback references after the final simulated contact.
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"Actual isolated sound owner retired");
            GD.Print($"TIBURON CASCADE COMPLETE {checks*2} actual casts");
            GetTree().Quit(checks==4?0:1);
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
