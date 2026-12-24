using Godot;
using System.IO;
using System.Security.Cryptography;

namespace Adventure;

public partial class RimeTargetBurstCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/rime-target-burst-test"));
        if(DisplayServer.GetName()!="headless"||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Rime target burst profile");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckRimeTargetBurst();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckRimeTargetBurst()
    {
        const int targetHp=100000;
        const float dt=1f/60;
        bool candidate=OS.GetCmdlineUserArgs().Contains("rime-target-burst-art");
        int exitCode=0;
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static string Sha(byte[] data)=>Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        async Task Frames(int n=1){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Step(int n)
        {
            for(int i=0;i<n;i++)
            {
                await Frames();time+=dt;recovery=Mathf.Max(0,recovery-dt);
                TickRelease(dt);
                for(int k=5;k<extraCooldowns.Length;k++)extraCooldowns[k]=Mathf.Max(0,extraCooldowns[k]-dt);
                body.Velocity=new(0,Mathf.Max(-2,body.Velocity.Y-21*dt),0);body.MoveAndSlide();
                Contact();player.Pose(time,dt,false,guard);
            }
        }
        void ClearAudio(){foreach(var p in audio.GetChildren().OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}}
        void Cue(string sha,float gain)
        {
            var players=audio.GetChildren().OfType<AudioStreamPlayer>().Where(p=>p.Stream!=null).ToArray();
            string actual=string.Join("; ",players.Select(p=>p.Stream is AudioStreamWav clip?
                $"{Sha(clip.Data)} ({clip.Data.Length} B, {clip.MixRate} Hz, stereo={clip.Stereo}, {clip.Format}, gain={p.VolumeDb:F3}, pitch={p.PitchScale:F3})":p.Stream?.GetType().Name));
            Need(players.Length==1&&players[0].Stream is AudioStreamWav w&&Sha(w.Data)==sha&&
                w.MixRate==44100&&!w.Stereo&&w.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                Mathf.Abs(players[0].VolumeDb-gain)<.001f&&Mathf.Abs(players[0].PitchScale-1)<.001f,
                $"Exact original Rime single cue and mix expected {sha} gain={gain:F3} pitch=1, actual {players.Length}: {actual}");
        }
        HashSet<ulong> Before()=>worldActors.GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
        MeshInstance3D[] NewInk(HashSet<ulong> old)=>worldActors.GetChildren().OfType<MeshInstance3D>()
            .Where(m=>!old.Contains(m.GetInstanceId())&&m.Name.ToString().StartsWith("ZanInkFx",StringComparison.Ordinal)).ToArray();
        MeshInstance3D[] NewBurst(HashSet<ulong> old)=>worldActors.GetChildren().OfType<MeshInstance3D>()
            .Where(m=>!old.Contains(m.GetInstanceId())&&m.Name.ToString().StartsWith("ZanRimeTargetBurst",StringComparison.Ordinal)).ToArray();
        static bool HasFlight(MeshInstance3D m)=>m.MaterialOverride is ShaderMaterial mat&&mat.GetShaderParameter("moving").AsBool();
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Original V3 PCM");
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);hud.Cooldowns=cooldown;hud.Hide();
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            // Same isolated valid Bankai save schema already tested in HakkaFrostBurstCheck.
            string path=ProjectSettings.GlobalizePath("user://rime-native.json");
            File.WriteAllText(path,"""
                {"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,
                 "SurveyRank":2,"Remembered":7,"BellflowerRank":3,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true}
                """);
            j=Journey.Load(path);j.StartTestRun();Need(j.BankaiUnlocked&&j.ReleaseUnlocked&&!j.OpeningActive,"Valid actual progression");
            int ix=Array.FindIndex(j.Schools,s=>s.Name=="Rime Crown");Need(j.Study(ix)&&j.ActiveSchool!.Name=="Rime Crown","Actual school equip");
            wardrobe=Wardrobe.Starter(1);Build();SetupNetwork();await Frames(4);
            var school=j.ActiveSchool!;var art=j.TechniqueFor(12);
            Need(school.Play.AreaFor(11)==Area.Line&&school.Play.AreaFor(12)==Area.Burst&&art.Range==6&&art.Cost==24&&
                 art.Cooldown==6&&art.Percent==275,"Original Rime opener/finale and exact stats");
            var actors=foes.Take(6).ToArray();Need(actors.Length==6,"Six actual ordinary foe sources");
            for(int test=0;test<6;test++)
            {
                bool bankai=test>0;
                foreach(var f in foes){f.Recover();ClearWarning(f);f.ClearArt();f.Hp=0;f.A.Root.Hide();f.Delay=60;f.Respawn=0;}
                foreach(var f in actors){f.Boss=false;f.SignatureUntil=0;}
                release=new();EndRegalia();ResetFlow();ResetReiatsu();guard=false;ward=dodge=dash=recovery=0;
                time=11+20*test;life=MaxLife;energy=100;Array.Clear(cooldown);Array.Clear(extraCooldowns);
                body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                await Step(10);Need(body.IsOnFloor(),"Actual body grounded");
                var ground=body.Position;
                float gap=test==1?5.30f:test==2?4.20f:2.75f;
                float elevation=test==2?1.55f:0;
                int n=test==3?6:test==1?6:test==4?4:5;
                Vector3[] Positions(Vector3 axis)
                {
                    var side=axis.Cross(Vector3.Up);var first=ground+axis*gap+Vector3.Up*elevation;
                    if(test==1)return [first,first-axis*.85f+side*.55f,first-side*.85f,first+axis*1.20f,
                        first-axis*2.80f,first+side*1.40f];
                    if(test==3)return [first,first+side*.65f,first-side*1.10f,first-axis*1.55f,
                        first+axis*2.00f,first+side*2.40f];
                    if(test==4)return [first,first-side*1.05f,first+side*1.65f,first-axis*1.55f];
                    return [first,first+side*.88f,first-side*1.35f+(test==2?Vector3.Up*.72f:Vector3.Zero),
                        first+side*2.80f,first-axis*1.65f];
                }
                var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    Positions(a).All(p=>ClearTownPath(ground,p))&&Positions(a).Skip(1).All(p=>ClearTownPath(Positions(a)[0],p)));
                Need(axis!=Vector3.Zero,"Actual open native lane");
                var positions=Positions(axis);
                for(int i=0;i<n;i++)
                {
                    var f=actors[i];f.A.Pos=positions[i];f.Hp=f.Max=targetHp;f.A.Root.Show();
                    Need(!f.Heavyweight&&!f.ContractElite&&!f.FieldGuard&&!Friendly(f)&&!Shielded(f),"Original ordinary contact candidate");
                }
                var primary=actors[0];focus=primary;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                if(test==1){actors[5].Boss=true;actors[5].SignatureUntil=time+50;Need(Shielded(actors[5]),"Controlled existing shield state");}
                StaticBody3D? cover=null;
                if(test==4)
                {
                    // Controlled native blocker, not a claim about authored
                    // encounter cover. Real caster/primary rays decide occlusion.
                    cover=new StaticBody3D{CollisionLayer=1,CollisionMask=0};
                    AddChild(cover);cover.GlobalPosition=positions[0].Lerp(positions[2],.5f)+Vector3.Up;
                    cover.AddChild(new CollisionShape3D{Shape=new BoxShape3D{Size=new(.38f,2.4f,.38f)}});
                    await Frames(3);
                    Need(ClearTownPath(body.Position,primary.A.Pos)&&ClearTownPath(primary.A.Pos,actors[1].A.Pos)&&
                        !ClearTownPath(primary.A.Pos,actors[2].A.Pos),"Real opaque wall blocks only side victim");
                }
                try
                {
                    release.Land(true,false,false,false);var beforeV=Before();ClearAudio();ActivateRelease();
                    Cue("c58260df0957d5e65ec4d0b304bc6d1290e0c216ce98dc2dd8c59ccdfd5ff87d",-7);
                    Need(NewInk(beforeV).Length==3&&NewBurst(beforeV).Length==0,"Original Shikai activation three surfaces");
                    if(bankai)
                    {
                        beforeV=Before();ClearAudio();ActivateRelease();
                        Cue("54c439428ee01d3a084c60ecb17871b38c5b7c94b94c292d078e894f704349db",-7);
                        Need(NewInk(beforeV).Length==3&&NewBurst(beforeV).Length==0,"Original Bankai activation three surfaces");
                    }
                    Need(Released&&release.Bankai==bankai,"Actual V stage");
                    await Step(70);Need(Released&&body.IsOnFloor(),"Existing release and grounded body");
                    if(test==5)
                    {
                        var beforeOpen=Before();ClearAudio();CastTechnique(11);
                        Cue("47b99e89629847b84de3cef8661e9da0ee2a0fbc70e3f5f883c9db82bf1d0d9e",-7);
                        Need(NewInk(beforeOpen).Length==3&&NewInk(beforeOpen).Count(HasFlight)==1&&NewBurst(beforeOpen).Length==0,
                            "Actual Ice Dragon opener still travels");
                        await Step(22);Need(InFlight&&recovery<=.001f,"Actual Vault into qualified aerial finale");
                    }
                    var caster=body.Position;var target=primary.A.Pos;
                    var all=actors.Take(n).ToArray();
                    int[] accepted=test switch {1=>[0,1,2],3=>[0,1,2,3,4],4=>[0,1,3],_=>[0,1,2,4]};
                    var admitted=SchoolSplash(Area.Burst,caster,primary,art.Range);
                    Need(admitted.SetEquals(accepted.Skip(1).Select(i=>all[i])),"Actual existing area/range/path/shield/cap admission "+test);
                    var snapshots=all.Select(f=>f.A.Pos+Vector3.Up*(f.Heavyweight?2.1f:1.36f)).ToArray();
                    int[] hp=all.Select(f=>f.Hp).ToArray();
                    energy=0;ClearAudio();var before=Before();float clock=release.Remaining;
                    CastTechnique(12);Need(NewBurst(before).Length==0&&NewInk(before).Length==0&&
                        all.Select(f=>f.Hp).SequenceEqual(hp)&&extraCooldowns[12]==0,"Rejected low SP no effect");
                    energy=60;ClearAudio();before=Before();
                    CastTechnique(12);
                    Cue(bankai?"b0d68cbe91bbd3efb0a61a2e8e348b0624575d66c1d6ed509eecb2ec0b5be8b7":"b3417dd1238fd88efb511f0d5e62992d3c700fac62eb1175818dcf986252c960",-5);
                    var dealt=all.Select((f,i)=>hp[i]-f.Hp).ToArray();
                    Need(Enumerable.Range(0,n).Where(i=>dealt[i]>0).SequenceEqual(accepted)&&
                        Mathf.Abs(energy-(60-art.Cost))<.002f&&Mathf.Abs(extraCooldowns[12]-art.Cooldown)<.002f&&
                        Mathf.Abs(recovery-.28f)<.002f&&release.Remaining==clock,"Exact actual paid hit/area/resource/clock");
                    var fresh=NewBurst(before);var legacy=NewInk(before);
                    int verts=0,contactVerts=0;float maxTarget=0,maxCaster=0;
                    if(candidate)
                    {
                        Need(fresh.Length==1&&legacy.Length==0,"New single burst replaces redundant traveling dragon");
                        var fx=fresh[0];Need(fx.GlobalPosition.DistanceTo(target+Vector3.Up*.045f)<.001f&&!HasFlight(fx),
                            "Actual target anchor, not caster or flight");
                        using var arrays=fx.Mesh!.SurfaceGetArrays(0);
                        var v=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();var uv=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                        Need(v.Length==uv.Length&&v.Length>200,"Actual bounded crystal and contour geometry");
                        verts=v.Length;
                        var hitVertices=new List<Vector3>();int targetArc=0,casterArc=0;
                        for(int i=0;i<v.Length;i++)
                        {
                            var world=fx.ToGlobal(v[i]);
                            if(Mathf.Abs(uv[i].Y-.58f)<.0001f){hitVertices.Add(world);continue;}
                            var p=new Vector3(world.X,target.Y,world.Z);
                            Vector3 offset=p-caster,center=target-caster;
                            Need(SchoolPlay.Contains(Area.Burst,new(center.X,center.Y,center.Z),new(offset.X,offset.Y,offset.Z),art.Range,.001f),
                                "Every footprint/crystal vertex projected inside real sphere intersection");
                            maxTarget=Mathf.Max(maxTarget,p.DistanceTo(target));maxCaster=Mathf.Max(maxCaster,p.DistanceTo(caster));
                            if(Mathf.Abs(uv[i].Y-.70f)<.001f)targetArc++;
                            if(Mathf.Abs(uv[i].Y-.76f)<.001f)casterArc++;
                        }
                        contactVerts=hitVertices.Count;
                        Need(targetArc>0&&maxTarget>2.50f&&maxTarget<2.601f&&
                            ((test==1||test==2)?casterArc>0&&maxCaster>5.90f:maxCaster<=6.001f),
                            "Real clipped target and caster contour spans");
                        Need(contactVerts==accepted.Length*(bankai?8:6)*6,"Exactly one admitted contact fracture cluster each");
                        for(int i=0;i<n;i++)
                        {
                            int centers=hitVertices.Count(p=>p.DistanceTo(snapshots[i])<.003f);
                            Need(centers==(accepted.Contains(i)?(bankai?8:6)*2:0),
                                "No snap at rejected/immune/occluded/cap excluded recipient "+i);
                        }
                    }
                    else
                    {
                        Need(fresh.Length==0&&legacy.Length==3&&legacy.Count(HasFlight)==1,
                            "Previous actual finale still repeats traveling dragon");
                    }
                    float afterSp=energy;ClearAudio();CastTechnique(12);
                    Need(NewBurst(before).Length==fresh.Length&&NewInk(before).Length==legacy.Length&&
                        all.Select((f,i)=>hp[i]-f.Hp).SequenceEqual(dealt)&&energy==afterSp,"Blocked duplicate no VFX/damage");
                    GD.Print($"RIME TARGET BURST {(candidate?"CANDIDATE":"BASELINE")} case={test} bankai={bankai} airborne={InFlight} damage={string.Join("/",dealt)} SP={energy:F3} range={art.Range:F1} cooldown={extraCooldowns[12]:F3} recovery={recovery:F3} verts={verts} contactVerts={contactVerts} targetR={maxTarget:F3} casterR={maxCaster:F3}");
                }
                finally
                {
                    if(cover!=null){cover.QueueFree();await Frames(2);}
                    actors[5].Boss=false;actors[5].SignatureUntil=0;
                }
            }
            GD.Print("RIME TARGET BURST COMPLETE six actual accepted casts: stage/edge/elevation/cap/native occlusion/qualified aerial, exact original authority");
        }
        catch(Exception ex){GD.PushError(ex.ToString());exitCode=1;}
        finally
        {
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                foreach(var p in FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
                foreach(var p in FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>()){p.Stop();p.Stream=null;}
                ulong began=Time.GetTicksMsec();int frames=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}while(frames<4||Time.GetTicksMsec()-began<250);
                audio.QueueFree();for(int i=0;i<4;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(GodotObject.IsInstanceValid(audio)){GD.PushError("Rime QA audio pool not retired");exitCode=1;}
            }
            GetTree().Quit(exitCode);
        }
    }
}
