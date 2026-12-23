using Godot;
using System.IO;
using System.Security.Cryptography;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Test the actual live owner, including same-frame release advancement.
    internal Node3D TatarCheckWeapon=>weapon;
    internal Node3D TatarCheckRoot=>root;
}
public partial class TatarforasCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/tatarforas-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Tatar Foras test");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckTatarforas();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}
public partial class Expedition
{
    protected async Task CheckTatarforas()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("--tatar-old");
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        async Task Frames(int n=2){for(int f=0;f<n;f++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Wait(float sec)=>await ToSignal(GetTree().CreateTimer(sec),SceneTreeTimer.SignalName.Timeout);
        static MeshInstance3D[] Owned(Actor a)=>a.Root.FindChildren("Canon_Tatarforas_*","MeshInstance3D",true,false)
            .OfType<MeshInstance3D>().Where(m=>!m.IsQueuedForDeletion()).ToArray();
        static string Hash(MeshInstance3D mesh)
        {
            using var b=new MemoryStream();
            using(var w=new BinaryWriter(b,System.Text.Encoding.UTF8,true))
                foreach(var p in mesh.Mesh!.GetFaces()){w.Write(p.X);w.Write(p.Y);w.Write(p.Z);}
            return Convert.ToHexString(SHA256.HashData(b.ToArray()));
        }
        static string Bow(Actor a)
        {
            var weapon=a.RegaliaFx!.TatarCheckWeapon;
            var parts=weapon.GetChildren().OfType<MeshInstance3D>().Where(m=>!m.IsQueuedForDeletion()).ToArray();
            Need(weapon.GetParent()==a.Rig.WeaponSocket&&parts.Length==1,"Actual same live one-mesh fear bow owner");
            return Hash(parts[0]);
        }
        static void CheckBow(Actor a,MeshInstance3D[] strings)
        {
            var socket=a.Rig.WeaponSocket;
            float scale=a.RegaliaFx!.BowScale;
            if(scale<.20f)return;
            bool End(MeshInstance3D s,Vector3 target)
            {
                var tr=s.GlobalTransform;return(tr.Origin+tr.Basis.Y*.5f).DistanceTo(target)<.005f||
                    (tr.Origin-tr.Basis.Y*.5f).DistanceTo(target)<.005f;
            }
            Need(strings.Length==2&&strings.All(s=>s.Visible)&&
                strings.Any(s=>End(s,socket.ToGlobal(new Vector3(0,-.816f,.118f)*scale)))&&
                strings.Any(s=>End(s,socket.ToGlobal(new Vector3(0,.816f,.118f)*scale))),
                "Original animated bow nock parity");
        }
        static float FrontAt(Vector3[] faces,Vector2 p)
        {
            float front=1000;
            for(int i=0;i<faces.Length;i+=3)
            {
                var a=new Vector2(faces[i].X,faces[i].Y);var b=new Vector2(faces[i+1].X,faces[i+1].Y);
                var c=new Vector2(faces[i+2].X,faces[i+2].Y);float d=(b-a).Cross(c-a);
                if(Mathf.Abs(d)<1e-10f)continue;
                float u=(p-a).Cross(c-a)/d,v=(b-a).Cross(p-a)/d;
                if(u>=-.00001f&&v>=-.00001f&&u+v<=1.00001f)
                    front=Mathf.Min(front,faces[i].Z+u*(faces[i+1].Z-faces[i].Z)+v*(faces[i+2].Z-faces[i].Z));
            }
            return front;
        }
        static MeshInstance3D[] FormParts(Actor a)
        {
            var parts=Owned(a);var upper=a.Rig.UpperBodyPivot;
            var head=upper.GetNode<Node3D>("head_pivot");
            string[] names=["Canon_Tatarforas_DeathMask","Canon_Tatarforas_Mantle","Canon_Tatarforas_LeftBriar","Canon_Tatarforas_RightBriar"];
            Need(parts.Length==4&&parts.Select(m=>m.GetInstanceId()).Distinct().Count()==4,"Actual four distinct fitted fear parts");
            var exact=names.Select(n=>parts.Single(m=>m.Name==n)).ToArray();
            int[] budgets=[12540,3876,1020,1020];
            for(int i=0;i<4;i++)
            {
                var m=exact[i];var f=m.Mesh!.GetFaces();
                Need(m.GetParent()==(i==0?head:upper)&&m.Mesh.GetSurfaceCount()==1&&f.Length==budgets[i]&&
                    m.VisibilityRangeEnd==48&&m.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,EmissionEnabled:false}&&
                    f.All(v=>float.IsFinite(v.X+v.Y+v.Z)),"Bounded actual original " + m.Name+" count="+f.Length);
                for(int k=0;k<f.Length;k+=3)
                    Need((f[k+1]-f[k]).Cross(f[k+2]-f[k]).LengthSquared()>1e-14f,"Actual nondegenerate fitted fear face");
            }
            var mask=exact[0].GetAabb();var cloak=exact[1].GetAabb();var ff=exact[0].Mesh!.GetFaces();
            Need(mask.Size.X>.68f&&mask.Size.Y>.99f&&mask.Size.Z>.48f&&mask.End.Y>.49f&&
                cloak.Size.Y>1.15f&&cloak.Size.Z>.49f&&
                exact[2].GetAabb().Size.X>.95f&&exact[3].GetAabb().Size.X>.95f&&
                exact[2].GetAabb().Size.Y>.70f&&exact[3].GetAabb().Size.Y>.70f,
                "Actual different connected face, long mantle and dimensional thorn silhouette");
            foreach(int side in new[]{-1,1})
            {
                float eye=FrontAt(ff,new(side*.087f,.005f));
                float rim=FrontAt(ff,new(side*.136f,.0094f));
                Need(eye>-.193f&&eye<-.145f&&rim<-.205f&&eye-rim>.038f,
                    $"True recessed orbit rather than flat eye overlay eye={eye:F4} rim={rim:F4}");
            }
            return exact;
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            string file=ProjectSettings.GlobalizePath("user://tatarforas.json");
            File.WriteAllText(file,"{\"Route\":2,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Realm\":1,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            j=Journey.Load(file);
            int index=Array.FindIndex(j.Schools,s=>s.Name=="Dread Briar");
            Need(index>=0&&j.ReleaseUnlocked&&j.FinalFormUnlocked&&j.VollstandigUnlocked&&j.Study(index)&&
                j.EquipTalent(Talent.None)&&j.Save(file),"Actual existing earned Fear school study");
            byte[] saved=File.ReadAllBytes(file);j=Journey.Load(file);var school=j.ActiveSchool!;
            Need(school.Name=="Dread Briar"&&school.Title=="The Fear"&&j.TechniqueName(11)=="Panic Thorn"&&
                j.TechniqueName(12)=="Terror Bloom","Actual existing named school");
            var bows=new Dictionary<int,string>();var artHashes=new HashSet<string>();
            int rigs=0,formed=0,pieces=0,nocks=0;float motion=5;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var look=Look.Portrait(2,female).Style with{Build=build,Hair=3};
                var a=new Actor(this,2,"Tatar Foras QA",look:look);
                try
                {
                    await Frames(); // hand-skin temporary source nodes have retired
                    var upper=a.Rig.UpperBodyPivot;var head=upper.GetNode<Node3D>("head_pivot");var socket=a.Rig.WeaponSocket;
                    Node3D[] nodes=[head,upper,socket,a.Rig.VisualRoot];
                    var ids=nodes.Select(n=>n.GetChildren().Select(m=>m.GetInstanceId()).ToHashSet()).ToArray();
                    var scales=nodes.Select(n=>n.Scale).ToArray();var rootScale=a.Root.Scale;
                    var oldHead=a.BarraganHeadSources().Select(n=>(Node:n,Shown:n.Visible)).ToArray();
                    var strings=socket.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().Where(a.BowString).ToArray();
                    bool oldSocket=socket.Visible;var packed=look.Pack();
                    float t=0;
                    async Task Pose(bool moving=false,bool guard=false)
                    {a.AdvanceRelease(1/60f);a.Pose(t+=1/60f,1/60f,moving,guard);await Frames(1);}
                    bool Restored()=>oldHead.All(p=>GodotObject.IsInstanceValid(p.Node)&&p.Node.Visible==p.Shown);
                    bool Hidden()=>oldHead.All(p=>GodotObject.IsInstanceValid(p.Node)&&!p.Node.Visible);
                    void ExactCleanup()=>Need(Owned(a).Length==0&&Restored()&&
                        ids.Select((set,i)=>set.SetEquals(nodes[i].GetChildren().Select(n=>n.GetInstanceId()))).All(x=>x)&&
                        scales.SequenceEqual(nodes.Select(n=>n.Scale))&&a.Root.Scale==rootScale&&socket.Visible==oldSocket&&
                        look.Pack().SequenceEqual(packed),"Exact original head/hair, owner, look, scales and socket cleanup");
                    foreach(int stage in new[]{0,1,2})
                    {
                        var state=new ReleaseState();state.Land(true,false,false,false);Need(state.Start(j),"Actual first release");
                        for(int i=0;i<stage;i++)Need(state.Advance(j),"Actual earned existing V gate");
                        Need(state.Remaining==12f,"Original clock");
                        var v=new ReleaseVisual(2,school.Motif,school.Pattern,0,index,FinalForm:state.FinalForm,Vollstandig:state.Vollstandig);
                        Need(ReleaseVisual.Read(2,v.Flags(.7f),out _)==v,"Actual unchanged party flags");
                        a.WearRelease(v,0);await Frames();
                        string bow=Bow(a);
                        if(bows.TryGetValue(stage,out var prev))Need(bow==prev,"Same actual bow geometry across all six rigs");
                        else bows.Add(stage,bow);
                        bool transformed=stage==2&&!baseline;
                        MeshInstance3D[] initial=Owned(a);
                        if(transformed)
                            Need(initial.Length==4&&initial.Count(m=>!m.Visible)==1&&Restored(),"No premature face substitution gathering");
                        else Need(initial.Length==0&&Restored(),"Unchanged pre-Vollstandig / old shape");
                        for(int i=0;i<60;i++)await Pose();
                        CheckBow(a,strings);nocks++;
                        if(!transformed)
                        {
                            Need(Owned(a).Length==0&&Restored(),"No early invented transformation");
                            int dress=a.RegaliaFx!.TatarCheckRoot.GetChildren().OfType<MeshInstance3D>().Count(m=>!m.IsQueuedForDeletion());
                            Need(dress==(stage==2?4:2),"Actual old generic badge/wing/crown body geometry count "+dress);
                            a.ClearRelease();await Frames();ExactCleanup();rigs++;continue;
                        }
                        var parts=FormParts(a);Need(parts.All(m=>m.IsVisibleInTree()&&Near(m.Scale.X,1))&&Hidden(),
                            "Visible actual fully revealed fitted form and exact hidden old visuals");
                        Need(a.RegaliaFx!.TatarCheckRoot.GetChildren().OfType<MeshInstance3D>().Count(m=>!m.IsQueuedForDeletion())==1,
                            "No old duplicate generic wings/crown behind genuine form");
                        foreach(var p in parts)artHashes.Add(Hash(p));
                        var leftRot=parts[2].Rotation;float shift=0;
                        for(int n=0;n<70;n++)
                        {
                            a.Root.Position=new(.04f*n,.07f*Mathf.Sin(n*.2f),-.03f*n);a.Root.Rotation=Vector3.Up*n*.018f;
                            a.LocalMotion=new(2,0,-3);a.InAir=n>46&&n<60;a.VerticalSpeed=a.InAir?2:0;
                            if(n==24)a.BeginStrike(3);
                            await Pose(true,n>60);CheckBow(a,strings);nocks++;
                            Need(a.Root.Scale==rootScale&&scales.SequenceEqual(nodes.Select(n=>n.Scale))&&
                                Hidden()&&Bow(a)==bow,"No physics/rig scale, hidden-face flicker or bow geometry drift");
                            foreach(var p in parts)
                                Need(p.GlobalTransform.IsEqualApprox(((Node3D)p.GetParent()).GlobalTransform*p.Transform),
                                    "Actual fitted geometry drifted from real rig");
                            shift=Mathf.Max(shift,leftRot.DistanceTo(parts[2].Rotation));
                        }
                        Need(shift>.025f,"Subtle genuine attached briar articulation");motion=Mathf.Min(motion,shift);
                        a.CancelStrike();a.RegaliaFx!.Change(.95f);await Frames();
                        var replacement=FormParts(a);
                        Need(initial.All(m=>!GodotObject.IsInstanceValid(m))&&replacement.All(m=>m.IsVisibleInTree())&&Hidden()&&Bow(a)==bow,
                            "Actual resculpt exact retirement and preserved fitted appearance");
                        a.RegaliaFx.Fold();a.AdvanceRelease(.42f);
                        Need(!replacement[0].Visible&&Restored(),"Existing fold restores original face before removing disposable root");
                        a.AdvanceRelease(.6f);await Frames();
                        Need(a.RegaliaFx==null&&replacement.All(m=>!GodotObject.IsInstanceValid(m)),
                            "Actual old/new art generations retired");
                        ExactCleanup();rigs++;formed++;pieces+=4;
                    }
                }
                finally{a.Root.QueueFree();await Frames();}
            }
            Need(rigs==18&&bows.Count==3&&(baseline||formed==6&&pieces==24&&artHashes.Count==4&&nocks>420),
                "All 18 actual build/stage rigs, 6 true Vollstandig and four distinct meshes");
            foreach(var (stage,hash) in bows)GD.Print($"TATAR BOW stage={stage} SHA={hash}");
            GD.Print($"TATAR RIGS baseline={baseline} stages={rigs} full={formed} parts={pieces} nocks={nocks} motion={motion:F3}");

            j.StartTestRun();wardrobe=Wardrobe.Starter(2);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;Build();SetupNetwork();await Frames(4);
            int casts=0;const int hp=100000;float poseTime=0;
            var cap=(CapsuleShape3D)body.GetChildren().OfType<CollisionShape3D>().Single().Shape!;
            foreach(int stage in new[]{0,1,2})foreach(int id in new[]{11,12})
            {
                var art=j.TechniqueFor(id);var area=school.Play.AreaFor(id);
                Need((id,art.Name,art.Cost,art.Range,area) switch
                {
                    (11,"Panic Thorn",14,18,Area.Line)=>true,
                    (12,"Terror Bloom",23,17,Area.Fork)=>true,
                    _=>false
                },"Actual existing Fear profile " + art);
                release=new();EndRegalia();ResetFlow();ResetReiatsu();
                guard=false;ward=dodge=dash=recovery=0;time=20+casts*20;life=MaxLife;energy=100;saveAt=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes)
                {f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;f.Hp=0;f.A.Root.Hide();}
                body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                var origin=body.Position;
                Vector3 Primary(Vector3 a)=>origin+a*8f;
                Vector3 Inner(Vector3 a)=>origin+a*9f+a.Cross(Vector3.Up)*(id==11?.42f:2f);
                Vector3 Outside(Vector3 a)=>origin+a*8f+a.Cross(Vector3.Up)*(id==11?3f:6.2f);
                var axis=Enumerable.Range(0,16).Select(i=>Vector3.Forward.Rotated(Vector3.Up,i*Mathf.Tau/16))
                    .FirstOrDefault(a=>ClearTownPath(origin,Primary(a))&&ClearTownPath(origin,Inner(a))&&
                        ClearTownPath(origin,Outside(a))&&ClearTownPath(Primary(a),Inner(a)));
                Need(axis!=Vector3.Zero,"Actual open real field");
                var main=foes[2];var inner=foes[3];var excluded=foes[4];
                foreach(var f in new[]{main,inner,excluded})
                {
                    f.Hp=f.Max=hp;f.A.Root.Show();f.CastUntil=0;
                    Need(!f.Heavyweight&&!f.ContractElite&&!f.FieldGuard&&!Friendly(f)&&!Shielded(f),"Actual ordinary hostile");
                }
                main.A.Pos=Primary(axis);inner.A.Pos=Inner(axis);excluded.A.Pos=Outside(axis);
                focus=main;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                await Frames();
                release.Land(true,false,false,false);ActivateRelease();
                for(int n=0;n<stage;n++)ActivateRelease();
                Need(Released&&release.FinalForm==(stage==1)&&release.Vollstandig==(stage==2)&&
                    release.Remaining==12f,"Actual earned live V progression");
                player.AdvanceRelease(1);await Frames();
                string actualBow=Bow(player);Need(actualBow==bows[stage],"Actual live bow identical to selected prior native stage");
                bool transformed=stage==2&&!baseline;
                if(transformed)Need(FormParts(player).All(m=>m.IsVisibleInTree()),"Actual live true form");
                else Need(Owned(player).Length==0,"No premature live form");
                ClearSetup();focus=main;energy=70;recovery=0;
                Need(SchoolSplash(area,origin,main,art.Range).SetEquals(new[]{inner}),"Exact original Line/Fork accepted set and miss");
                int raw=j.Stats.Damage(art.Damage(j.Power),j.AttackStat(school.Stat,Released,release.Segunda));
                if(release.FinalForm)raw+=raw/5;
                if(release.Vollstandig)raw+=raw*3/10;
                int expected=j.FactionStrike((int)art.Shape,raw,false);
                int splash=j.FactionStrike((int)art.Shape,SchoolPlay.Splash(area,art,raw,1),false);
                var clock=release.Remaining;CastTechnique(id);
                Need(hp-main.Hp==expected&&hp-inner.Hp==splash&&excluded.Hp==hp&&
                    Near(energy,70-art.Cost+art.Spirit)&&Near(life,MaxLife)&&Near(ward,art.Ward)&&
                    Near(extraCooldowns[id],art.Cooldown)&&Near(recovery,.28f)&&Near(release.Remaining,clock),
                    $"Actual original primary/secondary/life/SP/ward/cooldown/clock {hp-main.Hp}/{expected} {hp-inner.Hp}/{splash}");
                var liveParts=Owned(player);
                for(int n=0;n<8;n++)
                {
                    player.Pose(poseTime+=1/60f,1/60f,false);player.AdvanceRelease(1/60f);await Frames(1);
                    Need(Bow(player)==actualBow&&Owned(player).Select(m=>m.GetInstanceId()).ToHashSet().SetEquals(
                        liveParts.Select(m=>m.GetInstanceId()))&&liveParts.All(m=>m.Visible),
                        "Actual admitted cast retains exact live form and named bow");
                }
                player.CancelStrike();
                Need(Near(cap.Radius,.34f)&&Near(cap.Height,1.86f)&&body.GetChildren().OfType<CollisionShape3D>().Count()==1,
                    "Original actual capsule; no invented hitboxes");
                player.ClearRelease();await Frames();
                Need(liveParts.All(m=>!GodotObject.IsInstanceValid(m)),"Actual live visual cleanup");
                await Wait(.9f);await Frames();
                GD.Print($"TATAR ACTUAL stage={stage} art={id} hit={hp-main.Hp}/{hp-inner.Hp}/0 SP={energy:F2} bow={actualBow}");
                casts++;
            }
            Need(casts==6&&File.ReadAllBytes(file).SequenceEqual(saved),"All real world casts and original saved profile unchanged");
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            GD.Print($"TATAR COMPLETE native stages={rigs} pieces={pieces} casts={casts} baseline={baseline}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
