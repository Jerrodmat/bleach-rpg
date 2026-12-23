using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    int haircut;

    // Cache a tiny orthographic depth map per haircut. Project the actual
    // locks from the upper-left key in head space, so a cast shadow follows
    // the head through turns without depending on the world's shadow maps.
    static readonly Dictionary<(int,bool),Texture2D> FringeDepth=new();

    static readonly Texture2D?[] ShadowMaps=new Texture2D?[2];

    static Texture2D? silk;
    static Texture2D LoadInk(string path)
    {
        if(ResourceLoader.Exists(path))return GD.Load<Texture2D>(path);
        // Direct source launches can precede the first editor import.
        using var image=new Image();
        if(image.LoadSvgFromString(Godot.FileAccess.GetFileAsString(path))!=Error.Ok)
            throw new InvalidOperationException($"Failed to load {path}");
        return ImageTexture.CreateFromImage(image);
    }

    void ShadeBangs(ShaderMaterial skin)
    {
        skin.NextPass=Stroke(.95f);
        bool hero=race==1&&haircut==12;
        bool strand6=HeroHairV6Active,frost7=HeroHairFrostV7Active,ribbon9=HeroHairRibbonV9Active,wild10=HeroHairWildV10Active;
        var key=(wild10?haircut+10000:ribbon9?haircut+9000:frost7?haircut+7000:strand6?haircut+6000:heroCutV5?haircut+5000:heroCutV4?haircut+4000:heroPortraitV3?haircut+3000:heroAtelier2?haircut+2000:haircut,hero);
        ApplyHeroPaint(skin,1);
        HeroCutPaint(skin);
        if(heroCutV5)skin.SetShaderParameter("hero_cut_v5_face",true);
        if(!FringeDepth.TryGetValue(key,out var depth)){
            string id=$"Hair{haircut:D2}";
            if((HeroAtelierMesh(id+"Crown")??Sculpt(id+"Crown")) is not Mesh crown || Sculpt(id+"Glint") is not Mesh glint)return;
            if(hero)glint=heroCutV5?SculptGaleV5():ReaperGale(heroPortraitV3||heroCutV4);
            if(wild10){crown=HeroHairWildV10Fit("Crown");glint=HeroHairWildV10Fit("Glint");}
            else if(ribbon9){crown=HeroHairRibbonV9Fit("Crown");glint=HeroHairRibbonV9Fit("Glint");}
            else if(frost7){crown=HeroHairFrostV7Fit("Crown");glint=HeroHairFrostV7Fit("Glint");}
            else if(strand6){crown=HeroHairV6Fit(haircut,"Crown");glint=HeroHairV6Fit(haircut,"Glint");}
            else{crown=HeroCutHair(haircut,"Crown",crown); glint=HeroCutHair(haircut,"Glint",glint);}
            FringeDepth[key]=depth=BakeFringe(crown,glint);
        }
        skin.SetShaderParameter("bang_depth",depth);
        fringeReceiver=skin;
        var map=ShadowMaps[female?1:0]??=LoadInk(female?"res://models/ink/female.svg":"res://models/ink/male.svg");
        skin.SetShaderParameter("face_planes",map);
        skin.SetShaderParameter("face_ink",true);
        skin.SetShaderParameter("short_jaw",female);
    }

    static ImageTexture BakeFringe(Mesh crown,Mesh glint)
    {
        const int size=256;
        var pixels=new byte[size*size];
        Array.Fill(pixels,byte.MaxValue);
        // Match the projection and depth encoding in portrait.gdshader.
        static Vector2 Screen(Vector3 p)=>new Vector2(p.X+.32f*p.Z+.32f,p.Y+.48f*p.Z+.32f)*(size/.56f)-Vector2.One*.5f;
        foreach(var mesh in new[]{crown,glint}){
            var v=mesh.GetFaces();
            for(int i=0;i<v.Length;i+=3){
                Vector2 a=Screen(v[i]), b=Screen(v[i+1]), c=Screen(v[i+2]);
                var lo=a.Min(b).Min(c).Ceil().Max(Vector2.Zero);
                var hi=a.Max(b).Max(c).Floor().Min(Vector2.One*(size-1));
                var u=b-a;var w=c-a;
                float determinant=u.Cross(w);
                if(Mathf.Abs(determinant)<.0001f)continue;
                for(int y=(int)lo.Y;y<=hi.Y;y++)
                    for(int x=(int)lo.X;x<=hi.X;x++){
                        var d=new Vector2(x,y)-a;
                        float s=d.Cross(w)/determinant,t=u.Cross(d)/determinant;
                        if(s<0 || t<0 || s+t>1)continue;
                        float z=(1-s-t)*v[i].Z+s*v[i+1].Z+t*v[i+2].Z;
                        int offset=x+y*size;
                        pixels[offset]=Math.Min(pixels[offset],(byte)Mathf.Clamp((z+.5f)*255f,0,255));
                    }
            }
        }
        using var image=Image.CreateFromData(size,size,false,Image.Format.R8,pixels);
        return ImageTexture.CreateFromImage(image);
    }

    static ShaderMaterial Stroke(float width)
    {
        var pass=new ShaderMaterial{Shader=GD.Load<Shader>("res://shaders/portrait_ink.gdshader")};
        pass.SetShaderParameter("stroke_width",width);
        return pass;
    }

    void TraceHair(ShaderMaterial hair,ShaderMaterial sheen){
        hair.NextPass=sheen.NextPass=Stroke(.86f);
        silk??=LoadInk("res://models/ink/silk.svg");
        hair.SetShaderParameter("silk",silk);
        sheen.SetShaderParameter("silk",silk);
        ApplyHairDistanceV8(hair,sheen);
    }

    static void TraceClothing(ShaderMaterial dark,ShaderMaterial trim,ShaderMaterial bone)
        =>dark.NextPass=trim.NextPass=bone.NextPass=Stroke(.74f);
}
