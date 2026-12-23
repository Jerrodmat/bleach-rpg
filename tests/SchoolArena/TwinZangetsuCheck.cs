using Godot;
namespace Adventure;

// Native-only scene. Real actor pose, actual left/right weapon meshes and
// actual crossed-wave mesh; no save writes, no render/quality claim.
public partial class TwinZangetsuCheck : Node3D
{
    static void Require(bool ok,string message)
    {
        if(!ok)throw new Exception(message);
    }
    static bool Finite(Vector3 v)=>float.IsFinite(v.X)&&float.IsFinite(v.Y)&&float.IsFinite(v.Z);
    async Task Frames(int n=2)
    {
        for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
    }
    static void Geometry(MeshInstance3D mesh)
    {
        Require(mesh.Mesh!=null,"Missing blade mesh");
        using var arrays=mesh.Mesh!.SurfaceGetArrays(0);
        var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        Require(vertices.Length>40&&vertices.All(Finite),"Invalid blade geometry");
    }
    public override async void _Ready()
    {
        try
        {
            int index=Array.FindIndex(SchoolCatalog.Routes[1],s=>s.Name=="Night Arc");
            Require(index>=0,"Missing Night Arc");
            var school=SchoolCatalog.Routes[1][index];
            int checks=0;
            foreach(bool female in new[]{false,true})
            foreach(int build in new[]{Look.Athletic,Look.Broad})
            {
                var actor=new Actor(this,1,"Twin QA",look:Look.Default(1) with {Female=female,Build=build});
                try
                {
                    actor.AttachPressure();
                    var leftSocket=actor.TwinBladeSocket ?? throw new InvalidOperationException("Missing left grip socket");
                    Require(leftSocket.GetParent()?.GetParent()==actor.Rig.LeftArmPivot,
                        "No elbow-bound left grip");
                    Require(leftSocket.Position.DistanceTo(new(0,-.239f,-.105f))<.001f,"Left palm offset wrong");
                    int leftChildren=leftSocket.GetChildCount();
                    for(int cycle=0;cycle<3;cycle++)
                    {
                        actor.WearRelease(new ReleaseVisual(1,school.Motif,school.Pattern,0,index,TrueTwin:true),0);
                        float t=0f;
                        void Pose(bool moving=false,bool guarding=false)
                        {
                            actor.AdvanceRelease(1/60f);
                            actor.Pose(t+=1/60f,1/60f,moving,guarding);
                        }
                        for(int i=0;i<32;i++)Pose();
                        var left=leftSocket.GetNode<MeshInstance3D>("Canon_Zangetsu_TrueTwin_Left");
                        var right=actor.Rig.WeaponSocket.GetNode<MeshInstance3D>("SpiritEdge/Canon_Zangetsu_TrueTwin_Right");
                        Require(left.Visible && right.IsVisibleInTree() && actor.RegaliaFx!.TwinVisible,"Twin did not reveal");
                        Geometry(left);Geometry(right);
                        Require(left.GetAabb().End.Y<1.15f && right.GetAabb().End.Y>1.55f,"Asymmetrical silhouettes missing");
                        Require(left.GlobalPosition.DistanceTo(leftSocket.GlobalPosition)<.002f,"Left blade not seated at palm");
                        Require(left.GlobalPosition.DistanceTo(right.GlobalPosition)>.08f,"Grips collapsed onto one sword");
                        Require(actor.TwinIndependentGrip && actor.TwinLeftGrip>.80f,"Left hand still tied/open");
                        var initial=left.GlobalPosition;
                        float moved=0f;
                        actor.LocalMotion=new(2,0,-3);
                        for(int i=0;i<12;i++){Pose(true);moved=Mathf.Max(moved,left.GlobalPosition.DistanceTo(initial));}
                        actor.LocalMotion=Vector3.Zero;actor.BeginStrike(3);
                        for(int i=0;i<16;i++){Pose();moved=Mathf.Max(moved,left.GlobalPosition.DistanceTo(initial));}
                        actor.CancelStrike();actor.Skill=1;actor.Swing=.34f;actor.TwinCrossCue=true;
                        for(int i=0;i<20;i++)
                        {
                            Pose();
                            Require(left.GlobalPosition.DistanceTo(leftSocket.GlobalPosition)<.002f,"Palm mount drift");
                            moved=Mathf.Max(moved,left.GlobalPosition.DistanceTo(initial));
                        }
                        Require(moved>.035f,"Left weapon didn't follow actual arm motion");
                        actor.CancelStrike();
                        for(int i=0;i<10;i++)Pose(guarding:true);
                        Require(actor.TwinIndependentGrip,"Two-handed join returned during defense");
                        actor.RegaliaFx!.Fold();
                        for(int i=0;i<64;i++)Pose();
                        await Frames();
                        Require(actor.RegaliaFx==null && leftSocket.GetChildCount()==leftChildren &&
                            !actor.Root.HasNode("Manifestation"),"Twin lifecycle leaked a socket child");
                        checks++;
                    }
                    actor.WearRelease(new ReleaseVisual(1,school.Motif,school.Pattern,0,index,Bankai:true),1f);
                    Require(actor.RegaliaFx?.TwinVisible==false && leftSocket.GetChildCount()==leftChildren,
                        "Ordinary early Bankai gained a second blade");
                    actor.ClearRelease();await Frames();
                }
                finally{actor.Root.QueueFree();await Frames();}
            }
            ZanInkCinematics.Jujisho(this,Vector3.Zero,Vector3.Forward*8,Vector3.Forward);
            var effect=GetNode<MeshInstance3D>("ZanJujishoFx");
            using(var data=effect.Mesh!.SurfaceGetArrays(0))
            {
                var points=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var uv=data[(int)Mesh.ArrayType.TexUV].AsVector2Array();
                Require(points.Length>100 && points.All(Finite),"Missing crossed wave mesh");
                Require(points.Max(v=>v.X)-points.Min(v=>v.X)>2.9f &&
                    points.Max(v=>v.Y)-points.Min(v=>v.Y)>2.9f,"Not two perpendicular wave silhouettes");
                Require(uv.Any(v=>v.X<.08f)&&uv.Any(v=>v.X>.14f&&v.X<.20f),"Cross sequence missing horizontal/vertical phases");
            }
            await Frames(80);
            Require(!GodotObject.IsInstanceValid(effect),"Cross wave did not clean up");
            GD.Print($"TWIN ZANGETSU NATIVE COMPLETE {checks} live rig cycles / 1 crossed-wave mesh");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
