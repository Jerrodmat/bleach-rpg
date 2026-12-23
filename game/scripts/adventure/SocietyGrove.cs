using Godot;

namespace Adventure;

public partial class WorldArt
{
    // Cache one mesh per variety for this realm. Each tree selects its own LOD,
    // and its owner is the streamed block, just like its trunk collider.
    private readonly Dictionary<int,ArrayMesh> trees = [];
    private readonly List<(Transform3D Pose, Color Tint)> gardenBeds = [];
    private readonly List<(Transform3D Pose, Color Tint)> bambooFans = [];
    private ShaderMaterial? bark, sprays;
    private ArrayMesh? gardenMesh,bambooMesh,bankMesh;

    private void PlantTree(float x,float z,bool pink,float scale,bool ornamental=false,float height=1)
    {
        // House and quest layout downstream must see the same seed sequence as
        // the original six branches (4 rolls each) and 13 flower tips (3 each).
        float spin=townRoll.NextSingle();
        int variant=townRoll.Next(2);
        for(int i=2;i<24+(ornamental?39:0);i++) townRoll.NextSingle();

        Vector3 root=new(lotX+x,0,lotZ+z);
        float h=2.53f*scale;
        Collider(root+Vector3.Up*(h*.5f),new(.45f*scale,h,.45f*scale));
        Plant(root,pink?variant:2,scale,spin*Mathf.Tau,height);
    }

    // The large limb above the practice yard is carried by a full tree outside
    // the ring. Its roots clear both the rear lantern and the approach path.
    private void AcademyCherry()
    {
        Vector3 root=new(-12.8f,0,12.8f);
        Collider(root+Vector3.Up*1.46f,new(.70f,2.92f,.70f));
        Plant(root,3,1,0);
    }

    private void Plant(Vector3 root,int kind,float scale,float angle,float height=1)
    {
        if(!trees.TryGetValue(kind,out var mesh))
        {
            bark??=new ShaderMaterial {Shader=GD.Load<Shader>("res://shaders/society_bark.gdshader")};
            trees[kind]=mesh=GroveMesh.Tree(kind,bark,GardenMaterial());
        }
        _solid.AddChild(new MeshInstance3D
        {
            Mesh=mesh,ExtraCullMargin=.25f,
            Transform=new(_district*new Basis(Vector3.Up,angle)*Basis.FromScale(new Vector3(1,height,1)*scale),_district*root)
        });
    }

    private ShaderMaterial GardenMaterial()
    {
        if(sprays!=null) return sprays;
        sprays=new ShaderMaterial {Shader=GD.Load<Shader>("res://shaders/society_spray.gdshader")};
        sprays.SetShaderParameter("blossom",SocietyTexture("blossom"));
        return sprays;
    }

    private void GardenSpray(Vector3 at,Vector3 size,string color,Basis turn)
    {
        var tint=new Color(color).SrgbToLinear();
        // Green sprays use the same cutout with a leaf-colored luminance ramp.
        tint.A=tint.R>tint.G?1:0;
        if(tint.A==0)
        {
            at.Y-=size.Y*.10f;
            size.Y*=1.28f;
        }
        gardenBeds.Add((new Transform3D(_district*turn*Basis.FromScale(size),_district*at),tint));
    }

    private void FinishGardenBeds()
    {
        if(gardenBeds.Count==0)return;
        gardenMesh??=GroveMesh.Shrub(GardenMaterial());
        PlantBeds(gardenMesh,gardenBeds);
    }

    private void BambooFan(Vector3 branch,string tint)
    {
        var spin=new Basis(Vector3.Up,townRoll.NextSingle()*6);
        var at=new Vector3(lotX,0,lotZ)+branch;
        bambooFans.Add((new Transform3D(_district*spin,_district*at),new Color(tint).SrgbToLinear()));
    }

    private ArrayMesh? vergeMesh;
    private ShaderMaterial? reedMaterial;
    private ShaderMaterial Reeds => reedMaterial ??= new ShaderMaterial {
        Shader=GD.Load<Shader>("res://shaders/society_reeds.gdshader")
    };

