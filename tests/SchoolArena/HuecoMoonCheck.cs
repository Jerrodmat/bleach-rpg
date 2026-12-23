using Godot;
using System;
using System.Linq;

namespace Adventure;

public partial class HuecoMoonCheck : Node3D
{
    private static void Check(bool pass,string detail)
    {
        if(!pass)throw new InvalidOperationException(detail);
    }

    private readonly record struct RayHit(bool Hit,Vector3 At,Vector3 Normal,
        ulong Collider,int Shape,bool Terrain);

    private RayHit Cast(Vector3 from,Vector3 to)
    {
        using var query=PhysicsRayQueryParameters3D.Create(from,to,1);
        using var result=GetWorld3D().DirectSpaceState.IntersectRay(query);
        if(result.Count==0)return default;
        var collider=result["collider"].AsGodotObject() as CollisionObject3D
            ?? throw new InvalidOperationException("Physics ray returned unexpected collider");
        int shape=result["shape"].AsInt32();
        var owner=collider.ShapeOwnerGetOwner(collider.ShapeFindOwner(shape));
        return new(true,result["position"].AsVector3(),result["normal"].AsVector3(),
            collider.GetInstanceId(),shape,owner is CollisionShape3D cs && cs.Shape is ConcavePolygonShape3D);
    }

    static Image ReadVistaPixels(Texture2D texture,string label)
    {
        Check(texture.GetWidth()==HuecoVista.Width && texture.GetHeight()==HuecoVista.Height,
            $"{label}: wrong texture size {texture.GetWidth()}x{texture.GetHeight()}");
        var image=texture.GetImage();
        Check(image!=null && !image.IsEmpty(),$"{label}: actual texture image unavailable");
        if(image!.IsCompressed())Check(image.Decompress()==Error.Ok,$"{label}: texture image decompress");
        // 1920x640 -> 960x320 -> ... -> 1x1, ten downsample levels.
        Check(image.GetWidth()==HuecoVista.Width && image.GetHeight()==HuecoVista.Height &&
            image.DetectAlpha()!=Image.AlphaMode.None && !image.IsInvisible() &&
            image.HasMipmaps() && image.GetMipmapCount()==10,
            $"{label}: actual image size={image.GetWidth()}x{image.GetHeight()}, alpha={image.DetectAlpha()}, mip_count={image.GetMipmapCount()}");
        return image;
    }

