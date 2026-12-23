using Godot;

namespace Adventure;

public partial class WorldArt
{
    ShaderMaterial? brothSteam;
    private void ArcadeDisplays(int index,string accent)
    {
        // Keep the sidewalk free. Details under these roofs are part of the
        // one short-range trim batch. Only the two steam wisps use alpha.
        if(index%3==2)
        {
            bool records=ArcadeFacadeArtEnabled&&index==5;
            B(0,2.95f,8.2f,5,.29f,3.4f,Rail);
            LitPanel(0,2.76f,8.36f,4.6f,.094f,2.7f,"ffcf86");
            B(0,.032f,8.17f,3.96f,.04f,2.19f,"af2845");
            for(int side=-1;side<=1;side+=2)
            {
                L(new(side*2.28f,0,9.59f),new(side*2.28f,2.91f,9.59f),.19f,Rail);
                for(int i=0;i<3;i++)
                {
                    float x=side*(2.97f+i*.42f), h=.57f+i*.13f;
                    Detail(x,h*.5f,7.71f,.39f,h,.64f,records?"384157":i==1?Gold:Wood);
                    if(records)
                    {
                        Detail(x,h+.22f,7.71f,.33f,.41f,.27f,i==1?"df795f":"d8c7a4",-.23f);
                        Detail(x,h+.22f,7.87f,.22f,.22f,.024f,Ink,-.23f);
                    }
                    else
                    {
                        Detail(x,h+.13f,7.71f,.044f,.29f,.11f,Ink);
                        Detail(x,h+.29f,7.71f,.12f,.054f,.24f,Ink);
                    }
                }
            }
            return;
        }
        if(index%3==1)
        {
            bool flowers=ArcadeFacadeArtEnabled&&index==4;
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*2.84f;
                L(new(x,.02f,8.36f),new(x,.69f,8.36f),.11f,Ink);
                L(new(x,.69f,8.36f),new(x,.77f,8.36f),1.4f,Wood);
                for(int j=-1;j<=1;j+=2)
                {
                    float seat=x+j*.97f;
                    L(new(seat,.04f,8.36f),new(seat,.45f,8.36f),.11f,Rail);
                    L(new(seat,.45f,8.36f),new(seat,.54f,8.36f),.58f,accent);
                    if(flowers)
                    {
                        float u=x+j*.33f;
                        L(new(u,.77f,8.27f),new(u,.99f,8.27f),.20f,"ae7c66");
                        DetailRod(new(u,.97f,8.27f),new(u+.04f,1.23f,8.31f),.035f,Pine);
                        Detail(u+.04f,1.24f,8.31f,.21f,.15f,.19f,j<0?"f09aaf":"ffdc73",.23f);
                    }
                    else
                    {
                        L(new(x+j*.33f,.77f,8.27f),new(x+j*.33f,.98f,8.27f),.155f,Plaster);
                        Detail(x+j*.33f,.99f,8.27f,.115f,.012f,.115f,Wood);
                    }
                }
            }
            // Chalkboard silhouette with illustrated menu card.
            Detail(3.61f,.67f,9.69f,.82f,1.24f,.09f,Wood,-.18f);
            Detail(3.61f,.72f,9.75f,.71f,1.05f,.06f,Pine,-.18f);
            for(int n=0;n<5;n++)Detail(3.61f,.97f-n*.14f,9.76f+n*.025f,n%2==0?.42f:.26f,.03f,.024f,Plaster);
            return;
        }
        bool bread=ArcadeFacadeArtEnabled&&index==3;
        // Short noren over the entrance and a serving ledge with bowls,
        // seaweed, chopsticks and a pot whose steam curls into the awning.
        for(int n=-3;n<=3;n++)
        {
            Detail(.44f*n,2.33f,7.41f,.418f,.92f,.065f,index==0?accent:"244570");
            Detail(.44f*n,2.07f,7.45f,.42f,.052f,.035f,"ffe5a8");
        }
        for(int side=-1;side<=1;side+=2)
        {
            float x=side*2.98f;
            B(x,.49f,7.53f,2.45f,.97f,.92f,Wood,true);
            B(x,1,7.64f,2.68f,.13f,1.2f,"e7ac62");
            for(int n=-1;n<=1;n++)
            {
                float u=x+n*.78f;
                if(side<0 && n==0)continue;
                if(bread)
                {
                    Detail(u,1.09f,7.76f,.58f,.13f,.53f,"936742");
                    for(int p=-1;p<=1;p++)
                        Detail(u+p*.14f,1.22f,7.76f,.19f,.16f,.27f,"d8a15c",.12f);
                    Detail(u,1.31f,7.73f,.45f,.022f,.03f,"fbdfaa");
                    continue;
                }
                L(new(u,1.06f,7.75f),new(u,1.26f,7.75f),.44f,Plaster);
                L(new(u,1.26f,7.75f),new(u,1.28f,7.75f),.38f,"d79c39");
                Detail(u+.11f,1.32f,7.66f,.106f,.175f,.024f,Pine,-.24f);
                Detail(u-.064f,1.3f,7.82f,.13f,.04f,.13f,Plaster);
                Detail(u-.064f,1.33f,7.82f,.075f,.018f,.075f,Gold);
                for(int j=0;j<2;j++)
                    DetailRod(new(u+.085f,1.26f,7.79f),new(u+.22f+j*.056f,1.66f,7.79f),.022f,Wood);
            }
        }
        if(bread)return; // existing solid counter remains; no ramen steam in the bakery.
        L(new(-2.98f,1.07f,7.7f),new(-2.98f,1.46f,7.7f),.72f,Rail);
        L(new(-2.98f,1.46f,7.7f),new(-2.98f,1.5f,7.7f),.79f,"b9cccf");
        brothSteam??=new ShaderMaterial{Shader=new Shader{Code="""
            shader_type spatial;
            render_mode unshaded, cull_disabled, depth_draw_never;
            void fragment(){
                float h=1.-UV.y;
                float bend=.105*sin(h*8.-TIME*2.9)+.067*sin(h*14.+TIME*2.);
                float plume=exp(-pow(abs(UV.x-.5-bend)/(.085+h*.165),2.));
                ALBEDO=vec3(1.,.96,.85);
                ALPHA=plume*.43*smoothstep(0.,.13,h)*(1.-smoothstep(.23,1.,h))*(.79+.21*sin(h*17.-TIME*4.));
            }
            """}};
        _solid.AddChild(new MeshInstance3D{
            Transform=new Transform3D(_district,_district*new Vector3(lotX-2.98f,2.17f,lotZ+7.7f)),
            Mesh=new QuadMesh{Size=new(1.3f,1.37f),Material=brothSteam},
            VisibilityRangeEnd=36,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        });
    }
}