    // The verges are independent of the building seed. Keep the paved
    // approaches clear, including both axes of the flight courses.
    private void PlantVerge(Vector2I key)
    {
        bool rural = Math.Max(Math.Abs(key.X),Math.Abs(key.Y))>1;
        var rng = new Random(key.X*6113+key.Y*4831+2409);
        var row = new List<(Transform3D,Color)>();
        void Scatter(float x,float z,float size)
        {
            var at = new Vector3(key.X*BlockSize+x,0,key.Y*BlockSize+z);
            if(Math.Abs(at.X)>=Limit || Math.Abs(at.Z)>=Limit) return;
            var spin = new Basis(Vector3.Up,Mathf.Tau*rng.NextSingle());
            row.Add((new Transform3D(spin.Scaled(Vector3.One*size),at),
                Colors.White.Darkened(rng.NextSingle()*.3f)));
        }
        for(int side=-1;side<=1;side+=2)
        for(int run=-1;run<=1;run+=2)
        {
            for(int i=0;i<(rural?14:8);i++)
            {
                float x = side*((rural?9.2f:12.8f)+rng.NextSingle()*1.46f);
                float z = run*(18+rng.NextSingle()*39);
                float scale = .52f+rng.NextSingle()*(rural?.81f:.42f);
                Scatter(x,z,scale);
                Scatter(z,x,.68f+(.5f*rng.NextSingle()));
            }
            if(key==Vector2I.Zero)
                for(int i=0;i<5;i++) Scatter(side*(17+i*1.24f),run*(11.87f+.54f*rng.NextSingle()),.76f);
        }
        if(row.Count>0) PlantBeds(vergeMesh??=GroveMesh.Verge(Reeds),row);
    }

    private void SpringGarden()
    {
        if(bambooMesh==null)
        {
            bambooMesh=GroveMesh.Bamboo(Reeds);
            bankMesh=GroveMesh.Bank(Reeds);
        }
        PlantBeds(bambooMesh,bambooFans);
        _solid.AddChild(new MeshInstance3D
        {
            Mesh=bankMesh,ExtraCullMargin=.15f,VisibilityRangeEnd=135,VisibilityRangeEndMargin=6,
            Transform=new(_district,_district*new Vector3(lotX,0,lotZ))
        });
    }

    partial void EastFoothillBedForQa(StaticBody3D owner,ArrayMesh mesh,List<(Transform3D Pose,Color Tint)> beds);

    private void PlantBeds(ArrayMesh mesh,List<(Transform3D Pose, Color Tint)> beds)
    {
        var group=new MultiMesh
        {
            TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,
            Mesh=mesh,InstanceCount=beds.Count
        };
        for(int i=0;i<beds.Count;i++)
        {
            group.SetInstanceTransform(i,beds[i].Pose);
            group.SetInstanceColor(i,beds[i].Tint);
        }
        _solid.AddChild(new MultiMeshInstance3D
        {
            Multimesh=group,VisibilityRangeEnd=185,VisibilityRangeEndMargin=8,ExtraCullMargin=.2f
        });
        EastFoothillBedForQa(_solid,mesh,beds);
        beds.Clear();
    }
}

// Two surfaces per tree. Tapered, continuous branch rings support overlapping
// sprays at fixed angles, so their shadows stay put as the camera orbits.
internal sealed class GroveMesh(int seed)
{
    private sealed class Surface
    {
        readonly List<Vector3> positions=[], normals=[];
        readonly List<Color> colors=[];
        readonly List<Vector2> uv=[];
        readonly List<int> indices=[], middle=[], distant=[];
        public int Count=>positions.Count;

        public void Add(Vector3 p, Vector3 normal, Color tint, Vector2 coord)
        {
            positions.Add(p);
            normals.Add(normal);
            colors.Add(tint);
            uv.Add(coord);
        }

        public void Quad(int a,int b,int c,int d,bool retain,bool far=false)
        {
            indices.AddRange([a,b,c,c,b,d]);
            if(retain)middle.AddRange([a,b,c,c,b,d]);
            if(far)distant.AddRange([a,b,c,c,b,d]);
        }

