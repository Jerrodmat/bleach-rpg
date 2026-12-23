using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // Opt-in original art study only. Never a saved appearance or network
    // option. The whole scoped candidate family falls back together.
    internal static bool HeroAtelier2Enabled=OS.GetCmdlineUserArgs().Contains("hero-atelier-v2");
    readonly bool heroAtelier2;
    const string HeroAtelierPath="res://models/atelier-hero-v2.glb";
    const string HeroFacePaintPath="res://models/ink/hero-v2-head-hair-mask.png";
    const string HeroClothPaintPath="res://models/ink/hero-v2-cloth-mask.png";
    static readonly string[] HeroParts=["HeroMaleHead","HeroMaleTorso","HeroMaleSleeve","HeroHair12Crown","HeroHair12Back"];
    sealed record HeroArtData(Dictionary<string,Mesh> Meshes,Texture2D FacePaint,Texture2D ClothPaint);
    static readonly Lazy<HeroArtData?> HeroArt= new(()=>LoadHeroArt(HeroAtelierPath,HeroFacePaintPath,HeroClothPaintPath));

    bool SelectHeroAtelier(Look? look)=>HeroAtelier2Enabled&&!beast&&!Classic&&race==1&&!female&&
        look is {Hair:12,Outfit:7}&&HeroArt.Value!=null;
    Mesh? HeroAtelierMesh(string name)=>heroAtelier2 && HeroArt.Value is {} a &&
        a.Meshes.TryGetValue("Hero"+name,out var m)?m:null;
    void ApplyHeroPaint(ShaderMaterial m,int kind)
    {
        if(!heroAtelier2 || HeroArt.Value is not {} a)return;
        m.SetShaderParameter("hero_paint_kind",kind);
        m.SetShaderParameter("hero_paint",kind==3?a.ClothPaint:a.FacePaint);
    }
    static HeroArtData? LoadHeroArt(string model,string face,string cloth)
    {
        try
        {
            var meshes=new Dictionary<string,Mesh>();
            Node? root=null;
            if(ResourceLoader.Exists(model))root=GD.Load<PackedScene>(model)?.Instantiate();
            if(root==null && Godot.FileAccess.FileExists(model))
            {
                using var doc=new GltfDocument();using var state=new GltfState();
                if(doc.AppendFromFile(model,state)==Error.Ok)root=doc.GenerateScene(state);
            }
            if(root==null)return null;
            try
            {
                foreach(var node in root.FindChildren("*","MeshInstance3D",true,false))
                    if(node is MeshInstance3D part && part.Mesh is {} mesh && HeroParts.Contains(part.Name.ToString()))
                    {
                        if(!ValidHeroMesh(mesh) || !meshes.TryAdd(part.Name.ToString(),mesh))return null;
                    }
            }
            finally{root.Free();}
            if(HeroParts.Any(p=>!meshes.ContainsKey(p)))return null;
            var facePaint=HeroTexture(face);var clothPaint=HeroTexture(cloth);
            return facePaint!=null&&clothPaint!=null?new(meshes,facePaint,clothPaint):null;
        }
        catch(Exception e)
        {
            GD.PushWarning("Hero atelier study unavailable: "+e.GetType().Name);
            return null;
        }
    }
    static bool ValidHeroMesh(Mesh mesh)
    {
        if(mesh.GetSurfaceCount()!=1)return false;
        using var data=mesh.SurfaceGetArrays(0);
        if(data[(int)Mesh.ArrayType.TexUV].VariantType!=Variant.Type.PackedVector2Array ||
            data[(int)Mesh.ArrayType.Color].VariantType!=Variant.Type.PackedColorArray)return false;
        var p=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var n=data[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var uv=data[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var weights=data[(int)Mesh.ArrayType.Color].AsColorArray();
        var ix=data[(int)Mesh.ArrayType.Index].AsInt32Array();
        if(p.Length==0||p.Length>18000||n.Length!=p.Length||uv.Length!=p.Length||
            weights.Length!=p.Length||ix.Length==0||ix.Length%3!=0)return false;
        for(int i=0;i<p.Length;i++)
            if(!p[i].IsFinite()||!n[i].IsFinite()||Mathf.Abs(n[i].LengthSquared()-1f)>.03f||
                !uv[i].IsFinite()||uv[i].X<0||uv[i].X>1||uv[i].Y<0||uv[i].Y>1||
                weights[i].R<0||weights[i].G<0||weights[i].B<0||
                !float.IsFinite(weights[i].R+weights[i].G+weights[i].B)||
                Mathf.Abs(weights[i].R+weights[i].G+weights[i].B-1)>.0041f)return false;
        return ix.All(i=>i>=0&&i<p.Length);
    }
    static Texture2D? HeroTexture(string path)
    {
        if(ResourceLoader.Exists(path,"Texture2D"))
        {
            var t=GD.Load<Texture2D>(path);
            if(t!=null)
            {
                using var image=t.GetImage();
                if(image!=null&& !image.IsEmpty()&&image.GetWidth()==1024&&image.GetHeight()==1024)
                {
                    if(image.HasMipmaps())return t;
                    if(image.IsCompressed()&&image.Decompress()!=Error.Ok)return null;
                    if(image.GenerateMipmaps()==Error.Ok)return ImageTexture.CreateFromImage(image);
                }
            }
        }
        if(!Godot.FileAccess.FileExists(path))return null;
        using var raw=new Image();
        if(raw.LoadPngFromBuffer(Godot.FileAccess.GetFileAsBytes(path))!=Error.Ok||
            raw.GetWidth()!=1024||raw.GetHeight()!=1024||raw.GenerateMipmaps()!=Error.Ok)return null;
        return ImageTexture.CreateFromImage(raw);
    }
}
