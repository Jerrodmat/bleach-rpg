using Godot;

namespace Adventure;

// Original graduation set dressing. The opening uses no gate collider or
// door animation controller; the ordinary realm gateway remains independent.
internal static class OpeningCrossingArt
{
    internal static void Senkaimon(Node3D parent)
    {
        var model=new Node3D{Name="GraduationSenkaimon"};
        parent.AddChild(model);
        var wood=new StandardMaterial3D{AlbedoColor=new("493035"),Roughness=.61f};
        var lacquer=new StandardMaterial3D{AlbedoColor=new("794238"),Roughness=.53f};
        var ink=new StandardMaterial3D{AlbedoColor=new("28303d"),Roughness=.59f};
        var brass=new StandardMaterial3D{AlbedoColor=new("be925c"),Roughness=.42f};
        var paper=new StandardMaterial3D{
            AlbedoColor=new("f8edce"),EmissionEnabled=true,
            Emission=new("f9e0ae"),EmissionEnergyMultiplier=.26f,Roughness=.83f
        };
        static void Box(Node3D owner,string name,Vector3 p,Vector3 size,Material material)
        {
            owner.AddChild(new MeshInstance3D{Name=name,Position=p,
                Mesh=new BoxMesh{Size=size},MaterialOverride=material,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }

        var frame=new Node3D{Name="Frame"};
        model.AddChild(frame);
        foreach(int side in new[]{-1,1})
        {
            string s=side<0?"L":"R";
            Box(frame,"Post"+s,new(side*2.04f,1.76f,0),new(.39f,3.52f,.48f),lacquer);
            Box(frame,"Foot"+s,new(side*2.04f,.22f,0),new(.55f,.44f,.65f),ink);
            Box(frame,"Collar"+s,new(side*2.04f,2.96f,0),new(.44f,.10f,.53f),brass);
            var door=new Node3D{Name=side<0?"LeftShoji":"RightShoji",Position=new(side*1.38f,1.67f,.07f)};
            model.AddChild(door);
            Box(door,"Paper",Vector3.Zero,new(1.38f,3.14f,.11f),paper);
            // Two-sided shōji lattice, a single instanced box mesh per door.
            var bars=new System.Collections.Generic.List<Transform3D>();
            void Bar(Vector3 at,Vector3 size)=>bars.Add(new(Basis.FromScale(size),at));
            foreach(int face in new[]{-1,1})
            {
                float z=face*.07f;
                for(int i=-2;i<=2;i++)
                    Bar(new(i*.308f,0,z),new(i is -2 or 2 ? .086f : .043f,3.14f,.036f));
                for(int i=-4;i<=4;i++)
                    Bar(new(0,i*.372f,z),new(1.38f,i is -4 or 4 ? .089f : .041f,.036f));
            }
            var lattice=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
                Mesh=new BoxMesh{Size=Vector3.One},InstanceCount=bars.Count};
            for(int i=0;i<bars.Count;i++)lattice.SetInstanceTransform(i,bars[i]);
            door.AddChild(new MultiMeshInstance3D{Name="Lattice",Multimesh=lattice,
                MaterialOverride=wood,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        Box(frame,"Threshold",new(0,.045f,0),new(4.53f,.09f,1.06f),ink);
        Box(frame,"Lintel",new(0,3.53f,0),new(4.43f,.36f,.67f),lacquer);
        Box(frame,"Eave",new(0,3.82f,0),new(4.73f,.20f,1.04f),ink);
        Box(frame,"Crown",new(0,3.98f,0),new(4.35f,.12f,.79f),wood);
        Box(frame,"BrassRail",new(0,3.37f,.352f),new(4.03f,.055f,.045f),brass);
        // The central slit remains bright but calm in the daytime Academy.
        // No extra Light3D, no flicker, no collision. Same visual vocabulary
        // as the existing sliding realm Senkaimon.
        model.AddChild(new MeshInstance3D{Name="OpenLight",Position=new(0,1.69f,-.10f),
            Mesh=new QuadMesh{Size=new(1.40f,3.20f)},
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride=new ShaderMaterial{Shader=new Shader{Code="""
                shader_type spatial;
                render_mode unshaded, cull_disabled;
                void fragment(){
                    vec2 p=UV*2.0-1.0;
                    float center=exp(-3.0*abs(p.x));
                    float drift=0.5+0.5*sin(p.y*7.0+TIME*0.55+p.x*2.0);
                    vec3 soft=mix(vec3(0.34,0.72,0.79),vec3(0.92,1.0,0.98),0.55+0.40*center);
                    float rim=0.25*smoothstep(0.68,0.99,abs(p.x));
                    ALBEDO=soft*(0.96+0.04*drift)+vec3(rim*0.35,rim*0.65,rim*0.75);
                    EMISSION=soft*0.32;
                }
                """}}});
    }
}
