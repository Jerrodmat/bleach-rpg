using Godot;
using System.IO;
using System.Security.Cryptography;

namespace Adventure;

// Test-only read-only exact native leg rendering inventory. No dependency
// on new candidate helper, so this compiles unchanged on the baseline.
internal sealed partial class Actor
{
    internal (Node3D Thigh,Node3D Knee,Node3D Foot) GamuzaCheckLeg(int i)=>(thighs[i],knees[i],feet[i]);
    internal MeshInstance3D[] GamuzaCheckOriginalLegs()
    {
        if(useSkeleton)
        {
            HashSet<int> legIds=limbs.SelectMany(l=>new[]{l.Thigh,l.Shin,l.Foot}).ToHashSet();
            return bones.GetChildren().OfType<MeshInstance3D>().Where(m=>
            {
                if(m.Mesh==null||m.Mesh.GetSurfaceCount()!=1)return false;
                using var data=m.Mesh.SurfaceGetArrays(0);
                if(data[(int)Mesh.ArrayType.Bones].VariantType!=Variant.Type.PackedInt32Array||
                    data[(int)Mesh.ArrayType.Weights].VariantType!=Variant.Type.PackedFloat32Array)return false;
                var ids=data[(int)Mesh.ArrayType.Bones].AsInt32Array();
                var weights=data[(int)Mesh.ArrayType.Weights].AsFloat32Array();
                var active=ids.Where((_,i)=>weights[i]>.0001f).ToArray();
                return active.Length>0&&active.All(id=>legIds.Contains(id));
            }).ToArray();
        }
        var found=new List<MeshInstance3D>();
        foreach(int i in new[]{0,1})foreach(var joint in new[]{thighs[i],knees[i],feet[i]})
        {
            if(joint is MeshInstance3D m)found.Add(m);
            found.AddRange(joint.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>());
        }
        return found.Distinct().ToArray();
    }
}

// The real ReleaseRegalia retains its actual owned weapon reference.
// Same-frame ordinary rewear can auto-name a newly added child while the
// old SpiritEdge waits for deferred deletion; its node path is not gameplay
// identity. This accessor is fixture-only and works unchanged on old source.
internal sealed partial class ReleaseRegalia
{
    internal Node3D GamuzaCheckHeld=>weapon;
}

