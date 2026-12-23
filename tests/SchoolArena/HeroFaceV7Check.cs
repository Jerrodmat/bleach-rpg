using Godot;
namespace Adventure;

// Native actual face/morph/skeleton gate. Not a rendered-quality assertion.
public partial class HeroFaceV7Check:Node3D
{
    public override async void _Ready(){
        try{await Actor.CheckHeroFaceV7(this);GetTree().Quit();}
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
internal sealed partial class Actor
{
    static float V7ApertureArea(bool female,bool wide,bool v7,EyeKey key,bool v7B=false)
    {
        var m=EyeMetrics.For(female,1,wide,v7,v7B);
        var poly=EyeWhiteShape(female,wide,v7).Select(p=>new Vector2(.073f+(p.X-.073f)*m.Width,WhiteY(female,m,p.X,p.Y,1,key,v7,v7B))).ToArray();
        float area=0;for(int i=0;i<poly.Length;i++)area+=poly[i].Cross(poly[(i+1)%poly.Length]);
        return Mathf.Abs(area)*.5f;
    }
    internal static async Task CheckHeroFaceV7(Node3D scene)
    {
        bool prior=HeroFaceV7Enabled,priorB=HeroFaceV7BEnabled,priorC=HeroFaceV7CEnabled,v4=HeroCutV4Enabled,v5=HeroCutV5Enabled,atelier=HeroAtelier2Enabled,
            portrait=HeroPortraitV3Enabled,academy=AcademyTailorV2Enabled,eyes=MangaEyeArtEnabled,uniform=HeroUniformSculptEnabled;
        try{
            HeroFaceV7CEnabled=false;
            HeroFaceV7BEnabled=false;HeroCutV4Enabled=HeroCutV5Enabled=true;HeroAtelier2Enabled=HeroPortraitV3Enabled=AcademyTailorV2Enabled=false;
            MangaEyeArtEnabled=HeroUniformSculptEnabled=true;
            for(int sex=0;sex<2;sex++)foreach(int outfit in new[]{7,Look.Academy})foreach(int build in new[]{0,1,2}){
                var look=(sex==0?Look.Dusk:Look.Dawn) with{Outfit=outfit,Build=build};var packet=look.Pack();
                HeroFaceV7Enabled=false;var old=new Actor(scene,1,"Old face",look:look);
                HeroFaceV7Enabled=true;var fresh=new Actor(scene,1,"V7 face",look:look);
                try{
                    CutNeed(!old.heroFaceV7&&fresh.heroFaceV7&&look.Pack().SequenceEqual(packet),"V7 scope and unchanged Look packet");
                    CutNeed(CutMeshes(old).Length==CutMeshes(fresh).Length,"V7 same draw owners");
                    var previous=old.heroCutV5?HeroCutV5Faces[(1,look.Female)]:HeroCutFaces[(1,look.Female)];
                    var fit=HeroFaceV7Faces[(1,look.Female)];var src=Sculpt(look.Female?"FemaleHead":"MaleHead")!;
                    CutSurface(fit.Skull,"V7 actual skull");
                    var a=CutPoints(previous.Skull);var b=CutPoints(fit.Skull);var orig=CutPoints(src);
                    CutNeed(a.Length==b.Length&&b.Length==orig.Length&&Mathf.Sqrt(CutDelta(previous.Skull,fit.Skull))>.005f,"V7 distinct authored skull mesh");
                    for(int i=0;i<b.Length;i++)if(orig[i].Y>=.082f)
                        CutNeed(orig[i].DistanceTo(b[i])<.00001f,"V7 exact scalp and upper temple seat");
                    var jaw=Enumerable.Range(0,b.Length).Where(i=>orig[i].Y<-.10f&&orig[i].Y>-.165f).ToArray();
                    CutNeed(jaw.Average(i=>Mathf.Abs(b[i].X))>jaw.Average(i=>Mathf.Abs(a[i].X))+.004f,"V7 less pinched mandible");
                    var nose=Enumerable.Range(0,b.Length).Where(i=>Mathf.Abs(orig[i].X)<.012f&&orig[i].Y<-.060f&&orig[i].Y>-.095f&&orig[i].Z<-.12f).ToArray();
                    CutNeed(nose.Length>0&&nose.Min(i=>b[i].Z)>nose.Min(i=>a[i].Z)+.008f,"V7 restrained nose projection");
                    float oldArea=V7ApertureArea(look.Female,old.HeroWideEye,false,EyeKey.Focus),newArea=V7ApertureArea(look.Female,fresh.HeroWideEye,true,EyeKey.Focus);
                    CutNeed(newArea>1.30f*oldArea&&newArea<3*oldArea,"V7 material Focus aperture improvement");
                    var face=(ArrayMesh)fresh.expression!.Mesh;
                    using var data=face.SurfaceGetArrays(0);
                    var rest=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var keys=face.SurfaceGetBlendShapeArrays(0);
                    CutNeed(face.GetBlendShapeCount()==7&&keys.Count==7&&rest.Length>0,"V7 seven native face keys");
                    int irisSamples=0;
                    for(int key=0;key<keys.Count;key++){
                        var points=keys[key][(int)Mesh.ArrayType.Vertex].AsVector3Array();
                        CutNeed(points.Length==rest.Length&&points.All(v=>v.IsFinite()&&v.Z<-.045f),"V7 actual complete expression projection");
                        for(int i=0;i<rest.Length;i++){
                            var q=rest[i];
                            if(Mathf.Abs(q.X)<.023f||Mathf.Abs(q.X)>.14f||q.Y<-.065f||q.Y>.055f)continue;
                            float lift=fit.Surface.Project(new(q.X,q.Y),0).Z-q.Z;
                            if(!new[]{.0037f,.0042f,.0048f,.0054f,.0058f,.0064f}.Any(l=>Mathf.Abs(lift-l)<.00010f))continue;
                            irisSamples++;
                            float z=fit.Surface.Project(new(points[i].X,points[i].Y),0).Z;
                            CutNeed(Mathf.Abs(z-points[i].Z-lift)<.0002f,"V7 iris/layer seated on new source mesh");
                            if(key==1)CutNeed(Mathf.Abs(Mathf.Abs(points[i].X)-.073f)<.0002f,"V7 closed-eye iris fully collapsed");
                        }
                    }
                    CutNeed(irisSamples>150,"V7 actual iris samples measured");
                    var skin=CutMeshes(fresh).FirstOrDefault(m=>m.MaterialOverride is ShaderMaterial mat&&mat.GetShaderParameter("hero_face_v7").AsBool());
                    CutNeed(skin!=null&&((ShaderMaterial)skin.MaterialOverride).GetShaderParameter("pigment").AsColor()==look.SkinColor,"V7 face material preserves complexion dye");
                    CutPose(old,fresh);
                    GD.Print($"HERO FACE 7 {look.Outfit} female={look.Female} build={build}: skull RMS {Mathf.Sqrt(CutDelta(previous.Skull,fit.Skull)):F4}, focus aperture area {oldArea:F5}->{newArea:F5}, iris samples {irisSamples}");
                }finally{old.Root.QueueFree();fresh.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
            }
            HeroFaceV7Enabled=true;
            foreach(int r in new[]{0,2,3,4,5}){
                var a=new Actor(scene,r,"V7 excluded origin",look:Look.Default(r));
                CutNeed(!a.heroFaceV7,"V7 excluded other origin");a.Root.QueueFree();
                await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            }
            var excluded=new Actor(scene,1,"V7 excluded wardrobe",look:Look.Dusk with{Outfit=6});
            CutNeed(!excluded.heroFaceV7,"V7 excluded nonrobe");excluded.Root.QueueFree();
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            GD.Print("HERO FACE 7 PASS 12 paired native outfits/sexes/builds, seven projected expressions including closed iris, exact 12x72 rig/contact pose, 6 controls");
        }finally{
            HeroFaceV7Enabled=prior;HeroFaceV7BEnabled=priorB;HeroFaceV7CEnabled=priorC;HeroCutV4Enabled=v4;HeroCutV5Enabled=v5;HeroAtelier2Enabled=atelier;
            HeroPortraitV3Enabled=portrait;AcademyTailorV2Enabled=academy;MangaEyeArtEnabled=eyes;HeroUniformSculptEnabled=uniform;
        }
    }
}
