using Godot;
namespace Adventure;

// Native actual face/morph/skeleton gate. Not a rendered-quality assertion.
public partial class HeroFaceV7CCheck:Node3D
{
    public override async void _Ready(){
        try{await Actor.CheckHeroFaceV7C(this);GetTree().Quit();}
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
internal sealed partial class Actor
{
    static float V7CApertureArea(bool female,bool candidate,EyeKey key)
    {
        var m=EyeMetrics.For(female,1,false,true,true);
        var poly=EyeWhiteShape(female,false,true,candidate).Select(p=>new Vector2(
            .073f+(p.X-.073f)*m.Width,WhiteY(female,m,p.X,p.Y,1,key,true,true))).ToArray();
        float area=0;for(int i=0;i<poly.Length;i++)area+=poly[i].Cross(poly[(i+1)%poly.Length]);
        return Mathf.Abs(area)*.5f;
    }
    internal static async Task CheckHeroFaceV7C(Node3D scene)
    {
        bool prior=HeroFaceV7Enabled,priorB=HeroFaceV7BEnabled,priorC=HeroFaceV7CEnabled,v4=HeroCutV4Enabled,v5=HeroCutV5Enabled,atelier=HeroAtelier2Enabled,
            portrait=HeroPortraitV3Enabled,academy=AcademyTailorV2Enabled,eyes=MangaEyeArtEnabled,uniform=HeroUniformSculptEnabled;
        try{
            HeroFaceV7Enabled=HeroFaceV7BEnabled=true;HeroFaceV7CEnabled=false;HeroCutV4Enabled=HeroCutV5Enabled=true;HeroAtelier2Enabled=HeroPortraitV3Enabled=AcademyTailorV2Enabled=false;
            MangaEyeArtEnabled=HeroUniformSculptEnabled=true;
            for(int sex=0;sex<2;sex++)foreach(int outfit in new[]{7,Look.Academy})foreach(int build in new[]{0,1,2}){
                var look=(sex==0?Look.Dusk:Look.Dawn) with{Outfit=outfit,Build=build};var packet=look.Pack();
                HeroFaceV7CEnabled=false;var old=new Actor(scene,1,"V7B mature face",look:look);
                HeroFaceV7CEnabled=true;var fresh=new Actor(scene,1,"V7C alert eyes",look:look);
                try{
                    CutNeed(old.heroFaceV7B&&!old.heroFaceV7C&&fresh.heroFaceV7B&&fresh.heroFaceV7C&&look.Pack().SequenceEqual(packet),"V7C scope and unchanged Look packet");
                    CutNeed(CutMeshes(old).Length==CutMeshes(fresh).Length,"V7 same draw owners");
                    var previous=HeroFaceV7BFaces[(1,look.Female)];
                    var fit=look.Female?HeroFaceV7BFaces[(1,true)]:HeroFaceV7CFaces[(1,false)];var src=Sculpt(look.Female?"FemaleHead":"MaleHead")!;
                    CutSurface(fit.Skull,"V7 actual skull");
                    var a=CutPoints(previous.Skull);var b=CutPoints(fit.Skull);var orig=CutPoints(src);
                    float rms=Mathf.Sqrt(CutDelta(previous.Skull,fit.Skull));
                    CutNeed(a.Length==b.Length&&b.Length==orig.Length&&
                        (look.Female?previous.Skull==fit.Skull&&rms<.000001f:rms>.0006f&&rms<.003f),
                        "V7C preserves Dawn skull, modest male jaw correction only");
                    for(int i=0;i<b.Length;i++)if(orig[i].Y>=.082f)
                        CutNeed(orig[i].DistanceTo(b[i])<.00001f,"V7 exact scalp and upper temple seat");
                    var jaw=Enumerable.Range(0,b.Length).Where(i=>orig[i].Y<-.10f&&orig[i].Y>-.165f).ToArray();
                    CutNeed(look.Female?jaw.All(i=>b[i]==a[i]):
                        jaw.Average(i=>Mathf.Abs(b[i].X))<jaw.Average(i=>Mathf.Abs(a[i].X))-.0008f,
                        "V7C mature male hinge only");
                    var nose=Enumerable.Range(0,b.Length).Where(i=>Mathf.Abs(orig[i].X)<.012f&&orig[i].Y<-.060f&&orig[i].Y>-.095f&&orig[i].Z<-.12f).ToArray();
                    CutNeed(nose.Length>0&&Mathf.Abs(nose.Min(i=>b[i].Z)-nose.Min(i=>a[i].Z))<.0001f,"V7C original B bridge exact");
                    var aperture=EyeWhiteShape(look.Female,false,true);
                    var refined=EyeWhiteShape(look.Female,false,true,true);
                    CutNeed(aperture.Length==refined.Length&&aperture[0]==refined[0]&&aperture[5]==refined[5]&&
                        aperture.Skip(6).SequenceEqual(refined.Skip(6)),"V7C exact canthi and lower lid");
                    CutNeed(aperture[3].Y-refined[3].Y>.003f&&aperture[3].Y-refined[3].Y<.005f,
                        "V7C upper central lid overlap measured");
                    float originalArea=V7ApertureArea(look.Female,old.HeroWideEye,false,EyeKey.Focus);
                    float oldArea=V7CApertureArea(look.Female,false,EyeKey.Focus),newArea=V7CApertureArea(look.Female,true,EyeKey.Focus);
                    CutNeed(newArea>1.20f*originalArea&&newArea<.99f*oldArea,"V7C subtler mature Focus aperture");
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
                    var skin=CutMeshes(fresh).FirstOrDefault(m=>m.MaterialOverride is ShaderMaterial mat&&mat.GetShaderParameter("hero_face_v7b").AsBool());
                    CutNeed(skin!=null&&((ShaderMaterial)skin.MaterialOverride).GetShaderParameter("pigment").AsColor()==look.SkinColor,"V7 face material preserves complexion dye");
                    CutPose(old,fresh);
                    GD.Print($"HERO FACE 7C {look.Outfit} female={look.Female} build={build}: skull RMS {Mathf.Sqrt(CutDelta(previous.Skull,fit.Skull)):F4}, focus aperture area {oldArea:F5}->{newArea:F5}, iris samples {irisSamples}");
                }finally{old.Root.QueueFree();fresh.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
            }
            HeroFaceV7Enabled=HeroFaceV7BEnabled=false;HeroFaceV7CEnabled=true;
            var alone=new Actor(scene,1,"V7C flag only",look:Look.Dawn);
            CutNeed(alone.heroFaceV7&&alone.heroFaceV7B&&alone.heroFaceV7C,"V7C composes prior face art with its literal flag alone");
            alone.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            foreach(int r in new[]{0,2,3,4,5}){
                var a=new Actor(scene,r,"V7 excluded origin",look:Look.Default(r));
                CutNeed(!a.heroFaceV7C,"V7B excluded other origin");a.Root.QueueFree();
                await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            }
            var excluded=new Actor(scene,1,"V7 excluded wardrobe",look:Look.Dusk with{Outfit=6});
            CutNeed(!excluded.heroFaceV7C,"V7B excluded nonrobe");excluded.Root.QueueFree();
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            GD.Print("HERO FACE 7C PASS 12 paired native outfits/sexes/builds, seven projected expressions including closed iris, exact 12x72 rig/contact pose, 6 controls");
        }finally{
            HeroFaceV7Enabled=prior;HeroFaceV7BEnabled=priorB;HeroFaceV7CEnabled=priorC;HeroCutV4Enabled=v4;HeroCutV5Enabled=v5;HeroAtelier2Enabled=atelier;
            HeroPortraitV3Enabled=portrait;AcademyTailorV2Enabled=academy;MangaEyeArtEnabled=eyes;HeroUniformSculptEnabled=uniform;
        }
    }
}
