using Godot;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace Adventure;

public partial class WorldArt
{
    // One bounded terrain-first Hueco experiment, off by default until real
    // GPU review. No save/network/story/reward state, captured per world.
    internal static bool HuecoSandseaTerrainRequested=OS.GetCmdlineUserArgs().Contains("hueco-sandsea-terrain");
    private bool huecoSandseaTerrain;
    private const int SandseaN=129, SandseaTileN=65;
    private const float SandseaX=576,SandseaZ=320,SandseaStep=2;
    private static bool SandseaTerrainCell(Vector2I p)=>(p.X is 5 or 6)&&(p.Y is 3 or 4);
    // Exact offline sample payload, little-endian float32; SHA256
    // dcd34ffdb734fafd58e957f799c27d52fb00028a89a69dd763d7f940da442ec1.
    // Compressed only for source size; decode lazily only in opt-in worlds.
    private static readonly Lazy<float[]> SandseaSamples=new(DecodeSandseaSamples);
    private static float[] DecodeSandseaSamples()
    {
        byte[] bytes=new byte[SandseaN*SandseaN*4];
        using var source=new MemoryStream(Convert.FromBase64String(SandseaEncodedSamples));
        using var zip=new ZLibStream(source,CompressionMode.Decompress);
        zip.ReadExactly(bytes);
        if(zip.ReadByte()!=-1)throw new InvalidDataException("Unexpected Hueco sandsea sample length");
        float[] y=new float[SandseaN*SandseaN];
        for(int i=0;i<y.Length;i++)y[i]=BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(i*4,4));
        return y;
    }
    private static float HuecoSandseaHeight(float wx,float wz)
    {
        float x=Mathf.Clamp((wx-SandseaX)/SandseaStep,0,SandseaN-1),z=Mathf.Clamp((wz-SandseaZ)/SandseaStep,0,SandseaN-1);
        int i=Math.Min(SandseaN-2,Mathf.FloorToInt(x)),j=Math.Min(SandseaN-2,Mathf.FloorToInt(z));
        float u=x-i,v=z-j;var y=SandseaSamples.Value;int a=j*SandseaN+i;
        float h0=y[a],h1=y[a+1],h2=y[a+SandseaN],h3=y[a+SandseaN+1];
        return u+v<=1?h0+(h1-h0)*u+(h2-h0)*v:h3+(h2-h3)*(1-u)+(h1-h3)*(1-v);
    }
    // Same old physical and visible world extent, exactly four nonoverlapping
    // slabs around the new domain. No flat plane or collider below the dune.
    private static (string Name,float X0,float X1,float Z0,float Z1)[] SandseaOutside(float extent)=>
    [
        ("West",-extent,576,-extent,extent),
        ("East",832,extent,-extent,extent),
        ("North",576,832,-extent,320),
        ("South",576,832,576,extent)
    ];
    private static Vector3 SandseaCenter(int ix,int iz)=>new(640+128*ix,0,384+128*iz);
    private static string SandseaKey(int ix,int iz)=>$"{5+ix}_{3+iz}";
    private static float[] SandseaTileSamples(int ix,int iz)
    {
        var y=SandseaSamples.Value;var tile=new float[SandseaTileN*SandseaTileN];
        for(int z=0;z<SandseaTileN;z++)Array.Copy(y,(z+iz*64)*SandseaN+ix*64,tile,z*SandseaTileN,SandseaTileN);
        return tile;
    }
    private void MountHuecoSandseaFloor()
    {
        foreach(var (name,x0,x1,z0,z1) in SandseaOutside(Limit+4))
            _solid.AddChild(new CollisionShape3D{Name="SandseaFloor"+name,
                Position=new((x0+x1)*.5f,-1,(z0+z1)*.5f),Shape=new BoxShape3D{Size=new(x1-x0,2,z1-z0)}});
        // Four edge-identical heightfields, each one nonoverlapping cell
        // domain. Architecture owns all four permanently, avoiding holes
        // under the real district streamer's independent scenery retirement.
        for(int iz=0;iz<2;iz++)for(int ix=0;ix<2;ix++)
        {
            var shape=new HeightMapShape3D{MapWidth=SandseaTileN,MapDepth=SandseaTileN,MapData=SandseaTileSamples(ix,iz)};
            _solid.AddChild(new CollisionShape3D{Name="SandseaHeightfield_"+SandseaKey(ix,iz),Shape=shape,
                Transform=new(Basis.FromScale(new(2,1,2)),SandseaCenter(ix,iz))});
        }
    }
    private void MountHuecoSandseaSurface(ShaderMaterial originalGround)
    {
        foreach(var (name,x0,x1,z0,z1) in SandseaOutside(Limit+130))
            AddChild(new MeshInstance3D{Name="SandseaPlane"+name,Position=new((x0+x1)*.5f,0,(z0+z1)*.5f),
                Mesh=new PlaneMesh{Size=new(x1-x0,z1-z0),Material=originalGround}});
        var height=SandseaSamples.Value;
        for(int iz=0;iz<2;iz++)for(int ix=0;ix<2;ix++)
        {
            var v=new Vector3[SandseaTileN*SandseaTileN];var n=new Vector3[v.Length];
            for(int z=0;z<SandseaTileN;z++)for(int x=0;x<SandseaTileN;x++)
            {
                int a=z*SandseaTileN+x,gx=x+ix*64,gz=z+iz*64;
                v[a]=new(x*SandseaStep-64,height[gz*SandseaN+gx],z*SandseaStep-64);
                // Derive normals across the entire continuous source grid,
                // never independently at a tile edge. Lighting stays seamless.
                int l=Math.Max(0,gx-1),r=Math.Min(SandseaN-1,gx+1),t=Math.Max(0,gz-1),b=Math.Min(SandseaN-1,gz+1);
                float dx=(height[gz*SandseaN+r]-height[gz*SandseaN+l])/((r-l)*SandseaStep);
                float dz=(height[b*SandseaN+gx]-height[t*SandseaN+gx])/((b-t)*SandseaStep);
                n[a]=new Vector3(-dx,1,-dz).Normalized();
            }
            int[] indices=new int[64*64*6];int f=0;
            for(int z=0;z<64;z++)for(int x=0;x<64;x++)
            {
                int i=z*SandseaTileN+x;
                indices[f++]=i;indices[f++]=i+1;indices[f++]=i+SandseaTileN;
                indices[f++]=i+1;indices[f++]=i+SandseaTileN+1;indices[f++]=i+SandseaTileN;
            }
            using var arrays=new Godot.Collections.Array();arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex]=v;arrays[(int)Mesh.ArrayType.Normal]=n;arrays[(int)Mesh.ArrayType.Index]=indices;
            var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
            // Visible tiles remain core-owned as a single terrain domain
            // even while scenery/props stream. Existing original Hueco
            // material sees actual slope normals; no new render pass.
            AddChild(new MeshInstance3D{Name="SandseaTerrain_"+SandseaKey(ix,iz),Position=SandseaCenter(ix,iz),
                Mesh=mesh,MaterialOverride=originalGround});
        }
    }
    // Terrain-first generic art only, original procedural body and palette.
    // Exact xz samples selected on gentle stable footing and separate rib
    // bases sampled individually along the sandy contour. No new encounter.
    private static readonly (int Kind,int X,int Z,float Value,int SeedOrCount)[] SandseaProps=
    [
        (0, 672, 428, 1.65f, 4903),
        (0, 740, 492, 1.25f, 8117),
        (0, 794, 432, 1.12f, 2251),
        (0, 610, 476, 1.12f, 9923),
        (1, 660, 480, 12f, 0),
        (1, 740, 422, 10f, 0),
        (2, 688, 424, 6f, 6),
        (2, 746, 480, 5f, 5),
        (2, 614, 344, 7f, 7),
    ];
    private void MountHuecoSandseaProps(Vector2I key)
    {
        bool authored=SandseaV2Ready();
        foreach(var (kind,x,z,value,seedOrCount) in SandseaProps)
        {
            var cell=WorldLayout.CellAt(x,z);
            if(cell.X!=key.X||cell.Z!=key.Y)continue;
            Vector3 root=new(x,HuecoSandseaHeight(x,z),z);
            switch(kind)
            {
                case 0:CrystalTree(root,value,seedOrCount,authored:authored);break;
                case 1:BuriedColumn(root,value,authored:authored);break;
                case 2:BrokenSpine(root,seedOrCount,terrainFirst:true,authored:authored);break;
            }
            SandseaPropForQa(key,kind,root,value,seedOrCount);
        }
    }
    private const string SandseaEncodedSamples="""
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
V9lVdpVdZVfZVXb91fX/Ab03Vrs=
""";
}
