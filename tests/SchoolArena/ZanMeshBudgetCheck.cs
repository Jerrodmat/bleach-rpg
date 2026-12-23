using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Adventure;

/// <summary>Disposable A/B fixture. Build alongside a verbatim renamed copy
/// of the pre-change ZanInkCinematics.cs and DemiHollowInk.cs (both partials)
/// and the standalone OrchidBankaiArt class. Never ship baseline copies.</summary>
public partial class ZanMeshBudgetCheck : Node3D
{
    readonly record struct Case(string School,bool Release,bool Peak,bool Finisher,float Radius,bool Coincident=false);
    readonly record struct Cost(double Ms,long Allocated);
    static readonly string[] Schools=["Night Arc","Rime Crown","Orchid Rain","Winter Veil",
        "Spine Whip","Red Loom","Still Mirror","Viper Reed","Ember Compass"];

    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/zan-mesh-budget-test");
        if(DisplayServer.GetName()!="headless" ||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated headless zan-mesh-budget-test profile.");
            GetTree().Quit(1);return;
        }
        Callable.From(Run).CallDeferred();
    }

    static void Check(bool ok,string reason)
    {
        if(!ok)throw new InvalidOperationException(reason);
    }

    static void Dispatch(Node3D parent,Case c,bool baseline)
    {
        var from=new Vector3(1.25f,0,2.75f);
        var to=c.Release||c.Coincident?from:new Vector3(-4,2,-12);
        var forward=new Vector3(.3f,0,-.954f).Normalized();
        if(baseline)
        {
            if(c.School=="Night Arc Demi")LegacyZanInkCinematics.DemiCrescent(parent,from,to,forward,c.Release);
            else if(c.School=="Night Arc Twin")LegacyZanInkCinematics.Jujisho(parent,from,to,forward);
            else if(c.School=="Night Arc")LegacyZanInkCinematics.Getsuga(parent,from,to,forward,c.Radius,c.Release,c.Peak,c.Finisher);
            else if(c.School=="Rime Crown")LegacyZanInkCinematics.Hyorinmaru(parent,from,to,forward,c.Radius,c.Release,c.Peak,c.Finisher);
            else LegacyZanInkCinematics.Accent(parent,c.School,from,to,forward,c.Radius,c.Release,c.Peak,c.Finisher);
        }
        else
        {
            if(c.School=="Night Arc Demi")ZanInkCinematics.DemiCrescent(parent,from,to,forward,c.Release);
            else if(c.School=="Night Arc Twin")ZanInkCinematics.Jujisho(parent,from,to,forward);
            else if(c.School=="Night Arc")ZanInkCinematics.Getsuga(parent,from,to,forward,c.Radius,c.Release,c.Peak,c.Finisher);
            else if(c.School=="Rime Crown")ZanInkCinematics.Hyorinmaru(parent,from,to,forward,c.Radius,c.Release,c.Peak,c.Finisher);
            else ZanInkCinematics.Accent(parent,c.School,from,to,forward,c.Radius,c.Release,c.Peak,c.Finisher);
        }
    }

    static Cost Timed(Node3D parent,Case c,bool baseline)
    {
        long before=GC.GetAllocatedBytesForCurrentThread(),stamp=Stopwatch.GetTimestamp();
        Dispatch(parent,c,baseline);
        return new(Stopwatch.GetElapsedTime(stamp).TotalMilliseconds,GC.GetAllocatedBytesForCurrentThread()-before);
    }

    static int SameArrays(Mesh meshA,Mesh meshB)
    {
        Check(meshA.GetSurfaceCount()==1 && meshB.GetSurfaceCount()==1,"surface count changed");
        using var ar=meshA.SurfaceGetArrays(0);
        using var br=meshB.SurfaceGetArrays(0);
        var av=ar[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var bv=br[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        Check(av.AsSpan().SequenceEqual(bv),"ordered positions changed");
        Check(ar[(int)Mesh.ArrayType.Color].AsColorArray().AsSpan().SequenceEqual(br[(int)Mesh.ArrayType.Color].AsColorArray()),"vertex color changed");
        Check(ar[(int)Mesh.ArrayType.TexUV].AsVector2Array().AsSpan().SequenceEqual(br[(int)Mesh.ArrayType.TexUV].AsVector2Array()),"timing changed");
        Check(ar[(int)Mesh.ArrayType.TexUV2].AsVector2Array().AsSpan().SequenceEqual(br[(int)Mesh.ArrayType.TexUV2].AsVector2Array()),"brush coordinates changed");
        return av.Length;
    }

    static int Equivalence(Node3D a,Node3D b,bool orchid=false)
    {
        var aa=a.GetChildren().OfType<MeshInstance3D>().ToArray();
        var bb=b.GetChildren().OfType<MeshInstance3D>().ToArray();
        Check(aa.Length>0 && aa.Length==bb.Length,"mesh node count mismatch");
        int verts=0;
        for(int i=0;i<aa.Length;i++)
        {
            var an=aa[i];var bn=bb[i];
            Check(an.Name==bn.Name && an.Transform==bn.Transform && an.ExtraCullMargin==bn.ExtraCullMargin &&
                an.CastShadow==bn.CastShadow,"node name/transform/culling mismatch");
            var am=(ShaderMaterial)an.MaterialOverride;
            var bm=(ShaderMaterial)bn.MaterialOverride;
            Check(am.Shader.Code==bm.Shader.Code,"shader source changed");
            foreach(var name in orchid?new[]{"phase"}:new[]{"phase","swirl","lift"})
                Check(am.GetShaderParameter(name).AsSingle()==bm.GetShaderParameter(name).AsSingle(),"material uniform mismatch "+name);
            if(!orchid)
                Check(am.GetShaderParameter("flight").AsVector3()==bm.GetShaderParameter("flight").AsVector3() &&
                    am.GetShaderParameter("moving").AsBool()==bm.GetShaderParameter("moving").AsBool(),"material travel mismatch");
            verts+=SameArrays(an.Mesh!,bn.Mesh!);
        }
        return verts;
    }

    async Task WaitFrames(int count)
    {
        for(int i=0;i<count;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
    }

    static double Percentile(IEnumerable<double> values,double q)
    {
        var sorted=values.OrderBy(x=>x).ToArray();
        return sorted[Math.Clamp((int)Math.Ceiling(q*sorted.Length)-1,0,sorted.Length-1)];
    }

    async void Run()
    {
        try
        {
            var cases=(from s in Schools from peak in new[]{false,true} from mode in new[]{0,1,2,3}
                // ART15 routed Orchid peak activation into a different native
                // builder. Keep 77 timed *PaintMesh* cases: substitute one
                // real peak-finisher coincident/fallback Accent for the
                // now-unreachable peak-release Accent, at the same index.
                select s=="Orchid Rain" && peak && mode==0
                    ? new Case(s,false,true,true,0,true)
                    : new Case(s,mode==0,peak,mode>=2,mode==3?4f:0f)).Concat(new[]{
                    // v20's true twin-finisher and its safe coincident/fallback
                    // direction. Both are actual Jujisho casts, never releases.
                    new Case("Night Arc Twin",false,true,true,0),
                    new Case("Night Arc Twin",false,true,true,0,true),
                    // v32 Stage06 pre-Bankai change shares the exact same
                    // PaintMesh builder: actual non-damaging reveal, aimed
                    // Cero-like crescent and coincident-target fallback.
                    new Case("Night Arc Demi",true,false,false,0),
                    new Case("Night Arc Demi",false,false,true,0),
                    new Case("Night Arc Demi",false,false,true,0,true)
                }).ToArray();
            // One warm-up pass + actual array equivalence. Keep created nodes
            // in separate parents to check natural tween cleanup and avoid GC
            // collection timed inside the per-case measurements.
            var legacy=new Node3D();var optimized=new Node3D();
            AddChild(legacy);AddChild(optimized);
            int count=0;
            foreach(var c in cases)
            {
                var a=new Node3D();var b=new Node3D();
                legacy.AddChild(a);optimized.AddChild(b);
                Dispatch(a,c,true);Dispatch(b,c,false);
                int v=Equivalence(a,b);count+=v;
                if(c.School=="Night Arc Twin")
                    Check(a.GetChildCount()==1 && b.GetChildCount()==1 &&
                        a.GetChild<MeshInstance3D>(0).Name=="ZanJujishoFx" &&
                        b.GetChild<MeshInstance3D>(0).Name=="ZanJujishoFx" && v==1488,
                        "true twin cast silhouette/name/vertex count changed");
                if(c.School=="Night Arc Demi")
                {
                    string expectedName=c.Release?"ZanDemiAwakenFx":"ZanDemiCrescentFx";
                    int expectedVertices=c.Release?282:696;
                    Check(a.GetChildCount()==1 && b.GetChildCount()==1 &&
                        a.GetChild<MeshInstance3D>(0).Name==expectedName &&
                        b.GetChild<MeshInstance3D>(0).Name==expectedName && v==expectedVertices,
                        "Demi-Hollow reveal/crescent name, silhouette or vertex count changed");
                }
                await WaitFrames(3);
                var am=(ShaderMaterial)a.GetChild<MeshInstance3D>(0).MaterialOverride;
                var bm=(ShaderMaterial)b.GetChild<MeshInstance3D>(0).MaterialOverride;
                float pa=am.GetShaderParameter("phase").AsSingle(),pb=bm.GetShaderParameter("phase").AsSingle();
                Check(pa>0 && pb>0 && Mathf.IsEqualApprox(pa,pb),"tween phase did not advance identically");
                a.QueueFree();b.QueueFree();await WaitFrames(2);
            }
            Check(legacy.GetChildCount()==0 && optimized.GetChildCount()==0,"warm-up parent retained");
            Check(cases.Length==77 && count==102987,"v35 complete A/B case/vertex coverage");
            GD.Print($"ZAN MESH EQUIVALENCE {cases.Length} cases {count} ordered vertices and attributes identical.");

            // ART15's actual new release dispatch and both persistent stream
            // mesh payloads. This is parity-only: the separate builder was
            // never optimized and must not dilute the measured PaintMesh set.
            int orchidVerts=0;
            foreach(var direction in new[]{new Vector3(.3f,0,-.954f).Normalized(),Vector3.Zero})
            {
                var a=new Node3D();var b=new Node3D();AddChild(a);AddChild(b);
                var from=new Vector3(1.25f,0,2.75f);
                LegacyOrchidBankaiArt.Draw(a,from,direction);
                SchoolSignatures.Draw(b,"Orchid Rain",from,from,direction,Vector3.Back,
                    radius:0,release:true,peak:true);
                Check(a.GetChildCount()==1 && b.GetChildCount()==1 &&
                    a.GetChild<MeshInstance3D>(0).Name=="OrchidRankToPetals" &&
                    b.GetChild<MeshInstance3D>(0).Name=="OrchidRankToPetals","ART15 release dispatch lost");
                int v=Equivalence(a,b,true);
                Check(v==864,"ART15 transition vertices changed");
                orchidVerts+=v;
                await WaitFrames(3);
                float pa=((ShaderMaterial)a.GetChild<MeshInstance3D>(0).MaterialOverride).GetShaderParameter("phase").AsSingle();
                float pb=((ShaderMaterial)b.GetChild<MeshInstance3D>(0).MaterialOverride).GetShaderParameter("phase").AsSingle();
                Check(pa>0 && Mathf.IsEqualApprox(pa,pb),"ART15 transition phase changed");
                await WaitFrames(90);
                Check(a.GetChildCount()==0 && b.GetChildCount()==0,"ART15 transition leaked after natural expiration");
                a.QueueFree();b.QueueFree();await WaitFrames(2);
            }
            for(int lane=0;lane<2;lane++)
            {
                using var a=LegacyOrchidBankaiArt.StreamMesh(lane);
                using var b=OrchidBankaiArt.StreamMesh(lane);
                int v=SameArrays(a,b);Check(v==240,"ART15 persistent stream vertices changed");
                orchidVerts+=v;
            }
            Check(orchidVerts==2208,"ART15 parity coverage changed");
            GD.Print($"ORCHID ART15 PARITY 2 real release dispatches and 2 exact stream meshes, {orchidVerts} ordered vertices (not timed).");

            var baseline=new List<Cost>();var candidate=new List<Cost>();
            int peakLegacy=0,peakCandidate=0;
            // Same deterministic casts, both orders alternated, three rounds.
            // Allow genuine tween expiration every 12 paired casts; do not force
            // cleanup of the effect meshes for the scored lifecycle check.
            for(int round=0;round<3;round++)
                for(int i=0;i<cases.Length;i++)
                {
                    var c=cases[(i+round*17)%cases.Length];
                    if((i+round)%2==0)
                    {
                        baseline.Add(Timed(legacy,c,true));candidate.Add(Timed(optimized,c,false));
                    }
                    else
                    {
                        candidate.Add(Timed(optimized,c,false));baseline.Add(Timed(legacy,c,true));
                    }
                    peakLegacy=Math.Max(peakLegacy,legacy.GetChildCount());
                    peakCandidate=Math.Max(peakCandidate,optimized.GetChildCount());
                    if(i%12==11 || i==cases.Length-1)
                    {
                        Check(legacy.GetChildCount()==optimized.GetChildCount(),"live node count changed");
                        await WaitFrames(90); // 1.5s at fixed 60fps, max cast 1.14s
                        Check(legacy.GetChildCount()==0 && optimized.GetChildCount()==0,"transient FX leaked after natural expiration");
                    }
                }

            // Explicit early scene exit while tween is active.
            var exiting=new Node3D();AddChild(exiting);
            Dispatch(exiting,new("Rime Crown",true,true,false,0),false);
            var children=exiting.GetChildren().ToArray();
            Check(children.Length>0,"missing early-disposal stress effect");
            exiting.QueueFree();
            await WaitFrames(3);
            Check(!GodotObject.IsInstanceValid(exiting) && children.All(x=>!GodotObject.IsInstanceValid(x)),"early scene exit retained FX");
            await WaitFrames(90); // no stale tween callback/error

            double oldMedian=Percentile(baseline.Select(x=>x.Ms),.5),newMedian=Percentile(candidate.Select(x=>x.Ms),.5);
            double oldP95=Percentile(baseline.Select(x=>x.Ms),.95),newP95=Percentile(candidate.Select(x=>x.Ms),.95);
            Check(candidate.Count==231 && baseline.Count==231,"v35 complete timed pair coverage");
            long oldAllocMax=baseline.Max(x=>x.Allocated),allocMax=candidate.Max(x=>x.Allocated);
            double oldAllocP95=Percentile(baseline.Select(x=>(double)x.Allocated),.95);
            double allocP95=Percentile(candidate.Select(x=>(double)x.Allocated),.95);
            GD.Print($"ZAN MESH BUDGET {candidate.Count} paired casts per path; old median={oldMedian:F4}ms p95={oldP95:F4}ms; new median={newMedian:F4}ms p95={newP95:F4}ms; old managed p95={oldAllocP95:F0} bytes max={oldAllocMax}; new p95={allocP95:F0} bytes max={allocMax}; max nodes {peakLegacy}/{peakCandidate}; residual 0/0.");
            Check(peakLegacy==peakCandidate,"peak live node count differs");
            // No absolute FPS claim. Preserve only if this exact environment
            // sees meaningful cast construction improvement and bounded allocation.
            Check(newMedian<=oldMedian*.85 && newP95<=oldP95 && allocMax<=1024*1024,
                "optimization gate failed: require >=15% median improvement, nonregressing p95 and <=1MiB managed allocation per dispatch");
            // Stronger allocation guard after rejecting the packed-array
            // experiment. No large candidate-only managed churn is acceptable.
            Check(allocP95<=oldAllocP95+1024 && allocMax<=oldAllocMax+4096,
                "optimization gate failed: managed p95/max must stay within 1/4KiB of native baseline");
            GD.Print("ZAN MESH BUDGET PASS.");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
