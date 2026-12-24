// Test-only fixture in disposable game assembly, with no character saves.
using Godot;
namespace Adventure;

public partial class PanteraHeadV2Check : Node3D
{
    public override async void _Ready()
    {
        try
        {
            if(ReleaseRegalia.PanteraHeadV2Enabled)
                throw new Exception("Fixture must start with default off; toggles are isolated");
            var packed=GD.Load<PackedScene>(ReleaseRegalia.PanteraHeadV2Path) ?? throw new Exception("Missing imported source");
            var imported=packed.Instantiate();
            var source=imported as MeshInstance3D ?? imported.FindChildren("*","MeshInstance3D",true,false).Single() as MeshInstance3D
                ?? throw new Exception("Imported source mesh missing");
            var exact=source.Mesh!.GetFaces();
            if(exact.Length!=4740)throw new Exception("Imported triangle count");
            var exactArrays=source.Mesh.SurfaceGetArrays(0);
            var exactPositions=exactArrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var exactNormals=exactArrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
            var exactUvs=exactArrays[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var exactIndices=exactArrays[(int)Mesh.ArrayType.Index].AsInt32Array();
            if(exactPositions.Length!=exactNormals.Length || exactPositions.Length!=exactUvs.Length ||
               exactIndices.Length!=4740 || exactUvs.Any(v=>!v.IsFinite() || v.X<0 || v.X>1 || v.Y<0 || v.Y>1))
                throw new Exception("Imported native array/UV validity");
            int cases=0,frames=0;
            foreach(string key in new[]{"Blue Prowler","Sky Panther"})
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Athletic,Look.Lean,Look.Broad})
            foreach(bool second in new[]{false,true})
            {
                var look=Look.Portrait(5,female).Style with {Build=build};
                var actor=new Actor(this,5,"Pantera QA V2",look:look);
                var control=new Actor(this,5,"Pantera QA classic",look:look);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                try
                {
                    var school=SchoolCatalog.Routes[5].Single(s=>s.Name==key);
                    int index=Array.IndexOf(SchoolCatalog.Routes[5],school);
                    var visual=new ReleaseVisual(5,school.Motif,school.Pattern,0,index,Segunda:second);
                    var joint=actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot");
                    int before=joint.GetChildCount();
                    ReleaseRegalia.PanteraHeadV2Enabled=false;
                    control.WearRelease(visual,0);
                    ReleaseRegalia.PanteraHeadV2Enabled=true;
                    actor.WearRelease(visual,0);
                    var controlJoint=control.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot");
                    if(controlJoint.GetNode<MeshInstance3D>("Canon_Pantera_FelineHead").Mesh!.GetFaces().Length!=84)
                        throw new Exception("Classic control changed");
                    actor.PanteraV2AssertExpression(control);

                    MeshInstance3D Check()
                    {
                        var part=joint.GetNodeOrNull<MeshInstance3D>("Canon_Pantera_FelineHead");
                        if(part==null || part.GetParent()!=joint || part.Mesh==null ||
                            joint.GetChildCount()!=before+1)
                            throw new Exception("Pantera head is not a single joint-mounted mesh");
                        var verts=part.Mesh.GetFaces();
                        if(!verts.SequenceEqual(exact) || verts.Any(v=>!float.IsFinite(v.X+v.Y+v.Z) ||
                            Mathf.Abs(v.X)>.31f || v.Y<-.18f || v.Y>.50f ||
                            Mathf.Abs(v.Z)>.20f || (v.Y>-.038f && v.Y<.145f)))
                            throw new Exception("Pantera head contour / eye clearance changed");
                        for(int i=0;i<verts.Length;i+=3)
                        {
                            float a=verts[i].Y,b=verts[i+1].Y,c=verts[i+2].Y;
                            if(Mathf.Min(a,Mathf.Min(b,c))<.145f && Mathf.Max(a,Mathf.Max(b,c))>-.038f)
                                throw new Exception("Triangle crosses protected animated eye strip");
                        }
                        var a1=part.Mesh.SurfaceGetArrays(0);
                        if(!exactPositions.SequenceEqual(a1[(int)Mesh.ArrayType.Vertex].AsVector3Array()) ||
                           !exactNormals.SequenceEqual(a1[(int)Mesh.ArrayType.Normal].AsVector3Array()) ||
                           !exactUvs.SequenceEqual(a1[(int)Mesh.ArrayType.TexUV].AsVector2Array()) ||
                           !exactIndices.SequenceEqual(a1[(int)Mesh.ArrayType.Index].AsInt32Array()) ||
                           part.MaterialOverride!=null || part.Skin!=null ||
                           part.Mesh.SurfaceGetMaterial(0)!=source.Mesh.SurfaceGetMaterial(0))
                            throw new Exception("Imported mesh/atlas ownership differs");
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
                        control.Root.Position=actor.Root.Position;
                        control.Root.Rotation=actor.Root.Rotation;
                        control.LocalMotion=actor.LocalMotion;
                        if(i==20)control.BeginStrike(3);
                        control.AdvanceRelease(1f/60f);
                        control.Pose(t,1f/60f,true,i>34 && i<47);
                        actor.PanteraV2AssertExpression(control);
                        frames++;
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

                    // Simulate an absent resource in the same loader, never delete source.
                    ReleaseRegalia.PanteraV2MissingForQa=true;
                    actor.WearRelease(visual,.75f);
                    var fallback=joint.GetNode<MeshInstance3D>("Canon_Pantera_FelineHead");
                    if(fallback.Mesh!.GetFaces().Length!=84 || joint.GetChildCount()!=before+1)
                        throw new Exception("Missing asset did not fall back to original single owner");
                    actor.ClearRelease();
                    ReleaseRegalia.PanteraV2MissingForQa=false;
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
                    ReleaseRegalia.PanteraHeadV2Enabled=false;
                    ReleaseRegalia.PanteraV2MissingForQa=false;
                    control.Root.QueueFree();
                    actor.Root.QueueFree();
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                }
            }
            imported.Free();
            GD.Print($"PANTERA HEAD V2 COMPLETE {cases} live joint/contour/cleanup, {frames} paired expressions and poses");
            GetTree().Quit(cases==24 && frames==1440?0:1);
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}

internal sealed partial class ReleaseRegalia
{
    internal static bool PanteraV2MissingForQa;
    partial void PanteraHeadV2PathForQa(ref string path)
    {
        if(PanteraV2MissingForQa)path="res://models/pantera-v2/intentional-absent-qa.glb";
    }
}

internal sealed partial class Actor
{
    internal void PanteraV2AssertExpression(Actor other)
    {
        void Compare(MeshInstance3D? a,MeshInstance3D? b)
        {
            if(a==null && b==null)return;
            if(a==null || b==null || a.Visible!=b.Visible || a.GetBlendShapeCount()!=b.GetBlendShapeCount() ||
               !a.Transform.IsEqualApprox(b.Transform))
                throw new Exception("Underlying expression owner changed");
            for(int k=0;k<a.GetBlendShapeCount();k++)
                if(Mathf.Abs(a.GetBlendShapeValue(k)-b.GetBlendShapeValue(k))>.0001f)
                    throw new Exception("Expression timing or active shape changed");
        }
        Compare(expression,other.expression);
        Compare(secondEye,other.secondEye);
    }
}
