using Godot;
namespace Adventure;

// Actual native mesh/pose tests; no GPU raster or art approval is implied.
public partial class HeroCutV5Check:Node3D
{
    public override async void _Ready(){
        try{await Actor.CheckHeroCutV5(this);GetTree().Quit();}
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
internal sealed partial class Actor
{
    internal static async Task CheckHeroCutV5(Node3D scene)
    {
        bool v4=HeroCutV4Enabled,v5=HeroCutV5Enabled,atelier=HeroAtelier2Enabled,portrait=HeroPortraitV3Enabled,
            academy=AcademyTailorV2Enabled,manga=MangaEyeArtEnabled,uniform=HeroUniformSculptEnabled;
        try{
            HeroCutV4Enabled=true;HeroAtelier2Enabled=HeroPortraitV3Enabled=AcademyTailorV2Enabled=false;
            MangaEyeArtEnabled=HeroUniformSculptEnabled=true;
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad}){
                var look=Look.Dusk with{Build=build};var bytes=look.Pack();
                HeroCutV5Enabled=false;var old=new Actor(scene,1,"Dusk V4",look:look);
                HeroCutV5Enabled=true;var fresh=new Actor(scene,1,"Dusk V5",look:look);
                try{
                    CutNeed(!old.heroCutV5&&fresh.heroCutV5&&old.heroCutV4&&fresh.heroCutV4&&look.Pack().SequenceEqual(bytes),"V5 literal scope and packet");
                    CutNeed(CutMeshes(old).Length==CutMeshes(fresh).Length,"V5 no new draw owner");
                    var a=(ArrayMesh)old.forelock!.Mesh;var b=(ArrayMesh)fresh.forelock!.Mesh;
                    CutSurface(b,"V5 tapered loft surface");
                    using var ar=b.SurfaceGetArrays(0);
                    var p=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var uv=ar[(int)Mesh.ArrayType.TexUV].AsVector2Array();var ix=ar[(int)Mesh.ArrayType.Index].AsInt32Array();
                    CutNeed(p.Length==1274&&p.Length>CutPoints(a).Length&&uv.Length==p.Length&&
                        uv.All(q=>q.IsFinite()&&q.X>=0&&q.X<=1&&q.Y>=0&&q.Y<=1)&&
                        ix.Length>7000&&ix.Length%3==0,"14-sided directed loft/strand UV native count");
                    CutNeed(b.GetBlendShapeCount()==3&&b.SurfaceGetBlendShapeArrays(0).Count==3,"V5 actual three hair keys");
                    foreach(var data in b.SurfaceGetBlendShapeArrays(0)){
                        var key=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                        var n=data[(int)Mesh.ArrayType.Normal].AsVector3Array();
                        CutNeed(key.Length==p.Length&&n.Length==p.Length&&key.All(q=>q.IsFinite())&&
                            n.All(q=>q.IsFinite()&&Mathf.Abs(q.LengthSquared()-1)<.08f),"V5 complete normalized morph mesh");
                    }
                    CutNeed(FringeDepth.TryGetValue((5012,true),out var shade)&&
                        shade==fresh.fringeReceiver!.GetShaderParameter("bang_depth").AsGodotObject()&&
                        shade!=old.fringeReceiver!.GetShaderParameter("bang_depth").AsGodotObject(),"V5 actual separate baked shadow");
                    CutNeed(((ShaderMaterial)fresh.forelock.MaterialOverride).GetShaderParameter("hero_cut_v5_lock").AsBool()&&
                        !((ShaderMaterial)fresh.crownLocks!.MaterialOverride).GetShaderParameter("hero_cut_v5_lock").AsBool(),"V5 strand material owner only");
                    var face=HeroCutV5Faces[(1,false)];var oldFace=HeroCutFaces[(1,false)];
                    CutSurface(face.Skull,"V5 head");CutNeed(face.Skull!=oldFace.Skull&&
                        Mathf.Sqrt(CutDelta(face.Skull,oldFace.Skull))>.003f,"V5 independent reshaped head");
                    var m=(ArrayMesh)fresh.expression!.Mesh;
                    using var d=m.SurfaceGetArrays(0);
                    var q0=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    CutNeed(m.GetBlendShapeCount()==7&&m.SurfaceGetBlendShapeArrays(0).Count==7,"V5 seven face keys");
                    foreach(var data in m.SurfaceGetBlendShapeArrays(0)){
                        var keys=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                        CutNeed(keys.Length==q0.Length&&keys.All(q=>q.IsFinite()&&q.Z<-.045f),"V5 complete projected morph");
                        for(int j=0;j<q0.Length;j++){
                            var q=q0[j];if(Mathf.Abs(q.X)<.015f||Mathf.Abs(q.X)>.16f||q.Y<-.05f||q.Y>.05f)continue;
                            float lift=face.Surface.Project(new(q.X,q.Y),0).Z-q.Z;
                            if(!new[]{.0037f,.0042f,.0048f,.0054f,.0058f,.0064f}.Any(v=>Mathf.Abs(lift-v)<.00009f))continue;
                            float fit=face.Surface.Project(new(keys[j].X,keys[j].Y),0).Z;
                            CutNeed(Mathf.Abs(fit-keys[j].Z-lift)<.00018f,"V5 actual iris seated");
                        }
                    }
                    // Entire V4 wardrobe and all physical pose anchors unchanged.
                    for(int i=0;i<2;i++)CutNeed(CutPoints(old.trouser[i]!.Mesh).SequenceEqual(CutPoints(fresh.trouser[i]!.Mesh)),"V5 original V4 hakama");
                    CutNeed(CutPoints(((MeshInstance3D)old.Rig.UpperBodyPivot.GetNode("Tunic")).Mesh)
                        .SequenceEqual(CutPoints(((MeshInstance3D)fresh.Rig.UpperBodyPivot.GetNode("Tunic")).Mesh)),"V5 original V4 tunic");
                    CutNeed(old.hakama!.GetShaderParameter("pigment").AsColor()==fresh.hakama!.GetShaderParameter("pigment").AsColor(),"V5 original dye");
                    CutPose(old,fresh);
                    GD.Print($"HERO CUT 5 build {build} actual loft vertices {p.Length}, tris {ix.Length/3}, skull RMS {Mathf.Sqrt(CutDelta(face.Skull,oldFace.Skull)):F4}");
                }
                finally{old.Root.QueueFree();fresh.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
            }
            foreach(var look in new[]{Look.Dawn,Look.Dusk with{Hair=2},Look.Dusk with{Outfit=Look.Academy}}){
                HeroCutV5Enabled=true;var control=new Actor(scene,1,"V5 control",look:look);
                CutNeed(!control.heroCutV5&&control.heroCutV4,"V5 no unrelated saved style or wardrobe");
                control.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            }
            HeroCutV4Enabled=false;HeroCutV5Enabled=true;var implicitV4=new Actor(scene,1,"V5 flag only",look:Look.Dusk);
            CutNeed(implicitV4.heroCutV5&&implicitV4.heroCutV4,"V5 flag composes V4 without separate argument");
            implicitV4.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            GD.Print("HERO CUT 5 PASS 3 native Dusk builds, 3x72 paired poses, actual new hair topology/UVs, all morphs, wardrobe and unrelated controls.");
        }
        finally{
            HeroCutV4Enabled=v4;HeroCutV5Enabled=v5;HeroAtelier2Enabled=atelier;HeroPortraitV3Enabled=portrait;
            AcademyTailorV2Enabled=academy;MangaEyeArtEnabled=manga;HeroUniformSculptEnabled=uniform;
        }
    }
}
