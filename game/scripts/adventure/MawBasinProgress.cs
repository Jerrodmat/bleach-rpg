namespace Adventure;

internal enum MawPattern { None, Teeth, Cross }

internal static class MawBasinProgress
{
    public const float Radius=10.5f,Inner=3.2f,HalfCut=1.45f,Height=2.25f,Tell=1.45f;
    public static MawPattern Pattern(int id)=>id switch
    {
        DistrictLife.FirstGuard=>MawPattern.Teeth,DistrictLife.LastGuard=>MawPattern.Cross,_=>MawPattern.None
    };
    public static bool Hits(MawPattern move,float x,float y,float z)
    {
        if(!float.IsFinite(x+y+z)||MathF.Abs(y)>Height)return false;
        float r2=x*x+z*z;
        if(r2>Radius*Radius)return false;
        return move switch
        {
            MawPattern.Teeth=>r2>=Inner*Inner,
            MawPattern.Cross=>MathF.Min(MathF.Abs(x+z),MathF.Abs(x-z))*.70710678f<=HalfCut,
            _=>false
        };
    }
    public static string Name(MawPattern move)=>move==MawPattern.Teeth?"Rising maw":"Bone cross";
    public static string Escape(MawPattern move)=>move==MawPattern.Teeth?"Center or outer edge":"Between cuts";
}
