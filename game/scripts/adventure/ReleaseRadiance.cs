using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    static WeakReference<ArrayMesh>? shared;

    MeshInstance3D Radiance()
    {
        if(shared==null || !shared.TryGetTarget(out var mesh) || !GodotObject.IsInstanceValid(mesh))
        {
            using var st=new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            int at=0;
            void Layer(int group,int count,int steps=1)
            {
                for(int n=0;n<count;n++)
                for(int i=0;i<=steps;i++)
                {
                    for(int s=0;s<=1;s++)
                    {
                        st.SetUV(new(s,i/(float)steps));
                        st.SetUV2(new(group,n));
                        st.AddVertex(new(s,i/(float)steps,0));
                    }
                    if(i>0)
                    {
                        st.AddIndex(at-2);st.AddIndex(at-1);st.AddIndex(at);
                        st.AddIndex(at);st.AddIndex(at-1);st.AddIndex(at+1);
                    }
                    at+=2;
                }
            }
            Layer(0,18);    // broken shafts
            Layer(1,84);    // outward streaks
            Layer(2,68);    // drifting fragments
            Layer(3,3,62);  // spirals
            Layer(4,2);     // ground seals
            Layer(5,12);    // star points
            Layer(6,2);     // backlight
            st.SetMaterial(new ShaderMaterial{Shader=GD.Load<Shader>("res://shaders/release.gdshader")});
            mesh=st.Commit();
            shared=new(mesh);
        }
        var fx=new MeshInstance3D
        {
            Mesh=mesh,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb=new Aabb(new(-6,-1,-6),new(12,12,12)),VisibilityRangeEnd=38
        };
        fx.SetInstanceShaderParameter("tint",tone);
        fx.SetInstanceShaderParameter("race",Visual.Race);
        fx.SetInstanceShaderParameter("motif",(int)Visual.Theme);
        fx.SetInstanceShaderParameter("pattern",(int)Visual.Pattern);
        if(Visual.Light is {} art)
        {
            fx.SetInstanceShaderParameter("path_id",(int)art.Path);
            fx.SetInstanceShaderParameter("border_id",(int)art.Border);
            fx.SetInstanceShaderParameter("mote_id",(int)art.Shape);
            fx.SetInstanceShaderParameter("flight_id",(int)art.Flight);
        }
        return fx;
    }
}
