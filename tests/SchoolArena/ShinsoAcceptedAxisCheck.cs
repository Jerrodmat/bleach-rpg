using Godot;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

namespace Adventure;

public partial class ShinsoAcceptedAxisCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/shinso-accepted-axis-test"));
        if(DisplayServer.GetName()!="headless"||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Shinso accepted axis test");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckShinsoAcceptedAxis();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckShinsoAcceptedAxis()
    {
        const float dt=1f/60;const int targetHp=100000;
        bool candidate=OS.GetCmdlineUserArgs().Contains("shinso-accepted-axis");
        int exitCode=0,cases=0;
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        static string Sha(byte[] data)=>Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        static string StrokeHash(bool peak,int id)=>(peak,id) switch
        {
            (false,11)=>"b15cff295cc52e9cd341bb0392d32ec501ed2aa36b43d24942ee0439b945bae0",
            (true,11)=>"caf92228f4b99e5467074b5e2fccb0bec52ef9dfe042d7680b666f02e7e54991",
            (false,12)=>"b3ea7fb5684f1d0998352ee481b2d9559c07beee6ece960cc51e3660eb3b98de",
            _=>"89d74640613ac5078624b13c03ad19b948a3e8d2c54e1556bdf7b8405675d0a5"
        };
        bool Gate(int id,School school)=>typeof(Expedition).GetMethod("ShinsoAcceptedAxisActive",BindingFlags.Instance|BindingFlags.NonPublic)
            ?.Invoke(this,[id,school]) is true;
        Vector3? AcceptedPoint()=>player.RegaliaFx is {} owner&&
            typeof(ReleaseRegalia).GetField("shinsoAcceptedWorldPoint",BindingFlags.NonPublic|BindingFlags.Instance)?.GetValue(owner) is Vector3 p?p:null;
        void ClearAudio(){foreach(var p in audio.GetChildren().OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}}
        void Silent()=>Need(audio.GetChildren().OfType<AudioStreamPlayer>().All(p=>p.Stream==null),"No rejected extra cue");
        void Hear(string hash,float gain)
        {
            var play=audio.GetChildren().OfType<AudioStreamPlayer>().Where(p=>p.Stream!=null).ToArray();
            string actual=string.Join(",",play.Select(p=>p.Stream is AudioStreamWav clip?Sha(clip.Data):"not PCM"));
            Need(play.Length==1&&play[0].Stream is AudioStreamWav w&&w.MixRate==44100&&!w.Stereo&&
                w.Format==AudioStreamWav.FormatEnum.Format16Bits&&Sha(w.Data)==hash&&
                Near(play[0].PitchScale,1)&&Near(play[0].VolumeDb,gain),"Exact unchanged accepted PCM/mix "+actual);
        }
        async Task Frame()=>await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        async Task DrawFrame()=>await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        async Task Step(int n,bool gravity=true)
        {
            for(int i=0;i<n;i++)
            {
                await Frame();time+=dt;recovery=Mathf.Max(0,recovery-dt);
                TickRelease(dt);
                for(int k=5;k<extraCooldowns.Length;k++)extraCooldowns[k]=Mathf.Max(0,extraCooldowns[k]-dt);
                var v=new Vector3(0,gravity?Mathf.Max(-6,body.Velocity.Y-21*dt):-2,0);
                ApplySchoolMotion(ref v,dt);body.Velocity=v;body.MoveAndSlide();
                player.InAir=!body.IsOnFloor();player.VerticalSpeed=body.Velocity.Y;player.LocalMotion=Flat(body.GetRealVelocity()-FloorMotion).Rotated(Vector3.Up,-player.Root.Rotation.Y);
                player.Pose(time,dt,player.LocalMotion.LengthSquared()>.001f);
            }
        }
        static Vector3 V(ShaderMaterial m,string name)=>m.GetShaderParameter(name).AsVector3();
        static bool Steel(MeshInstance3D m)=>m.MaterialOverride is ShaderMaterial mat&&
            mat.Shader.Code.Contains("p.z*=stroke.x",StringComparison.Ordinal)&&mat.Shader.Code.Contains("uniform vec3 steel_axis",StringComparison.Ordinal);
        MeshInstance3D[] New(HashSet<ulong> old)=>worldActors.GetChildren().OfType<MeshInstance3D>().Where(m=>!old.Contains(m.GetInstanceId())).ToArray();
        HashSet<ulong> Before()=>worldActors.GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
        static bool Accent(MeshInstance3D m)=>m.MaterialOverride is ShaderMaterial mat&&
            mat.Shader.Code.Contains("float age=clamp((phase-UV.x)",StringComparison.Ordinal);
        static string AccentDigest(MeshInstance3D m)
        {
            using var arrays=m.Mesh!.SurfaceGetArrays(0);using var data=new MemoryStream();using var w=new BinaryWriter(data);
            foreach(var v in arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array()){w.Write(v.X);w.Write(v.Y);w.Write(v.Z);}
            foreach(var v in arrays[(int)Mesh.ArrayType.Color].AsColorArray()){w.Write(v.R);w.Write(v.G);w.Write(v.B);w.Write(v.A);}
            foreach(var v in arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array()){w.Write(v.X);w.Write(v.Y);}
            w.Flush();return Sha(data.ToArray());
        }
        static Vector3 LegacyEnd(Vector3 from,Vector3 to,Vector3 fallback)
        {
            var flat=Flat(to-from);if(flat.LengthSquared()<.01f)flat=Flat(fallback);
            if(flat.LengthSquared()<.01f)flat=Vector3.Forward;
            return from+Vector3.Up*1.41f+flat.Normalized()*Mathf.Clamp(flat.Length(),1.4f,20f);
        }
        Journey Profile()
        {
            string file=ProjectSettings.GlobalizePath("user://shinso-axis-native.json");
            File.WriteAllText(file,"""
                {"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,
                 "SurveyRank":2,"Remembered":7,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true,"BellflowerRank":3}
                """);
            var s=Journey.Load(file);s.StartTestRun();int ix=Array.FindIndex(s.Schools,x=>x.Name=="Viper Reed");
            Need(s.Study(ix)&&s.ShikaiUnlocked&&s.BankaiUnlocked&&!s.OpeningActive&&s.EquipTalent(Talent.None),"Actual valid Gin profile");return s;
        }
        try
        {
            Need(ShinsoBladeArt.Enabled&&Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Existing actual continuous steel and preserved PCM");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);hud.Cooldowns=cooldown;
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            j=Profile();wardrobe=Wardrobe.Starter(1);Build();SetupNetwork();
            for(int i=0;i<4;i++)await Frame();
            var cache=new Dictionary<(bool,int),ulong>();
            foreach(bool peak in new[]{false,true})
            foreach(int id in new[]{11,12})
            foreach(int height in new[]{0,1,-1})
            {
                j=Profile();Close();ResetFlow();ResetReiatsu();release=new();EndRegalia();Refit();
                time=20+cases*20;guard=false;ward=dodge=dash=recovery=0;life=MaxLife;energy=90;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes){f.Recover();ClearWarning(f);f.ClearArt();f.Hp=0;f.A.Root.Hide();f.Delay=60;}
                var target=foes[2];var basePos=new Vector3(0,0,-10);
                var axis=Enumerable.Range(0,16).Select(i=>Vector3.Forward.Rotated(Vector3.Up,i*Mathf.Tau/16)).
                    First(a=>ClearTownPath(basePos-a*3.2f,basePos+a*6)&&
                    ClearTownPath(basePos+Vector3.Up*2.5f,basePos+a*6+Vector3.Up*(height>0?2.4f:0)));
                body.Position=basePos;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                await Step(7,false);Need(body.IsOnFloor(),"Actual native grounded base");
                target.A.Pos=body.Position+axis*5.5f+Vector3.Up*(height>0?2.45f:0);
                target.Hp=target.Max=targetHp;target.A.Root.Show();focus=target;
                Need(!target.Heavyweight&&!target.ContractElite&&!Friendly(target)&&!Shielded(target),"Actual ordinary foe");
                release.Land(true,false,false,false);ClearAudio();ActivateRelease();
                Hear("36094f85c8ca49015eded8a34a2436e63c6b041f138c04f320099576dde4e872",-7);
                if(peak){ClearAudio();ActivateRelease();Hear("37e8d4ddfe5e22112e40dbf3971ac6c8b7b837a3f99592f01c55029dee1cd4d3",-7);}
                Need(Released&&release.Bankai==peak,"Actual V stage");
                player.AdvanceRelease(1.1f);player.Pose(time,dt,false);await DrawFrame();
                if(height<0)
                {
                    body.Velocity=Vector3.Up*7.4f;await Step(18);
                    Need(InFlight&&body.Position.Y-target.A.Pos.Y>1,"Actual native caster jumped above lower target");
                }
                Need(ClearTownPath(body.Position,target.A.Pos)&&body.Position.DistanceTo(target.A.Pos)<18,
                    "Actual full 3D admitted path");
                var school=j.ActiveSchool!;var art=j.TechniqueFor(id);
                Need(art.Shape==TechniqueShape.Shot&&art.Range==(id==11?18:20)&&
                    school.Play.AreaFor(id)==(id==11?Area.Line:Area.Point),"Original authored range/path");
                Need(Gate(id,school)==candidate,"Only actual local visible released steel opts in");
                bool o=Online,host=OnlineHost,dojo=inDojo,steel=ShinsoBladeArt.Enabled;
                try
                {
                    Online=true;OnlineHost=false;Need(Guest&&!Gate(id,school),"Guest fallback");
                    Online=o;OnlineHost=host;inDojo=true;Need(!Gate(id,school),"Dojo fallback");
                    inDojo=dojo;ShinsoBladeArt.Enabled=false;Need(!Gate(id,school),"Classic segmented fallback");
                }
                finally{Online=o;OnlineHost=host;inDojo=dojo;ShinsoBladeArt.Enabled=steel;}
                energy=art.Cost-1;ClearAudio();var before=Before();CastTechnique(id);Silent();
                Need(New(before).Count(Steel)==0&&target.Hp==targetHp&&extraCooldowns[id]==0&&AcceptedPoint()==null,
                    "Actual low SP no steel/hit/cue");
                var realTarget=target.A.Pos;energy=90;target.A.Pos=body.Position+axis*(art.Range+3);
                ClearAudio();before=Before();CastTechnique(id);Silent();
                Need(New(before).Count(Steel)==0&&target.Hp==targetHp&&extraCooldowns[id]==0&&AcceptedPoint()==null,
                    "Actual beyond-range denial no steel/hit/cue");
                target.A.Pos=realTarget;focus=target;
                var from=body.Position;var to=target.A.Pos;var legacy=LegacyEnd(from,to,Forward);
                var accepted=to+Vector3.Up*1.36f;float clockBefore=release.Remaining;
                var owner=player.RegaliaFx!;float cueStart=owner.RevealAge;
                ClearAudio();before=Before();CastTechnique(id);Hear(StrokeHash(peak,id),id==11?-7:-5);
                int damage=targetHp-target.Hp;float sp=energy,cd=extraCooldowns[id],rec=recovery;
                Need(damage>0&&Near(sp,90-art.Cost+art.Spirit)&&Near(cd,art.Cooldown)&&Near(rec,.28f)&&Near(clockBefore,release.Remaining),
                    "Original actual damage/SP/CD/recovery/release");
                var effects=New(before);
                var fx=effects.Single(Steel);var mat=(ShaderMaterial)fx.MaterialOverride!;
                var anchor=owner.ShinsoBladeAnchor!;Need(anchor!=null,"Actual physical held steel base");
                var desired=candidate?accepted:legacy;
                Vector3 LocalExpected(Vector3 point)=>worldActors.ToGlobal(point);
                Need(fx.ToGlobal(V(mat,"cast_start")+V(mat,"cast_axis")).DistanceTo(LocalExpected(desired))<.002f&&
                    fx.ToGlobal(V(mat,"steel_start")+V(mat,"steel_axis")).DistanceTo(LocalExpected(desired))<.002f&&
                    fx.ToGlobal(V(mat,"steel_start")).DistanceTo(anchor.GlobalPosition)<.002f,
                    "Actual initial steel from existing hilt to fixed target endpoint");
                Need(fx.CustomAabb.HasPoint(V(mat,"steel_start"))&&fx.CustomAabb.HasPoint(V(mat,"steel_start")+V(mat,"steel_axis")),
                    "Actual submitted expanded bounds contain real hilt and endpoint");
                Need(candidate?AcceptedPoint()?.DistanceTo(LocalExpected(accepted))<.002f:AcceptedPoint()==null,
                    "Only accepted actual primary snapshot updates cue");
                var accent=effects.Where(Accent).Select(AccentDigest).OrderBy(x=>x).ToArray();
                Need(accent.Length==2,"Original two pressure/contact accents remain exactly once");
                ulong meshId=fx.Mesh!.GetInstanceId();
                if(cache.TryGetValue((peak,id),out ulong old))Need(meshId==old,"Existing steel mesh cache reused");
                else cache[(peak,id)]=meshId;
                using(var d=fx.Mesh.SurfaceGetArrays(0))
                {
                    var p=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    Need(p.Take(144).Any(v=>v==Vector3.Back)&&p.Length==144+(peak?(id==12?216:168):0),
                        "Exact original closed six-sided steel and tip resource");
                }
                // Move the target after damage; no retarget, no new hit.
                target.A.Pos+=axis.Cross(Vector3.Up)*.65f;
                float maxAlignment=-1,maxStretch=1,maxReach=0,maxGap=0,expectedError=0;
                int liveSamples=0;
                Vector3 priorAnchor=anchor.GlobalPosition;
                for(int i=0;i<14;i++)
                {
                    await Step(1);
                    var currentAnchor=anchor.GlobalPosition;
                    await DrawFrame();
                    float age=owner.RevealAge-cueStart;
                    float duration=peak?.69f:.49f;
                    float phase=mat.GetShaderParameter("phase").AsSingle();
                    var actualPulse=mat.GetShaderParameter("stroke").AsVector4();
                    var original=ShinsoBladeArt.Sample(phase*duration,peak);
                    Need(Mathf.Abs(actualPulse.X-original.X)+Mathf.Abs(actualPulse.Y-original.Y)+
                        Mathf.Abs(actualPulse.Z-original.Z)+Mathf.Abs(actualPulse.W-original.W)<.0001f,"Original actual shader pulse");
                    Vector3 localStart=V(mat,"steel_start"),localAxis=V(mat,"steel_axis");
                    Need(fx.ToGlobal(localStart+localAxis).DistanceTo(LocalExpected(desired))<.002f&&
                        fx.ToGlobal(V(mat,"cast_start")+V(mat,"cast_axis")).DistanceTo(LocalExpected(desired))<.002f,
                        "Fixed accepted endpoint independent of moved foe");
                    var expectedHilt=fx.ToLocal(currentAnchor);
                    if(phase*duration<=(peak?.114f:.153f)&&expectedHilt.DistanceTo(V(mat,"cast_start"))<=1.95f)
                    {
                        float gap=Mathf.Min(fx.ToGlobal(localStart).DistanceTo(currentAnchor),
                            fx.ToGlobal(localStart).DistanceTo(priorAnchor));
                        Need(gap<.006f,"Actual tween hilt bridge current/previous native process ordering");
                        maxGap=Mathf.Max(gap,maxGap);liveSamples++;
                    }
                    if(actualPulse.X>.80f)
                    {
                        maxReach=Mathf.Max(maxReach,actualPulse.X);
                        var tip=fx.ToGlobal(localStart+localAxis*actualPulse.X);
                        expectedError=Mathf.Max(expectedError,tip.DistanceTo(LocalExpected(desired))-(1-actualPulse.X)*localAxis.Length());
                    }
                    if(ShinsoBladeArt.Sample(age,peak).X>.70f&&owner.TryShinsoTraceTip(out var heldTip))
                    {
                        float dot=(heldTip-currentAnchor).Normalized().Dot((LocalExpected(accepted)-currentAnchor).Normalized());
                        maxAlignment=Mathf.Max(maxAlignment,dot);maxStretch=Mathf.Max(maxStretch,anchor.Scale.Y);
                    }
                    priorAnchor=currentAnchor;
                }
                Need(maxReach>.80f&&expectedError<.003f&&liveSamples>0&&Near(anchor.Scale.Y,1)&&AcceptedPoint()==null,
                    "Real pulse arrival/return and existing hilt-follow lifecycle");
                if(candidate)Need(maxAlignment>.65f&&maxStretch>1.08f,"Physical held blade direction/extension follows accepted 3D point");
                Need(targetHp-target.Hp==damage&&Near(energy,sp),"No delayed damage/resource change");
                GD.Print($"SHINSO ACCEPTED AXIS {(candidate?"CANDIDATE":"BASELINE")} peak={peak} slot={id} elevation={height} damage={damage} SP={sp:F3} cooldown={cd:F3} recovery={rec:F3} oldGap={legacy.DistanceTo(accepted):F3}m liveGap={maxGap:F3} align={maxAlignment:F3} stretch={maxStretch:F3} phaseReach={maxReach:F3} accents={string.Join("/",accent)}");
                if(height==1&&peak&&id==12)
                {
                    // Controlled resolver rejection between visual cast
                    // admission and actual accepted contact. Existing
                    // shield has no damage; deferred owner falls back to
                    // exact original fixed horizontal world line, no fake
                    // accepted point. Not a natural asynchronous claim.
                    target.A.Pos=to;target.Boss=true;target.SignatureUntil=time+30;
                    var fallbackFrom=body.Position;var fallbackTo=target.A.Pos;
                    int hpBefore=target.Hp;var probe=Before();
                    player.Swing=.34f;player.Skill=(int)TechniqueShape.Shot;player.StrikeStep=0;
                    ClearAudio();
                    var ability=typeof(Expedition).GetMethod("AbilityEffect",BindingFlags.Instance|BindingFlags.NonPublic)!;
                    object?[] abilityArgs=ability.GetParameters().Length==7?[id,fallbackFrom,fallbackTo,0f,false,false,candidate]:
                        [id,fallbackFrom,fallbackTo,0f,false,false];
                    ability.Invoke(this,abilityArgs);
                    var apply=typeof(Expedition).GetMethod("ApplyDamage",BindingFlags.Instance|BindingFlags.NonPublic)!;
                    object?[] applyArgs=apply.GetParameters().Length==13?[(int)art.Shape,target,100,art.Range,false,1f,id,0,null,false,null,false,candidate]:
                        [(int)art.Shape,target,100,art.Range,false,1f,id,0,null,false,null,false];
                    apply.Invoke(this,applyArgs);
                    var fallback=New(probe).Single(Steel);var fm=(ShaderMaterial)fallback.MaterialOverride!;
                    Need(target.Hp==hpBefore&&AcceptedPoint()==null&&fallback.ToGlobal(V(fm,"cast_start")+V(fm,"cast_axis")).DistanceTo(
                        LocalExpected(LegacyEnd(fallbackFrom,fallbackTo,Forward)))<.002f,"No accepted primary preserves original steel fallback");
                    target.Boss=false;target.SignatureUntil=0;ClearAudio();
                    GD.Print("SHINSO ACCEPTED AXIS controlled shielded resolver fallback exact");
                }
                cases++;
            }
            // Studio direct draw is never deferred/retargeted, even with flag.
            var room=new Node3D();AddChild(room);
            SchoolSignatures.Draw(room,"Viper Reed",Vector3.Zero,new Vector3(0,2.4f,-5),Vector3.Forward,Vector3.Back,0,false,true,true);
            var gallery=room.GetChildren().OfType<MeshInstance3D>().Single(Steel);
            var gm=(ShaderMaterial)gallery.MaterialOverride!;
            Need(gallery.ToGlobal(V(gm,"cast_start")+V(gm,"cast_axis")).DistanceTo(LegacyEnd(Vector3.Zero,new(0,2.4f,-5),Vector3.Forward))<.002f,
                "Actual direct studio horizontal legacy remains");
            room.QueueFree();await DrawFrame();
            Need(cases==12&&cache.Count==4&&cache.Values.Distinct().Count()==3,"Complete stage/slot/elevation and three original steel cache variants");
            GD.Print("SHINSO ACCEPTED AXIS COMPLETE 12 actual accepted casts, fixed real hilt/target, original pulse/accents/audio/authority and controlled shield/studio fallbacks");
        }
        catch(Exception ex){GD.PushError(ex.ToString());exitCode=1;}
        finally
        {
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                foreach(var p in FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
                foreach(var p in FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>()){p.Stop();p.Stream=null;}
                ulong began=Time.GetTicksMsec();int frames=0;
                do{await DrawFrame();frames++;}while(frames<4||Time.GetTicksMsec()-began<250);
                audio.QueueFree();for(int i=0;i<4;i++)await DrawFrame();
            }
            GetTree().Quit(exitCode);
        }
    }
}
