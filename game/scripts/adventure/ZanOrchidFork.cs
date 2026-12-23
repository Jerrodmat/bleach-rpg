using Godot;

namespace Adventure;

internal static partial class ZanInkCinematics
{
    // Original game adaptation of Byakuya's controlled blade fragments.
    // The existing Fork has at most two secondaries. This method merely
    // depicts the already-accepted contacts; no targeting or damage logic.
    internal static void OrchidFork(Node3D parent,Vector3 from,Vector3 aim,Vector3 fallback,
        IReadOnlyList<(Vector3 Feet,float Height,bool Primary)> contacts)
    {
        var center=aim+Vector3.Up*1.36f;
        bool primaryHit=false;
        foreach(var contact in contacts)
        {
            if(!contact.Primary)continue;
            center=contact.Feet+Vector3.Up*contact.Height;
            primaryHit=true;break;
        }
        // Initial cloud leaves the actual caster. Secondary clouds subdivide
        // at the primary as the main cloud nearly arrives (~.19s).
        OrchidPetalStream(parent,from+Vector3.Up*1.12f,center,fallback,true,primaryHit);
        foreach(var contact in contacts)
        {
            if(contact.Primary)continue;
            OrchidPetalStream(parent,center,contact.Feet+Vector3.Up*contact.Height,fallback,false,true);
        }
    }

    static void OrchidPetalStream(Node3D parent,Vector3 start,Vector3 end,Vector3 fallback,bool primary,bool hit)
    {
        var f=Frame.Make(end-start,fallback);
        using var p=new PaintMesh();
        Color rose=new("e78ab1"),white=new("ffe5ec"),rim=new("8a3d70");
        int count=primary?48:28;
        float tail=primary?1.65f:1.05f;
        float spread=primary?.74f:.47f;
        // Shards orbit a staggered moving stream instead of a uniform pink
        // blob or a plain energy beam. Two differently painted metallic
        // facets meet at a raised ridge.
        for(int i=0;i<count;i++)
        {
            float t=(i+.5f)/count;
            float a=i*2.399963f+(primary?0:.8f);
            float r=spread*(.45f+.5f*Hash(i+4))*(.60f+.40f*Mathf.Sin(t*Mathf.Pi));
            var c=f.At(Mathf.Cos(a)*r,Mathf.Sin(a)*r,-tail*(1-t));
            var tangent=(f.Forward*.8f+f.Right*(-Mathf.Sin(a)*.45f)+f.Up*(Mathf.Cos(a)*.45f)).Normalized();
            var side=tangent.Cross(f.Forward).Normalized();
            if(side.LengthSquared()<.01f)side=f.Right;
            float size=.075f+.078f*Hash(i+7);
            Vector3 tip=c+tangent*size*1.55f,heel=c-tangent*size*.86f;
            Vector3 l=c+side*size*.52f,rgt=c-side*size*.52f;
            Vector3 ridge=c+side.Cross(tangent)*size*.19f;
            float born=.01f+.07f*(1-t);
            p.Tri(tip,l,ridge,Alpha(rose,.94f),born,.90f);
            p.Tri(l,heel,ridge,Alpha(rim,.90f),born,.90f);
            p.Tri(tip,ridge,rgt,Alpha(white,.96f),born,.90f);
            p.Tri(ridge,heel,rgt,Alpha(rose,.93f),born,.90f);
        }
        // An actual confirmed recipient gets a compact final cut glint, not
        // an extra impact on an empty aim point or rejected third neighbor.
        if(hit)for(int i=0;i<12;i++)
        {
            float a=Tau*i/12+.25f;
            var outward=f.Right*Mathf.Cos(a)+f.Up*Mathf.Sin(a);
            var side=f.Forward.Cross(outward).Normalized();
            var basePoint=outward*.20f;
            p.Tri(basePoint-side*.018f,outward*(.44f+.13f*Hash(i)),basePoint+side*.018f,
                Alpha(white,.84f),.52f,.97f);
        }
        Spawn(parent,p,end,primary?.48f:.38f,travel:end-start,
            name:primary?"ZanOrchidFork_Primary":"ZanOrchidFork_Branch",delay:primary?0:.19f);
    }
}
