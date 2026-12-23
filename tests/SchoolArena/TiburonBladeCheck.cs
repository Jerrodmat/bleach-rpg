// Test-only native fixture; copy into disposable game assembly.
using Godot;
namespace Adventure;

public partial class TiburonBladeCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            int cases=0;
            foreach(string key in new[]{"Flood Shark","Rain Shark"})
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Athletic,Look.Lean,Look.Broad})
            foreach(bool second in new[]{false,true})
            {
                var actor=new Actor(this,5,"Tiburon QA",look:Look.Portrait(5,female).Style with {Build=build});
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                try
                {
                    var school=SchoolCatalog.Routes[5].Single(s=>s.Name==key);
                    int index=Array.IndexOf(SchoolCatalog.Routes[5],school);
                    var visual=new ReleaseVisual(5,school.Motif,school.Pattern,0,index,Segunda:second);
                    var socket=actor.Rig.WeaponSocket;
                    bool rain=key=="Rain Shark";
                    float growth=second?1.22f:1f;
                    float Height(float y)=>(y<=.27f?y:.27f+(y-.27f)*(rain?.97f/1.24f:1f))*growth;
                    MeshInstance3D[] Blades()=>socket.FindChildren("*","MeshInstance3D",true,false)
                        .Cast<MeshInstance3D>().Where(m=>m.HasMeta("canon_tiburon_tooth")).ToArray();
                    bool Active(MeshInstance3D m)=>!m.IsQueuedForDeletion()&&m.GetParent()!=null&&
                        !m.GetParent().IsQueuedForDeletion();
                    var original=socket.FindChildren("*","MeshInstance3D",true,false)
                        .Cast<MeshInstance3D>().ToDictionary(n=>n,n=>n.Layers);
                    if(original.Count==0)throw new Exception("Missing sealed visual weapon");
                    MeshInstance3D Check()
                    {
                        var active=Blades().Where(Active).ToArray();
                        if(active.Length!=1)throw new Exception("Missing or duplicated Tiburon tooth");
                        var blade=active[0];
                        if(blade.GetParent() is not Node3D spiritEdge||spiritEdge.GetParent()!=socket||blade.Mesh==null||
                            !blade.Position.IsZeroApprox()||!blade.Rotation.IsZeroApprox()||
                            !blade.GlobalTransform.IsEqualApprox(spiritEdge.GlobalTransform*blade.Transform))
                            throw new Exception("Shark tooth lost animated hand socket");
                        if(spiritEdge.GetChildren().OfType<MeshInstance3D>().Count(m=>!m.IsQueuedForDeletion())!=2)
                            throw new Exception("Expected single jaw blade and original grip");
                        if(!float.IsFinite(spiritEdge.Scale.X)||spiritEdge.Scale.X<=0||spiritEdge.Scale.X>1.12f)
                            throw new Exception("Weapon reveal scale");
                        var v=blade.Mesh.GetFaces();
                        if(v.Length<650||v.Length>760||v.Any(p=>!float.IsFinite(p.X+p.Y+p.Z)||
                            p.X<-.35f*growth||p.X>.33f*growth||p.Y<-.205f*growth||
                            p.Y>Height(1.51f)+.005f||Mathf.Abs(p.Z)>.121f*growth))
                            throw new Exception("Tiburon geometry bounds "+v.Length);
                        var box=blade.GetAabb();
                        if(Mathf.Abs(box.Size.X-.668f*growth)>.005f||
                            Mathf.Abs(box.End.Y-Height(1.51f))>.005f)
                            throw new Exception("Broad shark tooth silhouette lost");
                        // Three grooves are genuine cuts in the central prism
                        // depth on both faces, not another texture or projectile.
                        foreach(var (y,d) in new[]{(.48f,.035f),(.67f,.033f),(.86f,.03f)})
                        {
                            foreach(float sign in new[]{-1f,1f})
                            {
                                if(!v.Any(p=>Mathf.Abs(p.Z-sign*d*growth)<.001f&&
                                    Mathf.Abs(p.Y-(Height(y)-.018f*growth))<.001f) ||
                                   !v.Any(p=>Mathf.Abs(p.Z-sign*d*growth)<.001f&&
                                    Mathf.Abs(p.Y-(Height(y)+.018f*growth))<.001f))
                                    throw new Exception("Missing actual recessed pair "+y);
                            }
                        }
                        return blade;
                    }
                    actor.WearRelease(visual,0);
                    var initial=Check();
                    var initialEdge=(Node3D)initial.GetParent();
                    if(initialEdge.Scale.X>=.01f)throw new Exception("Blade appeared before unfold");
                    for(int i=1;i<=60;i++)
                    {
                        float t=i/60f;
                        actor.Root.Position=new(2.9f*t,.23f*Mathf.Sin(t*4),-t*2.6f);
                        actor.Root.Rotation=Vector3.Up*(1.25f*t);
                        actor.LocalMotion=new(2.5f,0,-3.4f);
                        actor.InAir=i>34&&i<46;
                        actor.VerticalSpeed=actor.InAir?2:0;
                        if(i==19)actor.BeginStrike(3);
                        actor.AdvanceRelease(1f/60f);
                        actor.Pose(t,1f/60f,true,i>46&&i<54);
                        if(Check()!=initial)throw new Exception("Per-frame weapon regeneration");
                    }
                    if(Mathf.Abs(initialEdge.Scale.X-1)>.015f)
                        throw new Exception("Tooth did not unfold with parent");
                    if(original.Any(pair=>pair.Key.Layers!=0))throw new Exception("Old weapon leaked into release");

                    actor.RegaliaFx!.Change(.65f);
                    var changed=Check();
                    if(initial==changed||!initial.IsQueuedForDeletion())
                        throw new Exception("Same-frame resculpt leaked");
                    actor.WearRelease(visual,.75f);
                    var rewear=Check();
                    if(rewear==changed||!changed.GetParent().IsQueuedForDeletion())
                        throw new Exception("Same-frame rewear leaked weapon root");
                    actor.RegaliaFx!.Fold();actor.AdvanceRelease(1);
                    if(actor.RegaliaFx!=null||Blades().Any(Active))
                        throw new Exception("Tiburon fold failed");
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    if(Blades().Length!=0||GodotObject.IsInstanceValid(initial)||
                        GodotObject.IsInstanceValid(changed)||GodotObject.IsInstanceValid(rewear)||
                        original.Any(pair=>pair.Key.Layers!=pair.Value))
                        throw new Exception("Blade cleanup or sealed weapon restoration failed");
                    int other=Array.FindIndex(SchoolCatalog.Routes[5],s=>s.Name=="Blue Prowler");
                    actor.WearRelease(new ReleaseVisual(5,Motif.Star,Pattern.Duel,0,other,Segunda:second),.5f);
                    if(Blades().Any(Active))throw new Exception("Wrong school borrowed Tiburon");
                    actor.ClearRelease();
                    cases++;
                    GD.Print($"TIBURON BLADE PASS {key} female={female} build={build} second={second}");
                }
                finally
                {
                    actor.Root.QueueFree();
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                }
            }
            GD.Print($"TIBURON BLADE COMPLETE {cases} socket, gill, silhouette and cleanup checks");
            GetTree().Quit(cases==24?0:1);
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
