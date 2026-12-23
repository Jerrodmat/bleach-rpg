using Godot;

namespace Adventure;

public partial class Expedition
{
    // Original, pose-aligned graphic overlays for the four priority mask releases.
    // Call after school lookup in AbilityEffect. Never alter hit shapes or damage.
    void ArrancarSignatureEffect(string school,int id,Vector3 from,Vector3 to,float radius)
    {
        if(id is not (11 or 12) || school is not ("Blue Prowler" or "Flood Shark" or "Dark Pinion" or "Black Antlers"))return;
        bool finale=id==12;
        var span=to-from;
        var direction=span.LengthSquared()>.01f?span.Normalized():Forward;
        if(direction.LengthSquared()<.01f)direction=Vector3.Forward;
        var cross=direction.Cross(Vector3.Up).Normalized();
        if(cross.LengthSquared()<.01f)cross=Vector3.Right;
        var vertical=cross.Cross(direction).Normalized();
        var core=from+Vector3.Up*1.12f;
        var target=to+Vector3.Up*1.12f;
        float length=Mathf.Max(.3f,span.Length());
        var dark=new Color("09151c");
        var blue=new Color("18bcff");
        var water=new Color("48d8df");
        var green=new Color("4dff9a");
        var white=new Color("eafffd");
        using var st=new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        int tris=0;
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color hue)
        {
            st.SetColor(hue);st.AddVertex(a-from);
            st.SetColor(hue);st.AddVertex(b-from);
            st.SetColor(hue);st.AddVertex(c-from);
            tris++;
        }
        void Strip(Vector3 a,Vector3 b,Vector3 wa,Vector3 wb,Color hue)
        {
            Tri(a-wa,a+wa,b-wb,hue);
            Tri(b-wb,a+wa,b+wb,hue);
        }
        void PulseAt(Vector3 point,float reach,Color hue)
        {
            const int count=16;
            for(int i=0;i<count;i++)
            {
                float a=i*Mathf.Tau/count,b=(i+1)*Mathf.Tau/count;
                var da=cross*Mathf.Cos(a)+vertical*Mathf.Sin(a);
                var db=cross*Mathf.Cos(b)+vertical*Mathf.Sin(b);
                Tri(point+da*reach*.72f,point+db*reach*.72f,point+da*reach,hue);
                Tri(point+db*reach*.72f,point+db*reach,point+da*reach,hue);
            }
        }
        if(school=="Blue Prowler")
        {
            // Five tapering blue claws strike from shoulder height, not a radial seal.
            float reach=finale?Mathf.Clamp(radius,1.8f,5f):Mathf.Clamp(length,1.5f,6f);
            int count=finale?5:3;
            for(int k=0;k<count;k++)
            {
                float off=(k-(count-1)*.5f)*.27f;
                var heel=core+cross*off+vertical*.86f;
                var mid=core+direction*reach*.44f+cross*(off*1.7f+.24f)+vertical*.22f;
                var tip=core+direction*reach+cross*(off*2.4f+.55f)-vertical*.74f;
                Strip(heel,mid,cross*.035f,cross*.14f,dark);
                Strip(mid,tip,cross*.14f,Vector3.Zero,dark);
                Strip(heel,mid,cross*.02f,cross*.083f,blue);
                Strip(mid,tip,cross*.083f,Vector3.Zero,white);
            }
        }
        else if(school=="Flood Shark")
        {
            // Layered crest; a broad water wall for the finale and a narrower
            // travelling wave for the opener. Dark underside makes shape readable.
            float reach=finale?Mathf.Clamp(radius,2.2f,6f):Mathf.Clamp(length,2f,13f);
            float wide=finale?reach*.68f:1.0f;
            var center=core+direction*(finale?reach*.62f:reach);
            for(int k=0;k<10;k++)
            {
                float a=k/10f,b=(k+1)/10f;
                var left=center+cross*((a*2-1)*wide);
                var right=center+cross*((b*2-1)*wide);
                float h=.28f+Mathf.Sin(a*Mathf.Pi)*(finale?2.05f:1.15f);
                float h2=.28f+Mathf.Sin(b*Mathf.Pi)*(finale?2.05f:1.15f);
                Tri(left,right,left+vertical*h,water.Darkened(.45f));
                Tri(right,right+vertical*h2,left+vertical*h,water);
                Strip(left+vertical*h,right+vertical*h2,vertical*.035f,vertical*.035f,white);
                if(k%2==0)Tri(left+vertical*h,left+vertical*h*.7f,left+vertical*(h+.29f)-direction*.26f,white);
            }
        }
        else if(school=="Dark Pinion")
        {
            if(finale)
            {
                // Cero Oscuras: void-colored core and sharp emerald outer light.
                float r=.41f;
                foreach(var n in new[]{cross,vertical})
                {
                    Strip(core,target,n*.16f,n*r,green);
                    Strip(core+Vector3.Up*.015f,target+Vector3.Up*.015f,n*.115f,n*r*.76f,dark);
                }
                PulseAt(target,.92f,green);
            }
            else
            {
                var heel=core-cross*.8f+vertical*.37f;
                var mid=core+cross*.18f+direction*length*.55f+vertical*.1f;
                var tip=target+cross*.72f-vertical*.38f;
                Strip(heel,mid,vertical*.04f,vertical*.23f,dark);
                Strip(mid,tip,vertical*.23f,Vector3.Zero,dark);
                Strip(heel,mid,vertical*.017f,vertical*.08f,green);
                Strip(mid,tip,vertical*.08f,Vector3.Zero,green);
            }
        }
        else
        {
            // Segunda Etapa's lance: an unmistakably narrow two-point shaft,
            // electric fractures and a wider impact ring, not a copy of Cero.
            if(finale)
            {
                var rear=core-direction*.66f;
                foreach(var n in new[]{cross,vertical})
                {
                    Strip(rear,core,n*.02f,n*.10f,green);
                    Strip(core,target-direction*.32f,n*.10f,n*.10f,green);
                    Strip(target-direction*.32f,target,n*.10f,Vector3.Zero,white);
                    Strip(core,target,n*.035f,n*.008f,white);
                }
                for(int k=0;k<6;k++)
                {
                    float u=(k+1)/7f;
                    var a=core.Lerp(target,u);
                    var b=a+cross*((k%2==0?1:-1)*.22f)+vertical*(.10f+.03f*k);
                    Strip(a,b,vertical*.014f,vertical*.014f,green);
                    Strip(b,a+direction*.36f,vertical*.014f,Vector3.Zero,white);
                }
                PulseAt(target,1.25f,green);
            }
            else
            {
                Strip(core+vertical*.3f,target-cross*.46f,vertical*.06f,Vector3.Zero,green);
                Strip(core-vertical*.3f,target+cross*.46f,vertical*.06f,Vector3.Zero,white);
            }
        }
        if(tris==0)return;
        var material=new StandardMaterial3D
        {
            AlbedoColor=Colors.White,
            VertexColorUseAsAlbedo=true,
            VertexColorIsSrgb=true,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled,
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency=BaseMaterial3D.TransparencyEnum.Alpha
        };
        var fx=new MeshInstance3D
        {
            Position=from,Mesh=st.Commit(),MaterialOverride=material,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,ExtraCullMargin=5
        };
        worldActors.AddChild(fx);
        var tween=fx.CreateTween();
        tween.TweenInterval(finale?.12f:.055f);
        tween.TweenProperty(material,"albedo_color",new Color(1,1,1,0),finale?.34f:.22f);
        tween.TweenCallback(Callable.From(fx.QueueFree));
    }
}
