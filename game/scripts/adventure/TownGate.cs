using Godot;

namespace Adventure;

public partial class WorldArt
{
    Node3D? doorLight;
    void SlideDoors(Vector3 listener,bool unlocked)
    {
        if(doorLight==null)return;
        float near=Mathf.Clamp(1-listener.DistanceTo(doorLight.Position)/9,0,1);
        float opening=unlocked?.11f+.86f*near:0;
        for(int i=0;i<2;i++){
            var door=doorLight.GetChild<Node3D>(i);
            door.Position=new((i==0?-1:1)*(.84f+opening),1.68f,.09f);
        }
    }

    internal void BuildGarganta(Vector3 at)
    {
        // A tear in the night sky. The split breathes between jagged white edges.
        var rift=new MeshInstance3D{
            Name="Garganta",Position=at+Vector3.Up*1.89f,
            Mesh=new QuadMesh{Size=new(6.2f,4.3f)},
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride=new ShaderMaterial { Shader=new Shader { Code="""
                shader_type spatial;
                render_mode unshaded, cull_disabled;
                uniform bool hueco_bone_portal = false;
                void fragment(){
                    vec2 p=UV*2.0-1.0;
                    float tooth=floor(p.x*7.0+step(0.0,p.y)*0.5);
                    float cut=fract(sin(tooth*28.2+sign(p.y))*429.1);
                    float edge=(0.74+0.041*sin(TIME*1.7)-0.14*cut)*(1.0-p.x*p.x);
                    float gap=edge-abs(p.y+0.048*sin(p.x*5.0+TIME));
                    if(hueco_bone_portal){
                        // An irregular ink tear, not a beveled blue diamond.
                        // Keep the exact old quad and label; no extra screen
                        // effect, particles or collision surface.
                        float taper=max(0.,1.-pow(abs(p.x),1.68));
                        float stitch=floor(p.x*12.0+step(0.,p.y)*.5);
                        float jag=fract(sin(stitch*33.7+sign(p.y)*16.9)*631.7);
                        float bend=.07*sin(p.x*7.+.45*sin(TIME*.8))+.035*p.x;
                        float split=(.66+.035*sin(TIME*1.35)-.16*jag+
                            .035*sin(p.x*46.+sign(p.y)*2.8))*taper;
                        float tear=split-abs(p.y+bend);
                        if(tear<-.125 || abs(p.x)>.995)discard;
                        float lip=1.-smoothstep(.014,.064,abs(tear+.009));
                        float halo=exp(-28.*abs(tear));
                        float pull=sin(17.*p.x-11.*abs(p.y+bend)+TIME*.42+sin(p.x*8.)*.7);
                        float strata=smoothstep(.89,.98,pull)*(1.-smoothstep(.16,.48,tear));
                        vec3 ivory=vec3(.91,.87,.78);
                        vec3 violet=vec3(.16,.095,.17);
                        vec3 abyss=vec3(.004,.003,.008)+violet*(.18*strata+.19*halo);
                        ALBEDO=mix(abyss,ivory,lip*.87)+ivory*halo*.105;
                        ALPHA=tear<0.?min(.91,.75*exp(tear*22.)):1.;
                    }else{
                        if(gap < -0.11) discard;
                        vec3 rim=vec3(0.59,0.88,1.0);
                        ALBEDO=gap<0.025?rim:vec3(0.003,0.002,0.011)+rim*0.17*exp(-14.0*gap);
                        ALPHA=gap<0.0?0.46*exp(gap*26.0):1.0;
                    }
                }
                """ }}
        };
        ((ShaderMaterial)rift.MaterialOverride!).SetShaderParameter("hueco_bone_portal",HuecoBoneArt);
        AddChild(rift);
        Actor.Label(rift,"◇   Garganta",2.48f,new(HuecoBoneArt?"dedbd2":"b1dcff")).VisibilityRangeEnd=29;
    }

    internal void BuildSenkaimon(Vector3 at)
    {
        // Two lattice doors slide into the surrounding timber frame as the player approaches.
        doorLight=new Node3D{Position=at,Name="Senkaimon"};
        AddChild(doorLight);
        var wood=new StandardMaterial3D{AlbedoColor=new("433437")};
        var paper=new StandardMaterial3D{AlbedoColor=new("fff3d6"),EmissionEnabled=true,
            Emission=new("ffe6af"),EmissionEnergyMultiplier=.32f};
        void Part(Node3D parent,Vector3 offset,Vector3 size,Material finish){
            parent.AddChild(new MeshInstance3D{Position=offset,Mesh=new BoxMesh{Size=size,Material=finish}});
        }
        for(int s=-1;s<=1;s+=2){
            var door=new Node3D{Position=new(s*.84f,1.68f,.09f)};
            doorLight.AddChild(door);
            Part(door,Vector3.Zero,new(1.66f,3.24f,.12f),paper);
            for(int i=-2;i<=2;i++)Part(door,new(i*.404f,0,.081f),new(.055f,3.25f,.08f),wood);
            for(int i=-4;i<=4;i++)Part(door,new(0,i*.39f,.081f),new(1.66f,.045f,.08f),wood);
            Part(door,new(0,-1.32f,.093f),new(1.66f,.61f,.08f),wood);
            Box(at.X+s*1.91f,1.86f,at.Z,.45f,3.72f,.52f,"65382e");
            Box(at.X+s*1.91f,.37f,at.Z,.55f,.74f,.66f,Ink);
            for(int j=0;j<3;j++)Box(at.X+s*1.91f,.79f+j*1.24f,at.Z,.5f,.09f,.58f,Gold);
        }
        Box(at.X,.06f,at.Z,4.75f,.12f,1.28f,Tile);
        Box(at.X,3.52f,at.Z,4.66f,.36f,.75f,Wood);
        Box(at.X,3.82f,at.Z,5.16f,.21f,1.12f,Ink);
        Box(at.X,4.01f,at.Z,4.79f,.18f,.92f,Tile);
        Collider(at+Vector3.Up*1.92f,new(4.24f,3.84f,.38f));
        Flush();
        var glow=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor=new("bcfffb"),EmissionEnabled=true,Emission=new("89f9eb"),EmissionEnergyMultiplier=2};
        Part(doorLight,new(0,1.68f,-.04f),new(3.44f,3.25f,.07f),glow);
        Actor.Label(doorLight,"◇   Senkaimon",4.5f,new("aaefe5")).VisibilityRangeEnd=29;
    }
}
