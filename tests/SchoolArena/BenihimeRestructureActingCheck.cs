using Godot;
using System.IO;
using System.Buffers.Binary;
using System.Reflection;
using System.Security.Cryptography;

namespace Adventure;

public partial class BenihimeRestructureActingCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/benihime-restructure-acting-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Benihime restructure audio test.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckBenihimeRestructureActing();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckBenihimeRestructureActing()
    {
        const int hp=100000;const float dt=1f/60f;
        bool baseline=OS.GetCmdlineUserArgs().Contains("audio-baseline");
        bool candidate=OS.GetCmdlineUserArgs().Contains("benihime-restructure-acting");
        Action? inspectPose=null;
        object? GestureField(string name)=>player.RegaliaFx is {} owner?
            typeof(ReleaseRegalia).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic)?.GetValue(owner):null;
        bool GestureActive()=>GestureField("benihimeGestureActive") is true;
        bool Gate(School school)=>typeof(Expedition).GetMethod("BenihimeRestructureActingActive",BindingFlags.Instance|BindingFlags.NonPublic)
            ?.Invoke(this,[12,school]) is true;
        const string oldPeak="6da3bfdaa258fcffddda6aa68b1cba8c2c4277e78eebea968506493d63cf679f";
        const string newPeak="4588fd4ae20c3f0a29a9f3145e0724f2ffb39b4cc634e9410760324a0dd8cafc";
        const string oldShikai="005bbd6ec560239c029e1ab6f13c76bbbfad0ce20ba0724d0d9e6fe612613229";
        int exitCode=0;
        static void Need(bool ok,string label){if(!ok)throw new InvalidOperationException(label);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        static string Sha(byte[] pcm)=>Convert.ToHexString(SHA256.HashData(pcm)).ToLowerInvariant();
        static int Sample(byte[] pcm,int i)=>BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(2*i,2));
        AudioStreamPlayer[] Pool()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in Pool()){p.Stop();p.Stream=null;}}
        void Silent(string label)=>Need(Pool().All(p=>p.Stream==null),"No new audio "+label);
        AudioStreamWav Hear(string expected,float db,string label)
        {
            var pool=Pool();var owners=pool.Where(p=>p.Stream!=null).ToArray();
            Need(pool.Length==8&&owners.Length==1,"One actual authoritative owner "+label+" count="+owners.Length);
            var owner=owners.Single();var wav=owner.Stream as AudioStreamWav;
            Need(wav!=null&&wav.MixRate==44100&&!wav.Stereo&&wav.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                Sha(wav.Data)==expected&&Near(owner.VolumeDb,db)&&Near(owner.PitchScale,1),
                "Exact PCM and original mix "+label+" observed="+(wav==null?"none":Sha(wav.Data)));
            return wav!;
        }
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Step(int n)
        {
            for(int i=0;i<n;i++)
            {
                await Frames(1);time+=dt;recovery=Mathf.Max(0,recovery-dt);
                ward=Mathf.Max(0,ward-dt);TickRelease(dt);TickBenihimeWard();inspectPose?.Invoke();
                for(int id=0;id<cooldown.Length;id++)cooldown[id]=Mathf.Max(0,cooldown[id]-dt);
                for(int id=5;id<extraCooldowns.Length;id++)extraCooldowns[id]=Mathf.Max(0,extraCooldowns[id]-dt);
                body.Velocity=Vector3.Down*2;body.MoveAndSlide();player.Pose(time,dt,false);
            }
        }
        Journey Profile()
        {
            string file=ProjectSettings.GlobalizePath("user://benihime-restructure-acting.json");
            File.WriteAllText(file,"""
                {"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,
                 "SurveyRank":2,"Remembered":7,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true,"BellflowerRank":3}
                """);
            var s=Journey.Load(file);s.StartTestRun();
            int i=Array.FindIndex(s.Schools,x=>x.Name=="Red Loom");
            Need(i>=0&&s.Study(i)&&s.ShikaiUnlocked&&s.BankaiUnlocked&&!s.OpeningActive&&s.EquipTalent(Talent.None)&&
                s.PatrolIdentity.Side==Banner.None,"Actual eligible graduate and Red Loom");
            return s;
        }
        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Pinned immutable V3");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;j=Profile();wardrobe=Wardrobe.Starter(1);Build();SetupNetwork();await Frames(4);
            int cases=0;ulong bankaiResource=0;
            foreach(bool peak in new[]{false,true})
            foreach(bool qualified in new[]{false,true})
            foreach(bool full in peak?new[]{false,true}:new[]{false})
            {
                j=Profile();Close();ResetFlow();ResetReiatsu();release=new();EndRegalia();Refit();
                time=20+cases*20;life=MaxLife-34;energy=90;guard=false;ward=dodge=dash=recovery=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes){f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Hp=0;f.A.Root.Hide();}
                var target=foes[2];var origin=new Vector3(0,0,-10);
                Vector3 axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    ClearTownPath(origin,origin+a*3.5f));
                Need(axis!=Vector3.Zero,"Actual open Benihime lane");
                target.A.Pos=origin+axis*3.5f;target.Hp=target.Max=hp;target.A.Root.Show();target.Shove=Vector3.Zero;
                Need(!target.Heavyweight&&!target.ContractElite&&!Friendly(target)&&!Shielded(target),"Actual eligible ordinary target");
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;focus=target;await Frames(2);await Step(3);
                Need(body.IsOnFloor()&&!InFlight,"Actual grounded cast");
                var school=j.ActiveSchool!;var art=j.TechniqueFor(12);
                float originalLife=life;
                ClearAudio();CastTechnique(12);Silent("unreleased");
                Need(target.Hp==hp&&energy==90&&extraCooldowns[12]==0&&life==originalLife&&!GestureActive(),"Rejected unreleased unchanged");
                release.Land(true,false,false,false);ClearAudio();ActivateRelease();
                Hear("468e2ce875e9a6b5da6f499234148c008e9f36227377a617480ae00e0e054977",-7,"original Shikai activation");
                if(peak)
                {
                    ClearAudio();ActivateRelease();
                    Hear("fc3a3174723c64537d15a9f32351fa8d1f5c6e87a0f59aeb5aebac6c8268684f",-7,"original Bankai activation");
                }
                Need(Released&&release.Bankai==peak,"Actual existing release stage");
                player.AdvanceRelease(1f);await Frames(2);energy=90;
                Need(Gate(school)==(candidate&&peak),"Stage and option eligibility");
                // Controlled context gate probes (not a network simulation).
                bool onlineBefore=Online,hostBefore=OnlineHost,dojoBefore=inDojo;
                try
                {
                    Online=true;OnlineHost=false;Need(Guest&&!Gate(school),"Guest party context cannot arm the local giant");
                    Online=onlineBefore;OnlineHost=hostBefore;inDojo=true;
                    Need(!Gate(school),"Dojo context cannot arm the local giant");
                }
                finally{Online=onlineBefore;OnlineHost=hostBefore;inDojo=dojoBefore;}

                Need(art.Cost==23&&school.Finale.Heal==17&&art.Heal==Math.Max(17,(17*j.BaseHp+150)/300)&&school.Play.AreaFor(12)==Area.Point,
                    $"Original authored 23 SP / base17 scaled HP / Point: liveHeal={art.Heal}, BaseHp={j.BaseHp}");
                energy=art.Cost-1;ClearAudio();CastTechnique(12);Silent("insufficient SP");
                Need(target.Hp==hp&&energy==art.Cost-1&&life==originalLife&&extraCooldowns[12]==0&&!GestureActive(),"Rejected insufficient SP unchanged");
                energy=90;target.A.Pos=origin+axis*(art.Range+4);ClearAudio();CastTechnique(12);Silent("out of reach");
                Need(target.Hp==hp&&energy==90&&life==originalLife&&extraCooldowns[12]==0&&!GestureActive(),"Rejected reach unchanged");
                target.A.Pos=origin+axis*3.5f;focus=target;
                target.Boss=true;target.SignatureUntil=time+5;
                ClearAudio();CastTechnique(12);Silent("shielded primary");
                Need(target.Hp==hp&&energy==90&&life==originalLife&&extraCooldowns[12]==0&&!GestureActive(),
                    "Rejected actual existing shield never arms giant");
                target.Boss=false;target.SignatureUntil=0;
                var opener=j.TechniqueFor(11);ClearAudio();CastTechnique(11);
                Hear(peak?"e673ab51b14c73ed1b085a2709207d55110caffb5add268944f7cf69bf782e41":
                    "cef4ae9c382367049c2c354885c063a09cd6ba9a36d555e5a1c9a4819b294f0a",-7,"unchanged actual opening cast");
                Need(target.Hp<hp&&Near(energy,90-opener.Cost)&&Near(ward,2)&&BenihimeWardLive==!peak,"Actual opener ward/resource/contact");
                // AUDIO18 still owns the actual live Shikai shield, never
                // ordinary Bankai ward. This remains independent of the new finale.
                float beforeHurt=life;ClearAudio();Hurt(20,target);
                Hear(peak?"1007c9edd063fc70a2c8198a7745b3494e7c2936e8baba608b47054e37393c7c":
                    "70610eef158f7805e86203477bb00c1daf21a1c37d5b371c05fbe0e586396411",-5,"original ward damage route");
                Need(Near(beforeHurt-life,10),"Original actual ward damage mitigation");
                await Step(22);Need(ward>0&&recovery<=.001f,"Actual opener recovery and remaining ward");
                if(!qualified)ClearSetup();
                if(full)life=MaxLife; // controlled full-HP case, actual finale can damage but cannot heal.
                focus=target;float sp=energy,beforeLife=life,remaining=release.Remaining,beforeWard=ward;
                Vector3 acceptedPoint=target.A.Pos+Vector3.Up*1.36f;
                var avatar=player.Root.FindChildren("Canon_Benihime_Avatar","MeshInstance3D",true,false)
                    .OfType<MeshInstance3D>().SingleOrDefault(m=>!m.IsQueuedForDeletion());
                Need((avatar!=null)==peak,"Real existing giant only in Bankai");
                float maxLeft=0,maxRight=0,maxLeftAlignment=0,maxRightAlignment=0,minTargetGap=float.PositiveInfinity;
                Vector3 oldLeftTip=default,oldRightTip=default;
                MeshInstance3D? leftHand=null,rightHand=null;
                Node3D? lSleeve=null,rSleeve=null,lPalm=null,rPalm=null;
                Vector3 lTip=default,rTip=default;
                ulong[]? nativeIds=null;
                if(avatar!=null)
                {
                    lSleeve=avatar.GetNode<Node3D>("Benihime_LeftSleeve");rSleeve=avatar.GetNode<Node3D>("Benihime_RightSleeve");
                    lPalm=lSleeve.GetNode<Node3D>("PalmPivot");rPalm=rSleeve.GetNode<Node3D>("PalmPivot");
                    leftHand=lPalm.GetNode<MeshInstance3D>("StitchedHand");rightHand=rPalm.GetNode<MeshInstance3D>("StitchedHand");
                    Vector3 Tip(MeshInstance3D hand)
                    {
                        using var d=hand.Mesh!.SurfaceGetArrays(0);
                        return d[(int)Mesh.ArrayType.Vertex].AsVector3Array().MinBy(v=>v.Y);
                    }
                    lTip=Tip(leftHand);rTip=Tip(rightHand);
                    nativeIds=avatar.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().Prepend(avatar)
                        .Select(m=>m.Mesh!.GetInstanceId()).ToArray();
                    Need(nativeIds.Length==5&&avatar.FindChildren("*","CollisionObject3D",true,false).Count==0,"Original five cosmetic meshes");
                }
                // Derive the exact previous authored idle pose from native
                // body/shoulder state sampled on the same old update tick;
                // compare actual native distal mesh vertices, not guessed
                // screen positions or a second dummy avatar.
                void Observe()
                {
                    if(avatar==null||!GodotObject.IsInstanceValid(avatar)||player.RegaliaFx is not {} owner||owner.Ending)return;
                    float c=owner.RevealAge,k=avatar.Scale.Y;
                    Need(avatar.Position.DistanceTo(new Vector3(1.29f,.06f+.035f*Mathf.Sin(c*1.75f)-.22f*(1-k),.42f))<.002f,
                        "Original giant body root anchor unchanged");
                    Need(avatar.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>().Prepend(avatar)
                        .Select(m=>m.Mesh!.GetInstanceId()).SequenceEqual(nativeIds!),"Same existing native mesh resources and ownership");
                    Vector3 OldTip(Node3D sleeve,Node3D palm,MeshInstance3D hand,Vector3 vertex,Node3D joint,int side)
                    {
                        float pitch=Mathf.Clamp(joint.Rotation.X,-1,1),roll=Mathf.Clamp(joint.Rotation.Z,-1,1);
                        float wave=Mathf.Sin(c*2.2f+side*.38f);
                        var sr=new Vector3(-.13f+.20f*pitch+.06f*wave,side*.05f,side*(.13f+.06f*wave)+.10f*roll);
                        var pr=new Vector3(.12f+.18f*pitch-.05f*wave,0,side*.085f+.045f*roll);
                        var sx=new Transform3D(Basis.FromEuler(sr),sleeve.Position);
                        var px=new Transform3D(Basis.FromEuler(pr),palm.Position);
                        return avatar.GlobalTransform*sx*px*hand.Transform*vertex;
                    }
                    oldLeftTip=OldTip(lSleeve!,lPalm!,leftHand!,lTip,player.Rig.LeftArmPivot,-1);
                    oldRightTip=OldTip(rSleeve!,rPalm!,rightHand!,rTip,player.Rig.RightArmPivot,1);
                    Vector3 actualLeft=leftHand!.ToGlobal(lTip),actualRight=rightHand!.ToGlobal(rTip);
                    static float Align(Vector3 point,Vector3 shoulder,Vector3 aim)=>(point-shoulder).Normalized().Dot((aim-shoulder).Normalized());
                    float left=actualLeft.DistanceTo(oldLeftTip),right=actualRight.DistanceTo(oldRightTip);
                    maxLeft=Mathf.Max(maxLeft,left);maxRight=Mathf.Max(maxRight,right);
                    maxLeftAlignment=Mathf.Max(maxLeftAlignment,Align(actualLeft,lSleeve!.GlobalPosition,player.Rig.UpperBodyPivot.GlobalPosition)-
                        Align(oldLeftTip,lSleeve.GlobalPosition,player.Rig.UpperBodyPivot.GlobalPosition));
                    maxRightAlignment=Mathf.Max(maxRightAlignment,Align(actualRight,rSleeve!.GlobalPosition,acceptedPoint)-
                        Align(oldRightTip,rSleeve.GlobalPosition,acceptedPoint));
                    minTargetGap=Mathf.Min(minTargetGap,actualRight.DistanceTo(acceptedPoint));
                    if(!candidate||full)Need(left<.006f,"No changed self gesture without actual positive healing");
                    if(!candidate)Need(right<.006f,"Previous gentle arm follower exact without option");
                    Need(left<1.26f&&right<1.47f,"Bounded shoulder/palm motion; no limb teleport");
                }
                var cast=new SchoolCast(time,body.Position.DistanceTo(target.A.Pos),InFlight,ward>0,
                    life/MaxLife,(float)target.Hp/target.Max,sp-art.Cost,j.Stats);
                Need(sequence.Qualifies(school,target,cast)==qualified,"Actual intended Rescue qualification");
                int bonus=qualified?school.Bonus:0;
                int raw=j.Stats.Damage(SchoolSequence.Damage(school,12,j.Power,cast,bonus),
                    j.AttackStat(school.Stat,Released,release.Segunda));
                if(peak)raw+=release.BankaiBonus(raw);
                int expected=j.FactionStrike((int)art.Shape,raw,false);
                int before=target.Hp;
                var existing=worldActors.GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                ClearAudio();CastTechnique(12);
                var clip=Hear(peak?(baseline?oldPeak:newPeak):oldShikai,-5,"actual finale peak="+peak+" qualified="+qualified);
                Need(GestureActive()==(candidate&&peak),"Only actual admitted local Bankai primary arms");
                if(candidate&&peak)
                {
                    Need(GestureField("benihimeAcceptedPoint") is Vector3 point&&point.DistanceTo(acceptedPoint)<.002f,
                        "Actual primary contact snapshot before reaction");
                    Need((GestureField("benihimeHealed") is true)==!full,"Self gesture requires actual positive HP gain");
                }
                float expectWard=qualified?Mathf.Max(beforeWard,school.Payoff.Ward):beforeWard;
                Need(before-target.Hp==expected&&Near(energy,sp-art.Cost+art.Spirit)&&
                    Near(life,Mathf.Min(MaxLife,beforeLife+art.Heal))&&Near(extraCooldowns[12],art.Cooldown)&&
                    Near(recovery,.28f)&&Near(remaining,release.Remaining)&&Near(ward,expectWard),
                    $"Exact instantaneous damage/heal/SP/CD/ward {before-target.Hp}/{expected} HP gain {life-beforeLife:F3}");
                MeshInstance3D? accent=null;
                if(peak)
                {
                    if(bankaiResource!=0)Need(clip.GetInstanceId()==bankaiResource,"Same prewarmed actual Bankai clip");
                    else bankaiResource=clip.GetInstanceId();
                    // Read actual submitted mesh UV lifetime for all three stitch waves,
                    // not a duplicate test timing constant used in place of geometry.
                    foreach(var mesh in worldActors.GetChildren().OfType<MeshInstance3D>().Where(m=>!existing.Contains(m.GetInstanceId())))
                    {
                        if(mesh.Mesh==null||mesh.Mesh.GetSurfaceCount()!=1||mesh.MaterialOverride is not ShaderMaterial mat||
                            !mat.Shader.Code.Contains("float age=clamp((phase-UV.x)",StringComparison.Ordinal))continue;
                        using var d=mesh.Mesh.SurfaceGetArrays(0);
                        var uv=d[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                        if(new[]{.18f,.21f,.24f}.All(birth=>uv.Count(v=>Near(v.X,birth)&&Near(v.Y,.95f))==66))
                        {Need(accent==null,"One real closure lattice");accent=mesh;}
                    }
                    Need(accent!=null&&accent.MaterialOverride is ShaderMaterial closure&&
                        Near(closure.GetShaderParameter("phase").AsSingle(),0),"Actual three staggered closure births");
                    byte[] pcm=clip.Data;int n=pcm.Length/2;Need(n==29106&&Sample(pcm,0)==0&&Sample(pcm,n-1)==0,"Original .66s duration and zero endpoints");
                    double total=0,late=0,close=0;int max=0,delta=0,prev=0;
                    for(int i=0;i<n;i++){int s=Sample(pcm,i);double e=(double)s*s;total+=e;if(i>=8820)late+=e;
                        if(i>=5733&&i<13230)close+=e;max=Math.Max(max,Math.Abs(s));delta=Math.Max(delta,Math.Abs(s-prev));prev=s;}
                    if(baseline)Need(late/total<.001&&close/total<.03,"Original Stitch expires before visual closure");
                    else Need(max==22937&&delta<20000&&late/total>.065&&close/total>.095,
                        "Original closure-timed sound with bounded transient/no clipping");
                    GD.Print($"BENIHIME RESTRUCTURE {(baseline?"OLD":"NEW")} qualified={qualified} close={close/total:F6} late20={late/total:F6} delta={delta}");
                }
                int after=target.Hp;float afterLife=life,afterSp=energy,afterCd=extraCooldowns[12];
                ClearAudio();CastTechnique(12);Silent("recovery");
                recovery=0;CastTechnique(12);Silent("cooldown");
                Need(target.Hp==after&&Near(life,afterLife)&&Near(energy,afterSp)&&Near(extraCooldowns[12],afterCd),"Rejected casts do not change HP/SP/CD");
                inspectPose=Observe;await Step(62);inspectPose=null;Silent("no later audio");
                Need(target.Hp==after&&Near(life,afterLife)&&(accent==null||!GodotObject.IsInstanceValid(accent)),
                    "No delayed hit/heal and actual visual retires");
                if(peak)
                {
                    Need(!GestureActive()&&minTargetGap>.35f,"Gesture retired; far target never depicted as literal touch");
                    if(candidate)
                    {
                        Need(maxRight>.30f&&maxRightAlignment>.12f,"Accepted victim-directed native right fingertips");
                        if(!full)Need(maxLeft>.24f&&maxLeftAlignment>.07f,"Positive heal directs actual left fingertips toward torso");
                    }
                    Need(leftHand!.ToGlobal(lTip).DistanceTo(oldLeftTip)<.008f&&rightHand!.ToGlobal(rTip).DistanceTo(oldRightTip)<.008f,
                        "Return exactly to original idle pose after closure");
                    GD.Print($"BENIHIME ACTING {(candidate?"CANDIDATE":"BASELINE")} qualified={qualified} fullHP={full} left={maxLeft:F3}m align={maxLeftAlignment:F3} right={maxRight:F3}m align={maxRightAlignment:F3} minVictimGap={minTargetGap:F3}m");
                    if(full&&qualified)
                    {
                        // Separate actual re-cast with only existing cooldown
                        // reset; then trigger real expiry in mid-gesture.
                        extraCooldowns[12]=0;recovery=0;energy=90;focus=target;
                        ClearAudio();CastTechnique(12);
                        Hear(baseline?oldPeak:newPeak,-5,"actual stress cast before fold");
                        inspectPose=Observe;await Step(14);inspectPose=null;
                        Need(GestureActive()==candidate,"Real rearmed finale before fold");
                        var leftBeforeFold=oldLeftTip;var rightBeforeFold=oldRightTip;
                        TickRelease(release.Remaining+.001f);
                        Need(!Released&&player.RegaliaFx is {Ending:true}&&!GestureActive(),"Real release expiry clears owner immediately");
                        Need(leftHand.ToGlobal(lTip).DistanceTo(leftBeforeFold)<.008f&&rightHand.ToGlobal(rTip).DistanceTo(rightBeforeFold)<.008f,
                            "Immediate fold restores previous original sleeve/palm pose");
                        ClearAudio();await Step(64);Need(player.RegaliaFx==null&&!GodotObject.IsInstanceValid(avatar),"Native giant retired after actual fold");
                    }
                }
                GD.Print($"BENIHIME RESTRUCTURE ACTUAL peak={peak} qualified={qualified} damage={expected} heal={afterLife-beforeLife:F1} SP={afterSp:F1} CD={afterCd:F2}");
                cases++;
            }
            Need(cases==6&&bankaiResource!=0,"Six actual stage/full-HP finals both qualified/unqualified");
            GD.Print("BENIHIME RESTRUCTURE ACTING COMPLETE six real finals, exact original cues/damage/heal/SP/ward, native joint pose/return, actual fold, denied and context controls");
        }
        catch(Exception ex){GD.PushError(ex.ToString());exitCode=1;}
        finally
        {
            if(GodotObject.IsInstanceValid(audio)&&audio.IsInsideTree())
            {
                ClearAudio();ulong start=Time.GetTicksMsec();int n=0;
                do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);n++;}
                while(n<4||Time.GetTicksMsec()-start<250);
                audio.QueueFree();await Frames(4);
            }
            GetTree().Quit(exitCode);
        }
    }
}
