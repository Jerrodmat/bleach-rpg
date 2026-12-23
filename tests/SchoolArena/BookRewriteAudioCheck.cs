using Godot;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Buffers.Binary;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class BookRewriteAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/book-rewrite-audio-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Book of the End test.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckBookRewriteAudio();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckBookRewriteAudio()
    {
        // Both audio runs retain current authored Book of the End geometry.
        bool baseline=false;
        bool audioOld=OS.GetCmdlineUserArgs().Contains("baseline");
        static void Need(bool pass,string detail)
        {
            if(!pass)throw new InvalidOperationException(detail);
        }
        static string Sha(byte[] pcm)=>Convert.ToHexString(SHA256.HashData(pcm)).ToLowerInvariant();
        static int Sample(byte[] pcm,int i)=>BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(i*2,2));
        AudioStreamPlayer[] Pool()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in Pool()){p.Stop();p.Stream=null;}}
        void Silent(string label)=>Need(Pool().All(p=>p.Stream==null),"No later/rejected audio "+label);
        static string Original(int flag)=>flag switch
        {
            0=>"eb477737b0ebc13202add4d19b9eb34fc25af8d48900c70f144e7ce38c822ae5",
            1=>"5133298122c92ca63173447bdbfd403e8f870869a8422f180677eb094569fbd0",
            2=>"73b8758d30540af9889c0737a58c27bae1c70686058d5b28d5d33f95c5ee9328",
            3=>"fa994c342224327d3f72e0450842238da9b64c4c6586909dd219219926f14b59",
            4=>"38c24a5452374960f5baab86ba647753e87683e7ed13a14c5a4047828ed1eea0",
            _=>"6dec1eb2e5732616ea23a7a772248f3e305e7d280b0103582857936eb3d9a205"
        };
        AudioStreamWav Hear(string hash,float gain,string label)
        {
            var all=Pool();var owners=all.Where(p=>p.Stream!=null).ToArray();
            Need(all.Length==8&&owners.Length==1,"Exactly one authoritative actual sound "+label+" count="+owners.Length);
            var owner=owners[0];var wav=owner.Stream as AudioStreamWav;
            Need(wav!=null&&wav.MixRate==44100&&!wav.Stereo&&wav.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                Sha(wav.Data)==hash&&Mathf.IsEqualApprox(owner.PitchScale,1)&&Mathf.IsEqualApprox(owner.VolumeDb,gain),
                "Exact original mix and selected PCM "+label+" got="+(wav==null?"none":Sha(wav.Data)));
            return wav!;
        }
        int matched=0,unmatched=0;
        void RewriteSound(bool paired,bool peak)
        {
            string old=Original(peak?5:4);
            string fresh=peak?"9cb20d333c3f3671759247674db87f48cdb1f5c1ecf17fed8f7f35063af8a395":
                "dff4ebc9ab659afdef75a326efad18ff541de09b231f842f44ca05ec8d8870e2";
            var wav=Hear(paired&&!audioOld?fresh:old,-5.5f,"actual paired="+paired+" attuned="+peak);
            if(paired)matched++;else unmatched++;
            byte[] pcm=wav.Data;int n=pcm.Length/2;
            Need(n==(peak?28224:25578)&&Sample(pcm,0)==0&&Sample(pcm,n-1)==0,"Original .58/.64s duration/endpoints");
            double total=0,late=0,late35=0;int max=0,delta=0,prev=0;
            for(int i=0;i<n;i++){int s=Sample(pcm,i);double e=(double)s*s;total+=e;if(i>=8820)late+=e;
                if(i>=15435)late35+=e;max=Math.Max(max,Math.Abs(s));delta=Math.Max(delta,Math.Abs(s-prev));prev=s;}
            if(audioOld||!paired)Need(late/total<.001&&late35/total<.0001,"Exact old Page burst");
            else Need(max==22937&&delta<20000&&late/total>.06&&late35/total>.008,"Real late leaf/bookmark texture and bounded peak");
            GD.Print($"BOOK REWRITE AUDIO {(audioOld?"OLD":"NEW")} paired={paired} attuned={peak} late20={late/total:F6} late35={late35/total:F6} delta={delta}");
        }
        async Task Frames(int n)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        async Task Wait(float seconds)
        {
            await ToSignal(GetTree().CreateTimer(seconds),SceneTreeTimer.SignalName.Timeout);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        MeshInstance3D[] Cues()=>worldActors.GetChildren().OfType<MeshInstance3D>()
            .Where(n=>!n.IsQueuedForDeletion()&&n.Name.ToString().StartsWith("FullbringSignature_FoldedPage",StringComparison.Ordinal))
            .ToArray();
        (Vector3[] Vertices,int Red,ShaderMaterial Material) MeshData(MeshInstance3D cue)
        {
            Need(cue.Mesh is { } mesh&&mesh.GetSurfaceCount()==1&&cue.MaterialOverride is ShaderMaterial,
                "Exactly one transient timed mesh");
            using var arrays=cue.Mesh!.SurfaceGetArrays(0);
            var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var color=arrays[(int)Mesh.ArrayType.Color].AsColorArray();
            var uv=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            Need(vertices.Length==color.Length&&vertices.Length==uv.Length&&vertices.Length is >=60 and <=1800&&
                vertices.All(v=>float.IsFinite(v.X+v.Y+v.Z))&&uv.All(v=>v.X>=0&&v.Y<=1&&v.X<v.Y),
                "Bounded valid authored mesh and timing");
            return (vertices,color.Count(c=>c.R>.15f&&c.R>3*c.G&&c.R>2*c.B),
                (ShaderMaterial)cue.MaterialOverride!);
        }

        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Immutable V3");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string seed=ProjectSettings.GlobalizePath("user://book-source.json");
            Directory.CreateDirectory(Path.GetDirectoryName(seed)!);
            File.WriteAllText(seed,"""{"Route":4,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Pages":1,"Realm":0,"Cleared":3}""");
            Journey Profile(bool attuned)
            {
                var state=Journey.Load(seed);state.StartTestRun();
                Need(state.EquipKeepsake(Keepsake.Bracelet)&&state.EquipTalent(Talent.None),"Existing Fullbring setup");
                if(attuned)for(int i=0;i<Journey.AttunementGoal;i++)state.TouchKeepsake(2,1,false,false);
                Need((state.Attunement(state.Treasure)>=Journey.AttunementGoal)==attuned,"Actual authored attunement via keepsake progression");
                int iSchool=Array.FindIndex(state.Schools,x=>x.Name=="Folded Page");
                Need(iSchool>=0&&state.Study(iSchool)&&state.ReleaseUnlocked,"Actual Folded Page");
                return state;
            }
            j=Profile(false);wardrobe=Wardrobe.Starter(4);Build();SetupNetwork();
            await Frames(4);
            var school=j.Schools.Single(s=>s.Name=="Folded Page");
            Need(j.Study(Array.IndexOf(j.Schools,school))&&school.Pattern==Pattern.Echo&&school.SameTarget&&
                school.Starter.Name=="Dog Ear"&&school.Finale.Name=="Rewrite","Actual authored school kit");
            var foe=foes.Single(f=>f.WorldId==1);
            foreach(var other in foes.Where(x=>x!=foe)){other.Hp=0;other.A.Root.Hide();}
            var origin=new Vector3(0,0,-10);
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Right,Vector3.Left}.FirstOrDefault(v=>
                ClearTownPath(origin,origin+v*3)&&!InsideRaid(origin+v*3));
            Need(axis!=Vector3.Zero,"Real clear target lane");

            async Task<(int Vertices,int Red,int Damage)> Cast(bool paired,bool attuned)
            {
                j=Profile(attuned);ResetFlow();EndRegalia();release=new();ResetReiatsu();Refit();
                time+=20;life=MaxLife;energy=100;guard=false;ward=dash=dodge=recovery=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                foe.A.Pos=origin+axis*3;foe.Recover();foe.Max=24000;foe.Hp=10000;foe.Delay=12;
                focus=foe;yaw=Facing(axis);
                release.Land(true,false,false,false);ClearAudio();ActivateRelease();
                Hear(Original(attuned?3:2),-7,"unchanged actual release");
                Need(Released&&!Online,"Actual Fullbring release");
                var reveal=Cues().Single();
                var releaseData=MeshData(reveal);
                Need(baseline||releaseData.Red>=6,"Release shows physical red bookmark");
                await Wait(1.02f);
                Need(Cues().Length==0,"Release cue cleanup");
                // Real active release, no available target, no contact or cue.
                int previous=foe.Hp;foe.Hp=0;focus=null;ClearAudio();CastTechnique(12);Silent("absent target");
                Need(energy==100&&extraCooldowns[12]==0,"Actual absent target unchanged");
                foe.Hp=previous;focus=foe;
                if(paired)
                {
                    ClearAudio();CastTechnique(11);
                    Hear(Original(attuned?1:0),-7,"unchanged actual Dog Ear");
                    Need(foe.Hp<10000&&sequence.Marked(foe,time),"Actual live Dog Ear prepares selected foe");
                    var first=Cues().Single();
                    Need(baseline||MeshData(first).Red>=6,"Actual opener bookmark cut");
                    await Wait(.63f);
                    Need(Cues().Length==0,"Opener cleanup");
                    // Isolate the next legal contact; no enemy or pose ticks
                    // are claimed. Keep the existing same-target time window.
                    recovery=0;time+=.63f;focus=foe;
                }
                int before=foe.Hp;
                float spiritBefore=energy;
                int raw=SchoolSequence.Damage(school,12,j.Power,
                    new SchoolCast(time,3,false,false,1,(float)foe.Hp/foe.Max,energy-school.Finale.Cost,j.Stats),
                    paired?school.Bonus:0);
                int expected=j.Stats.Damage(raw,j.AttackStat(school.Stat,true,release.Segunda));
                var actualCast=new SchoolCast(time,body.Position.DistanceTo(foe.A.Pos),InFlight,ward>0,life/MaxLife,
                    (float)foe.Hp/foe.Max,energy-school.Finale.Cost,j.Stats);
                Need(sequence.Qualifies(school,foe,actualCast)==paired,"Actual same-target Echo qualification");
                float clock=release.Remaining;
                ClearAudio();energy=school.Finale.Cost-1;CastTechnique(12);Silent("low SP");
                Need(foe.Hp==before&&energy==school.Finale.Cost-1&&extraCooldowns[12]==0,"Denied unchanged");
                energy=spiritBefore;ClearAudio();CastTechnique(12);
                RewriteSound(paired,attuned);
                Need(before-foe.Hp==expected&&expected>0&&foe.Hp>0,"Existing exact qualified/unqualified damage");
                Need(Mathf.Abs(energy-(spiritBefore-school.Finale.Cost))<.001f&&
                    Mathf.Abs(extraCooldowns[12]-school.Finale.Cooldown)<.001f&&
                    Mathf.Abs(recovery-.28f)<.001f&&Mathf.Abs(release.Remaining-clock)<.001f,"Existing cost, cooldown, release clock and recovery");
                Need(!sequence.Marked(foe,time),"Same-target mark consumed");
                var cue=Cues().Single();var data=MeshData(cue);
                Need(cue.GlobalPosition.IsEqualApprox(origin+Vector3.Up*1.10f),"Existing caster-relative effect anchor");
                int after=foe.Hp;float afterSp=energy,afterCd=extraCooldowns[12];
                ClearAudio();CastTechnique(12);Silent("recovery");recovery=0;CastTechnique(12);Silent("cooldown");
                Need(foe.Hp==after&&energy==afterSp&&extraCooldowns[12]==afterCd,"Actual denied no new contact");
                await Wait(.20f);
                Need(data.Material.GetShaderParameter("phase").AsSingle()>0,"Actual phase advances");
                await Wait(.65f);
                Need(Cues().Length==0&&foe.Hp==after,"Finale cleanup/no late hit");Silent("no late page audio");
                return (data.Vertices.Length,data.Red,expected);
            }

            foreach(bool attuned in new[]{false,true})
            {
                var ordinary=await Cast(false,attuned);
                var qualified=await Cast(true,attuned);
                Need(qualified.Damage>ordinary.Damage,"Actual same-target bonus retained");
                Need(qualified.Vertices>=ordinary.Vertices+60&&qualified.Red>ordinary.Red,
                    "Qualified Rewrite retains actual additional red branching geometry");
                GD.Print($"BOOK REWRITE ACTUAL attuned={attuned} unpaired={ordinary.Vertices}/{ordinary.Damage} paired={qualified.Vertices}/{qualified.Damage} red={ordinary.Red}/{qualified.Red}");
            }
            Need(matched==2&&unmatched==2,"Four actual base/attuned qualified and unqualified finales");

            // Vertical/elevated presentation is separate from the real hit
            // fixture, to verify caster-relative target coordinates and bounds.
            FullbringSignatureEffects.Draw(worldActors,"Folded Page",new Vector3(1,3,2),new Vector3(1,6,-2),
                Vector3.Forward,Vector3.Back,0,12,true);
            var elevated=Cues().Single();var geometry=MeshData(elevated);
            Need(elevated.GlobalPosition.IsEqualApprox(new Vector3(1,4.1f,2))&&geometry.Vertices.Max(v=>v.Y)>3.4f,
                "Elevated accepted target preserved");
            if(!baseline)
            {
                Need(geometry.Vertices.Any(v=>v.X<-.65f&&v.Y>2.3f&&v.Z<-3.4f)&&
                    geometry.Vertices.Any(v=>v.X>.65f&&v.Y>2.3f&&v.Z<-3.4f),
                    "Both divergent leaves surround the actual elevated target");
            }
            await Wait(.86f);Need(Cues().Length==0,"Elevated cue cleanup");Silent("art-only elevated proof never plays audio");
            ClearAudio();ulong began=Time.GetTicksMsec();int drained=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);drained++;}
            while(drained<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(4);
            GD.Print($"BOOK REWRITE AUDIO COMPLETE base/attuned actual paired vs unpaired damage, preserved visual branch/timing and elevated art, audioOld={audioOld}");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
