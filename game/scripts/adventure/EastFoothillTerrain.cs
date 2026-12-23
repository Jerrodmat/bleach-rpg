using Godot;

namespace Adventure;

public partial class WorldArt
{
    // One optional nonquest Rukongai cell. Captured per ordinary realm-1
    // world; off by default until actual rendered quality and performance QA.
    internal static bool EastFoothillTerrainRequested=OS.GetCmdlineUserArgs().Contains("rukongai-east-foothill");
    private bool eastFoothillTerrain;
    private const int FoothillN=65;
    private const float FoothillStep=2;
    private static readonly Vector3 FoothillCenter=new(512,0,0);
    // Millimetre heights, rounded DOWN from conservative clearance envelopes
    // against actual authored cell (4,0) native footprints. Sparse rows include
    // explicit zeros; all omitted samples are the exact prior flat floor.
    private static readonly (int Start,ushort[] Millimetres)[] FoothillRows=
    [
        (264, [919, 1067, 1096, 1274, 1451, 1480, 1480, 1480, 1480, 1480, 1480, 1451, 1274, 1096, 1068, 1067, 919, 0, 0, 0, 0, 770]),
        (332, [1478, 2602, 2928, 2959, 2959, 2959, 2959, 2928, 2602, 1478]),
        (397, [1480, 2928, 4082, 4408, 4439, 4439, 4408, 4082, 2928, 1480]),
        (462, [1480, 2959, 4408, 5562, 5888, 5887, 5562, 4409, 2959, 1480, 0, 0, 0, 0, 1107, 1362, 1433, 1125]),
        (527, [1480, 2959, 4439, 5888, 6996, 6936, 5895, 4439, 2960, 1480, 0, 0, 0, 0, 1186, 1944, 2469, 1480]),
        (592, [1480, 2960, 4439, 5895, 6958, 6547, 5794, 4616, 3309, 2093, 1216, 0, 0, 0, 0, 1480, 2646, 2093, 1216]),
        (657, [1480, 2960, 4438, 5765, 6115, 5336, 4680, 4271, 3796, 2793, 1462, 0, 0, 0, 0, 1480, 2717, 2575, 1444]),
        (722, [1480, 2960, 4438, 5635, 5289, 4186, 3309, 2960, 2902, 2596, 1450, 0, 0, 0, 0, 1479, 2636, 2093, 1216]),
        (787, [1480, 2960, 4437, 5546, 4680, 3309, 2093, 1360, 1480, 1450, 1154, 0, 0, 0, 0, 1360, 2569, 1480]),
        (852, [1480, 2960, 4437, 5509, 4439, 2960, 1360, 0, 0, 0, 0, 1154, 1450, 1480, 1360, 2093, 2643, 1479]),
        (917, [1480, 2960, 4437, 5505, 4437, 2960, 1480, 0, 0, 0, 0, 1450, 2602, 2929, 2960, 3201, 2799, 1480]),
        (982, [1480, 2960, 4437, 5505, 4437, 2960, 1480, 0, 0, 0, 0, 1480, 2928, 4082, 4385, 4117, 2936, 1480]),
        (1047, [1480, 2960, 4437, 5505, 4437, 2960, 1480, 0, 0, 0, 0, 1480, 2959, 4407, 5355, 4407, 2960, 1480]),
        (1112, [1480, 2960, 4437, 5505, 4437, 2960, 1480, 0, 0, 0, 0, 1480, 2959, 4436, 5508, 4439, 2960, 1480]),
        (1177, [1480, 2960, 4437, 5505, 4437, 2960, 1480, 0, 0, 0, 0, 1480, 2960, 4437, 5534, 4628, 3279, 2079, 1198]),
        (1242, [1480, 2960, 4437, 5505, 4437, 2960, 1480, 0, 0, 0, 0, 1480, 2960, 4437, 5534, 4628, 3279, 2079, 1198]),
        (1307, [1480, 2959, 4437, 5504, 4437, 2959, 1480, 0, 0, 0, 0, 1480, 2959, 4436, 5508, 4439, 2960, 1480]),
        (1372, [1480, 2959, 4425, 5445, 4424, 2959, 1480, 0, 0, 0, 0, 1480, 2959, 4407, 5355, 4407, 2960, 1480]),
        (1437, [1480, 2959, 4344, 5004, 4230, 2936, 1480, 0, 0, 0, 0, 1480, 2928, 4082, 4385, 4124, 2960, 1480]),
        (1502, [1480, 2928, 4044, 4058, 3309, 2650, 1450, 0, 0, 0, 0, 1450, 2602, 2929, 2960, 3236, 3070, 2093, 1216]),
        (1567, [1478, 2602, 2923, 2824, 2093, 1480, 1126, 0, 0, 0, 0, 1125, 1450, 1480, 1480, 2093, 2688, 2492, 1432]),
        (1629, [919, 1067, 1096, 1274, 1451, 1480, 1463, 1216, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1216, 1462, 1449, 1125]),
    ];
    private static float[] EastFoothillHeights()
    {
        var y=new float[FoothillN*FoothillN];
        foreach(var (start,row) in FoothillRows)
            for(int i=0;i<row.Length;i++)y[start+i]=row[i]*.001f;
        return y;
    }
    // Split the original permanent floor into four disjoint rectangular
    // slabs around the one candidate cell. No underlying flat collider.
    // All five shapes keep the same authoritative Architecture owner, which
    // never retires with the existing streamed scenery.
    private static (string Name,float X0,float X1,float Z0,float Z1)[] FoothillOutside(float extent)=>
    [
        ("West",-extent,448,-extent,extent),
        ("East",576,extent,-extent,extent),
        ("North",448,576,-extent,-64),
        ("South",448,576,64,extent)
    ];
    private void MountEastFoothillFloor()
    {
        foreach(var (name,x0,x1,z0,z1) in FoothillOutside(Limit+4))
            _solid.AddChild(new CollisionShape3D{Name="EastFoothillFloor"+name,
                Shape=new BoxShape3D{Size=new(x1-x0,2,z1-z0)},Position=new((x0+x1)*.5f,-1,(z0+z1)*.5f)});
        var heights=new HeightMapShape3D{MapWidth=FoothillN,MapDepth=FoothillN,MapData=EastFoothillHeights()};
        _solid.AddChild(new CollisionShape3D{Name="EastFoothillHeightfield",Shape=heights,
            Transform=new(Basis.FromScale(new(FoothillStep,1,FoothillStep)),FoothillCenter)});
    }
    private void MountEastFoothillSurface(ShaderMaterial originalGround)
    {
        // The old world-space pigment remains unchanged on all outside slabs.
        foreach(var (name,x0,x1,z0,z1) in FoothillOutside(Limit+130))
            AddChild(new MeshInstance3D{Name="EastFoothillPlane"+name,
                Position=new((x0+x1)*.5f,0,(z0+z1)*.5f),
                Mesh=new PlaneMesh{Size=new(x1-x0,z1-z0),Material=originalGround}});
        var y=EastFoothillHeights();
        var vertices=new Vector3[y.Length];var normals=new Vector3[y.Length];
        for(int z=0;z<FoothillN;z++)for(int x=0;x<FoothillN;x++)
        {
            int i=z*FoothillN+x;
            vertices[i]=new(x*FoothillStep-64,y[i],z*FoothillStep-64);
            int left=Math.Max(0,x-1),right=Math.Min(FoothillN-1,x+1),
                top=Math.Max(0,z-1),bottom=Math.Min(FoothillN-1,z+1);
            float dx=(y[z*FoothillN+right]-y[z*FoothillN+left])/((right-left)*FoothillStep);
            float dz=(y[bottom*FoothillN+x]-y[top*FoothillN+x])/((bottom-top)*FoothillStep);
            normals[i]=new Vector3(-dx,1,-dz).Normalized();
        }
        // Same exact diagonal as Jolt's native heightfield. The shared grid
        // describes both collision and visible surface; no alternate LOD hull.
        var indices=new int[(FoothillN-1)*(FoothillN-1)*6];int f=0;
        for(int z=0;z<FoothillN-1;z++)for(int x=0;x<FoothillN-1;x++)
        {
            int i=z*FoothillN+x;
            indices[f++]=i;indices[f++]=i+1;indices[f++]=i+FoothillN;
            indices[f++]=i+1;indices[f++]=i+FoothillN+1;indices[f++]=i+FoothillN;
        }
        using var arrays=new Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=vertices;arrays[(int)Mesh.ArrayType.Normal]=normals;
        arrays[(int)Mesh.ArrayType.Index]=indices;
        var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        AddChild(new MeshInstance3D{Name="EastFoothillTerrain",Position=FoothillCenter,Mesh=mesh,
            MaterialOverride=new ShaderMaterial{Shader=GD.Load<Shader>("res://shaders/rukongai_foothill.gdshader")}});
    }
}