public partial class GamuzaCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/gamuza-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Gamuza test");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckGamuza();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckGamuza()
    {
        bool baseline=OS.GetCmdlineUserArgs().Contains("--gamuza-old");
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        async Task Frames(int n=2){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Wait(float seconds)=>await ToSignal(GetTree().CreateTimer(seconds),SceneTreeTimer.SignalName.Timeout);
        static MeshInstance3D[] Owned(Actor a)=>a.Root.FindChildren("Canon_Gamuza_*","MeshInstance3D",true,false)
            .OfType<MeshInstance3D>().Where(m=>!m.IsQueuedForDeletion()).ToArray();
        static string Lance(Actor a,bool peak)
        {
            var hand=a.RegaliaFx?.GamuzaCheckHeld;
            Need(GodotObject.IsInstanceValid(hand)&&!hand!.IsQueuedForDeletion()&&
                hand.GetParent()==a.Rig.WeaponSocket&&hand.GetChildCount()==1&&
                hand.GetChild(0) is MeshInstance3D,"current actual release owns one held lance at real socket");
            var actualHand=hand!;
            var mesh=(MeshInstance3D)actualHand.GetChild(0);var faces=mesh.Mesh!.GetFaces();
            Need(faces.Length>100&&faces.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&
                mesh.GetAabb().Position.Y<-.80f&&mesh.GetAabb().End.Y>(peak?1.75f:1.49f),
                "actual existing double-ended lance unchanged");
            using var bytes=new MemoryStream();
            using(var writer=new BinaryWriter(bytes,System.Text.Encoding.UTF8,true))
            {foreach(var p in faces){writer.Write(p.X);writer.Write(p.Y);writer.Write(p.Z);}}
            return Convert.ToHexString(SHA256.HashData(bytes.ToArray()));
        }
        static int CheckedMesh(MeshInstance3D m,int count)
        {
            Need(m.Mesh!=null&&m.Mesh.GetSurfaceCount()==1&&m.VisibilityRangeEnd==48,
                "Actual bounded one-surface anatomy");
            var f=m.Mesh!.GetFaces();
            Need(f.Length==count&&f.All(p=>float.IsFinite(p.X+p.Y+p.Z)), "Actual authored mesh count");
            (Vector3,Vector3) Edge(Vector3 a,Vector3 b)
            {
                int c=a.X.CompareTo(b.X);if(c!=0)return c<0?(a,b):(b,a);
                c=a.Y.CompareTo(b.Y);if(c!=0)return c<0?(a,b):(b,a);
                return a.Z<=b.Z?(a,b):(b,a);
            }
            var edges=new Dictionary<(Vector3,Vector3),int>();
            for(int i=0;i<f.Length;i+=3)
            {
                var a=f[i];var b=f[i+1];var c=f[i+2];
                Need((b-a).Cross(c-a).LengthSquared()>1e-14f,"Degenerate form face");
                foreach(var e in new[]{Edge(a,b),Edge(b,c),Edge(c,a)})edges[e]=edges.GetValueOrDefault(e)+1;
            }
            Need(edges.Values.All(n=>n==2),"Actual closed anatomy volume, not ornamental planar spikes");
            return f.Length;
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            string file=ProjectSettings.GlobalizePath("user://gamuza.json");
            File.WriteAllText(file,"{\"Route\":5,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            j=Journey.Load(file);int index=Array.FindIndex(j.Schools,s=>s.Name=="Jade Lancer");
            Need(index>=0&&j.ResurreccionUnlocked&&j.SegundaEtapa&&j.Study(index)&&j.EquipTalent(Talent.None)&&j.Save(file),
                "actual earned Gamuza progression");
            byte[] saved=File.ReadAllBytes(file);j=Journey.Load(file);
            var school=j.ActiveSchool!;
            Need(school.Title=="Gamuza"&&school.Starter.Name=="Catch Light"&&school.Finale.Name=="Spiral Throw"&&
                school.Starter.Range==6&&school.Starter.Cost==16&&school.Starter.Ward==2&&
                school.Finale.Range==18&&school.Finale.Cost==24&&school.Play.AreaFor(11)==Area.Cross&&
                school.Play.AreaFor(12)==Area.Line,"original named skills, wards and footprints");
            string? baseHash=null,peakHash=null;
            int stages=0,pieces=0;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var look=Look.Portrait(5,female).Style with{Build=build,Hair=8};
                var a=new Actor(this,5,"Gamuza QA",look:look);
                try
                {
                    var upper=a.Rig.UpperBodyPivot;var visual=a.Rig.VisualRoot;
                    // BindSkeleton -> SkinHand builds two temporary palm/finger
                    // source hierarchies under VisualRoot, bakes their skinned
                    // replacements, then queues those original nodes for free.
                    // Verify that constructor teardown separately before taking
                    // the permanent rig ownership baseline; never exempt losses
                    // occurring during the tested release lifecycle.
                    var constructing=visual.GetChildren().Where(n=>n.IsQueuedForDeletion()).ToArray();
                    var persistent=visual.GetChildren().Where(n=>!n.IsQueuedForDeletion())
                        .Select(n=>n.GetInstanceId()).ToHashSet();
                    bool skeleton=visual.GetNodeOrNull<Skeleton3D>("DeformRig")!=null;
                    Need(constructing.Length==(skeleton?2:0)&&constructing.All(n=>n is Node3D&&n.GetChildCount()==7),
                        "actual native two palm source assemblies queued after skin bake, not lost release owners");
                    GD.Print($"GAMUZA constructor hand bake queued={constructing.Length} ids={string.Join(",",constructing.Select(n=>$"{n.Name}:{n.GetInstanceId()}"))}");
                    await Frames();
                    Need(constructing.All(n=>!GodotObject.IsInstanceValid(n))&&
                        persistent.SetEquals(visual.GetChildren().Select(n=>n.GetInstanceId())),
                        "actual deferred hand source retirement only; all permanent rig ownership unchanged");
                    var head=upper.GetNode<Node3D>("head_pivot");var socket=a.Rig.WeaponSocket;
                    var original=a.GamuzaCheckOriginalLegs().ToDictionary(m=>m,m=>(Layer:m.Layers,Shadow:m.CastShadow));
                    Need(original.Count>=6&&original.Any(p=>p.Value.Layer!=0),"actual native original leg renderer inventory");
                    var otherNative=visual.GetNodeOrNull<Skeleton3D>("DeformRig")?.GetChildren().OfType<MeshInstance3D>()
                        .Where(m=>!original.ContainsKey(m)).ToDictionary(m=>m,m=>m.Layers);
                    Node3D[] joints=[head,a.GamuzaCheckLeg(0).Thigh,a.GamuzaCheckLeg(0).Knee,a.GamuzaCheckLeg(0).Foot,
                        a.GamuzaCheckLeg(1).Thigh,a.GamuzaCheckLeg(1).Knee,a.GamuzaCheckLeg(1).Foot,visual,socket];
                    var children=joints.Select(n=>n.GetChildren().Select(m=>m.GetInstanceId()).ToHashSet()).ToArray();
                    var scales=joints.Select(n=>n.Scale).ToArray();var rootScale=a.Root.Scale;var packed=look.Pack();
                    bool oldVisible=socket.Visible;float t=0;
                    void CheckRestored(bool meshRetired)
                    {
                        bool ownerGone=a.RegaliaFx==null, rootRestored=rootScale==a.Root.Scale;
                        bool[] childOk=children.Select((set,i)=>set.SetEquals(joints[i].GetChildren().Select(n=>n.GetInstanceId()))).ToArray();
                        bool[] scaleOk=scales.Select((scale,i)=>scale==joints[i].Scale).ToArray();
                        bool layersOk=original.All(p=>p.Key.Layers==p.Value.Layer&&p.Key.CastShadow==p.Value.Shadow);
                        bool lookOk=look.Pack().SequenceEqual(packed), socketOk=oldVisible==socket.Visible;
                        GD.Print($"GAMUZA cleanup classic={OS.GetCmdlineUserArgs().Contains("--classic-models")} baseline={baseline} owner={ownerGone} retired={meshRetired} root={rootRestored} socket={socketOk} layers={layersOk} look={lookOk}");
                        for(int i=0;i<joints.Length;i++)
                        {
                            if(!childOk[i])
                            {
                                var ids=joints[i].GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                                GD.Print($"Cleanup child mismatch index={i} {joints[i].Name}: missing={string.Join(",",children[i].Except(ids))}, extra={string.Join(",",joints[i].GetChildren().Where(n=>!children[i].Contains(n.GetInstanceId())).Select(n=>n.Name.ToString()))}");
                            }
                            if(!scaleOk[i])GD.Print($"Cleanup scale mismatch index={i} {joints[i].Name}: before=({scales[i].X:G9},{scales[i].Y:G9},{scales[i].Z:G9}), after=({joints[i].Scale.X:G9},{joints[i].Scale.Y:G9},{joints[i].Scale.Z:G9}) delta={scales[i].DistanceTo(joints[i].Scale):G9}");
                        }
                        Need(ownerGone&&meshRetired,"actual Gamuza release owner/retired meshes");
                        Need(childOk.All(x=>x),"actual Gamuza exact original joint owner inventory");
                        Need(scaleOk.All(x=>x)&&rootRestored,"actual Gamuza unchanged native joint/root scales");
                        Need(socketOk&&layersOk&&lookOk,"actual Gamuza original socket visibility/leg layers/look restoration");
                    }
                    async Task Pose(bool moving=false,bool guard=false)
                    {a.AdvanceRelease(1/60f);a.Pose(t+=1/60f,1/60f,moving,guard);await Frames(1);}
                    foreach(bool peak in new[]{false,true})
                    {
                        var state=new ReleaseState();state.Land(true,false,false,false);
                        Need(state.Start(j)&&state.Remaining==12f,"actual original Resurreccion");
                        if(peak)Need(state.Advance(j)&&state.Segunda&&state.Remaining==12f,"actual original advanced release");
                        var v=new ReleaseVisual(5,school.Motif,school.Pattern,(int)j.Aspect,index,Segunda:state.Segunda);
                        Need(v.At(0)==(peak?Manifestation.Segunda:Manifestation.Resurreccion)&&
                            ReleaseVisual.Read(5,v.Flags(.7f),out _)==v,"original stage and network flags");
                        a.WearRelease(v,0);await Frames();
                        var hash=Lance(a,peak);
                        if(peak){peakHash??=hash;Need(peakHash==hash,"unchanged peak lance across builds");}
                        else {baseHash??=hash;Need(baseHash==hash,"unchanged ordinary lance across builds");}
                        var manifest=a.Root.GetNode<Node3D>("Manifestation");
                        if(baseline)
                        {
                            Need(Owned(a).Length==0&&manifest.GetChildCount()==(peak?5:4),
                                "Actual old disconnected leg ornaments/head, no connected quadruped body");
                            for(int f=0;f<60;f++)await Pose();
                            Need(manifest.GetChildren().OfType<MeshInstance3D>().Count(m=>
                                Mathf.Abs(m.Position.Y-1.33f)<.09f&&Mathf.Abs(m.Position.Z-.31f)<.02f)==2&&
                                original.All(p=>p.Key.Layers==p.Value.Layer),
                                "Actual old root coil spikes and humanoid bare legs");
                            // Replay the candidate's exact native IK/strike/guard/refit/fold
                            // path on old source too, for true baseline cleanup and scale parity.
                            a.LocalMotion=new(2,0,-3);for(int f=0;f<24;f++)await Pose(true);
                            a.LocalMotion=new(-2,0,1);for(int f=0;f<16;f++)await Pose(true);
                            a.LocalMotion=Vector3.Zero;a.InAir=true;a.VerticalSpeed=4;a.Root.Position+=Vector3.Up*.8f;
                            for(int f=0;f<20;f++)await Pose();
                            a.InAir=false;a.VerticalSpeed=0;a.BeginStrike(3);
                            for(int f=0;f<26;f++)await Pose();
                            a.CancelStrike();for(int f=0;f<10;f++)await Pose(guard:true);
                            a.RegaliaFx!.Change(.65f);await Frames();
                            a.RegaliaFx!.Fold();a.AdvanceRelease(.42f);a.AdvanceRelease(.60f);await Frames();
                            CheckRestored(Owned(a).Length==0);
                            stages++;continue;
                        }
                        var owned=Owned(a);var pivot=a.Root.FindChild("GamuzaConnectedPelvis",true,false) as Node3D;
                        Need(owned.Length==16&&pivot!=null&&pivot.GetParent()==visual&&
                            pivot.Scale.X<.01f&&manifest.GetChildCount()==(peak?2:1),
                            "actual gathered connected rear body, no old root spikes/horns");
                        MeshInstance3D Get(string suffix)=>owned.Single(m=>m.Name=="Canon_Gamuza_"+suffix);
                        int sum=CheckedMesh(Get("ConnectedBody"),1212)+CheckedMesh(Get("Tail"),288)+
                            CheckedMesh(Get("RamForehead"),276)+CheckedMesh(Get("RamHorns"),744);
                        var bodyBox=Get("ConnectedBody").GetAabb();
                        Need(Get("ConnectedBody").GetParent()==pivot&&Get("Tail").GetParent()==pivot&&
                            Get("ConnectedBody").Transform.Basis.Y.Normalized().Dot(Vector3.Back)>.99f&&
                            bodyBox.Size.X>.65f&&bodyBox.Size.Y>1.30f&&bodyBox.Size.Z>.55f,
                            "actual longitudinal connected equine chest/barrel/haunch volume");
                        Need(Get("RamForehead").GetParent()==head&&Get("RamHorns").GetParent()==head&&
                            Get("RamForehead").GetAabb().Position.Y>.12f&&Get("RamHorns").GetAabb().Size.X>.95f,
                            "actual curved ram head attachments, face and eyes remain uncovered");
                        var rearFeet=new Node3D[2];
                        for(int i=0;i<2;i++)
                        {
                            string s=i==0?"L":"R";var (thigh,knee,foot)=a.GamuzaCheckLeg(i);
                            var fUpper=Get("Front"+s+"Upper");var fShin=Get("Front"+s+"Shin");var fHoof=Get("Front"+s+"Hoof");
                            var hip=pivot!.GetNode<Node3D>("GamuzaRearHip_"+s);
                            var hock=hip.GetNode<Node3D>("GamuzaRearKnee_"+s);
                            var hoof=hock.GetNode<Node3D>("GamuzaRearFoot_"+s);rearFeet[i]=hoof;
                            var rUpper=Get("Rear"+s+"Upper");var rShin=Get("Rear"+s+"Shin");var rHoof=Get("Rear"+s+"Hoof");
                            Need(fUpper.GetParent()==thigh&&fShin.GetParent()==knee&&fHoof.GetParent()==foot&&
                                rUpper.GetParent()==hip&&rShin.GetParent()==hock&&rHoof.GetParent()==hoof,
                                "actual two native front legs and two articulated rear chains, not ornament spikes");
                            sum+=CheckedMesh(fUpper,516)+CheckedMesh(fShin,408)+CheckedMesh(fHoof,456)+
                                CheckedMesh(rUpper,408)+CheckedMesh(rShin,408)+CheckedMesh(rHoof,456);
                            Need(fHoof.GetAabb().Position.Y>=-.121f&&fHoof.GetAabb().End.Y>.03f,
                                "visual hoof sole doesn't change true planted leg height");
                        }
                        Need(sum==7824,"actual bounded original connected body/head/4 limbs");
                        for(int f=0;f<60;f++)await Pose();
                        Need(owned.All(m=>m.IsVisibleInTree())&&Near(pivot!.Scale.X,1)&&
                            original.All(p=>p.Key.Layers==0&&p.Key.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off)&&
                            (otherNative==null||otherNative.All(p=>p.Key.Layers==p.Value)),
                            "actual only native legs replaced; all body, face, arms, and original expression untouched");
                        var initial=rearFeet.Select(n=>visual.ToLocal(n.GlobalPosition)).ToArray();float[] motion=new float[2];
                        void CheckLegs()
                        {
                            var lf=a.GamuzaCheckLeg(0);var rt=a.GamuzaCheckLeg(1);
                            Need(pivot!.Position.DistanceTo((lf.Thigh.Position+rt.Thigh.Position)*.5f)<.003f,
                                "connected rump follows actual visual pelvis");
                            for(int i=0;i<2;i++)
                            {
                                var src=a.GamuzaCheckLeg(1-i);
                                var rear=rearFeet[i];var hock=(Node3D)rear.GetParent();var hip=(Node3D)hock.GetParent();
                                var pos=visual.ToLocal(rear.GlobalPosition);
                                Need(Mathf.Abs(pos.Y-src.Foot.Position.Y)<.005f&&
                                    Mathf.Abs(hock.Position.Length()-src.Thigh.Position.DistanceTo(src.Knee.Position))<.004f&&
                                    Mathf.Abs(rear.Position.Length()-src.Knee.Position.DistanceTo(src.Foot.Position))<.004f&&
                                    hip.GetParent()==pivot&&hip.Position.Z>.80f&&hip.Position.Z<.85f,
                                    "actual closed hind chain follows true diagonally mirrored grounded/air IK");
                                motion[i]=Mathf.Max(motion[i],initial[i].DistanceTo(pos));
                            }
                        }
                        CheckLegs();
                        a.LocalMotion=new(2,0,-3);for(int f=0;f<24;f++){await Pose(true);CheckLegs();}
                        a.LocalMotion=new(-2,0,1);for(int f=0;f<16;f++){await Pose(true);CheckLegs();}
                        a.LocalMotion=Vector3.Zero;a.InAir=true;a.VerticalSpeed=4;a.Root.Position+=Vector3.Up*.8f;
                        for(int f=0;f<20;f++){await Pose();CheckLegs();}
                        a.InAir=false;a.VerticalSpeed=0;a.BeginStrike(3);
                        for(int f=0;f<26;f++){await Pose();CheckLegs();}
                        a.CancelStrike();for(int f=0;f<10;f++){await Pose(guard:true);CheckLegs();}
                        Need(motion.All(m=>m>.1f)&&Lance(a,peak)==hash,"true mobile four-limb silhouette, existing lance preserved");
                        var oldPivot=pivot;var retired=owned;
                        a.RegaliaFx!.Change(.65f);await Frames();
                        var now=Owned(a);var newPivot=a.Root.FindChild("GamuzaConnectedPelvis",true,false);
                        Need(now.Length==16&&newPivot!=null&&retired.All(m=>!GodotObject.IsInstanceValid(m))&&
                            !GodotObject.IsInstanceValid(oldPivot),"Same frame rewear owns one real connected quadruped");
                        a.RegaliaFx!.Fold();a.AdvanceRelease(.42f);
                        Need(original.All(p=>p.Key.Layers==p.Value.Layer&&p.Key.CastShadow==p.Value.Shadow),
                            "original native leg surfaces restored while actual fold retreats");
                        a.AdvanceRelease(.60f);await Frames();
                        CheckRestored(now.All(m=>!GodotObject.IsInstanceValid(m))&&!GodotObject.IsInstanceValid(newPivot));
                        stages++;pieces+=16;
                    }
                }
                finally{a.Root.QueueFree();await Frames();}
            }
            Need(stages==12&&(baseline||pieces==192)&&baseHash!=peakHash,"all six builds, actual stages and distinct original weapons");
            GD.Print($"GAMUZA LANCE native SHA base={baseHash}, peak={peakHash}; baseline={baseline}");
            j.StartTestRun();wardrobe=Wardrobe.Starter(5);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;Build();SetupNetwork();await Frames(4);
            int casts=0;const int hp=100000;
            var capsule=body.GetChildren().OfType<CollisionShape3D>().Single();
            foreach(bool peak in new[]{false,true})foreach(int id in new[]{11,12})
            {
                var previousEdge=player.RegaliaFx?.GamuzaCheckHeld;
                release=new();EndRegalia();ResetFlow();ResetReiatsu();
                guard=false;ward=dodge=dash=recovery=0;time=20+casts*20;life=MaxLife;energy=100;saveAt=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes)
                {f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;f.Hp=0;f.A.Root.Hide();}
                body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                var origin=body.Position;float gap=id==11?3.2f:5f;
                Vector3 Primary(Vector3 a)=>origin+a*gap;
                Vector3 Inside(Vector3 a)=>id==11?Primary(a)+a.Cross(Vector3.Up)*1.6f:origin+a*9+a.Cross(Vector3.Up)*.60f;
                Vector3 Outside(Vector3 a)=>id==11?Primary(a)+a*2+a.Cross(Vector3.Up)*2:Primary(a)-a.Cross(Vector3.Up)*1.7f;
                var axis=Enumerable.Range(0,16).Select(i=>Vector3.Forward.Rotated(Vector3.Up,i*Mathf.Tau/16))
                    .FirstOrDefault(a=>ClearTownPath(origin,Primary(a))&&ClearTownPath(origin,Inside(a))&&ClearTownPath(origin,Outside(a)));
                Need(axis!=Vector3.Zero,"actual open Cross/Line field test");
                var main=foes[2];var inner=foes[3];var excluded=foes[4];
                foreach(var f in new[]{main,inner,excluded})
                {
                    f.Hp=f.Max=hp;f.A.Root.Show();f.CastUntil=0;
                    Need(!f.Heavyweight&&!f.ContractElite&&!f.FieldGuard&&!Friendly(f)&&!Shielded(f),"actual eligible ordinary foe");
                }
                main.A.Pos=Primary(axis);inner.A.Pos=Inside(axis);excluded.A.Pos=Outside(axis);
                focus=main;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                release.Land(true,false,false,false);ActivateRelease();
                var firstEdge=player.RegaliaFx?.GamuzaCheckHeld;
                Need(GodotObject.IsInstanceValid(firstEdge),"actual initial activation owns held lance");
                if(peak)ActivateRelease();
                Need(Released&&release.Segunda==peak,"actual Gamuza release stage");
                player.AdvanceRelease(1);await Frames();
                Need(!GodotObject.IsInstanceValid(previousEdge)&&
                    (peak?!GodotObject.IsInstanceValid(firstEdge):ReferenceEquals(firstEdge,player.RegaliaFx?.GamuzaCheckHeld)),
                    "actual same-frame reset/peak retires only prior weapons; current release owner remains");
                if(!baseline)Need(Owned(player).Length==16,"actual native player connected form");
                Need(capsule.Shape is CapsuleShape3D cap&&Near(cap.Radius,.34f)&&Near(cap.Height,1.86f)&&
                    body.GetChildren().OfType<CollisionShape3D>().Count()==1&&
                    Lance(player,peak)==(peak?peakHash:baseHash),"actual same collision and held lance");
                ClearSetup();focus=main;recovery=0;energy=70;
                var art=j.TechniqueFor(id);var area=school.Play.AreaFor(id);
                Need(SchoolSplash(area,origin,main,art.Range).SetEquals(new[]{inner}),"actual same Cross/Line admitted targets");
                int raw=j.Stats.Damage(art.Damage(j.Power),j.AttackStat(school.Stat,Released,release.Segunda));
                int expected=j.FactionStrike((int)art.Shape,raw,false);
                int splash=j.FactionStrike((int)art.Shape,SchoolPlay.Splash(area,art,raw,1),false);
                var clock=release.Remaining;CastTechnique(id);
                Need(hp-main.Hp==expected&&hp-inner.Hp==splash&&excluded.Hp==hp&&
                    Near(energy,70-art.Cost)&&Near(ward,art.Ward)&&Near(extraCooldowns[id],art.Cooldown)&&
                    Near(recovery,.28f)&&Near(release.Remaining,clock),"actual original damage, resources, ward, clock and stage");
                await Wait(.9f);await Frames();
                GD.Print($"GAMUZA ACTUAL id={id} peak={peak} damage={hp-main.Hp}/{hp-inner.Hp}, ward={ward:F1}");
                casts++;
            }
            Need(casts==4&&File.ReadAllBytes(file).SequenceEqual(saved),"all actual cast cases, original save intact");
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            GD.Print($"GAMUZA COMPLETE actual stages={stages} pieces={pieces} casts={casts} baseline={baseline}");GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
