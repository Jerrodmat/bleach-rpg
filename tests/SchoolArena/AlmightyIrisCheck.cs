// Test-only fixture, compiled in the disposable native assembly.
using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    internal MeshInstance3D AlmightyOriginalExpressionForTest=>expression!;
    internal float AlmightyBlinkTimeForTest=>3.84f-1.23f-.17f*race-.036f*haircut;
}

public partial class AlmightyIrisCheck : Node3D
{
    static void CheckPupils(MeshInstance3D overlay,bool peak)
    {
        if(overlay.Mesh is not ArrayMesh mesh||mesh.GetBlendShapeCount()!=7)
            throw new Exception("Almighty iris lost expression keys");
        using var data=mesh.SurfaceGetArrays(0);
        var pts=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var colors=data[(int)Mesh.ArrayType.Color].AsColorArray();
        var ix=data[(int)Mesh.ArrayType.Index].AsInt32Array();
        if(pts.Length<120||pts.Length>800||colors.Length!=pts.Length||
            ix.Length<900||ix.Length>2700||ix.Length%3!=0||
            ix.Any(i=>i<0||i>=pts.Length)||pts.Any(p=>!float.IsFinite(p.X+p.Y+p.Z)||
                Mathf.Abs(p.X)<.035f||Mathf.Abs(p.X)>.11f||p.Y<-.04f||p.Y>.035f||
                p.Z<-.28f||p.Z>-.055f))
            throw new Exception("Almighty projected iris vertex budget or contour");
        var pupil=new Color("0a0a14");
        var remaining=Enumerable.Range(0,colors.Length).Where(i=>colors[i].IsEqualApprox(pupil)).ToHashSet();
        Dictionary<int,List<int>> links=remaining.ToDictionary(i=>i,_=>new List<int>());
        for(int i=0;i<ix.Length;i+=3)
        {
            int a=ix[i],b=ix[i+1],c=ix[i+2];
            if(!links.ContainsKey(a)||!links.ContainsKey(b)||!links.ContainsKey(c))continue;
            links[a].Add(b);links[a].Add(c);links[b].Add(a);links[b].Add(c);links[c].Add(a);links[c].Add(b);
        }
        int left=0,right=0;
        while(remaining.Count>0)
        {
            int start=remaining.First();
            bool side=pts[start].X>0;
            if(side)right++;else left++;
            var open=new Stack<int>();
            open.Push(start);remaining.Remove(start);
            while(open.Count>0)
            {
                int curr=open.Pop();
                if((pts[curr].X>0)!=side)throw new Exception("Pupil spans both eyes");
                foreach(int next in links[curr])
                    if(remaining.Remove(next))open.Push(next);
            }
        }
        if(left!=(peak?3:2)||right!=left)
            throw new Exception($"Expected actual distinct dark pupil geometry on both eyes: {left}/{right}");
    }

