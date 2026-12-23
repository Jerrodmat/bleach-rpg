using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    ShaderMaterial? mawMaskGlow;
    MeshInstance3D? mawMaskOverlay;

    // The existing colossal mask is the arena landmark. A single hovering
    // fault-line overlay awakens when its last guard stands, then fades when
    // the scout's moon shard is released. No collision, no extra terrain.
    readonly Shader mawMaskShader=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_draw_never;
        uniform float state=0.0;
        void fragment(){
            vec3 ember=mix(vec3(.92,.18,.06),vec3(1.,.64,.24),.44+.17*sin(TIME*2.6));
            ALBEDO=mix(ember,vec3(.26,.10,.14),step(1.5,state));
            EMISSION=ember*.13;
            ALPHA=state<.5?.33:state<1.5?.90:.0;
        }
        """};
    void BuildMawBasinArt()
    {
        mawMaskOverlay=null;mawMaskGlow=null;
        if(j.Realm!=2)return;
        using var st=new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        void Tri(Vector3 a,Vector3 b,Vector3 c){st.AddVertex(a);st.AddVertex(b);st.AddVertex(c);}
        void Stroke(Vector3 a,Vector3 b,float width)
        {
            var side=Vector3.Forward.Cross(b-a).Normalized()*width;
            Tri(a-side,a+side,b+side);
            Tri(a-side,b+side,b-side);
        }
        // Mirror the actual HuecoDistricts mask slit, leaving its face and
        // approach clear. Fine fracture lines reach from eyes toward jaw.
        foreach(int sign in new[]{-1,1})
        {
            var root=new Vector3(sign*5.3f,15.97f,11.05f);
            var tip=root+new Vector3(sign*2.9f,1.05f,0);
            Stroke(root+new Vector3(-sign*2.9f,-1.05f,0),tip,.16f);
            var p=root+new Vector3(sign*.4f,-.4f,.1f);
            for(int n=0;n<6;n++)
            {
                var q=p+new Vector3(sign*(n%2==0?.54f:-.21f),-1.04f,-.02f);
                Stroke(p,q,.075f+.015f*(5-n));
                if(n%2==0)Stroke(q,q+new Vector3(sign*1.1f,-.42f,0),.032f);
                p=q;
            }
        }
        mawMaskGlow=new ShaderMaterial{Shader=mawMaskShader};
        mawMaskOverlay=new MeshInstance3D{Name="MawMask_PressureFractures",Mesh=st.Commit(),
            MaterialOverride=mawMaskGlow,Position=Center(District.Danger),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=85};
        worldActors.AddChild(mawMaskOverlay);
    }

    void TickMawBasinArt()
    {
        if(mawMaskGlow==null||!GodotObject.IsInstanceValid(mawMaskOverlay))return;
        float state=Calm?2:hunter.Hp>0&&flanker.Hp>0?0:1;
        mawMaskGlow.SetShaderParameter("state",state);
    }

    readonly Shader mawGroundShader=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_draw_never;
        uniform int kind;
        uniform float outer=10.5;
        uniform float inner=3.2;
        uniform float half_cut=1.45;
        uniform float progress=0.;
        uniform bool impact=false;
        uniform float fade=1.;
        varying vec2 p;
        void vertex(){p=VERTEX.xz;}
        void fragment(){
            float radius=length(p);
            float cut=min(abs(p.x+p.y),abs(p.x-p.y))*.70710678;
            float d=kind==1?max(radius-outer,inner-radius):max(radius-outer,cut-half_cut);
            if(d>0.)discard;
            float edge=smoothstep(-.19,-.022,d);
            float front=kind==1?abs(radius-mix(inner,outer,progress)):abs(cut-half_cut*progress);
            float sweep=1.-smoothstep(.035,.20,front);
            float final_band=smoothstep(-.3,-.04,d)*smoothstep(.83,1.,progress);
            vec3 flame=mix(vec3(.66,.035,.018),vec3(1.,.48,.10),edge);
            flame=mix(flame,vec3(1.,.91,.70),max(sweep*.48,final_band));
            float grains=pow(.5+.5*sin((p.x+p.y)*11.-TIME*5.),8.);
            ALBEDO=flame;
            EMISSION=flame*(impact?.19:.08);
            ALPHA=(impact?(.43+.42*edge):(.21+.19*progress+.50*edge+.13*sweep+.06*grains))*fade;
        }
        """};
    MeshInstance3D MawGround(MawPattern move,Vector3 site,bool impact)
    {
        var mat=new ShaderMaterial{Shader=mawGroundShader};
        mat.SetShaderParameter("kind",(int)move);
        mat.SetShaderParameter("outer",MawBasinProgress.Radius);
        mat.SetShaderParameter("inner",MawBasinProgress.Inner);
        mat.SetShaderParameter("half_cut",MawBasinProgress.HalfCut);
        mat.SetShaderParameter("progress",impact?1f:0f);
        mat.SetShaderParameter("impact",impact);
        mat.SetShaderParameter("fade",1f);
        var mark=new MeshInstance3D{
            Name=impact?"MawBasin_ImpactFloor":move==MawPattern.Teeth?"MawBasin_TeethWarning":"MawBasin_CrossWarning",
            Mesh=new PlaneMesh{Size=Vector2.One*MawBasinProgress.Radius*2},
            Position=site+Vector3.Up*.155f,MaterialOverride=mat,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        };
        worldActors.AddChild(mark);
        if(impact)
        {
            var t=mark.CreateTween();
            // Headless ShaderMaterial need not expose dynamically reflected
            // uniforms as tweenable properties. Use the same typed setter as AQInk.
            t.TweenMethod(Callable.From<float>(v=>mat.SetShaderParameter("fade",v)),1f,0f,.42f);
            t.TweenCallback(Callable.From(mark.QueueFree));
        }
        return mark;
    }

    void MawStrikeArt(MawPattern move,Vector3 site)
    {
        MawGround(move,site,true);
        using var art=new AQInk.Drawing(Vector3.Forward,camera.GlobalTransform.Basis.Z);
        var dark=new Color("28131e");var bone=new Color("ffe3be");var flame=new Color("ed5d32");
        if(move==MawPattern.Teeth)
        {
            // The mask's teeth rise from the annulus, not its two refuge
            // regions. Their ribs curve toward the center but stop inside it.
            for(int i=0;i<16;i++)
            {
                float angle=i*Mathf.Tau/16;
                var axis=Vector3.Forward.Rotated(Vector3.Up,angle);var side=axis.Cross(Vector3.Up);
                float radial=6.1f+1.18f*(i%2);
                var basePoint=axis*radial+Vector3.Up*.12f;
                var bend=axis*(radial-.30f)+Vector3.Up*(i%2==0?1.9f:1.25f);
                var tip=axis*(radial-1.12f)+Vector3.Up*(i%2==0?3.4f:2.4f);
                art.Tri(basePoint-side*.52f,basePoint+side*.52f,tip,AQInk.Alpha(dark,.84f),-.04f,.66f);
                art.Quad(basePoint-side*.39f,basePoint+side*.39f,bend+side*.22f,bend-side*.22f,bone,-.04f,.64f);
                art.Tri(bend-side*.22f,bend+side*.22f,tip,bone,-.04f,.64f);
                art.Tri(basePoint-side*.34f,bend-side*.21f,tip,flame,-.04f,.49f);
            }
        }
        else
        {
            // Bone Jackal's two intersecting pale slashes fill the marked
            // diagonals, leaving visible safe islands between them.
            for(int i=0;i<2;i++)
            {
                var axis=Vector3.Forward.Rotated(Vector3.Up,Mathf.Pi/4+i*Mathf.Pi/2);
                var side=axis.Cross(Vector3.Up);
                for(int k=0;k<12;k++)
                {
                    var a=axis*(-9.6f+19.2f*k/12);
                    var b=axis*(-9.6f+19.2f*(k+1)/12);
                    float h=.8f+1.45f*Mathf.Sin((k+.5f)*Mathf.Pi/12);
                    art.Quad(a-side*1.31f+Vector3.Up*.18f,a+side*1.31f+Vector3.Up*.18f,
                        b+side*1.31f+Vector3.Up*.18f,b-side*1.31f+Vector3.Up*.18f,AQInk.Alpha(flame,.65f),-.04f,.53f);
                    art.Tri(a-side*.51f+Vector3.Up*.28f,b+side*.51f+Vector3.Up*.28f,
                        (a+b)*.5f+Vector3.Up*h,bone,-.04f,.62f);
                    art.Tri(a+side*.51f+Vector3.Up*.26f,b-side*.51f+Vector3.Up*.26f,
                        (a+b)*.5f+Vector3.Up*h,AQInk.Alpha(dark,.75f),-.04f,.59f);
                }
            }
        }
        art.Play(worldActors,move==MawPattern.Teeth?"MawBasin_RisingTeeth":"MawBasin_BoneCross",
            site,Vector3.Zero,Vector3.Zero,.58f);
        audio.Play(move==MawPattern.Teeth?AnimeSfxKind.BeamRoar:AnimeSfxKind.SwordSlash,.69f,-7);
    }
}
