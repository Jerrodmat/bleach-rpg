using Godot;
using System.IO;

namespace Adventure;

public partial class WritDutyCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/writ-duty-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Writ Duty test.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckWritDuty();}).CallDeferred();
    }
}

public partial class Expedition
{
    protected async Task CheckWritDuty()
    {
        const int tier=26;const float dt=1f/60;
        static void Need(bool pass,string message){if(!pass)throw new InvalidOperationException(message);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});
            await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});
            await Frames(2);
        }
        async Task Click(string text)
        {
            var button=panel!.FindChildren("*","Button",true,false).OfType<Godot.Button>()
                .Single(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&!b.Disabled&&
                    b.Text.Contains(text,StringComparison.Ordinal));
            button.EmitSignal(Godot.Button.SignalName.Pressed);
            await Frames(3);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string path=ProjectSettings.GlobalizePath("user://writ-duty.json");
            File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(new{
                Route=1,Awakened=true,Level=26,Training=3,OriginStep=3,Realm=1,Cleared=3
            }));
            j=Journey.Load(path);j.StartTestRun();wardrobe=Wardrobe.Starter(1);
            // Real sequential checkpoint progression unlocks the selected
            // contract, instead of forging the receipt array.
            for(int t=8;t<tier;t+=2)
            {
                j.Travel(Contracts.Get(t).Realm);
                for(int wave=0;wave<3;wave++)Need(j.CreditContract(t,wave)!="","unlock prerequisite "+t);
            }
            j.Travel(1);
            Need(j.ContractUnlocked(tier)&&j.ContractStep(tier)==0&&!j.ContractCleared(tier),"actual eligible first clear");
            Build();SetupNetwork();await Frames(4);
            int tokens=j.ContractTokens(1);
            void Place(Vector3 p)
            {
                body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();world.Stream(p,Vector3.Zero);
            }
            Foe[] Pack()=>foes.Where(f=>f.ContractKind>=0&&f.Hp>0).ToArray();
            void Kill(Foe f)
            {
                var direction=new[]{Vector3.Back,Vector3.Forward,Vector3.Left,Vector3.Right}
                    .FirstOrDefault(v=>ClearTownPath(f.A.Pos+v*2.2f,f.A.Pos));
                Need(direction!=Vector3.Zero,"actual accepted contract path");
                Place(f.A.Pos+direction*2.2f);focus=f;yaw=Facing(-direction);
                // Preserve actual cast cost, targeting and accepted damage;
                // shorten only terminal health instead of injecting power.
                f.Hp=1;guard=false;recovery=dodge=0;energy=100;cooldown[0]=0;
                Attack(1);
                Need(f.Hp<=0&&cooldown[0]>0,"actual core art defeats contract actor");
                focus=null;
            }
            await Press(Key.F2);Need(panel!=null,"actual normal contract board");
            await Click("Deploy   /");
            Need(ContractActive&&writDuty==null&&Pack().Length==2,"standard route keeps original spawn");
            await Press(Key.F2);await Click("Leave hunt");
            Need(j.ContractStep(tier)==0&&j.ContractTokens(1)==tokens,"leaving standard route does not award");
            Place(new Vector3(0,0,8));ResetFlow();await Frames(3);

            await Press(Key.F2);await Click("Enter courtyard duty");
            Need(writDuty is {Room:0,Entered:true}&&Pack().Select(f=>f.ContractKind).SequenceEqual(new[]{5,5}),
                "actual duty entry retains authored first pack");
            await Frames(4);
            bool initialArt=WritCourtyardArt.Enabled;
            Need(initialArt==OS.GetCmdlineUserArgs().Contains("writ-courtyard-art"),"Writ art literal default off");
            var meshCache=new Dictionary<int,Mesh>();
            int artChecks=0;
            async Task CheckArtRoom(int step)
            {
                // Isolate visual rebuilds in the same actual loaded room,
                // with no progress writes, while comparing physical rays
                // and capsule sweeps directly old/new.
                world.Stream(WritGateSite,Vector3.Zero);await Frames(4);
                var duty=writDuty!;int integrity=duty.Integrity,receipt=j.ContractStep(tier);
                bool entered=duty.Entered;var pack=Pack();int currentTokens=j.ContractTokens(1);
                async Task<(Vector3[],Vector3[],string,bool)> Sample(bool art)
                {
                    WritCourtyardArt.Enabled=art;ClearWritRoom();await Frames(3);
                    BuildWritRoom();await Frames(3);
                    var gate=writRoom!.GetNode<Node3D>("WritThreshold");
                    Need(gate.Position==WritGateSite&&writDoorMark!.GetParent()==gate&&
                        writDoorMark.Mesh is TorusMesh torus&&torus.OuterRadius==1.28f&&
                        writDoorMark.Position==new Vector3(0,.12f,0)&&writDoorText!.Position.Y==4.5f&&
                        writDoorMark.Visible==!entered,
                        "actual original threshold center, radius, label and visibility");
                    Need(!writRoom.FindChildren("*","",true,false).Any(n=>n is CollisionObject3D||n is Light3D),
                        "spectral room art is non-solid, no new lighting owner");
                    var sculpt=gate.GetNodeOrNull<MeshInstance3D>("WritSpectralFolds");
                    Need(gate.GetChildren().OfType<MeshInstance3D>().Count()==(art?2:11)&&
                        (sculpt!=null)==art,"actual old ten gate primitives replaced by one surface");
                    if(art)
                    {
                        Need(sculpt!.Mesh is ArrayMesh am&&am.GetSurfaceCount()==1&&
                            sculpt.MaterialOverride is StandardMaterial3D m&&m.VertexColorUseAsAlbedo&&
                            m.Transparency==BaseMaterial3D.TransparencyEnum.Alpha&&!m.EmissionEnabled&&
                            sculpt.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off,
                            "actual single translucent suspended gate surface");
                        using var ar=sculpt.Mesh.SurfaceGetArrays(0);
                        var v=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                        var tags=ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
                        var norm=ar[(int)Mesh.ArrayType.Normal].AsVector3Array();
                        var colors=ar[(int)Mesh.ArrayType.Color].AsColorArray();
                        GD.Print($"WRIT ART arrays room={step} v={v.Length} uv2={tags.Length} normals={norm.Length} colors={colors.Length} distinct={colors.Distinct().Count()} alphaRange={colors.Select(c=>c.A).DefaultIfEmpty(-1f).Min():F8}..{colors.Select(c=>c.A).DefaultIfEmpty(-1f).Max():F8} alpha=[{string.Join(",",colors.Select(c=>c.A).Distinct().OrderBy(a=>a).Select(a=>a.ToString("F8")))}]");
                        // Godot 4.8 ARRAY_COLOR packs linear RGBA into uint8 per channel;
                        // .78 becomes floor(.78*255)/255. Only one byte of tolerance.
                        Need(v.Length==(step==1?428:392)*3&&
                            v.Length==tags.Length&&v.Length==norm.Length&&v.Length==colors.Length&&
                            colors.All(c=>Mathf.Abs(c.A-.78f)<=1.001f/255f)&&colors.Distinct().Count()>=5,
                            $"actual dimensional spectral vertex budget room={step} triangles={v.Length/3}");
                        Need(v.Min(p=>p.Y)>1&&v.Max(p=>p.Y)>7.25f&&v.Max(p=>p.Y)<7.8f&&
                            v.Min(p=>p.X)<-6.35f&&v.Max(p=>p.X)>6.35f&&v.Max(p=>Mathf.Abs(p.X))<6.6f&&
                            v.Where(p=>p.Y<5.5f).All(p=>Mathf.Abs(p.X)>3.5f),
                            "actual broad elevated silhouette, open scenery and label/player clearance");
                        Need(tags.Count(q=>q.X==0)==264*3&&tags.Count(q=>q.X==1)==56*3&&
                            tags.Count(q=>q.X==step+2)==(step==1?108:72)*3&&
                            tags.Where(q=>q.X==step+2).Select(q=>q.Y).Distinct().Count()==(step==1?3:2),
                            "actual six paper wings, two broken eaves, and distinct room crest");
                        for(int i=0;i<v.Length;i+=3)
                            Need((v[i+1]-v[i]).Cross(v[i+2]-v[i]).Normalized().Dot(norm[i])<-.98f,
                                "actual clockwise dimensional gate winding");
                        if(meshCache.TryGetValue(step,out var cached))Need(sculpt.Mesh==cached,"actual same room cached native surface");
                        else meshCache.Add(step,sculpt.Mesh);
                        GD.Print($"WRIT ART room={step} actual gate triangles={v.Length/3} dimensions={sculpt.Mesh.GetAabb().Size}");
                    }
                    if(step==1)
                    {
                        var ward=writRoom.GetNode<Node3D>("ArchiveWrit");
                        Need(ward.Position==WritWardSite&&writWardText!.Position.Y==2.38f&&
                            ward.GetChildren().OfType<MeshInstance3D>().Count()==7&&
                            ward.GetChildren().OfType<MeshInstance3D>().Any(n=>n.Mesh is TorusMesh ring&&ring.OuterRadius==1.08f),
                            "actual original warrant site/book, radius and label remain");
                        for(int i=0;i<3;i++)
                        {
                            var seal=writSeals[i]!;
                            Need(seal.GetParent()==ward&&seal.Position==new Vector3((i-1)*.28f,1.31f,.07f)&&
                                Mathf.Abs(seal.RotationDegrees.Z-(i-1)*9)<.01f&&seal.Visible==(i<integrity),
                                "actual original individual integrity owner position, tilt and visibility");
                            if(!art){Need(seal.Mesh is BoxMesh,"actual old stamp shape");continue;}
                            Need(seal.Mesh is ArrayMesh sm&&sm.GetSurfaceCount()==1&&seal.Mesh==writSeals[0]!.Mesh,
                                "actual three shared fitted parchment reliefs, no extra draw slots");
                            using var a=seal.Mesh.SurfaceGetArrays(0);
                            var v=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();var t=a[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
                            Need(v.Length==64*3&&v.Min(p=>p.Y)==-.43f&&v.Max(p=>p.Y)==.43f&&
                                t.Count(q=>q.X==5)==36*3&&t.Count(q=>q.X==6)==28*3,
                                "actual dimensional parchment and fitted stamp geometry");
                        }
                    }
                    var rays=new List<Vector3>();
                    foreach(float x in new[]{-5f,0,5f})
                    foreach(float z in new[]{-2f,2f})
                    {
                        Vector3 p=WritGateSite+new Vector3(x,0,z);
                        using var q=PhysicsRayQueryParameters3D.Create(p+Vector3.Up*9,p+Vector3.Down*2,1,[body.GetRid()]);
                        using var hit=GetWorld3D().DirectSpaceState.IntersectRay(q);
                        Need(hit.Count>0&&Mathf.Abs(hit["position"].AsVector3().Y)<.05f,
                            $"actual open threshold ground ray room{step} {p}");
                        rays.Add(hit["position"].AsVector3());
                    }
                    var paths=new List<Vector3>();
                    var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
                    cap.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
                    AddChild(cap);cap.AddCollisionExceptionWith(body);await Frames(2);
                    try
                    {
                        foreach(float x in new[]{-5f,0,5f})
                        foreach(float y in new[]{.11f,5f})
                        {
                            Vector3 p=WritGateSite+new Vector3(x,y,3f);
                            cap.Position=p;cap.ResetPhysicsInterpolation();var delta=Vector3.Forward*6;
                            using var collision=cap.MoveAndCollide(delta);
                            Need(collision==null&&cap.Position.DistanceTo(p+delta)<.002f,
                                $"actual ground/air threshold capsule path room{step} {p} -> {cap.Position}");
                            paths.Add(cap.Position);
                        }
                    }
                    finally{cap.QueueFree();await Frames(3);}
                    Need(writDuty==duty&&duty.Entered==entered&&duty.Integrity==integrity&&
                        j.ContractStep(tier)==receipt&&j.ContractTokens(1)==currentTokens&&Pack().SequenceEqual(pack),
                        "actual fixture art rebuild and physics do not advance quest, seals, actors or rewards");
                    return(rays.ToArray(),paths.ToArray(),writDoorText!.Text,writDoorMark.Visible);
                }
                try
                {
                    var old=await Sample(false);var current=await Sample(true);
                    Need(old.Item1.SequenceEqual(current.Item1)&&old.Item2.Zip(current.Item2).All(pair=>
                        pair.First.DistanceTo(pair.Second)<.002f)&&old.Item3==current.Item3&&old.Item4==current.Item4,
                        "actual native old/new threshold rays, capsule sweeps, prompt and ring match");
                    artChecks++;
                }
                finally
                {
                    WritCourtyardArt.Enabled=initialArt;ClearWritRoom();await Frames(3);
                    BuildWritRoom();await Frames(3);
                }
            }
            await CheckArtRoom(0);
            foreach(var f in Pack())Kill(f);
            TickContracts();
            Need(contractStep==1&&j.ContractStep(tier)==1&&Pack().Length==0&&
                writDuty is {Room:1,Entered:false}&&writDoorMark is {Visible:true},"first receipt, next threshold closed");
            TickContracts();TickContracts();
            await Press(Key.E);
            Need(j.ContractStep(tier)==1&&Pack().Length==0&&writDuty is {Entered:false},
                "actual remote E cannot enter or grant phantom second reward");
            Need(panel==null,"remote room E did not open unrelated menu");

            async Task EnterGate(int step,int kind)
            {
                Need(contractStep==step&&writDuty is {Entered:false},"actual room waiting "+step);
                await CheckArtRoom(step);
                Place(WritGateSite);await Frames(3);
                Need(StoryPrompt().StartsWith("E Enter"),"actual story interaction prompt at threshold");
                await Press(Key.E);
                Need(writDuty!.Entered&&Pack().Length==1&&Pack()[0].ContractKind==kind&&
                    writDoorMark is {Visible:false},"actual E at near threshold spawns authored foe once");
                await Press(Key.E);
                Need(Pack().Length==1,"second actual E does not duplicate spawn");
                await Frames(2);
            }
            await EnterGate(1,6);
            var mag=Pack()[0];
            float hp=life=MaxLife;
            void Seal(Foe f,bool nearWrit)
            {
                var site=ContractSite(tier,1);
                f.A.Pos=site;f.Delay=0;f.LastCastAt=0;ClearWarning(f);f.Recover();
                var aim=nearWrit?WritWardSite:site+Vector3.Right*5;
                Place(aim);focus=f;guard=false;dodge=ward=recovery=0;evadeUntil=0;time+=dt;
                Need(Engaged(f)&&ClearTownPath(f.A.Pos,aim),"actual Magistrate aim corridor");
                TickContractFoe(f,dt);
                Need(f.Windup>0&&WritWardInWarning(f)==nearWrit,
                    "actual warning predicts whether warrant is threatened");
                Need(ContractThreatHint()!.Contains("Warrant threatened")==nearWrit,
                    "truthful objective cue");
                var exit=site+Vector3.Back*7;
                Place(exit);
                Need(!InsideAttack(f),"player exited the actual mark");
                int n=0;while(f.Windup>0&&n++<100){time+=dt;TickContractFoe(f,dt);}
                Need(f.Windup==0&&n<100&&Mathf.IsEqualApprox(life,hp),"original player hit avoided");
            }
            Seal(mag,true);
            Need(writDuty is {Integrity:2,Failed:false}&&writSeals.Count(x=>x is {Visible:true})==2,
                "actual seal strike removes one visible warrant seal");
            Seal(mag,true);Seal(mag,true);
            Need(writDuty is {Failed:true,Integrity:0}&&j.ContractStep(tier)==1,"three real strikes fail only room");
            var oldRoom=writRoom;
            TickContracts();await Frames(3);
            Need(contractStep==1&&j.ContractStep(tier)==1&&writDuty is {Entered:false,Integrity:3}&&Pack().Length==0&&
                !GodotObject.IsInstanceValid(oldRoom),"failure resets only current checkpoint and retires old art");
            GD.Print("WRIT DUTY FAILURE PASS · previous receipt kept, three real strikes");

            await EnterGate(1,6);
            mag=Pack()[0];hp=life=MaxLife;
            Seal(mag,false);
            Need(writDuty is {Integrity:3}&&writSeals.Count(x=>x is {Visible:true})==3,
                "real safe lure preserves all seals");
            // Legitimate heavy interrupt path is the existing Magistrate
            // reaction; it clears the actual cast and never damages the writ.
            var site2=ContractSite(tier,1);
            mag.A.Pos=site2;mag.Delay=0;mag.LastCastAt=0;
            Place(WritWardSite);focus=mag;time+=dt;TickContractFoe(mag,dt);
            Need(WritWardInWarning(mag),"second actual seal aimed at the warrant");
            ContractHit(mag,0,true,body.Position);
            Need(mag.Warning==null&&mag.Exposed&&writDuty!.Integrity==3,
                "original heavy finisher resolution protects warrant");
            Kill(mag);TickContracts();
            Need(contractStep==2&&j.ContractStep(tier)==2&&writDuty is {Entered:false}&&Pack().Length==0,
                "actual preserved writ allows ordinary second receipt");
            await EnterGate(2,7);
            var final=Pack()[0];Kill(final);var exitRoom=writRoom;TickContracts();await Frames(3);
            Need(!ContractActive&&writDuty==null&&writRoom==null&&!GodotObject.IsInstanceValid(exitRoom)&&
                j.ContractCleared(tier)&&j.ContractStep(tier)==0&&j.ContractUnlocked(28)&&j.ContractTokens(1)==tokens+1,
                "same three checkpoints, one regional token, next unlock and exit cleanup");
            TickContracts();
            Need(j.ContractTokens(1)==tokens+1,"no duplicate reward");
            Need(artChecks==4&&meshCache.Count==3,"actual three distinct rooms and retry art cached");
            GD.Print("WRIT DUTY COMPLETE · standard control, gated rooms, real destructible objective, original reward · actual 24 matched rays/24 capsule paths, three crests/retry");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
