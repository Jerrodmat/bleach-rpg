using Godot;
namespace Adventure;

// Real mesh and engine-owned submitted MultiMesh buffers. Headless Dummy
// does not rasterize foliage or expose useful individual instance reads.
public partial class KarakuraTreeArtCheck : Node3D
{
    static void Need(bool v,string why){if(!v)throw new Exception(why);}
    async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    readonly record struct RayHit(bool Found,Vector3 Point);
    RayHit Ray(Vector3 a,Vector3 b)
    {
        using var q=PhysicsRayQueryParameters3D.Create(a,b,1);
        using var result=GetWorld3D().DirectSpaceState.IntersectRay(q);
        return result.Count==0?new(false,Vector3.Zero):new(true,result["position"].AsVector3());
    }
    RayHit[] Paths()=>new[]{
        Ray(new(0,1.1f,8),new(0,1.1f,-60)),
        Ray(new(-10,1.1f,0),new(10,1.1f,0)),
        Ray(new(-9.7f,1.1f,-10),new(-9.7f,1.1f,-60)),
        Ray(new(9.7f,1.1f,-10),new(9.7f,1.1f,-60)),
        Ray(new(-128,1.1f,116),new(-128,1.1f,140)),
        Ray(new(-140,1.1f,128),new(-116,1.1f,128)),
        Ray(new(0,2,0),new(0,-2,0))};
    static (Transform3D,string,bool)[] Shapes(StaticBody3D core)=>core.GetChildren().OfType<CollisionShape3D>()
        .Select(n=>(n.Transform,n.Shape switch{
            BoxShape3D box=>"Box:"+box.Size,
            ConvexPolygonShape3D convex=>"Convex:"+string.Join(";",convex.Points),
            CylinderShape3D cyl=>"Cylinder:"+cyl.Height+":"+cyl.Radius,
            SphereShape3D sphere=>"Sphere:"+sphere.Radius,
            _=>n.Shape?.GetClass().ToString()??"null"},n.Disabled)).ToArray();

    MultiMeshInstance3D[] Batches(StaticBody3D p)=>p.GetChildren().OfType<MultiMeshInstance3D>()
        .Where(m=>m.Name.ToString() is "KarakuraTreeBark" or "KarakuraTreeCanopy").ToArray();
    static Transform3D Pose(float[] buffer,int p)=>new(
        new Basis(new Vector3(buffer[p],buffer[p+4],buffer[p+8]),new Vector3(buffer[p+1],buffer[p+5],buffer[p+9]),
            new Vector3(buffer[p+2],buffer[p+6],buffer[p+10])),
        new Vector3(buffer[p+3],buffer[p+7],buffer[p+11]));
    static Vector3[] Vertices(Mesh mesh)=>mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();

