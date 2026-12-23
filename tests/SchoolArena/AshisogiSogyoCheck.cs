using Godot;

namespace Adventure;

// Actual actor poses, ordinary release flags, no optional forms or save edits.
public partial class AshisogiSogyoCheck : Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
    async Task Frames(){for(int i=0;i<2;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
    static Vector3[] Points(MeshInstance3D part)
    {
        Need(part.Mesh!=null&&part.IsVisibleInTree(),"mesh missing or hidden: "+part.Name);
        using var a=part.Mesh!.SurfaceGetArrays(0);
        var pts=a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        Need(pts.Length>50&&pts.All(p=>float.IsFinite(p.X+p.Y+p.Z)),"invalid mesh geometry: "+part.Name);
        return pts;
    }
    static Color[] Paint(MeshInstance3D part)
    {
        using var a=part.Mesh!.SurfaceGetArrays(0);
        return a[(int)Mesh.ArrayType.Color].AsColorArray();
    }
    static ReleaseVisual Visual(string key)
    {
        var i=Array.FindIndex(SchoolCatalog.Routes[1],s=>s.Name==key);
        Need(i>=0,"missing "+key);var school=SchoolCatalog.Routes[1][i];
        return new(1,school.Motif,school.Pattern,0,i);
    }
    public override async void _Ready()
    {
        try
        {
            int count=0;float worstEnd=0,worstGap=0;
            GD.Print($"SOGYO CPU DATA display={DisplayServer.GetName()}, rendering={RenderingServer.GetCurrentRenderingMethod()}; reading full submitted MultiMesh buffers, not dummy per-instance getters");
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var actor=new Actor(this,1,"Ashisogi Sogyo QA",look:Look.Default(1) with{Female=female,Build=build});
                try
                {
                    var left=actor.TwinBladeSocket!;var right=actor.Rig.WeaponSocket;
                    int lp=left.GetChildCount(),rp=right.GetChildCount();float tick=0;
                    void Pose(bool moving=false,bool guard=false)
                    {
                        actor.AdvanceRelease(1/60f);
                        actor.Pose(tick+=1/60f,1/60f,moving,guard);
                    }
                    async Task Open(ReleaseVisual v)
                    {
                        Need(ReleaseVisual.Read(1,v.Flags(.7f),out _)==v&&!v.IsTrueTwin,"ordinary packet changed");
                        actor.WearRelease(v,0);await Frames();
                        for(int i=0;i<40;i++)Pose();
                    }

                    var m=Visual("Gold Miasma");
                    await Open(m);
                    var prongs=right.GetNode<MeshInstance3D>("SpiritEdge/Canon_Ashisogi_ThreeProngs");
                    var face=right.GetNode<MeshInstance3D>("SpiritEdge/Canon_Ashisogi_HiltFace");
                    var pts=Points(prongs);Points(face);
                    Need(pts.Any(p=>p.Y>1.30f&&p.Z<-.33f)&&pts.Any(p=>p.Y>1.30f&&p.Z>.33f)&&
                        pts.Any(p=>p.Y>1.45f&&Mathf.Abs(p.Z)<.12f),"three distinct Ashisogi tips missing");
                    Need(face.GetAabb().Size.Y>.31f&&face.GetAabb().Size.X>.30f,"infant hilt face flattened");
                    Need(actor.RegaliaFx!.Geometry().BodyMeshes==0&&actor.RegaliaFx.Geometry().WeaponMeshes==2,
                        "Shikai changed wielder costume");
                    actor.ClearRelease();await Frames();count++;
                    await Open(m with{Bankai=true});
                    var focus=right.GetNode<MeshInstance3D>("SpiritEdge/Canon_Konjiki_Focus");
                    var larva=actor.Root.GetNode<MeshInstance3D>("Manifestation/Canon_Konjiki_Ashisogi_Avatar");
                    Points(focus);Points(larva);
                    var bounds=larva.GetAabb().Size;
                    Need(focus.GetAabb().End.Y<.65f&&bounds.Y>2.25f&&bounds.Z>2.1f&&bounds.X>1.1f,
                        "Bankai larva or compact focus silhouette missing");
                    var paint=Paint(larva);
                    Need(paint.Count(c=>c.R>.60f&&c.G>.38f&&c.B<.4f)>150&&
                        paint.Count(c=>c.R>.40f&&c.G<.38f&&c.B>.14f)>90,"gold face/body or crimson mantle missing");
                    var old=larva.Position;for(int i=0;i<25;i++)Pose(true);
                    Need(larva.Position.DistanceTo(old)>.01f&&larva.GetParent()==actor.Root.GetNode("Manifestation")&&
                        !actor.RegaliaFx!.TwinVisible,"Bankai avatar detached or motion missing");
                    actor.ClearRelease();await Frames();count++;
                    Need(!actor.Root.HasNode("Manifestation")&&right.GetChildCount()==rp,"Ashisogi cleanup failure");

                    var rivers=Visual("Twin Rivers"); Vector3[]? baseBlade=null;
                    foreach(var stage in new[]{rivers,rivers with{Bankai=true}})
                    {
                        await Open(stage);
                        var large=right.GetNode<MeshInstance3D>("SpiritEdge/Canon_Sogyo_Right");
                        var small=left.GetNode<MeshInstance3D>("Canon_Sogyo_Left");
                        var rope=actor.Root.GetNode<MultiMeshInstance3D>("Manifestation/Sogyo_RedCord");
                        var plaques=actor.Root.GetNode<MultiMeshInstance3D>("Manifestation/Sogyo_Plaques");
                        var points=Points(large);
                        Need(points.SequenceEqual(Points(small))&&points.Any(p=>p.Z<-.42f&&p.Y>.65f)&&
                            points.Any(p=>p.Y>1.44f),"Sogyo matching fishhook blade silhouette missing");
                        if(baseBlade==null)baseBlade=points;
                        else Need(baseBlade.SequenceEqual(points)&&
                            ReleaseTitles.StageTitle(stage,Manifestation.Bankai).Contains("canon unverified"),
                            "unrevealed Bankai has invented swords/title");
                        Need(actor.TwinIndependentGrip&&actor.TwinLeftGrip>.80f&&
                            large.GlobalPosition.DistanceTo(right.GlobalPosition)<.002f&&
                            small.GlobalPosition.DistanceTo(left.GlobalPosition)<.002f&&
                            large.GlobalPosition.DistanceTo(small.GlobalPosition)>.07f,"not two real independent hands");
                        // Read the exact engine-owned bulk buffer submitted by
                        // production from the real animated palm positions.
                        // Dummy rendering retains this payload but does not
                        // rasterize; do not claim GPU pixels were verified.
                        float[] cordData=[];
                        Vector3 End(int i,float sign)
                        {
                            int p=i*12;
                            var center=new Vector3(cordData[p+3],cordData[p+7],cordData[p+11]);
                            var axis=new Vector3(cordData[p+1],cordData[p+5],cordData[p+9]);
                            return rope.ToGlobal(center+axis*.5f*sign);
                        }
                        void Cord()
                        {
                            Need(rope.IsVisibleInTree()&&plaques.IsVisibleInTree()&&
                                rope.Multimesh.InstanceCount==24&&plaques.Multimesh.InstanceCount==5,
                                "missing rope/plaque batches");
                            cordData=rope.Multimesh.Buffer;
                            var tagData=plaques.Multimesh.Buffer;
                            Need(cordData.Length==24*12&&tagData.Length==5*12&&
                                cordData.All(float.IsFinite)&&tagData.All(float.IsFinite),
                                $"invalid submitted affine payload: cord={cordData.Length} tags={tagData.Length}");
                            var actualR=End(0,-1);var actualL=End(23,1);
                            var expectR=large.ToGlobal(new(0,-.35f,0));var expectL=small.ToGlobal(new(0,-.35f,0));
                            float errorR=actualR.DistanceTo(expectR),errorL=actualL.DistanceTo(expectL);
                            worstEnd=Mathf.Max(worstEnd,Mathf.Max(errorR,errorL));
                            Need(errorR<.004f&&errorL<.004f,
                                $"cord not tied to current live pommels: R={errorR:F6} {actualR} expected {expectR}; L={errorL:F6} {actualL} expected {expectL}");
                            for(int i=0;i<23;i++)
                            {
                                float gap=End(i,1).DistanceTo(End(i+1,-1));worstGap=Mathf.Max(worstGap,gap);
                                Need(gap<.004f,$"cord gap #{i}: {gap:F6}");
                            }
                            for(int i=0;i<24;i++)
                            {
                                int p=i*12;
                                var axis=new Vector3(cordData[p+1],cordData[p+5],cordData[p+9]);
                                Need(axis.Length()>=.0005f,"zero-length submitted cylinder");
                            }
                            for(int i=0;i<5;i++)
                            {
                                int p=i*12;
                                var pos=new Vector3(tagData[p+3],tagData[p+7],tagData[p+11]);
                                float at=(i+1)/6f*24;
                                int segment=(int)at;
                                var expected=rope.ToLocal(End(segment,-1))+Vector3.Down*.09f;
                                Need(pos.DistanceTo(expected)<.004f,$"plaque #{i} not submitted at cord: {pos} expected {expected}");
                            }
                        }
                        Cord();var before=End(23,1);
                        actor.LocalMotion=new(2,0,-3);
                        for(int i=0;i<18;i++){Pose(true);Cord();}
                        actor.LocalMotion=Vector3.Zero;actor.BeginStrike(3);
                        float move=0;
                        for(int i=0;i<27;i++){Pose();Cord();move=Mathf.Max(move,End(23,1).DistanceTo(before));}
                        actor.CancelStrike();
                        for(int i=0;i<10;i++){Pose(guard:true);Cord();}
                        Need(move>.035f&&!actor.TwinCrossCue,"rope static or wrong Zangetsu cue");
                        count++;
                    }
                    actor.RegaliaFx!.Fold();
                    for(int i=0;i<65;i++)Pose();
                    await Frames();
                    Need(actor.RegaliaFx==null&&!actor.Root.HasNode("Manifestation")&&
                        left.GetChildCount()==lp&&right.GetChildCount()==rp,"Sogyo fold leaked geometry");
                    actor.WearRelease(rivers,.5f);actor.ClearRelease();await Frames();
                    Need(left.GetChildCount()==lp&&right.GetChildCount()==rp&&
                        !actor.Root.HasNode("Manifestation"),"same-frame Sogyo clear leaked geometry");
                }
                finally{actor.Root.QueueFree();await Frames();}
            }
            GD.Print($"ASHISOGI SOGYO NATIVE {count} actual stages / six avatar builds; three prongs, face, larva, twin live pommels, cleanup; submitted CPU affine buffers max-end-error={worstEnd:F6} max-gap={worstGap:F6}; no raster claim");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
