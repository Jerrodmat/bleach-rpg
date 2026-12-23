using Godot;
namespace Adventure;

// Native actual assembled actor arrays and runtime pose, not GPU pixel QA.
public partial class HeroHairV6Check:Node3D
{
    public override async void _Ready(){
        try{await Actor.CheckHeroHairV6(this);GetTree().Quit();}
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
internal sealed partial class Actor
{
    static int HairV6VisibleTris(Actor a)=>CutMeshes(a).Where(m=>m.IsVisibleInTree()&&m.Layers!=0&&m.Mesh is not ImmediateMesh&&m.Mesh!=null).Sum(m=>m.Mesh.GetFaces().Length/3);
    static void HairV6Morph(Mesh m,string id)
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
    static void HairV6Skin(Actor a)
    {
        var raw=a.fringe.GetNode<MeshInstance3D>("Nape");CutSkin(a,raw,"V6 nape");
        var actual=CutMeshes(a).Single(m=>m.Skin!=null&&m.MaterialOverride==raw.MaterialOverride&&CutPoints(m.Mesh).Length==CutPoints(raw.Mesh).Length);
        using var rawData=raw.Mesh.SurfaceGetArrays(0);using var bound=actual.Mesh.SurfaceGetArrays(0);
        var local=rawData[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var u=rawData[(int)Mesh.ArrayType.TexUV].AsVector2Array();var v=bound[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var xy=bound[(int)Mesh.ArrayType.TexUV2].AsVector2Array();var colors=rawData[(int)Mesh.ArrayType.Color].AsColorArray();
        var w=bound[(int)Mesh.ArrayType.Weights].AsFloat32Array();var ids=bound[(int)Mesh.ArrayType.Bones].AsInt32Array();
        CutNeed(u.SequenceEqual(v)&&xy.Length==local.Length,"V6 bound arc UV and UV2 original coordinate stream");
        for(int i=0;i<local.Length;i++){
            var q=colors[i];var sum=q.R+q.G+q.B;
            CutNeed(xy[i].DistanceTo(new(local[i].X,local[i].Y))<.00001f,"V6 UV2 local head XY");
            CutNeed(ids[i*4]==a.skullJoint&&ids[i*4+1]==a.nape&&ids[i*4+2]==a.tips&&Mathf.Abs(w[i*4]-q.R/sum)<.001f&&Mathf.Abs(w[i*4+1]-q.G/sum)<.001f&&Mathf.Abs(w[i*4+2]-q.B/sum)<.001f,"V6 exact original RGB binding");
        }
        CutNeed(((ShaderMaterial)actual.MaterialOverride).GetShaderParameter("weighted_hair").AsBool()&&((ShaderMaterial)actual.MaterialOverride).GetShaderParameter("hero_hair_v6").AsBool(),"V6 weighted owner strand paint");
    }
    internal static async Task CheckHeroHairV6(Node3D scene)
    {
        bool v4=HeroCutV4Enabled,v5=HeroCutV5Enabled,v6=HeroHairV6Enabled,atelier=HeroAtelier2Enabled,portrait=HeroPortraitV3Enabled,
            academy=AcademyTailorV2Enabled,manga=MangaEyeArtEnabled,uniform=HeroUniformSculptEnabled;
        try{
            HeroCutV4Enabled=true;HeroAtelier2Enabled=HeroPortraitV3Enabled=AcademyTailorV2Enabled=HeroCutV5Enabled=false;
            MangaEyeArtEnabled=HeroUniformSculptEnabled=true;
            CutNeed(LoadHeroHairV6("res://models/missing-hair-v6-fixture.glb")==null,"V6 missing asset atomic fallback");
            CutNeed(HeroHairV6Meshes.Value is {Count:3},"V6 atomic 3 original imported layers");
            foreach(bool female in new[]{false,true})foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})foreach(int outfit in new[]{7,Look.Academy}){
                var look=Look.Dawn with{Female=female,Build=build,Outfit=outfit};var packet=look.Pack();
                HeroHairV6Enabled=false;var old=new Actor(scene,1,"V4 hair baseline",look:look);
                HeroHairV6Enabled=true;var fresh=new Actor(scene,1,"V6 Dawn hair",look:look);
                try{
                    CutNeed(!old.HeroHairV6Active&&fresh.HeroHairV6Active&&fresh.heroCutV4&&look.Pack().SequenceEqual(packet),"V6 literal scope/packet");
                    CutNeed(CutMeshes(old).Length==CutMeshes(fresh).Length&&fresh.bones.GetBoneCount()==old.bones.GetBoneCount(),"V6 draw owner and rig parity");
                    var crown=fresh.crownLocks!;var glint=fresh.forelock!;
                    HairV6Morph(crown.Mesh,"V6 crown");HairV6Morph(glint.Mesh,"V6 glint");HairV6Skin(fresh);
                    CutNeed(CutPoints(crown.Mesh).Length>CutPoints(old.crownLocks!.Mesh).Length&&CutPoints(glint.Mesh).Length>CutPoints(old.forelock!.Mesh).Length,"V6 independent new actual loft mesh");
                    foreach(var (a,b) in new[]{(old.crownLocks!,crown),(old.forelock!,glint)}){
                        var paint=(ShaderMaterial)b.MaterialOverride;var oldPaint=(ShaderMaterial)a.MaterialOverride;
                        CutNeed(paint.GetShaderParameter("hero_hair_v6").AsBool()&&!oldPaint.GetShaderParameter("hero_hair_v6").AsBool()&&paint.GetShaderParameter("pigment").AsColor()==oldPaint.GetShaderParameter("pigment").AsColor(),"V6 dye and strand owner");
                    }
                    CutNeed(FringeDepth.TryGetValue((6013,false),out var shade)&&shade==fresh.fringeReceiver!.GetShaderParameter("bang_depth").AsGodotObject()&&shade!=old.fringeReceiver!.GetShaderParameter("bang_depth").AsGodotObject(),"V6 distinct actual baked fringe");
                    CutNeed(CutPoints(((MeshInstance3D)old.Rig.UpperBodyPivot.GetNode("Tunic")).Mesh).SequenceEqual(CutPoints(((MeshInstance3D)fresh.Rig.UpperBodyPivot.GetNode("Tunic")).Mesh)),"V6 exact original torso");
                    int l=HairV6VisibleTris(old),r=HairV6VisibleTris(fresh);
                    CutNeed(r>l&&r<=l*1.20f,"V6 actual actor <=20% triangle delta");
                    if(outfit==7)CutPose(old,fresh);
                    GD.Print($"HAIR V6 {female} build={build} outfit={outfit} native visible triangles {l} -> {r}");
                }
                finally{old.Root.QueueFree();fresh.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
            }
            HeroCutV5Enabled=true;
            foreach(int style in Enumerable.Range(0,13)){
                var look=Look.Dusk with{Hair=style};
                HeroHairV6Enabled=false;var old=new Actor(scene,1,"V6 fallback old",look:look);
                HeroHairV6Enabled=true;var fresh=new Actor(scene,1,"V6 fallback new",look:look);
                try{
                    CutNeed(!old.HeroHairV6Active&&!fresh.HeroHairV6Active&&old.heroCutV5==fresh.heroCutV5,"V6 other saved style fallback/V5 precedence");
                    CutNeed(CutPoints(old.crownLocks!.Mesh).SequenceEqual(CutPoints(fresh.crownLocks!.Mesh))&&CutPoints(old.forelock!.Mesh).SequenceEqual(CutPoints(fresh.forelock!.Mesh)),"V6 exact untouched crown/glint fallback");
                    CutNeed(CutPoints(old.fringe.GetNode<MeshInstance3D>("Nape").Mesh).SequenceEqual(CutPoints(fresh.fringe.GetNode<MeshInstance3D>("Nape").Mesh)),"V6 exact untouched nape fallback");
                }
                finally{old.Root.QueueFree();fresh.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
            }
            GD.Print("HERO HAIR V6 PASS 12 native Dawn body/wardrobe combinations, 6x72 pose parity, all 13 untouched original cuts, Dusk V5 precedence, dye/UV/3 morphs/RGB weighted nape, triangle budget.");
        }
        finally{
            HeroCutV4Enabled=v4;HeroCutV5Enabled=v5;HeroHairV6Enabled=v6;HeroAtelier2Enabled=atelier;HeroPortraitV3Enabled=portrait;
            AcademyTailorV2Enabled=academy;MangaEyeArtEnabled=manga;HeroUniformSculptEnabled=uniform;
        }
    }
}
