using Godot;
using System.IO;
namespace Adventure;

public partial class HollowHymnNaveCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/hollow-hymn-nave-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Hollow Hymn nave test.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckHollowHymnNave();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckHollowHymnNave()
    {
        const float dt=1f/60;
        static void Need(bool ok,string why){if(!ok)throw new Exception("Hymn nave: "+why);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task SilenceWorld()
        {
            if(world==null)return;
            foreach(var p in world.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>())
            {p.Stop();p.Stream=null;}
            foreach(var p in world.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>())
            {p.Stop();p.Stream=null;}
            ulong began=Time.GetTicksMsec();int n=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
            while(n<4||Time.GetTicksMsec()-began<250);
        }
        bool Contains2(Vector2 p,Vector2 a,Vector2 b,Vector2 c)
        {
            static float Cross(Vector2 u,Vector2 v)=>u.X*v.Y-u.Y*v.X;
            float orient=Cross(b-a,c-a);
            if(Mathf.Abs(orient)<.00001f)return false;
            float x=Cross(b-a,p-a),y=Cross(c-b,p-b),z=Cross(a-c,p-c);
            return orient>0?x>=0&&y>=0&&z>=0:x<=0&&y<=0&&z<=0;
        }
        MeshInstance3D CheckArt()
        {
            var node=raidArena.GetNode<MeshInstance3D>("HollowHymnNave");
            Need(node.Position==RaidSite&&node.GetParent()==raidArena&&node.Mesh is ArrayMesh meshArt&&meshArt.GetSurfaceCount()==1&&
                node.MaterialOverride is StandardMaterial3D m&&m.VertexColorUseAsAlbedo&&!m.EmissionEnabled&&
                node.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off&&node.VisibilityRangeEnd==120&&
                node.FindChildren("*","",true,false).OfType<CollisionObject3D>().Count()==0&&
                node.FindChildren("*","",true,false).OfType<Light3D>().Count()==0,
                "actual one suspended non-solid structure owned by existing raid lifetime, no cue colors/light or shadow");
            using var ar=node.Mesh.SurfaceGetArrays(0);
            var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();var t=ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            var norm=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();var color=ar[(int)Mesh.ArrayType.Color].AsColorArray();
            Need(v.Length==1632*3&&v.Length==t.Length&&v.Length==norm.Length&&v.Length==color.Length&&color.Distinct().Count()>4,
                $"actual original mesh budget {v.Length/3}");
            float Radius(Vector3 p)=>new Vector2(p.X,p.Z).Length();
            Need(v.All(p=>Radius(p)>11.8f&&Radius(p)<13.7f&&Mathf.Abs(p.X)>6.3f&&Mathf.Abs(p.Z)>6.3f)&&
                v.Min(p=>p.Y)>2.6f&&v.Max(p=>p.Y)>10.3f,
                "actual four suspended diagonals entirely clear of radius11 floor/sky threats and cardinal physical approaches");
            for(int i=0;i<v.Length;i+=3)Need((v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(norm[i])<-.98f,
                "actual outward dimensional geometry winding");
            for(int id=0;id<8;id++)
            {
                Need(t.Count(q=>q==new Vector2(0,id))==120*3&&t.Count(q=>q==new Vector2(1,id))==20*3&&
                    Enumerable.Range(2,4).All(g=>t.Count(q=>q==new Vector2(g,id))==16*3),
                    "actual eight unique ribs and eight attached sculpted crest shards");
                float a=(id/2+.5f)*Mathf.Pi*.5f;
                var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var across=new Vector3(-radial.Z,0,radial.X);
                Vector2 Project(Vector3 p)=>new(p.Dot(across),p.Y);
                var hole=new Vector2(id%2==0?-.50f:.50f,7.45f);
                for(int k=0;k<v.Length;k+=3)if(t[k]==new Vector2(2,id))
                    Need(!Contains2(hole,Project(v[k]),Project(v[k+1]),Project(v[k+2])),
                        "actual open crest aperture, not black texture on solid face");
            }
            GD.Print($"HOLLOW NAVE actual triangles={v.Length/3} radial={v.Min(Radius):F3}..{v.Max(Radius):F3} height={v.Min(p=>p.Y):F3}..{v.Max(p=>p.Y):F3}");
            return node;
        }
        void GoldAndSeals()
        {
            var ring=raidArena.GetChildren().OfType<MeshInstance3D>().Single(x=>x.Mesh is TorusMesh q&&q.OuterRadius==11);
            Need(ring.Position==RaidSite+Vector3.Up*.07f&&ring.Mesh is TorusMesh gold&&Mathf.Abs(gold.InnerRadius-10.9f)<.001f&&
                raidCrown.GetChildCount()==8&&raidSeals.All(s=>s.Mesh is TorusMesh torus&&torus.OuterRadius==SealRadius)&&
                raidWave.Mesh is PlaneMesh p&&p.Size==Vector2.One*2&&raidEcho!=null,
                "actual original gold boundary, crown, two seals and true warning owners unchanged");
        }
        (Vector3 At,Vector3 Normal)[] Rays()
        {
            var points=new List<Vector3>{RaidSite};
            for(int i=0;i<8;i++)
            {
                var dir=Vector3.Right.Rotated(Vector3.Up,i*Mathf.Pi/4);
                points.Add(RaidSite+dir*9.5f);points.Add(RaidSite+dir*12.7f);
            }
            var hits=new List<(Vector3,Vector3)>();
            foreach(var p in points)
            {
                using var q=PhysicsRayQueryParameters3D.Create(p+Vector3.Up*17,p-Vector3.Up*2,1,[body.GetRid()]);
                using var h=GetWorld3D().DirectSpaceState.IntersectRay(q);
                Need(h.Count>0&&Mathf.Abs(h["position"].AsVector3().Y)<.06f,
                    "actual old clear arena/perimeter ground "+p);
                hits.Add((h["position"].AsVector3(),h["normal"].AsVector3()));
            }
            return hits.ToArray();
        }
        async Task<Vector3[]> Paths()
        {
            var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
            cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
            AddChild(cap);await Frames();var ends=new List<Vector3>();
            try
            {
                for(int i=0;i<8;i++)
                {
                    var dir=Vector3.Right.Rotated(Vector3.Up,i*Mathf.Pi/4);
                    foreach(float y in new[]{.11f,6f})
                    {
                        // Full native ground and air travel even through the
                        // visibly floating perimeter. The actual arena
                        // danger gate remains a separate radial authority.
                        var p=RaidSite+Vector3.Up*y;cap.Position=p;cap.ResetPhysicsInterpolation();
                        using var hit=cap.MoveAndCollide(dir*12.7f);
                        Need(hit==null&&cap.Position.DistanceTo(p+dir*12.7f)<.01f,"actual original raid lane "+i+"/"+y);
                        ends.Add(cap.Position);
                    }
                }
                return ends.ToArray();
            }
            finally{cap.QueueFree();await Frames();}
        }
        bool prior=HollowHymnNaveArt.Enabled;
        (Vector3 At,Vector3 Normal)[]? oldRays=null;Vector3[]? oldPaths=null;float oldLoss=0;
        Mesh? cached=null;
        try
        {
            Need(prior==OS.GetCmdlineUserArgs().Contains("hollow-hymn-nave"),"literal opt-in default off");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            foreach(bool candidate in new[]{false,true})
            {
                HollowHymnNaveArt.Enabled=candidate;
                string file=ProjectSettings.GlobalizePath("user://hymn-nave-"+candidate+".json");
                File.WriteAllText(file,"""{"Route":2,"Awakened":true,"Level":100,"Training":3,"OriginStep":3,"Realm":2,"Cleared":3,"RaidFlags":7,"Examined":[true,true,true]}""");
                j=Journey.Load(file);Need(j.Realm==2&&j.RaidCleared&&j.Cleared==3,"actual legal authored Dread profile");
                j.StartTestRun();wardrobe=Wardrobe.Starter(2);Build();
                if(!candidate)SetupNetwork();
                world.Stream(RaidSite,Vector3.Zero);await Frames(6);
                time=20;StartRaid(true);
                Need(RaidActive&&raid.Dread&&RaidName=="The Hollow Hymn","actual accepted existing Dread start");
                var boss=raidBoss!;foreach(var foe in foes.Where(x=>x!=boss)){foe.Hp=0;foe.A.Root.Hide();}
                body.Position=RaidSite+Vector3.Back*20;body.ResetPhysicsInterpolation();await Frames(4);
                GoldAndSeals();
                MeshInstance3D? art=null;
                if(candidate){art=CheckArt();cached=art.Mesh;}
                else Need(raidArena.GetNodeOrNull<Node3D>("HollowHymnNave")==null,"actual old empty circle");
                var rays=Rays();var paths=await Paths();
                if(!candidate){oldRays=rays;oldPaths=paths;}
                else Need(oldRays!.Zip(rays).All(p=>p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f)&&
                    oldPaths!.Zip(paths).All(p=>p.First.DistanceTo(p.Second)<.003f),"actual old/new 17 rays and16 native ground/air passages");
                void Tick(){time+=dt;TickRaid(dt);}
                void Place(Vector3 p){body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();}
                life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                Place(SealSite(0));Tick();
                Need(raidView.Phase==RaidPhase.Seals&&raidView.Lights==1&&raidView.Relay,"actual first solo seal");
                Place(SealSite(1));Tick();
                Need(raidView.Phase==RaidPhase.Retreat&&raidView.Lights==3,"actual second seal starts original threat");
                float priorUntil=raidView.Until;
                Place(RaidSite+Vector3.Up*3);life=MaxLife;
                time=priorUntil-2*dt;Tick();Need(raidView.Phase==RaidPhase.Retreat,"actual unchanged deadline");
                var pre=raidArena.GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                float hp=life;Tick();if(raidView.Phase==RaidPhase.Retreat)Tick();
                Need(raidView.Phase==RaidPhase.Echo&&life<hp,"actual original full-height impact");
                float loss=hp-life;
                var impact=raidArena.GetChildren().OfType<MeshInstance3D>().Single(m=>!pre.Contains(m.GetInstanceId())&&
                    m.Name.ToString().StartsWith("DreadRaid_Impact",StringComparison.Ordinal));
                Need(impact.Mesh is PlaneMesh plane&&plane.Size==Vector2.One*22&&
                    ((ShaderMaterial)impact.MaterialOverride!).GetShaderParameter("radius").AsSingle()==11&&
                    ((ShaderMaterial)impact.MaterialOverride!).GetShaderParameter("shape").AsInt32()==0,
                    "actual old warning/impact shape and full-height damage on true commit");
                if(!candidate)oldLoss=loss;
                else Need(Mathf.Abs(oldLoss-loss)<.001f&&CheckArt()==art,"actual same damage, presentation retained through live phase");
                ResetRaid();await Frames(6);Need(art==null||!IsInstanceValid(art),"actual raid owner deletion retires nave");
                SpawnRaid(false);Need(raidArena.GetNodeOrNull<Node3D>("HollowHymnNave")==null,"ordinary Bell Eater unaffected");
                ResetRaid();await Frames(6);
                if(candidate)
                {
                    SpawnRaid(true);Need(CheckArt().Mesh==cached,"actual immutable cached mesh on second Dread");
                    ResetRaid();await Frames(6);
                }
                await SilenceWorld();
            }
            GD.Print($"PASS HOLLOW HYMN NAVE actual 1632tri four suspended diagonals, same gold ring/seals/phase, 17 rays/16 ground-air paths, real committed Dread damage={oldLoss:F2}, ordinary/reset/revisit. No GPU claim.");
            GetTree().Quit();
        }
        catch(Exception ex){await SilenceWorld();GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{HollowHymnNaveArt.Enabled=prior;}
    }
}