    static void CheckVistaResource(ShaderMaterial sky,string mode)
    {
        var vista=HuecoVista.Get();
        var expected=mode switch
        {
            "vista-imported"=>HuecoVista.Source.Imported,
            "vista-raw"=>HuecoVista.Source.Raw,
            _=>HuecoVista.Source.None
        };
        Check(vista.LoadedFrom==expected,$"Vista actual source={vista.LoadedFrom}; expected={expected}");
        Check(sky.GetShaderParameter("hueco_vista_enabled").AsBool()==(expected!=HuecoVista.Source.None),"Vista enabled state");
        // Missing and wrong-layout raw paths must gracefully return no asset,
        // not a white placeholder or a thrown exception.
        Check(HuecoVista.Load("res://art/hueco/__missing_vista__.png").LoadedFrom==HuecoVista.Source.None,"Missing fallback");
        Check(HuecoVista.Load("res://art/society/ridge.png",false).LoadedFrom==HuecoVista.Source.None,"Wrong-layout fallback");
        if(expected==HuecoVista.Source.None)
        {
            Check(vista.Texture==null && HuecoVista.Get().Texture==null,"Missing cache returned texture");
            GD.Print("HUECO VISTA FALLBACK PASS (procedural only)");
            return;
        }
        var tex=vista.Texture!;
        using var uploaded=ReadVistaPixels(tex,"bound");
        // In Godot 4.8 the ImageTexture class keeps mipmaps internally but
        // does not override Texture2D.has_mipmaps(). CompressedTexture2D's
        // has_alpha() likewise always returns false. Test the actual decoded
        // texture image from RenderingServer instead, not those proxy flags.
        GD.Print($"HUECO VISTA BOUND proxy alpha={tex.HasAlpha()} mipmaps={tex.HasMipmaps()} actual alpha={uploaded.DetectAlpha()} mip_count={uploaded.GetMipmapCount()}");
        using var boundValue=sky.GetShaderParameter("hueco_vista");
        var bound=boundValue.AsGodotObject() as Texture2D;
        Check(bound?.GetInstanceId()==tex.GetInstanceId() &&
            HuecoVista.Get().Texture?.GetInstanceId()==tex.GetInstanceId(),"Vista binding/cache identity");
        // This intentionally bypasses imports using the same tracked asset.
        // The production loader also automatically takes this path if the
        // resource does not exist as an imported Texture2D.
        var raw=HuecoVista.Load(HuecoVista.AssetPath,false);
        Check(raw.LoadedFrom==HuecoVista.Source.Raw && raw.Texture!=null,"Raw PNG fallback");
        // The forced-raw QA texture is independently created and never
        // bound to a scene. It, unlike the production cached texture, is
        // exclusively owned by this method and can be disposed.
        Check(raw.Texture!.GetInstanceId()!=tex.GetInstanceId(),"Raw comparator aliased cached texture");
        using var rawTexture=raw.Texture!;
        using var rawUploaded=ReadVistaPixels(rawTexture,"raw");
        GD.Print($"HUECO VISTA CACHE LIFETIME cached={tex.GetClass()}:{tex.GetInstanceId()} refcount={tex.GetReferenceCount()} raw={rawTexture.GetClass()}:{rawTexture.GetInstanceId()} refcount={rawTexture.GetReferenceCount()}");
        for(int i=0;i<32;i++)
            Check(HuecoVista.Get().Texture?.GetInstanceId()==tex.GetInstanceId(),"Vista cache replaced during repeat access");
        GD.Print($"HUECO VISTA RAW proxy alpha={rawTexture.HasAlpha()} mipmaps={rawTexture.HasMipmaps()} actual alpha={rawUploaded.DetectAlpha()} mip_count={rawUploaded.GetMipmapCount()}");
        using var pixels=new Image();
        Check(pixels.LoadPngFromBuffer(Godot.FileAccess.GetFileAsBytes(HuecoVista.AssetPath))==Error.Ok,
            "Reviewed asset PNG");
        Check(pixels.GetWidth()==HuecoVista.Width && pixels.GetHeight()==HuecoVista.Height &&
            pixels.DetectAlpha()!=Image.AlphaMode.None,"Reviewed asset dimensions/alpha");
        // Quantitative source and actual uploaded texture composition check,
        // not a shader image test. Alpha must survive both import and the
        // raw upload. Lossless import + edge fixing preserve alpha values.
        float Mean(Image image,float h)
        {
            float v=Math.Clamp(.92f-3.5f*h,.001f,.999f);
            float coverage=Mathf.SmoothStep(-.055f,-.01f,h)*(1-Mathf.SmoothStep(.135f,.215f,h));
            int y=Math.Clamp((int)(v*HuecoVista.Height),0,HuecoVista.Height-1);
            float sum=0;
            for(int i=0;i<64;i++)sum+=image.GetPixel((i*HuecoVista.Width+HuecoVista.Width/2)/64,y).A;
            return sum/64*coverage*.65f;
        }
        foreach(var image in new[]{pixels,uploaded,rawUploaded})
        {
            Check(Mean(image,0)>.15f && Mean(image,.07f)>.01f &&
                Mean(image,.15f)<.03f && Mean(image,.27f)==0,"Vista source/uploaded UV skyline mask");
        }
        // All 64x16 sample alphas across the full image must survive both
        // paths, not merely the average horizon coverage. One byte allows
        // harmless conversion roundoff but rejects lost/masked alpha.
        for(int y=0;y<16;y++)
            for(int x=0;x<64;x++)
            {
                int u=(x*HuecoVista.Width+HuecoVista.Width/2)/64;
                int v=(y*HuecoVista.Height+HuecoVista.Height/2)/16;
                float alpha=pixels.GetPixel(u,v).A;
                Check(Mathf.Abs(uploaded.GetPixel(u,v).A-alpha)<=1.01f/255 &&
                    Mathf.Abs(rawUploaded.GetPixel(u,v).A-alpha)<=1.01f/255,"Vista uploaded alpha differs from source");
            }
        float horizon=Mean(uploaded,0),low=Mean(uploaded,.07f),upper=Mean(uploaded,.15f),moon=Mean(uploaded,.27f);
        GD.Print($"HUECO VISTA RESOURCE PASS source={expected} raw={raw.Texture!.GetWidth()}x{raw.Texture.GetHeight()} with mipmaps; mask horizon={horizon:F3} low={low:F3} upper={upper:F3} moon={moon:F3}");
    }

