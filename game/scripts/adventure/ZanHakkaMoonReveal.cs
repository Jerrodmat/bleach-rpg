using Godot;

namespace Adventure;

internal static partial class ZanInkCinematics
{
    // Original presentation of the two lake-like cold mirrors joined by
    // one vertical frost pillar. This is the actual Bankai reveal only:
    // no hit target, warning/range ring, movement lock or new damage.
    internal static void HakkaMoonReveal(Node3D parent,Vector3 feet,Vector3 fallback)
    {
        var f=Frame.Make(new(fallback.X,0,fallback.Z),Vector3.Forward);
        const float crown=7.05f;
        var white=new Color("f6fcff");
        var frozen=new Color("ceebf8");
        var slate=new Color("7895b8");
        using var p=new PaintMesh();

        // Two open and visibly separate white lakes. Interrupted concentric
        // edges, radial fractures and asymmetric thin facets suggest frozen
        // water without painting a filled disk over combat telegraphs.
        for(int level=0;level<2;level++)
        {
            float y=level==0?.055f:crown;
            float radius=level==0?3.15f:2.84f;
            float born=level==0?.025f:.22f;
            for(int band=0;band<2;band++)
            for(int n=0;n<48;n++)
            {
                if((n+band*3+level*2)%8 is 6 or 7)continue;
                float a=Tau*n/48,b=Tau*(n+.91f)/48;
                float r=radius*(band==0?1:.81f);
                float w=band==0?.047f:.028f;
                float h=y+band*.018f;
                var ink=band==0?white:frozen;
                p.Quad(Ring(f,a,r-w,h),Ring(f,a,r+w,h),Ring(f,b,r+w,h),Ring(f,b,r-w,h),
                    Alpha(ink,level==0?.55f:.66f),born+.025f*band,.96f);
            }
            for(int n=0;n<16;n++)
            {
                float a=Tau*(n+.16f*Hash(n+level))/16;
                var ray=f.At(Mathf.Cos(a),0,Mathf.Sin(a));
                var across=f.At(-Mathf.Sin(a),0,Mathf.Cos(a));
                var heel=ray*(radius*(.34f+.08f*Hash(n+5)))+Vector3.Up*y;
                var elbow=ray*(radius*.70f)+across*(.09f+.13f*Hash(n+7))+Vector3.Up*(y+.012f);
                var tip=ray*(radius*(.91f+.08f*Hash(n+8)))+Vector3.Up*y;
                p.Ribbon(heel,elbow,across,.012f,.019f,Alpha(slate,.52f),born+.07f,.85f);
                p.Ribbon(elbow,tip,across,.019f,.004f,Alpha(white,.78f),born+.09f,.88f);
                if(n%2==0)
                    p.Tri(elbow-across*.18f,tip+across*.16f,elbow+across*.28f+Vector3.Up*.037f,
                        Alpha(frozen,.23f),born+.11f,.90f);
            }
        }

        // The dramatic towering white column is a hollow shell of separate
        // ridged ribbons. Large vertical negative gaps keep the actor,
        // weapon and enemy outlines visible from the field camera.
        for(int n=0;n<12;n++)
        {
            float a=Tau*n/12;
            Vector3 radial=f.At(Mathf.Cos(a),0,Mathf.Sin(a));
            Vector3 tangent=f.At(-Mathf.Sin(a),0,Mathf.Cos(a));
            float width=.052f+.043f*Hash(n+8);
            var basePoint=radial*(.43f+.14f*Hash(n+3))+Vector3.Up*.10f;
            var lower=radial*(.52f+.11f*Hash(n+2))+tangent*.07f+Vector3.Up*2.05f;
            var middle=radial*(.36f+.10f*Hash(n+4))-tangent*.08f+Vector3.Up*4.35f;
            var top=radial*(.25f+.12f*Hash(n+1))+Vector3.Up*(crown-.03f);
            float born=.045f+.04f*Hash(n+2);
            p.Ribbon(basePoint,lower,tangent,width*.70f,width,Alpha(white,.54f),born,.87f);
            p.Ribbon(lower,middle,tangent,width,width*.73f,Alpha(frozen,.60f),born+.065f,.89f);
            p.Ribbon(middle,top,tangent,width*.73f,.007f,Alpha(white,.74f),born+.13f,.90f);
            if(n%2==0)
            {
                Vector3 crease=radial*.93f+Vector3.Up*(1.8f+.50f*Hash(n+4));
                p.Tri(basePoint+tangent*.13f,crease,middle+tangent*.16f,Alpha(frozen,.18f),born+.025f,.79f);
            }
        }

        // Very fine frozen droplets rise into the mirrored surface; they
        // are not additional projectiles nor a second persistent emitter.
        for(int n=0;n<22;n++)
        {
            float a=n*2.399963f,r=.74f+Hash(n+4)*1.28f;
            var c=Ring(f,a,r,.30f+Hash(n+7)*5.98f);
            var side=f.At(-Mathf.Sin(a),0,Mathf.Cos(a));
            float h=.05f+.115f*Hash(n+3);
            p.Tri(c+Vector3.Up*h,c+side*h*.36f,c-Vector3.Up*h*.76f,Alpha(white,.62f),.16f+Hash(n)*.17f,.95f);
        }
        // Original peak activation had .83 and .90 second visuals.
        // Retain the longer original envelope; no simulation/camera changes.
        Spawn(parent,p,feet,.90f,name:"ZanHakkaBankaiRevealFx");
    }
}
