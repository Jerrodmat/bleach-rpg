using Godot;
using System.IO;

namespace Adventure;

public partial class RoyalTorrentMantleCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/royal-torrent-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Royal torrent test");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckRoyalTorrent();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckRoyalTorrent()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        async Task Frames(int n=2){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        bool baseline=OS.GetCmdlineUserArgs().Contains("--royal-old");
        static MeshInstance3D[] Mantle(Actor a)=>a.Root.FindChildren("Canon_Royal_Torrent*","MeshInstance3D",true,false)
            .OfType<MeshInstance3D>().Where(m=>!m.IsQueuedForDeletion()).OrderBy(m=>m.Name.ToString()).ToArray();
        static int CheckPanel(MeshInstance3D part,bool main)
        {
            Need(part.Mesh!=null&&part.Mesh.GetSurfaceCount()==1&&part.VisibilityRangeEnd==48&&
                part.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,EmissionEnabled:false},
                "One actual bounded native dark cloth panel");
            using var d=part.Mesh!.SurfaceGetArrays(0);
            var v=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var ix=d[(int)Mesh.ArrayType.Index].AsInt32Array();
            var c=d[(int)Mesh.ArrayType.Color].AsColorArray();
            int clothVertices=main?338:234,clothIndices=main?2016:1392,paintIndices=main?864:576;
            int eyes=main?9:4;
            Need(v.Length==clothVertices+49*eyes&&ix.Length==clothIndices+252*eyes&&c.Length==v.Length&&
                v.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&ix.All(i=>i>=0&&i<v.Length),
                "Bounded exact panel and eye geometry");
            var edges=new Dictionary<(int,int),int>();
            void E(int a,int b){var k=(Math.Min(a,b),Math.Max(a,b));edges[k]=edges.GetValueOrDefault(k)+1;}
            for(int i=0;i<clothIndices;i+=3)
            {
                int a=ix[i],b=ix[i+1],e=ix[i+2];
                Need(a<clothVertices&&b<clothVertices&&e<clothVertices&&
                    (v[b]-v[a]).Cross(v[e]-v[a]).LengthSquared()>1e-15f,"Degenerate closed cloth strip");
                E(a,b);E(b,e);E(e,a);
            }
            Need(edges.Values.All(n=>n==2),"Not a connected solid cloth shell");
            Need(c.Take(clothVertices).All(p=>p.R<.3f&&p.G<.3f&&p.B<.3f)&&
                c.Skip(clothVertices).Count(p=>p.IsEqualApprox(new Color("dcd3ce")))==12*eyes,
                "Black folded body and individual pale embedded eyes");
            // Native projected eye vertices actually sit 6-14 mm above
            // existing triangulated back cloth, not floating halo props.
            for(int n=clothVertices;n<v.Length;n++)
            {
                var p=v[n];float front=float.NegativeInfinity;
                for(int z=0;z<paintIndices;z+=3)
                {
                    var a=v[ix[z]];var b=v[ix[z+1]];var e=v[ix[z+2]];
                    var u=new Vector2(b.X-a.X,b.Y-a.Y);var w=new Vector2(e.X-a.X,e.Y-a.Y);
                    var q=new Vector2(p.X-a.X,p.Y-a.Y);
                    float det=u.Cross(w);if(Mathf.Abs(det)<1e-9f)continue;
                    float x=q.Cross(w)/det,y=u.Cross(q)/det;
                    if(x<-.0002f||y<-.0002f||x+y>1.0002f)continue;
                    front=Mathf.Max(front,a.Z+x*(b.Z-a.Z)+y*(e.Z-a.Z));
                }
                float gap=p.Z-front;
                Need(float.IsFinite(gap)&&gap>.0045f&&gap<.016f,"Detached/intersecting torrent eye relief "+gap);
            }
            var box=part.GetAabb();
            Need(main?box.Size.X>.91f&&box.Size.X<1.10f&&box.End.Y>.81f&&box.Position.Y<-.47f&&box.Position.Z>.15f:
                box.Size.X>.35f&&box.Size.X<.71f&&box.Position.Y<-.84f&&box.Position.Y>-1.07f&&box.End.Z<.57f,
                "True tailored black mantle / tail silhouette bounds");
            Need(part.FindChildren("*","CollisionObject3D",true,false).Count==0,"Cosmetic shadow became collision body");
            return eyes;
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            string path=ProjectSettings.GlobalizePath("user://royal-torrent.json");
            File.WriteAllText(path,"{\"Route\":2,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Realm\":1,\"Cleared\":3,\"SurveyRank\":2}");
            j=Journey.Load(path);
            int index=Array.FindIndex(j.Schools,x=>x.Name=="Forked Future");
            Need(index>=0&&j.Study(index)&&j.ReleaseUnlocked&&j.FinalFormUnlocked&&j.VollstandigUnlocked&&
                j.EquipTalent(Talent.None)&&j.Save(path),"Actual earned saved Forked Future");
            byte[] saved=File.ReadAllBytes(path);j=Journey.Load(path);var school=j.ActiveSchool!;
            Need(school.Name=="Forked Future"&&j.TechniqueName(11)=="First Omen"&&j.TechniqueName(12)=="Chosen Ending",
                "Existing stable school / skill identity");
            int stages=0,eyes=0,nocks=0;
            foreach(bool female in new[]{false,true})foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var look=Look.Portrait(2,female).Style with{Build=build,Hair=8};
                var actor=new Actor(this,2,"Royal torrent QA",look:look);
                try
                {
                    var upper=actor.Rig.UpperBodyPivot;
                    var head=upper.GetNode<Node3D>("head_pivot");var socket=actor.Rig.WeaponSocket;
                    var baselineUpper=upper.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                    var baselineHead=head.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                    var baselineSocket=socket.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                    var packed=look.Pack();var size=actor.Root.Scale;var chest=upper.Scale;var headScale=head.Scale;
                    var strings=socket.FindChildren("*","MeshInstance3D",true,false)
                        .OfType<MeshInstance3D>().Where(actor.BowString).ToArray();
                    Need(strings.Length==2,"actual native bow strings");
                    float time=0;
                    void CheckBow()
                    {
                        float scale=actor.RegaliaFx!.BowScale;
                        bool End(MeshInstance3D s,Vector3 target)
                        {
                            var tr=s.GlobalTransform;return(tr.Origin+tr.Basis.Y*.5f).DistanceTo(target)<.005f||
                                (tr.Origin-tr.Basis.Y*.5f).DistanceTo(target)<.005f;
                        }
                        Need(strings.All(s=>s.Visible)&&strings.Any(s=>End(s,socket.ToGlobal(new Vector3(0,-.816f,.118f)*scale)))&&
                            strings.Any(s=>End(s,socket.ToGlobal(new Vector3(0,.816f,.118f)*scale))),"actual solved nock parity");
                        nocks++;
                    }
                    foreach(int stage in new[]{0,1,2})
                    {
                        var state=new ReleaseState();state.Land(true,false,false,false);
                        Need(state.Start(j),"Actual base V");
                        for(int i=0;i<stage;i++)Need(state.Advance(j),"actual existing advanced gate");
                        Need(state.Remaining==12f,"unchanged actual release timer");
                        var vis=new ReleaseVisual(2,school.Motif,school.Pattern,0,index,
                            FinalForm:state.FinalForm,Vollstandig:state.Vollstandig);
                        Need(ReleaseVisual.Read(2,vis.Flags(.7f),out _)==vis,"existing original party flags");
                        actor.WearRelease(vis,0);await Frames();
                        var current=Mantle(actor);
                        bool art=stage==2&&!baseline;
                        Need(current.Length==(art?3:0),"Torrent only in actual final Royal stage");
                        for(int i=0;i<60;i++){actor.AdvanceRelease(1/60f);actor.Pose(time+=1/60f,1/60f,false);}
                        await Frames();CheckBow();
                        var iris=actor.RegaliaFx!.AlmightyEyes;
                        Need((iris!=null)==(stage>0)&&(!GodotObject.IsInstanceValid(iris)||
                            iris!.Visible&&iris!.GetParent()==head&&head.GetChildCount()==baselineHead.Count+1),
                            "Original separately projected Almighty face changed");
                        if(baseline&&stage==2)
                        {
                            var root=actor.Root.GetNode<Node3D>("Manifestation");
                            Need(root.GetChildCount()==4&&upper.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet().SetEquals(baselineUpper),
                                "Actual old floating two wing / halo props baseline");
                            GD.Print("ROYAL OLD final: three detached root ornaments, no actual fitted torso mantle");
                        }
                        if(art)
                        {
                            var mantle=current.Single(m=>m.Name=="Canon_Royal_TorrentMantle");
                            Need(mantle.IsVisibleInTree()&&Near(mantle.Scale.X,1)&&
                                current.All(n=>n.GetParent()==upper&&Near(n.Scale.X,1)),"fitted upper torso owners");
                            eyes+=current.Sum(n=>CheckPanel(n,n==mantle));
                            var left=current.Single(n=>n.Name=="Canon_Royal_TorrentTailLeft");
                            var right=current.Single(n=>n.Name=="Canon_Royal_TorrentTailRight");
                            var firstL=left.Rotation;var firstR=right.Rotation;float billow=0;
                            for(int phase=0;phase<3;phase++)
                            {
                                actor.Root.Position=new(.4f*phase,phase==2?.9f:0,-.3f*phase);
                                actor.Root.Rotation=Vector3.Up*(.3f+.5f*phase);
                                actor.LocalMotion=phase==0?Vector3.Zero:new(4,1,3);
                                actor.InAir=phase==2;
                                if(phase>0){actor.Skill=(int)TechniqueShape.Shot;actor.Swing=.34f;}
                                for(int k=0;k<24;k++)
                                {
                                    actor.AdvanceRelease(1/60f);actor.Pose(time+=1/60f,1/60f,phase>0);
                                    foreach(var m in current)
                                        Need(m.GlobalTransform.IsEqualApprox(upper.GlobalTransform*m.Transform)&&
                                            m.GlobalPosition.DistanceTo(upper.ToGlobal(m.Position))<.002f,
                                            "Mantle detached during actual aim / chase / flight pose");
                                    CheckBow();
                                    billow=Mathf.Max(billow,Mathf.Max(firstL.DistanceTo(left.Rotation),firstR.DistanceTo(right.Rotation)));
                                }
                            }
                            Need(billow>.08f&&actor.Root.Scale==size&&upper.Scale==chest&&head.Scale==headScale,
                                "Actual tail billow / unmodified body sizes");
                            actor.CancelStrike();actor.InAir=false;actor.LocalMotion=Vector3.Zero;
                            actor.RegaliaFx!.Change(.95f);
                            var rebuilt=Mantle(actor);
                            Need(rebuilt.Length==3&&rebuilt.All(m=>!current.Contains(m))&&current.All(m=>m.IsQueuedForDeletion()),
                                "Real same-frame resculpt no duplicate mantle");
                            await Frames();Need(current.All(m=>!GodotObject.IsInstanceValid(m)),"Old fitted mantle leaked");
                            current=rebuilt;
                        }
                        actor.RegaliaFx!.Fold();actor.AdvanceRelease(.42f);
                        if(art)Need(current.All(m=>m.Scale.X<.15f),"Actual original fold no tail leaked");
                        actor.AdvanceRelease(.6f);await Frames();
                        Need(actor.RegaliaFx==null&&current.All(m=>!GodotObject.IsInstanceValid(m))&&
                            !GodotObject.IsInstanceValid(iris)&&
                            upper.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet().SetEquals(baselineUpper)&&
                            head.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet().SetEquals(baselineHead)&&
                            socket.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet().SetEquals(baselineSocket)&&
                            look.Pack().SequenceEqual(packed),"Face, torso, bow and original save identity cleanup");
                        stages++;
                    }
                }
                finally{actor.Root.QueueFree();await Frames();}
            }
            Need(stages==18&&(baseline||eyes==102&&nocks>=450),"All actual stage/profile/nock cases");
            j.StartTestRun();wardrobe=Wardrobe.Starter(2);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;Build();SetupNetwork();await Frames(4);
            body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            release=new();EndRegalia();ResetFlow();ResetReiatsu();
            guard=false;ward=dodge=dash=recovery=0;time=20;life=MaxLife;energy=100;saveAt=0;
            Array.Clear(cooldown);Array.Clear(extraCooldowns);
            foreach(var f in foes)
            {f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;f.Hp=0;f.A.Root.Hide();}
            var origin=body.Position;
            var dir=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}
                .FirstOrDefault(a=>ClearTownPath(origin,origin+a*3.5f));
            Need(dir!=Vector3.Zero,"real open world line");
            var target=foes[2];target.Hp=target.Max=100000;target.A.Pos=origin+dir*3.5f;
            target.A.Root.Show();target.CastUntil=0;
            Need(!Friendly(target)&&!Shielded(target)&&!target.Heavyweight&&!target.ContractElite,"actual ordinary target");
            focus=target;yaw=Facing(dir);player.Root.Rotation=Vector3.Up*yaw;
            release.Land(true,false,false,false);
            for(int i=0;i<3;i++){ActivateRelease();await Frames();}
            Need(Released&&release.Vollstandig&&release.Remaining==12f&&Mantle(player).Length==(baseline?0:3),
                "actual Royal stage and mantle, original clock");
            foreach(int id in new[]{11,12})
            {
                // No school-link bonus; both actual casts must preserve exact
                // current attack authority, passive resources and cooldown.
                ClearSetup();recovery=0;energy=70;focus=target;
                var art=j.TechniqueFor(id);int power=j.Stats.Damage(art.Damage(j.Power),j.AttackStat(school.Stat,Released,release.Segunda));
                power+=power*3/10;
                int expected=j.FactionStrike((int)art.Shape,power,false),hp=target.Hp;
                CastTechnique(id);
                Need(hp-target.Hp==expected&&Near(energy,70-art.Cost+art.Spirit)&&
                    Near(extraCooldowns[id],art.Cooldown)&&Near(recovery,.28f),
                    $"Actual unchanged Royal cast {id} damage={hp-target.Hp}/{expected} sp={energy}");
                player.AdvanceRelease(1);player.Pose(time,.1f,false);
                Need(Mantle(player).Length==(baseline?0:3),"Actual cast did not detach fitted torso");
                player.CancelStrike();time+=.55f;await Frames();
            }
            Need(File.ReadAllBytes(path).SequenceEqual(saved),"Isolated actual saved key unchanged");
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"Actual isolated sound owner retired");
            GD.Print($"ROYAL TORRENT COMPLETE stages={stages} integrated eyes={eyes} nocks={nocks}, 2 actual unchanged attacks baseline={baseline}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