    public override async void _Ready()
    {
        try
        {
            var mode=OS.GetCmdlineUserArgs().FirstOrDefault(x=>x.StartsWith("vista-",StringComparison.Ordinal));
            if(mode!=null)Check(mode is "vista-imported" or "vista-raw" or "vista-missing","Unknown vista test mode");
            var world=new WorldArt();
            AddChild(world);
            world.Build(2);
            world.Stream(new Vector3(0,0,-90),Vector3.Zero);
            for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);

            var core=world.GetNode<StaticBody3D>("Architecture");
            var court=world.GetNode<StaticBody3D>("Block_0_-1");
            var ground=world.GetChildren().OfType<MeshInstance3D>()
                .Single(n=>n.Mesh is PlaneMesh plane &&
                    plane.Material is ShaderMaterial sm && sm.Shader.Code.Contains("hueco_moon_art"));
            var material=(ShaderMaterial)((PlaneMesh)ground.Mesh).Material;
            Check(material.GetShaderParameter("hueco_moon_art").AsBool(),"Hueco art default");
            Check(material.Shader.Code.Contains("MODEL_NORMAL_MATRIX*NORMAL"),"World normal missing");
            var environment=world.GetChildren().OfType<WorldEnvironment>().Single().Environment!;
            var sky=(ShaderMaterial)environment.Sky!.SkyMaterial!;
            if(mode!=null)CheckVistaResource(sky,mode);

            MeshInstance3D[] Meshes()=>world.FindChildren("*","MeshInstance3D",true,false)
                .OfType<MeshInstance3D>().Where(n=>!n.IsQueuedForDeletion()&&n.Mesh!=null)
                .OrderBy(n=>n.GetInstanceId()).ToArray();
            var meshes=Meshes();
            var dunes=meshes.Where(n=>n.Mesh is ArrayMesh &&
                n.MaterialOverride?.GetInstanceId()==material.GetInstanceId()).ToArray();
            Check(dunes.Length>=2,"Shared dune material missing");
            var landmark=court.GetNode<MeshInstance3D>("Leviathan");
            Check(landmark.Mesh is ArrayMesh && landmark.MaterialOverride is StandardMaterial3D,
                "Leviathan rib geometry missing or assigned sand shader");
            var canopy=court.GetChildren().OfType<MeshInstance3D>().Single(n=>n.Mesh is PlaneMesh &&
                n.Position.IsEqualApprox(new Vector3(0,27.86f,-162)));
            var pool=court.GetChildren().OfType<MeshInstance3D>().Single(n=>n.Mesh is CylinderMesh &&
                n.Position.IsEqualApprox(new Vector3(0,.03f,-170)));
            Check(canopy.MaterialOverride is ShaderMaterial c && c.Shader.Code.Contains("float beam=") &&
                pool.MaterialOverride is ShaderMaterial p && p.Shader.Code.Contains("float crest="),
                "False sky or Pale Court pool materials missing");
            Check(canopy.MaterialOverride!.GetInstanceId()!=material.GetInstanceId() &&
                pool.MaterialOverride!.GetInstanceId()!=material.GetInstanceId(),"Palace material replaced");

            var visits=RealmVisits.For(2);
            var questPoints=visits.Select(v=>v.Point).ToArray();
            Check(questPoints.SequenceEqual(new Vector3[]{new(-38,0,-41),new(38,0,-94),new(0,0,-170)}),
                "Authored Quartz / Ribs / Pale Court positions changed");
            Check(core.GetChildren().OfType<CollisionShape3D>().Any(n=>
                n.Position.DistanceTo(new Vector3(-48,5,-53))<2),"Quartz Hollow tree collision missing");
            Check(core.GetChildren().OfType<MultiMeshInstance3D>().Any(n=>n.Multimesh?.InstanceCount>0),
                "Quartz Hollow native world batches missing");

            // Capture all extant meshes/batches and physics shapes, not just counts.
            var meshSnapshot=meshes.Select(n=>(n.GetInstanceId(),n.Mesh!.GetInstanceId(),
                n.MaterialOverride?.GetInstanceId()??0UL,n.GlobalTransform,n.Mesh.GetAabb(),n.Visible)).ToArray();
            var batchSnapshot=Batches();
            var colliderSnapshot=Colliders();
            Check(colliderSnapshot.Length>30,"Expected actual native world collision geometry");

            // Select two actual raised triangle centers from the hand-built
            // origin dunes. Interior triangle centroids avoid edge ambiguity.
            var dune=core.GetChildren().OfType<MeshInstance3D>()
                .Single(n=>n.Mesh is ArrayMesh &&
                    n.MaterialOverride?.GetInstanceId()==material.GetInstanceId());
            var faces=dune.Mesh!.GetFaces();
            var centers=Enumerable.Range(0,faces.Length/3).Select(i=>
                dune.ToGlobal((faces[3*i]+faces[3*i+1]+faces[3*i+2])/3f))
                .Where(v=>v.Y>.3f).ToArray();
            Vector3 crestA=centers.Where(v=>v.X>0&&v.Z>0).OrderByDescending(v=>v.Y).First();
            Vector3 crestB=centers.Where(v=>v.X>0&&v.Z<0).OrderByDescending(v=>v.Y).First();
            // Exactly nine native rays: three quest-floor contacts, two
            // actual dune triangle contacts, two clear gate lanes, gate post
            // and wall obstruction. Quest markers are Expedition-owned and
            // not spawned by this world-only fixture.
            var rays=new (Vector3 From,Vector3 To)[]
            {
                (questPoints[0]+Vector3.Up*1.2f,questPoints[0]-Vector3.Up*2),
                (questPoints[1]+Vector3.Up*1.2f,questPoints[1]-Vector3.Up*2),
                (questPoints[2]+Vector3.Up*1.2f,questPoints[2]-Vector3.Up*2),
                (crestA+Vector3.Up*.25f,new(crestA.X,-3,crestA.Z)),
                (crestB+Vector3.Up*.25f,new(crestB.X,-3,crestB.Z)),
                (new(0,1.2f,-103),new(0,1.2f,-125)),
                (new(0,1.2f,-125),new(0,1.2f,-152)),
                (new(10.96f,5,-104),new(10.96f,5,-120)),
                (new(37,5,-103),new(37,5,-118))
            };
            material.SetShaderParameter("hueco_moon_art",false);
            await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            Check(!material.GetShaderParameter("hueco_moon_art").AsBool(),"Baseline toggle");
            var baseline=rays.Select(r=>Cast(r.From,r.To)).ToArray();
            Check(baseline.Take(5).All(r=>r.Hit)&&baseline.Skip(7).All(r=>r.Hit),"Required floor or structure lost");
            Check(baseline.Take(3).All(r=>Mathf.Abs(r.At.Y)<.04f),"Quest floor not at existing grade");
            Check(baseline[3].Terrain&&baseline[4].Terrain &&
                Mathf.Abs(baseline[3].At.Y-crestA.Y)<.04f &&
                Mathf.Abs(baseline[4].At.Y-crestB.Y)<.04f,"Dune triangle contact lost");
            Check(!baseline[5].Hit&&!baseline[6].Hit,"Existing central gate approach blocked");

            material.SetShaderParameter("hueco_moon_art",true);
            await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            Check(material.GetShaderParameter("hueco_moon_art").AsBool(),"Candidate toggle");
            var current=rays.Select(r=>Cast(r.From,r.To)).ToArray();
            Check(current.Select((hit,i)=>hit.Hit==baseline[i].Hit &&
                hit.Collider==baseline[i].Collider&&hit.Shape==baseline[i].Shape&&
                hit.Terrain==baseline[i].Terrain&&hit.At.IsEqualApprox(baseline[i].At)&&
                hit.Normal.IsEqualApprox(baseline[i].Normal)).All(x=>x),"Ray collision changed");
            Check(meshSnapshot.SequenceEqual(Meshes().Select(n=>(n.GetInstanceId(),n.Mesh!.GetInstanceId(),
                n.MaterialOverride?.GetInstanceId()??0UL,n.GlobalTransform,n.Mesh.GetAabb(),n.Visible))),
                "Mesh / material / bounds / transform changed");
            Check(batchSnapshot.SequenceEqual(Batches()),"Instanced landmark geometry changed");
            Check(colliderSnapshot.SequenceEqual(Colliders()),"Collider ID / shape / transform changed");
            Check(questPoints.SequenceEqual(RealmVisits.For(2).Select(v=>v.Point)),"Quest coordinates changed");

            if(mode!=null)
            {
                // Independent A/B toggle of the sky only, with the terrain
                // material already restored. Compare exact pre-existing native
                // landscape + collider IDs/transforms and ray results.
                sky.SetShaderParameter("hueco_vista_enabled",false);
                await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
                var skyBaseline=rays.Select(r=>Cast(r.From,r.To)).ToArray();
                var skyId=sky.GetInstanceId();
                var envSnapshot=(environment.GetInstanceId(),environment.AmbientLightSource,
                    environment.AmbientLightColor,environment.AmbientLightEnergy,
                    environment.FogEnabled,environment.FogDensity,environment.FogLightColor);
                bool shouldEnable=mode!="vista-missing";
                if(shouldEnable)sky.SetShaderParameter("hueco_vista_enabled",true);
                await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
                Check(sky.GetShaderParameter("hueco_vista_enabled").AsBool()==shouldEnable,"Vista A/B toggle");
                var skyCandidate=rays.Select(r=>Cast(r.From,r.To)).ToArray();
                Check(skyCandidate.SequenceEqual(skyBaseline),"Vista changed exact native ray hits");
                Check(meshSnapshot.SequenceEqual(Meshes().Select(n=>(n.GetInstanceId(),n.Mesh!.GetInstanceId(),
                    n.MaterialOverride?.GetInstanceId()??0UL,n.GlobalTransform,n.Mesh.GetAabb(),n.Visible))),
                    "Vista changed geometry/mesh IDs");
                Check(batchSnapshot.SequenceEqual(Batches())&&colliderSnapshot.SequenceEqual(Colliders()),"Vista changed batches or colliders");
                Check(questPoints.SequenceEqual(RealmVisits.For(2).Select(v=>v.Point)),"Vista changed quest coordinates");
                Check(skyId==environment.Sky!.SkyMaterial!.GetInstanceId() && envSnapshot==
                    (environment.GetInstanceId(),environment.AmbientLightSource,environment.AmbientLightColor,
                    environment.AmbientLightEnergy,environment.FogEnabled,environment.FogDensity,environment.FogLightColor),
                    "Vista changed sky identity or lighting/fog");
                GD.Print($"HUECO VISTA A/B COMPLETE mode={mode} meshes={meshSnapshot.Length} colliders={colliderSnapshot.Length} rays=9 quests=3");
            }
            GD.Print($"HUECO MOON CHECK COMPLETE dunes={dunes.Length} meshes={meshSnapshot.Length} batches={batchSnapshot.Length} colliders={colliderSnapshot.Length} rays={rays.Length} hits=7 gate_clear=2 quests=3");
            ulong cachedId=0;
            if(mode!=null)
            {
                // Release only this scene's material reference. The shared
                // process cache must remain usable after world exit.
                cachedId=HuecoVista.Get().Texture?.GetInstanceId()??0UL;
                sky.SetShaderParameter("hueco_vista_enabled",false);
                sky.SetShaderParameter("hueco_vista",default(Variant));
            }
            // Drain fixture-owned audio before retiring its world. The
            // dummy audio driver needs real time to release queued playbacks.
            foreach(var audioPlayer in world.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>())
            {audioPlayer.Stop();audioPlayer.Stream=null;}
            foreach(var audioPlayer in world.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>())
            {audioPlayer.Stop();audioPlayer.Stream=null;}
            ulong began=Time.GetTicksMsec();int drainFrames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);drainFrames++;}
            while(drainFrames<4||Time.GetTicksMsec()-began<250);
            world.QueueFree();
            for(int i=0;i<6;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
            Check(!GodotObject.IsInstanceValid(world),"Hueco test world did not retire");
            if(mode!=null)
            {
                Check((HuecoVista.Get().Texture?.GetInstanceId()??0UL)==cachedId,"World teardown changed process vista cache");
                GD.Print($"HUECO VISTA LIFETIME COMPLETE cached_id={cachedId}");
            }
            GD.Print("HUECO MOON OWNER RETIRED");
            GetTree().Quit();

            (ulong,ulong,ulong,int,Transform3D,bool)[] Batches()=>world
                .FindChildren("*","MultiMeshInstance3D",true,false).OfType<MultiMeshInstance3D>()
                .Where(n=>!n.IsQueuedForDeletion()&&n.Multimesh!=null)
                .OrderBy(n=>n.GetInstanceId()).Select(n=>(n.GetInstanceId(),
                    n.Multimesh!.GetInstanceId(),n.Multimesh!.Mesh!.GetInstanceId(),n.Multimesh!.InstanceCount,
                    n.GlobalTransform,n.Visible)).ToArray();

            (ulong,ulong,Transform3D,bool)[] Colliders()=>world.FindChildren("*","CollisionShape3D",true,false)
                .OfType<CollisionShape3D>().Where(n=>!n.IsQueuedForDeletion()&&n.Shape!=null)
                .OrderBy(n=>n.GetInstanceId()).Select(n=>(n.GetInstanceId(),n.Shape!.GetInstanceId(),
                    n.GlobalTransform,n.Disabled)).ToArray();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