    public override async void _Ready()
    {
        try
        {
            int cases=0;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Athletic,Look.Lean,Look.Broad})
            foreach(bool peak in new[]{false,true})
            {
                var actor=new Actor(this,2,"Almighty Iris QA",look:Look.Portrait(2,female).Style with {Build=build});
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                try
                {
                    int index=Array.FindIndex(SchoolCatalog.Routes[2],s=>s.Name=="Forked Future");
                    var school=SchoolCatalog.Routes[2][index];
                    var baseForm=new ReleaseVisual(2,school.Motif,school.Pattern,0,index);
                    var advanced=baseForm with {FinalForm=!peak,Vollstandig=peak};
                    var head=actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot");
                    int before=head.GetChildCount();
                    var original=actor.AlmightyOriginalExpressionForTest;
                    var oldMesh=original.Mesh;
                    var oldMaterial=original.MaterialOverride;
                    uint oldLayers=original.Layers;
                    void Absent()
                    {
                        if(head.HasNode("Canon_Almighty_MultipupilIris")||
                            head.GetChildCount()!=before||actor.RegaliaFx?.AlmightyEyes!=null)
                            throw new Exception("Almighty leaked to ordinary face");
                    }
                    MeshInstance3D Check()
                    {
                        var part=actor.RegaliaFx?.AlmightyEyes;
                        if(part==null||part.GetParent()!=head||part.Mesh==null||
                            head.GetChildCount()!=before+1||!part.Position.IsZeroApprox()||
                            !part.Rotation.IsZeroApprox()||!part.Scale.IsEqualApprox(Vector3.One)||
                            !part.GlobalTransform.IsEqualApprox(head.GlobalTransform*part.Transform))
                            throw new Exception("Almighty iris detached or duplicated");
                        if(original.Mesh!=oldMesh||original.MaterialOverride!=oldMaterial||original.Layers!=oldLayers)
                            throw new Exception("Normal face was replaced");
                        for(int k=0;k<7;k++)
                            if(Mathf.Abs(part.GetBlendShapeValue(k)-original.GetBlendShapeValue(k))>.0001f)
                                throw new Exception("Almighty failed to follow real face key "+k);
                        return part;
                    }
                    actor.WearRelease(baseForm,.5f);Absent();actor.ClearRelease();
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    actor.WearRelease(advanced,0);
                    var initial=Check();
                    if(initial.Visible)throw new Exception("Iris appeared before reveal");
                    CheckPupils(initial,peak);
                    bool sawFocus=false;
                    for(int i=1;i<=60;i++)
                    {
                        float t=i/60f;
                        actor.Root.Position=new(2*t,.17f*Mathf.Sin(t*3),-t);
                        actor.Root.Rotation=Vector3.Up*t;
                        actor.LocalMotion=new(2.2f,0,-3.4f);
                        actor.InAir=i>38&&i<48;
                        if(i==18)actor.BeginStrike(3);
                        actor.ExpressionPreview=i<15?1:i<30?2:i<42?3:4;
                        actor.AdvanceRelease(1f/60f);
                        actor.Pose(t,1f/60f,true,i>48);
                        if(Check()!=initial)throw new Exception("Iris recreated during pose");
                        sawFocus|=initial.GetBlendShapeValue(0)>.15f;
                    }
                    if(!initial.Visible||!sawFocus)throw new Exception("Iris did not open or follow expression");

                    // Freeze test clock at existing ordinary blink apex;
                    // do not inject alternate blink weights into the overlay.
                    actor.CancelStrike();actor.InAir=false;actor.LocalMotion=Vector3.Zero;
                    actor.ExpressionPreview=0;
                    float blinkTime=actor.AlmightyBlinkTimeForTest;
                    bool sawBlink=false;
                    for(int i=0;i<40;i++)
                    {
                        actor.AdvanceRelease(1f/60f);
                        actor.Pose(blinkTime,1f/60f,false);
                        if(Check()!=initial)throw new Exception("Iris recreated during real blink");
                        sawBlink|=initial.GetBlendShapeValue(1)>.15f;
                    }
                    if(!sawBlink)throw new Exception("No real blink key was exercised");

                    actor.RegaliaFx!.Change(.65f);
                    var changed=Check();
                    if(changed==initial||!initial.IsQueuedForDeletion())
                        throw new Exception("Same-frame resculpt leaked iris");
                    actor.WearRelease(advanced,.75f);
                    var rewear=Check();
                    if(rewear==changed||!changed.IsQueuedForDeletion())
                        throw new Exception("Same-frame rewear leaked iris");
                    actor.RegaliaFx!.Fold();actor.AdvanceRelease(.40f);
                    if(rewear.Visible)throw new Exception("Iris did not recede with release");
                    actor.AdvanceRelease(.60f);Absent();
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    if(GodotObject.IsInstanceValid(initial)||GodotObject.IsInstanceValid(changed)||
                        GodotObject.IsInstanceValid(rewear)||original.Mesh!=oldMesh||
                        original.MaterialOverride!=oldMaterial||original.Layers!=oldLayers)
                        throw new Exception("Iris fold did not restore original face");
                    int uryu=Array.FindIndex(SchoolCatalog.Routes[2],s=>s.Name=="Polar Shift");
                    actor.WearRelease(new ReleaseVisual(2,Motif.Star,Pattern.Duel,0,uryu,Vollstandig:peak,FinalForm:!peak),.5f);
                    // Uryu has other legitimate joint parts; verify only
                    // the specifically owned Yhwach overlay is absent.
                    if(actor.RegaliaFx?.AlmightyEyes!=null||head.HasNode("Canon_Almighty_MultipupilIris"))
                        throw new Exception("Other Quincy borrowed Almighty eyes");
                    actor.ClearRelease();
                    GD.Print($"ALMIGHTY IRIS PASS female={female} build={build} peak={peak}");
                    cases++;
                }
                finally
                {
                    actor.Root.QueueFree();
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                }
            }
            GD.Print($"ALMIGHTY IRIS COMPLETE {cases} projected multipupil, expression, blink and cleanup checks");
            GetTree().Quit(cases==12?0:1);
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
