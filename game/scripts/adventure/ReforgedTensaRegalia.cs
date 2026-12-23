using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Original depiction of the known combined pale sheath / dark interior
    // Tensa Zangetsu silhouette. One physical edge, not the two Shikai
    // blades fused to a wrist, not the classic compressed black katana.
    // The shown horn is retained; no claim about unrevealed Bankai powers.
    void ReforgedTensa(Forge grip)
    {
        var ink=new Color("171a22");var steel=new Color("3a4146");
        var ivory=new Color("eee9de");var pale=new Color("fff8e8");
        var shadow=new Color("9ea3a8");
        CanonGrip(grip,.34f,ink,new("d5d0c7"));
        grip.Stroke(new(0,.138f,-.17f),new(0,.138f,.17f),.043f,.043f,ink,steel,Vector3.Right);
        BladePommelChain(grip,.34f,5,steel);
        var shell=new BenihimeSkin();
        (float Y,float Z,float W,float T)[] sections=[
            (.15f,0,.060f,.025f),(.36f,-.032f,.174f,.050f),
            (.66f,-.063f,.227f,.065f),(1.02f,-.028f,.241f,.067f),
            (1.34f,.073f,.205f,.058f),(1.59f,.18f,.124f,.043f),
            (1.79f,.30f,.004f,.004f)
        ];
        Vector3 P(int i,int side,float across)
        {
            var q=sections[i];
            float x=q.T*(Mathf.Abs(across)>.95f?.06f:1f)*side;
            return new(x,q.Y,q.Z+q.W*across);
        }
        float[] bands=[-1,-.66f,.66f,1];
        for(int i=0;i<sections.Length-1;i++)
        {
            foreach(int side in new[]{-1,1})
            for(int j=0;j<3;j++)
            {
                // Dark central body actually fills the opening between the
                // pale outer edges. No false empty loop or translucent paint.
                Color color=j==1?ink:j==0?ivory:pale;
                shell.Quad(P(i,side,bands[j]),P(i,side,bands[j+1]),
                    P(i+1,side,bands[j+1]),P(i+1,side,bands[j]),color);
            }
            foreach(int side in new[]{-1,1})
                shell.Quad(P(i,-1,side),P(i,1,side),P(i+1,1,side),P(i+1,-1,side),shadow);
        }
        foreach(int i in new[]{0,sections.Length-1})
            shell.Quad(P(i,-1,-1),P(i,-1,1),P(i,1,1),P(i,1,-1),steel);
        shell.Mount(weapon,"Canon_Reforged_Tensa_CombinedBlade");
        DemiAnatomy();
    }
}
