// Test-only fixture in disposable game assembly, with no character saves.
using Godot;
namespace Adventure;

public partial class PanteraHeadCheck : Node3D
{
    public override async void _Ready()
    {
        try
        {
            int cases=0;
            foreach(string key in new[]{"Blue Prowler","Sky Panther"})
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Athletic,Look.Lean,Look.Broad})
            foreach(bool second in new[]{false,true})
            {
                var look=Look.Portrait(5,female).Style with {Build=build};
                var actor=new Actor(this,5,"Pantera QA",look:look);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                try
                {
                    var school=SchoolCatalog.Routes[5].Single(s=>s.Name==key);
                    int index=Array.IndexOf(SchoolCatalog.Routes[5],school);
                    var visual=new ReleaseVisual(5,school.Motif,school.Pattern,0,index,Segunda:second);
                    var joint=actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot");
                    int before=joint.GetChildCount();
                    actor.WearRelease(visual,0);

                    MeshInstance3D Check()
                    {
                        var part=joint.GetNodeOrNull<MeshInstance3D>("Canon_Pantera_FelineHead");
                        if(part==null || part.GetParent()!=joint || part.Mesh==null ||
                            joint.GetChildCount()!=before+1)
                            throw new Exception("Pantera head is not a single joint-mounted mesh");
                        var verts=part.Mesh.GetFaces();
                        if(verts.Length!=84 || verts.Any(v=>!float.IsFinite(v.X+v.Y+v.Z) ||
                            Mathf.Abs(v.X)>.31f || v.Y<-.18f || v.Y>.50f ||
                            Mathf.Abs(v.Z)>.20f || (v.Y>-.038f && v.Y<.145f)))
                            throw new Exception("Pantera head contour / eye clearance changed");
                        if(!part.Position.IsZeroApprox() || !part.Rotation.IsZeroApprox() ||
                            !part.GlobalTransform.IsEqualApprox(joint.GlobalTransform * part.Transform))
                            throw new Exception("Pantera head detached from live pose");
                        return part;
                    }

                    var original=Check();
                    if(original.Scale.X>=.01f)throw new Exception("Head failed to gather with release");
                    for(int i=1;i<=60;i++)
                    {
                        float t=i/60f;
                        actor.Root.Position=new(t*4f,.25f*Mathf.Sin(t*4f),-t*2f);
                        actor.Root.Rotation=Vector3.Up*t*1.8f;
                        actor.LocalMotion=new(2.2f,0,-4.0f);
                        if(i==20)actor.BeginStrike(3);
                        actor.AdvanceRelease(1f/60f);
                        actor.Pose(t,1f/60f,true,i>34 && i<47);
                        var part=Check();
                        if(part!=original || !float.IsFinite(part.Scale.X) || part.Scale.X<=0 || part.Scale.X>1.12f)
                            throw new Exception("Pantera head lifetime or reveal scale");
                    }
                    if(Mathf.Abs(original.Scale.X-1f)>.015f)
                        throw new Exception("Pantera head failed to unfold");

                    // Resculpt and same-frame rewear must leave one named
                    // child, then fold/dispose restore exact prior head roster.
                    actor.RegaliaFx!.Change(.65f);
                    var changed=Check();
                    if(changed==original || !original.IsQueuedForDeletion())
                        throw new Exception("Pantera same-frame resculpt leaked old head");
                    actor.WearRelease(visual,.75f);
                    var replacement=Check();
                    if(replacement==changed || !changed.IsQueuedForDeletion())
                        throw new Exception("Pantera rewear leaked old head");
                    actor.RegaliaFx!.Fold();actor.AdvanceRelease(1);
                    if(actor.RegaliaFx!=null || joint.GetChildCount()!=before ||
                       joint.HasNode("Canon_Pantera_FelineHead"))
                        throw new Exception("Pantera fold failed to restore head");
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    if(GodotObject.IsInstanceValid(original)||GodotObject.IsInstanceValid(changed)||
                       GodotObject.IsInstanceValid(replacement))
                        throw new Exception("Pantera queued cosmetic not freed");

                    // Different Arrancar school must not get the Pantera head.
                    var other=new ReleaseVisual(5,Motif.Tide,Pattern.Weave,0,
                        Array.FindIndex(SchoolCatalog.Routes[5],s=>s.Name=="Flood Shark"));
                    actor.WearRelease(other,.5f);
                    if(joint.GetChildCount()!=before || joint.HasNode("Canon_Pantera_FelineHead"))
                        throw new Exception("Incorrect school head attachment");
                    actor.ClearRelease();
                    cases++;
                    GD.Print($"PANTERA HEAD PASS {key} female={female} build={build} stage={second}");
                }
                finally
                {
                    actor.Root.QueueFree();
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                }
            }
            GD.Print($"PANTERA HEAD COMPLETE {cases} live joint/contour/cleanup checks");
            GetTree().Quit(cases==24?0:1);
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
