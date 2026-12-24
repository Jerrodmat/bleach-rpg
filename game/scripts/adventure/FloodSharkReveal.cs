using Godot;

namespace Adventure;

public partial class Expedition
{
    // Stop this cosmetic once as soon as another action needs the silhouette.
    // No restart on refit, party snapshot, rejected V or warning recovery.
    bool AllowFloodSharkReveal()=>cinematic && !duel && !inDojo && !Online && !OnlineBusy &&
        !PartyJoined && PartyMembers.Count<=1 && !j.OpeningActive && !Participating &&
        !guard && dodge<=0 && dash<=0 && recovery<=0 && pending==null && life>0 &&
        warningCameraWeight<=.03f && !RaidActive && !WarActive;
}

internal sealed partial class ReleaseRegalia
{
    internal static readonly bool FloodSharkRevealEnabled=OS.GetCmdlineUserArgs().Contains("flood-shark-reveal");
    MeshInstance3D? floodSurf;
    ShaderMaterial? floodPaint;
    internal bool ShowingFloodSharkReveal=>floodSurf!=null;

    internal void BeginFloodSharkReveal()
    {
        if(!FloodSharkRevealEnabled || ending || elapsed!=0 || ShowingFloodSharkReveal ||
            Visual.Race!=5 || Visual.Equipped?.Name!="Flood Shark" ||
            Stage is not (Manifestation.Resurreccion or Manifestation.Segunda))return;
        floodPaint=new ShaderMaterial{Shader=FloodSharkBreakers.Surf};
        floodPaint.SetShaderParameter("high_tide",Peak);
        floodSurf=new MeshInstance3D
        {
            Name="FloodShark_Breakers", Mesh=FloodSharkBreakers.Shape, MaterialOverride=floodPaint,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd=38,
            CustomAabb=new(new(-3.5f,-.5f,-1.5f),new(7,4.5f,3))
        };
        root.AddChild(floodSurf);
        MoveFloodSharkReveal();
    }

    void MoveFloodSharkReveal()
    {
        if(floodSurf==null)return;
        if(ending || !float.IsFinite(elapsed) || elapsed>=.82f || !GodotObject.IsInstanceValid(floodSurf))
        {
            ClearFloodSharkReveal();
            return;
        }
        floodPaint!.SetShaderParameter("age_s",elapsed);
    }

    internal void ClearFloodSharkReveal()
    {
        if(GodotObject.IsInstanceValid(floodSurf))
        {
            floodSurf!.Hide();
            floodSurf.QueueFree();
        }
        floodSurf=null;
        floodPaint=null;
    }
}

// One actor-local batch for both banks, with the open channel down the middle.
// All displacement comes from the owner's reveal clock, even when time stops.
internal static class FloodSharkBreakers
{
    internal static readonly Shader Surf=new(){Code="""
        shader_type spatial;
        render_mode unshaded,cull_disabled,depth_draw_never,shadows_disabled,fog_disabled;
        uniform float age_s=0.;
        uniform bool high_tide=false;
        varying float cover;
        varying float sheen;
        void vertex(){
            float side=sign(VERTEX.x);
            float t=age_s-(side<0. ? .028 : 0.);
            float u=UV.x;
            float row=UV.y;
            float rise=smoothstep(.115,.335,t);
            float ebb=smoothstep(.405,.735,t);
            float grade=high_tide ? 1. : 0.;
            if(row<2.5){
                // Gather low, then unfurl along the curved blade-side stroke.
                float front=t-.142*u-.019*row;
                float first=smoothstep(.018,.11,front);
                float last=1.-smoothstep(.392+.107*u,.575+.122*u,t);
                float fold=smoothstep(.015,.13,t)*(1.-rise);
                float bank=.73-.265*fold;
                float extent=(.31+.69*rise)*(1.-.31*ebb);
                VERTEX.x=side*(bank+(abs(VERTEX.x)-.73)*extent+.095*grade*rise);
                VERTEX.y=.14+(VERTEX.y-.14)*(.085+.915*rise)*(1.+.095*grade)
                    *(1.-.37*ebb)+.22*ebb;
                VERTEX.z=VERTEX.z*(.51+.49*rise)+.16*ebb;
                cover=first*last;
                sheen=1.-smoothstep(.015,.09,abs(u-(t-.10)*3.4));
            }else{
                // Salt spray breaks off the lip once and falls ballistically.
                float f=clamp((t-.235-.095*u)/.46,0.,1.);
                VERTEX.x+=side*(.095*grade+f*UV2.x);
                VERTEX.y=VERTEX.y*(1.+.095*grade)+f*UV2.y-1.86*f*f;
                VERTEX.z+=.21*f*sin(39.*u);
                cover=smoothstep(0.,.16,f)*(1.-smoothstep(.42,1.,f));
                sheen=1.-f;
            }
            // When the chase orbit turns side-on, the two banks would stack
            // across the actor. Clear them without touching the camera.
            float view_axis=abs(normalize(MODELVIEW_MATRIX[2].xyz).z);
            cover*=smoothstep(.22,.77,view_axis);
        }
        void fragment(){
            vec3 ink=mix(COLOR.rgb,vec3(.74,.98,1.),.34*sheen);
            ALBEDO=ink;
            EMISSION=ink*(.12+.32*sheen);
            ALPHA=COLOR.a*cover;
        }
        """};

