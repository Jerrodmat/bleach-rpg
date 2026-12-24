using Godot;
using System.IO;

namespace Adventure;

// Staged V/V proof. Synthetic disposable profile, original v123 water-cast harness.
public partial class FloodSharkRevealCheck : Expedition
{
    public override void _Ready()
    {
        SetPhysicsProcess(false);
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/flood-shark-reveal-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.Ordinal))
        {GD.PushError("Use isolated Flood Shark reveal test");GetTree().Quit(1);return;}
        Callable.From(()=>{_=CheckFloodSharkReveal();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckFloodSharkReveal()
    {
        const int hp=100000;
        bool enabled=OS.GetCmdlineUserArgs().Contains("flood-shark-reveal");
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        Journey Profile(string key="Flood Shark")
        {
            string file=ProjectSettings.GlobalizePath("user://flood-shark-reveal.json");
            File.WriteAllText(file,"{\"Route\":5,\"Awakened\":true,\"Level\":43,\"Training\":3,\"OriginStep\":3,\"Realm\":1,\"Cleared\":3,\"Remembered\":7,\"SurveyRank\":2}");
            var s=Journey.Load(file);s.StartTestRun();
            int index=Array.FindIndex(s.Schools,x=>x.Name==key);
            Need(index>=0&&s.Study(index)&&s.ReleaseUnlocked&&s.SegundaEtapa&&s.EquipTalent(Talent.None)&&
                s.PatrolIdentity.Side==Banner.None,"Eligible Arrancar profile");
            return s;
        }

        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.002f;
        MeshInstance3D? Cue()
        {
            var all=player.Root.FindChildren("FloodShark_Breakers","MeshInstance3D",true,false)
                .Cast<MeshInstance3D>().Where(m=>m.Visible&&!m.IsQueuedForDeletion()).ToArray();
            Need(all.Length<=1,"duplicate surf");
            return all.SingleOrDefault();
        }
        ArrayMesh? shared=null;
        void Inspect(float age,bool high)
        {
            var cue=Cue();
            Need((cue!=null)==enabled,"flag baseline");
            if(cue==null)return;
            Need(cue.GetParent().GetParent()==player.Root && cue.GetChildCount()==0 &&
                cue.Transform.IsEqualApprox(Transform3D.Identity) &&
                cue.GlobalTransform.IsEqualApprox(player.Root.GlobalTransform),"actor-local transform");
            var mat=(ShaderMaterial)cue.MaterialOverride!;
            Need(Near(mat.GetShaderParameter("age_s").AsSingle(),age) &&
                mat.GetShaderParameter("high_tide").AsBool()==high,"real reveal clock and stage");
            var mesh=(ArrayMesh)cue.Mesh!;
            shared??=mesh;
            Need(mesh==shared && mesh.GetSurfaceCount()==1,"reused single surface");
            using var data=mesh.SurfaceGetArrays(0);
            var p=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var uv=data[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var spray=data[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            var index=data[(int)Mesh.ArrayType.Index].AsInt32Array();
            Need(p.Length==2500 && uv.Length==p.Length && spray.Length==p.Length &&
                p.All(v=>v.IsFinite() && Mathf.Abs(v.X)>.50f) &&
                index.Length==13920 && index.All(i=>i>=0&&i<p.Length) &&
                uv.Count(v=>v.Y>2.5f)==288 && spray.Count(v=>v.Y>1)==288,"three ribbons per side and 48 droplets");
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;j=Profile();wardrobe=Wardrobe.Starter(5);Build();SetupNetwork();await Frames(4);
            int checks=0;

            foreach(string mode in new[]{"unfold","segunda","cast","guard","warning","fold","change","refit","reduced","other"})
            {
                const float distance=3;
                j=Profile(mode=="other"?"Rain Shark":"Flood Shark");
                Close();ResetFlow();ResetReiatsu();release=new();EndRegalia();Refit();
                cinematic=mode!="reduced";warningCameraWeight=0;
                time=20+checks*20;life=MaxLife;energy=100;guard=false;ward=dodge=dash=recovery=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes){f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Hp=0;f.A.Root.Hide();}
                var primary=foes[2];var inner=foes[3];var excluded=foes[4];Foe[] group=[primary,inner,excluded];
                var origin=new Vector3(0,0,-10);
                Vector3[] Spots(Vector3 a,bool burst)
                {
                    var s=a.Cross(Vector3.Up);var p=origin+a*distance;
                    return !burst?[p,p+a*1.60f+s*.55f,p+s*1.65f]:
                        [p,p-a*.45f+s*1.55f,p-a*2.80f+s*1.10f];
                }
                Vector3 axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                    Spots(a,false).Concat(Spots(a,true)).All(p=>ClearTownPath(origin,p))&&
                    Spots(a,true).Skip(1).All(p=>ClearTownPath(Spots(a,true)[0],p)));
                Need(axis!=Vector3.Zero,"Real open water lane");
                void Place(bool burst)
                {
                    var spots=Spots(axis,burst);
                    for(int n=0;n<group.Length;n++){group[n].A.Pos=spots[n];group[n].A.Root.Show();group[n].Shove=Vector3.Zero;}
                }
                Place(false);
                foreach(var f in group){f.Hp=f.Max=hp;Need(!f.Heavyweight&&!Friendly(f)&&!Shielded(f),"Eligible actual foe");}
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;focus=primary;await Frames(2);
                for(int n=0;n<3;n++){await Frames(1);body.Velocity=Vector3.Down*2;body.MoveAndSlide();}
                Need(body.IsOnFloor()&&!InFlight,"Real grounded cast");

                var centre=body.Position;
                energy=80;ActivateRelease();
                Need(!Released&&Cue()==null&&energy==80,"uncharged rejected V");
                release.Land(true,false,false,false);ActivateRelease();
                Need(Released && !release.Segunda && release.Remaining==12 && energy==100 && group.All(f=>f.Hp==hp),
                    "accepted first V has no contact");
                if(mode is "other" or "reduced")
                {
                    TickRelease(.35f);
                    Need(Cue()==null && Near(release.Remaining,11.65f),"other school or reduced presentation");
                    checks++;continue;
                }
                Inspect(0,false);
                bool high=mode=="segunda";
                if(high)
                {
                    TickRelease(.17f);Inspect(.17f,false);
                    var old=Cue();ActivateRelease();
                    Need(release.Segunda && release.Remaining==12 && (old==null||!old.Visible),"real V/V replaces first crest");
                    Inspect(0,true);
                }
                var current=Cue();
                player.Root.Rotation+=new Vector3(0,.24f,0);
                TickRelease(.13f);Inspect(.13f,high);
                TickRelease(0);Inspect(.13f,high);
                TickRelease(.235f);Inspect(.365f,high);
                Need(Cue()==current && Near(release.Remaining,11.635f) && group.All(f=>f.Hp==hp) && body.Position==centre,
                    "clock, no duplicate, no root motion or damage");
                if(mode=="unfold"||high)
                {
                    if(high)
                    {
                        ActivateRelease();
                        Need(Cue()==current && Near(release.Remaining,11.635f),"rejected third V has no replay");
                    }
                    TickRelease(.22f);Inspect(.585f,high);
                    TickRelease(.24f);
                    Need(Cue()==null && Near(release.Remaining,11.175f) && group.All(f=>f.Hp==hp),"normal visual retirement");
                }
                else if(mode=="cast")
                {
                    player.Root.Rotation=Vector3.Up*yaw;
                    energy=90;var school=j.ActiveSchool!;
                    int Raw(int damage)=>j.Stats.Damage(damage,j.AttackStat(school.Stat,Released,release.Segunda));
                    var open=j.TechniqueFor(11);
                    Need(open.Range==13&&open.Cost==15&&school.Play.AreaFor(11)==Area.Line&&
                        SchoolSplash(Area.Line,body.Position,primary,open.Range).SetEquals(new[]{inner}),
                        "Exact accepted one-metre Line includes only actual inside foe");
                    int raw=Raw(open.Damage(j.Power));
                    int main=j.FactionStrike((int)open.Shape,raw,false);
                    int splash=j.FactionStrike((int)open.Shape,SchoolPlay.Splash(Area.Line,open,raw,1),false);
                    CastTechnique(11);
                    Need(hp-primary.Hp==main&&hp-inner.Hp==splash&&excluded.Hp==hp&&
                        Mathf.Abs(energy-(90-open.Cost))<.002f&&extraCooldowns[11]==open.Cooldown&&Mathf.Abs(recovery-.28f)<.002f,
                        "Actual open line damage/energy/cooldown unchanged");

                    TickRelease(.02f);
                    Need(Cue()==null && Near(release.Remaining,11.615f) && hp-primary.Hp==main &&
                        hp-inner.Hp==splash && excluded.Hp==hp,"cast wins");
                }
                else if(mode=="change")player.RegaliaFx!.Change(.365f);
                else if(mode=="refit")ShowRegalia();
                else if(mode=="fold")
                {
                    TickRelease(12);
                    Need(!Released&&player.RegaliaFx!.Ending,"real expiry and fold");
                }
                else
                {
                    if(mode=="guard")guard=true;else warningCameraWeight=.15f;
                    TickRelease(.01f);guard=false;warningCameraWeight=0;TickRelease(.01f);
                    Need(Near(release.Remaining,11.615f),"no interrupted release clock");
                }
                Need(Cue()==null && (current==null||!current.Visible),"cleanup "+mode);
                await Frames(3);
                Need(!GodotObject.IsInstanceValid(current),"retired node "+mode);
                checks++;
            }
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            await ToSignal(GetTree().CreateTimer(.30),SceneTreeTimer.SignalName.Timeout);
            audio.QueueFree();await Frames(6);
            Need(checks==10,"all branches");
            GD.Print($"FLOOD SHARK REVEAL PASS enabled={enabled} cases={checks}");
            GetTree().Quit(0);
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
