using Godot;

namespace Adventure;

public partial class Expedition
{
    // Only an actual admitted Rime Crown finale in the ordinary local/host
    // resolver. Direct gallery/guest/dojo/practice presentations are untouched.
    bool RimeTargetBurstArtActive(int id,School? school)=>
        ZanInkCinematics.RimeTargetBurstEnabled&&Form==1&&id==12&&Released&&
        school?.Name=="Rime Crown"&&school.Play.AreaFor(id)==Area.Burst&&
        !Guest&&!inDojo&&practice==null;
}

internal static partial class ZanInkCinematics
{
    internal static readonly bool RimeTargetBurstEnabled=OS.GetCmdlineUserArgs().Contains("rime-target-burst-art");
    internal readonly record struct RimeBurstContact(int WorldId,Vector3 Feet,float Height);
    // This is the existing Ice Wave finale's target-burst shape. The dragon
    // remains the ordinary opener. This effect neither finds foes nor hits:
    // the actual resolver supplies only post-defense, accepted recipients.
    internal static void RimeTargetBurst(Node3D parent,Vector3 caster,Vector3 target,float range,bool bankai,
        IReadOnlyList<RimeBurstContact> contacts)
    {
        const float radius=2.6f;
        // Deliberately horizontal slice at the actual primary's feet,
        // not a plane pitched along the shot. The visible footprint is the
        // intersection of the two real three-dimensional spheres at that Y.
        var anchor=target+Vector3.Up*.045f;
        var targetDelta=target-caster;
        Vector3 CastPlane(Vector3 local)=>target+new Vector3(local.X,0,local.Z);
        bool Legal(Vector3 local)
        {
            var p=CastPlane(local)-caster;
            return SchoolPlay.Contains(Area.Burst,new(targetDelta.X,targetDelta.Y,targetDelta.Z),
                new(p.X,p.Y,p.Z),range);
        }
        float castRadius=Mathf.Sqrt(Mathf.Max(0,range*range-targetDelta.Y*targetDelta.Y));
        Vector3 castCenter=new(-targetDelta.X,0,-targetDelta.Z);
        Color frost=new("61c8ee"),white=new("daffff"),deep=new("25496d"),blue=new("378bb9");
        using var field=new PaintMesh();
        Vector3 At(Vector3 center,float a,float r,float y)=>center+new Vector3(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r);
        // Exact footprint: both sampled sides of a boundary are inside BOTH
        // disks. Their chords and quads therefore also stay in the convex
        // legal intersection; no geometric coverage beyond the actual range.
        void Boundary(Vector3 center,float r,float width,Color c,float end)
        {
            if(r<=width)return;
            const int segments=72;
            for(int i=0;i<segments;i++)
            {
                float a=i*Tau/segments,b=(i+1)*Tau/segments;
                Vector3 p=At(center,a,r-width,.018f),q=At(center,a,r+width,.018f),
                    s=At(center,b,r+width,.018f),t=At(center,b,r-width,.018f);
                if(Legal(p)&&Legal(q)&&Legal(s)&&Legal(t))field.Quad(p,q,s,t,c,0,end);
            }
        }
        Boundary(Vector3.Zero,radius-.033f,.018f,Alpha(white,.71f),.70f);
        Boundary(castCenter,castRadius-.033f,.018f,Alpha(frost,.62f),.76f);
        // Separate open, sculpted ice crystals surge outward from the target
        // after the sharp contour. Their full projected extent is checked,
        // not just a representative center. Never a continuous opaque wall.
        int count=bankai?25:17;
        for(int i=0;i<count;i++)
        {
            float a=i*2.399963f,r=(.24f+.64f*Hash(i+3))*radius;
            var center=At(Vector3.Zero,a,r,.025f);
            float width=.055f+.065f*Hash(i+4);
            float height=(bankai?.56f:.36f)+(bankai?.59f:.46f)*Hash(i+7);
            var outward=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var side=outward.Cross(Vector3.Up);
            Vector3 left=center-side*width,right=center+side*width,back=center-outward*width*.72f,
                front=center+outward*width*.72f;
            var ridge=center+Vector3.Up*(height*.48f)+outward*width*.52f;
            var tip=center+Vector3.Up*height+outward*width*.36f;
            if(!Legal(left)||!Legal(right)||!Legal(back)||!Legal(front)||!Legal(ridge)||!Legal(tip))continue;
            float birth=.08f+.17f*(r/radius);
            field.Tri(left,front,ridge,Alpha(blue,.69f),birth,.94f);
            field.Tri(front,right,ridge,Alpha(frost,.57f),birth,.94f);
            field.Tri(left,ridge,tip,Alpha(white,.72f),birth,.94f);
            field.Tri(ridge,right,tip,Alpha(frost,.64f),birth,.94f);
            field.Tri(right,back,tip,Alpha(deep,.45f),birth,.94f);
            field.Tri(back,left,tip,Alpha(blue,.54f),birth,.94f);
            var light0=front.Lerp(ridge,.30f);var light1=ridge.Lerp(tip,.80f);
            field.Tri(light0,light1,ridge,Alpha(white,.84f),birth+.012f,.87f);
        }
        // Each distinct contact center is an exact accepted pre-reaction
        // world snapshot. This separate timing group is NOT the range
        // footprint; it is a short open white/blue fracture at actual hits.
        foreach(var c in contacts)
        {
            Vector3 snap=c.Feet+Vector3.Up*c.Height-anchor;
            for(int i=0;i<(bankai?8:6);i++)
            {
                float a=i*Tau/(bankai?8:6)+.18f;
                var dir=new Vector3(Mathf.Cos(a),Mathf.Sin(a)*.78f,
                    Mathf.Sin(a+.65f)*.49f).Normalized();
                var side=dir.Cross(Vector3.Up).Normalized();
                if(side.LengthSquared()<.001f)side=Vector3.Right;
                float length=(bankai?.51f:.39f)+.13f*Hash(i+5);
                var rim=snap+dir*length;
                field.Tri(snap,rim-side*.025f,rim+side*.025f,Alpha(i%2==0?white:frost,.88f),0,.58f);
                field.Tri(snap,snap+dir*(length*.68f)+side*.035f,rim,Alpha(blue,.64f),0,.58f);
            }
        }
        Spawn(parent,field,anchor,bankai?.88f:.73f,name:"ZanRimeTargetBurst");
    }
}
