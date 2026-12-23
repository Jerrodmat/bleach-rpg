using Godot;

namespace Adventure;

internal static partial class LegacyZanInkCinematics
{
    // Original pre-Bankai Demi-Hollow artwork. One GPU-phased mesh; no
    // extra hit, splash, target tracing, damage or network behavior.
    internal static void DemiCrescent(Node3D parent,Vector3 from,Vector3 to,Vector3 fallback,bool reveal=false)
    {
        Frame f=Frame.Make(to-from,fallback);
        Vector3 start=from+Vector3.Up*1.11f,target=reveal?start:to+Vector3.Up*1.11f;
        var ink=new Color("16111d");
        var scarlet=new Color("e92b39");
        var flame=new Color("ff6559");
        var ivory=new Color("fff3dc");
        using var mesh=new PaintMesh();
        if(reveal)
        {
            // A tight ring implodes as the single horn and pale blade appear.
            // No outward explosion that could imply damage on transformation.
            for(int i=0;i<32;i++)
            {
                float a=i*Tau/32,b=(i+1)*Tau/32;
                Vector3 P(float angle,float r)=>f.At(Mathf.Cos(angle)*r,Mathf.Sin(angle)*r*.88f,-.34f);
                mesh.Quad(P(a,1.07f),P(a,1.17f),P(b,1.17f),P(b,1.07f),
                    Alpha(i%3==0?ivory:scarlet,.8f),.02f,.63f);
            }
            for(int i=0;i<15;i++)
            {
                float angle=i*2.39996f;
                Vector3 outer=f.At(Mathf.Cos(angle)*1.43f,Mathf.Sin(angle)*1.16f,-.22f);
                mesh.Ribbon(outer,outer*.2f,f.Forward.Cross(outer).Normalized(),.043f,.004f,
                    Alpha(i%3==0?ivory:flame,.84f),.015f+Hash(i)*.055f,.51f);
            }
            Spawn(parent,mesh,start,.62f,name:"ZanDemiAwakenFx");
            return;
        }

        // Single curved slash, concentrated Cero-like red core, dark outer
        // ink and ivory leading edge. One direction, NOT two crossed waves.
        const int segments=34;
        Vector3 Path(float t,float width)
        {
            float a=Mathf.Lerp(-1.43f,1.43f,t);
            float bell=Mathf.Sin(t*Mathf.Pi);
            return f.At(Mathf.Sin(a)*(1.67f+width*.10f),
                .73f*Mathf.Cos(a)-.36f+width*.25f*bell,
                -.32f*bell+width*.19f*bell);
        }
        void Band(float w,Color c,float begin,float end)
        {
            for(int i=0;i<segments;i++)
            {
                float a=i/(float)segments,b=(i+1f)/segments;
                mesh.Quad(Path(a,-w),Path(a,w),Path(b,w),Path(b,-w),Alpha(c,.98f),begin,end);
            }
        }
        Band(1.65f,ink,.025f,.94f);
        Band(1.10f,scarlet,.035f,.91f);
        Band(.61f,ivory,.048f,.85f);
        // Central narrow aimed lance stays within the crescent silhouette.
        Vector3 tail=f.At(0,.34f,-1.2f),tip=f.At(0,.34f,.44f);
        mesh.Ribbon(tail,tip,f.Right,.14f,0,Alpha(flame,.92f),.043f,.77f);
        mesh.Ribbon(tail+f.Forward*.11f,tip,f.Up,.065f,0,Alpha(ivory,.91f),.054f,.72f);
        for(int i=0;i<12;i++)
        {
            float t=(i+.5f)/12;
            var point=Path(t,1.25f);
            var drift=f.At((Hash(i)-.5f)*.43f,(Hash(i+7)-.5f)*.42f,-.42f-.64f*Hash(i+3));
            mesh.Ribbon(point,point+drift,f.Up,.028f,0,Alpha(i%3==0?ivory:scarlet,.78f),.071f,.89f);
        }
        Spawn(parent,mesh,target,.68f,target-start,name:"ZanDemiCrescentFx");
    }
}
