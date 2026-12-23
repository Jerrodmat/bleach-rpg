using Godot;

namespace Adventure;

// Native visual QA of actual rig geometry and cleanup; not a screenshot or
// final-art assessment. Root additionally captures the rendered form.
public partial class DemiHollowRigCheck : Node3D
{
    static void Check(bool condition,string message)
    {
        if(!condition)throw new InvalidOperationException(message);
    }
    static bool Finite(Vector3 v)=>float.IsFinite(v.X)&&float.IsFinite(v.Y)&&float.IsFinite(v.Z);
    async Task Frames(int n=2)
    {
        for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
    }
    static Vector3[] Points(MeshInstance3D mesh)
    {
        Check(mesh.Mesh!=null,"missing actual mesh");
        using var arrays=mesh.Mesh!.SurfaceGetArrays(0);
        var points=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        Check(points.Length>12&&points.All(Finite),"invalid actual mesh");
        return points;
    }
    // Measure the rendered cutting surfaces, not the 50 thin, pale
    // hilt-wrap strokes shared by BOTH otherwise distinct blades. The
    // Forge packs stroke vertices uniformly, irrespective of surface area.
    // Area-weighted colors on actual triangles above the guard are a more
    // meaningful test of the visible steel, not a weakened color threshold.
    static (float Luma,float Area,int Triangles) BladeColor(MeshInstance3D mesh)
    {
        Check(mesh.MaterialOverride is StandardMaterial3D {VertexColorUseAsAlbedo:true},
            "blade material does not render its actual vertex colors");
        using var arrays=mesh.Mesh!.SurfaceGetArrays(0);
        var points=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var colors=arrays[(int)Mesh.ArrayType.Color].AsColorArray();
        var indices=arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        Check(points.Length==colors.Length&&indices.Length%3==0&&indices.Length>0,"blade color/index arrays mismatch");
        float totalArea=0,weighted=0;
        int triangles=0;
        static float Luma(Color c)=>(c.R+c.G+c.B)/3f;
        for(int i=0;i<indices.Length;i+=3)
        {
            int a=indices[i],b=indices[i+1],c=indices[i+2];
            if(Mathf.Min(points[a].Y,Mathf.Min(points[b].Y,points[c].Y))<=.25f)continue;
            float area=(points[b]-points[a]).Cross(points[c]-points[a]).Length()*.5f;
            if(area<.000001f)continue;
            weighted+=area*(Luma(colors[a])+Luma(colors[b])+Luma(colors[c]))/3f;
            totalArea+=area;triangles++;
        }
        Check(totalArea>.08f&&triangles>8,"missing measurable blade steel geometry above grip");
        return(weighted/totalArea,totalArea,triangles);
    }

