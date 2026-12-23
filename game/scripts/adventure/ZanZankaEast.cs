using Godot;

namespace Adventure;

internal static partial class ZanInkCinematics
{
    // East concentrates its heat at the blade's tip rather than a giant
    // screen-filling flame. The game's existing 16m line is a deliberate
    // adaptation, not a claim that canon East shoots fire projectiles.
    // The cue follows the actual aim axis and only positive accepted hits
    // have contact cuts; this method has no target/damage selection logic.
    internal static void ZankaEast(Node3D parent,Vector3 from,Vector3 to,Vector3 fallback,float range,
        IReadOnlyList<(Vector3 Feet,float Height)> contacts)
    {
        Frame f=Frame.Make(to-from,fallback);
        float length=Mathf.Clamp((to-from).Dot(f.Forward),.01f,range);
        foreach(var hit in contacts)
            length=Mathf.Max(length,Mathf.Clamp((hit.Feet-from).Dot(f.Forward),0,range));
        Vector3 origin=from+Vector3.Up*.09f;
        Color charred=new("32272b"),ash=new("675c58"),rim=new("db9c61"),white=new("fff2d2");
        using var p=new PaintMesh();
        const int count=32;
        // One narrow black incision under the pale edge. Preserve the true
        // range outline already drawn by ShowFootprint; this dark scar only
        // travels as far as the actual primary/accepted farther hit.
        for(int i=0;i<count;i++)
        {
            float a=i/(float)count,b=(i+1)/(float)count;
            var start=f.At(0,0,length*a);
            var end=f.At(0,0,length*b);
            float taper=.035f+.080f*Mathf.Sin(Mathf.Pi*(a+b)*.5f);
            p.Ribbon(start,end,f.Right,taper,taper*.91f,Alpha(charred,.91f),.020f*a,.78f);
            p.Ribbon(start+f.Up*.027f,end+f.Up*.027f,f.Right,.019f,.013f,
                Alpha(white,.96f),.018f*a,.51f);
            if(i%3==0)
            {
                float offset=(i%2==0?-1:1)*(.05f+.04f*Hash(i));
                var basePoint=start+f.Right*offset;
                var tip=basePoint+f.Up*(.13f+.37f*Hash(i+3))+f.Right*(offset*.17f);
                p.Ribbon(basePoint,tip,f.Right,.013f,.002f,Alpha(ash,.72f),.18f+.12f*a,.93f);
            }
        }

        // One localized pale notch and short ink splinters for each actual
        // damage contact. No impact at empty max range or on other foes.
        foreach(var hit in contacts)
        {
            Vector3 c=hit.Feet+Vector3.Up*hit.Height-origin;
            for(int k=0;k<8;k++)
            {
                float a=Tau*k/8+.18f;
                Vector3 ray=f.Right*Mathf.Cos(a)+f.Up*Mathf.Sin(a);
                Vector3 cross=f.Forward.Cross(ray).Normalized();
                var start=c+ray*.045f;
                p.Tri(start-cross*.019f,c+ray*(.28f+.17f*Hash(k)),start+cross*.019f,
                    Alpha(k%3==0?rim:white,.95f),0,.47f);
                p.Ribbon(c+ray*.13f,c+ray*.37f+f.Up*.13f,cross,.010f,.002f,
                    Alpha(charred,.85f),.10f+.021f*k,.89f);
            }
        }
        Spawn(parent,p,origin,.72f,name:"ZanZankaEastFx");
    }
}
