using Godot;

namespace Adventure;

// The caller steers Root. All art is local, with the nose pointing down -Z.
// Five fixed surfaces per creature. Only the body and four hinges move.
internal sealed class TrailSpirit
{
    public Node3D Root { get; } = new();
    public int Id => realm+1;
    readonly MeshInstance3D body;
    readonly MeshInstance3D[] wings=new MeshInstance3D[2], tips=new MeshInstance3D[2];
    readonly int realm;

    public TrailSpirit(Node3D parent,int realm)
    {
        this.realm=realm;
        parent.AddChild(Root);
        var ink=new StandardMaterial3D {
            VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled,
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        MeshInstance3D Part(Node3D pivot,Mesh shape)
        {
            var node=new MeshInstance3D{Mesh=shape,MaterialOverride=ink,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            pivot.AddChild(node);
            return node;
        }
        body=Part(Root,Sculpt(0));
        var wing=Sculpt(1);
        var tip=Sculpt(2);
        for(int i=0;i<2;i++){
            wings[i]=Part(body,wing);
            tips[i]=Part(realm==2?wings[i]:body,tip);
        }
        Animate(0);
    }

    // Dimensions in centimetres. Each wing mesh is drawn twice, mirrored
    // at its hinge. The manta's second joint sits at the end of the fin.
    Mesh Sculpt(int part)
    {
        var mesh=new ImmediateMesh();
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
        float hand=1;
        Vector3 Point(Vector3 p)=>new(hand*p.X*.01f,p.Y*.01f,p.Z*.01f);
        void Face(string tone,Vector3 a,Vector3 b,Vector3 c){
            mesh.SurfaceSetColor(new Color(tone));
            mesh.SurfaceAddVertex(Point(a));
            mesh.SurfaceAddVertex(Point(b));
            mesh.SurfaceAddVertex(Point(c));
        }
        void Fold(string light,string shade,Vector3 a,Vector3 b,Vector3 c,Vector3 d){
            Face(light,a,b,c);
            Face(shade,a,c,d);
        }
        const string gold="ffcf54", ivory="fff5d3", ink="241a3d", ice="c0ffff";
        if(part==0){
            for(int sign=-1;sign<=1;sign+=2){
                hand=sign;
                if(realm==0){
                    Fold("ff5649","b62537",new(0,4,-20),new(6,0,-7),new(0,2,17),new(0,7,-5));
                    Fold(ivory,"ffb387",new(0,4,-20),new(0,-5,-2),new(0,2,17),new(6,0,-7));
                    Face(gold,new(0,2,-26),new(0,6,-17),new(3,2,-15));
                }else if(realm==1){
                    Fold(gold,ink,new(0,2,-17),new(3,1,-6),new(0,0,21),new(0,5,-5));
                    Face(gold,new(0,3,-12),new(1,3,-12),new(12,9,-25));
                    Face(ivory,new(10,8,-25),new(13,10,-28),new(13,8,-23));
                }else{
                    Fold(ice,"67cbff",new(0,0,-17),new(11,0,-7),new(0,0,23),new(0,6,-4));
                    Fold("87e6ff","4283c9",new(2,1,-11),new(9,0,-10),new(10,3,-24),new(6,1,-15));
                    Face("3989cb",new(0,3,-3),new(0,11,9),new(3,2,15));
                    Face("65bfe9",new(0,0,16),new(2,0,18),new(0,3,48));
                }
            }
        }else if(realm==0){
            if(part==1){
                Fold("e92240","ff7051",new(0,1,-12),new(23,5,-10),new(46,3,13),new(6,2,9));
                Face(ivory,new(6,2,9),new(37,3,12),new(16,1,14));
                Face("a31b3b",new(0,1,-12),new(6,2,9),new(16,1,14));
                Face(gold,new(23,5,-10),new(46,3,13),new(22,6,-5));
            }else Fold("e72739","ae1b3b",new(0,1,7),new(6,1,8),new(16,2,39),new(0,4,19));
        }else if(realm==1){
            // Faceted amber cells framed by an indigo border.
            Vector3[] rim=part==1 ? [new(1,0,-10),new(28,1,-28),new(40,0,-28),
                new(44,1,-17),new(41,0,-4),new(33,1,7),new(1,0,3)] :
                [new(1,0,2),new(31,1,8),new(34,0,20),new(21,0,27),new(18,0,40),new(12,0,26),new(1,0,10)];
            Vector3 core=part==1?new(15,4,-5):new(12,4,12);
            for(int i=0;i<rim.Length;i++){
                var a=rim[i];var b=rim[(i+1)%rim.Length];
                var p=core.Lerp(a,.8f);var q=core.Lerp(b,.8f);
                Fold(gold,ink,a,b,q,p);
                Face(i%2==0?"ff9928":"ffdb50",core,p,q);
                Face(ivory,core,p,p.Lerp(q,.12f));
            }
        }else if(part==1){
            Fold("80dfff","429cd9",new(0,0,-17),new(23,0,-6),new(23,0,16),new(0,0,23));
            Face("acfaff",new(0,0,-17),new(23,0,-6),new(10,4,-3));
            Face(ice,new(10,4,-3),new(23,0,-6),new(23,0,16));
            Face("5392cf",new(10,4,-3),new(23,0,16),new(0,0,23));
        }else Fold(ice,"639be8",new(0,0,-6),new(22,2,6),new(26,0,16),new(0,0,16));
        mesh.SurfaceEnd();
        return mesh;
    }

    public void Animate(float clock)
    {
        float t=clock*(realm==0?15:realm==1?22:4);
        float wave=Mathf.Sin(t);
        body.Position=Vector3.Up*(.035f*Mathf.Sin(clock*3)-.015f*wave);
        body.Rotation=new(.1f+.08f*Mathf.Cos(t),0,.11f*Mathf.Sin(clock*2));
        float lift=realm==0?.18f+.47f*wave:realm==1?.42f+.81f*wave:.22f*wave;
        float trail=realm==0?.12f+.15f*Mathf.Sin(t-1):realm==1?.33f+.62f*Mathf.Sin(t-.6f):.58f*Mathf.Sin(t-1.3f);
        for(int i=0;i<2;i++){
            float sign=i==0?1:-1;
            var mirror=new Vector3(sign,1,1);
            wings[i].Basis=new Basis(Vector3.Back,sign*lift).ScaledLocal(mirror);
            tips[i].Transform=realm==2
                ? new(new Basis(Vector3.Back,trail),new(.23f,0,0))
                : new(new Basis(Vector3.Back,sign*trail).ScaledLocal(mirror),Vector3.Zero);
        }
    }
}
