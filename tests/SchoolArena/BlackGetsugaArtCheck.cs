using Godot;
using System.IO;
namespace Adventure;

public partial class BlackGetsugaArtCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/black-getsuga-art-test"));
        if(DisplayServer.GetName()!="headless" ||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PushError("Use isolated headless Black Getsuga art profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _ = CheckBlackGetsugaArt(); }).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckBlackGetsugaArt()
    {
        bool prior=ZanInkCinematics.BlackWaveArtEnabled,priorCache=ZanInkCinematics.BlackWaveCacheEnabled;
        void Need(bool good,string label){if(!good)throw new Exception(label);}
        async Task Frames(int n=2){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Wait(float sec)=>await ToSignal(GetTree().CreateTimer(sec),SceneTreeTimer.SignalName.Timeout);
        MeshInstance3D[] Effects(Node3D p)=>p.GetChildren().OfType<MeshInstance3D>().ToArray();
        ShaderMaterial Mat(MeshInstance3D m)=>(ShaderMaterial)m.MaterialOverride;
        float Phase(MeshInstance3D m)=>Mat(m).GetShaderParameter("phase").AsSingle();
        static Vector3 Local(ShaderMaterial mat,Vector3 p)
        {
            if(!mat.GetShaderParameter("canonical_geometry").AsBool())return p;
            var r=mat.GetShaderParameter("wave_right").AsVector3();
            var u=mat.GetShaderParameter("wave_up").AsVector3();
            var f=mat.GetShaderParameter("wave_forward").AsVector3();
            return mat.GetShaderParameter("wave_width").AsSingle()*(r*p.X+u*p.Y-f*p.Z);
        }
        static Vector3 Animate(ShaderMaterial mat,Vector3 p,Vector2 uv,Vector2 tag,float phase)
        {
            // CPU mirror of the exact shader, not a GPU screenshot.
            p=Local(mat,p);
            float kind=tag.X,seed=tag.Y;
            float begin=kind<.5f?.032f:kind<1.5f?.025f:kind<2.5f?.085f+.07f*seed:.13f+.10f*seed;
            float end=kind<.5f?.81f:kind<1.5f?.84f:kind<2.5f?.92f:.94f;
            float age=Mathf.Clamp((phase-begin)/(end-begin),0,1);
            float envelope=Mathf.SmoothStep(0,.055f,age)*(1-Mathf.SmoothStep(.44f,1,age));
            float taper=Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.Pi*uv.X)),.78f);
            float wag=Mathf.Sin(uv.X*14-phase*16+seed*1.8f)+.43f*Mathf.Sin(uv.X*31+phase*27);
            float width=mat.GetShaderParameter("wave_width").AsSingle();
            p+=mat.GetShaderParameter("wave_up").AsVector3()*width*(.022f*wag*taper*envelope);
            p+=mat.GetShaderParameter("wave_forward").AsVector3()*width*(.019f*Mathf.Sin(uv.X*18-phase*20)*taper*envelope);
            if(mat.GetShaderParameter("moving").AsBool())
                p+=mat.GetShaderParameter("flight").AsVector3()*(-Mathf.Pow(1-Mathf.SmoothStep(.025f,.56f,phase),2));
            return p;
        }

        void SameFx(MeshInstance3D old,MeshInstance3D fresh)
        {
            Need(old.GlobalTransform.IsEqualApprox(fresh.GlobalTransform)&&old.ExtraCullMargin==fresh.ExtraCullMargin&&
                Mat(old).Shader.Code==Mat(fresh).Shader.Code,"charge/impact presentation changed");
            using var a=old.Mesh!.SurfaceGetArrays(0);using var b=fresh.Mesh!.SurfaceGetArrays(0);
            Need(a[(int)Mesh.ArrayType.Vertex].AsVector3Array().SequenceEqual(b[(int)Mesh.ArrayType.Vertex].AsVector3Array())&&
                a[(int)Mesh.ArrayType.Color].AsColorArray().SequenceEqual(b[(int)Mesh.ArrayType.Color].AsColorArray())&&
                a[(int)Mesh.ArrayType.TexUV].AsVector2Array().SequenceEqual(b[(int)Mesh.ArrayType.TexUV].AsVector2Array())&&
                a[(int)Mesh.ArrayType.TexUV2].AsVector2Array().SequenceEqual(b[(int)Mesh.ArrayType.TexUV2].AsVector2Array()),
                "unchanged effect CPU geometry differs");
        }

        void Geometry(MeshInstance3D wave,MeshInstance3D old,bool finisher)
        {
            var mat=Mat(wave);var prev=Mat(old);
            var heading=mat.GetShaderParameter("wave_forward").AsVector3();
            var up=mat.GetShaderParameter("wave_up").AsVector3();
            var across=heading.Cross(up).Normalized();
            float w=mat.GetShaderParameter("wave_width").AsSingle();
            Need(wave.Name=="ZanBlackGetsugaWave"&&wave.GlobalTransform.IsEqualApprox(old.GlobalTransform)&&
                wave.ExtraCullMargin==old.ExtraCullMargin&&wave.Mesh!.GetSurfaceCount()==1&&
                mat.GetShaderParameter("flight").AsVector3()==prev.GetShaderParameter("flight").AsVector3()&&
                mat.GetShaderParameter("moving").AsBool()==prev.GetShaderParameter("moving").AsBool()&&
                mat.Shader.Code.Contains("ink_noise")&&mat.Shader.Code.Contains("distance_progress")&&
                !mat.Shader.Code.Contains("sampler")&&wave.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off&&
                wave.GetChildCount()==0,"actual black wave origin/travel/one shader/culling parity");
            using var data=wave.Mesh.SurfaceGetArrays(0);
            var v=data[(int)Mesh.ArrayType.Vertex].AsVector3Array().Select(p=>Local(mat,p)).ToArray();
            var uv=data[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var tags=data[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            var ix=data[(int)Mesh.ArrayType.Index].AsInt32Array();
            using var oldData=old.Mesh!.SurfaceGetArrays(0);
            int oldVerts=oldData[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length;
            Need(v.Length==(finisher?1491:1387)&&ix.Length==(finisher?5928:5640)&&v.Length<oldVerts*.57f&&
                uv.Length==v.Length&&tags.Length==v.Length&&ix.All(i=>i>=0&&i<v.Length)&&
                v.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&uv.All(q=>q.X>=0&&q.X<=1&&q.Y>=0&&q.Y<=1),
                $"actual indexed wave budget {v.Length}/{ix.Length}, old {oldVerts}");
            int segments=ZanInkCinematics.BlackWaveSegments,sides=ZanInkCinematics.BlackWaveSides;
            float Span(int row,Vector3 axis)
            {
                var p=v.Skip(row*(sides+1)).Take(sides+1).Select(x=>axis.Dot(x)).ToArray();
                return p.Max()-p.Min();
            }
            for(int row=0;row<=segments;row++)
            {
                int i=row*(sides+1);
                Need(v[i].DistanceTo(v[i+sides])<.00001f&&
                    Mathf.Abs(uv[i].X-row/(float)segments)<.00001f&&uv[i].Y==0&&uv[i+sides].Y==1&&
                    tags.Skip(i).Take(sides+1).All(q=>q.X==0),
                    "actual continuous longitudinal shell and closed circumferential seam");
            }
            Need(Span(segments/2,up)>w*.58f&&Span(segments/2,heading)>w*.20f&&
                Span(0,up)<w*.012f&&Span(segments,up)<w*.012f,
                "black crescent is flat or no real tapered ends");
            float[] center=Enumerable.Range(0,segments+1)
                .Select(row=>(v[row*(sides+1)]+v[row*(sides+1)+sides/2]).Dot(up)*.5f).ToArray();
            for(int i=8;i<segments-8;i++)Need(Mathf.Abs(center[i-1]-2*center[i]+center[i+1])<w*.005f,
                "paper sawtooth still present in central geometry");
            var tips=v.Where((p,i)=>tags[i].X==2).ToArray();
            Need(tags.Count(q=>q.X==1)==324&&tags.Count(q=>q.X==2)==(finisher?364:260)&&
                tags.Count(q=>q.X==3)==72&&tips.Min(p=>p.Dot(heading))<-.55f*w&&
                Mathf.Abs(v[0].Dot(across)+w)<.0001f&&Mathf.Abs(v[segments*(sides+1)].Dot(across)-w)<.0001f,
                "distinct feather rails/rear wakes/old width missing");
            // No transparent layer may make a whole second full-width
            // solid sheet. Feather vertices hug opposite outside edges.
            GD.Print($"GETSUGA native wave packed {oldVerts}->{v.Length}, tris {old.Mesh.GetFaces().Length/3}->{ix.Length/3}, lens thickness {Span(segments/2,heading):F3}, proper taper.");
        }

        // Actual school dispatcher, not manual shader/node creation.
        async Task Dispatcher(Vector3 from,Vector3 to,Vector3 dir,float radius,bool awakening,bool finisher,bool bankai)
        {
            var old=new Node3D();var fresh=new Node3D();AddChild(old);AddChild(fresh);
            ZanInkCinematics.BlackWaveArtEnabled=false;
            SchoolSignatures.Draw(old,"Night Arc",from,to,dir,Vector3.Back,radius,awakening,bankai,finisher);
            ZanInkCinematics.BlackWaveArtEnabled=true;
            ZanInkCinematics.BlackWaveCacheEnabled=true;
            SchoolSignatures.Draw(fresh,"Night Arc",from,to,dir,Vector3.Back,radius,awakening,bankai,finisher);
            var a=Effects(old);var b=Effects(fresh);
            Need(a.Length==b.Length&&a.Length==(awakening?2:3),"draw count increased");
            SameFx(a[0],b[0]);if(!awakening)SameFx(a[2],b[2]);
            if(bankai)Geometry(b[1],a[1],finisher);else SameFx(a[1],b[1]);
            var original=b[1].Mesh;
            await Wait(.14f);await Frames();
            Need(Phase(a[1])>0&&Mathf.Abs(Phase(a[1])-Phase(b[1]))<.025f&&b[1].Mesh==original,
                "real phase envelope or geometry ownership changed");
            await Wait(1.08f);await Frames();
            Need(Effects(old).Length==0&&Effects(fresh).Length==0,"old/new wave did not expire naturally");
            old.QueueFree();fresh.QueueFree();await Frames();
        }

        MeshInstance3D[] DrawRoom(Node3D room,bool cached,Vector3 from,Vector3 to,Vector3 dir,
            float radius,bool awakening,bool finisher)
        {
            ZanInkCinematics.BlackWaveArtEnabled=true;
            ZanInkCinematics.BlackWaveCacheEnabled=cached;
            int start=room.GetChildCount();
            SchoolSignatures.Draw(room,"Night Arc",from,to,dir,Vector3.Back,radius,awakening,true,finisher);
            return room.GetChildren().Skip(start).OfType<MeshInstance3D>().ToArray();
        }
        void WorldParity(MeshInstance3D a,MeshInstance3D b)
        {
            var am=Mat(a);var bm=Mat(b);
            Need(!am.GetShaderParameter("canonical_geometry").AsBool()&&bm.GetShaderParameter("canonical_geometry").AsBool()&&
                am!=bm&&a.Mesh!=b.Mesh&&a.GlobalTransform.IsEqualApprox(b.GlobalTransform)&&a.ExtraCullMargin==b.ExtraCullMargin&&
                am.Shader.Code==bm.Shader.Code&&a.CastShadow==b.CastShadow&&a.GetChildCount()==b.GetChildCount(),
                "actual cached flowing transform/material/mesh ownership drift");
            foreach(string name in new[]{"flight","moving","wave_width","wave_up","wave_forward","wave_right"})
                Need(am.GetShaderParameter(name).Equals(bm.GetShaderParameter(name)),"cached uniform drift "+name);
            using var aa=a.Mesh!.SurfaceGetArrays(0);using var ba=b.Mesh!.SurfaceGetArrays(0);
            var av=aa[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var bv=ba[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var uv=aa[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var tags=aa[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            var ix=aa[(int)Mesh.ArrayType.Index].AsInt32Array();
            Need(av.Length==bv.Length&&uv.SequenceEqual(ba[(int)Mesh.ArrayType.TexUV].AsVector2Array())&&
                tags.SequenceEqual(ba[(int)Mesh.ArrayType.TexUV2].AsVector2Array())&&
                ix.SequenceEqual(ba[(int)Mesh.ArrayType.Index].AsInt32Array())&&
                aa[(int)Mesh.ArrayType.Color].AsColorArray().SequenceEqual(ba[(int)Mesh.ArrayType.Color].AsColorArray()),
                "canonical indexed mesh attributes changed");
            float width=am.GetShaderParameter("wave_width").AsSingle();
            float epsilon=.00006f*Mathf.Max(1,width)*Mathf.Max(1,a.GlobalBasis.Scale.Length());
            // Uniform values are read once per phase/vertex for a rigorous
            // diagnostic only; not included in construction timings.
            for(int i=0;i<av.Length;i++)
                Need((a.GlobalTransform*av[i]).DistanceTo(b.GlobalTransform*Local(bm,bv[i]))<epsilon,
                    "canonical static world geometry mismatch vertex "+i);
            for(int i=0;i<av.Length;i+=7)
            foreach(float phase in new[]{0f,.08f,.20f,.45f,.75f,1f})
                Need((a.GlobalTransform*Animate(am,av[i],uv[i],tags[i],phase)).
                    DistanceTo(b.GlobalTransform*Animate(bm,bv[i],uv[i],tags[i],phase))<epsilon,
                    "canonical animated world geometry mismatch "+i+" phase "+phase);
            // Renderer grows local AABB BEFORE world transform (Godot 4.8
            // renderer_scene_cull.cpp), not after. Keep identical envelope.
            var oldBounds=a.GlobalTransform*a.Mesh.GetAabb().Grow(a.ExtraCullMargin);
            var newBounds=b.GlobalTransform*b.CustomAabb.Grow(b.ExtraCullMargin);
            Need(newBounds.Position.DistanceTo(oldBounds.Position)<epsilon*4&&
                newBounds.End.DistanceTo(oldBounds.End)<epsilon*4&&
                newBounds.Grow(epsilon).Encloses(oldBounds),"canonical render cull envelope drift");
        }
        async Task CacheParity()
        {
            var room=new Node3D{Position=new(7,1,-2),Rotation=new(.11f,.42f,-.07f),Scale=new(1.2f,.85f,1.1f)};
            AddChild(room);
            var from=new Vector3(1,0,2);
            var cases=new (Vector3 To,Vector3 Dir,float Radius,bool Release,bool Finish)[]{
                (from+new Vector3(.8f,1.3f,-8),Vector3.Forward,0,false,false),
                (from+new Vector3(.8f,1.3f,-8),Vector3.Forward,0,false,true),
                (from+new Vector3(7,-1,3),Vector3.Right,.75f,false,false),
                (from+new Vector3(2,3,4),Vector3.Back,4,false,true),
                (from+new Vector3(-7,4,3),Vector3.Left,9,false,true),
                (from,Vector3.Right,0,true,false),
                (from,Vector3.Zero,0,false,true),
                (from+Vector3.Up*8,Vector3.Forward,0,false,false)};
            Mesh? normal=null,finish=null;
            foreach(var c in cases)
            {
                var a=DrawRoom(room,false,from,c.To,c.Dir,c.Radius,c.Release,c.Finish);
                var b=DrawRoom(room,true,from,c.To,c.Dir,c.Radius,c.Release,c.Finish);
                Need(a.Length==b.Length&&a.Length==(c.Release?2:3),"cached draw count");
                SameFx(a[0],b[0]);if(!c.Release)SameFx(a[2],b[2]);
                WorldParity(a[1],b[1]);
                if(c.Finish){finish??=b[1].Mesh;Need(finish==b[1].Mesh,"finish cache identity");}
                else{normal??=b[1].Mesh;Need(normal==b[1].Mesh,"normal cache identity");}
                foreach(var m in a.Concat(b))m.QueueFree();
                await Frames();
            }
            Need(normal!=null&&finish!=null&&normal!=finish,"two immutable meshes not distinct");
            var first=DrawRoom(room,true,from,from+Vector3.Forward*7,Vector3.Forward,0,false,false);
            var second=DrawRoom(room,true,from,from+new Vector3(2,3,4),Vector3.Right,4,false,false);
            Need(first[1].Mesh==second[1].Mesh&&first[1].Mesh==normal&&Mat(first[1])!=Mat(second[1]),
                "overlapping cache material/mesh ownership");
            Mat(first[1]).SetShaderParameter("phase",.27f);
            Need(Mathf.Abs(Phase(first[1])-.27f)<.0001f&&Phase(second[1])==0,"shared phase state");
            foreach(var m in first)m.QueueFree();
            await Frames();
            Need(first.All(m=>!GodotObject.IsInstanceValid(m))&&second.All(m=>GodotObject.IsInstanceValid(m))&&
                second[1].Mesh==normal&&Phase(second[1])>=0,"retiring cast affected simultaneous owner");
            await Wait(1.1f);await Frames();
            Need(Effects(room).Length==0,"cached real tweens did not retire");
            // A separate room must use its own two bounded resources.
            var separate=new Node3D();AddChild(separate);
            var other=DrawRoom(separate,true,from,from+Vector3.Forward*7,Vector3.Forward,0,false,false);
            Need(other[1].Mesh!=normal,"cache crossed room lifetime");
            room.QueueFree();await Frames();
            Need(other.All(m=>GodotObject.IsInstanceValid(m))&&other[1].Mesh!=null,"retiring room affected separate room");
            separate.QueueFree();await Frames();
            Need(!GodotObject.IsInstanceValid(room)&&!GodotObject.IsInstanceValid(separate),"room cache owner did not retire");
            GD.Print("PERF05 PARITY 8 flowing world/UV/index/color/cull routes; overlapping phase/mesh and room owner retirement PASS");
        }
        async Task CachePerformance()
        {
            var room=new Node3D();AddChild(room);
            var oldMs=new List<double>();var newMs=new List<double>();
            var oldBytes=new List<long>();var newBytes=new List<long>();
            var random=new System.Random(505);
            async Task<(double ms,long bytes)> Run(bool cached,int n)
            {
                var from=new Vector3(1,.2f,-3);
                var to=from+new Vector3(Mathf.Sin(n*.73f)*7,Mathf.Cos(n*.51f)*2,-6);
                long bytes=GC.GetAllocatedBytesForCurrentThread(),start=System.Diagnostics.Stopwatch.GetTimestamp();
                // Do not include diagnostic GetChildren/array copies in span.
                ZanInkCinematics.BlackWaveArtEnabled=true;
                ZanInkCinematics.BlackWaveCacheEnabled=cached;
                SchoolSignatures.Draw(room,"Night Arc",from,to,Vector3.Forward,Vector3.Back,n%3==0?4:0,
                    n%5==0,true,(n%2)==0);
                double ms=System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                long allocated=GC.GetAllocatedBytesForCurrentThread()-bytes;
                var fx=Effects(room);
                Need(fx.Length==(n%5==0?2:3),"benchmark actual draw count");
                foreach(var m in fx)m.QueueFree();
                await Frames();
                Need(Effects(room).Length==0,"benchmark effect cleanup");
                return(ms,allocated);
            }
            try
            {
                var startA=await Run(true,0);var startB=await Run(true,1);
                GD.Print($"PERF05 initial two cache builds incl common draw {startA.ms:F3}/{startB.ms:F3}ms {startA.bytes}/{startB.bytes}B");
                for(int i=0;i<8;i++){await Run(false,i+2);await Run(true,i+2);}
                // Pair identical actual inputs; randomized order prevents a
                // fixed cache/GC/order advantage. No forced GC during sample.
                for(int i=0;i<48;i++)
                {
                    int n=i+10;
                    bool cachedFirst=random.Next(2)==0;
                    var x=await Run(cachedFirst,n);var y=await Run(!cachedFirst,n);
                    var old=cachedFirst?y:x;var fresh=cachedFirst?x:y;
                    oldMs.Add(old.ms);newMs.Add(fresh.ms);oldBytes.Add(old.bytes);newBytes.Add(fresh.bytes);
                }
                static double P(IEnumerable<double> data,double p)
                {var a=data.Order().ToArray();return a[Math.Clamp((int)Math.Ceiling(p*a.Length)-1,0,a.Length-1)];}
                double om=P(oldMs,.50),nm=P(newMs,.50),op=P(oldMs,.95),np=P(newMs,.95);
                double ob=P(oldBytes.Select(x=>(double)x),.95),nb=P(newBytes.Select(x=>(double)x),.95);
                GD.Print($"PERF05 paired48 old/new median {om:F4}/{nm:F4}ms p95 {op:F4}/{np:F4}ms allocation p95 {ob:F0}/{nb:F0}B max {oldBytes.Max()}/{newBytes.Max()}B");
                bool cpu=nm<=om*.80&&np<=op*.80;
                bool alloc=nb<=ob*.60&&np<=op;
                Need(cpu||alloc,"PERF05 gate: 20% both timing or 40% alloc without p95 regression");
            }
            finally{room.QueueFree();await Frames();}
        }
        try{
            // Actual aimed, area, activation and coincidence dispatch plus
            // existing blue Shikai control.
            var from=new Vector3(1,0,2);var to=from+new Vector3(.8f,1.3f,-8);
            await Dispatcher(from,to,Vector3.Forward,0,false,true,true);
            await Dispatcher(from,to,Vector3.Forward,0,false,false,true);
            await Dispatcher(from,to,Vector3.Forward,4,false,true,true);
            await Dispatcher(from,from,Vector3.Right,0,true,false,true);
            await Dispatcher(from,from,Vector3.Zero,0,false,true,true);
            await Dispatcher(from,to,Vector3.Forward,0,false,true,false);
            await CacheParity();
            await CachePerformance();

            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://getsuga-synthetic.json");
            File.WriteAllText(file,"""
                {"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,
                "SurveyRank":2,"Remembered":7,"BellflowerRank":3,
                "BladeQuestStarted":true,"BladeProofs":7,"BladePact":true}
                """);
            void Study(){
                j=Journey.Load(file);j.StartTestRun();
                Need(j.BankaiUnlocked&&j.ReleaseUnlocked,"actual synthetic release access");
                int index=Array.FindIndex(j.Schools,s=>s.Name=="Night Arc");
                Need(index>=0&&j.Study(index)&&j.ActiveSchool?.Name=="Night Arc"&&j.LearnedSkill(12),"real Night Arc school");
            }
            Study();wardrobe=Wardrobe.Starter(1);Build();await Frames(4);
            const int targetHp=100000;
            (int Damage,float Energy,float Cooldown,float Recovery,float Remaining)? baseline=null;
            for(int pass=0;pass<3;pass++)
            {
                Study();RefreshSkills();
                bool enabled=pass>0;ZanInkCinematics.BlackWaveArtEnabled=enabled;
                ZanInkCinematics.BlackWaveCacheEnabled=pass==2;
                release=new();EndRegalia();ResetFlow();ResetReiatsu();
                guard=false;ward=dodge=dash=recovery=0;time=10;life=MaxLife;energy=100;saveAt=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var foe in foes)
                {foe.Recover();ClearWarning(foe);foe.ClearArt();foe.Delay=40;foe.Respawn=0;foe.Hp=0;foe.A.Root.Hide();}
                body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                var origin=body.Position;
                Vector3 axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}
                    .FirstOrDefault(a=>ClearTownPath(origin,origin+a*6.5f));
                Need(axis!=Vector3.Zero,"actual clear lane");
                var target=foes[2];target.Hp=target.Max=targetHp;target.A.Pos=origin+axis*6.5f;target.A.Root.Show();
                Need(!target.Heavyweight&&!Friendly(target)&&!Shielded(target),"ordinary actual target");
                focus=target;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                release.Land(true,false,false,false);ActivateRelease();ActivateRelease();
                Need(Released&&release.Bankai,"actual V Bankai");
                await Wait(1.1f);await Frames();
                energy=60;recovery=0;
                var before=Effects(worldActors).Select(m=>m.GetInstanceId()).ToHashSet();
                CastTechnique(12);
                var sample=(targetHp-target.Hp,energy,extraCooldowns[12],recovery,release.Remaining);
                Need(sample.Item1>0,"actual Black Getsuga hit not accepted");
                var waves=Effects(worldActors).Where(m=>!before.Contains(m.GetInstanceId())&&
                    m.Name.ToString().StartsWith("ZanBlackGetsugaWave",StringComparison.Ordinal)).ToArray();
                Need(waves.Length==(enabled?1:0),"actual Bankai action dispatched wrong visual count");
                if(enabled)Need(baseline.HasValue&&baseline.Value==sample,"old/new actual contact, SP, cooldown or release clock differ");
                else baseline=sample;
                GD.Print($"GETSUGA actual finale {(pass==0?"classic":pass==1?"flow-uncached":"flow-cached")} damage/SP/cooldown/recovery/remaining {sample}");
                await Wait(1.05f);await Frames();
                Need(waves.All(m=>!GodotObject.IsInstanceValid(m)),"actual finale leaked wave");
            }
            GD.Print("PASS six actual signature dispatcher paths, eight cached world-space parity routes, paired48 construction and three actual Black Getsuga V/finale modes; same contact, resources, cull/travel and expiration.");
            GetTree().Quit();
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{ZanInkCinematics.BlackWaveArtEnabled=prior;ZanInkCinematics.BlackWaveCacheEnabled=priorCache;}
    }
}
