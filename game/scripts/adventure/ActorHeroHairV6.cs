using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // Hair only. Enable manually beside the original V4 study; never a save
    // option. A missing/corrupt or incomplete library falls back as a unit.
    internal static bool HeroHairV6Enabled=OS.GetCmdlineUserArgs().Contains("hero-hair-v6");
    const string HeroHairV6Path="res://models/atelier-hair-v6-dawn.glb";
    // Dawn silhouette first; extend atomically only after authorial/native review.
    static readonly string[] HairV6Parts=["Hair13Crown","Hair13Back","Hair13Glint"];
    static readonly Lazy<Dictionary<string,Mesh>?> HeroHairV6Meshes=new(()=>LoadHeroHairV6(HeroHairV6Path));
    bool? heroHairV6;
    bool HeroHairV6Active {
        get {
            if(!heroHairV6.HasValue)heroHairV6=HeroHairV6Enabled&&heroCutV4&&!heroCutV5&&haircut==13&&HeroHairV6Meshes.Value!=null;
            return heroHairV6.Value;
        }
    }

    static Dictionary<string,Mesh>? LoadHeroHairV6(string path,string[]? expected=null)
    {
        expected??=HairV6Parts;
        try{
            Node? root=null;
            if(ResourceLoader.Exists(path))root=GD.Load<PackedScene>(path)?.Instantiate();
            if(root==null&&Godot.FileAccess.FileExists(path)){
                using var doc=new GltfDocument();using var state=new GltfState();
                if(doc.AppendFromFile(path,state)==Error.Ok)root=doc.GenerateScene(state);
            }
            if(root==null)return null;
            var meshes=new Dictionary<string,Mesh>();
            try{
                foreach(var part in root.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>()){
                    string name=part.Name.ToString();
                    if(!expected.Contains(name)||part.Mesh is not Mesh mesh||!ValidHeroMesh(mesh)||!meshes.TryAdd(name,mesh))return null;
                    // The library is in head joint space, not a hidden extra rig.
                    if(!part.Transform.IsEqualApprox(Transform3D.Identity))return null;
                    if(!ValidHairV6Binding(name,mesh))return null;
                }
            }
            finally{root.Free();}
            return meshes.Count==expected.Length&&expected.All(meshes.ContainsKey)?meshes:null;
        }
        catch(Exception ex){GD.PushWarning("Hero hair study unavailable: "+ex.GetType().Name);return null;}
    }

    static bool ValidHairV6Binding(string name,Mesh mesh)
    {
        using var data=mesh.SurfaceGetArrays(0);
        var p=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var w=data[(int)Mesh.ArrayType.Color].AsColorArray();
        var uv=data[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        bool back=name.EndsWith("Back",StringComparison.Ordinal);
        for(int i=0;i<p.Length;i++){
            float a=back?1-Ramp(-p[i].Y,-.165f,.10f):1;
            float c=back?Ramp(-p[i].Y,.10f,.50f):0;
            if(Mathf.Abs(w[i].R-a)>.004f||Mathf.Abs(w[i].G-(1-a-c))>.004f||Mathf.Abs(w[i].B-c)>.004f)return false;
        }
        return uv.Any(q=>q.Y<.001f)&&uv.Any(q=>q.Y>.999f);
    }

    // Identical V4 fit, separate cache. In particular, do not mutate the
    // original source or let the two assets share the original cache key.
    Mesh HeroHairV6Fit(int style,string layer)
    {
        var m=HeroHairV6Meshes.Value![$"Hair{style:D2}{layer}"];
        return HeroCutWarp($"Hair{style:D2}:{layer}:strand6",m,p=>{
            bool back=layer=="Back";
            bool longer=style is 2 or 3 or 6 or 11 or 13;
            float top=Mathf.SmoothStep(.205f,.34f,p.Y);
            float behind=Mathf.SmoothStep(-.10f,.04f,p.Z);
            float drop=back&&longer?Mathf.SmoothStep(.10f,.40f,-p.Y):0;
            float edge=Mathf.SmoothStep(.12f,.23f,Mathf.Abs(p.X));
            return new Vector3(p.X*(1+.085f*top+.105f*drop*edge),p.Y-top*.037f,p.Z+top*behind*.036f+drop*.026f);
        });
    }
    // Do not paint the tie, knot, ribbon or other fallback geometry using
    // strand UV: exactly these three native owners get the directional sheen.
    static Material HeroHairV6Paint(Material paint)
    {
        if(paint is not ShaderMaterial old)return paint;
        var strand=(ShaderMaterial)old.Duplicate();
        strand.SetShaderParameter("hero_hair_v6",true);
        strand.NextPass=Stroke(.94f);
        return strand;
    }
}
