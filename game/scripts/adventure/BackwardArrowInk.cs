using Godot;

namespace Adventure;

public partial class Expedition
{
    // The existing first southern viaduct pier is centred at (48,0,24).
    // Two batched ink surfaces plus a caption. No added collision, lights,
    // train transforms, player movement or streaming ownership.
    void BuildArrowInk()
    {
        BackwardArrowTrial.Enabled=OS.GetCmdlineUserArgs().Contains("backward-arrow");
        arrowTrial=null;arrowPaint=null;
        if(!BackwardArrowTrial.Enabled||j.Realm!=0)return;
        var root=new Node3D{Name="BackwardArrowPaint",Position=ArrowPrint,Visible=false};
        worldActors.AddChild(root);
        arrowPaint=root;
        arrowLegend=Actor.Label(root,"",3.2f,new Color("ffeac2"));
        arrowLegend.Position+=Vector3.Back*1.82f;
        arrowLegend.VisibilityRangeBegin=0;
        arrowLegend.VisibilityRangeEnd=27;
        arrowLegend.PixelSize=.0046f;
        var material=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled};
        var mesh=new ImmediateMesh();
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,material);
        void Dot(Vector3 point,Color color){mesh.SurfaceSetColor(color);mesh.SurfaceAddVertex(point);}
        void Stroke(Vector3 a,Vector3 b,Vector3 width,Color color)
        {
            Dot(a-width,color);Dot(a+width,color);Dot(b+width*.63f,color);
            Dot(a-width,color);Dot(b+width*.63f,color);Dot(b-width*.64f,color);
        }
        MeshInstance3D Finish(string name)
        {
            mesh.SurfaceEnd();
            var layer=new MeshInstance3D{Name=name,Mesh=mesh,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            root.AddChild(layer);return layer;
        }
        // The cut end leaves just enough space for a vermilion thumbprint.
        var paper=new Color("ffe6ac");
        var seal=new Color("ec7150");
        Stroke(new(-1,2.3f,2.153f),new(1,2.3f,2.153f),Vector3.Up*.47f,new Color("26384e"));
        Stroke(new(.4f,2.3f,2.14f),new(-.82f,2.3f,2.14f),Vector3.Up*.07f,paper);
        for(int side=-1;side<=1;side+=2)
            Stroke(new(-.83f,2.3f,2.136f),new(-.43f,2.3f+side*.24f,2.136f),Vector3.Up*.065f,paper);
        Vector3 Print(float angle,float r)=>new(.69f+MathF.Cos(angle)*r,2.3f+MathF.Sin(angle)*r*1.4f,2.14f);
        for(int ring=1;ring<=3;ring++)for(int i=0;i<25;i++)
        {
            float a=.24f*i+.43f*ring,r=.043f*ring;
            Dot(Print(a,r),seal);Dot(Print(a+.24f,r),seal);Dot(Print(a,r+.022f),seal);
            Dot(Print(a,r+.022f),seal);Dot(Print(a+.24f,r),seal);Dot(Print(a+.24f,r+.022f),seal);
        }
        // Frame the actual start without hiding the existing pavement.
        foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
        {
            var p=new Vector3(x*1.15f,.044f,z*1.05f);
            Stroke(p,p-Vector3.Right*x*.58f,Vector3.Back*.043f,seal);
            Stroke(p,p-Vector3.Back*z*.51f,Vector3.Right*.043f,seal);
        }
        arrowSign=Finish("ArrowThumbprint");
        mesh=new ImmediateMesh();
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,material);
        var end=ArrowStreet-ArrowPrint+Vector3.Up*.048f;
        for(int i=0;i<4;i++)
        {
            var tip=end+Vector3.Back*(i*2.64f);
            Stroke(tip+Vector3.Back*2.15f,tip,Vector3.Right*.057f,paper);
            for(int side=-1;side<=1;side+=2)
                Stroke(tip,tip+new Vector3(side*.54f,0,.49f),Vector3.Right*.13f,paper);
        }
        Stroke(end-Vector3.Right*1.15f,end+Vector3.Right*1.15f,Vector3.Back*.08f,seal);
        arrowRoute=Finish("StreetChalk");
    }
}
