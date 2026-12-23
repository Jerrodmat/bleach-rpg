using Godot;
namespace Adventure;

// Native actual material/mesh/rig/pose checks. Raster shader quality and
// distance-driven sparkle/flicker are intentionally not claimed headlessly.
public partial class HeroHairDistanceV8Check:Node3D
{
    public override async void _Ready(){
        try{await Actor.CheckHeroHairDistanceV8(this);GetTree().Quit();}
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
internal sealed partial class Actor
{
    static bool HairPortraitMaterial(ShaderMaterial m)=>m.Shader?.ResourcePath is "res://shaders/portrait.gdshader" or "res://shaders/portrait_society.gdshader";
    static bool HairDistanceV8Paint(MeshInstance3D part)=>part.MaterialOverride is ShaderMaterial m&&HairPortraitMaterial(m)&&m.GetShaderParameter("hero_hair_distance_v8").AsBool();
    static bool HairDistanceOwner(MeshInstance3D part)=>part.IsVisibleInTree()&&part.Layers!=0&&part.Mesh!=null&&part.MaterialOverride is ShaderMaterial m&&HairPortraitMaterial(m)&&m.GetShaderParameter("surface_kind").AsInt32()==1;
    static async Task HairDistanceV8Pair(Node3D scene,Look look,int route,bool expected,bool pose)
    {
        var packet=look.Pack();
        HeroHairDistanceV8Enabled=false;var old=new Actor(scene,route,"Old hair paint",look:look);
        HeroHairDistanceV8Enabled=true;var fresh=new Actor(scene,route,"Distance hair paint",look:look);
        try{
            CutNeed(!old.heroHairDistanceV8&&fresh.heroHairDistanceV8==expected&&look.Pack().SequenceEqual(packet),"V8 chosen optional material scope/packet");
            var a=CutMeshes(old);var b=CutMeshes(fresh);
            CutNeed(a.Length==b.Length,"V8 no mesh/draw owner change");
            var before=a.Where(HairDistanceOwner).ToArray();var after=b.Where(HairDistanceOwner).ToArray();
            CutNeed(before.Length>=3&&after.Length==before.Length,"V8 actual hair owners");
            CutNeed(a.All(p=>!HairDistanceV8Paint(p)),"V8 exact baseline material flags");
            foreach(var node in b){
                bool actual=HairDistanceV8Paint(node);
                if(!node.IsVisibleInTree()||node.Layers==0){
                    // Source nape owner remains hidden after binding. Its shader
                    // can carry the same flag; no non-hair material may carry it.
                    if(actual)CutNeed(node.MaterialOverride is ShaderMaterial sm&&sm.GetShaderParameter("surface_kind").AsInt32()==1,"V8 hidden source hair only");
                    continue;
                }
                CutNeed(actual==(expected&&HairDistanceOwner(node)),"V8 only visible hair material receives optional flag");
            }
            for(int i=0;i<before.Length;i++){
                var ma=(ShaderMaterial)before[i].MaterialOverride;var mb=(ShaderMaterial)after[i].MaterialOverride;
                CutNeed(ma.GetShaderParameter("pigment").AsColor()==mb.GetShaderParameter("pigment").AsColor(),"V8 exact selected dye");
                foreach(string flag in new[]{"weighted_hair","hero_cut_v4","hero_cut_v5_lock","hero_hair_v6","hero_hair_frost_v7"})
                    CutNeed(ma.GetShaderParameter(flag).AsBool()==mb.GetShaderParameter(flag).AsBool(),"V8 existing paint variant remains: "+flag);
                if(expected)CutNeed(Mathf.Abs(mb.GetShaderParameter("hero_hair_reference_span").AsSingle()-.42f*fresh.figure.Head)<.000001f,"V8 exact reference span on each material clone");
                CutNeed(CutPoints(before[i].Mesh).SequenceEqual(CutPoints(after[i].Mesh)),"V8 same actual hair mesh vertices");
                CutNeed(before[i].GetBlendShapeCount()==after[i].GetBlendShapeCount(),"V8 same hair morph count");
                if(before[i].Skin!=null)CutNeed(after[i].Skin!=null,"V8 original weighted owner retained");
            }
            CutNeed(old.fringeReceiver?.GetShaderParameter("bang_depth").AsGodotObject()==fresh.fringeReceiver?.GetShaderParameter("bang_depth").AsGodotObject(),"V8 same face-depth bake");
            if(pose)CutPose(old,fresh);
            GD.Print($"HAIR DISTANCE V8 route={route} style={look.Hair} sex={look.Female} outfit={look.Outfit} dye={look.Pigment} owners={after.Length} candidate={fresh.heroHairDistanceV8}");
        }
        finally{old.Root.QueueFree();fresh.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
    }
    internal static async Task CheckHeroHairDistanceV8(Node3D scene)
    {
        bool v4=HeroCutV4Enabled,v5=HeroCutV5Enabled,v6=HeroHairV6Enabled,v7=HeroHairFrostV7Enabled,v8=HeroHairDistanceV8Enabled,
            atelier=HeroAtelier2Enabled,portrait=HeroPortraitV3Enabled,academy=AcademyTailorV2Enabled,manga=MangaEyeArtEnabled,uniform=HeroUniformSculptEnabled;
        try{
            HeroCutV4Enabled=HeroCutV5Enabled=HeroHairV6Enabled=HeroHairFrostV7Enabled=true;
            HeroAtelier2Enabled=HeroPortraitV3Enabled=AcademyTailorV2Enabled=false;
            MangaEyeArtEnabled=HeroUniformSculptEnabled=true;
            foreach(bool female in new[]{false,true})foreach(int style in Enumerable.Range(0,14)){
                // Every original hairstyle and all twelve saved dyes covered
                // without artificially forcing hundreds of duplicated poses.
                var look=Look.Dusk with{Hair=style,Female=female,Outfit=style%2==0?7:Look.Academy,
                    Pigment=(style+(female?5:0))%12,Build=style%3,Mark=0};
                await HairDistanceV8Pair(scene,look,1,true,style is 0 or 5 or 12 or 13);
            }
            // Explicit canonical art-study scopes, including exact V5 (male
            // Hair12/outfit7), V6/7 both sexes, with white/black/violet dye.
            foreach(var look in new[]{Look.Dusk,Look.Dawn,Look.Dusk with{Hair=5,Pigment=8},Look.Dawn with{Hair=5,Pigment=0}})
                await HairDistanceV8Pair(scene,look,1,true,false);
            await HairDistanceV8Pair(scene,Look.Dusk with{Hair=0,Outfit=4},1,false,false);
            await HairDistanceV8Pair(scene,Look.Dusk with{Hair=0},2,false,false);
            HeroCutV4Enabled=HeroCutV5Enabled=false;
            await HairDistanceV8Pair(scene,Look.Dawn,1,false,false);
            GD.Print("HERO HAIR DISTANCE V8 PASS 28 actual saved style/sex + four explicit art variants, 8x72 paired pose checks, 12 dyes, unrelated route/outfit/legacy controls; exact hair mesh/dye/owner/morph/fringe and scoped flag. NOT GPU pixel quality.");
        }
        finally{
            HeroCutV4Enabled=v4;HeroCutV5Enabled=v5;HeroHairV6Enabled=v6;HeroHairFrostV7Enabled=v7;HeroHairDistanceV8Enabled=v8;
            HeroAtelier2Enabled=atelier;HeroPortraitV3Enabled=portrait;AcademyTailorV2Enabled=academy;MangaEyeArtEnabled=manga;HeroUniformSculptEnabled=uniform;
        }
    }
}
