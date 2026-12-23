using Godot;
using System.IO;

namespace Adventure;

public partial class DollhouseCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/dollhouse-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PushError("Use isolated Dollhouse test");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckDollhouse();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckDollhouse()
    {
        const int hp=100000;
        bool baseline=OS.GetCmdlineUserArgs().Contains("--dollhouse-old");
        static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        async Task Frames(int n=2){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        async Task Wait(float seconds)=>await ToSignal(GetTree().CreateTimer(seconds),SceneTreeTimer.SignalName.Timeout);

        void ReadCue(MeshInstance3D cue,Vector3 origin,Vector3 aim,int id,float range,bool edge)
        {
            bool finale=id==12;
            var hit=aim-origin;var side=hit.Normalized().Cross(Vector3.Up);
            var mat=cue.MaterialOverride as ShaderMaterial;
            Need(cue.Mesh!=null&&cue.Mesh.GetSurfaceCount()==1&&mat!=null&&
                cue.GlobalPosition.DistanceTo(origin+Vector3.Up*1.1f)<.002f&&
                Near(mat.GetShaderParameter("phase").AsSingle(),0),"one actual source-aligned Dollhouse mesh");
            using var d=cue.Mesh!.SurfaceGetArrays(0);
            var v=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var uv=d[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var ch=d[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            Need(v.All(p=>float.IsFinite(p.X+p.Y+p.Z))&&v.Length%3==0,"finite actual mesh");
            if(baseline)
            {
                float width=v.Max(p=>p.Dot(side))-v.Min(p=>p.Dot(side));
                Need(width<(finale?3.15f:1.95f)&&width>(finale?2f:1f),
                    $"Actual old small wire box width={width:F2}");
                GD.Print($"DOLLHOUSE OLD id={id}, old wire width={width:F2}m, actual primary distance={hit.Length():F2}m");
                return;
            }
            Need(v.Length<=2900&&uv.Length==v.Length&&ch.Length==v.Length&&
                mat!.GetShaderParameter("impact_position").AsVector3().IsEqualApprox(hit)&&
                Near(mat.GetShaderParameter("cast_range").AsSingle(),range)&&
                mat.GetShaderParameter("finale").AsBool()==finale,
                "actual bounded one mesh with correct admitted primary and range");
            Vector3[] Group(float channel)=>v.Where((_,i)=>Near(ch[i].X,channel)).ToArray();
            var solid=Group(0);var roof=Group(1);var boundary=Group(2);
            int gates=solid.Length/288;
            Need(gates>=1&&gates<=(finale?5:1)&&solid.Length==gates*288&&roof.Length==gates*204&&
                boundary.Length>0&&boundary.Length%6==0,"actual solid architecture, roof and floor bands");
            float width2=solid.Max(p=>p.Dot(side))-solid.Min(p=>p.Dot(side));
            if(finale&&!edge)
            {
                Need(gates==5&&boundary.Length==384&&width2>4.0f&&width2<4.9f,
                    $"Four actual open dollhouse entrances and central miniature, width={width2:F2}");
                Need(boundary.All(p=>Mathf.Abs((p+Vector3.Up-hit).Length()-2.6f)<.061f),
                    "actual full 2.6 m target-local floor perimeter");
            }
            if(finale&&edge)Need(gates<5&&boundary.Length<384,
                "far portions truly clipped by total admitted range");
            if(!finale)Need(gates==1&&boundary.Length<=192&&width2>1.16f&&width2<1.5f,
                "compact real gate and narrow cross footprint");
            Need(roof.Max(p=>p.Y)-solid.Min(p=>p.Y)>(finale&&!edge?2.67f:1.7f)&&
                solid.All(p=>Mathf.Abs((p-hit).Dot(side))<2.6f)&&
                boundary.All(p=>{
                    var f=p+Vector3.Up;
                    return SchoolPlay.Contains(finale?Area.Burst:Area.Cross,new(hit.X,hit.Y,hit.Z),
                        new(f.X,f.Y,f.Z),range,.005f);
                }),"3D dimensional gate and exact authoritative floor bounds");
            // Every solid box consists of six real, non-degenerate
            // triangular quads and spans all three axes in its own AABB.
            for(int i=0;i<solid.Length;i+=36)
            {
                var corners=solid.Skip(i).Take(36).ToArray();
                Need(corners.Distinct().Count()==8&&Enumerable.Range(0,12).All(t=>
                    (corners[t*3+1]-corners[t*3]).Cross(corners[t*3+2]-corners[t*3]).LengthSquared()>1e-10f),
                    "solid decorative post is not a planar billboard");
            }
            Need(cue.GetChildCount()==0,"cosmetic Dollhouse gained real collision or captured foe");
            GD.Print($"DOLLHOUSE NEW id={id}, gates={gates}, solid={solid.Length}, roof={roof.Length}, rim={boundary.Length}, width={width2:F2}");
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            string file=ProjectSettings.GlobalizePath("user://dollhouse.json");
            File.WriteAllText(file,"{\"Route\":4,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            j=Journey.Load(file);int index=Array.FindIndex(j.Schools,s=>s.Name=="Pocket Room");
            Need(index>=0&&j.Study(index)&&j.ReleaseUnlocked&&j.EquipTalent(Talent.None)&&j.Save(file),
                "actual earned Dollhouse Fullbring");
            byte[] saved=File.ReadAllBytes(file);j=Journey.Load(file);j.StartTestRun();
            var school=j.ActiveSchool!;
            Need(school.Title=="Dollhouse"&&school.Starter.Name=="Toy Key"&&school.Finale.Name=="Walls Close"&&
                school.Starter.Range==13&&school.Starter.Cost==15&&school.Finale.Range==5&&school.Finale.Cost==22&&
                school.Play.AreaFor(11)==Area.Cross&&school.Play.AreaFor(12)==Area.Burst&&school.Play.Footing==Footing.Hold&&
                school.Play.Trick==Adventure.Trick.Snare,"original catalog and actual control art");
            wardrobe=Wardrobe.Starter(4);Build();SetupNetwork();await Frames(4);
            int cases=0;
            foreach(bool edge in new[]{false,true})
            foreach(int id in new[]{11,12})
            {
                release=new();EndRegalia();ResetFlow();ResetReiatsu();
                guard=false;ward=dodge=dash=recovery=0;time=20+cases*20;life=MaxLife;energy=100;saveAt=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes)
                {f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Respawn=0;f.Hp=0;f.Stun=0;f.A.Root.Hide();}
                body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                var origin=body.Position;
                float gap=id==11?(edge?9f:5f):(edge?4.4f:2f);
                Vector3 Primary(Vector3 a)=>origin+a*gap;
                Vector3 Inside(Vector3 a)=>id==11?Primary(a)+a.Cross(Vector3.Up)*1.7f:
                    edge?Primary(a)-a*1.9f:Primary(a)+a.Cross(Vector3.Up)*2.2f;
                Vector3 Outside(Vector3 a)=>id==11?Primary(a)+a*2f+a.Cross(Vector3.Up)*2f:
                    edge?Primary(a)-a*3.2f:Primary(a)-a.Cross(Vector3.Up)*3.0f;
                var axis=Enumerable.Range(0,8).Select(i=>Vector3.Forward.Rotated(Vector3.Up,i*Mathf.Tau/8))
                    .FirstOrDefault(a=>ClearTownPath(origin,Primary(a))&&ClearTownPath(origin,Inside(a))&&
                        ClearTownPath(origin,Outside(a))&&ClearTownPath(Primary(a),Inside(a)));
                Need(axis!=Vector3.Zero,"actual open arena and both footprint candidates");
                var main=foes[2];var inner=foes[3];var excluded=foes[4];
                var group=new[]{main,inner,excluded};
                foreach(var f in group)
                {
                    f.Hp=f.Max=hp;f.A.Root.Show();f.CastUntil=0;
                    Need(!f.Heavyweight&&!f.ContractElite&&!f.FieldGuard&&!Friendly(f)&&!Shielded(f),"actual ordinary targets");
                }
                main.A.Pos=Primary(axis);inner.A.Pos=Inside(axis);excluded.A.Pos=Outside(axis);
                focus=main;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                release.Land(true,false,false,false);ActivateRelease();
                Need(Released&&release.Remaining==12f,"actual original Fullbring stage");
                player.AdvanceRelease(1);await Wait(.94f);await Frames();
                ClearSetup();focus=main;recovery=0;energy=70;
                var art=j.TechniqueFor(id);var area=school.Play.AreaFor(id);
                Need(SchoolSplash(area,origin,main,art.Range).SetEquals(new[]{inner}),
                    "actual Cross/Burst authority accepts only the inside target");
                int raw=j.Stats.Damage(art.Damage(j.Power),j.AttackStat(school.Stat,Released,release.Segunda));
                int expected=j.FactionStrike((int)art.Shape,raw,false);
                int splash=j.FactionStrike((int)art.Shape,SchoolPlay.Splash(area,art,raw,1),false);
                var aim=main.A.Pos;CastTechnique(id);
                Need(hp-main.Hp==expected&&hp-inner.Hp==splash&&excluded.Hp==hp&&
                    Near(energy,70-art.Cost+art.Spirit)&&Near(extraCooldowns[id],art.Cooldown)&&Near(recovery,.28f),
                    $"Actual same damage/footprint/SP/CD {id}: {hp-main.Hp}/{expected} {hp-inner.Hp}/{splash}");
                if(id==11)Need(Near(main.Stun,.85f)&&Near(inner.Stun,.85f)&&Near(excluded.Stun,0),
                    "Actual original Hold on both accepted ordinary targets, never the outside target");
                // V's .84s cue has completed; the actual cast owns one mesh.
                var cues=worldActors.GetChildren().OfType<MeshInstance3D>()
                    .Where(m=>m.Name.ToString().StartsWith("FullbringSignature_PocketRoom",StringComparison.Ordinal)).ToArray();
                Need(cues.Length==1,"Exactly one actual Dollhouse attack cue");
                var cue=cues[0];ReadCue(cue,origin,aim,id,art.Range,edge);
                int[] after=group.Select(f=>f.Hp).ToArray();
                await Wait(.20f);
                Need(GodotObject.IsInstanceValid(cue)&&((ShaderMaterial)cue.MaterialOverride!).GetShaderParameter("phase").AsSingle()>.08f,
                    "same advancing effect clock");
                await Wait(id==12?.57f:.41f);await Frames();
                Need(!GodotObject.IsInstanceValid(cue)&&group.Select(f=>f.Hp).SequenceEqual(after),
                    "same transient retirement and no extra late hits");
                if(id==11)
                {
                    main.Stun=0;inner.Stun=0;time+=1.7f;recovery=0;
                    int paid=extraCooldowns[11]>0?1:0;
                    float before=energy;CastTechnique(11);
                    Need(paid==1&&Near(main.Stun,.85f)&&Near(inner.Stun,0)&&Near(energy,before)&&Near(recovery,.18f),
                        "real existing Snare recast binds only marked ordinary foe, no new physical trap");
                }
                GD.Print($"DOLLHOUSE ACTUAL edge={edge} id={id} damage={hp-main.Hp}/{hp-inner.Hp}, excluded=0");
                cases++;
            }
            Need(cases==4&&File.ReadAllBytes(file).SequenceEqual(saved),"all actual cast cases; original save unchanged");
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            GD.Print($"DOLLHOUSE COMPLETE {cases} actual Cross/Burst attacks, baseline={baseline}");GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
