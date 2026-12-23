using Godot;
using System.IO;
namespace Adventure;

public partial class ShinsoCanonCheck : Expedition
{
    public override void _Ready()=>ExerciseShinso();
    public override void _PhysicsProcess(double delta){}
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    static void ShinsoNeed(bool good,string message){if(!good)throw new Exception(message);}
    static MeshInstance3D[] ShinsoMeshes(Node n)=>n.FindChildren("*","MeshInstance3D",true,false)
        .OfType<MeshInstance3D>().Where(m=>m.Mesh!=null).ToArray();
    async Task ShinsoFrames(int n=2)
    {for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}

    protected async void ExerciseShinso()
    {
        bool priorSteel=ShinsoBladeArt.Enabled;
        try
        {
            // Keep this historical test's exact segmented comparator and
            // existing local pose checks. ShinsoBladeArtCheck exercises default.
            ShinsoBladeArt.Enabled=false;
            AddChild(body);AddChild(camera);
            // Existing Expedition HUD/menu fields own canvases, a SoulIcon
            // SubViewport/camera and controls. Tree owns teardown even on
            // fixture failure. Keep audio unparented/uninitialized.
            hud.Hide();AddChild(hud);AddChild(menus);
            worldActors=new Node3D();AddChild(worldActors);
            string folder=ProjectSettings.GlobalizePath("res://.godot/shinso-check");
            Directory.CreateDirectory(folder);
            string save=Path.Combine(folder,"synthetic-unlocked.json");
            File.WriteAllText(save,"""
                {"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,"SurveyRank":2,
                "Remembered":7,"BellflowerRank":3,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true}
                """);
            j=Journey.Load(save);j.StartTestRun();
            int index=Array.FindIndex(j.Schools,s=>s.Name=="Viper Reed");
            ShinsoNeed(index>=0&&j.Study(index)&&j.BankaiUnlocked,"Missing real synthetic unlocked Gin school");
            var school=j.ActiveSchool!;
            var look=Look.Default(1) with {Hair=8,Female=false,Build=Look.Broad};
            player=new Actor(body,1,"Shinso QA",look:look);
            spirit=player.AttachPressure();
            var pre=player.Root.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
            player.BeginStrike(3);
            for(int f=1;f<=40;f++)player.Pose(f/60f,1/60f,false);
            player.CancelStrike();await ShinsoFrames();
            var extra=player.Root.GetChildren().Where(n=>!pre.Contains(n.GetInstanceId())).ToArray();
            ShinsoNeed(extra.Length==1&&extra[0] is MeshInstance3D{TopLevel:true,Mesh:ImmediateMesh},"Unexpected warm-up allocations");
            var trail=(MeshInstance3D)extra[0];
            ShinsoNeed(trail.Mesh!.GetSurfaceCount()==0&&pre.All(id=>player.Root.GetChildren().Any(n=>n.GetInstanceId()==id)),
                "Normal cached strike ribbon did not clear");
            var baseline=player.Root.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
            var socket=player.Rig.WeaponSocket;
            var original=ShinsoMeshes(socket).Where(m=>!player.BowString(m)).ToDictionary(m=>m,m=>m.Layers);
            ShinsoNeed(original.Count>0,"Original weapon mesh missing");
            var skins=ShinsoMeshes(player.Root).Where(m=>m.Skin!=null).ToDictionary(m=>m,m=>m.Skin);
            int bones=player.Rig.VisualRoot.GetNode<Skeleton3D>("DeformRig").GetBoneCount();
            byte[] packed=look.Pack();
            int casts=0;
            float shikaiMax=0,bankaiMax=0;
            foreach(bool bankai in new[]{false,true,false})
            {
                release=new ReleaseState();
                release.Land(true,false,false,false);
                ShinsoNeed(release.Start(j),"Real release start failed");
                if(bankai)ShinsoNeed(release.InvokeBankai(j),"Real Bankai advance failed");
                player.Root.Rotation=Vector3.Zero;
                player.WearRelease(new ReleaseVisual(1,school.Motif,school.Pattern,0,Index:index,Bankai:bankai),1);
                player.AdvanceRelease(.016f);
                var manifest=player.Root.GetNode<Node3D>("Manifestation");
                var weapon=socket.GetNode<Node3D>("SpiritEdge");
                var blade=weapon.GetNode<MeshInstance3D>("Canon_Shinso_ExtendingEdge");
                var wake=manifest.GetNode<MeshInstance3D>("Canon_Shinso_QuietWake");
                var hilt=weapon.GetChildren().OfType<MeshInstance3D>().Single(m=>m!=blade);
                ShinsoNeed(weapon.Visible&&manifest.GetChildCount()==2&&weapon.GetChildCount()==2&&original.Keys.All(m=>m.Layers==0),
                    "Wrong release ownership/short sword");
                ShinsoNeed(blade.GetAabb().End.Y>=.48f&&blade.GetAabb().End.Y<.51f&&blade.GetAabb().Size.Z<.12f&&
                    hilt.GetAabb().End.Y<.19f&&hilt.GetAabb().Position.Y<-.2f&&blade.Scale.IsEqualApprox(Vector3.One)&&
                    blade.Position.DistanceTo(Vector3.Up*.115f)<.001f,"Gin is not contracted at rest");
                ShinsoNeed(manifest.FindChildren("*","CollisionObject3D",true,false).Count==0&&
                    weapon.FindChildren("*","CollisionShape3D",true,false).Count==0,
                    "Cosmetic Shinso gained a hitbox");
                using var d=blade.Mesh!.SurfaceGetArrays(0);
                var vertices=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var indices=d[(int)Mesh.ArrayType.Index].AsInt32Array();
                ShinsoNeed(vertices.Length>24&&vertices.Length<200&&indices.Length%3==0&&
                    indices.All(i=>i>=0&&i<vertices.Length)&&vertices.All(p=>float.IsFinite(p.X+p.Y+p.Z)),"Invalid steel geometry");

                async Task<float> Cue(int id,Vector3 direction,bool checkLine)
                {
                    player.CancelStrike();
                    player.StrikeStep=0;
                    player.Skill=(int)TechniqueShape.Shot;
                    player.Swing=.34f;
                    // Current production world cast callback; no direct
                    // invocation of CueShinso or artificial blade transform.
                    var fxIds=worldActors.GetChildren().Select(n=>n.GetInstanceId()).ToHashSet();
                    AbilityEffect(id,Vector3.Zero,direction*7f,0);
                    var effects=worldActors.GetChildren().Where(n=>!fxIds.Contains(n.GetInstanceId())).OfType<MeshInstance3D>().ToArray();
                    if(checkLine)
                    {
                        ShinsoNeed(effects.Length==3,"Expected old signature + pressure + contact, not duplicate effect");
                        // Identify primary authored steel surface rather
                        // than relying on sibling insertion order. The
                        // other two effects are the existing accent and
                        // target-local contact, with different shaders.
                        var line=effects.Single(e=>e.MaterialOverride is ShaderMaterial m &&
                            m.Shader!=null && m.Shader.Code.Contains("uniform vec3 travel",StringComparison.Ordinal));
                        using var arrays=line.Mesh!.SurfaceGetArrays(0);
                        var vs=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                        var uv=arrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                        int n=bankai?23:15;
                        int sparks=bankai?22:9;
                        int extraStrips=bankai&&id==12?(n+2)/3:0;
                        ShinsoNeed(vs.Length==uv.Length&&vs.Length==n*18+3+sparks*6+extraStrips*6&&
                            vs.Max(p=>p.Dot(direction))>6.5f,
                            "Existing world signature extent/geometry budget changed");
                        ShinsoNeed(uv.Count(t=>Mathf.Abs(t.Y-.93f)<.0004f)==sparks*6,
                            "Independent pressure wake missing/duplicated");
                        // UV.y identifies a metal segment's own lifetime:
                        // exactly 18 vertices (dark outline, white body,
                        // silver rim). Sparks can reach d early and use
                        // .93, terminal tip .69, finisher accents .81.
                        // Do NOT take a minimum birth over those layers.
                        float firstBorn=0,previousBorn=-1,lastBorn=0;
                        for(int k=0;k<n;k++)
                        {
                            float t=k/(float)n,u=(k+1)/(float)n;
                            float tail=.56f+.18f*t,expected=.014f+t*(bankai?.07f:.18f);
                            int[] metal=Enumerable.Range(0,uv.Length)
                                .Where(i=>Mathf.Abs(uv[i].Y-tail)<.0004f).ToArray();
                            ShinsoNeed(metal.Length==18,
                                $"Need exactly three steel strips for segment {k}/{n}, got {metal.Length}");
                            float born=uv[metal[0]].X;
                            ShinsoNeed(metal.All(i=>Mathf.Abs(uv[i].X-expected)<.0004f)&&
                                born>previousBorn,
                                $"Steel segment {k}/{n} birth {born:F6} expected {expected:F6}");
                            // The white brushed surface is offset by .012m
                            // along camera view for sorting. With default
                            // fixture camera direction, allow .035m, far
                            // smaller than the 7/n segment length.
                            float from=metal.Min(i=>vs[i].Dot(direction));
                            float to=metal.Max(i=>vs[i].Dot(direction));
                            ShinsoNeed(Mathf.Abs(from-7f*t)<.035f&&Mathf.Abs(to-7f*u)<.035f,
                                $"Steel segment {k}/{n} axis {from:F3}->{to:F3}, expected {7f*t:F3}->{7f*u:F3}");
                            if(k==0)firstBorn=born;
                            previousBorn=lastBorn=born;
                        }
                        float expectedSpan=(n-1)/(float)n*(bankai?.07f:.18f);
                        ShinsoNeed(Mathf.Abs((lastBorn-firstBorn)-expectedSpan)<.0008f,
                            "Steel extension lost near-to-far stagger");
                        GD.Print($"SHINSO WORLD STEEL PASS bankai={bankai} id={id} segments={n} births={firstBorn:F6}->{lastBorn:F6} wake_ribbons={sparks}");
                    }
                    float max=1f;
                    int gatedFrames=0;
                    for(int f=1;f<=44;f++)
                    {
                        const float dt=1f/120;
                        // The real expedition updates release before pose.
                        player.AdvanceRelease(dt);
                        player.Pose(1+f*dt,dt,false);
                        float dot=weapon.GlobalBasis.Y.Normalized().Dot(direction);
                        float scale=blade.Scale.Y;
                        if(dot<=.50f)
                        {
                            gatedFrames++;
                            ShinsoNeed(Mathf.Abs(scale-1)<.002f,"Off-axis local blade visibly fired");
                        }
                        ShinsoNeed(blade.Scale.X==1&&blade.Scale.Z==1&&scale>=1&&scale<=2.601f&&
                            blade.Position.DistanceTo(Vector3.Up*.115f)<.001f&&hilt.Scale.IsEqualApprox(Vector3.One),
                            "Hilt/width moved or weapon scale exceeded bound");
                        ShinsoNeed(player.RegaliaFx!.TryShinsoTraceTip(out var end)&&
                            end.DistanceTo(blade.ToGlobal(new Vector3(0,.49f,.033f)))<.002f,
                            "Visual trail not following actual blade tip");
                        ShinsoNeed(blade.GlobalPosition.DistanceTo(weapon.ToGlobal(blade.Position))<.002f&&
                            weapon.GlobalPosition.DistanceTo(socket.GlobalPosition)<.002f,
                            "Socket chain detached");
                        max=Mathf.Max(max,scale);
                    }
                    ShinsoNeed(gatedFrames>0&&blade.Scale.IsEqualApprox(Vector3.One),"No off-axis gate or blade remained extended after cast");
                    player.CancelStrike();
                    // Actual SceneTree tween lifetime, no forced effect deletion.
                    await ToSignal(GetTree().CreateTimer(1.25f),SceneTreeTimer.SignalName.Timeout);
                    await ShinsoFrames();
                    ShinsoNeed(effects.All(n=>!GodotObject.IsInstanceValid(n)),"World cast effect leak");
                    return max;
                }
                foreach(int id in new[]{11,12})
                {
                    player.Root.Rotation=Vector3.Zero; // same yaw as production facing Forward
                    float max=await Cue(id,Vector3.Forward,true);
                    ShinsoNeed(max>1.12f,"Aim-gated actual shot never extended the local blade; evaluate pose or use safe contracted fallback");
                    if(bankai)bankaiMax=Mathf.Max(bankaiMax,max);else shikaiMax=Mathf.Max(shikaiMax,max);
                    GD.Print($"SHINSO REAL CUE PASS bankai={bankai} id={id} max_axial_scale={max:F3}");
                    casts++;
                }
                // Unrelated V activation should not trigger the local thrust.
                float activation=await Cue(0,Vector3.Forward,false);
                ShinsoNeed(Mathf.IsEqualApprox(activation,1f),"Activation illegally extended the hand blade");

                // Fold in an actual shot before the cue naturally finishes.
                player.Root.Rotation=Vector3.Zero;player.Skill=(int)TechniqueShape.Shot;
                player.StrikeStep=0;player.Swing=.34f;
                AbilityEffect(11,Vector3.Zero,Vector3.Forward*7,0);
                for(int f=1;f<=18;f++)
                {
                    const float dt=1f/120;player.AdvanceRelease(dt);player.Pose(2+f*dt,dt,false);
                    if(blade.Scale.Y>1.10f)break;
                }
                ShinsoNeed(blade.Scale.Y>1.10f,"Missing active pulse before fold");
                player.RegaliaFx!.Fold();player.AdvanceRelease(.016f);
                ShinsoNeed(blade.Scale.IsEqualApprox(Vector3.One),"Folding left stretched edge");
                player.CancelStrike();player.AdvanceRelease(1);
                await ToSignal(GetTree().CreateTimer(1.25f),SceneTreeTimer.SignalName.Timeout);
                await ShinsoFrames();
                ShinsoNeed(player.RegaliaFx==null&&!GodotObject.IsInstanceValid(manifest)&&
                    !GodotObject.IsInstanceValid(weapon)&&!GodotObject.IsInstanceValid(blade)&&!GodotObject.IsInstanceValid(wake)&&
                    !GodotObject.IsInstanceValid(hilt),"Release visuals leaked");
                ShinsoNeed(baseline.SetEquals(player.Root.GetChildren().Select(n=>n.GetInstanceId()))&&
                    GodotObject.IsInstanceValid(trail)&&trail.Mesh!.GetSurfaceCount()==0,
                    "Actor identity/cache changed");
                ShinsoNeed(original.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Layers==p.Value)&&
                    skins.All(p=>GodotObject.IsInstanceValid(p.Key)&&p.Key.Skin==p.Value)&&
                    player.Rig.VisualRoot.GetNode<Skeleton3D>("DeformRig").GetBoneCount()==bones&&look.Pack().SequenceEqual(packed),
                    "Actual skin/skeleton/weapon/save mutated");
                release=new();
            }
            ShinsoNeed(casts==6&&bankaiMax>1.12f&&shikaiMax>1.12f,"Wrong cast coverage");
            GD.Print($"SHINSO CANON COMPLETE {casts} real cue casts / 3 activation and fold controls; shikai={shikaiMax:F3} bankai={bankaiMax:F3}");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{ShinsoBladeArt.Enabled=priorSteel;audio.Free();}
    }
}
