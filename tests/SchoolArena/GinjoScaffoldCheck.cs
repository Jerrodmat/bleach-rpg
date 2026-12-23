using Godot;
using System.IO;
using System.Security.Cryptography;

namespace Adventure;

internal sealed partial class Actor
{
    // Independent native attachment verification, available unchanged in
    // old and new source. This test does not call the new production cue.
    internal Node3D GinjoCheckPalmParent=>useSkeleton?bones:elbows[1];
    internal int GinjoCheckHandBone=>useSkeleton?limbs[1].Hand:-1;
}
internal sealed partial class ReleaseRegalia
{
    internal Node3D GinjoCheckOldWeapon=>weapon;
}
public partial class GinjoScaffoldCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/ginjo-scaffold-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Ginjo scaffold test");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckGinjo();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}
public partial class Expedition
{
    protected async Task CheckGinjo()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("--ginjo-old");
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        async Task Frames(int n=2){for(int f=0;f<n;f++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Wait(float sec)=>await ToSignal(GetTree().CreateTimer(sec),SceneTreeTimer.SignalName.Timeout);
        static MeshInstance3D[] Owned(Actor a)=>a.Root.FindChildren("Canon_Ginjo_*","MeshInstance3D",true,false)
            .OfType<MeshInstance3D>().Where(m=>!m.IsQueuedForDeletion()).ToArray();
        static string Geometry(MeshInstance3D part,int raw)
        {
            Need(part.Mesh!=null&&part.Mesh.GetSurfaceCount()==1&&part.VisibilityRangeEnd==48&&
                part.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,EmissionEnabled:false},
                "actual one bounded original vertex-painted surface");
            var f=part.Mesh!.GetFaces();
            Need(f.Length==raw&&f.All(p=>float.IsFinite(p.X+p.Y+p.Z)),"actual bounded finite authored triangles");
            for(int i=0;i<f.Length;i+=3)
                Need((f[i+1]-f[i]).Cross(f[i+2]-f[i]).LengthSquared()>1e-14f,"Degenerate actual art face");
            using var b=new MemoryStream();
            using(var w=new BinaryWriter(b,System.Text.Encoding.UTF8,true))
                foreach(var p in f){w.Write(p.X);w.Write(p.Y);w.Write(p.Z);}
            return Convert.ToHexString(SHA256.HashData(b.ToArray()));
        }
        static (MeshInstance3D Pendant,MeshInstance3D Blade,Node3D Palm,string PendantHash,string BladeHash)
            FormParts(Actor a,bool merged,bool attuned)
        {
            var all=Owned(a);
            Need(all.Length==2&&all.Select(m=>m.GetInstanceId()).Distinct().Count()==2,"actual pendant plus true held blade only");
            var necklace=all.Single(m=>m.Name=="Canon_Ginjo_ChestPendant");
            var blade=all.Single(m=>m.Name=="Canon_Ginjo_Greatsword");
            var palm=(Node3D)blade.GetParent();
            var upper=a.Rig.UpperBodyPivot;
            Need(necklace.GetParent()==upper&&necklace.Position.Z<-.20f&&necklace.Position.Y>.44f&&
                palm.GetParent()==a.GinjoCheckPalmParent&&a.Root.IsAncestorOf(palm)&&
                (a.GinjoCheckHandBone<0?palm is not BoneAttachment3D:
                palm is BoneAttachment3D b&&b.BoneIdx==a.GinjoCheckHandBone)&&
                blade.Position.IsEqualApprox(new(.024f,-.062f,.003f))&&
                a.RegaliaFx!.GinjoCheckOldWeapon.GetChildCount()==0,
                "actual torso necklace and RIGHT hand native attachment rather than ghost generic socket");
            var box=blade.GetAabb();var jewel=necklace.GetAabb();
            Need(box.Size.Y>(merged?1.90f:1.75f)&&box.Size.X>(merged?.76f:.66f)&&
                box.Size.Z>.17f&&box.Size.Z<.25f&&jewel.Size.X<.24f&&jewel.Size.Y<.32f&&jewel.Size.Z>.05f,
                "actual massive connected broad cross-guard blade and compact dimensional necklace");
            return (necklace,blade,palm,Geometry(necklace,merged?972:840),
                Geometry(blade,(merged?2592:2112)+(attuned?60:0)));
        }
        static void OldParts(Actor a)
        {
            Need(Owned(a).Length==0&&a.RegaliaFx!.GinjoCheckOldWeapon.GetParent()==a.Rig.WeaponSocket&&
                a.RegaliaFx.GinjoCheckOldWeapon.GetChildCount()==1&&
                a.RegaliaFx.GinjoCheckOldWeapon.GetChild(0) is MeshInstance3D,
                "actual old generic one socket prop and no attached necklace");
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            string file=ProjectSettings.GlobalizePath("user://ginjo.json");
            File.WriteAllText(file,"{\"Route\":4,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            j=Journey.Load(file);
            string[] keys=["Cross Pendant","Empty Pendant"];
            int[] indices=keys.Select(k=>Array.FindIndex(j.Schools,s=>s.Name==k)).ToArray();
            Need(indices.All(i=>i>=0)&&j.ReleaseUnlocked&&j.Study(indices[0])&&j.EquipTalent(Talent.None)&&
                j.EquipKeepsake(Keepsake.Watch)&&j.Save(file),"actual authored Fullbringer progression, no artificial stage");
            byte[] saved=File.ReadAllBytes(file);j=Journey.Load(file);
            int stages=0,pieces=0;var pendantHashes=new HashSet<string>();var bladeHashes=new HashSet<string>();
            var per=new Dictionary<(bool,bool),(string,string)>();
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var look=Look.Portrait(4,female).Style with{Build=build,Hair=8};
                var a=new Actor(this,4,"Ginjo QA",look:look);
                try
                {
                    // Actual SkinHand source nodes are removed at end frame,
                    // before recording persistent ownership (Gamuza proof).
                    await Frames();
                    var upper=a.Rig.UpperBodyPivot;var socket=a.Rig.WeaponSocket;
                    Node3D[] nodes=[upper,socket,a.GinjoCheckPalmParent,a.Rig.VisualRoot];
                    var ids=nodes.Select(n=>n.GetChildren().Select(m=>m.GetInstanceId()).ToHashSet()).ToArray();
                    var scales=nodes.Select(n=>n.Scale).ToArray();var rootScale=a.Root.Scale;
                    bool oldVisible=socket.Visible;var packed=look.Pack();float t=0;
                    var layers=socket.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
                        .ToDictionary(m=>m,m=>m.Layers);
                    async Task Pose(bool moving=false,bool guard=false)
                    {a.Pose(t+=1/60f,1/60f,moving,guard);a.AdvanceRelease(1/60f);await Frames(1);}
                    foreach(bool merged in new[]{false,true})
                    foreach(bool attuned in new[]{false,true})
                    {
                        int index=indices[merged?1:0];Need(j.Study(index),"real school unlocked");
                        var school=j.ActiveSchool!;int progress=attuned?Journey.AttunementGoal:0;
                        var state=new ReleaseState();state.Land(true,false,false,false);
                        Need(state.Start(j)&&state.Remaining==12f&&!state.Advance(j),"only real Fullbring stage");
                        var v=new ReleaseVisual(4,school.Motif,school.Pattern,0,index,Progress:progress);
                        Need(v.At(0)==Manifestation.Fullbring&&ReleaseVisual.Read(4,v.Flags(.7f),out _)==v,
                            "actual existing save / party flags");
                        a.WearRelease(v,0);await Frames();
                        if(baseline)OldParts(a);
                        var initial=Owned(a);Node3D? palm=null;
                        if(!baseline)
                        {
                            var p=FormParts(a,merged,attuned);palm=p.Palm;
                            Need(p.Pendant.Scale.X<.01f&&!p.Blade.Visible,"existing gather, no premature sword");
                            if(per.TryGetValue((merged,attuned),out var pair))Need(pair==(p.PendantHash,p.BladeHash),"geometry varies by school/attunement, not build");
                            else per.Add((merged,attuned),(p.PendantHash,p.BladeHash));
                            pendantHashes.Add(p.PendantHash);bladeHashes.Add(p.BladeHash);
                        }
                        for(int f=0;f<60;f++)await Pose();
                        if(!baseline)
                        {
                            var p=FormParts(a,merged,attuned);
                            Need(p.Pendant.IsVisibleInTree()&&Near(p.Pendant.Scale.X,1)&&!p.Blade.Visible,
                                "persistent pendant only, ordinary release not a fake attack");
                        }
                        a.BeginStrike(3);
                        for(int f=0;f<26;f++)
                        {
                            a.Root.Rotation=Vector3.Up*.04f*f;a.LocalMotion=new(2,0,1);await Pose(true);
                            if(!baseline)
                            {
                                var p=FormParts(a,merged,attuned);
                                Need(p.Pendant.Visible&&!p.Blade.Visible&&
                                    p.Pendant.GlobalPosition.DistanceTo(upper.ToGlobal(p.Pendant.Position))<.002f,
                                    "ordinary realtime fist carries real necklace, not a phantom sword");
                            }
                        }
                        a.CancelStrike();a.LocalMotion=Vector3.Zero;
                        // Even an ordinary unrelated Shot pose must NOT
                        // show this weapon: only actual named admission does.
                        a.Skill=(int)TechniqueShape.Shot;a.Swing=.34f;a.InAir=true;
                        for(int f=0;f<8;f++)await Pose();
                        if(!baseline)Need(FormParts(a,merged,attuned).Pendant.Visible&&
                            !FormParts(a,merged,attuned).Blade.Visible,"core Shot cannot fabricate Ginjo named weapon");
                        a.CancelStrike();a.InAir=false;
                        a.RegaliaFx!.Change(.95f);await Frames();
                        if(!baseline)
                        {
                            Need(initial.All(m=>!GodotObject.IsInstanceValid(m))&&!GodotObject.IsInstanceValid(palm),
                                "same-frame rewear retires precise original art owners");
                            var p=FormParts(a,merged,attuned);
                            initial=Owned(a);palm=p.Palm;
                            Need(p.Pendant.Visible&&!p.Blade.Visible,"refit preserves idle identity");
                        }
                        a.RegaliaFx!.Fold();a.AdvanceRelease(.42f);
                        if(!baseline)Need(FormParts(a,merged,attuned).Pendant.Scale.X<.15f&&
                            !FormParts(a,merged,attuned).Blade.Visible,"existing fold hides sword and shrinks source");
                        a.AdvanceRelease(.6f);await Frames();
                        Need(a.RegaliaFx==null&&initial.All(m=>!GodotObject.IsInstanceValid(m))&&!GodotObject.IsInstanceValid(palm)&&
                            ids.Select((set,i)=>set.SetEquals(nodes[i].GetChildren().Select(n=>n.GetInstanceId()))).All(x=>x)&&
                            scales.SequenceEqual(nodes.Select(n=>n.Scale))&&rootScale==a.Root.Scale&&
                            look.Pack().SequenceEqual(packed)&&socket.Visible==oldVisible&&
                            layers.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Layers==p.Value),
                            "actual exact permanent owner, native layer, rig scale, socket, look and fold cleanup");
                        stages++;pieces+=baseline?0:2;
                    }
                }
                finally{a.Root.QueueFree();await Frames();}
            }
            Need(stages==24&&(baseline||pieces==48&&pendantHashes.Count==2&&bladeHashes.Count==4),
                "all actual six builds, both existing schools, two attunements and distinct geometry");
            j.StartTestRun();wardrobe=Wardrobe.Starter(4);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;Build();SetupNetwork();await Frames(4);
            int casts=0;const int hp=100000;float poseTime=0;var cap=(CapsuleShape3D)body.GetChildren().OfType<CollisionShape3D>().Single().Shape!;
            foreach(bool merged in new[]{false,true})foreach(int id in new[]{11,12})
            {
                Need(j.Study(indices[merged?1:0]),"actual chosen live school");
                var school=j.ActiveSchool!;var area=school.Play.AreaFor(id);
                var art=j.TechniqueFor(id);
                Need((school.Name,id,art.Name,art.Cost,art.Range,area) switch
                {
                    ("Cross Pendant",11,"Heavy Cross",18,5,Area.Line)=>true,
                    ("Cross Pendant",12,"Stolen Arc",24,15,Area.Fan)=>true,
                    ("Empty Pendant",11,"Split Cross",16,6,Area.Point)=>true,
                    ("Empty Pendant",12,"Spent Sun",25,6,Area.Ring)=>true,
                    _=>false
                },"original named schools/cost/area/range");
                release=new();EndRegalia();ResetFlow();ResetReiatsu();
                guard=false;ward=dodge=dash=recovery=0;time=20+casts*20;life=MaxLife;energy=100;saveAt=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes)
                {f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;f.Hp=0;f.A.Root.Hide();}
                body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                var origin=body.Position;const float gap=3.2f;
                Vector3 Primary(Vector3 a)=>origin+a*gap;
                Vector3 Inner(Vector3 a)=>origin+a*(area==Area.Ring?3:4.1f)+a.Cross(Vector3.Up)*(area==Area.Ring?1.2f:.6f);
                Vector3 Outside(Vector3 a)=>area==Area.Ring?origin+a*5.2f:origin+a*3f+a.Cross(Vector3.Up)*3;
                var axis=Enumerable.Range(0,16).Select(i=>Vector3.Forward.Rotated(Vector3.Up,i*Mathf.Tau/16))
                    .FirstOrDefault(a=>ClearTownPath(origin,Primary(a))&&ClearTownPath(origin,Inner(a))&&ClearTownPath(origin,Outside(a)));
                Need(axis!=Vector3.Zero,"actual open test field");
                var main=foes[2];var inner=foes[3];var excluded=foes[4];
                foreach(var f in new[]{main,inner,excluded})
                {
                    f.Hp=f.Max=hp;f.A.Root.Show();f.CastUntil=0;
                    Need(!f.Heavyweight&&!f.ContractElite&&!f.FieldGuard&&!Friendly(f)&&!Shielded(f),"actual ordinary hostile");
                }
                main.A.Pos=Primary(axis);inner.A.Pos=Inner(axis);excluded.A.Pos=Outside(axis);
                focus=main;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                release.Land(true,false,false,false);ActivateRelease();
                Need(Released&&release.Remaining==12f&&!release.Segunda,"actual existing Fullbring release");
                player.AdvanceRelease(1);await Frames();
                if(baseline)OldParts(player);
                else Need(FormParts(player,merged,false).Pendant.Visible&&!FormParts(player,merged,false).Blade.Visible,
                    "actual live player idle has pendant, not instant sword attack");
                ClearSetup();focus=main;energy=0;recovery=0;
                CastTechnique(id);
                Need(main.Hp==hp&&recovery==0,"actual unaffordable cast does not attack");
                if(!baseline)Need(!FormParts(player,merged,false).Blade.Visible,"blocked cast cannot reveal sword");
                energy=70;
                var expectedSet=area==Area.Point?new HashSet<Foe>():new HashSet<Foe>{inner};
                Need(SchoolSplash(area,origin,main,art.Range).SetEquals(expectedSet),"exact existing footprint including misses");
                int raw=j.Stats.Damage(art.Damage(j.Power),j.AttackStat(school.Stat,Released,release.Segunda));
                int expected=j.FactionStrike((int)art.Shape,raw,false);
                int splash=expectedSet.Count==0?0:j.FactionStrike((int)art.Shape,
                    SchoolPlay.Splash(area,art,raw,1),false);
                var clock=release.Remaining;CastTechnique(id);
                Need(hp-main.Hp==expected&&hp-inner.Hp==splash&&excluded.Hp==hp&&
                    Near(energy,70-art.Cost+art.Spirit)&&Near(ward,art.Ward)&&
                    Near(extraCooldowns[id],art.Cooldown)&&Near(recovery,.28f)&&Near(release.Remaining,clock),
                    "actual original primary/secondary/life/SP/ward/cooldown/clock");
                Vector3 initialTip=default;float sweep=0;
                if(!baseline)
                {
                    var p=FormParts(player,merged,false);
                    Need(p.Blade.IsVisibleInTree()&&!p.Pendant.Visible,"actual named admission exchanges source pendant for true held blade");
                    initialTip=p.Blade.ToGlobal(Vector3.Up*p.Blade.GetAabb().End.Y);
                }
                for(int f=0;f<8;f++)
                {
                    player.Pose(poseTime+=1/60f,1/60f,false);player.AdvanceRelease(1/60f);await Frames(1);
                    if(!baseline)
                    {
                        var p=FormParts(player,merged,false);
                        Need(p.Blade.Visible&&!p.Pendant.Visible&&p.Blade.GlobalTransform.IsEqualApprox(p.Palm.GlobalTransform*p.Blade.Transform),
                            "actual named active pose follows real posed hand, no detached projectile sword");
                        sweep=Mathf.Max(sweep,initialTip.DistanceTo(p.Blade.ToGlobal(Vector3.Up*p.Blade.GetAabb().End.Y)));
                    }
                }
                if(!baseline)Need(sweep>.20f,"real dramatic named blade arc, not still prop");
                player.CancelStrike();player.AdvanceRelease(0);
                if(!baseline)Need(FormParts(player,merged,false).Pendant.Visible&&!FormParts(player,merged,false).Blade.Visible,
                    "cancel returns source, no lingering sword/basic damage implication");
                Need(Near(cap.Radius,.34f)&&Near(cap.Height,1.86f)&&body.GetChildren().OfType<CollisionShape3D>().Count()==1,
                    "same actual capsule collision, no new hitbox");
                await Wait(.9f);await Frames();
                GD.Print($"GINJO ACTUAL {school.Name} art={id} hit={hp-main.Hp}/{hp-inner.Hp} cost={art.Cost} SP={energy}, sweep={sweep:F3}");
                casts++;
            }
            Need(casts==4&&File.ReadAllBytes(file).SequenceEqual(saved),"all original actual world casts and save unchanged");
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            GD.Print($"GINJO COMPLETE native stages={stages} pieces={pieces} casts={casts} baseline={baseline}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