    public override async void _Ready()
    {
        try
        {
            int index=Array.FindIndex(SchoolCatalog.Routes[1],s=>s.Name=="Night Arc");
            Check(index>=0,"Night Arc missing");
            var school=SchoolCatalog.Routes[1][index];
            var regular=new ReleaseVisual(1,school.Motif,school.Pattern,0,index,TrueTwin:true);
            var demi=regular with {DemiActive=true};
            int cycles=0;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var actor=new Actor(this,1,"Demi QA",look:Look.Default(1) with{Female=female,Build=build});
                try
                {
                    var head=actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot");
                    var left=actor.TwinBladeSocket!;
                    var right=actor.Rig.WeaponSocket;
                    int headCount=head.GetChildCount(),rightCount=right.GetChildCount(),leftCount=left.GetChildCount();
                    var rootScale=actor.Root.Scale;var rigScale=actor.Rig.VisualRoot.Scale;
                    float t=0;
                    void Pose(bool moving=false,bool guarding=false)
                    {
                        actor.AdvanceRelease(1/60f);
                        actor.Pose(t+=1/60f,1/60f,moving,guarding);
                    }
                    for(int rep=0;rep<2;rep++)
                    {
                        actor.WearRelease(regular,.5f);
                        for(int i=0;i<36;i++)Pose();
                        var normalRight=right.GetNode<MeshInstance3D>("SpiritEdge/Canon_Zangetsu_TrueTwin_Right");
                        var normalLeft=left.GetNode<MeshInstance3D>("Canon_Zangetsu_TrueTwin_Left");
                        var dark=BladeColor(normalRight);var shortDark=BladeColor(normalLeft);
                        var normalRightPoints=Points(normalRight);var normalLeftPoints=Points(normalLeft);
                        Check(!head.HasNode("Canon_DemiHollow_SingleHorn")&&head.GetChildCount()==headCount,"ordinary twin got horn");
                        // Immediate transition in the same frame, no duplicate
                        // head/palm/right weapon names or hidden old geometry.
                        actor.WearRelease(demi,0);
                        await Frames();
                        for(int i=0;i<40;i++)Pose();
                        var horn=head.GetNode<MeshInstance3D>("Canon_DemiHollow_SingleHorn");
                        var ink=head.GetNode<MeshInstance3D>("Canon_DemiHollow_FacialInk");
                        var large=right.GetNode<MeshInstance3D>("SpiritEdge/Canon_DemiHollow_Right");
                        var shortBlade=left.GetNode<MeshInstance3D>("Canon_Zangetsu_TrueTwin_Left");
                        var hv=Points(horn);var iv=Points(ink);Points(large);Points(shortBlade);
                        Check(hv.All(v=>v.X<0)&&hv.Max(v=>v.Y)>.68f,"one left horn silhouette absent");
                        Check(iv.All(v=>v.X<.005f)&&iv.Max(v=>v.Y)-iv.Min(v=>v.Y)>.22f,
                            "one-sided skin-projected strokes absent");
                        Check(ink.Visible&&horn.IsVisibleInTree()&&head.GetChildCount()==headCount+2,"missing or duplicate Demi anatomy");
                        var pale=BladeColor(large);var companion=BladeColor(shortBlade);
                        GD.Print($"DEMI cutting surfaces: regular right {dark.Luma:F3}, pale right {pale.Luma:F3}, short {shortDark.Luma:F3} -> {companion.Luma:F3}; areas {pale.Area:F3}/{companion.Area:F3}");
                        Check(pale.Luma>.70f&&dark.Luma<.53f&&companion.Luma<.53f&&
                            pale.Luma>dark.Luma+.30f&&pale.Luma>companion.Luma+.30f&&
                            Mathf.Abs(companion.Luma-shortDark.Luma)<.001f,
                            "large pale blade and dark short blade not distinct on actual cutting surfaces");
                        Check(Points(large).SequenceEqual(normalRightPoints)&&Points(shortBlade).SequenceEqual(normalLeftPoints)&&
                            Mathf.Abs(pale.Area-dark.Area)<.001f&&Mathf.Abs(companion.Area-shortDark.Area)<.001f,
                            "Demi recolor changed the established twin geometry");
                        Check(actor.Root.Scale==rootScale&&actor.Rig.VisualRoot.Scale==rigScale,"Demi scaled actor or visual rig");
                        Check(large.GlobalPosition.DistanceTo(right.GlobalPosition)<.002f&&shortBlade.GlobalPosition.DistanceTo(left.GlobalPosition)<.002f,
                            "transformed blades displaced from real sockets");
                        Check(actor.TwinIndependentGrip&&actor.TwinLeftGrip>.80f,"real twin grip lost");
                        var initial=horn.GlobalTransform.Basis;
                        actor.LocalMotion=new(2,0,-3);
                        for(int i=0;i<18;i++)Pose(true);
                        actor.LocalMotion=Vector3.Zero;actor.BeginStrike(3);
                        float maxMove=0;
                        for(int i=0;i<26;i++)
                        {
                            Pose();
                            Check(horn.GlobalPosition.DistanceTo(head.GlobalPosition)<.002f&&ink.GlobalPosition.DistanceTo(head.GlobalPosition)<.002f,
                                "head-bound anomaly during strike");
                            Check(shortBlade.GlobalPosition.DistanceTo(left.GlobalPosition)<.002f&&large.GlobalPosition.DistanceTo(right.GlobalPosition)<.002f,
                                "weapon drift");
                            maxMove=Mathf.Max(maxMove,(horn.GlobalBasis.Y-initial.Y).Length());
                        }
                        actor.CancelStrike();actor.Skill=1;actor.Swing=.34f;actor.TwinCrossCue=false;
                        for(int i=0;i<18;i++)Pose();
                        Check(maxMove>.01f&&actor.TwinIndependentGrip,"actual pose not tracked");
                        if(rep==0)
                        {
                            actor.RegaliaFx!.Fold();
                            Check(head.GetChildCount()==headCount,"fold did not immediately clear the head");
                            for(int i=0;i<64;i++)Pose();
                        }
                        else actor.ClearRelease();
                        await Frames();
                        Check(actor.RegaliaFx==null&&head.GetChildCount()==headCount&&left.GetChildCount()==leftCount&&right.GetChildCount()==rightCount&&
                            actor.Root.Scale==rootScale&&actor.Rig.VisualRoot.Scale==rigScale,"Demi cleanup leaked");
                        cycles++;
                    }
                    actor.WearRelease(new ReleaseVisual(1,school.Motif,school.Pattern,0,index,Bankai:true),.6f);
                    Check(!head.HasNode("Canon_DemiHollow_SingleHorn")&&left.GetChildCount()==leftCount,"early Bankai gained Demi anatomy or blade");
                    actor.ClearRelease();await Frames();
                }
                finally{actor.Root.QueueFree();await Frames();}
            }

            ZanInkCinematics.DemiCrescent(this,Vector3.Zero,Vector3.Forward*8,Vector3.Forward);
            var fx=GetNode<MeshInstance3D>("ZanDemiCrescentFx");
            var v=Points(fx);
            Check(v.Length<1000&&v.Max(p=>p.X)-v.Min(p=>p.X)>3f&&v.Max(p=>p.Y)-v.Min(p=>p.Y)<2.5f,
                "single crescent shape or mesh budget incorrect");
            Check(!HasNode("ZanJujishoFx"),"Demi also emitted a crossed wave");
            await Frames(85);
            Check(!GodotObject.IsInstanceValid(fx),"Demi mesh leaked");
            GD.Print($"DEMI NATIVE RIG {cycles} cycles / 6 builds, single horn, projected ink, grips, cleanup and one crescent");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
