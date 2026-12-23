using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Launch-scoped comparison. Capture the branch when a portrait is built,
    // so a later release overlay always uses the same drawing as its owner.
    internal static bool MangaEyeArtEnabled = !OS.GetCmdlineUserArgs().Contains("classic-eye-ink");
    bool mangaEyes;
    enum EyeKey { Rest,Focus,Blink,Exert,Wince,Smirk }
    readonly record struct EyeMetrics(float Rise,float Height,float Width,float Taper)
    {
        public static EyeMetrics For(bool female,int race,bool portraitV3=false,bool faceV7=false,bool faceV7B=false)=>faceV7?
            (faceV7B?(female?new(.055f,.94f,1.025f,.001f):new(.07f,1.00f,1.035f,.001f)):
                female?new(.025f,1.15f,1.025f,.001f):new(.045f,1.10f,1.035f,.001f)):portraitV3?new(.11f,.94f,1.065f,.001f):new(
            race switch{0=>female?-.118f:-.082f,1=>.143f,2=>-.106f,4=>-.024f,_=>.146f},
            race switch{0=>1.13f,1=>female?.85f:.78f,2=>.86f,4=>1.16f,_=>.91f},
            race switch{0=>.936f,1=>1.085f,2=>1.056f,4=>.938f,_=>1.03f},
            race switch{0=>-.0035f,1=>.001f,2=>-.003f,4=>-.002f,_=>.004f});
    }
    // The exact original sclera shapes are the aperture source of truth.
    // Paint receives a fresh array because it mirrors the points in place.
    static readonly Vector2[] FemaleWhite=[
        new(.022f,-.01f),new(.053f,.008f),new(.095f,.016f),new(.131f,.012f),
        new(.116f,-.011f),new(.097f,-.019f),new(.068f,-.024f),new(.044f,-.021f)];
    static readonly Vector2[] MaleWhite=[
        new(.024f,-.011f),new(.059f,.005f),new(.127f,.013f),
        new(.114f,-.008f),new(.093f,-.016f),new(.054f,-.019f)];
    // A broader angular aperture with a flat, swept upper lid; no circular
    // shonen eye. Only the male Gale/Dusk original portrait uses it.
    static readonly Vector2[] PortraitV3White=[
        new(.022f,-.010f),new(.051f,.009f),new(.084f,.015f),new(.124f,.013f),
        new(.136f,.012f),new(.119f,-.008f),new(.093f,-.018f),new(.057f,-.020f),
        new(.028f,-.015f)];
    static Vector2[] EyeWhiteShape(bool female,bool portraitV3=false,bool faceV7=false,bool faceV7C=false)=>
        (faceV7C?(female?V7CFemaleWhite:V7CMaleWhite):faceV7?(female?V7FemaleWhite:V7MaleWhite):portraitV3?PortraitV3White:female?FemaleWhite:MaleWhite).ToArray();

    // Keep the pupil/iris mesh and projected cheek intact. Sculpt the actual
    // angular pen contour a little heavier over spiritually awakened eyes;
    // retain the gentler human/Fullbringer silhouette and distinct archer tilt.
    Vector2[] MangaUpperLash(bool femaleLash,params Vector2[] polygon)
    {
        if(HeroWideEye&&!femaleLash)return [
            new(.019f,-.011f),new(.041f,.010f),new(.072f,.020f),new(.109f,.019f),
            new(.143f,.021f),new(.127f,.007f),new(.104f,.009f),new(.074f,.010f),
            new(.050f,.004f),new(.028f,-.006f)];
        if(!mangaEyes||race is not (1 or 2 or 5))return polygon;
        float ink=race==2?.64f:1;
        if(femaleLash)
        {
            polygon[1].Y+=ink*.0018f;polygon[2].Y+=ink*.0032f;
            polygon[3].Y+=ink*.0040f;polygon[4].Y+=ink*.0034f;
            polygon[5]+=new Vector2(.0045f,.004f)*ink;
        }
        else
        {
            polygon[1].Y+=ink*.0025f;polygon[2].Y+=ink*.0042f;
            polygon[3].Y+=ink*.0046f;polygon[4]+=new Vector2(.004f,.0047f)*ink;
        }
        return polygon;
    }

    // At fixed x the existing white-sclera deformation is affine in y
    // (except the intentional closed/pinched seam). Evaluate its actual
    // bounds, not a fixed circular iris mask. Shared EyeMetrics ensures
    // the inverse x map exactly matches FacialDrawing's eye shape.
    static float WhiteY(bool female,EyeMetrics m,float x,float y,float side,EyeKey key,bool faceV7=false,bool faceV7B=false)
    {
        float slant=x-.073f;
        float v=(y+.004f)*m.Height-.004f+m.Rise*slant+
            m.Taper*Mathf.SmoothStep(.085f,.135f,x);
        if(faceV7){
            float n=v+.0005f+.025f*(v+.005f)-.018f*slant;
            float intent=(faceV7B?(female?.83f:.87f):.91f)*v-(faceV7B?.0015f:.001f)+.045f*slant;
            float pinch7=-.008f-1.12f*slant*slant+.022f*slant;
            return key switch{
                EyeKey.Rest=>n,
                EyeKey.Focus=>intent,
                EyeKey.Blink=>-.008f+1.10f*slant*slant+.025f*slant,
                EyeKey.Exert=>1.12f*v+.002f+.065f*slant,
                EyeKey.Wince=>side<0?pinch7:Mathf.Lerp(pinch7,intent,.58f),
                _=>Mathf.Lerp(n,intent,side>0?.50f:.22f)
            };
        }
        float neutral=v+.001f+.06f*(v+.005f)-.04f*slant;
        float focus=(female?.75f:.71f)*v-.004f+.10f*slant;
        float pinch=-.004f-1.45f*slant*slant+.039f*slant;
        return key switch{
            EyeKey.Rest=>neutral,
            EyeKey.Focus=>focus,
            EyeKey.Blink=>-.013f+1.47f*slant*slant+.051f*slant,
            EyeKey.Exert=>1.16f*v+.002f+.125f*slant,
            EyeKey.Wince=>side<0?pinch:Mathf.Lerp(pinch,focus,.49f),
            _=>Mathf.Lerp(neutral,focus,side>0?.64f:.23f)
        };
    }
    static Vector2 ClipEye(bool female,int race,float side,Vector2 p,EyeKey key,bool portraitV3=false,bool faceV7=false,bool faceV7B=false,bool faceV7C=false)
    {
        var shape=faceV7C?(female?V7CFemaleWhite:V7CMaleWhite):faceV7?(female?V7FemaleWhite:V7MaleWhite):portraitV3?PortraitV3White:female?FemaleWhite:MaleWhite;
        var m=EyeMetrics.For(female,race,portraitV3,faceV7,faceV7B);
        // The actual eyelid seam remains; all iris triangles collapse at
        // full closure, so the bright catchlight cannot peek through.
        if(key==EyeKey.Blink||(key==EyeKey.Wince&&side<0))
            return new(side*.073f,WhiteY(female,m,.073f,0,side,key,faceV7,faceV7B));
        // Sclera x extents are the first inside point and largest point.
        float inner=faceV7?shape.Min(q=>q.X):portraitV3?.022f:female?.022f:.024f;
        float outer=faceV7?shape.Max(q=>q.X):portraitV3?.136f:female?.131f:.127f;
        float rawX=.073f+(side*p.X-.073f)/m.Width;
        rawX=Mathf.Clamp(rawX,inner+.0015f,outer-.0015f);
        float lower=float.PositiveInfinity,upper=float.NegativeInfinity;
        for(int i=0;i<shape.Length;i++)
        {
            Vector2 a=shape[i],b=shape[(i+1)%shape.Length];
            if(rawX<Mathf.Min(a.X,b.X)||rawX>Mathf.Max(a.X,b.X))continue;
            float t=(rawX-a.X)/(b.X-a.X);
            float y=Mathf.Lerp(a.Y,b.Y,t);
            lower=Mathf.Min(lower,y);upper=Mathf.Max(upper,y);
        }
        // The actual polygon always intersects twice (inside safe x range).
        if(!float.IsFinite(lower+upper))return p;
        float bottom=WhiteY(female,m,rawX,lower,side,key,faceV7,faceV7B);
        float top=WhiteY(female,m,rawX,upper,side,key,faceV7,faceV7B);
        // A submillimetre margin survives the triangulated contour between
        // sampled edges. Tight corners use only a fraction of their height.
        float gap=Mathf.Min(.0009f,.22f*(top-bottom));
        return new(side*(.073f+(rawX-.073f)*m.Width),Mathf.Clamp(p.Y,bottom+gap,top-gap));
    }
}
