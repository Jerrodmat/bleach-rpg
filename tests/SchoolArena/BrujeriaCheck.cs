using Godot;
using System.IO;
using System.Security.Cryptography;

namespace Adventure;
internal sealed partial class Actor
{
    internal (Node3D Thigh,Node3D Knee,Node3D Foot) BruCheckLeg(int i)=>(thighs[i],knees[i],feet[i]);
    // Independent actual native skinned inventory: examine active bone
    // weights, not the production leg reference list.
    internal MeshInstance3D[] BruCheckOriginalLegs()
    {
        if(useSkeleton)
        {
            var legIds=limbs.SelectMany(l=>new[]{l.Thigh,l.Shin,l.Foot}).ToHashSet();
            return bones.GetChildren().OfType<MeshInstance3D>().Where(m=>
            {
                if(m.Mesh==null||m.Mesh.GetSurfaceCount()!=1)return false;
                using var data=m.Mesh.SurfaceGetArrays(0);
                if(data[(int)Mesh.ArrayType.Bones].VariantType!=Variant.Type.PackedInt32Array||
                    data[(int)Mesh.ArrayType.Weights].VariantType!=Variant.Type.PackedFloat32Array)return false;
                var ids=data[(int)Mesh.ArrayType.Bones].AsInt32Array();
                var weights=data[(int)Mesh.ArrayType.Weights].AsFloat32Array();
                var active=ids.Where((_,k)=>weights[k]>.0001f).ToArray();
                return active.Length>0&&active.All(i=>legIds.Contains(i));
            }).ToArray();
        }
        var found=new List<MeshInstance3D>();
        for(int i=0;i<2;i++)foreach(var n in new[]{thighs[i],knees[i],feet[i]})
        {
            if(n is MeshInstance3D m)found.Add(m);
            found.AddRange(n.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>());
        }
        return found.Distinct().ToArray();
    }
}
internal sealed partial class ReleaseRegalia
{
    internal Node3D BruCheckWeapon=>weapon;
    internal Node3D BruCheckRoot=>root;
}
public partial class BrujeriaCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/brujeria-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Brujeria test");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckBrujeria();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}
public partial class Expedition
{
    protected async Task CheckBrujeria()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("--brujeria-old");
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.003f;
        async Task Frames(int n=2){for(int f=0;f<n;f++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Wait(float sec)=>await ToSignal(GetTree().CreateTimer(sec),SceneTreeTimer.SignalName.Timeout);
        static MeshInstance3D[] Owned(Actor a)=>a.Root.FindChildren("Canon_Brujeria_*","MeshInstance3D",true,false)
            .OfType<MeshInstance3D>().Where(m=>!m.IsQueuedForDeletion()).ToArray();
        static string Weapon(Actor a)
        {
            var w=a.RegaliaFx?.BruCheckWeapon;
            Need(GodotObject.IsInstanceValid(w)&&!w!.IsQueuedForDeletion()&&w.GetParent()==a.Rig.WeaponSocket&&
                w.GetChildCount()==1&&w.GetChild(0) is MeshInstance3D,"actual original right-held geometry");
            var faces=((MeshInstance3D)w!.GetChild(0)).Mesh!.GetFaces();
            using var mem=new MemoryStream();using(var bw=new BinaryWriter(mem,System.Text.Encoding.UTF8,true))
                foreach(var p in faces){bw.Write(p.X);bw.Write(p.Y);bw.Write(p.Z);}
            return Convert.ToHexString(SHA256.HashData(mem.ToArray()));
        }
        static float HostRadius(Vector3[] faces,int bodyCount,Vector3 point)
        {
            // Actual radial intersection against the rendered host triangles,
            // not the authored formula. Verify each lens' embedded outer
            // vertex and its genuinely raised black pupil using real mesh.
            var o=new Vector3(0,point.Y,0);
            var dir=(point-o).Normalized();float best=0;
            for(int i=0;i<bodyCount;i+=3)
            {
                var a=faces[i];var e1=faces[i+1]-a;var e2=faces[i+2]-a;
                var h=dir.Cross(e2);float det=e1.Dot(h);
                if(Mathf.Abs(det)<1e-8f)continue;
                var s=o-a;float u=s.Dot(h)/det;
                var q=s.Cross(e1);float v=dir.Dot(q)/det;
                if(u<-.0001f||v<-.0001f||u+v>1.0001f)continue;
                float t=e2.Dot(q)/det;if(t>best)best=t;
            }
            return best;
        }
        static int CheckEyes(MeshInstance3D m,int shellFaces,int eyes)
        {
            Need(m.Mesh!=null&&m.Mesh.GetSurfaceCount()==1&&m.VisibilityRangeEnd==48&&
                m.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,EmissionEnabled:false},
                "one bounded original host+eye surface");
            var vert=m.Mesh!.GetFaces();
            Need(vert.Length==shellFaces+eyes*210&&vert.All(p=>float.IsFinite(p.X+p.Y+p.Z)),
                "exact dimensional host with all embedded lens triangles");
            using var arr=m.Mesh.SurfaceGetArrays(0);
            var colors=arr[(int)Mesh.ArrayType.Color].AsColorArray();
            Need(colors.Length==vert.Length,"actual per-vertex eye colors and shell material");
            for(int i=0;i<vert.Length;i+=3)
                Need((vert[i+1]-vert[i]).Cross(vert[i+2]-vert[i]).LengthSquared()>1e-14f,"degenerate eye or host face");
            for(int e=0;e<eyes;e++)
            {
                int start=shellFaces+e*210;
                var outer=vert[start];var pupil=vert[start+182];
                float Rad(Vector3 p)=>new Vector2(p.X,p.Z).Length();
                float ro=HostRadius(vert,shellFaces,outer),rp=HostRadius(vert,shellFaces,pupil);
                float inset=Rad(outer)-ro,bulge=Rad(pupil)-rp;
                Need(ro>.08f&&rp>.08f&&inset<.004f&&inset>-.04f&&bulge>.013f&&bulge<.07f,
                    $"actual eye {e} in real host (inset={inset:F4}, raised={bulge:F4}) not floating or decal");
                var white=colors[start+60];var iris=colors[start+120];var dark=colors[start+180];
                Need(white.R>.90f&&white.G>.88f&&white.B>.85f&&iris.R>.65f&&iris.G>.50f&&iris.B<.60f&&
                    dark.R<.15f&&dark.G<.15f&&dark.B<.15f,"actual pale sclera / gold iris / dark pupil not just recolored host");
            }
            return eyes;
        }
        static (Node3D Pelvis,MeshInstance3D Gourd,MeshInstance3D Torso) Parts(Actor a,bool peak,bool geometry=false)
        {
            var parts=Owned(a);
            Need(parts.Length==2,"actual single gourd + fitted eye torso, no detached eyes");
            var g=parts.Single(m=>m.Name=="Canon_Brujeria_Gourd");
            var t=parts.Single(m=>m.Name=="Canon_Brujeria_EyeTorso");
            var pelvis=(Node3D)g.GetParent();
            Need(pelvis.GetParent()==a.Rig.VisualRoot&&t.GetParent()==a.Rig.UpperBodyPivot&&g.Position==Vector3.Zero,
                "actual pelvic shell and upper body attachments");
            if(geometry)
            {
                var box=g.GetAabb();var upper=t.GetAabb();
                Need(box.Size.X>(peak?1.70f:1.50f)&&box.Size.Z>(peak?1.48f:1.30f)&&
                    box.Position.Y<-.85f&&box.End.Y>.22f&&upper.Size.X>.64f&&upper.Size.Y>.75f,
                    "actual large rounded segmented rose gourd and fitted pale torso silhouette");
                Need(CheckEyes(g,2580,24)==24&&CheckEyes(t,1332,12)==12,
                    "36 distinct native body lens centers, no detached props");
            }
            return (pelvis,g,t);
        }
        static void PoseCheck(Actor a,bool peak)
        {
            var p=Parts(a,peak);var l=a.BruCheckLeg(0);var r=a.BruCheckLeg(1);
            var hip=(l.Thigh.Position+r.Thigh.Position)*.5f;
            Need(p.Pelvis.Position.DistanceTo(hip)<.003f&&
                p.Gourd.GlobalTransform.IsEqualApprox(p.Pelvis.GlobalTransform*p.Gourd.Transform)&&
                p.Torso.GlobalTransform.IsEqualApprox(a.Rig.UpperBodyPivot.GlobalTransform*p.Torso.Transform),
                "actual gourd follows native solved pelvis, torso remains truly attached");
            if(Near(p.Pelvis.Scale.X,1))
                Need(p.Pelvis.Position.Y+p.Gourd.GetAabb().Position.Y*p.Pelvis.Scale.Y>=.025f,
                    "actual fitted shell base above local floor during posed locomotion");
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            string file=ProjectSettings.GlobalizePath("user://brujeria.json");
            File.WriteAllText(file,"{\"Route\":5,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            j=Journey.Load(file);int index=Array.FindIndex(j.Schools,s=>s.Name=="Many Eyes");
            Need(index>=0&&j.ReleaseUnlocked&&j.SegundaEtapa&&j.Study(index)&&j.EquipTalent(Talent.None)&&j.Save(file),
                "actual earned Brujeria school");
            byte[] saved=File.ReadAllBytes(file);j=Journey.Load(file);var school=j.ActiveSchool!;
            Need(school.Title=="Brujería"&&school.Starter.Name=="Eye Bind"&&school.Starter.Cost==14&&
                school.Starter.Range==15&&school.Finale.Name=="Taken Hand"&&school.Finale.Cost==23&&
                school.Finale.Range==17&&school.Play.AreaFor(11)==Area.Line&&school.Play.AreaFor(12)==Area.Cross,
                "original named skills and actual footprints");
            int stages=0,pieces=0;string? baseHash=null,peakHash=null;
            foreach(bool female in new[]{false,true})foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var look=Look.Portrait(5,female).Style with{Build=build,Hair=8};
                var a=new Actor(this,5,"Brujeria QA",look:look);
                try
                {
                    await Frames(); // settled exact permanent native ownership
                    var upper=a.Rig.UpperBodyPivot;var visual=a.Rig.VisualRoot;var socket=a.Rig.WeaponSocket;
                    var original=a.BruCheckOriginalLegs().ToDictionary(m=>m,m=>(Layer:m.Layers,Shadow:m.CastShadow));
                    Need(original.Count>=6&&original.Any(p=>p.Value.Layer!=0),"independent actual leg renderer inventory");
                    var otherNative=visual.GetNodeOrNull<Skeleton3D>("DeformRig")?.GetChildren().OfType<MeshInstance3D>()
                        .Where(m=>!original.ContainsKey(m)).ToDictionary(m=>m,m=>(m.Layers,m.CastShadow));
                    Node3D[] joints=[upper,visual,socket,a.BruCheckLeg(0).Thigh,a.BruCheckLeg(0).Knee,a.BruCheckLeg(0).Foot,
                        a.BruCheckLeg(1).Thigh,a.BruCheckLeg(1).Knee,a.BruCheckLeg(1).Foot];
                    var children=joints.Select(n=>n.GetChildren().Select(m=>m.GetInstanceId()).ToHashSet()).ToArray();
                    var scales=joints.Select(n=>n.Scale).ToArray();var rootScale=a.Root.Scale;var packed=look.Pack();bool visible=socket.Visible;
                    var sealedLayers=socket.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().ToDictionary(m=>m,m=>m.Layers);
                    float t=0;
                    async Task Pose(bool moving=false,bool guard=false)
                    {a.Pose(t+=1/60f,1/60f,moving,guard);a.AdvanceRelease(1/60f);await Frames(1);}
                    foreach(bool peak in new[]{false,true})
                    {
                        var state=new ReleaseState();state.Land(true,false,false,false);
                        Need(state.Start(j)&&state.Remaining==12f,"actual ordinary release");
                        if(peak)Need(state.Advance(j)&&state.Segunda&&state.Remaining==12f,"actual existing game advanced release");
                        var vis=new ReleaseVisual(5,school.Motif,school.Pattern,(int)j.Aspect,index,Segunda:peak);
                        Need(vis.At(0)==(peak?Manifestation.Segunda:Manifestation.Resurreccion)&&
                            ReleaseVisual.Read(5,vis.Flags(.7f),out _)==vis,"unchanged actual release and flags");
                        a.WearRelease(vis,0);await Frames();var hash=Weapon(a);
                        if(peak){peakHash??=hash;Need(peakHash==hash,"stable existing advanced held mesh");}
                        else{baseHash??=hash;Need(baseHash==hash,"stable existing ordinary held mesh");}
                        var old=Owned(a);Node3D? pelvis=null;
                        var root=a.RegaliaFx!.BruCheckRoot;
                        if(baseline)
                            Need(old.Length==0&&root.GetChildCount()==(peak?4:3),"actual old generic orbit pods and wreath, no true body");
                        else
                        {
                            var p=Parts(a,peak,true);pelvis=p.Pelvis;
                            Need(root.GetChildCount()==1&&p.Pelvis.Scale.X<.01f,
                                "no old floating pods/rings, real host gather");
                        }
                        for(int f=0;f<60;f++){await Pose();if(!baseline)PoseCheck(a,peak);}
                        if(baseline)Need(original.All(p=>p.Key.Layers==p.Value.Layer),"old humanoid legs remain rendered");
                        else
                        {
                            var p=Parts(a,peak);
                            Need(p.Gourd.IsVisibleInTree()&&p.Torso.IsVisibleInTree()&&Near(p.Pelvis.Scale.X,1)&&
                                original.All(o=>o.Key.Layers==0&&o.Key.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off)&&
                                (otherNative==null||otherNative.All(o=>o.Key.Layers==o.Value.Layers&&o.Key.CastShadow==o.Value.CastShadow)),
                                "only real original leg renderers masked; unrelated native torso/arms/head preserved");
                        }
                        a.LocalMotion=new(3,0,-2);
                        for(int f=0;f<24;f++)
                        {a.Root.Rotation=Vector3.Up*.04f*f;await Pose(true);if(!baseline)PoseCheck(a,peak);}
                        a.LocalMotion=Vector3.Zero;a.InAir=true;a.VerticalSpeed=3;
                        a.Root.Position+=Vector3.Up*.8f;
                        for(int f=0;f<20;f++){await Pose();if(!baseline)PoseCheck(a,peak);}
                        a.InAir=false;a.VerticalSpeed=0;a.BeginStrike(3);
                        for(int f=0;f<28;f++){await Pose();if(!baseline)PoseCheck(a,peak);}
                        a.CancelStrike();for(int f=0;f<10;f++){await Pose(guard:true);if(!baseline)PoseCheck(a,peak);}
                        a.RegaliaFx!.Change(.95f);await Frames();
                        if(!baseline)
                        {
                            Need(old.All(m=>!GodotObject.IsInstanceValid(m))&&!GodotObject.IsInstanceValid(pelvis),
                                "actual same-frame refit removed old pelvic shell and eye torso");
                            var p=Parts(a,peak);old=Owned(a);pelvis=p.Pelvis;
                        }
                        Need(Weapon(a)==hash,"actual original held weapon after all native poses and refit");
                        a.RegaliaFx!.Fold();a.AdvanceRelease(.42f);
                        Need(original.All(p=>p.Key.Layers==p.Value.Layer&&p.Key.CastShadow==p.Value.Shadow),
                            "actual old leg layers/shadows restored BEFORE completion");
                        a.AdvanceRelease(.60f);await Frames();
                        Need(a.RegaliaFx==null&&old.All(m=>!GodotObject.IsInstanceValid(m))&&!GodotObject.IsInstanceValid(pelvis)&&
                            children.Select((set,k)=>set.SetEquals(joints[k].GetChildren().Select(n=>n.GetInstanceId()))).All(x=>x)&&
                            scales.SequenceEqual(joints.Select(n=>n.Scale))&&rootScale==a.Root.Scale&&socket.Visible==visible&&
                            original.All(p=>p.Key.Layers==p.Value.Layer&&p.Key.CastShadow==p.Value.Shadow)&&
                            sealedLayers.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Layers==p.Value)&&look.Pack().SequenceEqual(packed),
                            "actual exact old pelvis/rig/body/leg renderer and held ownership restored");
                        stages++;pieces+=baseline?0:2;
                    }
                }
                finally{a.Root.QueueFree();await Frames();}
            }
            Need(stages==12&&(baseline||pieces==24)&&baseHash!=peakHash,"all twelve actual native stage/build cases");
            GD.Print($"BRUJERIA RIGHT SHA base={baseHash} peak={peakHash} baseline={baseline}");
            j.StartTestRun();wardrobe=Wardrobe.Starter(5);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;Build();SetupNetwork();await Frames(4);
            var cap=(CapsuleShape3D)body.GetChildren().OfType<CollisionShape3D>().Single().Shape!;
            const int hp=100000;int casts=0;float poseTime=0;
            foreach(bool peak in new[]{false,true})foreach(int id in new[]{11,12})
            {
                release=new();EndRegalia();ResetFlow();ResetReiatsu();
                guard=false;ward=dodge=dash=recovery=0;time=20+casts*20;life=MaxLife;energy=100;saveAt=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes)
                {f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;f.Hp=0;f.A.Root.Hide();}
                body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                var origin=body.Position;
                Vector3 Primary(Vector3 a)=>origin+a*3.2f;
                Vector3 Inner(Vector3 a)=>id==11?origin+a*7+a.Cross(Vector3.Up)*.6f:Primary(a)+a.Cross(Vector3.Up)*1.6f;
                Vector3 Outside(Vector3 a)=>Primary(a)+a*2+a.Cross(Vector3.Up)*2;
                var axis=Enumerable.Range(0,16).Select(i=>Vector3.Forward.Rotated(Vector3.Up,i*Mathf.Tau/16))
                    .FirstOrDefault(a=>ClearTownPath(origin,Primary(a))&&ClearTownPath(origin,Inner(a))&&ClearTownPath(origin,Outside(a)));
                Need(axis!=Vector3.Zero,"actual open line/cross path");
                var main=foes[2];var inner=foes[3];var excluded=foes[4];
                foreach(var f in new[]{main,inner,excluded})
                {
                    f.Hp=f.Max=hp;f.A.Root.Show();f.CastUntil=0;
                    Need(!f.Heavyweight&&!f.ContractElite&&!f.FieldGuard&&!Friendly(f)&&!Shielded(f),"actual normal hostile target");
                }
                main.A.Pos=Primary(axis);inner.A.Pos=Inner(axis);excluded.A.Pos=Outside(axis);
                focus=main;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                release.Land(true,false,false,false);ActivateRelease();if(peak)ActivateRelease();
                Need(Released&&release.Segunda==peak&&release.Remaining==12f,"actual original release clock");
                player.AdvanceRelease(1);await Frames();
                Need(Weapon(player)==(peak?peakHash:baseHash),"actual native field right weapon, exact old hash");
                if(!baseline)
                {
                    Parts(player,peak,true);
                    Need(player.BruCheckOriginalLegs().All(m=>m.Layers==0),"actual field shell masks native legs only");
                }
                ClearSetup();focus=main;energy=70;recovery=0;
                var art=j.TechniqueFor(id);var area=school.Play.AreaFor(id);
                Need(SchoolSplash(area,origin,main,art.Range).SetEquals(new HashSet<Foe>{inner}),"actual original Line/Cross hit membership");
                int raw=j.Stats.Damage(art.Damage(j.Power),j.AttackStat(school.Stat,Released,release.Segunda));
                int expected=j.FactionStrike((int)art.Shape,raw,false);
                int splash=j.FactionStrike((int)art.Shape,SchoolPlay.Splash(area,art,raw,1),false);
                var clock=release.Remaining;CastTechnique(id);
                Need(hp-main.Hp==expected&&hp-inner.Hp==splash&&excluded.Hp==hp&&
                    Near(energy,70-art.Cost+art.Spirit)&&Near(extraCooldowns[id],art.Cooldown)&&
                    Near(recovery,.28f)&&Near(release.Remaining,clock)&&Near(ward,art.Ward),
                    "actual same damage/ward/resources/recovery/clock without added control");
                for(int f=0;f<8;f++)
                {
                    player.Pose(poseTime+=1/60f,1/60f,false);player.AdvanceRelease(1/60f);await Frames(1);
                    if(!baseline)PoseCheck(player,peak);
                }
                player.CancelStrike();player.AdvanceRelease(0);
                Need(Near(cap.Radius,.34f)&&Near(cap.Height,1.86f)&&body.GetChildren().OfType<CollisionShape3D>().Count()==1,
                    "actual unchanged player collision");
                await Wait(.9f);await Frames();
                GD.Print($"BRUJERIA ACTUAL id={id} peak={peak} damage={hp-main.Hp}/{hp-inner.Hp}, SP={energy}");
                casts++;
            }
            Need(casts==4&&File.ReadAllBytes(file).SequenceEqual(saved),"actual original casts and isolated save intact");
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            GD.Print($"BRUJERIA COMPLETE native stages={stages} pieces={pieces} casts={casts} baseline={baseline}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
