using Godot;
namespace Adventure;
public partial class HeroAtelier2Check:Node3D
{
    public override async void _Ready()
    {
        try{await Actor.CheckHeroAtelier2(this);GetTree().Quit();}
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
internal sealed partial class Actor
{
    static void HeroNeed(bool ok,string why){if(!ok)throw new Exception("Hero atelier: "+why);}
    static void HeroPoseEqual(Transform3D a,Transform3D b,string noun)
    {
        HeroNeed(a.Origin.DistanceTo(b.Origin)<.00008f&&a.Basis.X.DistanceTo(b.Basis.X)<.00008f&&
            a.Basis.Y.DistanceTo(b.Basis.Y)<.00008f&&a.Basis.Z.DistanceTo(b.Basis.Z)<.00008f,noun);
    }
    internal static async Task CheckHeroAtelier2(Node3D scene)
    {
        bool original=HeroAtelier2Enabled;
        try
        {
            HeroNeed(LoadHeroArt("res://models/no-hero-fixture.glb",HeroFacePaintPath,HeroClothPaintPath)==null,"missing family fallback");
            HeroNeed(HeroArt.Value is {} d && d.Meshes.Count==5,"actual five mesh resource family missing");
            foreach(string path in new[]{HeroFacePaintPath,HeroClothPaintPath})
                if(Godot.FileAccess.FileExists(path))
                {
                    using var raw=new Image();
                    HeroNeed(raw.LoadPngFromBuffer(Godot.FileAccess.GetFileAsBytes(path))==Error.Ok&&
                        raw.GetWidth()==1024&&raw.GetHeight()==1024&&raw.GenerateMipmaps()==Error.Ok&&raw.HasMipmaps(),
                        "actual original mask payload");
                }
            int pairs=0;
            foreach(int build in new[]{Look.Athletic,Look.Lean,Look.Broad})
            {
                var look=Look.Dusk with{Build=build,Skin=build==Look.Broad?5:1};
                HeroAtelier2Enabled=false;var old=new Actor(scene,1,"Legacy Dusk QA",look:look);
                HeroAtelier2Enabled=true;var fresh=new Actor(scene,1,"Hero Dusk QA",look:look);
                var other=new Actor(scene,1,"Nonselected QA",look:look with{Hair=8});
                try
                {
                    HeroNeed(!old.heroAtelier2&&fresh.heroAtelier2&&!other.heroAtelier2,"scope/default/mixed actors");
                    HeroNeed(fresh.crownLocks!=null&&old.crownLocks!=null&&
                        fresh.crownLocks.Mesh!=old.crownLocks.Mesh&&(fresh.crownLocks.Mesh as ArrayMesh)?.GetBlendShapeCount()==3,"independent actual animated crown");
                    HeroNeed(fresh.forelock!=null&&old.forelock!=null&&fresh.forelock.Mesh==old.forelock.Mesh,
                        "original Gale runtime accent changed");
                    using var crown=fresh.crownLocks!.Mesh.SurfaceGetArrays(0);
                    HeroNeed(crown[(int)Mesh.ArrayType.TexUV].VariantType==Variant.Type.PackedVector2Array,
                        "actual candidate crown UV missing");
                    HeroNeed((fresh.crownLocks!.MaterialOverride as ShaderMaterial)?.GetShaderParameter("hero_paint_kind").AsInt32()==2&&
                        (old.crownLocks!.MaterialOverride as ShaderMaterial)?.GetShaderParameter("hero_paint_kind").AsInt32()==0,
                        "own hair material or legacy treatment changed");
                    HeroNeed(fresh.Rig.BodyMaterial.GetShaderParameter("hero_paint_kind").AsInt32()==3&&
                        old.Rig.BodyMaterial.GetShaderParameter("hero_paint_kind").AsInt32()==0,"dye scoping");
                    HeroNeed(fresh.expression!=null&&old.expression!=null&&(fresh.expression.Mesh as ArrayMesh)?.GetBlendShapeCount()==7,
                        "actual facial expression targets missing");
                    HeroNeed(Faces.TryGetValue((1,false),out var baseFace)&&HeroFaces.TryGetValue((1,false),out var newFace)&&
                        baseFace.Skull!=newFace.Skull,"variant face surface cache");
                    foreach(var p in new[]{new Vector2(0,-.084f),new Vector2(.092f,.015f),new Vector2(-.13f,-.07f)})
                    {
                        var asBase=baseFace.Surface.Project(p,.003f);var asNew=HeroFaces[(1,false)].Surface.Project(p,.003f);
                        HeroNeed(asBase.IsFinite()&&asNew.IsFinite()&&asBase.DistanceTo(asNew)<.012f,"projected face anchor");
                    }
                    old.SwordStyle=fresh.SwordStyle=0;old.BeginStrike(3);fresh.BeginStrike(3);
                    for(int i=0;i<36;i++)
                    {
                        float t=i/60f;old.Pose(t,1f/60f,false);fresh.Pose(t,1f/60f,false);
                        HeroPoseEqual(old.Rig.WeaponSocket.GlobalTransform,fresh.Rig.WeaponSocket.GlobalTransform,"actual weapon pose");
                        HeroPoseEqual(old.head.GlobalTransform,fresh.head.GlobalTransform,"head pivot");
                        HeroNeed(old.bones.GetBoneCount()==fresh.bones.GetBoneCount(),"skeleton count");
                        for(int b=0;b<old.bones.GetBoneCount();b++)
                            HeroPoseEqual(old.bones.GetBoneGlobalPose(b),fresh.bones.GetBoneGlobalPose(b),"actual skin pose");
                    }
                    pairs++;
                }
                finally
                {
                    old.Root.QueueFree();fresh.Root.QueueFree();other.Root.QueueFree();
                    await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
                }
            }
            GD.Print($"HERO ATELIER 02 PASS {pairs} actual build pairs, original sockets/rig/expressions, imported art and legacy scope");
        }
        finally{HeroAtelier2Enabled=original;}
    }
}