        public void Commit(ArrayMesh mesh,Material material,float transition=.09f,float far=.21f)
        {
            using var arrays=new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex]=positions.ToArray();
            arrays[(int)Mesh.ArrayType.Normal]=normals.ToArray();
            arrays[(int)Mesh.ArrayType.Color]=colors.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV]=uv.ToArray();
            arrays[(int)Mesh.ArrayType.Index]=indices.ToArray();
            using var lods=new Godot.Collections.Dictionary { [transition]=middle.ToArray() };
            if(distant.Count>0)lods[far]=distant.ToArray();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays,lods:lods);
            mesh.SurfaceSetMaterial(mesh.GetSurfaceCount()-1,material);
        }
    }

    static readonly Color BarkTint=new Color("472b30").SrgbToLinear();
    readonly Random rng=new(seed);
    readonly Surface wood=new(), sprays=new();
    float Rand(float a,float b)=>a+(b-a)*rng.NextSingle();
    static Vector3 Ray(float a)=>new(Mathf.Cos(a),0,Mathf.Sin(a));

    public static ArrayMesh Tree(int kind,Material bark,Material flowers)
    {
        var g=new GroveMesh(821+kind*499);
        g.Branches(kind==2,kind==3);
        if(kind==3) g.SouthBough();
        var mesh=new ArrayMesh();
        g.wood.Commit(mesh,bark);
        g.sprays.Commit(mesh,flowers);
        return mesh;
    }

    // Smaller original urban tree, built from the same legitimate art
    // source as the Academy tree. Two independently batched surfaces make
    // the branch ink neutral even when its blossom cards are instanced green.
    public static (ArrayMesh Bark,ArrayMesh Canopy) TownTree(Material bark,Material flowers)
    {
        var g=new GroveMesh(29171);
        g.TownBranches();
        var woodMesh=new ArrayMesh();var flowerMesh=new ArrayMesh();
        g.wood.Commit(woodMesh,bark,.095f,.23f);
        g.sprays.Commit(flowerMesh,flowers,.085f,.19f);
        return(woodMesh,flowerMesh);
    }

    void TownBranches()
    {
        var foot=new Vector3(0,-.045f,0);
        var knee=new Vector3(-.11f,1.17f,.09f);
        var fork=new Vector3(.13f,2.34f,.065f);
        var crown=new Vector3(.33f,3.54f,-.14f);
        var apex=new Vector3(.15f,4.73f,-.24f);
        // Narrow grounded trunk follows the existing 0.45m trunk collider,
        // then the upper shape bends asymmetrically beyond walking height.
        Limb(10,(foot,.235f),(new(.005f,.27f,0),.23f),(knee,.184f),
            (fork,.20f),(crown,.115f),(apex,.025f));
        for(int i=0;i<5;i++)
        {
            var r=Ray(i*2.4f);
            Limb(5,(Vector3.Up*.24f,.12f),(r*.25f+Vector3.Up*.065f,.085f),
                (r*Rand(.38f,.58f),.018f));
        }
        Vector3 Cap(Vector3 p,float radius)
        {
            Vector3 axis=new(p.X,0,p.Z);
            if(axis.Length()>radius)axis=axis.Normalized()*radius;
            return new(axis.X,p.Y,axis.Z);
        }
        // Separate seven crowns, alternating low/wide and high/narrow
        // forks. Let the larger branches and sky holes remain visible.
        for(int i=0;i<7;i++)
        {
            float a=i*2.399963f+Rand(-.28f,.28f);
            var dir=Ray(a);
            var start=i<4?fork:crown;
            float reach=i<4?1f:.79f;
            var elbow=start+dir*Rand(.73f,1.23f)*reach+Vector3.Up*Rand(.46f,.91f);
            var tip=Cap(elbow+Ray(a+Rand(-.37f,.37f))*Rand(1.04f,1.47f)*reach+
                Vector3.Up*Rand(.36f,.94f),2.46f);
            tip.Y=Mathf.Max(tip.Y,3.62f);
            var bend=elbow.Lerp(tip,.48f)+Vector3.Down*.15f;
            Limb(7,(start,.131f),(elbow,.105f),(bend,.071f),(tip,.019f));
            // Neutral blossom card pigmentation is chosen per tree instance:
            // pale shell-pink vs green foliage. Existing alpha-scissor art
            // provides painted petals and actual delicate cutout silhouette.
            Cluster(tip,Rand(.64f,.91f),Colors.White,12);
            for(int j=0;j<3;j++)
            {
                var from=elbow.Lerp(tip,.18f+.30f*j);
                float turn=a+(j==1?-.94f:.81f)+(j==2?.27f:0);
                var end=Cap(from+Ray(turn)*Rand(.44f,.84f)+Vector3.Up*Rand(.19f,.71f),2.72f);
                end.Y=Mathf.Max(end.Y,3.60f);
                Limb(4,(from,.052f),(from.Lerp(end,.55f)+Vector3.Down*.055f,.028f),(end,.007f));
                Cluster(end,Rand(.55f,.82f),Colors.White,12);
            }
        }
        // Higher little sprays break center symmetry without filling the
        // whole crown into an opaque ball. Branch ends remain tapered.
        for(int i=0;i<4;i++)
        {
            Vector3 end=apex+Ray(i*2.4f)*Rand(.32f,.69f)+Vector3.Up*Rand(.11f,.46f);
            Limb(4,(crown,.055f),(crown.Lerp(end,.55f),.025f),(end,.007f));
            Cluster(end,Rand(.42f,.65f),Colors.White,8);
        }
    }

    // A second limb shades the outer edge of the practice ring while the
    // strip of paving where the cadets stand stays open to the sun.
    void SouthBough()
    {
        Vector3[] knots=[new(.13f,2.38f,.03f),new(1.04f,3.22f,.34f),
            new(1.7f,4.1f,1.03f),new(2.48f,4.36f,1.35f),new(3.36f,5.38f,1.78f),
            new(4.36f,5.52f,2.23f),new(5.08f,5.88f,2.96f)];
        Limb(9,(knots[0],.29f),(knots[1],.21f),(knots[2],.167f),(knots[3],.14f),
            (knots[4],.087f),(knots[5],.053f),(knots[6],.012f));
        var pink=new Color("ffdce9").SrgbToLinear();
        for(int i=0;i<19;i++)
        {
            int k=2+i%4;
            var start=knots[k].Lerp(knots[k+1],Rand(.07f,.99f));
            var end=start+Ray(i*2.4f)*Rand(.29f,1.07f)+Vector3.Up*Rand(-.06f,.52f);
            Limb(5,(start,.048f),(start.Lerp(end,.6f)+Vector3.Down*.13f,.031f),(end,.008f));
            Cluster(end,Rand(.56f,.98f),pink,13);
        }
    }

    public static ArrayMesh Shrub(Material flowers)
    {
        var g=new GroveMesh(407);
        g.Cluster(Vector3.Zero,.56f,Colors.White,28);
        var mesh=new ArrayMesh();
        g.sprays.Commit(mesh,flowers);
        return mesh;
    }

    // A curved lance shares four vertices between the two sides of its bow.
    // Tip motion is continuous across a branch and its attached leaves.
    void Lance(Vector3 start,Vector3 end,float arch,float width,Color color,
        float baseSway,float tipSway,bool keep=true,bool far=false)
    {
        var direction=(end-start).Normalized();
        var side=Vector3.Up.Cross(direction).Normalized();
        if(side.LengthSquared()<.1f)side=Vector3.Right;
        var across=side.Rotated(direction,Rand(-.92f,.92f))*width;
        var normal=(Vector3.Up+side*Rand(-.8f,.8f)).Normalized();
        var mid=start.Lerp(end,.5f)+Vector3.Up*arch;
        int k=sprays.Count;
        var uv=new Vector2((baseSway+tipSway)*.5f,1);
        sprays.Add(start,normal,color.Darkened(.53f),new(baseSway,1));
        sprays.Add(mid+across,normal,color,uv);
        sprays.Add(mid-across,normal,color.Darkened(.16f),uv);
        sprays.Add(end,normal,color,new(tipSway,1));
        sprays.Quad(k,k+1,k+2,k+3,keep,far);
    }

    public static ArrayMesh Bamboo(Material material)
    {
        var g=new GroveMesh(7821);
        for(int i=0;i<9;i++)
        {
            var dir=Ray(i*2.4f);
            var tip=dir*g.Rand(.35f,.76f)+Vector3.Up*g.Rand(-.17f,.38f);
            var mid=tip*.5f+Vector3.Up*.094f;
            g.Lance(Vector3.Zero,tip,.094f,.018f,Colors.White.Darkened(.42f),0,.06f,true,i%2==0);
            for(int j=0;j<8;j++)
            {
                float a=i*2.4f+(j%2==0?1:-1)*g.Rand(.34f,1.4f);
                var start=j<4?mid:tip;
                var end=start+Ray(a)*g.Rand(.26f,.62f)+Vector3.Up*g.Rand(-.43f,.12f);
                g.Lance(start,end,g.Rand(.055f,.13f),g.Rand(.032f,.071f),
                    Colors.White.Darkened(g.Rand(0,.42f)),j<4?.03f:.06f,.16f,j%2==0,j%2==0&&i%2==0);
            }
        }
        var mesh=new ArrayMesh();
        g.sprays.Commit(mesh,material,.042f,.115f);
        return mesh;
    }

    public static ArrayMesh Verge(Material material)
    {
        var g=new GroveMesh(5287);
        g.Drift(Vector3.Zero,true);
        g.Drift(Vector3.Right*1.28f,false);
        var mesh=new ArrayMesh();
        g.sprays.Commit(mesh,material,.027f,.059f);
        return mesh;
    }

    public static ArrayMesh Bank(Material material)
    {
        var g=new GroveMesh(1726);
        for(int s=-1;s<=1;s+=2)
        {
            // Drifts follow the water and widen around both cherry trees.
            // Keep the open approach, bench and lantern bases clear.
            for(int i=0;i<23;i++)
            {
                float z=-14+i*1.31f;
                float x=z<1?10.2f+2.2f*Mathf.Sin(.47f*z):6.1f+1.4f*Mathf.Sin(.64f*z);
                g.Drift(new(s*x,0,z),i%4==0);
                g.Drift(new(s*g.Rand(12.8f,19.8f),0,z),i%6==0);
            }
            for(int i=0;i<10;i++)
                g.Drift(new(s*(5.4f+i*1.52f),0,g.Rand(12.62f,13.1f)),i%3==0);
            for(int i=0;i<4;i++)
                g.Drift(new(s*(2.14f+i*1.62f),0,-5.38f),true);
        }
        var mesh=new ArrayMesh();
        g.sprays.Commit(mesh,material,.033f,.087f);
        return mesh;
    }

    void Drift(Vector3 center,bool flowers)
    {
        if(flowers)
        {
            Pebble(center+Vector3.Back*.13f,Rand(.38f,.72f));
            Pebble(center+Vector3.Right*.48f,Rand(.17f,.42f));
        }
        var green=new Color("5a944c").SrgbToLinear();
        var lime=new Color("bbbf65").SrgbToLinear();
        var reed=new Color("408561").SrgbToLinear();
        for(int i=0;i<9;i++)
        {
            var at=center+Ray(i*2.4f)*Rand(.26f,.92f);
            bool iris=flowers&&i<4;
            float h=iris?Rand(.39f,.65f):Rand(.095f,.32f);
            var tone=iris?reed:green.Lerp(lime,Rand(0,.65f));
            for(int j=0;j<10;j++)
            {
                var radial=Ray(j*2.4f);
                var tip=at+radial*h*Rand(.25f,1.16f)+Vector3.Up*h*Rand(.54f,1.12f);
                Lance(at+radial*.058f,tip,h*.14f,h*Rand(.068f,.15f),tone,0,h*.21f,j%2==0,j%4==0&&i%2==0);
            }
            if(!iris)continue;
            var bud=at+Vector3.Up*h*1.13f+Vector3.Right*.083f;
            Lance(at,bud,0,.016f,green,0,.081f,true,true);
            var blue=new Color(i%2==0?"9286ed":"c8b1fa").SrgbToLinear();
            for(int j=0;j<6;j++)
            {
                var tip=bud+Ray(j*Mathf.Tau/6)*.124f+Vector3.Up*(j%2==0?.102f:-.046f);
                Lance(bud,tip,.043f,.056f,blue,.081f,.085f,true,j%2==0);
            }
            Lance(bud,bud+Vector3.Up*.096f,0,.038f,new Color("ffcf68").SrgbToLinear(),.081f,.085f);
        }
    }

    void Pebble(Vector3 at,float size)
    {
        int k=sprays.Count;
        var slate=new Color("6b7580").SrgbToLinear();
        var moss=new Color("788a56").SrgbToLinear();
        for(int i=0;i<8;i++)
        {
            int next=k+3*((i+1)%8);
            var d=Ray(i*Mathf.Tau/8);
            var p=d*Rand(.69f,1.04f)*new Vector3(1,1,.73f);
            sprays.Add(at+size*(p-Vector3.Up*.06f),d,slate.Darkened(.52f),Vector2.Zero);
            sprays.Add(at+size*(p*Rand(.45f,.77f)+Vector3.Up*Rand(.31f,.62f)),
                (d+Vector3.Up).Normalized(),slate.Lerp(moss,Rand(.04f,.91f)),Vector2.Zero);
            sprays.Add(at+Vector3.Up*size*.62f,Vector3.Up,moss,Vector2.Zero);
            int n=k+3*i;
            sprays.Quad(n,next,n+1,next+1,true,true);
            sprays.Quad(n+1,next+1,n+2,next+2,true,true);
        }
    }

    // Transport a radial frame from joint to joint to prevent the grain
    // twisting abruptly around elbows. The ends taper inside the sprays.
    void Limb(int sides,params (Vector3 Point,float Radius)[] knots)
    {
        float length=0;
        var u=Vector3.Right;
        for(int i=0;i<knots.Length;i++)
        {
            var (p,r)=knots[i];
            if(i>0) length+=p.DistanceTo(knots[i-1].Point);
            var axis=(knots[Math.Min(i+1,knots.Length-1)].Point-knots[Math.Max(i-1,0)].Point).Normalized();
            if(Mathf.Abs(u.Dot(axis))>.98f) u=Mathf.Abs(axis.Z)>.98f?Vector3.Right:Vector3.Back;
            u=u.Slide(axis).Normalized();
            var v=axis.Cross(u);
            int ring=wood.Count;
            for(int j=0;j<=sides;j++)
            {
                float f=(float)j/sides;
                var n=u*Mathf.Cos(f*Mathf.Tau)+v*Mathf.Sin(f*Mathf.Tau);
                var tint=BarkTint.Darkened(.11f+.10f*Mathf.Sin(j*2.7f));
                wood.Add(p+n*r*(1+.062f*Mathf.Sin(f*Mathf.Tau*4)),n,tint,new(f,length));
                if(i==0 || j==sides)continue;
                int prev=ring-sides-1+j;
                wood.Quad(prev,ring+j,prev+1,ring+j+1,sides>=6);
            }
        }
    }

    // A whorl of sprays rather than a solid crown. Tilt each plane out from the
    // branch so the canopies also hold up seen from rooftops. Alpha encodes
    // pigmentation (green leaf or flower), never opacity.
    void Cluster(Vector3 at,float radius,Color tint,int count=16)
    {
        float phase=Rand(0,Mathf.Tau);
        for(int i=0;i<count;i++)
        {
            float a=phase+i*2.4f;
            float r=Mathf.Sqrt((i+.5f)/count);
            float y=Rand(-.53f,.56f)*(1-r*.52f)+.23f*(1-r*r);
            var outwards=Ray(a);
            var p=at+radius*(outwards*r*.74f+Vector3.Up*y);
            var normal=(outwards*(r+.08f)+Vector3.Up*(.6f+y)).Normalized();
            float span=radius*Rand(.39f,.60f)*(1.18f-.38f*r);
            var tilt=Vector3.Up.Lerp(outwards,Rand(.04f,.86f)).Normalized();
            var right=Ray(a+Mathf.Pi*.5f);
            float roll=Rand(-.88f,.88f);
            var u=(right*Mathf.Cos(roll)+tilt*Mathf.Sin(roll))*span;
            var v=(tilt*Mathf.Cos(roll)-right*Mathf.Sin(roll))*span;
            if(i%2==0)u=-u;
            var color=tint*Mathf.Clamp(.79f+y*.85f+Rand(-.09f,.13f),.34f,1.18f);
            color.A=tint.A;
            int start=sprays.Count;
            sprays.Add(p-u+v,normal,color,new(0,0));
            sprays.Add(p+u+v,normal,color,new(1,0));
            sprays.Add(p-u-v,normal,color.Darkened(.10f),new(0,1));
            sprays.Add(p+u-v,normal,color.Darkened(.10f),new(1,1));
            // Preserve existing sprays at lower LODs. At a 2.4-radian stride
            // every fourth plane would be nearly parallel to the previous one.
            sprays.Quad(start,start+1,start+2,start+3,i%2==0,i%6==0 || i%10==0);
        }
    }

    void Branches(bool green,bool elder)
    {
        var foot=new Vector3(0,-.10f,0);
        var knee=new Vector3(-.16f,1.26f,.11f);
        var fork=new Vector3(.13f,2.38f,.03f);
        var crown=new Vector3(.55f,3.52f,-.19f);
        // The garden elder leans away from the ring. Its main crown breaks
        // up the western paving while the low split reaches over the yard.
        Vector3 Lean(Vector3 p)=>elder?p+new Vector3(-.59f,0,.18f)*(p.Y-fork.Y):p;
        float trunk=elder?1.47f:1;
        Limb(12,(foot,.47f*trunk),(new(.014f,.31f,0),.32f*trunk),
            (knee,.24f*trunk),(fork,.27f*trunk),(Lean(fork.Lerp(crown,.53f)),.19f*trunk),(Lean(crown),.125f*trunk));
        for(int i=0;i<7;i++)
        {
            var d=Ray(i*2.4f);
            Limb(5,(Vector3.Up*.57f,.17f),(d*.41f+Vector3.Up*.12f,.14f),(d*Rand(.63f,1.12f),.027f));
        }
        var blossom=new Color("ffebff").SrgbToLinear();
        var leaf=new Color("7baf57").SrgbToLinear();
        leaf.A=0;
        for(int i=0;i<11;i++)
        {
            float a=i*2.4f+Rand(-.29f,.29f);
            var direction=Ray(a);
            var start=i<6?fork:crown;
            var elbow=start+direction*Rand(.79f,1.69f)+Vector3.Up*Rand(.45f,1.3f);
            var tip=elbow+Ray(a+Rand(-.47f,.47f))*Rand(1.17f,2.24f)+Vector3.Up*Rand(.45f,1.59f);
            var joint=elbow.Lerp(tip,.51f)+Vector3.Down*.18f;
            Limb(7,(Lean(start),.164f),(Lean(elbow),.112f),(Lean(joint),.083f),(Lean(tip),.024f));
            var tint=green?leaf:new Color(1f,Rand(.65f,.98f),Rand(.74f,1));
            for(int j=0;j<7;j++)
            {
                var from=j<3?elbow.Lerp(joint,j/3f):joint.Lerp(tip,(j-3)/3f);
                var end=from+Ray(a+j*2.4f)*Rand(.41f,1.09f)+Vector3.Up*Rand(.34f,1.14f);
                var mid=from.Lerp(end,.50f)+direction*.17f;
                Limb(4,(Lean(from),.054f),(Lean(mid),.032f),(Lean(end),.008f));
                float extent=Rand(.65f,1.05f)*(green?1:1-j*.025f);
                Cluster(Lean(end),extent,green?tint:tint.Lerp(blossom,j*.061f));
            }
        }
        if(!elder)return;

        // Carry a single old, crooked arm out over the yard. The branch
        // first rises above head height, then reaches toward the gate.
        Vector3 shoulder=new(.74f,3.32f,-2.65f);
        Vector3 turn=new(1.9f,3.38f,-6.45f);
        Vector3 hook=new(5.68f,4.51f,-6.88f);
        Vector3 bend=new(7.9f,5.10f,-6.61f);
        Vector3 point=new(12.55f,5.94f,-6.78f);
        (Vector3 Point,float Radius)[] arm=[
            (fork,.38f),(shoulder,.32f),(new(1.19f,3.46f,-5.42f),.28f),(turn,.29f),
            (new(3.25f,3.54f,-6.81f),.23f),(new(4.89f,4.21f,-6.87f),.215f),
            (hook,.22f),(new(6.85f,4.97f,-6.66f),.157f),(bend,.136f),
            (new(8.81f,5.09f,-6.88f),.118f),(new(9.49f,5.23f,-6.87f),.091f),
            (new(10.68f,5.48f,-6.54f),.068f),(new(11.35f,5.54f,-6.49f),.041f),(point,.012f)];
        Limb(12,arm);
        for(int i=0;i<46;i++)
        {
            float t=3+i*(arm.Length-4)/46f;
            int k=(int)t;
            var from=arm[k].Point.Lerp(arm[k+1].Point,t-k);
            var dir=Ray(i*2.4f);
            var end=from+dir*Rand(.31f,.98f)+Vector3.Up*Rand(-.16f,.91f)+Vector3.Right*.24f;
            var bow=Vector3.Right*.073f+Vector3.Down*.087f;
            Limb(5,(from,.035f),(from.Lerp(end,.31f)+bow,.023f),(from.Lerp(end,.65f)+bow,.014f),(end,.005f));
            Cluster(end,Rand(.32f,.62f),blossom,12);
        }
        // A slender split hangs below the arm, picking up light against
        // the dark wood without crossing the crest of the procession gate.
        Vector3 split=new(9.44f,5.02f,-6.44f);
        Vector3 fringe=new(10.64f,4.91f,-6.21f);
        Limb(6,(arm[9].Point,.055f),(split,.037f),(new(10.1f,5.03f,-6.18f),.028f),(fringe,.006f));
        Cluster(split,.48f,blossom);
        Cluster(split.Lerp(fringe,.45f),.53f,blossom);
        Cluster(fringe,.37f,blossom);
        Vector3 low=new(6.76f,4.08f,-7.04f);
        Vector3 crook=new(7.64f,4.36f,-6.94f);
        Vector3 trail=new(8.32f,4.68f,-6.92f);
        Vector3 floret=new(9.28f,4.43f,-6.87f);
        Limb(9,(arm[5].Point,.175f),(new(5.87f,3.96f,-7.06f),.132f),
            (low,.108f),(new(7.15f,4.38f,-7.05f),.092f),(crook,.076f),
            (new(7.98f,4.64f,-6.83f),.058f),(trail,.043f),(floret,.009f));
        Vector3 whisker=new(8.11f,4.04f,-6.43f);
        Limb(5,(crook,.044f),(new(7.88f,4.12f,-6.74f),.018f),(whisker,.006f));
        Cluster(whisker,.31f,blossom,11);
        Cluster(low,.49f,blossom);
        Cluster(trail,.34f,blossom,12);
        Cluster(floret,.46f,blossom);
        var top=new Vector3(13.53f,5.46f,-6.63f);
        var bud=new Vector3(14.58f,5.35f,-6.45f);
        var tail=new Vector3(15.25f,5.28f,-6.54f);
        Limb(5,(point,.024f),(top,.015f),(top.Lerp(bud,.55f)+Vector3.Up*.09f,.011f),(bud,.009f),(tail,.004f));
        Cluster(point,.46f,blossom);
        Cluster(top,.39f,blossom);
        Cluster(bud,.40f,blossom);
        Cluster(tail,.28f,blossom,10);
        var droop=new Vector3(12.37f,5.37f,-6.62f);
        var rise=new Vector3(13.02f,5.48f,-6.67f);
        Limb(5,(arm[12].Point,.027f),(new(11.86f,5.41f,-6.73f),.019f),(droop,.014f),(rise,.005f));
        Cluster(droop,.37f,blossom);
        Cluster(rise,.34f,blossom);
    }
}
