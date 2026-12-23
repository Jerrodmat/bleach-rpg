using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Katen Kyokotsu is a pair, not two blades welded to one right-hand
    // grip. Reuse the existing real left palm mount & pose ownership. The
    // same pair persists into Karamatsu Shinju's theatrical field; no second
    // strike, damage, collision, range or gameplay form is introduced.
    void KatenKyokotsuPair(Forge right)
    {
        var obsidian=new Color("171922");
        var facet=new Color("3d424d");
        var steel=new Color("c5c9cd");
        var edge=new Color("e9e5dc");
        var bronze=new Color("927550");
        var brass=new Color("d5bb82");
        var cord=new Color("812735");
        var red=new Color("cc5260");

        void Sword(Forge blade,float length,float width,float handle)
        {
            // Dark wrapped hilt, compact bronze guard and red pommel cords.
            // Both blades use the actual existing palm/socket origin.
            CanonGrip(blade,handle,obsidian,cord);
            blade.Stroke(new(0,.12f,-.17f*width),new(0,.12f,.17f*width),
                .046f,.046f,bronze,brass,Vector3.Right);
            blade.Stroke(new(0,.155f,-.139f*width),new(0,.155f,.139f*width),
                .024f,.024f,bronze,brass,Vector3.Right);
            for(int i=0;i<2;i++)
            {
                float offset=(i==0?-1:1)*.024f;
                var a=new Vector3(0,-handle+.015f,offset);
                var b=a+new Vector3(.025f*(i==0?-1:1),-.095f,.032f);
                var c=b+new Vector3(.022f*(i==0?-1:1),-.086f,.060f);
                blade.Stroke(a,b,.021f,.022f,cord,red,Vector3.Right);
                blade.Stroke(b,c,.022f,.006f,cord,red,Vector3.Right);
            }

            // The released swords are solid sweeping blades: one longer,
            // one shorter. No Zangetsu cutout, no fused rails, no generic
            // bright fantasy blade. Broad dark steel and a narrow ivory edge.
            Vector3[] path=[
                new(0,.165f,0),new(0,.43f*length,.023f*width),
                new(0,.76f*length,.087f*width),new(0,1.06f*length,.176f*width),
                new(0,1.30f*length,.323f*width),new(0,1.54f*length,.486f*width)];
            float[] half=[.059f*width,.131f*width,.184f*width,.190f*width,.129f*width,0];
            for(int i=1;i<path.Length;i++)
            {
                var a=path[i-1];var b=path[i];
                float w=half[i-1],tip=half[i];
                blade.Stroke(a,b,w,tip,obsidian,facet,Vector3.Right);
                var across=Vector3.Right.Cross(b-a).Normalized();
                blade.Stroke(a+across*(w*.83f),b+across*(tip*.83f),
                    w*.175f,tip*.175f,steel,edge,Vector3.Right);
            }
        }
        Sword(right,1f,1f,.28f);
        if(actor.TwinBladeSocket is not {} socket)return;
        var left=new Forge();
        Sword(left,.77f,.82f,.20f);
        twinWeapon=left.Mount(socket);
        twinWeapon.Name="Canon_KatenKyokotsu_Left";
    }
}
