using Godot;

namespace Adventure;

public partial class Expedition
{
    static void Prop(Node3D parent, Mesh mesh, Vector3 at, Material material, float tilt=0) =>
        parent.AddChild(new MeshInstance3D { Mesh=mesh, Position=at, MaterialOverride=material, RotationDegrees=new(0,0,tilt) });

    void AcademyYard()
    {
        ShaderMaterial Surface(string color,int kind)
        {
            var surface=new ShaderMaterial { Shader=GD.Load<Shader>("res://shaders/society_finish.gdshader") };
            surface.SetShaderParameter("kind",kind);
            surface.SetShaderParameter("tint",new Color(color));
            return surface;
        }
        var wood=Surface("774233",0);
        var brass=Surface("edaf59",0);
        var straw=Surface("e4ae61",2);
        var trim=new StandardMaterial3D { AlbedoColor=new("292335"), Roughness=.57f };
        var footing=new CylinderMesh { Material=trim,BottomRadius=.35f,TopRadius=.3f,Height=.2f,RadialSegments=8,Rings=0 };
        var shaft=new CylinderMesh { Material=wood,BottomRadius=.125f,TopRadius=.12f,Height=2,RadialSegments=10,Rings=0 };
        var pad=new CylinderMesh { Material=straw,BottomRadius=.238f,TopRadius=.227f,Height=1.23f,RadialSegments=16,Rings=0 };
        var binding=new CylinderMesh { Material=trim,BottomRadius=.246f,TopRadius=.246f,Height=.073f,RadialSegments=16,Rings=0 };
        var oak=new BoxMesh{Material=wood};
        var gilt=new BoxMesh{Material=brass};
        var iron=new BoxMesh{Material=trim};
        var ribbon=world.PlumPanel(1.43f,2.82f,"141932",true,sleeve:true);
        // Batch only the static practice equipment. The cadets still move
        // independently, and everything follows the opening cast's visibility.
        var batches=new Dictionary<Mesh,List<Transform3D>>();
        void Place(Mesh shape,Vector3 at,Basis? basis=null)
        {
            if(!batches.TryGetValue(shape,out var group)) batches[shape]=group=[];
            group.Add(new Transform3D(basis??Basis.Identity,at));
        }
        foreach(int s in new[]{-1,1})
        {
            for(int i=0;i<3;i++)
            {
                var basePoint=new Vector3(6*s,0,-3-3*i);
                Place(footing,basePoint+Vector3.Up*.1f);
                Place(shaft,basePoint+Vector3.Up);
                Place(pad,basePoint+Vector3.Up*1.4f);
                foreach(float y in new[]{.83f,1.01f,1.77f,1.97f}) Place(binding,basePoint+Vector3.Up*y);

                var style=Wardrobe.Starter(1).Forms[1] with { Female=i%2==0, Accent=i%2==0?3:7, Hair=i+(s>0?2:7), Pigment=i };
                var cadet=new Actor(worldActors,1,"",look:style){ Pos=basePoint+Vector3.Right*(-s*1.65f) };
                cadet.Root.Rotation=Vector3.Up*(-s*Mathf.Pi*.5f);
                openingCast.Add(cadet);
            }
            var post=new Vector3(s*6,0,2);
            void Detail(Mesh shape,Vector3 size,float y,float x=0,float roll=0) =>
                Place(shape,post+new Vector3(x,y,0),new Basis(Vector3.Back,roll)*Basis.FromScale(size));
            Detail(oak,new(.18f,4.25f,.18f),2.125f);
            Detail(oak,new(1.86f,.17f,.26f),4.03f);
            Detail(gilt,new(.17f,.36f,.28f),4.08f);
            Detail(iron,new(1.46f,.064f,.25f),1.18f);
            Detail(gilt,new(.193f,.193f,.29f),1.25f,roll:Mathf.Pi/4);
            Detail(oak,new(.111f,.111f,.30f),1.25f,roll:Mathf.Pi/4);
            Detail(gilt,new(.055f,.055f,.31f),1.25f,roll:Mathf.Pi/4);
            for(int end=-1;end<=1;end+=2)
            {
                Detail(gilt,new(.12f,.18f,.27f),4.03f,end*.863f);
                Place(ribbon,post+Vector3.Up*2.59f,new Basis(Vector3.Up,end<0?Mathf.Pi:0));
            }
        }
        foreach(var (shape,transforms) in batches)
        {
            var mesh=new MultiMesh { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
                Mesh=shape, InstanceCount=transforms.Count };
            for(int i=0;i<transforms.Count;i++) mesh.SetInstanceTransform(i,transforms[i]);
            worldActors.AddChild(new MultiMeshInstance3D { Multimesh=mesh, ExtraCullMargin=.23f });
        }
    }

    Node3D keepsakeModel=null!;
    void BuildRelic()
    {
        keepsakeModel = new Node3D();
        relic.AddChild(keepsakeModel);
        var gold=Glow(new Color("ffc865"));
        var light=Glow(cyan);
        var bone=new StandardMaterial3D { AlbedoColor=new("fff8dc") };
        var dark=new StandardMaterial3D { AlbedoColor=new("161930") };
        void Bar(float w,float h,float x,float y,Material mat,float tilt=0) =>
            Prop(keepsakeModel,new BoxMesh { Size=new(w,h,.08f) },new(x,y,0),mat,tilt);
        switch(j.Route)
        {
            case 1:
                Bar(.07f,1,0,.24f,light);
                Bar(.31f,.05f,0,-.26f,gold);
                Bar(.08f,.3f,0,-.43f,dark);
                keepsakeModel.RotationDegrees=new(0,0,32);
                break;
            case 2:
                Bar(.11f,.94f,0,0,light);
                Bar(.67f,.11f,0,.13f,light);
                Bar(.16f,.16f,0,.13f,gold,45);
                break;
            case 3:
                Prop(keepsakeModel,new SphereMesh { Radius=.38f,Height=.86f },default,bone);
                foreach(int s in new[]{-1,1})
                {
                    Prop(keepsakeModel,new BoxMesh { Size=new(.16f,.07f,.1f) },new(.145f*s,.04f,.33f),dark,s*25);
                    Prop(keepsakeModel,new CylinderMesh { BottomRadius=.09f,TopRadius=0,Height=.36f },new(s*.22f,.4f,0),bone,-s*22);
                }
                break;
            case 4:
                for(int i=0;i<11;i++)
                    Bar(.12f,.06f,.31f*Mathf.Sin(i*Mathf.Pi/6),.31f*Mathf.Cos(i*Mathf.Pi/6),gold,-30*i);
                Bar(.14f,.14f,0,-.45f,light,45);
                break;
            case 5:
                Prop(keepsakeModel,new CylinderMesh { TopRadius=.23f,BottomRadius=.025f,Height=.8f },default,bone,-17);
                Bar(.52f,.055f,.07f,.24f,gold,-17);
                break;
        }
    }
}
