using Godot;
using System;
using System.IO;
using System.Threading.Tasks;
namespace Adventure;

public partial class MenosV4ArtCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/menos-v4-art-test");
        if(DisplayServer.GetName()!="headless" ||
           !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Menos silhouette test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckMenosV4Art).CallDeferred();
    }
}
public partial class Expedition
{
    protected async void CheckMenosV4Art()
    {
        static void Check(bool pass,string why)
        {
            if(!pass)throw new InvalidOperationException(why);
        }
        async Task Frame(){await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
        int trials=0,frames=0;
        static Mesh ImportMesh(string path)
        {
            var scene=GD.Load<PackedScene>(path).Instantiate();
            try
            {
                var source=scene as MeshInstance3D ??
                    scene.FindChildren("*","MeshInstance3D",true,false).Single() as MeshInstance3D;
                return source?.Mesh??throw new InvalidOperationException("Missing exact imported source");
            }
            finally{scene.Free();}
        }
        static void Exact(MeshInstance3D part,Mesh expected)
        {
            Check(part.Mesh!=null && part.Skin==null && part.Transform.IsEqualApprox(Transform3D.Identity),
                "Art mesh local owner/skin");
            using var a=part.Mesh!.SurfaceGetArrays(0);using var b=expected.SurfaceGetArrays(0);
            Check(a[(int)Mesh.ArrayType.Vertex].AsVector3Array().SequenceEqual(b[(int)Mesh.ArrayType.Vertex].AsVector3Array()) &&
                a[(int)Mesh.ArrayType.Normal].AsVector3Array().SequenceEqual(b[(int)Mesh.ArrayType.Normal].AsVector3Array()) &&
                a[(int)Mesh.ArrayType.TexUV].AsVector2Array().SequenceEqual(b[(int)Mesh.ArrayType.TexUV].AsVector2Array()) &&
                a[(int)Mesh.ArrayType.Color].AsColorArray().SequenceEqual(b[(int)Mesh.ArrayType.Color].AsColorArray()) &&
                a[(int)Mesh.ArrayType.Index].AsInt32Array().SequenceEqual(b[(int)Mesh.ArrayType.Index].AsInt32Array()) &&
                part.MaterialOverride==expected.SurfaceGetMaterial(0),
                "Exact imported native mesh/pigment/material unchanged");
        }
        static bool Under(Node node,Node ancestor)
        {
            for(Node? n=node;n!=null;n=n.GetParent())if(n==ancestor)return true;
            return false;
        }
        try
        {
            Check(!HollowInkCarapace.MenosV4Enabled,"Default must be off; fixture toggles internally");
            var exactRobe=ImportMesh(HollowInkCarapace.MenosV4RobePath);
            var exactHood=ImportMesh(HollowInkCarapace.MenosV4CowlPath);
            AddChild(audio);AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Athletic,Look.Lean,Look.Broad})
            {
                j=new Journey();j.Choose(3);
                for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
                j.OriginHit(0,1,true,false,1);
                j.OriginHit(0,1,false,false,1);
                j.OriginHit(2,1,false,false,1);
                j.StartTestRun();
                wardrobe=Wardrobe.Starter(3);
                wardrobe.Forms[3]=Look.Portrait(3,female).Style with{Build=build};
                Build();
                if(trials==0)SetupNetwork();
                await Frame();await Frame();
                var head=player.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot");
                var left=head.GetNode<Node3D>("HollowBaseHornLeft");
                var right=head.GetNode<Node3D>("HollowBaseHornRight");
                Check(left.Visible && right.Visible && j.HollowEvolutionStage==0,"small base horns");
                Check(j.ConsumeHollow(false)&&j.EvolveHollow(),"Medium path");
                ApplyHollowForm();
                Check(j.ConsumeHollow(false)&&j.RecordHollowHit(1,false,false,false,false)&&j.EvolveHollow(),"Large path");
                ApplyHollowForm();
                Check(left.Visible && right.Visible && j.HollowEvolutionStage==2,"large base horns");
                await Frame();await Frame();
                var owners=player.MenosV4QaOwners();
                Check(owners.Count>=2 && owners.Any(x=>x.Value==head),"Exact HairStyle/accessories captured");
                Check(owners.Count(x=>x.Key is MeshInstance3D mesh&&mesh.Skin!=null)==
                    player.MenosV4QaActualNapeCount(),"Exact generated Nape owner only");
                var initiallyHidden=owners.Keys.First();
                initiallyHidden.Visible=false; // Prove false snapshots remain false, too.
                var snapshot=owners.ToDictionary(x=>x.Key,x=>(Parent:x.Value,Visible:x.Key.Visible,
                    Layers:x.Key is MeshInstance3D m?m.Layers:0u,
                    Shadow:x.Key is MeshInstance3D s?(int)s.CastShadow:-1));
                var protectedMeshes=head.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()
                    .Where(x=>!Under(x,left)&&!Under(x,right)&&!Under(x,hollowMask!)&&!owners.Keys.Any(o=>Under(x,o)))
                    .ToDictionary(x=>x,x=>(x.Mesh,x.MaterialOverride,x.Visible,x.Layers,x.CastShadow,BlendCount:x.GetBlendShapeCount()));
                Check(protectedMeshes.Count>=3 && player.MenosV4QaProtectedEyes().All(x=>protectedMeshes.ContainsKey(x)),
                    "Original mask/eye/face mesh owners present");
                var savedLook=wardrobe.Forms[3];
                void CheckOwners(bool concealed)
                {
                    Check(player.MenosV4Concealed==concealed && wardrobe.Forms[3]==savedLook,"Concealment/wardrobe state");
                    foreach(var (owner,old) in snapshot)
                    {
                        Check(GodotObject.IsInstanceValid(owner)&&owner.GetParent()==old.Parent&&
                            owner.Visible==(concealed?false:old.Visible),"Exact hair/adornment visibility");
                        if(owner is MeshInstance3D m)Check(m.Layers==old.Layers&&(int)m.CastShadow==old.Shadow,"Source layers/shadow untouched");
                    }
                    foreach(var (mesh,old) in protectedMeshes)
                        Check(GodotObject.IsInstanceValid(mesh)&&mesh.Mesh==old.Mesh&&mesh.MaterialOverride==old.MaterialOverride&&
                            mesh.Visible==old.Visible&&mesh.Layers==old.Layers&&mesh.CastShadow==old.CastShadow&&
                            mesh.GetBlendShapeCount()==old.BlendCount,"Original face/eye mesh untouched");
                }
                float[] FaceWeights()=>protectedMeshes.Keys.SelectMany(x=>Enumerable.Range(0,x.GetBlendShapeCount())
                    .Select(x.GetBlendShapeValue)).ToArray();
                var preWeights=FaceWeights();
                Check(j.ConsumeHollow(false)&&j.RecordHollowHit(0,false,true,false,false)&&j.EvolveHollow(),"Menos path");
                HollowInkCarapace.MenosV4Enabled=true;
                ApplyHollowForm();
                Check(preWeights.SequenceEqual(FaceWeights()),"Mount changed expression weights");
                CheckOwners(true);
                await Frame();await Frame();
                Check(!left.Visible && !right.Visible && j.HollowEvolutionStage==3,"Menos-only horn suppression");
                var robe=hollowCrest!.GetNode<MeshInstance3D>("MenosCeremonialMantle");
                var hood=hollowMask!.GetNode<MeshInstance3D>("MenosSableCowl");
                Check(robe.GetParent()==hollowCrest && hollowCrest!.GetParent()==player.Rig.UpperBodyPivot &&
                      hood.GetParent()==hollowMask && hollowMask!.GetParent()==head,"native attachment");
                Check(robe.Mesh!=null && hood.Mesh!=null && robe.MaterialOverride is StandardMaterial3D &&
                      hood.MaterialOverride is StandardMaterial3D,"actual material and mesh");
                var rv=robe.Mesh!.GetFaces();var hv=hood.Mesh!.GetFaces();
                Check(rv.Length==7416 && hv.Length==1596,"Exact V4 two-mesh triangle budget");
                Exact(robe,exactRobe);Exact(hood,exactHood);
                Check(hood.Mesh!.GetAabb().Position.Z>-.14f,"hood behind front eye plane");

                float minGround=float.PositiveInfinity,maxHeight=float.NegativeInfinity,maxSide=0;
                void Bounds(bool planted)
                {
                    CheckOwners(true);
                    Check(robe.GetParent()==hollowCrest && hood.GetParent()==hollowMask &&
                        robe.GlobalTransform.IsEqualApprox(hollowCrest!.GlobalTransform*robe.Transform)&&
                        hood.GlobalTransform.IsEqualApprox(hollowMask!.GlobalTransform*hood.Transform),
                        "Both exact live owner poses");
                    frames++;
                    foreach(var item in new[]{(node:robe,vertices:rv),(node:hood,vertices:hv)})
                    foreach(var v in item.vertices)
                    {
                        var p=item.node.ToGlobal(v)-player.Root.GlobalPosition;
                        Check(float.IsFinite(p.X+p.Y+p.Z),"finite animated geometry");
                        maxSide=Mathf.Max(maxSide,Mathf.Max(Mathf.Abs(p.X),Mathf.Abs(p.Z)));
                        maxHeight=Mathf.Max(maxHeight,p.Y);
                        if(planted)minGround=Mathf.Min(minGround,p.Y);
                    }
                }
                float clock=0;const float dt=1f/60f;
                for(int i=0;i<36;i++){clock+=dt;player.Pose(clock,dt,false);Bounds(true);}
                for(int i=0;i<60;i++){clock+=dt;player.Pose(clock,dt,true);Bounds(true);}
                foreach(int strike in new[]{1,2,3})
                {
                    player.BeginStrike(strike);
                    for(int i=0;i<40;i++){clock+=dt;player.Pose(clock,dt,false);Bounds(true);}
                    player.CancelStrike();
                }
                player.BeginStrike(3,true);
                for(int i=0;i<40;i++){clock+=dt;player.Pose(clock,dt,false);Bounds(false);}
                player.CancelStrike();
                Check(minGround>=-.04f && maxHeight<=4.25f && maxSide<=1.12f,
                    $"animated bounds ground={minGround:F3} height={maxHeight:F3} horizontal={maxSide:F3}");
                GD.Print($"MENOS BOUNDS female={female} build={build} vertices={rv.Length+hv.Length} ground={minGround:F3} height={maxHeight:F3} horizontal={maxSide:F3}");

                // Mutation re-fit replaces old nodes, not stacking geometry.
                Check(j.ToggleMutation(HollowMutation.Marrow),"Menos mutation");
                var priorCrest=hollowCrest!;var priorMask=hollowMask!;
                ApplyHollowForm();
                Check(priorCrest.IsQueuedForDeletion()&&priorMask.IsQueuedForDeletion()&&
                    priorCrest.GetParent()==null&&priorMask.GetParent()==null&&
                    hollowCrest!.GetParent()==player.Rig.UpperBodyPivot&&hollowMask!.GetParent()==head,
                    "Same-frame optional refit replaces original owner roots");
                CheckOwners(true);
                await Frame();await Frame();
                Check(!GodotObject.IsInstanceValid(robe) && !GodotObject.IsInstanceValid(hood),"old mesh cleanup");
                var refitRobe=hollowCrest!.GetNode<MeshInstance3D>("MenosCeremonialMantle");
                var refitHood=hollowMask!.GetNode<MeshInstance3D>("MenosSableCowl");
                Check(!left.Visible && !right.Visible,"Menos refit preserved");
                Exact(refitRobe,exactRobe);Exact(refitHood,exactHood);CheckOwners(true);

                // Missing one of either pinned assets must keep both original
                // meshes, restore all exact visibility, and never conceal.
                for(int missing=1;missing<=2;missing++)
                {
                    HollowInkCarapace.MenosV4MissingForQa=missing;
                    ApplyHollowForm();await Frame();await Frame();
                    var fallbackRobe=hollowCrest!.GetNode<MeshInstance3D>("MenosCeremonialMantle");
                    var fallbackHood=hollowMask!.GetNode<MeshInstance3D>("MenosSableCowl");
                    Check(fallbackRobe.Mesh!.GetFaces().Length+fallbackHood.Mesh!.GetFaces().Length==996,
                        "Atomic classic art fallback");
                    CheckOwners(false);
                    Check(!GodotObject.IsInstanceValid(refitRobe)&&!GodotObject.IsInstanceValid(refitHood),
                        "Actual optional meshes retired on fallback");
                    HollowInkCarapace.MenosV4MissingForQa=0;
                    ApplyHollowForm();await Frame();await Frame();
                    refitRobe=hollowCrest!.GetNode<MeshInstance3D>("MenosCeremonialMantle");
                    refitHood=hollowMask!.GetNode<MeshInstance3D>("MenosSableCowl");
                    Exact(refitRobe,exactRobe);Exact(refitHood,exactHood);CheckOwners(true);
                    Check(!GodotObject.IsInstanceValid(fallbackRobe)&&!GodotObject.IsInstanceValid(fallbackHood),
                        "Classic fallback cleanup");
                }

                // Real existing prerequisites and same-actor next evolution.
                j.Investigate();
                for(int i=0;i<4;i++){j.ConsumeHollow(false);j.Defeat();}
                j.ConsumeHollow(false);j.Defeat(true);
                Check(j.Cleared==1 && j.HollowKills>=7,"Menos guardian prerequisite");
                release=new();release.Land(true,false,false,false);ActivateRelease();
                Check(Released && j.RecordHollowHit(2,false,false,false,Released) &&
                      j.RecordHollowHit(0,true,false,false,Released),"Menos release mark APIs");
                CheckOwners(true);
                TickRelease(ReleaseState.Duration+1);
                CheckOwners(true);
                Check(!Released && j.EvolveHollow() && j.HollowEvolutionStage==4,"Adjuchas path");
                ApplyHollowForm();await Frame();await Frame();
                Check(left.Visible && right.Visible &&
                      hollowCrest!.GetNodeOrNull<MeshInstance3D>("MenosCeremonialMantle")==null &&
                      hollowMask!.GetNodeOrNull<MeshInstance3D>("MenosSableCowl")==null &&
                      !GodotObject.IsInstanceValid(refitRobe) && !GodotObject.IsInstanceValid(refitHood),
                      "Menos-only cleanup and same original horn restoration");
                CheckOwners(false);
                HollowInkCarapace.MenosV4Enabled=false;
                trials++;
            }
            GD.Print($"MENOS V4 ART COMPLETE {trials}/6 body variants, {frames} native poses, exact fallback/restore");
            GetTree().Quit(trials==6&&frames==1536?0:1);
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
        finally{HollowInkCarapace.MenosV4Enabled=false;HollowInkCarapace.MenosV4MissingForQa=0;}
    }
}

internal static partial class HollowInkCarapace
{
    internal static int MenosV4MissingForQa;
    static partial void MenosV4PathsForQa(ref string robe,ref string cowl)
    {
        if(MenosV4MissingForQa==1)robe="res://models/menos-v4/intentionally-absent-robe.glb";
        if(MenosV4MissingForQa==2)cowl="res://models/menos-v4/intentionally-absent-cowl.glb";
    }
}
internal sealed partial class Actor
{
    internal Dictionary<Node3D,Node> MenosV4QaOwners()=>new(menosV4Owners);
    internal int MenosV4QaActualNapeCount()=>useSkeleton&&fringe.GetNodeOrNull<MeshInstance3D>("Nape")!=null?1:0;
    internal MeshInstance3D[] MenosV4QaProtectedEyes()=>new[]{expression,secondEye}.OfType<MeshInstance3D>().ToArray();
}
