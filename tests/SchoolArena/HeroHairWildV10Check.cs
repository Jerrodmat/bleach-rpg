using Godot;
namespace Adventure;

// Native actual assembled actor arrays and runtime pose, not GPU pixel QA.
public partial class HeroHairWildV10Check:Node3D
{
    public override async void _Ready(){
        try{await Actor.CheckHeroHairWildV10(this);GetTree().Quit();}
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
internal sealed partial class Actor
{
    static int WildV10VisibleTris(Actor a)=>CutMeshes(a).Where(m=>m.IsVisibleInTree()&&m.Layers!=0&&m.Mesh is not ImmediateMesh&&m.Mesh!=null).Sum(m=>m.Mesh.GetFaces().Length/3);
    static void WildV10Morph(Mesh m,string id)
    {
        CutSurface(m,id);var p=CutPoints(m);
        using var ar=m.SurfaceGetArrays(0);
        var uv=ar[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        CutNeed(uv.Length==p.Length&&uv.Any(v=>v.Y<.001f)&&uv.Any(v=>v.Y>.999f)&&uv.All(v=>v.IsFinite()&&v.X>=0&&v.X<=1&&v.Y>=0&&v.Y<=1),id+" actual arc UV");
        CutNeed(m is ArrayMesh a&&a.GetBlendShapeCount()==3&&a.SurfaceGetBlendShapeArrays(0).Count==3,id+" 3 native morph keys");
        foreach(var key in m.SurfaceGetBlendShapeArrays(0)){
            var v=key[(int)Mesh.ArrayType.Vertex].AsVector3Array();var n=key[(int)Mesh.ArrayType.Normal].AsVector3Array();
            CutNeed(v.Length==p.Length&&n.Length==p.Length&&v.All(x=>x.IsFinite())&&n.All(x=>x.IsFinite()&&Mathf.Abs(x.LengthSquared()-1)<.07f),id+" complete posed key");
        }
    }
    static void WildV10Skin(Actor a)
    {
        var raw=a.fringe.GetNode<MeshInstance3D>("Nape");CutSkin(a,raw,"Wild V10 nape");
        var actual=CutMeshes(a).Single(m=>m.Skin!=null&&m.MaterialOverride==raw.MaterialOverride&&CutPoints(m.Mesh).Length==CutPoints(raw.Mesh).Length);
        using var rawData=raw.Mesh.SurfaceGetArrays(0);using var bound=actual.Mesh.SurfaceGetArrays(0);
        var local=rawData[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var u=rawData[(int)Mesh.ArrayType.TexUV].AsVector2Array();var v=bound[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var xy=bound[(int)Mesh.ArrayType.TexUV2].AsVector2Array();var colors=rawData[(int)Mesh.ArrayType.Color].AsColorArray();
        var w=bound[(int)Mesh.ArrayType.Weights].AsFloat32Array();var ids=bound[(int)Mesh.ArrayType.Bones].AsInt32Array();
        CutNeed(u.SequenceEqual(v)&&xy.Length==local.Length,"Wild V10 bound arc UV and UV2 original coordinate stream");
        for(int i=0;i<local.Length;i++){
            var q=colors[i];var sum=q.R+q.G+q.B;
            CutNeed(xy[i].DistanceTo(new(local[i].X,local[i].Y))<.00001f,"Wild V10 UV2 local head XY");
            CutNeed(ids[i*4]==a.skullJoint&&ids[i*4+1]==a.nape&&ids[i*4+2]==a.tips&&Mathf.Abs(w[i*4]-q.R/sum)<.001f&&Mathf.Abs(w[i*4+1]-q.G/sum)<.001f&&Mathf.Abs(w[i*4+2]-q.B/sum)<.001f,"Wild V10 exact original RGB binding");
        }
        CutNeed(((ShaderMaterial)actual.MaterialOverride).GetShaderParameter("weighted_hair").AsBool()&&((ShaderMaterial)actual.MaterialOverride).GetShaderParameter("hero_hair_wild_v10").AsBool(),"Wild V10 weighted owner strand paint");
    }
    internal static async Task CheckHeroHairWildV10(Node3D scene)
    {
        bool v4=HeroCutV4Enabled,v5=HeroCutV5Enabled,v10=HeroHairWildV10Enabled,dawn6=HeroHairV6Enabled,frost7=HeroHairFrostV7Enabled,ribbon9=HeroHairRibbonV9Enabled,distance8=HeroHairDistanceV8Enabled,atelier=HeroAtelier2Enabled,portrait=HeroPortraitV3Enabled,
            academy=AcademyTailorV2Enabled,manga=MangaEyeArtEnabled,uniform=HeroUniformSculptEnabled;
        try{
            HeroHairV6Enabled=HeroHairFrostV7Enabled=HeroHairRibbonV9Enabled=HeroHairDistanceV8Enabled=true;HeroCutV4Enabled=true;HeroAtelier2Enabled=HeroPortraitV3Enabled=AcademyTailorV2Enabled=HeroCutV5Enabled=false;
            MangaEyeArtEnabled=HeroUniformSculptEnabled=true;
            CutNeed(LoadHeroHairV6("res://models/missing-wild-v10-fixture.glb",HairWildV10Parts)==null,"Wild V10 missing asset atomic fallback");
            CutNeed(HeroHairWildV10Meshes.Value is {Count:3},"Wild V10 atomic 3 original imported layers");
            foreach(bool female in new[]{false,true})foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})foreach(int outfit in new[]{7,Look.Academy}){
                var look=Look.Dusk with{Hair=4,Pigment=female?0:4,Mark=0,Female=female,Build=build,Outfit=outfit};var packet=look.Pack();
                HeroHairWildV10Enabled=false;var old=new Actor(scene,1,"V4 hair baseline",look:look);
                HeroHairWildV10Enabled=true;var fresh=new Actor(scene,1,"Wild Crest",look:look);
                try{
                    CutNeed(!old.HeroHairWildV10Active&&fresh.HeroHairWildV10Active&&fresh.heroCutV4&&look.Pack().SequenceEqual(packet),"Wild V10 literal scope/packet");
                    CutNeed(CutMeshes(old).Length==CutMeshes(fresh).Length&&fresh.bones.GetBoneCount()==old.bones.GetBoneCount(),"Wild V10 draw owner and rig parity");
                    var crown=fresh.crownLocks!;var glint=fresh.forelock!;
                    WildV10Morph(crown.Mesh,"Wild V10 crown");WildV10Morph(glint.Mesh,"Wild V10 glint");WildV10Skin(fresh);
                    CutNeed(!CutPoints(crown.Mesh).SequenceEqual(CutPoints(old.crownLocks!.Mesh))&&!CutPoints(glint.Mesh).SequenceEqual(CutPoints(old.forelock!.Mesh)),"Wild V10 independent new actual loft mesh");
                    foreach(var (a,b) in new[]{(old.crownLocks!,crown),(old.forelock!,glint)}){
                        var paint=(ShaderMaterial)b.MaterialOverride;var oldPaint=(ShaderMaterial)a.MaterialOverride;
                        CutNeed(paint.GetShaderParameter("hero_hair_wild_v10").AsBool()&&!oldPaint.GetShaderParameter("hero_hair_wild_v10").AsBool()&&paint.GetShaderParameter("pigment").AsColor()==oldPaint.GetShaderParameter("pigment").AsColor()&&paint.GetShaderParameter("hero_hair_distance_v8").AsBool(),"Wild V10 dye and strand owner");
                    }
                    CutNeed(FringeDepth.TryGetValue((10004,false),out var shade)&&shade==fresh.fringeReceiver!.GetShaderParameter("bang_depth").AsGodotObject()&&shade!=old.fringeReceiver!.GetShaderParameter("bang_depth").AsGodotObject(),"Wild V10 distinct actual baked fringe");
                    CutNeed(CutPoints(((MeshInstance3D)old.Rig.UpperBodyPivot.GetNode("Tunic")).Mesh).SequenceEqual(CutPoints(((MeshInstance3D)fresh.Rig.UpperBodyPivot.GetNode("Tunic")).Mesh)),"Wild V10 exact original torso");
                    int l=WildV10VisibleTris(old),r=WildV10VisibleTris(fresh);
                    CutNeed(r-l==570&&r<=l*1.20f,"Wild V10 actual actor <=20% triangle delta");
                    if(outfit==7)CutPose(old,fresh);
                    GD.Print($"HAIR Wild V10 {female} build={build} outfit={outfit} native visible triangles {l} -> {r}");
                }
                finally{old.Root.QueueFree();fresh.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
            }
            HeroCutV5Enabled=true;
            foreach(int style in Enumerable.Range(0,14).Where(i=>i!=4)){
                var look=Look.Dusk with{Hair=style};
                HeroHairWildV10Enabled=false;var old=new Actor(scene,1,"Wild V10 fallback old",look:look);
                HeroHairWildV10Enabled=true;var fresh=new Actor(scene,1,"Wild V10 fallback new",look:look);
                try{
                    CutNeed(!old.HeroHairWildV10Active&&!fresh.HeroHairWildV10Active&&old.heroCutV5==fresh.heroCutV5&&old.HeroHairV6Active==fresh.HeroHairV6Active&&old.HeroHairFrostV7Active==fresh.HeroHairFrostV7Active&&old.HeroHairRibbonV9Active==fresh.HeroHairRibbonV9Active,"Wild V10 other saved style fallback/V5 precedence");
                    CutNeed(CutPoints(old.crownLocks!.Mesh).SequenceEqual(CutPoints(fresh.crownLocks!.Mesh))&&CutPoints(old.forelock!.Mesh).SequenceEqual(CutPoints(fresh.forelock!.Mesh)),"Wild V10 exact untouched crown/glint fallback");
                    CutNeed(CutPoints(old.fringe.GetNode<MeshInstance3D>("Nape").Mesh).SequenceEqual(CutPoints(fresh.fringe.GetNode<MeshInstance3D>("Nape").Mesh)),"Wild V10 exact untouched nape fallback");
                    if(style==8)for(int j=0;j<5;j++)CutNeed(CutPoints(old.tailLocks![j].Mesh).SequenceEqual(CutPoints(fresh.tailLocks![j].Mesh)),"Wild V10 exact untouched Ribbon V9 tail fallback");
                }
                finally{old.Root.QueueFree();fresh.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
            }
            // Actual default Hollow Hair04 remains its original separate
            // form; the opt-in Soul Reaper cut never broadens its scope.
            HeroHairWildV10Enabled=false;var hollowOld=new Actor(scene,3,"Hollow original",look:Look.Default(3));
            HeroHairWildV10Enabled=true;var hollowNew=new Actor(scene,3,"Hollow V10 control",look:Look.Default(3));
            CutNeed(!hollowNew.HeroHairWildV10Active&&CutPoints(hollowOld.crownLocks!.Mesh).SequenceEqual(CutPoints(hollowNew.crownLocks!.Mesh)),"Wild V10 Hollow Hair04 fallback exact");
            hollowOld.Root.QueueFree();hollowNew.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            GD.Print("HERO HAIR Wild V10 PASS 12 native Wild Crest body/wardrobe combinations, 6x72 pose parity, all 13 untouched original cuts inc V5/V6/V7/V9 and default Hollow control, dye/UV/3 morphs/RGB weighted nape, triangle budget.");
        }
        finally{
            HeroCutV4Enabled=v4;HeroCutV5Enabled=v5;HeroHairWildV10Enabled=v10;HeroHairV6Enabled=dawn6;HeroHairFrostV7Enabled=frost7;HeroHairRibbonV9Enabled=ribbon9;HeroHairDistanceV8Enabled=distance8;HeroAtelier2Enabled=atelier;HeroPortraitV3Enabled=portrait;
            AcademyTailorV2Enabled=academy;MangaEyeArtEnabled=manga;HeroUniformSculptEnabled=uniform;
        }
    }
}
