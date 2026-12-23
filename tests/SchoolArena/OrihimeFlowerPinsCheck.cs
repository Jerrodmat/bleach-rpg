using Godot;
using System.IO;

namespace Adventure;

public partial class OrihimeFlowerPinsCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/orihime-pins-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Orihime test");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckOrihimeFlowerPins();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckOrihimeFlowerPins()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        async Task Frames(int n=2){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        bool baseline=OS.GetCmdlineUserArgs().Contains("--orihime-old");
        static bool Live(Node n)
        {
            for(Node? p=n;p!=null;p=p.GetParent())if(p.IsQueuedForDeletion())return false;
            return true;
        }
        static MeshInstance3D[] Find(Actor a,string pattern)=>a.Root.FindChildren(pattern,"MeshInstance3D",true,false)
            .OfType<MeshInstance3D>().Where(Live).OrderBy(m=>m.Name.ToString()).ToArray();
        static MeshInstance3D[] Pins(Actor a)=>Find(a,"Canon_Orihime_Pin*");
        static MeshInstance3D[] Spirits(Actor a)=>Find(a,"Canon_Orihime_Spirit_*");
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        static bool Finite(Vector3 v)=>float.IsFinite(v.X+v.Y+v.Z);
        static Vector3[] Geometry(MeshInstance3D m)
        {
            Need(m.Mesh!=null&&m.Mesh.GetSurfaceCount()==1&&m.VisibilityRangeEnd==48&&
                m.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true},"actual bounded original mesh");
            var v=m.Mesh!.GetFaces();
            Need(v.Length>0&&v.Length%3==0&&v.All(Finite),"actual finite geometry");
            return v;
        }
        void CheckParts(Actor actor,Node3D head,MeshInstance3D[] pins,MeshInstance3D[] spirits)
        {
            Need(pins.Length==2&&spirits.Length==6&&
                pins.Concat(spirits).Select(p=>p.GetInstanceId()).Distinct().Count()==8,
                "two actual pins + six truly separate owned spirits");
            foreach(var p in pins)
            {
                var face=Geometry(p);var box=p.GetAabb();
                Need(p.GetParent()==head&&face.Length==900&&box.Size.X>.075f&&box.Size.X<.13f&&
                    box.Size.Y>.074f&&box.Size.Y<.13f&&box.Size.Z<.075f&&
                    p.Position.X!=0&&Mathf.Abs(Mathf.Abs(p.Position.X)-.158f)<.001f&&
                    p.GlobalPosition.DistanceTo(head.ToGlobal(p.Position))<.002f,
                    "actual fitted six-petal clasp on animated temple");
            }
            Need(pins[0].Position.X<0&&pins[1].Position.X>0,"both physical head pins, not same side");
            int total=0;var hashes=new HashSet<int>();
            foreach(var spirit in spirits)
            {
                var raw=Geometry(spirit);var box=spirit.GetAabb();
                var hash=new HashCode();
                foreach(var p in raw)hash.Add(p.Snapped(Vector3.One*.0001f));
                Need(hashes.Add(hash.ToHashCode())&&raw.Length>1400&&raw.Length<2100&&
                    box.Size.Y>.28f&&box.Size.Y<.48f&&box.Size.X>.16f&&box.Size.X<.36f&&
                    box.Size.Z>.075f&&box.Size.Z<.19f,"spirit lacks actual miniature body/wing geometry or repeats another");
                total+=raw.Length;
                Need(spirit.GetParent() is Node3D owner&&owner.GetParent()==actor.Root&&
                    spirit.GlobalPosition.DistanceTo(actor.Root.ToGlobal(spirit.Position))<.002f&&
                    spirit.Position.Y>1.1f&&spirit.Position.Y<2.1f&&
                    new Vector2(spirit.Position.X,spirit.Position.Z).Length()<1.2f,
                    "actual owner-bound spirit, not a duplicate combat follower");
                Need(spirit.FindChildren("*","CollisionObject3D",true,false).Count==0,"spirit became a combat body");
            }
            Need(total<=12000,"six-part presentation budget");
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            string file=ProjectSettings.GlobalizePath("user://flower-pins.json");
            File.WriteAllText(file,"{\"Route\":4,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            j=Journey.Load(file);int index=Array.FindIndex(j.Schools,s=>s.Name=="Flower Pins");
            Need(index>=0&&j.Study(index)&&j.ReleaseUnlocked&&j.EquipTalent(Talent.None)&&j.Save(file),
                "actual stable Fullbring school and save");
            byte[] saved=File.ReadAllBytes(file);
            j=Journey.Load(file);
            var school=j.ActiveSchool!;
            Need(school.Name=="Flower Pins"&&school.Title=="Shun Shun Rikka"&&
                j.TechniqueName(11)=="Petal Screen"&&j.TechniqueName(12)=="Mending Bloom","saved identity unchanged");
            var first=j.TechniqueFor(11);var last=j.TechniqueFor(12);
            int expectedHeal=Math.Max(23,(23*j.BaseHp+150)/300);
            GD.Print($"ORIHIME AUTHORED BaseHp={j.BaseHp}; {first.Name} range={first.Range} cost={first.Cost} ward={first.Ward} heal={first.Heal}; {last.Name} range={last.Range} cost={last.Cost} ward={last.Ward} heal={last.Heal}, expected scaled heal={expectedHeal}");
            Need(first.Range==13&&first.Cost==17&&first.Ward==2&&last.Range==5&&last.Cost==25&&
                school.Finale.Heal==23&&last.Heal==expectedHeal,
                $"existing real ward/heal/price unchanged (baseHeal={school.Finale.Heal}, actual={last.Heal}, expected={expectedHeal})");
            int stageCount=0;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var look=Look.Portrait(4,female).Style with{Build=build,Hair=build==Look.Broad?8:6};
                var actor=new Actor(this,4,"Six flowers QA",look:look);
                try
                {
                    var head=actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot");
                    var socket=actor.Rig.WeaponSocket;
                    var headIds=head.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                    var oldFace=head.GetChildren().OfType<Node3D>().ToDictionary(n=>n,n=>n.Visible);
                    var socketIds=socket.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                    var scale=head.Scale;var packed=look.Pack();
                    var state=new ReleaseState();state.Land(true,false,false,false);
                    Need(state.Start(j)&&state.Remaining==12f&&!state.Advance(j),"real existing basic Fullbring");
                    foreach(int progress in new[]{0,Journey.AttunementGoal})
                    {
                        var vis=new ReleaseVisual(4,school.Motif,school.Pattern,0,index,Progress:progress);
                        Need(vis.At(0)==Manifestation.Fullbring&&ReleaseVisual.Read(4,vis.Flags(.7f),out _)==vis,
                            "actual existing attunement / party stage");
                        actor.WearRelease(vis,0);await Frames();
                        var held=socket.GetNode<Node3D>("SpiritEdge");
                        if(baseline)
                        {
                            Need(held.GetChildCount()==1&&Pins(actor).Length==0&&Spirits(actor).Length==0,
                                "old flower wand attached on actual hand");
                            actor.ClearRelease();await Frames();stageCount++;continue;
                        }
                        var pins=Pins(actor);var spirits=Spirits(actor);
                        Need(held.GetChildCount()==0&&head.GetChildCount()==headIds.Count+2&&pins.Length==2&&
                            spirits.Length==6&&pins.All(p=>p.Scale.X<.01f),"no generic wand, actual native gathered six-part regalia");
                        for(int f=1;f<=60;f++)
                        {
                            actor.AdvanceRelease(1/60f);actor.Pose(f/60f,1/60f,false);
                        }
                        await Frames();
                        Need(pins.Concat(spirits).All(m=>m.IsVisibleInTree()&&Near(m.Scale.X,1))&&
                            oldFace.All(p=>p.Key.Visible==p.Value)&&head.Scale==scale,"hairpin on actual face, no skin/hair mask");
                        CheckParts(actor,head,pins,spirits);
                        var start=spirits.Select(m=>m.Position).ToArray();
                        actor.Root.Position=new(.6f,.8f,-.9f);actor.Root.Rotation=Vector3.Up*.85f;actor.InAir=true;
                        actor.LocalMotion=new(3,0,1);actor.BeginStrike(2,aerial:true);
                        for(int f=1;f<=36;f++)
                        {
                            actor.Pose(1+f/60f,1/60f,true);actor.AdvanceRelease(1/60f);
                        }
                        await Frames();CheckParts(actor,head,pins,spirits);
                        Need(spirits.Zip(start,(m,p)=>m.Position.DistanceTo(p)).Max()>.15f,
                            "living actual owner-local spirit motion frozen");
                        actor.CancelStrike();actor.InAir=false;actor.LocalMotion=Vector3.Zero;
                        // Exact same-frame resculpt + owner disposal, both
                        // head-attached and root-attached costume parts.
                        actor.RegaliaFx!.Change(.95f);
                        var nextPins=Pins(actor);var nextSpirits=Spirits(actor);
                        Need(pins.Concat(spirits).All(n=>n.IsQueuedForDeletion())&&
                            nextPins.Concat(nextSpirits).All(n=>!pins.Contains(n)&&!spirits.Contains(n))&&
                            nextPins.Length==2&&nextSpirits.Length==6,"resculpt stale or duplicated owned nodes");
                        await Frames();CheckParts(actor,head,nextPins,nextSpirits);
                        actor.RegaliaFx!.Fold();actor.AdvanceRelease(.42f);
                        Need(nextPins.Concat(nextSpirits).All(m=>m.Scale.X<.15f),"same true fold animation");
                        actor.AdvanceRelease(.60f);await Frames();
                        Need(actor.RegaliaFx==null&&pins.Concat(spirits).Concat(nextPins).Concat(nextSpirits)
                            .All(n=>!GodotObject.IsInstanceValid(n))&&
                            head.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet().SetEquals(headIds)&&
                            socket.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet().SetEquals(socketIds)&&
                            oldFace.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Visible==p.Value)&&
                            head.Scale==scale&&look.Pack().SequenceEqual(packed),"fold/refit/save ownership leak");
                        GD.Print($"ORIHIME STAGE PASS female={female} body={build} attunement={progress}");
                        stageCount++;
                    }
                }
                finally{actor.Root.QueueFree();await Frames();}
            }

            Need(stageCount==12,"actual all 12 native rig-stage checks");
            // Actual world casts through existing player/Expedition route,
            // not an isolated manual 'cast' flag or fabricated ward.
            j.StartTestRun();wardrobe=Wardrobe.Starter(4);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            Build();SetupNetwork();await Frames(4);
            body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            release=new();EndRegalia();ResetFlow();ResetReiatsu();
            guard=false;ward=dodge=dash=recovery=0;time=20;life=MaxLife;energy=100;saveAt=0;
            Array.Clear(cooldown);Array.Clear(extraCooldowns);
            foreach(var f in foes)
            {f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;f.Hp=0;f.A.Root.Hide();}
            var origin=body.Position;
            var dir=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}
                .FirstOrDefault(a=>ClearTownPath(origin,origin+a*3f));
            Need(dir!=Vector3.Zero,"actual open terrain");
            var target=foes[2];target.Hp=target.Max=100000;target.A.Pos=origin+dir*3f;
            target.CastUntil=0;target.A.Root.Show();
            Need(!Friendly(target)&&!Shielded(target)&&!target.Heavyweight&&!target.ContractElite,"actual ordinary eligible target");
            focus=target;yaw=Facing(dir);player.Root.Rotation=Vector3.Up*yaw;
            release.Land(true,false,false,false);ActivateRelease();
            Need(Released&&ward==0,"V alone did not make a real ward");
            player.AdvanceRelease(1f);await Frames();
            if(baseline)
            {
                var oldRoot=player.Root.GetNode<Node3D>("Manifestation");
                var oldBarrier=oldRoot.GetChildren().OfType<MeshInstance3D>().Where(m=>m.Mesh!=null)
                    .Single(m=>m.MaterialOverride is StandardMaterial3D&&m.GetAabb().Size.X>1.7f&&m.GetAabb().Size.Y>1.3f);
                GD.Print($"ORIHIME OLD actual barrier mesh width={oldBarrier.GetAabb().Size.X:F2} while authoritative ward={ward}");
            }
            float idleZ=baseline?0:Spirits(player).Average(m=>m.Position.Z);
            var open=j.TechniqueFor(11);var finish=j.TechniqueFor(12);
            int Power(Technique art)=>j.FactionStrike((int)art.Shape,
                j.Stats.Damage(art.Damage(j.Power),j.AttackStat(school.Stat,Released,release.Segunda)),false);
            float sp=70;energy=sp;recovery=0;int hp=target.Hp;
            CastTechnique(11);
            Need(hp-target.Hp==Power(open)&&Near(energy,sp-open.Cost)&&Near(ward,open.Ward)&&
                Near(extraCooldowns[11],open.Cooldown)&&Near(recovery,.28f),
                "actual Petal Screen ward/damage/resource/cooldown unchanged");
            if(!baseline)
            {
                player.AdvanceRelease(0);
                float castZ=Spirits(player).Average(m=>m.Position.Z);
                Need(castZ<-.40f&&idleZ-castZ>.30f,"actual cast cue gathers six native spirits, not phantom target");
            }
            time+=.5f;player.CancelStrike();recovery=0;ward=0;ClearSetup();focus=target;
            life=MaxLife-finish.Heal-12;float hpBefore=life;sp=energy;hp=target.Hp;
            Need(life>0&&MaxLife-life>=finish.Heal,"actual uncapped scaled heal fixture");
            CastTechnique(12);
            Need(hp-target.Hp==Power(finish)&&Near(energy,sp-finish.Cost)&&Near(life,hpBefore+finish.Heal)&&
                Near(extraCooldowns[12],finish.Cooldown)&&Near(recovery,.28f),
                "actual Mending Bloom heal/damage/resource/cooldown unchanged");
            if(!baseline)
            {
                player.AdvanceRelease(0);
                Need(Spirits(player).Average(m=>m.Position.Z)<-.40f&&Spirits(player).Length==6,
                    "actual Mending Bloom cast still uses six native spirits");
            }
            Need(File.ReadAllBytes(file).SequenceEqual(saved),"isolated original save unchanged");
            // Let Godot retire actual transient cast effects and dummy audio.
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"Actual isolated sound owner retired");
            GD.Print($"ORIHIME COMPLETE stages={stageCount} two real world casts ward/heal parity baseline={baseline}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
