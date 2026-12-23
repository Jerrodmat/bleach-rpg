using Godot;

namespace Adventure;

internal static partial class ZanInkCinematics
{
    // Winter Veil finale is a target-range annulus in the existing game,
    // not a projectile or a disk. This does not select or damage victims.
    // Original low white ice geometry recalls Hakka no Togame's lake frost
    // and origin pillar while leaving the real fight and warnings readable.
    internal static void HakkaFrostBurst(Node3D parent,Vector3 from,Vector3 to,Vector3 fallback,float range)
    {
        Vector3 delta=to-from;
        Frame floor=Frame.Make(new(delta.X,0,delta.Z),fallback);
        Frame contact=Frame.Make(delta,fallback);
        float distance=delta.Length();
        float inner=Mathf.Max(0,distance-1.3f),outer=Mathf.Min(range,distance+1.3f);
        float middle=(inner+outer)*.5f;
        var origin=from+Vector3.Up*.06f;
        Color white=new("f4f4ee"),frost=new("cbe5ee"),blue=new("7699b5");
        using var p=new PaintMesh();

        // Lifetime identifies each contour for native geometry inspection.
        // Both actual annulus boundaries arrive immediately at low height;
        // the sparse frozen glaze subsequently grows around the circumference.
        if(inner>.08f)Arc(p,floor,inner+.019f,.021f,.019f,Alpha(white,.68f),0,.63f);
        Arc(p,floor,outer-.021f,.035f,.021f,Alpha(frost,.72f),0,.79f);
        const int n=14;
        for(int i=0;i<n;i++)
        {
            float a=Tau*i/n+.13f;
            float born=.055f+.105f*(1-Mathf.Sin(a))*.5f;
            Vector3 foot=Ring(floor,a,middle+(Hash(i+9)-.5f)*.22f,.043f);
            Vector3 outward=floor.At(Mathf.Cos(a),0,Mathf.Sin(a));
            float height=.31f+.60f*Hash(i+4);
            // Low faceted prisms, not a continuous white wall.
            IceSpire(p,foot,Vector3.Up*height+outward*.075f,.055f+.035f*Hash(i+2),
                floor,white,white,blue,born,.94f);
            var a0=Ring(floor,a-.045f,middle-.32f,.044f);
            var a1=Ring(floor,a+.055f,middle+.32f,.044f);
            p.Ribbon(a0,a1,Vector3.Up,.018f,.007f,Alpha(frost,.53f),born,.82f);
        }

        // A slender vertical cold pillar stays at Rukia, not at the foe.
        // Split into separate tapered strokes with no solid center fill.
        for(int k=0;k<8;k++)
        {
            float a=Tau*k/8;
            Vector3 outward=floor.At(Mathf.Sin(a),0,Mathf.Cos(a));
            Vector3 side=outward.Cross(Vector3.Up).Normalized();
            Vector3 basePoint=outward*(.14f+.10f*Hash(k));
            Vector3 tip=outward*.08f+Vector3.Up*(2.55f+.47f*Hash(k+2));
            p.Ribbon(basePoint+Vector3.Up*.10f,tip,side,.028f,.006f,
                Alpha(white,k%2==0?.48f:.30f),0,.56f);
        }

        // The real primary is struck in the same action tick. Snap the
        // local white freeze/thin fracture first, then leave crystal tails.
        // This target centre is independent of ring radius/terrain height.
        Vector3 primary=to-origin;
        for(int k=0;k<6;k++)
        {
            float a=Tau*k/6+.19f;
            var foot=primary+floor.At(Mathf.Cos(a)*.47f,.035f,Mathf.Sin(a)*.47f);
            var rise=Vector3.Up*(1.04f+.54f*Hash(k+4))+floor.At(Mathf.Cos(a)*.13f,0,Mathf.Sin(a)*.13f);
            IceSpire(p,foot,rise,.075f,floor,white,frost,blue,.018f+k*.009f,.90f);
        }
        Vector3 snap=primary+Vector3.Up*1.36f;
        for(int k=0;k<8;k++)
        {
            float a=Tau*k/8+.22f;
            Vector3 ray=contact.At(Mathf.Cos(a),Mathf.Sin(a),0);
            Vector3 side=contact.Forward.Cross(ray).Normalized();
            var center=snap+ray*.16f;
            p.Tri(center-side*.025f,snap+ray*(.50f+.24f*Hash(k)),center+side*.025f,
                Alpha(white,.96f),0,.52f);
        }

        Spawn(parent,p,origin,.86f,name:"ZanHakkaFrostBurstFx");
    }
}
