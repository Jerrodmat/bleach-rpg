using Godot;

namespace Adventure;

public partial class WorldArt
{
    ShaderMaterial? huecoBoneStone;
    // One cached finish for the existing plaster, cylinder and crystal
    // MultiMeshes. No texture fetches, extra draw passes or collider changes.
    private Material HuecoBoneStone()=>huecoBoneStone??=new ShaderMaterial{Shader=new Shader{Code="""
        shader_type spatial;
        render_mode specular_disabled;
        varying vec3 world;
        varying vec3 world_normal;
        void vertex(){
            world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
            world_normal=normalize(MODEL_NORMAL_MATRIX*NORMAL);
        }
        void fragment(){
            vec3 base=COLOR.rgb;
            float lum=dot(base,vec3(.2126,.7152,.0722));
            float pale=smoothstep(.20,.66,lum);
            vec3 n=normalize(world_normal);
            float lit=smoothstep(-.46,.58,dot(n,normalize(vec3(.005,.32,-1.))));
            float field=sin(world.x*.39+world.z*.21+sin(world.y*.48));
            float ash=sin(world.y*.76+sin(world.x*.59+world.z*.34)*.73);
            float runoff=smoothstep(.68,.94,sin(world.x*1.21+world.z*.64+.35*sin(world.y*.21)));
            float wall=1.-smoothstep(.43,.90,abs(n.y));
            float texture_fade=1.-smoothstep(.28,1.65,length(fwidth(world)));
            float weather=texture_fade*(.055*field+.052*ash-.085*runoff*wall);
            // Preserve existing vertex-color shadows and dark recesses.
            // Slightly deeper facets on the white bone/plaster establish
            // readable against-light silhouette without blue emission.
            ALBEDO=base*(1.+pale*(-.13+.15*lit+weather));
            ROUGHNESS=.95;
        }
        """}};
}
