using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    void SpineWhipLegacyBankai(Forge sword)
    {
        // Original cropped serpent interpretation of the earlier Hihiō
        // Zabimaru. It is one long segmented body plus a skull, never the
        // true Sōō's paired jaw and opposite-arm baboon gauntlet.
        var dark=new Color("382727");
        var cord=new Color("8e3c38");
        var shade=new Color("ab9172");
        var bone=new Color("e7d6b8");
        var pale=new Color("fff0ce");
        CanonGrip(sword,.37f,dark,cord);

        Vector3 Segment(float t)=>new(0,.13f+1.94f*t,.25f*Mathf.Sin(t*Mathf.Pi*1.48f)+.43f*t*t);
        const int segments=11;
        for(int i=0;i<segments;i++)
        {
            float t=i/(float)segments,u=(i+.82f)/segments;
            var a=Segment(t);
            var b=Segment(u);
            var ridge=a.Lerp(b,.58f)+Vector3.Back*.028f;
            float width=.103f+.044f*t;
            sword.Stroke(a,ridge,width*.72f,width,shade,bone,Vector3.Right);
            sword.Stroke(ridge,b,width,width*.59f,bone,pale,Vector3.Right);
            sword.Stroke(a+Vector3.Back*.048f,b+Vector3.Back*.048f,.032f,.021f,dark,shade,Vector3.Right);
            if(i+1<segments)
                sword.Stroke(b,Segment((i+1f)/segments),.045f,.046f,dark,cord,Vector3.Right);
            // Distinct pale side spurs and crimson linked joints.
            foreach(int side in new[]{-1,1})
            {
                var shoulder=ridge+Vector3.Right*(side*.055f);
                var tip=shoulder+new Vector3(side*(.10f+.05f*t),.035f,-.095f);
                sword.Stroke(shoulder,tip,.055f,0,bone,pale,Vector3.Back);
            }
        }

        // Wide reptilian skull over a separated dark oral cavity.
        // Both jaw forms move with the same weapon socket and hit animation.
        var skull=Segment(1);
        var brow=skull+new Vector3(0,.17f,.06f);
        sword.Stroke(Segment(.90f),brow,.125f,.228f,shade,bone,Vector3.Right);
        sword.Stroke(brow,skull+new Vector3(0,.44f,.13f),.228f,.075f,bone,pale,Vector3.Right);
        sword.Stroke(skull+new Vector3(0,.25f,.055f),skull+new Vector3(0,.55f,.29f),
            .13f,.043f,shade,pale,Vector3.Right);
        sword.Stroke(skull+new Vector3(0,.14f,-.08f),skull+new Vector3(0,.46f,-.19f),
            .113f,.052f,bone,pale,Vector3.Right);
        sword.Stroke(skull+new Vector3(0,.25f,-.048f),skull+new Vector3(0,.40f,.11f),.08f,.073f,dark,cord,Vector3.Right);
        for(int i=0;i<4;i++)
        {
            float y=.28f+.056f*i;
            sword.Stroke(skull+new Vector3(0,y,.095f+.036f*i),
                skull+new Vector3(0,y+.017f,.012f+.027f*i),.041f,0,bone,pale,Vector3.Right);
            sword.Stroke(skull+new Vector3(0,y,-.136f-.011f*i),
                skull+new Vector3(0,y+.017f,-.052f+.012f*i),.038f,0,bone,pale,Vector3.Right);
        }
        foreach(int side in new[]{-1,1})
        {
            var eye=skull+new Vector3(.062f*side,.21f,.119f);
            sword.Stroke(eye,eye+new Vector3(.039f*side,.085f,.035f),.028f,.014f,dark,cord,Vector3.Back);
            var horn=brow+new Vector3(.10f*side,.018f,-.10f);
            sword.Stroke(horn,horn+new Vector3(.16f*side,.12f,-.20f),.063f,0,bone,pale,Vector3.Back);
        }
        // A small named crown-to-body pressure trace, registered in the
        // existing root ornament lifecycle. The main serpent is grip-bound.
        var trace=new Forge();
        trace.Stroke(new(-.17f,0,0),new(0,.16f,.21f),.045f,.064f,dark,cord);
        trace.Stroke(new(0,.16f,.21f),new(.17f,.04f,.42f),.064f,0,cord,bone);
        var part=trace.Mount(root);
        part.Name="Canon_Hihio_PressureTrace";
        ornaments.Add((part,new(.66f,1.42f,.27f),MotionKind.Coil,1));
    }
}
