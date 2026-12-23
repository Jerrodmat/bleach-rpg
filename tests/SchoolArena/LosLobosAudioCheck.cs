using Godot;
using System.IO;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Adventure;

public partial class LosLobosAudioCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/los-lobos-audio-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Los Lobos test");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckLosLobosAudio();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckLosLobosAudio()
    {
        const int hp=100000;
        // Both paired runs retain the accepted existing geometry/held model.
        bool baseline=false,oldHeld=false;
        bool oldAudio=OS.GetCmdlineUserArgs().Contains("baseline");int heldCasts=0;
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        static string Sha(byte[] pcm)=>Convert.ToHexString(SHA256.HashData(pcm)).ToLowerInvariant();
        static int Sample(byte[] pcm,int i)=>BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(2*i,2));
        AudioStreamPlayer[] Pool()=>audio.GetChildren().OfType<AudioStreamPlayer>().ToArray();
        void ClearAudio(){foreach(var p in Pool()){p.Stop();p.Stream=null;}}
        void Silent(string label)=>Need(Pool().All(p=>p.Stream==null),"Rejected/no delayed audio "+label);
        static string Original(int flag)=>flag switch
        {
            0=>"53d96569f025b8207c81627a0cb3621559a9b4cd9c2f5705b35010e581a505e1",
            1=>"ca55ae8f697d1ee35f4ecfcebbdf19384bbc06708b509400bd2736937da62b98",
            2=>"7c7a156e8e37447025987fd2e268625c2c59d8deac8233fc4f49303bc2cab633",
            3=>"010daf62183f3f8a36e95b634dd09586cd5cb8bef61cd45814a44e8d840d1f4a",
            4=>"32a64dc15dbcd1ddcbeb4c19c93004637652150a539473a1b029ea00fc42a22a",
            _=>"16b44088d4de761b582b28bc6e5e7358c5946dc69f011db4ed69982b22d8aa3c"
        };
        AudioStreamWav Hear(string sha,float db,string label)
        {
            var pool=Pool();var owners=pool.Where(p=>p.Stream!=null).ToArray();
            Need(pool.Length==8&&owners.Length==1,"One actual authoritative audio owner "+label+" count="+owners.Length);
            var owner=owners.Single();var wav=owner.Stream as AudioStreamWav;
            Need(wav!=null&&wav.MixRate==44100&&!wav.Stereo&&wav.Format==AudioStreamWav.FormatEnum.Format16Bits&&
                Sha(wav.Data)==sha&&Near(owner.PitchScale,1)&&Near(owner.VolumeDb,db),
                "Exact original mix/PCM "+label+" hash="+(wav==null?"none":Sha(wav.Data)));
            return wav!;
        }
        ulong[] resources=new ulong[2];
        void PackSound(bool peak,int count)
        {
            int index=peak?1:0;
            var clip=Hear(oldAudio?Original(4+index):peak?
                "2d98923f55f88f0d2f68c3a78d94b607f7b714ec74f84853a9edb68ebc1fd857":
                "4bfcb4ad7ec90006c50895341f2822e3830bd42708410dc1765202b6db7dbefe",-5.5f,
                "actual confirmed pack peak="+peak+" count="+count);
            if(resources[index]!=0)Need(resources[index]==clip.GetInstanceId(),"Same one prewarm for singleton or five victims");
            else resources[index]=clip.GetInstanceId();
            byte[] pcm=clip.Data;int n=pcm.Length/2;
            Need(n==(peak?33957:31311)&&Sample(pcm,0)==0&&Sample(pcm,n-1)==0,"Original .71/.77s duration/endpoints");
            double total=0,late=0,late35=0;int max=0,delta=0,prev=0;
            for(int i=0;i<n;i++)
            {
                int sample=Sample(pcm,i);double e=(double)sample*sample;total+=e;
                if(i>=8820)late+=e;if(i>=15435)late35+=e;
                max=Math.Max(max,Math.Abs(sample));delta=Math.Max(delta,Math.Abs(sample-prev));prev=sample;
            }
            if(oldAudio)Need(late/total<.014&&late35/total<.001,"Old actual generic Sonic short tail");
            else Need(max==22937&&delta<18000&&late/total>.075&&late35/total>.025,
                "Distinct sustained spectral wash/no clipping and bounded contact transient");
            GD.Print($"LOS LOBOS AUDIO {(oldAudio?"OLD":"NEW")} peak={peak} count={count} late20={late/total:F6} late35={late35/total:F6} delta={delta}");
        }
        async Task Frames(int n=2){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Wait(float seconds)=>await ToSignal(GetTree().CreateTimer(seconds),SceneTreeTimer.SignalName.Timeout);

        void ReadCue(MeshInstance3D cue,Vector3 origin,Vector3 aim,float range,int id,bool peak,
            (int Key,Vector3 Feet,bool Primary)[] contacts)
        {
            bool finale=id==12;
            var lane=(aim-origin).Normalized();
            var mat=cue.MaterialOverride as ShaderMaterial;
            Need(cue.Mesh!=null&&cue.Mesh.GetSurfaceCount()==1&&mat!=null&&
                cue.GlobalPosition.DistanceTo(origin+Vector3.Up*1.1f)<.002f&&
                Near(mat.GetShaderParameter("phase").AsSingle(),0),"one actual cast cue, born at committed contact");
            using var d=cue.Mesh!.SurfaceGetArrays(0);
            var v=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var uv=d[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var ch=d[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            Need(v.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&uv.Length==v.Length&&ch.Length==v.Length,
                "finite actual native cast vertices");
            if(baseline)
            {
                float terminal=v.Max(p=>p.Dot(lane));
                Need(terminal<(aim-origin).Length()+.5f,"Actual old planar marks and primary Burst never reach far lane");
                if(contacts.Length>1)
                {
                    var furthest=contacts.OrderByDescending(c=>c.Feet.DistanceTo(origin)).First();
                    var missed=furthest.Feet-origin+Vector3.Up*.26f;
                    if(!furthest.Primary)
                        Need(v.All(p=>p.DistanceTo(missed)>.50f),"Actual old cue has no separate confirmed far recipient");
                }
                GD.Print($"LOS LOBOS OLD id={id} actual recipients={contacts.Length} old terminal={terminal:F2}");
                return;
            }

            Need(v.Length==72+582*contacts.Length&&v.Length<=2982&&
                mat!.GetShaderParameter("contact_count").AsInt32()==contacts.Length&&
                Near(mat.GetShaderParameter("cast_range").AsSingle(),range)&&
                mat.GetShaderParameter("finale").AsBool()==finale&&mat.GetShaderParameter("peak").AsBool()==peak,
                "Native single combined bounded mesh / actual positive recipient count and stage");
            var neutral=v.Where((_,i)=>ch[i].X<0).ToArray();
            float run=finale?range:(aim-origin).Length();
            Need(neutral.Length==72&&neutral.Max(p=>p.Dot(lane))>run-.01f&&
                neutral.All(p=>p.Length()<=range+.025f&&(p-lane*p.Dot(lane)).Length()<.26f),
                "Neutral lane reaches real cast limit, no extra contact implied");
            var groups=ch.Where(p=>p.X>=0).Select(p=>(int)p.X).Distinct().OrderBy(n=>n).ToArray();
            Need(groups.SequenceEqual(Enumerable.Range(0,contacts.Length)),"exact one distinct contact group per actual victim");
            (Vector3,Vector3) Edge(Vector3 a,Vector3 b)
            {
                int n=a.X.CompareTo(b.X);if(n!=0)return n<0?(a,b):(b,a);
                n=a.Y.CompareTo(b.Y);if(n!=0)return n<0?(a,b):(b,a);
                return a.Z<=b.Z?(a,b):(b,a);
            }
            void Closed(Vector3[] a)
            {
                var edges=new Dictionary<(Vector3,Vector3),int>();
                for(int i=0;i<a.Length;i+=3)
                {
                    var p=a[i];var q=a[i+1];var r=a[i+2];
                    Need((q-p).Cross(r-p).LengthSquared()>1e-14f,"Degenerate spectral wolf shell");
                    foreach(var e in new[]{Edge(p,q),Edge(q,r),Edge(r,p)})edges[e]=edges.GetValueOrDefault(e)+1;
                }
                Need(edges.Values.All(n=>n==2),"Actual closed body/head/paws/tail, not flat wolf-head outline");
            }
            for(int g=0;g<contacts.Length;g++)
            {
                var victim=contacts[g];
                Vector3 hit=victim.Feet-origin+Vector3.Up*.26f;
                var incoming=(victim.Feet-(finale||victim.Primary?origin:aim)).Normalized();
                var side=incoming.Cross(Vector3.Up).Normalized();var up=side.Cross(incoming).Normalized();
                Vector3[] Part(int p)=>v.Where((_,i)=>ch[i].X==g&&ch[i].Y==p).ToArray();
                var head=Part(0);var bodyShape=Part(1);var paws=Part(2);var tail=Part(3);var face=Part(4);var instant=Part(5);
                Need(head.Length==132&&bodyShape.Length==132&&paws.Length==168&&tail.Length==84&&
                    face.Length==48&&instant.Length==18,"Actual complete spirit wolf, ears/muzzle/torso/four paws/tail");
                foreach(var shell in new[]{head,bodyShape,paws,tail,face})Closed(shell);
                Need(head.Min(p=>(p-hit).Length())<.046f&&
                    bodyShape.Max(p=>p.Dot(side))-bodyShape.Min(p=>p.Dot(side))>.36f&&
                    paws.Min(p=>(p-hit).Dot(up))<-.29f&&tail.Min(p=>(p-hit).Dot(incoming))< -1.3f&&
                    face.Max(p=>(p-hit).Dot(up))>.26f,
                    "Recognizable dimensional wolf silhouette genuinely fitted to each admitted aim");
                Need(instant.Count(p=>p.DistanceTo(hit)<.002f)==6&&
                    Enumerable.Range(0,v.Length).Where(i=>ch[i].X==g&&ch[i].Y==5)
                    .All(i=>-uv[i].X/(uv[i].Y-uv[i].X)>=.045f),
                    $"Exact actual pre-reaction immediate muzzle contact, recipient {victim.Key}");
            }
            Need(cue.GetChildCount()==0,"Spectral pack should not have gained actors, collision or AI");
            GD.Print($"LOS LOBOS NEW id={id} native wolves={contacts.Length}, actual range={range}, raw={v.Length}");
        }

        try
        {
            Need(Sha(Godot.FileAccess.GetFileAsBytes("res://audio/ink-v3.dat"))==
                "16665ddf73a102c328d13ada7d7ce20ca113cc3c51d7fa48c22ff4c4b5fe7286","Exact immutable V3");
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string file=ProjectSettings.GlobalizePath("user://los-lobos.json");
            File.WriteAllText(file,"{\"Route\":5,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            j=Journey.Load(file);int index=Array.FindIndex(j.Schools,s=>s.Name=="Wolf Arsenal");
            Need(index>=0&&j.Study(index)&&j.ResurreccionUnlocked&&j.SegundaEtapa&&j.EquipTalent(Talent.None)&&j.Save(file),
                "actual earned Wolf Arsenal progression");
            byte[] saved=File.ReadAllBytes(file);j=Journey.Load(file);j.StartTestRun();
            var school=j.ActiveSchool!;
            Need(school.Title=="Los Lobos"&&school.Starter.Name=="Fang Volley"&&school.Finale.Name=="Pack Salvo"&&
                school.Starter.Range==19&&school.Starter.Cost==15&&school.Finale.Range==20&&school.Finale.Cost==26&&
                school.Play.AreaFor(11)==Area.Fork&&school.Play.AreaFor(12)==Area.Line,
                "actual existing Los Lobos school repertoire");
            wardrobe=Wardrobe.Starter(5);Build();SetupNetwork();await Frames(4);
            var group=new[]{3,4,5,6,1,2}.Select(id=>foes.Single(f=>f.WorldId==id)).ToArray();
            Need(group.All(f=>!f.Heavyweight&&!f.ContractElite&&!f.FieldGuard&&!Friendly(f)&&!Shielded(f)),
                "actual six regular hunt enemies");
            int cases=0,total=0;
            foreach(var test in new[]{(Id:11,Peak:false,Count:1),(Id:11,Peak:false,Count:3),
                (Id:11,Peak:true,Count:3),(Id:12,Peak:false,Count:1),(Id:12,Peak:false,Count:5),(Id:12,Peak:true,Count:1),(Id:12,Peak:true,Count:5)})
            {
                int id=test.Id;
                release=new();EndRegalia();ResetFlow();ResetReiatsu();
                guard=false;ward=dodge=dash=recovery=0;time=20+cases*20;life=MaxLife;energy=100;saveAt=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes)
                {f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;f.Hp=0;f.A.Root.Hide();}
                var origin=new Vector3(0,test.Peak?5.8f:0,-10);
                Vector3[] Spots(Vector3 a)
                {
                    var s=a.Cross(Vector3.Up);var p=origin+a*(id==11?6f:3.5f);
                    return id==11?[p,p+s*1.6f,p-s*2.2f,p+a*3.6f,p-s*5.5f,p+a*7f]:
                        [p,origin+a*6+s*.3f,origin+a*9-s*.3f,origin+a*12+s*.2f,
                        origin+a*15-s*.3f,origin+a*7+s*2.4f];
                }
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                Vector3 axis=Enumerable.Range(0,16).Select(i=>Vector3.Forward.Rotated(Vector3.Up,i*Mathf.Tau/16))
                    .FirstOrDefault(a=>Spots(a).All(p=>ClearTownPath(origin,p))&&
                        (id==12||Spots(a).Skip(1).All(p=>ClearTownPath(Spots(a)[0],p))));
                Need(axis!=Vector3.Zero,$"actual clear full test lane for {id}, peak={test.Peak}");
                var positions=Spots(axis);
                for(int n=0;n<group.Length;n++)
                {
                    var f=group[n];bool visible=test.Count>1||n==0;
                    f.A.Pos=positions[n];f.Hp=visible?hp:0;f.Max=hp;f.A.Root.Visible=visible;f.CastUntil=0;
                }
                var main=group[0];focus=main;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                release.Land(true,false,false,false);ClearAudio();ActivateRelease();Hear(Original(2),-7,"original activation");
                if(test.Peak){ClearAudio();ActivateRelease();Hear(Original(3),-7,"original advanced activation");}
                Need(Released&&release.Segunda==test.Peak,"actual release stage");
                player.AdvanceRelease(1);await Frames();
                ClearSetup();focus=main;recovery=0;energy=70;
                var art=j.TechniqueFor(id);var area=school.Play.AreaFor(id);
                var permitted=group.Skip(1).Take(test.Count-1).ToArray();
                Need(SchoolSplash(area,origin,main,art.Range).SetEquals(permitted),
                    "actual capped Fork/Line authority and excluded controls");
                int raw=j.Stats.Damage(art.Damage(j.Power),j.AttackStat(school.Stat,Released,release.Segunda));
                int expected=j.FactionStrike((int)art.Shape,raw,false);
                int splash=j.FactionStrike((int)art.Shape,SchoolPlay.Splash(area,art,raw,Math.Max(1,permitted.Length)),false);
                var contacts=group.Take(test.Count).Select(f=>(Key:f.WorldId,Feet:f.A.Pos,Primary:f==main))
                    .OrderByDescending(c=>c.Primary).ThenBy(c=>c.Key).ToArray();
                int[] before=group.Select(f=>f.Hp).ToArray();
                var aim=main.A.Pos;float clock=release.Remaining;
                var old=worldActors.GetChildren().OfType<MeshInstance3D>().Select(n=>n.GetInstanceId()).ToHashSet();
                // Real admitted target, but insufficient SP then out of reach.
                ClearAudio();energy=art.Cost-1;CastTechnique(id);Silent("insufficient SP");
                Need(group.Select(f=>f.Hp).SequenceEqual(before)&&Near(energy,art.Cost-1)&&extraCooldowns[id]==0,"Denied unchanged state");
                energy=70;main.A.Pos=origin+axis*(art.Range+4);CastTechnique(id);Silent("out of range");
                Need(group.Select(f=>f.Hp).SequenceEqual(before)&&Near(energy,70)&&extraCooldowns[id]==0,"Denied reach unchanged");
                main.A.Pos=aim;focus=main;
                CastTechnique(id);
                if(id==12)PackSound(test.Peak,test.Count);
                else Hear(Original(test.Peak?1:0),-7,"original actual opener");
                Need(before[0]-main.Hp==expected&&Enumerable.Range(1,group.Length-1).All(i=>
                    before[i]-group[i].Hp==(i<test.Count?splash:0))&&
                    Near(energy,70-art.Cost)&&Near(extraCooldowns[id],art.Cooldown)&&Near(recovery,.28f)&&Near(release.Remaining,clock),
                    $"Actual same primary / secondary damage and stage, SP/CD/recovery {id}, count={test.Count}");
                var cues=worldActors.GetChildren().OfType<MeshInstance3D>().Where(m=>!old.Contains(m.GetInstanceId())&&
                    m.Name.ToString().StartsWith(baseline?"ArrancarSignature_WolfArsenal":"LosLobosPack_"+id,StringComparison.Ordinal)).ToArray();
                Need(cues.Length==1,"exact one authoritative cast owner");
                var cue=cues[0];ReadCue(cue,origin,aim,art.Range,id,test.Peak,contacts);
                var held=player.Root.FindChildren("Canon_Starrk*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
                    .Where(m=>!m.IsQueuedForDeletion()).ToArray();
                Need(held.Length==(oldHeld?0:2),"Actual admitted cast held model ownership");
                if(!oldHeld)
                {
                    var right=held.Single(m=>m.Name=="Canon_StarrkRight");
                    var left=held.Single(m=>m.Name=="Canon_StarrkLeft");
                    var direction=(aim-origin).Normalized();float rightAim=-1,leftAim=-1;
                    for(int n=0;n<8;n++)
                    {
                        player.AdvanceRelease(1/60f);player.Pose(time+(n+1)/60f,1/60f,false);await Frames(1);
                        Need(right.IsVisibleInTree()&&left.IsVisibleInTree(),"Actual named Wolf shot keeps both real grips");
                        rightAim=Mathf.Max(rightAim,right.GlobalBasis.Y.Normalized().Dot(direction));
                        leftAim=Mathf.Max(leftAim,left.GlobalBasis.Y.Normalized().Dot(direction));
                    }
                    Need(rightAim>.65f&&leftAim>.65f,$"Actual two-held named pose aimed to selected primary {rightAim:F2}/{leftAim:F2}");
                    heldCasts++;
                }
                int[] after=group.Select(f=>f.Hp).ToArray();float sp=energy;
                ClearAudio();recovery=0;CastTechnique(id);Silent("cooldown");
                Need(group.Select(f=>f.Hp).SequenceEqual(after)&&Near(energy,sp),"blocked cooldown no second hit");
                await Wait(.20f);
                Need(GodotObject.IsInstanceValid(cue)&&((ShaderMaterial)cue.MaterialOverride!).GetShaderParameter("phase").AsSingle()>.08f,
                    "same actual progressing transient");
                await Wait(id==11?.46f:.70f);await Frames();
                Silent("no later audio for visual contact/retirement");
                Need(!GodotObject.IsInstanceValid(cue)&&group.Select(f=>f.Hp).SequenceEqual(after),
                    "same actual .58/.82 s retirement, no late attack");
                GD.Print($"LOS LOBOS ACTUAL id={id} peak={test.Peak} primary={before[0]-main.Hp} count={test.Count}");
                cases++;total+=test.Count;
            }
            Need(cases==7&&total==19&&heldCasts==7&&resources.All(r=>r!=0),
                "Actual singleton/capped both stage and named-held casts");
            // Adversarial stale-focus transaction: actual target object remains
            // selected/valid but is absent from the authoritative recipient list.
            // This is intentionally an isolated defensive fixture state, not
            // asserted to be an accessible normal-play interaction.
            foreach(var f in foes){f.Hp=0;f.A.Root.Hide();}
            var stale=group[0];stale.Hp=stale.Max=hp;stale.A.Root.Show();
            Vector3 originStale=body.Position;
            Vector3 staleAim=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.First(a=>
                ClearTownPath(originStale,originStale+a*3.5f));
            stale.A.Pos=originStale+staleAim*3.5f;ResetFlow();ClearSetup();focus=stale;
            Need(Released&&release.Segunda&&!Friendly(stale)&&!Shielded(stale)&&foes.Remove(stale),"Actual stale reference fixture");
            try
            {
                Array.Clear(extraCooldowns);energy=70;recovery=0;ClearAudio();
                var beforeEmpty=worldActors.GetChildren().OfType<MeshInstance3D>().Select(n=>n.GetInstanceId()).ToHashSet();
                var endArt=j.TechniqueFor(12);CastTechnique(12);
                Hear(Original(5),-5.5f,"actual admitted transaction with no confirmed recipient");
                var empty=worldActors.GetChildren().OfType<MeshInstance3D>().Single(m=>!beforeEmpty.Contains(m.GetInstanceId())&&
                    m.Name.ToString().StartsWith("LosLobosPack_12",StringComparison.Ordinal));
                Need(empty.MaterialOverride is ShaderMaterial emptyMat&&emptyMat.GetShaderParameter("contact_count").AsInt32()==0&&
                    stale.Hp==hp&&Near(energy,70-endArt.Cost)&&Near(extraCooldowns[12],endArt.Cooldown)&&
                    Near(recovery,.28f),"Original neutral launch / zero contacts, unchanged accepted cost/CD");
                ClearAudio();await Wait(.90f);await Frames();Silent("no late empty pack audio");
                Need(!GodotObject.IsInstanceValid(empty)&&stale.Hp==hp,"Empty launch retired with no damage");
            }
            finally{foes.Add(stale);stale.Hp=0;stale.A.Root.Hide();focus=null;}
            // Use the real practice creation flow; this is explicitly
            // unconfirmed and still gets the existing ordinary fallback.
            foreach(var f in foes){f.Hp=0;f.A.Root.Hide();}
            ClearSetup();ResetFlow();Practice();
            Need(practice!=null&&focus==practice,"actual ordinary training dummy");
            Array.Clear(extraCooldowns);energy=70;recovery=0;
            var beforePractice=worldActors.GetChildren().OfType<MeshInstance3D>().Select(n=>n.GetInstanceId()).ToHashSet();
            ClearAudio();CastTechnique(11);Hear(Original(1),-7,"original actual practice opener");
            Need(worldActors.GetChildren().OfType<MeshInstance3D>().Count(m=>!beforePractice.Contains(m.GetInstanceId())&&
                m.Name.ToString().StartsWith("ArrancarSignature_WolfArsenal",StringComparison.Ordinal))==1&&
                !worldActors.GetChildren().OfType<MeshInstance3D>().Any(m=>m.Name.ToString().StartsWith("LosLobosPack_",StringComparison.Ordinal))&&
                practice!.Hp==practice.Max,"Actual practice keeps old non-authoritative fallback, no genuine damage contact pack");
            ClearAudio();await Wait(.68f);await Frames();Silent("practice opener retirement");
            Array.Clear(extraCooldowns);energy=70;recovery=0;
            var practiceBefore=worldActors.GetChildren().OfType<MeshInstance3D>().Select(n=>n.GetInstanceId()).ToHashSet();
            CastTechnique(12);Hear(Original(5),-5.5f,"original actual practice finale");
            Need(practice!.Hp==practice.Max&&Near(energy,44)&&Near(extraCooldowns[12],7)&&
                worldActors.GetChildren().OfType<MeshInstance3D>().Count(m=>!practiceBefore.Contains(m.GetInstanceId())&&
                    m.Name.ToString().StartsWith("ArrancarSignature_WolfArsenal",StringComparison.Ordinal))==1&&
                !worldActors.GetChildren().OfType<MeshInstance3D>().Any(m=>m.Name.ToString().StartsWith("LosLobosPack_",StringComparison.Ordinal)),
                "Actual practice original cue/footprint/cost, no confirmed contact pack");
            EndPractice();ClearAudio();await Wait(.90f);await Frames();Silent("practice retirement");
            Need(File.ReadAllBytes(file).SequenceEqual(saved),"original isolated school save unchanged");
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            GD.Print($"LOS LOBOS AUDIO COMPLETE {cases} actual casts / {total} confirmed contacts, singleton and cap both stages, stale-empty fallback, real practice, blocked controls, baseline={oldAudio}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