    (float[] Bark,float[] Leaves,ArrayMesh Wood,ArrayMesh Canopy) Inspect(StaticBody3D block,bool core)
    {
        var groups=Batches(block);Need(groups.Length==2,"one bark and one canopy draw batch per block");
        var bark=groups.First(m=>m.Name=="KarakuraTreeBark");
        var tree=groups.First(m=>m.Name=="KarakuraTreeCanopy");
        var wm=(ArrayMesh)bark.Multimesh.Mesh;var lm=(ArrayMesh)tree.Multimesh.Mesh;
        int count=bark.Multimesh.InstanceCount;
        Need(count>=(core?4:18)&&count<=72&&tree.Multimesh.InstanceCount==count&&
             !bark.Multimesh.UseColors&&tree.Multimesh.UseColors&&
             bark.GetChildCount()==0&&tree.GetChildCount()==0&&wm.GetSurfaceCount()==1&&lm.GetSurfaceCount()==1,
             "bounded actual batch topology");
        var a=bark.Multimesh.Buffer;var b=tree.Multimesh.Buffer;
        Need(a.Length==count*12&&b.Length==count*16&&a.All(float.IsFinite)&&b.All(float.IsFinite),
            $"actual engine-owned affine/color payload invalid {a.Length}/{b.Length}");
        var wp=Vertices(wm);var lp=Vertices(lm);
        using var wa=wm.SurfaceGetArrays(0);using var la=lm.SurfaceGetArrays(0);
        var wix=wa[(int)Mesh.ArrayType.Index].AsInt32Array();
        var lix=la[(int)Mesh.ArrayType.Index].AsInt32Array();
        var leafUv=la[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var leafN=la[(int)Mesh.ArrayType.Normal].AsVector3Array();
        Need(wp.Length==755&&lp.Length==1472&&wix.Length==2682&&lix.Length==2208&&
            leafUv.Length==lp.Length&&leafN.Length==lp.Length&&leafN.All(n=>n.LengthSquared()>.9f)&&
            wp.Concat(lp).All(v=>float.IsFinite(v.X+v.Y+v.Z)),
            $"actual detailed tree mesh budget: bark {wp.Length}/{wix.Length/3}, blossom {lp.Length}/{lix.Length/3}");
        float Radius(Vector3 p)=>new Vector2(p.X,p.Z).Length();
        Need(wp.Any(p=>p.Y>4.4f&&Radius(p)>1.5f)&&lp.Any(p=>p.Y>5.3f)&&lp.Any(p=>Radius(p)>2.4f)&&
             lp.Max(Radius)<4.05f&&lp.Max(p=>p.Y)<7.35f&&lp.Min(p=>p.Y)>2.55f,
             "actual forked street form not tall/open or too large for the old crown");
        Need(wm.SurfaceGetMaterial(0) is ShaderMaterial wood&&wood.Shader?.ResourcePath=="res://shaders/society_bark.gdshader"&&
            lm.SurfaceGetMaterial(0) is ShaderMaterial leaves&&leaves.Shader?.ResourcePath=="res://shaders/society_spray.gdshader",
            "original painted foliage/bark material routing lost");
        var foliage=(ShaderMaterial)lm.SurfaceGetMaterial(0);
        var atlas=foliage.GetShaderParameter("blossom").AsGodotObject() as Texture2D;
        Need(atlas!=null,"existing original blossom texture not bound to actual canopy material");
        using(var image=atlas!.GetImage()){
            Need(image!=null&&!image.IsEmpty(),"bound foliage atlas has no decoded image");
            if(image!.IsCompressed())Need(image.Decompress()==Error.Ok,"bound foliage atlas decompress failed");
            // Godot 4.8 ImageTexture.HasMipmaps() is a misleading proxy;
            // SocietyTexture generates mipmaps on Image before creating it.
            // Validate the actual decoded mip chain and the authored cutout.
            Need(image.GetSize()==new Vector2I(1254,1254)&&image.HasMipmaps()&&image.GetMipmapCount()==10&&
                image.DetectAlpha()!=Image.AlphaMode.None&&!image.IsInvisible(),
                $"bound foliage decoded {image.GetSize()} alpha={image.DetectAlpha()} mip_count={image.GetMipmapCount()} proxy_mips={atlas.HasMipmaps()}");
            int clear=0,opaque=0,checks=0;
            for(int y=9;y<1254;y+=31)for(int x=11;x<1254;x+=31){
                float alpha=image.GetPixel(x,y).A;
                if(alpha<=.06f)clear++;
                if(alpha>=.94f)opaque++;
                checks++;
            }
            Need(clear>checks/2&&opaque>checks/5,
                $"bound original foliage cutout coverage changed: clear={clear}, opaque={opaque}, samples={checks}");
            GD.Print($"KARAKURA FOLIAGE decoded {image.GetSize()} alpha={image.DetectAlpha()} mip_count={image.GetMipmapCount()} proxy_mips={atlas.HasMipmaps()}, clear={clear}, opaque={opaque}, samples={checks}");
        }

        int pink=0,green=0;
        var collisions=block.GetChildren().OfType<CollisionShape3D>().Where(n=>n.Shape is BoxShape3D box&&
            Mathf.Abs(box.Size.X-box.Size.Z)<.0001f&&Mathf.Abs(box.Size.X-.45f*(box.Size.Y/2.53f))<.0001f).ToArray();
        for(int i=0;i<count;i++)
        {
            var w=Pose(a,i*12);var f=Pose(b,i*16);
            Need(w.IsEqualApprox(f),"canopy/bark transform diverged");
            Need(collisions.Any(n=>{
                var height=((BoxShape3D)n.Shape).Size.Y;
                return (n.Transform.Origin-Vector3.Up*height*.5f).DistanceTo(w.Origin)<.002f;
            }),"new real tree no longer rooted at original walking collider");
            Need(b[i*16+12]>=0&&b[i*16+12]<=1&&b[i*16+13]>=0&&b[i*16+13]<=1&&b[i*16+14]>=0&&b[i*16+14]<=1&&
                (b[i*16+15]==0||b[i*16+15]==1),"invalid actual species tint");
            if(b[i*16+15]==1)pink++;else green++;
            foreach(var point in wp)
                Need(bark.CustomAabb.HasPoint(w*point),"ink branch outside actual culling bounds");
            foreach(var point in lp)
                Need(tree.CustomAabb.HasPoint(f*point),"cutout crown outside actual culling bounds");
            // The four crossing trees may cast over the avenue, never
            // introduce foliage on the ordinary walk sightline below 3m.
            if(core&&Mathf.Abs(Mathf.Abs(w.Origin.X)-13)<.02f&&Mathf.Abs(Mathf.Abs(w.Origin.Z)-13)<.02f)
                Need(lp.Select(p=>f*p).All(p=>p.Y>3||Mathf.Abs(p.X)>8.1f&&Mathf.Abs(p.Z)>8.1f),
                    "low branch entered main street sightline");
        }
        Need(pink>0&&green>0,"same batch lacks both visible species");
        GD.Print($"KARAKURA TREES {block.Name} {count} real roots, {pink} sakura/{green} leaf, {wp.Length+lp.Length} packed verts, {(wix.Length+lix.Length)/3} tris/tree, two authored batches");
        return(a,b,wm,lm);
    }
    public override async void _Ready()
    {
        bool prior=WorldArt.TownTreeArtEnabled;
        try{
            WorldArt.TownTreeArtEnabled=false;
            var old=new WorldArt();AddChild(old);old.Build(0);await Frames();
            old.Stream(new(-128,0,128),Vector3.Zero);await Frames();
            var oldCore=old.GetNode<StaticBody3D>("Architecture");
            var oldGarden=old.GetNode<StaticBody3D>("Block_-1_1");
            Need(Batches(oldCore).Length==0&&Batches(oldGarden).Length==0,"classic tree fallback unexpectedly replaced");
            var priorCore=Shapes(oldCore);var priorGarden=Shapes(oldGarden);var oldPaths=Paths();
            Need(priorCore.Length>100&&priorGarden.Length>80&&!oldPaths[0].Found&&!oldPaths[1].Found&&oldPaths[^1].Found,
                "existing crossing/streamed world fixture");
            old.QueueFree();await Frames(6);

            WorldArt.TownTreeArtEnabled=true;
            var world=new WorldArt();AddChild(world);world.Build(0);await Frames();
            world.Stream(new(-128,0,128),Vector3.Zero);await Frames();
            var core=world.GetNode<StaticBody3D>("Architecture");
            var garden=world.GetNode<StaticBody3D>("Block_-1_1");
            var c=Inspect(core,true);var g=Inspect(garden,false);
            Need(c.Wood==g.Wood&&c.Canopy==g.Canopy,"not sharing original mesh resources across cells");
            Need(priorCore.SequenceEqual(Shapes(core))&&priorGarden.SequenceEqual(Shapes(garden))&&
                oldPaths.Zip(Paths(),(a,b)=>a.Found==b.Found&&(!a.Found||a.Point.DistanceTo(b.Point)<.002f)).All(x=>x),
                "old tree or surrounding collider/RNG/road geometry changed");
            var nodes=Batches(garden);var coreNodes=Batches(core);
            world.Stream(new(0,0,-640),Vector3.Zero);await Frames(6);
            Need(nodes.All(n=>!GodotObject.IsInstanceValid(n))&&Batches(core).SequenceEqual(coreNodes),
                "streamed tree batches did not retire or core duplicated");
            world.Stream(new(-128,0,128),Vector3.Zero);await Frames(6);
            var revived=world.GetNode<StaticBody3D>("Block_-1_1");var r=Inspect(revived,false);
            Need(r.Bark.SequenceEqual(g.Bark)&&r.Leaves.SequenceEqual(g.Leaves)&&r.Wood==g.Wood&&r.Canopy==g.Canopy&&
                priorGarden.SequenceEqual(Shapes(revived)),
                "streamed tree seed/payload/colliders diverged on actual revisit");
            world.QueueFree();await Frames(6);
            Need(coreNodes.All(n=>!GodotObject.IsInstanceValid(n)),"core foliage escaped world lifetime");
            GD.Print("PASS standard Karakura natural street and Iris Garden trees, engine-owned buffers, exact original colliders + 7 real road rays, two batches and shared source LOD/texture, streamed retirement/revisit.");
            GetTree().Quit();
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{WorldArt.TownTreeArtEnabled=prior;}
    }
}
