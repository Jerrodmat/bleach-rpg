using Godot;

namespace Adventure;

public partial class Expedition
{
    bool elevatedStepInkPending;

    void BeginStepInk(Vector3 planar)
    {
        // Only explicitly three-dimensional steps use the swept cue.
        // Ordinary steps retain their original immediate ink/chime/echo.
        elevatedStepInkPending=!duel&&Form!=0&&
            (verticalStep!=0||Mathf.Abs(stepLift)>.025f||Mathf.Abs(pursuitOffset.Y)>.10f);
        if(!elevatedStepInkPending)EvadeCue(planar);
        else panSide=planar.Dot(Vector3.Right.Rotated(Vector3.Up,yaw))<0?-1:1;
    }

    void ResolveStepInk(Vector3 before,Vector3 after)
    {
        if(!elevatedStepInkPending)return;
        if(dodge<=0){elevatedStepInkPending=false;return;}
        // The first meaningful swept segment, not the intended destination.
        // Sonido's existing feint can wait a few frames. An obstructed step
        // never creates an artistic wake through a wall or a ceiling.
        var delta=after-before;
        if(delta.LengthSquared()<.0049f)return;
        elevatedStepInkPending=false;
        ZanInkCinematics.ElevatedStep(worldActors,before,after,Form,SpiritTone);
    }
}

internal static partial class ZanInkCinematics
{
    // Original physical wake: strong silhouette, no predicted teleport.
    // One array mesh and existing paint shader, no particles or assets.
    internal static void ElevatedStep(Node3D parent,Vector3 from,Vector3 to,int race,Color hue)
    {
        Vector3 path=to-from;
        float span=path.Length();
        if(span<.07f)return;
        Frame f=Frame.Make(path,Vector3.Up);
        using var p=new PaintMesh();
        Color ink=new("191621"), bright=race switch{
            1=>new("f1eef9"),2=>new("bef3ff"),3=>new("ff8c6a"),4=>new("d1ffe0"),_=>new("fff0e2")};
        Color core=bright.Lerp(hue,.24f);
        // Broad dark leading edges and a thin luminous interior. Cross
        // section is orthogonal to actual displacement even on a vertical step.
        int count=race==2?12:18;
        for(int i=0;i<count;i++)
        {
            float spin=i*2.39996f;
            var radial=f.Right*Mathf.Cos(spin)+f.Up*Mathf.Sin(spin);
            var tangent=f.Right*-Mathf.Sin(spin)+f.Up*Mathf.Cos(spin);
            float r=.25f+.38f*Hash(i+23);
            float back=.40f+.78f*Hash(i+83);
            float tip=span*(.51f+.43f*Hash(i+13));
            float w=.029f+.040f*Hash(i+61);
            var a=radial*r-f.Forward*back;
            var b=radial*(r*(race==2?.82f:.28f))+f.Forward*tip;
            float birth=.015f*Hash(i+5);
            if(race is 3 or 5)
            {
                // Jagged torn sonido trails; the feathered tail never
                // projects farther than the actually traversed endpoint.
                var mid=a.Lerp(b,.57f)+tangent*.11f;
                p.Ribbon(a,mid,tangent,w*1.2f,w*.55f,ink,birth,.97f);
                p.Ribbon(mid,b,tangent,w*.55f,0,ink,birth,.97f);
                p.Ribbon(a+radial*.012f,mid+radial*.012f,tangent,w*.72f,w*.33f,core,birth,.87f);
                p.Ribbon(mid+radial*.012f,b,tangent,w*.33f,0,core,birth,.87f);
            }
            else
            {
                p.Ribbon(a,b,tangent,w*1.25f,0,ink,birth,.98f);
                p.Ribbon(a+radial*.012f,b,tangent,w*.67f,0,core,birth,.88f);
            }
        }
        if(race is 2 or 4)
        {
            // Reishi rails or a Fullbring foothold: a short linked diamond
            // in the plane perpendicular to movement, not a ground disc.
            int rows=race==2?2:1;
            for(int row=0;row<rows;row++)
            {
                float z=span*(.17f+.34f*row);
                float radius=race==2?.39f:.48f;
                for(int i=0;i<4;i++)
                {
                    float a=Mathf.Pi*.5f*i,b=a+Mathf.Pi*.5f;
                    var start=f.At(radius*Mathf.Cos(a),radius*Mathf.Sin(a),z);
                    var end=f.At(radius*Mathf.Cos(b),radius*Mathf.Sin(b),z);
                    var width=(start+end-f.Forward*2*z).Normalized();
                    p.Ribbon(start,end,width,.036f,.036f,core,.02f,.68f);
                }
            }
        }
        Spawn(parent,p,from+Vector3.Up*(race==3?.8f:1.04f),.24f,name:"ElevatedStepInkFx");
    }
}
