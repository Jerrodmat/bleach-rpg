using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Each ribbon has a raised central ridge and a contrasting bevel. Build both
    // sides so that the silhouette reads from a chase camera as well as head on.
    sealed class Forge
    {
        readonly List<Vector3> vertices=[];
        readonly List<Color> colors=[];
        readonly List<int> indices=[];
        public void Stroke(Vector3 a,Vector3 b,float w,float tip,Color face,Color ridge,Vector3 normal=default)
        {
            if(normal==default)normal=Vector3.Back;
            var across=normal.Cross(b-a).Normalized();
            if(across==default)across=Vector3.Right;
            int n=vertices.Count;
            void Section(Vector3 p,float size)
            {
                vertices.Add(p-across*size);
                vertices.Add(p+normal*(size*.41f));
                vertices.Add(p+across*size);
                vertices.Add(p-normal*(size*.41f));
                colors.Add(face.Darkened(.38f));colors.Add(ridge);
                colors.Add(face);colors.Add(ridge);
            }
            Section(a,w);Section(b,tip);
            for(int i=0;i<4;i++)
            {
                int l=n+i,r=n+(i+1)%4;
                indices.Add(l);indices.Add(r);indices.Add(l+4);
                indices.Add(r);indices.Add(r+4);indices.Add(l+4);
            }
        }

        public void Arc(Vector3 origin,Vector3 x,Vector3 y,float width,Color hue,float from=0,float sweep=Mathf.Tau,int count=60)
        {
            Vector3 At(float a)=>origin+x*Mathf.Cos(a)+y*Mathf.Sin(a);
            Vector3 normal=x.Cross(y).Normalized();
            for(int i=0;i<count;i++)
                Stroke(At(from+sweep*i/count),At(from+sweep*(i+1)/count),width,width,hue,hue.Lightened(.33f),normal);
        }

        public Node3D Mount(Node3D parent)
        {
            using var data=new Godot.Collections.Array();
            data.Resize((int)Mesh.ArrayType.Max);
            data[(int)Mesh.ArrayType.Vertex]=vertices.ToArray();
            data[(int)Mesh.ArrayType.Color]=colors.ToArray();
            data[(int)Mesh.ArrayType.Index]=indices.ToArray();
            var mesh=new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
            var part=new MeshInstance3D{
                Mesh=mesh,MaterialOverride=new StandardMaterial3D{
                    ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                    CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                    VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true},
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=48
            };
            parent.AddChild(part);
            return part;
        }
    }

    static Vector3 Radial(float a)=>new(Mathf.Cos(a),Mathf.Sin(a),0);

    void Sculpt()
    {
        if(Visual.Equipped is {} school)
        {
            switch(Visual.Race)
            {
                case 1: BladeSchool(school.Name);break;
                case 2: case 4: BowSchool(school.Name);break;
                case 3: case 5: MaskSchool(school.Name);break;
            }
            return;
        }
        switch(Visual.Race)
        {
            case 1: Sword();break;
            case 2: Archer();break;
            case 3: case 5: Beast();break;
            case 4: Chain();break;
        }
    }

    void Sword()
    {
        var blade=new Forge();
        // Bellflower opens at the guard. Its single edge broadens into a
        // dark, swept spine in Bankai, with the same pale cutting line.
        BladeGrip(blade,Peak?.38f:.27f);
        var steel=Peak?ink:new Color("b2cce2");
        float rootWidth=Peak?.078f:.043f, width=rootWidth;
        Vector3 last=new(0,.14f,0);
        for(int i=1;i<=16;i++)
        {
            float u=i/16f;
            var next=new Vector3(0,.14f+u*(Peak?1.69f:1.35f),.14f*u*u);
            float tip=rootWidth*(1-.24f*u)*(1-Mathf.SmoothStep(.77f,1,u));
            blade.Stroke(last,next,width,tip,steel,Peak?ink.Lightened(.12f):edge,Vector3.Right);
            blade.Stroke(last+Vector3.Back*width*.90f,next+Vector3.Back*tip*.90f,
                width*.16f,tip*.16f,tone,edge,Vector3.Right);
            last=next;
            width=tip;
        }
        for(int i=0;i<5;i++)
        {
            var ray=Vector3.Back.Rotated(Vector3.Up,Mathf.Tau*i/5);
            var basePoint=Vector3.Up*.145f;
            var middle=basePoint+ray*.095f;
            var tip=basePoint+ray*(Peak?.205f:.15f)+Vector3.Up*(Peak?.12f:.045f);
            blade.Stroke(basePoint,middle,.024f,.053f,ink,gold,Vector3.Up);
            blade.Stroke(middle,tip,.053f,0,tone,edge,Vector3.Up);
        }
        blade.Mount(weapon);
    }

    void Archer()
    {
        var bow=new Forge();
        bow.Stroke(Vector3.Down*.15f,Vector3.Up*.15f,.037f,.037f,ink,edge,Vector3.Right);
        foreach(int s in new[]{-1,1})
        {
            Vector3 heel=new(0,.13f*s,0),hook=new(0,.46f*s,-.295f),tip=new(0,.816f*s,.118f);
            bow.Stroke(heel,hook,.021f,.069f,tone,edge,Vector3.Right);
            bow.Stroke(hook,tip,.069f,0,tone,edge,Vector3.Right);
            bow.Stroke(hook,new(0,.73f*s,-.36f),.042f,0,edge,edge,Vector3.Right);
            var spire=new Vector3(0,.71f*s,-.51f);
            bow.Stroke(hook,spire,.058f,0,ink,tone,Vector3.Right);
            bow.Stroke(spire,tip,.008f,0,edge,edge,Vector3.Right);
            bow.Stroke(heel,spire,.017f,0,gold,edge,Vector3.Right);
            bow.Arc(hook,Vector3.Up*.106f,Vector3.Back*.106f,.009f,gold);
            if(Stage==Manifestation.Bow)continue;
            if(Stage==Manifestation.FinalForm && s<0)continue;
            Wing(s,0,Peak?2.18f:1.77f,false);
            if(Peak)Wing(s,1,1.58f,false);
        }
        bow.Mount(weapon);
        if(Stage is Manifestation.FinalForm2 or Manifestation.Vollstandig)
            Halo(Peak?8:4);
    }

    void Halo(int count)
    {
        var halo=new Forge();
        float r=Peak?.59f:.44f;
        halo.Arc(default,Vector3.Right*r,Vector3.Back*r,.025f,edge);
        halo.Arc(default,Vector3.Right*(r-.087f),Vector3.Back*(r-.087f),.011f,gold);
        for(int i=0;i<count;i++)
        {
            var axis=Vector3.Right.Rotated(Vector3.Up,Mathf.Tau*i/count);
            var heel=axis*(r+.04f);
            halo.Stroke(heel,heel+Vector3.Up*(i%2==0?.29f:.13f),.062f,0,tone,edge,axis);
            halo.Stroke(heel,heel-Vector3.Up*.086f,.062f,0,gold,edge,axis);
        }
        orbit=halo.Mount(root);
    }

    void Wing(int side,int tier,float span,bool shell)
    {
        var fan=new Forge();
        int count=shell?9:tier==0?6:4;
        for(int i=0;i<count;i++)
        {
            float f=(float)i/(count-1);
            float angle=tier==0?.90f-f*(shell?1.51f:1.02f):-.28f-f*.86f;
            var axis=new Vector3(side*Mathf.Cos(angle),Mathf.Sin(angle),.088f*f);
            var cross=new Vector3(-side*axis.Y,Mathf.Abs(axis.X),0);
            float spanAt=span*(1-.26f*f+.085f*Mathf.Sin(2*i));
            var heel=axis*.048f;
            var joint=axis*spanAt*.45f+cross*(shell?.21f:-.075f);
            var tip=axis*spanAt+cross*(shell?-.23f:.128f);
            float w=(shell?.113f:.087f)*(1-.38f*f);
            var color=shell?bone:tone;
            var elbow=joint.Lerp(tip,.29f)+cross*(shell?.06f:-.024f);
            fan.Stroke(heel,joint,.034f,w*.69f,ink,shell?bone:tone);
            fan.Stroke(joint,elbow,w*.69f,w,shell?gold:tone,edge);
            fan.Stroke(elbow,tip,w,0,color,edge);
            fan.Stroke(elbow-cross*w,tip,.019f,0,ink,shell?tone:edge);
            fan.Stroke(joint+cross*(w*1.17f),tip,.016f,0,shell?ink:gold,edge);
            fan.Stroke(heel,joint-cross*w*1.22f,.011f,.017f,tone,edge);
            if(shell || Peak){
                var lower=elbow-cross*w*1.35f;
                fan.Stroke(joint,lower,.033f,.047f,ink,color);
                fan.Stroke(lower,elbow.Lerp(tip,.61f)-cross*w*1.59f,.049f,0,ink,tone);
            }
        }
        fan.Arc(new(side*.16f,0,0),Vector3.Right*.153f,Vector3.Up*.153f,.022f,gold);
        fan.Stroke(new(side*.16f,-.24f,0),new(side*.16f,0,0),0,.09f,ink,tone);
        fan.Stroke(new(side*.16f,0,0),new(side*.16f,.24f,0),.09f,0,tone,edge);
        fans.Add((fan.Mount(root),side,tier));
    }

    void Beast()
    {
        int type=Visual.Race==3?3:Visual.Aspect%3;
        foreach(int s in new[]{-1,1})
        {
            if(type==0)
            {
                Wing(s,0,Peak?2.19f:1.86f,true);
                if(Peak)Wing(s,1,1.31f,true);
                continue;
            }
            var carapace=new Forge();
            if(type==1)
            {
                Vector3 last=new(0,-.49f,0);
                for(int i=1;i<=14;i++)
                {
                    float f=i/14f;
                    var p=new Vector3(s*(.42f*f+.76f*Mathf.Sin(f*Mathf.Pi)),
                        -.49f+1.52f*f,.47f*Mathf.Sin(f*Mathf.Pi));
                    float w=.14f-.077f*f;
                    carapace.Stroke(last,p,w,w*.67f,ink,bone);
                    carapace.Stroke(last,last.Lerp(p,.22f),w*1.05f,w,tone,edge);
                    last=p;
                }
                carapace.Stroke(last,last+new Vector3(-.12f*s,-.34f,-.32f),.098f,0,tone,edge);
            }
            else if(type==3)
            {
                // Short overlapping shoulder plates keep the mask prominent
                // when the outward surge clears.
                for(int i=0;i<3;i++)
                {
                    var anchor=new Vector3(0,.06f-.11f*i,0);
                    var ridge=anchor+new Vector3((.30f-.04f*i)*s,.09f,-.09f);
                    var hook=ridge+new Vector3(.10f*s,-.12f,-.10f);
                    carapace.Stroke(anchor,ridge,.085f,.105f,ink,bone);
                    carapace.Stroke(ridge,hook,.105f,.05f,bone,bone);
                    carapace.Stroke(hook,hook+new Vector3(-.05f*s,-.15f,-.08f),.05f,0,tone,bone);
                }
            }
            else
            {
                Vector3 bend=new(.54f*s,.31f,0),spire=new(.78f*s,.62f,.04f);
                if(type==2)
                {
                    carapace.Stroke(default,bend,.216f,.156f,ink,bone);
                    carapace.Stroke(bend,spire,.156f,.11f,gold,bone);
                    carapace.Stroke(spire,new(.71f*s,1.05f,-.21f),.11f,0,bone,edge);
                }
                for(int i=0;i<4;i++)
                {
                    var anchor=new Vector3(0,-.15f*i,0);
                    var joint=anchor+new Vector3((.52f-.061f*i)*s,.04f,.12f);
                    var tip=joint+new Vector3(.31f*s,-.32f,.15f);
                    carapace.Stroke(anchor,joint,.106f,.085f,ink,bone);
                    carapace.Stroke(joint,tip,.085f,0,tone,bone);
                }
            }
            fans.Add((carapace.Mount(root),s,0));
            if(Peak)Wing(s,1,1.13f,true);
        }
        if(Peak)Halo(6);
    }

    void Chain()
    {
        var chain=new Forge();
        for(int i=0;i<32;i++)
        {
            var dir=Vector3.Right.Rotated(Vector3.Up,Mathf.Tau*i/32);
            var side=dir.Cross(Vector3.Up);
            chain.Arc(dir*.91f,side*.125f,(i%2==0?Vector3.Up:dir)*.054f,.017f,i%4==0?edge:tone,count:14);
            if(i%4==0)chain.Stroke(dir*.91f,dir*.91f+Vector3.Down*.31f,.064f,0,gold,edge,dir);
        }
        orbit=chain.Mount(root);
    }
}
