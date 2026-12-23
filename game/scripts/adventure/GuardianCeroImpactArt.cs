using Godot;

namespace Adventure;

public partial class Expedition
{
    // One brief, committed Choir Cero presentation. The real hit remains
    // GuardianThreat/GuardianAttack.Hits; this never creates physics shapes.
    // Unlike generic Beam(BoxMesh), the outer graphic reaches both sides of
    // the authoritative lane and stays fixed while it fades.
    readonly Shader choirCeroImpactShader=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_draw_never;
        uniform float phase=0.;
        void fragment(){
            float fade=1.-smoothstep(.12,1.,phase);
            ALBEDO=COLOR.rgb;
            EMISSION=COLOR.rgb*.16*fade;
            ALPHA=COLOR.a*fade;
        }
        """};

    void GuardianCeroImpact(Foe f)
    {
        var attack=f.AttackPlan;
        float w=attack.Width,d=attack.Depth;
        using var st=new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint)
        {
            st.SetColor(tint);
            st.AddVertex(a);st.AddVertex(b);st.AddVertex(c);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 e,Color tint)
        {
            Tri(a,b,c,tint);Tri(a,c,e,tint);
        }
        Vector3 P(float x,float y,float z)=>new(x*w,y,z*d);
        var ink=new Color(.095f,.035f,.08f,.32f);
        var shadow=new Color(.22f,.07f,.09f,.20f);
        var amber=new Color(1f,.52f,.11f,.70f);
        var gold=new Color(1f,.78f,.32f,.88f);
        var ivory=new Color(1f,.94f,.66f,.92f);

        // Exact lane footprint at the release mark, not a second warning:
        // thin fixed rails make the hit width readable even beside the core.
        Quad(P(-1,.11f,-1),P(1,.11f,-1),P(1,.11f,1),P(-1,.11f,1),shadow);
        foreach(int side in new[]{-1,1})
        {
            Quad(P(side*.952f,.14f,-1),P(side,.14f,-1),P(side,.14f,1),P(side*.952f,.14f,1),gold);
            Quad(P(side*.69f,.12f,-1),P(side*.75f,.12f,-1),P(side*.75f,.12f,1),
                P(side*.69f,.12f,1),amber);
            foreach(int end in new[]{-1,1})
            {
                Quad(P(side*.58f,.14f,end*.968f),P(side,.14f,end*.968f),
                    P(side,.14f,end),P(side*.58f,.14f,end),gold);
            }
        }

        // Broad flat-bottomed pressure envelope: x never exceeds the actual
        // lane, z never extends past its committed start/end. Low alpha at
        // the outside leaves the player and counterplay ground visible.
        Vector2[] envelope=[
            new(-1,.30f),new(-.66f,.85f),new(0,1.63f),new(.66f,.85f),
            new(1,.30f),new(.61f,.17f),new(0,.13f),new(-.61f,.17f)
        ];
        for(int i=0;i<envelope.Length;i++)
        {
            int j=(i+1)%envelope.Length;
            var a=envelope[i];var b=envelope[j];
            Color tint=i is 0 or 3?new Color(.91f,.37f,.10f,.37f):ink;
            Quad(P(a.X,a.Y,-1),P(b.X,b.Y,-1),P(b.X,b.Y,1),P(a.X,a.Y,1),tint);
        }

        // A solid-looking hot central shaft and quieter dark bevels. The
        // larger pressure envelope, not the light shaft, is the danger width.
        const int sides=8;
        Vector2 Core(int i)
        {
            float a=i*Mathf.Tau/sides;
            return new Vector2(Mathf.Cos(a)*.27f,.91f+Mathf.Sin(a)*.33f);
        }
        for(int i=0;i<sides;i++)
        {
            var a=Core(i);var b=Core((i+1)%sides);
            Color tint=i is 1 or 2?ivory:i is 0 or 3?gold:amber;
            Quad(P(a.X,a.Y,-1),P(b.X,b.Y,-1),P(b.X,b.Y,1),P(a.X,a.Y,1),tint);
            foreach(int end in new[]{-1,1})
                Tri(P(0,.91f,end),P(a.X,a.Y,end),P(b.X,b.Y,end),tint);
        }
        // Two quiet, elongated inner light folds connect core with envelope.
        foreach(int side in new[]{-1,1})
        {
            Quad(P(side*.32f,.68f,-1),P(side*.42f,.57f,-.96f),
                P(side*.61f,.39f,.94f),P(side*.56f,.42f,1),amber);
            Quad(P(side*.69f,.28f,-1),P(side*.72f,.24f,-1),
                P(side*.86f,.23f,1),P(side*.83f,.27f,1),gold);
        }
        var material=new ShaderMaterial{Shader=choirCeroImpactShader};
        material.SetShaderParameter("phase",0f);
        var fx=new MeshInstance3D
        {
            Name="Guardian_CeroCommittedImpact",Mesh=st.Commit(),
            Position=f.Mark,Rotation=Vector3.Up*Facing(f.StrikeAxis),
            MaterialOverride=material,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        };
        worldActors.AddChild(fx);
        // Same .18 second presentation as the old Beam; no extra live hit
        // window or moving lane. Parent scope also cleans up on realm change.
        var tween=fx.CreateTween();
        tween.TweenProperty(material,"shader_parameter/phase",1f,.18f)
            .SetTrans(Tween.TransitionType.Linear);
        tween.TweenCallback(Callable.From(fx.QueueFree));
    }
}
