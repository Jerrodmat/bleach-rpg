using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // Original face-only launch study. It composes any accepted hair and
    // wardrobe art independently; nothing is added to Look or network data.
    internal static bool HeroFaceV7Enabled=OS.GetCmdlineUserArgs().Contains("hero-face-v7");
    internal static bool HeroFaceV7BEnabled=OS.GetCmdlineUserArgs().Contains("hero-face-v7b");
    internal static bool HeroFaceV7CEnabled=OS.GetCmdlineUserArgs().Contains("hero-face-v7c");
    readonly bool heroFaceV7,heroFaceV7B,heroFaceV7C;
    bool SelectHeroFaceV7(Look? look)=>(HeroFaceV7Enabled||HeroFaceV7BEnabled||HeroFaceV7CEnabled)&&useSkeleton&&!heroAtelier2&&!beast&&
        race==1&&MangaEyeArtEnabled&&look is {Outfit:7 or Look.Academy};

    static float HeroFaceBell(float x)=>Mathf.Exp(-x*x);
    static float HeroFaceLipY(bool female)=>female?-.117f:-.128f;
    // Shared authored eye aperture in millimetre-like head-local units.
    // Top lid is a true broad almond curve, not a severe thin triangular
    // glare. Distinct female/male eye shapes preserve their visual identity.
    static readonly Vector2[] V7FemaleWhite=[
        new(.023f,-.005f),new(.038f,.010f),new(.061f,.021f),new(.086f,.025f),
        new(.112f,.021f),new(.139f,.009f),new(.129f,-.005f),new(.109f,-.019f),
        new(.084f,-.024f),new(.057f,-.021f),new(.035f,-.013f)];
    static readonly Vector2[] V7MaleWhite=[
        new(.023f,-.006f),new(.039f,.009f),new(.064f,.017f),new(.088f,.019f),
        new(.113f,.016f),new(.138f,.008f),new(.129f,-.006f),new(.108f,-.016f),
        new(.083f,-.020f),new(.055f,-.018f),new(.036f,-.012f)];

    // C preserves the B eye's inner/outer canthi and all lower aperture
    // points. The upper lid overlaps the iris by a few local millimetres.
    // This gives more mature alert eyes without shrinking the iris again.
    static readonly Vector2[] V7CFemaleWhite=[
        new(.023f,-.005f),new(.038f,.009f),new(.061f,.0175f),new(.086f,.0207f),
        new(.112f,.018f),new(.139f,.009f),new(.129f,-.005f),new(.109f,-.019f),
        new(.084f,-.024f),new(.057f,-.021f),new(.035f,-.013f)];
    static readonly Vector2[] V7CMaleWhite=[
        new(.023f,-.006f),new(.039f,.008f),new(.064f,.014f),new(.088f,.0155f),
        new(.113f,.014f),new(.138f,.008f),new(.129f,-.006f),new(.108f,-.016f),
        new(.083f,-.020f),new(.055f,-.018f),new(.036f,-.012f)];

    // Source skull topology and original crown/ears retained. Sculpt the
    // contiguous orbital depression, lower lid ridge, cheek transition,
    // shorter less pinched chin, flatter nasal tip and lip support.
    Mesh HeroFaceV7Sculpt(Mesh source)
    {
        return HeroCutWarp((female?"female":"male")+(heroFaceV7C&&!female?":face7c":heroFaceV7B?":face7b":":face7"),source,p=>{
            if(p.Y>=.082f)return p;
            float x=Mathf.Abs(p.X),y=p.Y;
            float lower=Mathf.SmoothStep(.052f,.123f,-y);
            float mandible=HeroFaceBell((y+(female?.125f:.153f))/(female?.068f:.073f))*lower;
            float chin=Mathf.SmoothStep(female?.128f:.15f,female?.198f:.237f,-y);
            float gate=1-Mathf.SmoothStep(.058f,.082f,y);
            float front=(1-Mathf.SmoothStep(-.150f,-.105f,p.Z))*gate;
            float temple=1-Mathf.SmoothStep(.136f,.164f,x);
            float orbit=HeroFaceBell((x-.082f)/.055f)*HeroFaceBell((y-.002f)/.027f);
            float lid=HeroFaceBell((x-.086f)/.052f)*HeroFaceBell((y+.027f)/.010f);
            float brow=HeroFaceBell((x-.083f)/.059f)*HeroFaceBell((y-.041f)/.018f);
            float cheek=HeroFaceBell((x-.103f)/.055f)*HeroFaceBell((y+.061f)/.053f);
            float hollow=HeroFaceBell((x-.087f)/.05f)*HeroFaceBell((y+.111f)/.045f);
            float nose=HeroFaceBell(x/.024f)*HeroFaceBell((y+(female?.071f:.078f))/.036f);
            float tip=HeroFaceBell(x/.018f)*HeroFaceBell((y+(female?.075f:.084f))/.017f);
            float lipY=HeroFaceLipY(female);
            float lip=HeroFaceBell(x/.040f)*HeroFaceBell((y-lipY+.004f)/.017f);
            float groove=HeroFaceBell(x/.039f)*HeroFaceBell((y-lipY)/.0048f);
            float noseDepth=heroFaceV7B?(female?.006f:.012f):(female?.009f:.016f);
            float jawWidth=heroFaceV7B?(female?.015f:heroFaceV7C?.050f:.075f):(female?.105f:.115f);
            float chinWidth=heroFaceV7B?(female?.035f:heroFaceV7C?.045f:.060f):(female?.12f:.105f);
            float chinLift=heroFaceV7B?(female?.007f:.010f):(female?.018f:.015f);
            float z=p.Z+front*temple*(.0105f*orbit-.0053f*lid-.0033f*brow
                -.006f*cheek+.0022f*hollow+noseDepth*nose+.0028f*tip-.0055f*lip+.0024f*groove);
            float width=1+jawWidth*mandible+chinWidth*chin;
            return new(p.X*width,y+chinLift*chin,z);
        });
    }
}
