using Godot;

namespace Adventure;

public partial class Expedition
{
    // Show the actual attack lane on the ground. Secondary arcs jump only to
    // accepted foes and never imply that a blocked or protected foe was hit.
    void ShowFootprint(Area area,Foe primary,float range,HashSet<Foe>? splash)
    {
        if(area is Area.Point or Area.Sweep)return;
        var origin=body.Position;
        var center=primary.A.Pos;
        var delta=center-origin;
        var forward=Flat(delta).Normalized();
        if(forward==Vector3.Zero)forward=Forward;
        var side=forward.Cross(Vector3.Up);
        var mesh=new ImmediateMesh();
        var tone=SpiritTone.Lightened(.3f);
        if(area==Area.Fork)
        {
            Beam(origin,center,tone,.075f);
            if(splash!=null)foreach(var foe in splash)Beam(center,foe.A.Pos,tone,.11f);
            return;
        }
        var material=Glow(tone);
        material.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,material);
        void Segment(Vector3 a,Vector3 b)
        {
            var n=(b-a).Cross(Vector3.Up).Normalized()*.045f;
            mesh.SurfaceAddVertex(a-n);mesh.SurfaceAddVertex(b+n);mesh.SurfaceAddVertex(b-n);
            mesh.SurfaceAddVertex(a-n);mesh.SurfaceAddVertex(a+n);mesh.SurfaceAddVertex(b+n);
        }
        void Arc(Vector3 offset,float size,float angle)
        {
            var last=offset+forward.Rotated(Vector3.Up,-angle)*size;
            for(int n=1;n<=56;n++)
            {
                var point=offset+forward.Rotated(Vector3.Up,angle*(n/28f-1))*size;
                if(point.Length()<=range+.01f && last.Length()<=range+.01f)Segment(last,point);
                last=point;
            }
        }
        switch(area)
        {
            case Area.Line:
                foreach(float sign in new[]{-1f,1f})Segment(side*sign,side*sign+forward*range);
                break;
            case Area.Fan:
                foreach(float sign in new[]{-1f,1f})Segment(Vector3.Zero,forward.Rotated(Vector3.Up,sign*Mathf.Pi/6)*range);
                Arc(Vector3.Zero,range,Mathf.Pi/6);break;
            case Area.Cross:
                float span=Mathf.Sqrt(Mathf.Max(0,range*range-delta.LengthSquared()));
                Segment(-forward*range,forward*range);
                Segment(delta-side*span,delta+side*span);break;
            case Area.Ring:
                Arc(Vector3.Zero,Mathf.Max(.15f,delta.Length()-1.3f),Mathf.Pi);
                Arc(Vector3.Zero,Mathf.Min(range,delta.Length()+1.3f),Mathf.Pi);break;
            case Area.Burst:
                Arc(delta,2.6f,Mathf.Pi);
                // A short inner spark keeps a visible impact even at the edge of reach.
                Segment(delta,delta-forward*.5f);break;
        }
        mesh.SurfaceEnd();
        var fx=new MeshInstance3D{Position=origin+Vector3.Up*.14f,Mesh=mesh,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        worldActors.AddChild(fx);
        var tween=fx.CreateTween();
        tween.TweenInterval(.12f);
        tween.TweenProperty(fx,"transparency",1f,.24f);
        tween.TweenCallback(Callable.From(fx.QueueFree));
    }
}