    // Knots in metres. X is distance from the centreline, W is half-width.
    // A folded primary wave, an outward running toe, then a fine detached lip.
    static readonly Vector4[][] Paths=
    [
        [
            new(.56f,.24f,-.38f,.009f), new(1.03f,.31f,-.22f,.105f),
            new(1.56f,.61f,.05f,.225f), new(1.94f,1.12f,.25f,.283f),
            new(2.02f,1.72f,.41f,.259f), new(1.86f,2.19f,.42f,.196f),
            new(1.48f,2.43f,.30f,.119f), new(1.14f,2.38f,.11f,.067f),
            new(.95f,2.15f,-.16f,.004f)
        ],
        [
            new(.57f,.58f,.29f,.006f), new(.96f,.52f,.08f,.059f),
            new(1.53f,.56f,-.23f,.12f), new(2.09f,.79f,-.42f,.16f),
            new(2.38f,1.14f,-.49f,.11f), new(2.47f,1.56f,-.43f,.054f),
            new(2.39f,1.83f,-.28f,.004f)
        ],
        [
            new(2.19f,1.89f,.21f,.005f), new(2.05f,2.35f,.05f,.058f),
            new(1.71f,2.63f,-.16f,.069f), new(1.28f,2.68f,-.29f,.04f),
            new(.89f,2.55f,-.34f,.024f), new(.67f,2.35f,-.32f,.003f)
        ]
    ];
    static readonly Vector2[] Section=
        [
            new(-1,0),new(-.78f,-.38f),new(-.64f,-.58f),new(-.18f,-.64f),new(.18f,-.61f),new(.38f,-.54f),
            new(.53f,-.43f),new(1,0),new(.53f,.43f),new(.38f,.54f),new(.18f,.61f),new(-.18f,.64f),
            new(-.64f,.58f),new(-.78f,.38f)
        ];
    static readonly Color[] Paint=
        [
            new("e7fffff5"),new("3adfe5eb"),new("133977ee"),new("159fa6bb"),new("034284eb"),new("59e6eacc"),
            new("036da8ad"),new("d2ffffef"),new("036da8ad"),new("59e6eacc"),new("034284eb"),new("159fa6bb"),
            new("133977ee"),new("3adfe5eb")
        ];
    internal static readonly ArrayMesh Shape=Build();

    static Vector4 Sample(Vector4[] path,float at)
    {
        int n=Math.Min((int)at,path.Length-2);
        var a=path[Math.Max(0,n-1)];var b=path[n];var c=path[n+1];var d=path[Math.Min(n+2,path.Length-1)];
        float t=at-n;
        return b+((c-a)+((2*a-5*b+4*c-d)+(3*b-3*c+d-a)*t)*t)*(.5f*t);
    }

    static ArrayMesh Build()
    {
        using var art=new SurfaceTool();
        art.Begin(Mesh.PrimitiveType.Triangles);
        int next=0;
        void Tri(int a,int b,int c){art.AddIndex(a);art.AddIndex(b);art.AddIndex(c);}
        void V(Vector3 p,float u,int row,Color shade,Vector2 spray=default)
        {
            art.SetColor(shade.SrgbToLinear());
            art.SetUV(new(u,row));art.SetUV2(spray);art.AddVertex(p);next++;
        }
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 Point(Vector3 v)=>new(side*v.X,v.Y*(side<0?.895f:1),v.Z*side);
            for(int row=0;row<Paths.Length;row++)
            {
                var path=Paths[row];
                int steps=(path.Length-1)*4;
                for(int j=0;j<=steps;j++)
                {
                    float at=j*.25f,u=j/(float)steps;
                    var p=Sample(path,at);
                    var dir=Sample(path,Math.Min(path.Length-1,at+.015f))-Sample(path,Math.Max(0,at-.015f));
                    var across=new Vector3(-dir.Y,dir.X,0).Normalized();
                    int start=next;
                    for(int k=0;k<Section.Length;k++)
                    {
                        var s=Section[k];
                        // Split a bright vein over the dark waist, then reunite it with the lip.
                        float run=.20f*Mathf.Sin(14*u+row+side*.61f)*(1-s.X*s.X);
                        float scallop=1+.098f*Mathf.Sin(31*u+row)+.053f*Mathf.Sin(67*u+side);
                        var here=new Vector3(p.X,p.Y,p.Z)+p.W*(across*((s.X+run)*scallop)+Vector3.Back*s.Y);
                        var shade=Paint[k].Lerp(Paint[0],row==2?.60f:.36f*u*u*u);
                        V(Point(here),u,row,shade);
                    }
                    if(j==0)continue;
                    for(int k=0;k<Section.Length;k++)
                    {
                        int a=start+k,b=start+(k+1)%Section.Length;
                        Tri(a-Section.Length,b-Section.Length,a);Tri(a,b-Section.Length,b);
                    }
                }
            }
            for(int i=0;i<24;i++)
            {
                float u=(i*13%25)/24f,v=(i*7%23)/22f;
                var p=Sample(Paths[i%3==0?1:0],i%3==0?3.5f+2.35f*v:3.65f+3.7f*v);
                var centre=new Vector3(p.X+.07f+.17f*u,p.Y+.115f*v,p.Z+.17f*Mathf.Sin(i*4.3f));
                var axis=new Vector3(.46f-.98f*v,.84f,.17f);
                float r=.013f+.031f*u;
                int start=next;
                void Drop(Vector3 delta,Color col)=>V(Point(centre+delta*r),u,3,col,
                    new(.62f-.96f*v,1.1f+.92f*u));
                Drop(axis*2.83f,Paint[0]);Drop(-axis*1.8f,Paint[2]);
                Drop(Vector3.Right,Paint[5]);Drop(Vector3.Back,Paint[0]);
                Drop(Vector3.Left,Paint[5]);Drop(Vector3.Forward,Paint[1]);
                for(int k=0;k<4;k++)
                {
                    int a=start+2+k,b=start+2+(k+1)%4;
                    Tri(start,a,b);Tri(start+1,b,a);
                }
            }
        }
        return art.Commit();
    }
}
