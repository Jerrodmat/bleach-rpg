using Godot;
using System.IO;
using System.Security.Cryptography;

namespace Adventure;
internal sealed partial class Actor
{
    internal Node3D ForniCheckNativePalm=>useSkeleton?bones:elbows[0];
    internal int ForniCheckBone=>useSkeleton?limbs[0].Hand:-1;
}
internal sealed partial class ReleaseRegalia
{
    internal Node3D ForniCheckWeapon=>weapon;
    internal Node3D ForniCheckRoot=>root;
}
public partial class FornicarasCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/fornicaras-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Fornicaras test");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckFornicaras();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}
public partial class Expedition
{
    protected async Task CheckFornicaras()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("--fornicaras-old");
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.003f;
        async Task Frames(int n=2){for(int f=0;f<n;f++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Wait(float sec)=>await ToSignal(GetTree().CreateTimer(sec),SceneTreeTimer.SignalName.Timeout);
        static MeshInstance3D[] Owned(Actor a)=>a.Root.FindChildren("Canon_Fornicaras_*","MeshInstance3D",true,false)
            .OfType<MeshInstance3D>().Where(m=>!m.IsQueuedForDeletion()).ToArray();
        static string Weapon(Actor a)
        {
            var weapon=a.RegaliaFx?.ForniCheckWeapon;
            Need(GodotObject.IsInstanceValid(weapon)&&!weapon!.IsQueuedForDeletion()&&
                weapon.GetParent()==a.Rig.WeaponSocket&&weapon.GetChildCount()==1&&
                weapon.GetChild(0) is MeshInstance3D,"original actual right-held regalia");
            var mesh=(MeshInstance3D)weapon!.GetChild(0);var faces=mesh.Mesh!.GetFaces();
            using var mem=new MemoryStream();using(var bw=new BinaryWriter(mem,System.Text.Encoding.UTF8,true))
                foreach(var p in faces){bw.Write(p.X);bw.Write(p.Y);bw.Write(p.Z);}
            return Convert.ToHexString(SHA256.HashData(mem.ToArray()));
        }
        static int MeshCheck(MeshInstance3D m,int raw)
        {
            Need(m.Mesh!=null&&m.Mesh.GetSurfaceCount()==1&&m.VisibilityRangeEnd==48&&
                m.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,EmissionEnabled:false},
                "one bounded original vertex-painted model");
            var f=m.Mesh!.GetFaces();
            Need(f.Length==raw&&f.All(p=>float.IsFinite(p.X+p.Y+p.Z)),"bounded finite actual authored mesh");
            for(int i=0;i<f.Length;i+=3)Need((f[i+1]-f[i]).Cross(f[i+2]-f[i]).LengthSquared()>1e-14f,"degenerate actual face");
            return f.Length;
        }
        static (MeshInstance3D Back,MeshInstance3D Doll,Node3D Palm,MeshInstance3D[] Lobes) FormParts(Actor a,bool peak,bool geometry=false)
        {
            var all=Owned(a);
            Need(all.Length==6&&all.Select(m=>m.GetInstanceId()).Distinct().Count()==6,
                "actual connected four lobes, back plate and real left puppet");
            var upper=a.Rig.UpperBodyPivot;
            var back=all.Single(m=>m.Name=="Canon_Fornicaras_Back");
            var doll=all.Single(m=>m.Name=="Canon_Fornicaras_Doll");
            var palm=(Node3D)doll.GetParent();
            Need(back.GetParent()==upper&&palm.GetParent()==a.ForniCheckNativePalm&&a.Root.IsAncestorOf(palm)&&
                (a.ForniCheckBone<0?palm is not BoneAttachment3D:palm is BoneAttachment3D b&&b.BoneIdx==a.ForniCheckBone)&&
                doll.Position.IsEqualApprox(new(-.024f,-.067f,.003f)),"actual native spine, LEFT hand bone or classic joint");
            var lobes=all.Where(m=>m!=back&&m!=doll).ToArray();
            if(geometry)
            {
                int sum=MeshCheck(back,660)+MeshCheck(doll,1476);
                var backBox=back.GetAabb();var dollBox=doll.GetAabb();
                Need(backBox.Size.X>.47f&&backBox.Size.Y>.55f&&backBox.Size.Z>.19f&&
                    dollBox.Size.X>.27f&&dollBox.Size.Y>.46f&&dollBox.Size.Z>.13f,
                    "actual dimensional fitted central shell and complete small humanoid puppet");
                foreach(var lobe in lobes)
                {
                    var box=lobe.GetAabb();
                    Need(lobe.GetParent() is Node3D hinge&&hinge.GetParent()==upper&&
                        box.Size.X>(peak?1.55f:1.35f)&&box.Size.Y>.70f&&box.Size.Z>.30f,
                        "actual four broad volumetric back appendages not narrow generic spikes");
                    sum+=MeshCheck(lobe,612);
                }
                Need(sum==4584,"actual bounded six original meshes");
            }
            return (back,doll,palm,lobes);
        }
        static void CheckPose(Actor a,bool peak)
        {
            var p=FormParts(a,peak);
            var upper=a.Rig.UpperBodyPivot;
            foreach(var lobe in p.Lobes)
            {
                var joint=(Node3D)lobe.GetParent();
                bool left=lobe.Name.ToString().Contains("Left"),low=lobe.Name.ToString().EndsWith("Low");
                var expected=new Vector3((left?-1:1)*(low?.142f:.162f),low?.27f:.53f,.265f)*p.Back.Scale.X;
                Need(joint.Position.DistanceTo(expected)<.003f&&joint.GetParent()==upper&&
                    lobe.GlobalTransform.IsEqualApprox(joint.GlobalTransform*lobe.Transform),
                    "actual lobe roots remain joined to fitted back under pose and reveal");
            }
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            string file=ProjectSettings.GlobalizePath("user://fornicaras.json");
            File.WriteAllText(file,"{\"Route\":5,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            j=Journey.Load(file);int index=Array.FindIndex(j.Schools,s=>s.Name=="Pink Marionette");
            Need(index>=0&&j.ReleaseUnlocked&&j.SegundaEtapa&&j.Study(index)&&j.EquipTalent(Talent.None)&&j.Save(file),
                "actual existing Fornicaras progression");
            byte[] saved=File.ReadAllBytes(file);j=Journey.Load(file);
            var school=j.ActiveSchool!;
            Need(school.Title=="Fornicarás"&&school.Starter.Name=="Doll Stitch"&&school.Starter.Cost==15&&
                school.Starter.Range==12&&school.Finale.Name=="String Crush"&&school.Finale.Cost==22&&
                school.Finale.Range==14&&school.Finale.Spirit==5&&school.Play.AreaFor(11)==Area.Point&&
                school.Play.AreaFor(12)==Area.Cross,"original school title/actual art and area");
            string? baseHash=null,peakHash=null;int stages=0,pieces=0;
            foreach(bool female in new[]{false,true})foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var look=Look.Portrait(5,female).Style with{Build=build,Hair=8};
                var a=new Actor(this,5,"Fornicaras QA",look:look);
                try
                {
                    await Frames(); // native constructor skin-bake hand retire
                    var upper=a.Rig.UpperBodyPivot;var socket=a.Rig.WeaponSocket;
                    Node3D[] joints=[upper,socket,a.ForniCheckNativePalm,a.Rig.VisualRoot];
                    var savedChildren=joints.Select(n=>n.GetChildren().Select(x=>x.GetInstanceId()).ToHashSet()).ToArray();
                    var scales=joints.Select(n=>n.Scale).ToArray();
                    var rootScale=a.Root.Scale;var packed=look.Pack();bool visible=socket.Visible;
                    var sealedLayers=socket.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
                        .ToDictionary(m=>m,m=>m.Layers);
                    float t=0;
                    async Task Pose(bool moving=false,bool guard=false)
                    {a.Pose(t+=1/60f,1/60f,moving,guard);a.AdvanceRelease(1/60f);await Frames(1);}
                    foreach(bool peak in new[]{false,true})
                    {
                        var state=new ReleaseState();state.Land(true,false,false,false);
                        Need(state.Start(j)&&state.Remaining==12f,"actual ordinary release");
                        if(peak)Need(state.Advance(j)&&state.Segunda&&state.Remaining==12f,"existing game advanced form only");
                        var v=new ReleaseVisual(5,school.Motif,school.Pattern,(int)j.Aspect,index,Segunda:peak);
                        Need(v.At(0)==(peak?Manifestation.Segunda:Manifestation.Resurreccion)&&
                            ReleaseVisual.Read(5,v.Flags(.7f),out _)==v,"existing release identity/party flags");
                        a.WearRelease(v,0);await Frames();var hash=Weapon(a);
                        if(peak){peakHash??=hash;Need(peakHash==hash,"actual unchanged advanced held prop");}
                        else{baseHash??=hash;Need(baseHash==hash,"actual unchanged ordinary held prop");}
                        var old=Owned(a);Node3D? palm=null;
                        var manifest=a.RegaliaFx!.ForniCheckRoot;
                        if(baseline)Need(old.Length==0&&manifest.GetChildCount()==(peak?6:5),"actual old generic root coils/cape");
                        else
                        {
                            Need(manifest.GetChildCount()==(peak?2:1),"no old root cape/legs, actual spine-owned art");
                            var p=FormParts(a,peak,true);palm=p.Palm;
                            Need(p.Back.Scale.X<.01f&&!p.Doll.Visible,"existing gather clock no premature doll");
                        }
                        for(int f=0;f<60;f++)
                        {
                            await Pose();
                            if(!baseline)CheckPose(a,peak);
                        }
                        if(!baseline)
                        {
                            var p=FormParts(a,peak);
                            Need(p.Back.Visible&&p.Lobes.All(m=>m.IsVisibleInTree())&&Near(p.Back.Scale.X,1)&&!p.Doll.Visible,
                                "actual fully revealed organic four-lobe back, no idle doll");
                        }
                        a.LocalMotion=new(3,0,-2);var before=baseline?Vector3.Zero:FormParts(a,peak).Lobes[0].GlobalPosition;
                        for(int f=0;f<20;f++)
                        {
                            a.Root.Rotation=Vector3.Up*.05f*f;await Pose(true);
                            if(!baseline)CheckPose(a,peak);
                        }
                        if(!baseline)Need(before.DistanceTo(FormParts(a,peak).Lobes[0].GlobalPosition)>.05f,
                            "actual articulated back follows moving/turning torso");
                        a.LocalMotion=Vector3.Zero;a.InAir=true;a.VerticalSpeed=3;
                        for(int f=0;f<12;f++)await Pose();
                        a.InAir=false;a.VerticalSpeed=0;a.BeginStrike(3);
                        for(int f=0;f<24;f++)
                        {
                            await Pose();
                            if(!baseline)Need(!FormParts(a,peak).Doll.Visible,"ordinary sword basic cannot conjure puppet");
                        }
                        a.CancelStrike();a.Skill=(int)TechniqueShape.Shot;a.Swing=.34f;
                        for(int f=0;f<8;f++)await Pose();
                        if(!baseline)Need(!FormParts(a,peak).Doll.Visible,"ordinary core Shot stays left open palm");
                        a.CancelStrike();a.AdvanceRelease(0);a.RegaliaFx!.Change(.95f);await Frames();
                        if(!baseline)
                        {
                            Need(old.All(m=>!GodotObject.IsInstanceValid(m))&&!GodotObject.IsInstanceValid(palm),
                                "actual old lobe/doll owners retired on refit");
                            var p=FormParts(a,peak,true);palm=p.Palm;old=Owned(a);
                            Need(!p.Doll.Visible,"refit does not fake accepted cast");
                        }
                        Need(Weapon(a)==hash,"same real right-hand geometry after refit");
                        a.RegaliaFx!.Fold();a.AdvanceRelease(.42f);
                        if(!baseline)
                        {
                            var p=FormParts(a,peak);Need(p.Back.Scale.X<.15f&&!p.Doll.Visible,"actual fold clock");CheckPose(a,peak);
                        }
                        a.AdvanceRelease(.60f);await Frames();
                        Need(a.RegaliaFx==null&&old.All(m=>!GodotObject.IsInstanceValid(m))&&!GodotObject.IsInstanceValid(palm)&&
                            savedChildren.Select((set,i)=>set.SetEquals(joints[i].GetChildren().Select(n=>n.GetInstanceId()))).All(x=>x)&&
                            scales.SequenceEqual(joints.Select(n=>n.Scale))&&rootScale==a.Root.Scale&&
                            packed.SequenceEqual(look.Pack())&&socket.Visible==visible&&
                            sealedLayers.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Layers==p.Value),
                            "actual full owner/attachment/native rig and old weapon restoration");
                        stages++;pieces+=baseline?0:6;
                    }
                }
                finally{a.Root.QueueFree();await Frames();}
            }
            Need(stages==12&&(baseline||pieces==72)&&baseHash!=peakHash,"all six actual builds / two stages with distinct unchanged held props");
            GD.Print($"FORNICARAS RIGHT SHA base={baseHash} peak={peakHash} baseline={baseline}");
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
                Vector3 Inner(Vector3 a)=>Primary(a)+a.Cross(Vector3.Up)*1.6f;
                Vector3 Outside(Vector3 a)=>Primary(a)+a*2+a.Cross(Vector3.Up)*2;
                var axis=Enumerable.Range(0,16).Select(i=>Vector3.Forward.Rotated(Vector3.Up,i*Mathf.Tau/16))
                    .FirstOrDefault(a=>ClearTownPath(origin,Primary(a))&&ClearTownPath(origin,Inner(a))&&ClearTownPath(origin,Outside(a)));
                Need(axis!=Vector3.Zero,"actual legal open targets");
                var main=foes[2];var inner=foes[3];var excluded=foes[4];
                foreach(var f in new[]{main,inner,excluded})
                {
                    f.Hp=f.Max=hp;f.A.Root.Show();f.CastUntil=0;
                    Need(!f.Heavyweight&&!f.ContractElite&&!f.FieldGuard&&!Friendly(f)&&!Shielded(f),"actual ordinary enemy");
                }
                main.A.Pos=Primary(axis);inner.A.Pos=Inner(axis);excluded.A.Pos=Outside(axis);
                focus=main;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                release.Land(true,false,false,false);ActivateRelease();if(peak)ActivateRelease();
                Need(Released&&release.Segunda==peak&&release.Remaining==12f,"actual stage");
                player.AdvanceRelease(1);await Frames();
                Need(Weapon(player)==(peak?peakHash:baseHash),"actual unchanged held prop and actual owner after same-frame stage");
                if(!baseline)Need(!FormParts(player,peak).Doll.Visible,"actual release alone is not a doll cast");
                ClearSetup();focus=main;energy=0;recovery=0;CastTechnique(id);
                Need(main.Hp==hp&&recovery==0,"unaffordable actual cast blocked");
                if(!baseline)Need(!FormParts(player,peak).Doll.Visible,"no unauthorized doll");
                energy=70;var art=j.TechniqueFor(id);var area=school.Play.AreaFor(id);
                var admitted=area==Area.Point?new HashSet<Foe>():new HashSet<Foe>{inner};
                Need(SchoolSplash(area,origin,main,art.Range).SetEquals(admitted),"actual Point/Cross selected targets");
                int raw=j.Stats.Damage(art.Damage(j.Power),j.AttackStat(school.Stat,Released,release.Segunda));
                int expected=j.FactionStrike((int)art.Shape,raw,false);
                int collateral=admitted.Count==0?0:j.FactionStrike((int)art.Shape,SchoolPlay.Splash(area,art,raw,1),false);
                var clock=release.Remaining;CastTechnique(id);
                Need(hp-main.Hp==expected&&hp-inner.Hp==collateral&&excluded.Hp==hp&&
                    Near(energy,70-art.Cost+art.Spirit)&&Near(extraCooldowns[id],art.Cooldown)&&
                    Near(recovery,.28f)&&Near(release.Remaining,clock)&&Near(ward,art.Ward),
                    "actual original damage, resources, timing and no new control");
                float motion=0;Vector3 dollStart=default;
                if(!baseline)
                {
                    var p=FormParts(player,peak);Need(p.Doll.Visible&&p.Doll.IsVisibleInTree(),"actual named cast holds real left puppet");
                    dollStart=p.Doll.ToGlobal(new(0,.25f,0));
                }
                for(int f=0;f<8;f++)
                {
                    player.Pose(poseTime+=1/60f,1/60f,false);player.AdvanceRelease(1/60f);await Frames(1);
                    if(!baseline)
                    {
                        var p=FormParts(player,peak);CheckPose(player,peak);
                        Need(p.Doll.Visible&&p.Doll.GlobalTransform.IsEqualApprox(p.Palm.GlobalTransform*p.Doll.Transform),
                            "actual doll follows real posed left hand");
                        motion=Mathf.Max(motion,dollStart.DistanceTo(p.Doll.ToGlobal(new(0,.25f,0))));
                    }
                }
                if(!baseline)Need(motion>.08f,"actual visible named pose and moving attached doll");
                player.CancelStrike();player.AdvanceRelease(0);
                if(!baseline)Need(!FormParts(player,peak).Doll.Visible,"actual cancellation retires puppet visual");
                Need(Near(cap.Radius,.34f)&&Near(cap.Height,1.86f)&&body.GetChildren().OfType<CollisionShape3D>().Count()==1,
                    "actual original player collision only");
                await Wait(.9f);await Frames();
                GD.Print($"FORNICARAS ACTUAL id={id} peak={peak} damage={hp-main.Hp}/{hp-inner.Hp} SP={energy} dollMotion={motion:F3}");
                casts++;
            }
            Need(casts==4&&File.ReadAllBytes(file).SequenceEqual(saved),"actual original four casts / isolated save");
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            GD.Print($"FORNICARAS COMPLETE actual stages={stages} pieces={pieces} casts={casts} baseline={baseline}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
