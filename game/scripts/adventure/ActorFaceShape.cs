using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Changes below the eye sockets, in local head space. The hairline,
    // temples and ear anchors stay common to all forms of a character.
    internal static bool HeroPortraitV3Enabled=OS.GetCmdlineUserArgs().Contains("hero-portrait-v3");
    readonly bool heroPortraitV3;
    readonly record struct FaceShape(float Cheek, float Jaw, float Chin, float Length, float Bridge)
    {
        public static FaceShape For(int form, bool female) => (form, female) switch {
            // Human: a softer cheek and shorter lower face.
            (0, false) => new(.028f, -.035f, -.04f, -.007f, -.005f),
            (0, true)  => new(.045f,  .048f,  .08f, -.005f, -.004f),
            // Sharpen the Soul Reaper jaw below the existing eye/ear anchors.
            // Both hairline and the projected facial strokes retain their fit.
            (1, false) => new(-.075f, -.20f, -.20f, .033f, .008f),
            (1, true)  => new(-.043f, -.143f, -.145f, .022f, .005f),
            (2, false) => new(-.018f, -.084f, -.10f, .004f, .006f),
            (2, true)  => new(-.014f, -.051f, -.04f, .006f, .004f),
            // Fullbringer: a strong jaw hinge and a broad chin.
            (4, false) => new(.045f, .085f, .15f, -.004f, -.003f),
            (4, true)  => new(.022f, .078f, .04f, -.002f, -.002f),
            // Arrancar: high cheekbones and a long, pointed chin.
            (5, false) => new(.032f, -.07f, -.16f, .009f, .003f),
            (5, true)  => new(.038f, -.086f, -.12f, .009f, .006f),
            _ => default
        };

        Vector3 Fit(Vector3 p){
            float y=-p.Y;
            float width=Mathf.Lerp(Cheek,Jaw,Ramp(y,.062f,.136f));
            width=Mathf.Lerp(width,Chin,Ramp(y,.132f,.212f));
            float nose=(1-Ramp(Mathf.Abs(p.X),0,.033f))*Ramp(-p.Z,.145f,.19f);
            nose*=Ramp(y,.003f,.078f)*(1-Ramp(y,.082f,.111f));
            return new(p.X*(1+width*Ramp(y,.016f,.064f)),
                p.Y-Length*Ramp(y,.135f,.218f),p.Z-Bridge*nose);
        }

        public Mesh FitSkull(Mesh source){
            if(this==default)return source;
            using var arrays=source.SurfaceGetArrays(0);
            var positions=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var normals=arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
            for(int i=0;i<positions.Length;i++){
                var p=positions[i];
                if(p.Y>=0)continue;
                var point=Fit(p);
                // Transport the original smooth normals through the local
                // deformation. This preserves the rim around the jaw.
                const float step=.0005f;
                var basis=new Basis((Fit(p+Vector3.Right*step)-point)/step,
                    (Fit(p+Vector3.Up*step)-point)/step,(Fit(p+Vector3.Back*step)-point)/step);
                normals[i]=(basis.Inverse().Transposed()*normals[i]).Normalized();
                positions[i]=point;
            }
            arrays[(int)Mesh.ArrayType.Vertex]=positions;
            arrays[(int)Mesh.ArrayType.Normal]=normals;
            arrays[(int)Mesh.ArrayType.Tangent]=default(Variant);
            var result=new ArrayMesh();
            result.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
            return result;
        }
    }

    // Bind a face and its drawing surface together so a different form
    // cannot inherit the previous model's eyelid or lip projection.
    static readonly Dictionary<(int,bool),(Mesh Skull,FaceSurface Surface)> Faces=[];
    static readonly Dictionary<(int,bool),(Mesh Skull,FaceSurface Surface)> HeroFaces=[];
    static readonly Dictionary<(int,bool),(Mesh Skull,FaceSurface Surface)> HeroPortraitFaces=[];
    static readonly Dictionary<(int,bool),(Mesh Skull,FaceSurface Surface)> HeroCutFaces=[];
    static readonly Dictionary<(int,bool),(Mesh Skull,FaceSurface Surface)> HeroCutV5Faces=[];
    static readonly Dictionary<(int,bool),(Mesh Skull,FaceSurface Surface)> HeroFaceV7Faces=[];
    static readonly Dictionary<(int,bool),(Mesh Skull,FaceSurface Surface)> HeroFaceV7BFaces=[];
    static readonly Dictionary<(int,bool),(Mesh Skull,FaceSurface Surface)> HeroFaceV7CFaces=[];

    (Mesh? Skull,FaceSurface? Surface) HeadForForm(ShaderMaterial skin){
        // Broader mandibular plane and less needle-like lower face.
        // All positive-Y temple, crown and eye/ear rig anchors remain.
        // V7 works from the untouched joint-space skull because its own
        // sculpt authors orbital and lower-face volumes together.
        if(heroFaceV7){
            skin.SetShaderParameter("face_shape",heroFaceV7B?new Vector3(female?.015f:heroFaceV7C?.050f:.075f,female?-.007f:-.010f,female?-.006f:-.012f):
                new Vector3(.10f,female?-.018f:-.015f,female?-.009f:-.016f));
            var faceCache=heroFaceV7C&&!female?HeroFaceV7CFaces:heroFaceV7B?HeroFaceV7BFaces:HeroFaceV7Faces;
            if(faceCache.TryGetValue((race,female),out var hero))return hero;
            if(Sculpt(female?"FemaleHead":"MaleHead") is not Mesh raw)return (null,null);
            var shaped=HeroFaceV7Sculpt(raw);
            return faceCache[(race,female)]=(shaped,new FaceSurface(shaped).Index());
        }
        var shape=heroCutV5?new FaceShape(-.012f,.035f,-.04f,-.005f,.010f):heroCutV4?(female?new FaceShape(.018f,-.06f,-.065f,.005f,.009f):
            new FaceShape(-.018f,-.065f,-.095f,.011f,.016f)):
            heroPortraitV3?new FaceShape(-.03f,-.09f,-.15f,.016f,.012f):FaceShape.For(race,female);
        skin.SetShaderParameter("face_shape",new Vector3(shape.Jaw,shape.Length,shape.Bridge));
        var cache=heroCutV5?HeroCutV5Faces:heroCutV4?HeroCutFaces:heroPortraitV3?HeroPortraitFaces:heroAtelier2?HeroFaces:Faces;
        if(cache.TryGetValue((race,female),out var cached))return cached;
        if((HeroAtelierMesh("MaleHead")??Sculpt(female?"FemaleHead":"MaleHead")) is not Mesh source)return (null,null);
        var skull=HeroCutHead(shape.FitSkull(source));
        var surface=new FaceSurface(skull).Index();
        return cache[(race,female)]=(skull,surface);
    }
}
