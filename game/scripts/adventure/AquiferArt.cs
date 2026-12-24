using Godot;

namespace Adventure;

public partial class Expedition
{
    Node3D? aquiferArt;
    ShaderMaterial? aquiferInk;
    AquiferStage aquiferPainted;

    void ResetAquifer()
    {
        aquiferTrace.Reset();
        if(IsInstanceValid(aquiferArt)&&!aquiferArt!.IsQueuedForDeletion())
        {
            aquiferArt.Hide();aquiferArt.QueueFree();
        }
        aquiferArt=null;aquiferInk=null;
    }

    // One ribbon, plus at most two inlaid plates. No colliders or terrain edits.
    void PaintAquifer()
    {
        if(aquiferPainted==j.Aquifer&&IsInstanceValid(aquiferArt))
        {
            if(j.Aquifer==AquiferStage.Tracing)
                aquiferInk!.SetShaderParameter("front",aquiferTrace.Front/AquiferTrace.Length);
            return;
        }
        ResetAquifer();
        aquiferPainted=j.Aquifer;
        aquiferArt=new Node3D{Name="GlassRiver"};
        worldActors.AddChild(aquiferArt);
        void Inlay(string name,Vector3 point,Mesh mesh,ShaderMaterial ink)
        {
            aquiferArt.AddChild(new MeshInstance3D{Name=name,Mesh=mesh,MaterialOverride=ink,
                Position=point+Vector3.Up*.07f,VisibilityRangeEnd=68,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        void Caption(Vector3 point,string text,Color tint)
        {
            var caption=Actor.Label(aquiferArt,text,1.32f,tint);
            caption.Position+=point;caption.VisibilityRangeBegin=2;caption.VisibilityRangeEnd=28;
            caption.FontSize=29;caption.NoDepthTest=false;
        }
        bool tracing=aquiferPainted==AquiferStage.Tracing;
        // The rendered banks sample the same curve and width used by the live walk.
        var ribbon=new ImmediateMesh();
        ribbon.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
        for(int i=0;i<=128;i++)
        for(int side=0;side<2;side++)
        {
            float t=i/128f,x=t*AquiferTrace.Length;
            ribbon.SurfaceSetUV(new(t,side));
            ribbon.SurfaceAddVertex(new(x,0,AquiferTrace.Bend(x)+(side*2-1)*AquiferTrace.Bank));
        }
        ribbon.SurfaceEnd();
        aquiferInk=new ShaderMaterial{Shader=new Shader{Code="""
            shader_type spatial;
            render_mode unshaded, cull_disabled, depth_draw_never;
            uniform float front;
            void fragment(){
                float bank=abs(UV.y*2.-1.);
                float wet=step(UV.x,front);
                float crest=sin(UV.x*81.-TIME*3.7+1.7*cos(UV.y*11.+TIME));
                float arrow=1.-smoothstep(.035,.085,abs(fract(UV.x*8.+bank*.24)-.5));
                float line=step(.944,bank)+.66*step(.873,bank)*(1.-step(.895,bank));
                float gold=max(1.-step(.019,UV.x),step(.981,UV.x));
                vec3 sand=mix(vec3(.077,.067,.096),vec3(1.,.61,.16),max(gold,line));
                vec3 glass=mix(vec3(.02,.24,.31),vec3(.32,.98,.83),max(line,.43+.25*crest));
                ALBEDO=mix(sand,glass,wet)+vec3(.76,.91,.98)*arrow*(1.-step(.55,bank));
                ALPHA=mix(.53,.93,max(max(wet,gold),max(line,arrow)));
            }
            """}};
        aquiferInk.SetShaderParameter("front",tracing?-1f:1f);
        Inlay("Channel",RiverStart,ribbon,aquiferInk);
        Color brass=new("ffcb78");
        if(tracing)Caption(RiverStart,"◆ Gold lip · Hold Q",brass);
        if(aquiferPainted==AquiferStage.Released)Caption(RiverEnd,"◇ Underground river · E",ChronicleMint);
        if(tracing)return;
        var plate=new PlaneMesh{Size=new(9,9)};
        var seal=new Shader{Code="""
            shader_type spatial;
            render_mode unshaded, cull_disabled, depth_draw_never;
            uniform bool full;
            void fragment(){
                vec2 p=2.*UV-1.;
                float r=length(p);
                if(r>1.)discard;
                float petals=cos(6.*atan(p.y,p.x));
                float bloom=1.-smoothstep(.009,.025,abs(r-(.41+.13*petals)));
                float rim=step(.973,r)+.7*step(.91,r)*(1.-step(.92,r));
                float wave=.5+.5*sin(41.*r-3.*TIME+petals);
                vec3 light=full?vec3(.38,1.,.86):vec3(1.,.71,.29);
                ALBEDO=mix(vec3(.07,.084,.13),light,max(max(rim,bloom),full ? .14+.34*wave : 0.));
                ALPHA=max(max(rim,bloom),full ? .7 : .3);
            }
            """};
        foreach(var site in Springs)
        {
            bool full=site==aquiferPainted;
            if(!full&&aquiferPainted!=AquiferStage.Released)continue;
            var ink=new ShaderMaterial{Shader=seal};
            ink.SetShaderParameter("full",full);
            Inlay(site+"Basin",SpringPoint(site),plate,ink);
            Caption(SpringPoint(site),full?"◆ Spring · Rest here":"◇ Dry basin · E",full?ChronicleMint:brass);
        }
    }
}
