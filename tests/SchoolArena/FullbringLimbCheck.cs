using Godot;

namespace Adventure;

public partial class FullbringLimbCheck : Node3D
{
    static void Need(bool ok,string text){if(!ok)throw new InvalidOperationException(text);}
    async Task Frames(){for(int i=0;i<2;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
    static Vector3[] Geometry(MeshInstance3D mesh)
    {
        Need(mesh.Mesh!=null&&mesh.IsVisibleInTree()&&mesh.MaterialOverride is StandardMaterial3D{VertexColorUseAsAlbedo:true},
            "not actual visible fitted limb mesh");
        var points=mesh.Mesh!.GetFaces();
        Need(points.Length>180&&points.Length<2600&&points.All(p=>float.IsFinite(p.X+p.Y+p.Z)),
            "invalid or excessively large limb mesh");
        return points;
    }
    static Color[] Paint(MeshInstance3D mesh)
    {
        using var d=mesh.Mesh!.SurfaceGetArrays(0);
        return d[(int)Mesh.ArrayType.Color].AsColorArray();
    }

    public override async void _Ready()
    {
        try
        {
            int count=0;float minMotion=100;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var actor=new Actor(this,4,"Fullbring fitted QA",look:Look.Portrait(4,female).Style with{Build=build});
                try
                {
                    Node3D right=actor.Rig.RightArmPivot,left=actor.Rig.LeftArmPivot;
                    Node3D rf=actor.SegundaForearm(1),lf=actor.SegundaForearm(0);
                    Node3D ls=actor.SegundaShin(0),rs=actor.SegundaShin(1);
                    Node3D lt=actor.FullbringFoot(0),rt=actor.FullbringFoot(1);
                    Node3D[] joints=[right,left,rf,lf,ls,rs,lt,rt];
                    int[] initial=joints.Select(n=>n.GetChildCount()).ToArray();
                    var socket=actor.Rig.WeaponSocket;int socketCount=socket.GetChildCount();
                    float t=0;
                    void Pose(bool run=false,bool guard=false)
                    {
                        actor.AdvanceRelease(1/60f);
                        actor.Pose(t+=1/60f,1/60f,run,guard);
                    }
                    void Absent()
                    {
                        Need(joints.Select(n=>n.GetChildCount()).SequenceEqual(initial)&&
                            socket.GetChildCount()==socketCount,"fitted limb leaked beyond release");
                    }
                    Vector3[]? giantShape=null;
                    foreach(string schoolName in new[]{"Giant Cuff","Skull Glove","Storm Boots"})
                    foreach(int progress in new[]{0,5})
                    {
                        int index=Array.FindIndex(SchoolCatalog.Routes[4],s=>s.Name==schoolName);
                        Need(index>=0,"missing "+schoolName);var school=SchoolCatalog.Routes[4][index];
                        var visual=new ReleaseVisual(4,school.Motif,school.Pattern,0,index,Progress:progress);
                        Need(ReleaseVisual.Read(4,visual.Flags(.5f),out _)==visual,"party flags changed");
                        actor.WearRelease(visual,0);await Frames();
                        for(int i=0;i<45;i++)Pose();
                        Need(socket.GetNode("SpiritEdge").GetChildCount()==0,"disconnected generic weapon prop remains");
                        var expected=new List<(Node3D Parent,string Name)>();
                        if(schoolName=="Storm Boots")
                        {
                            expected.Add((ls,"Canon_DirtyBoot_LeftShin"));expected.Add((rs,"Canon_DirtyBoot_RightShin"));
                            expected.Add((lt,"Canon_DirtyBoot_LeftFoot"));expected.Add((rt,"Canon_DirtyBoot_RightFoot"));
                        }
                        else
                        {
                            expected.Add((right,"Canon_Chad_GiantRightUpper"));expected.Add((rf,"Canon_Chad_GiantRightShell"));
                            if(schoolName=="Skull Glove")
                            {
                                expected.Add((left,"Canon_Chad_DevilLeftUpper"));expected.Add((lf,"Canon_Chad_DevilLeftShell"));
                            }
                        }
                        var parts=expected.Select(x=>x.Parent.GetNode<MeshInstance3D>(x.Name)).ToArray();
                        for(int i=0;i<joints.Length;i++)
                            Need(joints[i].GetChildCount()==initial[i]+expected.Count(x=>x.Parent==joints[i]),
                                "wrong side or duplicated joint attachment");
                        foreach(var mesh in parts)Geometry(mesh);
                        var report=actor.RegaliaFx!.Geometry();
                        Need(report.BodyMeshes==parts.Length/2&&report.WeaponMeshes==parts.Length/2,
                            "native ownership not tracking actual body and combat limb");
                        if(schoolName=="Storm Boots")
                        {
                            Need(parts[0].GetAabb().Size.Y>.42f&&parts[2].GetAabb().Size.Z>.36f&&
                                parts[2].GetAabb().Position.Y>=-.12f,
                                "boots miss calf, heel/toe shape or extend below original sole");
                            Need(Geometry(parts[0]).SequenceEqual(Geometry(parts[1]))&&
                                Geometry(parts[2]).SequenceEqual(Geometry(parts[3])),
                                "paired feet do not have corresponding geometry");
                        }
                        else
                        {
                            // The closed Loft uses indexed shared vertices;
                            // count actual colored triangles and area, not
                            // the number of duplicate vertex records.
                            using var surface=parts[1].Mesh!.SurfaceGetArrays(0);
                            var points=surface[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                            var paint=surface[(int)Mesh.ArrayType.Color].AsColorArray();
                            var indices=surface[(int)Mesh.ArrayType.Index].AsInt32Array();
                            Need(indices.Length>0&&indices.Length%3==0&&points.Length==paint.Length,
                                "Giant shield surface is not valid indexed geometry");
                            bool Black(Color c)=>c.R<.32f&&c.G<.32f&&c.B<.32f;
                            bool Red(Color c)=>c.R>.55f&&c.G<.40f&&c.B<.40f;
                            int darkTriangles=0,redTriangles=0;float darkArea=0,redArea=0;
                            for(int q=0;q<indices.Length;q+=3)
                            {
                                int a=indices[q],b=indices[q+1],c=indices[q+2];
                                float area=(points[b]-points[a]).Cross(points[c]-points[a]).Length()*.5f;
                                if(Black(paint[a])&&Black(paint[b])&&Black(paint[c])){darkTriangles++;darkArea+=area;}
                                if(Red(paint[a])&&Red(paint[b])&&Red(paint[c])){redTriangles++;redArea+=area;}
                            }
                            float width=parts[1].GetAabb().Size.X;
                            string measured=$"width={width:F3}; darkTriangles={darkTriangles}; darkArea={darkArea:F3}; redTriangles={redTriangles}; redArea={redArea:F3}";
                            GD.Print("GIANT SHIELD "+measured);
                            Need(width>.40f&&darkTriangles>100&&darkArea>.35f&&
                                redTriangles>30&&redArea>.10f&&darkArea>2.2f*redArea,
                                "Giant right shield lost substantial black-red silhouette: "+measured);
                            if(giantShape==null)giantShape=Geometry(parts[1]);
                            else Need(Geometry(parts[1]).SequenceEqual(giantShape),"Giant right arm not retained through left awakening");
                            if(schoolName=="Skull Glove")
                            {
                                var ivory=Paint(parts[3]);
                                Need(parts[3].GetAabb().Size.X>.36f&&
                                    !Geometry(parts[3]).SequenceEqual(giantShape)&&
                                    ivory.Count(c=>c.R>.64f&&c.G>.61f&&c.B>.52f)>80,
                                    "Devil left has same shape or no pale mask");
                            }
                        }

                        var pose0=parts.Select(p=>actor.Root.ToLocal(p.ToGlobal(new(0,-.14f,-.10f)))).ToArray();
                        float move=0;
                        actor.LocalMotion=new(2,0,-3);
                        for(int k=0;k<22;k++)
                        {
                            Pose(true);
                            for(int n=0;n<parts.Length;n++)
                                move=Mathf.Max(move,actor.Root.ToLocal(parts[n].ToGlobal(new(0,-.14f,-.10f))).DistanceTo(pose0[n]));
                        }
                        actor.LocalMotion=Vector3.Zero;actor.BeginStrike(3);
                        for(int k=0;k<35;k++)
                        {
                            Pose();
                            for(int n=0;n<parts.Length;n++)
                            {
                                Need(parts[n].GlobalTransform.IsEqualApprox(expected[n].Parent.GlobalTransform*parts[n].Transform),
                                    "attached armor drift during actual strike");
                                move=Mathf.Max(move,actor.Root.ToLocal(parts[n].ToGlobal(new(0,-.14f,-.10f))).DistanceTo(pose0[n]));
                            }
                        }
                        actor.CancelStrike();
                        for(int k=0;k<10;k++)Pose(guard:true);
                        Need(move>.04f,"fitted limb not following actual motion");
                        minMotion=Mathf.Min(minMotion,move);
                        actor.RegaliaFx!.Change(.65f);
                        Need(parts.All(p=>p.IsQueuedForDeletion())&&
                            joints.Select((n,i)=>n.GetChildCount()==initial[i]+expected.Count(x=>x.Parent==n)).All(v=>v),
                            "refit appended duplicate limb meshes");
                        actor.RegaliaFx.Fold();for(int i=0;i<65;i++)Pose();await Frames();
                        Need(actor.RegaliaFx==null&&parts.All(p=>!GodotObject.IsInstanceValid(p)),"fold did not remove old fitted geometry");
                        Absent();count++;
                    }
                }
                finally{actor.Root.QueueFree();await Frames();}
            }
            GD.Print($"FULLBRING FITTED LIMBS {count} actual stages / six builds; right/left armor, actual boots, source-owned mesh and cleanup, min-motion={minMotion:F3}");
            GetTree().Quit(count==36?0:1);
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
