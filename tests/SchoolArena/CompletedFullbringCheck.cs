using Godot;
using System.IO;

namespace Adventure;

public partial class CompletedFullbringCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/completed-fullbring-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated completed Fullbring test");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckCompletedFullbring();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckCompletedFullbring()
    {
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        async Task Frames(int n=2){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        bool baseline=OS.GetCmdlineUserArgs().Contains("--completed-old");
        static MeshInstance3D[] Owned(Actor a)=>a.Root.FindChildren("Canon_CompletedBadge_*","MeshInstance3D",true,false)
            .OfType<MeshInstance3D>().Where(m=>!m.IsQueuedForDeletion()).ToArray();
        static int CheckMesh(MeshInstance3D m,int count)
        {
            Need(m.Mesh!=null&&m.Mesh.GetSurfaceCount()==1&&m.VisibilityRangeEnd==48&&
                m.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true,EmissionEnabled:false},
                "one actual bounded original regalia mesh");
            var f=m.Mesh!.GetFaces();
            using var d=m.Mesh.SurfaceGetArrays(0);
            var c=d[(int)Mesh.ArrayType.Color].AsColorArray();
            Need(f.Length==count&&f.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&
                c.Any(p=>p.R<.27f&&p.G<.27f&&p.B<.27f)&&c.Any(p=>p.R>.8f&&p.G>.8f&&p.B>.7f),
                "actual solid black / pale segmented shape; not generic palette");
            Need(m.FindChildren("*","CollisionObject3D",true,false).Count==0,"cosmetic armor became collision body");
            return f.Length;
        }
        static MeshInstance3D CheckBody(Actor a)
        {
            var all=Owned(a);
            Need(all.Length==8&&all.Select(m=>m.GetInstanceId()).Distinct().Count()==8,"7 fitted plates + 1 held blade");
            var upper=a.Rig.UpperBodyPivot;
            MeshInstance3D Find(string suffix)=>all.Single(m=>m.Name=="Canon_CompletedBadge_"+suffix);
            var chest=Find("Chest");var box=chest.GetAabb();
            Need(chest.GetParent()==upper&&box.Size.X>.61f&&box.Size.X<.71f&&box.End.Y>.66f&&box.End.Y<.70f&&
                box.Size.Z>.41f&&box.Size.Z<.51f,"actual fitted chest / pale ribs not fake shield");
            int sum=CheckMesh(chest,2592);
            for(int i=0;i<2;i++)
            {
                string s=i==0?"Left":"Right";
                var shoulder=Find(s+"Shoulder");var arm=Find(s+"Forearm");var shin=Find(s+"Shin");
                Need(shoulder.GetParent()==(i==0?a.Rig.LeftArmPivot:a.Rig.RightArmPivot)&&
                    arm.GetParent()==a.SegundaForearm(i)&&shin.GetParent()==a.SegundaShin(i),
                    "actual articulated arm / shin owners");
                Need(shoulder.GetAabb().Size.Y>.25f&&shoulder.GetAabb().Size.X<.37f&&
                    arm.GetAabb().Size.Y>.33f&&arm.GetAabb().Size.X<.29f&&
                    shin.GetAabb().Size.Y>.38f&&shin.GetAabb().Size.X<.29f,
                    "separately fitted limb silhouette, not oversized ornamental ring");
                sum+=CheckMesh(shoulder,708)+CheckMesh(arm,1032)+CheckMesh(shin,972);
            }
            var blade=Find("CastBlade");sum+=CheckMesh(blade,816);
            Need(sum==8832&&blade.GetParent()?.GetParent()==a.Rig.WeaponSocket&&
                blade.GetAabb().End.Y>1.39f&&blade.GetAabb().End.Y<1.45f&&
                blade.GetAabb().Size.Z>.25f&&blade.GetAabb().Size.Z<.36f,
                "actual completed Fullbring blade silhouette, not hoop");
            CheckPlacement(all);
            return blade;
        }
        static void CheckPlacement(MeshInstance3D[] parts)
        {
            foreach(var m in parts)
            {
                var owner=(Node3D)m.GetParent();
                Need(m.GlobalPosition.DistanceTo(owner.ToGlobal(m.Position))<.002f&&
                    m.GlobalTransform.IsEqualApprox(owner.GlobalTransform*m.Transform),"actual bone transform lag");
            }
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            string file=ProjectSettings.GlobalizePath("user://completed.json");
            File.WriteAllText(file,"{\"Route\":4,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            j=Journey.Load(file);int index=Array.FindIndex(j.Schools,s=>s.Name=="Black Badge");
            Need(index>=0&&j.Study(index)&&j.ReleaseUnlocked&&j.EquipTalent(Talent.None)&&j.Save(file),
                "Actual earned completed Fullbring school");
            byte[] saved=File.ReadAllBytes(file);j=Journey.Load(file);
            var school=j.ActiveSchool!;
            Need(school.Name=="Black Badge"&&school.Title=="Ichigo’s Fullbring"&&
                school.Starter.Name=="Dash Cut"&&school.Finale.Name=="Night Disc"&&
                school.Starter.Range==5&&school.Starter.Cost==13&&school.Finale.Range==15&&school.Finale.Cost==21,
                "Existing named form and art identity");
            int stages=0,pieces=0;
            foreach(bool female in new[]{false,true})foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var look=Look.Portrait(4,female).Style with{Build=build,Hair=8};
                var a=new Actor(this,4,"Completed Fullbring QA",look:look);
                try
                {
                    Node3D[] joints=[a.Rig.UpperBodyPivot,a.Rig.LeftArmPivot,a.Rig.RightArmPivot,
                        a.SegundaForearm(0),a.SegundaForearm(1),a.SegundaShin(0),a.SegundaShin(1),
                        a.Rig.WeaponSocket,a.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot")];
                    var before=joints.Select(n=>n.GetChildren().Select(m=>m.GetInstanceId()).ToHashSet()).ToArray();
                    var scales=joints.Select(n=>n.Scale).ToArray();var packed=look.Pack();var rootScale=a.Root.Scale;
                    bool sealedVisible=a.Rig.WeaponSocket.Visible;
                    var sealedLayers=a.Rig.WeaponSocket.FindChildren("*","MeshInstance3D",true,false)
                        .OfType<MeshInstance3D>().ToDictionary(m=>m,m=>m.Layers);
                    float time=0;
                    foreach(int progress in new[]{0,Journey.AttunementGoal})
                    {
                        var state=new ReleaseState();state.Land(true,false,false,false);
                        Need(state.Start(j)&&state.Remaining==12f&&!state.Advance(j),"Existing fullbring release clock / no invented advanced stage");
                        var vis=new ReleaseVisual(4,school.Motif,school.Pattern,0,index,Progress:progress);
                        Need(vis.At(0)==Manifestation.Fullbring&&ReleaseVisual.Read(4,vis.Flags(.7f),out _)==vis,"stable existing party/save flags");
                        a.WearRelease(vis,0);await Frames();
                        if(baseline)
                        {
                            Need(Owned(a).Length==0&&a.Rig.WeaponSocket.GetNode<Node3D>("SpiritEdge").GetChildCount()==1,
                                "actual old hoop, no completed fitted body");
                            GD.Print("COMPLETED OLD actual generic hand hoop, no attached body suit");
                            a.ClearRelease();await Frames();stages++;continue;
                        }
                        var original=Owned(a);
                        Need(original.Length==8&&original.Where(m=>!m.Name.ToString().EndsWith("CastBlade")).All(m=>m.Scale.X<.01f),
                            "Actual existing gathered regalia");
                        for(int f=1;f<=60;f++){a.AdvanceRelease(1/60f);a.Pose(time+=1/60f,1/60f,false);}
                        await Frames();var blade=CheckBody(a);
                        Need(!blade.Visible&&original.Where(m=>m!=blade).All(m=>m.IsVisibleInTree()&&Near(m.Scale.X,1)),
                            "persistent true armor, no idle phantom cast blade");
                        a.BeginStrike(3);
                        for(int f=0;f<22;f++)
                        {
                            a.Root.Position+=new Vector3(.02f,0,-.01f);a.Root.Rotation=Vector3.Up*(f*.04f);
                            a.LocalMotion=new(2,0,1);a.Pose(time+=1/60f,1/60f,true);a.AdvanceRelease(1/60f);
                            CheckPlacement(original);Need(!blade.Visible,"actual native fist strike should not carry cast sword");
                        }
                        a.CancelStrike();a.InAir=true;a.Root.Position+=Vector3.Up*.73f;
                        a.Skill=(int)TechniqueShape.Shot;a.Swing=.34f;a.AdvanceRelease(0);
                        Need(CheckBody(a).IsVisibleInTree(),"actual cast pose shows completed styled blade");
                        for(int f=0;f<8;f++)
                        {
                            a.Pose(time+=1/60f,1/60f,false);a.AdvanceRelease(1/60f);
                            CheckPlacement(original);Need(blade.Visible,"real native airborne casting blade lost before contact window");
                        }
                        a.CancelStrike();a.InAir=false;a.LocalMotion=Vector3.Zero;a.AdvanceRelease(0);
                        Need(!blade.Visible,"cast blade lingered after actual pose ended");
                        a.RegaliaFx!.Change(.95f);
                        var changed=Owned(a);
                        Need(changed.Length==8&&changed.All(n=>!original.Contains(n))&&original.All(n=>n.IsQueuedForDeletion()),
                            "same-frame resculpt leaked completed owners");
                        await Frames();Need(original.All(n=>!GodotObject.IsInstanceValid(n)),"old suit geometry retained");
                        CheckBody(a);
                        a.RegaliaFx!.Fold();a.AdvanceRelease(.42f);
                        Need(changed.Where(m=>!m.Name.ToString().EndsWith("CastBlade")).All(m=>m.Scale.X<.15f),
                            "actual original fold clock");
                        a.AdvanceRelease(.60f);await Frames();
                        Need(a.RegaliaFx==null&&changed.All(n=>!GodotObject.IsInstanceValid(n))&&
                            before.Select((set,i)=>set.SetEquals(joints[i].GetChildren().Select(n=>n.GetInstanceId()))).All(x=>x)&&
                            scales.SequenceEqual(joints.Select(n=>n.Scale))&&rootScale==a.Root.Scale&&
                            a.Rig.WeaponSocket.Visible==sealedVisible&&sealedLayers.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Layers==p.Value)&&
                            look.Pack().SequenceEqual(packed),
                            "completed suit changed saved actor/rig or leaked");
                        stages++;pieces+=8;
                    }
                }
                finally{a.Root.QueueFree();await Frames();}
            }
            Need(stages==12&&(baseline||pieces==96),"All actual native stage/build cases");
            j.StartTestRun();wardrobe=Wardrobe.Starter(4);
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
                .FirstOrDefault(a=>ClearTownPath(origin,origin+a*3.2f));
            Need(dir!=Vector3.Zero,"actual open world line");
            var target=foes[2];target.Hp=target.Max=100000;target.A.Pos=origin+dir*3.2f;
            target.A.Root.Show();target.CastUntil=0;
            Need(!Friendly(target)&&!Shielded(target)&&!target.Heavyweight&&!target.ContractElite,"actual normal eligible target");
            focus=target;yaw=Facing(dir);player.Root.Rotation=Vector3.Up*yaw;
            release.Land(true,false,false,false);ActivateRelease();
            Need(Released&&release.Remaining==12f,"actual original Fullbring release");
            player.AdvanceRelease(1);await Frames();
            if(!baseline)Need(!CheckBody(player).Visible,"actual V alone has physical armor but no fake blade swing");
            foreach(int id in new[]{11,12})
            {
                ClearSetup();focus=target;energy=70;recovery=0;dash=0;
                var art=j.TechniqueFor(id);
                int raw=j.Stats.Damage(art.Damage(j.Power),j.AttackStat(school.Stat,Released,release.Segunda));
                int expected=j.FactionStrike((int)art.Shape,raw,false),hp=target.Hp;
                CastTechnique(id);
                Need(hp-target.Hp==expected&&Near(energy,70-art.Cost+art.Spirit)&&
                    Near(extraCooldowns[id],art.Cooldown)&&Near(recovery,.28f),
                    $"Actual unchanged Fullbring cast {id} hit={hp-target.Hp}/{expected}, SP={energy}");
                if(!baseline)
                {
                    player.AdvanceRelease(0);
                    Need(CheckBody(player).IsVisibleInTree(),"Actual admitted Fullbring cast shows blade on real socket");
                }
                player.CancelStrike();player.AdvanceRelease(0);time+=.5f;await Frames();
                if(!baseline)Need(!CheckBody(player).Visible,"actual cast end hides blade without touching basic attacks");
            }
            Need(File.ReadAllBytes(file).SequenceEqual(saved),"Actual isolated saved school unchanged");
            await ToSignal(GetTree().CreateTimer(1.1),SceneTreeTimer.SignalName.Timeout);
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            Need(!GodotObject.IsInstanceValid(audio),"Actual isolated sound owner retired");
            GD.Print($"COMPLETED FULLBRING COMPLETE stages={stages} fitted pieces={pieces}, two unchanged actual attacks baseline={baseline}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
