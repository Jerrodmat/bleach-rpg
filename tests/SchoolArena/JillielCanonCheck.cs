using Godot;

namespace Adventure;

public partial class JillielCanonCheck : Node3D
{
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException(why);}
    async Task Frames(){for(int i=0;i<2;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}

    // Test the actual triangles, not a color test or a dark circle painted
    // on an opaque wing: project each facet onto the local X/Y panel plane.
    static bool Covered(Vector3[] faces,Vector2 point)
    {
        for(int i=0;i<faces.Length;i+=3)
        {
            var a=new Vector2(faces[i].X,faces[i].Y);
            var b=new Vector2(faces[i+1].X,faces[i+1].Y);
            var c=new Vector2(faces[i+2].X,faces[i+2].Y);
            float area=(b-a).Cross(c-a);
            if(Mathf.Abs(area)<.0000001f)continue;
            float x=(b-a).Cross(point-a)/area;
            float y=(c-b).Cross(point-b)/area;
            float z=(a-c).Cross(point-c)/area;
            if(Mathf.Min(x,Mathf.Min(y,z))>=-.00001f)return true;
        }
        return false;
    }
    public override async void _Ready()
    {
        try
        {
            int idx=Array.FindIndex(SchoolCatalog.Routes[2],s=>s.Name=="White Barrel");
            Need(idx>=0,"missing X-Axis school");
            var school=SchoolCatalog.Routes[2][idx];var basic=new ReleaseVisual(2,school.Motif,school.Pattern,0,idx);
            int count=0,holes=0;float maxMotion=0;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})
            {
                var actor=new Actor(this,2,"Jilliel QA",look:Look.Portrait(2,female).Style with{Build=build});
                try
                {
                    var upper=actor.Rig.UpperBodyPivot;var head=upper.GetNode<Node3D>("head_pivot");
                    var socket=actor.Rig.WeaponSocket;
                    var strings=socket.FindChildren("*","MeshInstance3D",true,false)
                        .Cast<MeshInstance3D>().Where(actor.BowString).ToArray();
                    Need(strings.Length==2,"original bow solver unavailable");
                    int upCount=upper.GetChildCount(),headCount=head.GetChildCount();
                    float t=0;
                    void Absent()
                    {
                        Need(upper.GetChildCount()==upCount&&head.GetChildCount()==headCount&&
                            !upper.GetChildren().Any(n=>n.Name.ToString().StartsWith("Canon_Jilliel_"))&&
                            !head.HasNode("Canon_Jilliel_Halo"),"Jilliel leaked outside peak");
                    }
                    void Pose(bool run=false)
                    {
                        actor.AdvanceRelease(1/60f);actor.Pose(t+=1/60f,1/60f,run);
                    }
                    void CheckBow()
                    {
                        float scale=actor.RegaliaFx!.BowScale;
                        if(scale<.20f)return;
                        bool End(MeshInstance3D s,Vector3 target)
                        {
                            var tr=s.GlobalTransform;
                            return (tr.Origin+tr.Basis.Y*.5f).DistanceTo(target)<.005f||
                                (tr.Origin-tr.Basis.Y*.5f).DistanceTo(target)<.005f;
                        }
                        Need(strings.All(s=>s.Visible)&&
                            strings.Any(s=>End(s,socket.ToGlobal(new Vector3(0,-.816f,.118f)*scale)))&&
                            strings.Any(s=>End(s,socket.ToGlobal(new Vector3(0,.816f,.118f)*scale))),
                            "original focus nock/aim geometry changed");
                    }
                    foreach(var stage in new[]{basic,basic with{FinalForm=true}})
                    {
                        actor.WearRelease(stage,.5f);await Frames();Absent();
                        Pose();CheckBow();actor.ClearRelease();await Frames();count++;
                    }
                    var peak=basic with{Vollstandig=true};
                    Need(ReleaseVisual.Read(2,peak.Flags(.4f),out _)==peak,"ordinary party packet changed");
                    actor.WearRelease(peak,0);await Frames();
                    var all=upper.GetChildren().OfType<MeshInstance3D>()
                        .Where(n=>n.Name.ToString().StartsWith("Canon_Jilliel_")).ToArray();
                    var panels=all.Where(n=>n.Name.ToString()!="Canon_Jilliel_Mantle").ToArray();
                    var halo=head.GetNode<MeshInstance3D>("Canon_Jilliel_Halo");
                    Need(all.Length==9&&panels.Length==8&&upper.GetChildCount()==upCount+9&&
                        head.GetChildCount()==headCount+1&&panels.All(p=>p.Scale.X<.01f),"wrong gathering ownership");
                    Need(actor.RegaliaFx!.Geometry().BodyMeshes==10,"registry not counting real owned wizard form");
                    foreach(var part in panels)
                    {
                        var faces=part.Mesh!.GetFaces();
                        Need(faces.Length>=1500&&faces.Length<2000&&faces.All(v=>float.IsFinite(v.X+v.Y+v.Z)),
                            "invalid/bloated panel geometry");
                        Need(part.GetAabb().End.Y>1.82f&&part.GetAabb().Size.X>.36f,"perforated panel silhouette absent");
                        foreach(float cy in new[]{.50f,.90f,1.30f})
                        {
                            Need(!Covered(faces,new(0,cy))&&!Covered(faces,new(.038f,cy))&&
                                !Covered(faces,new(0,cy+.05f)),"wing aperture filled by opaque geometry");
                            Need(Covered(faces,new(.13f,cy))&&Covered(faces,new(-.13f,cy)),
                                "wing aperture has no connected surrounding body");
                            holes++;
                        }
                    }
                    var hf=halo.Mesh!.GetFaces();
                    Need(hf.Length==36*24&&hf.All(p=>new Vector2(p.X,p.Z).Length()>=.299f),
                        "high ring lost its actual empty center");
                    var initial=panels.Select(p=>p.Rotation).ToArray();float buildMotion=0;
                    for(int i=0;i<70;i++)
                    {
                        actor.Root.Position=new(.04f*i,.12f*Mathf.Sin(i*.1f),-.03f*i);
                        actor.Root.Rotation=Vector3.Up*i*.02f;actor.LocalMotion=new(2,0,-3);
                        actor.InAir=i>42&&i<60;actor.VerticalSpeed=actor.InAir?2:0;
                        if(i==25)actor.BeginStrike(3);
                        Pose(true);
                        foreach(var part in all.Concat(new[]{halo}))
                        {
                            var parent=(Node3D)part.GetParent();
                            Need(part.GlobalTransform.IsEqualApprox(parent.GlobalTransform*part.Transform)&&
                                part.Scale.X>0&&part.Scale.X<1.13f,"live wing detached from visual rig");
                        }
                        CheckBow();
                        buildMotion=Mathf.Max(buildMotion,panels[3].Rotation.DistanceTo(initial[3]));
                    }
                    Need(panels.All(p=>Mathf.Abs(p.Scale.X-1f)<.02f)&&buildMotion>.10f,"wings did not open/articulate");
                    maxMotion=Mathf.Max(maxMotion,buildMotion);
                    var old=panels.Concat(new[]{halo}).Concat(all.Where(n=>n.Name.ToString()=="Canon_Jilliel_Mantle")).ToArray();
                    actor.RegaliaFx!.Change(.65f);
                    Need(upper.GetChildCount()==upCount+9&&head.GetChildCount()==headCount+1&&
                        old.All(n=>n.IsQueuedForDeletion()),"same-object refit leaked");
                    actor.RegaliaFx.Fold();actor.AdvanceRelease(1);
                    Absent();await Frames();
                    Need(old.All(n=>!GodotObject.IsInstanceValid(n)),"old peak geometry survived fold");
                    count++;
                }
                finally{actor.Root.QueueFree();await Frames();}
            }
            GD.Print($"JILLIEL NATIVE {count} stages / six builds; {holes} actual open apertures; animated eight-panel form with original bow solver, max-motion={maxMotion:F3}");
            GetTree().Quit(count==18&&holes==144?0:1);
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
