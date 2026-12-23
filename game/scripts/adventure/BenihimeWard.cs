using Godot;

namespace Adventure;

// A presentation of the existing ward, not a second shield/collision/defense
// system. All damage, costs, duration, marks and authority remain unchanged.
public partial class Expedition
{
    Node3D? benihimeWardRoot;
    MeshInstance3D? benihimeWardMesh;
    StandardMaterial3D? benihimeWardPaint;
    float benihimeWardUntil,benihimeWardHitUntil,benihimeWardBorn;

    // School 11 can already ward outside the active release clock; present
    // that same game adaptation without inventing a new release gate.
    bool BenihimeWardEligible => !duel && Form==1 && !(Released && release.Bankai) &&
        j.ActiveSchool?.Name=="Red Loom";

    string SchoolRecastName()=>CurrentPlay is {Recast:true} play
        ? BenihimeWardEligible && play.Trick==Adventure.Trick.Guard ? "Mist Shield" :
            play.Trick==Adventure.Trick.Recall&&KyokaSightReady(schoolTarget) ? "Hypnosis Recall" :
            play.Trick==Adventure.Trick.Recall&&AntithesisPotential(schoolTarget)>0 ? "Return Wound" : play.Trick.ToString()
        : "";

    bool BenihimeWardLive=>IsInstanceValid(benihimeWardRoot) && !benihimeWardRoot!.IsQueuedForDeletion() &&
        BenihimeWardEligible && life>0 && ward>0 && time<benihimeWardUntil &&
        benihimeWardRoot.GetParent()==player.Root;

    bool BeginBenihimeWard(float seconds)
    {
        if(!BenihimeWardEligible || seconds<=0 || ward<=0 || life<=0)return false;
        if(!BenihimeWardLive)
        {
            ClearBenihimeWard();
            benihimeWardRoot=new Node3D{Name="Canon_Benihime_BloodMistShield",Position=new(0,1.22f,0)};
            benihimeWardPaint=new StandardMaterial3D
            {
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
                VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true
            };
            benihimeWardMesh=new MeshInstance3D
            {
                Name="CrimsonHex",Position=new(0,0,-.94f),Mesh=BloodMistMesh(),MaterialOverride=benihimeWardPaint,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
            };
            benihimeWardRoot.AddChild(benihimeWardMesh);
            player.Root.AddChild(benihimeWardRoot);
        }
        // An unrelated longer ward must not extend this visual. Each actual
        // ward-producing action gets only its original lease.
        benihimeWardUntil=time+seconds;
        benihimeWardBorn=time;benihimeWardHitUntil=0;
        benihimeWardRoot!.Rotation=Vector3.Zero;
        TickBenihimeWard();
        return true;
    }

    void TickBenihimeWard()
    {
        if(benihimeWardRoot==null)return;
        if(!BenihimeWardLive){ClearBenihimeWard();return;}
        float fade=Mathf.Clamp((benihimeWardUntil-time)/.16f,0,1);
        float open=Mathf.Lerp(.70f,1f,Mathf.Clamp((time-benihimeWardBorn)/.12f,0,1));
        float hit=Mathf.Clamp((benihimeWardHitUntil-time)/.15f,0,1);
        benihimeWardRoot!.Scale=Vector3.One*(open+.06f*hit);
        benihimeWardPaint!.AlbedoColor=new Color(1,Mathf.Lerp(1f,.62f,hit),Mathf.Lerp(1f,.62f,hit),fade);
        if(hit<=0)benihimeWardRoot.Rotation=Vector3.Zero;
    }

    bool BenihimeWardImpact(Vector3? source)
    {
        if(!BenihimeWardLive)return false;
        // The ward protects from any direction. Orient the impact cue toward
        // the real attacker for this brief flash, never create a hitbox.
        if(source is {} position)
        {
            var toward=Flat(position-body.Position);
            if(toward.LengthSquared()>.01f)
                benihimeWardRoot!.Rotation=new Vector3(0,Facing(toward)-player.Root.Rotation.Y,0);
        }
        benihimeWardHitUntil=time+.15f;
        TickBenihimeWard();
        return true;
    }

    void ClearBenihimeWard()
    {
        if(IsInstanceValid(benihimeWardRoot))
        {
            benihimeWardRoot!.Hide();
            benihimeWardRoot.GetParent()?.RemoveChild(benihimeWardRoot);
            benihimeWardRoot.QueueFree();
        }
        benihimeWardRoot=null;benihimeWardMesh=null;benihimeWardPaint=null;
        benihimeWardUntil=benihimeWardHitUntil=benihimeWardBorn=0;
    }

    // Original authored shallow convex crimson hexagon, ink edge and internal
    // geometric veins. Open mesh, no physics nodes, one material and draw.
    static ArrayMesh BloodMistMesh()
    {
        using var surface=new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        Vector3[] rim=[new(0,1.06f,0),new(.94f,.55f,0),new(1.07f,-.46f,0),
            new(0,-1.04f,0),new(-1.07f,-.46f,0),new(-.94f,.55f,0)];
        var center=new Vector3(0,0,-.27f);
        var dark=new Color("380a19e6");
        var hot=new Color("df2b4ce8");
        var pane=new Color("b41f424c");
        var vein=new Color("f95667a8");
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color color)
        {
            surface.SetColor(color);surface.AddVertex(a);surface.SetColor(color);surface.AddVertex(b);surface.SetColor(color);surface.AddVertex(c);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
        {
            Tri(a,b,c,color);Tri(a,c,d,color);
        }
        Vector3 Inside(Vector3 p,float t,float offset=0)=>center.Lerp(p,t)+Vector3.Forward*offset;
        for(int i=0;i<rim.Length;i++)
        {
            var a=rim[i];var b=rim[(i+1)%rim.Length];
            Tri(center,Inside(a,.87f),Inside(b,.87f),pane);
            Quad(Inside(a,.87f),Inside(b,.87f),Inside(b,.95f),Inside(a,.95f),hot);
            Quad(Inside(a,.95f),Inside(b,.95f),a,b,dark);
            // Fine radial veins lie above the translucent face.
            var outer=Inside(a,.87f,.013f);
            var inner=Inside(a,.19f,.013f);
            var perpendicular=new Vector3(-a.Y,a.X,0).Normalized()*.014f;
            Quad(inner-perpendicular,inner+perpendicular,outer+perpendicular*.6f,outer-perpendicular*.6f,vein);
            var ca=Inside(a,.54f,.016f);var cb=Inside(b,.54f,.016f);
            var da=Inside(a,.565f,.016f);var db=Inside(b,.565f,.016f);
            Quad(ca,cb,db,da,vein);
        }
        return surface.Commit();
    }
}
