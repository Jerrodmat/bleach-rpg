namespace Adventure;

// An authored encounter phase, not a new progression tier or damage scale.
internal static class RiftRivalProgress
{
    public const float HalfWidth=1.35f,Height=2.25f;
    public static bool Empowered(int hp,int max)=>hp>0&&max>0&&(long)hp*100<=(long)max*55;
    public static bool Hits(float side,float forward,float height,float reach)=>
        float.IsFinite(side+forward+height+reach)&&Math.Abs(side)<=HalfWidth&&
        forward>=0&&forward<=reach&&Math.Abs(height)<=Height;
}
