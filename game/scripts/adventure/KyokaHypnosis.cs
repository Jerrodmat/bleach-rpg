using Godot;

namespace Adventure;

// Bounded original gameplay interpretation of Complete Hypnosis: one
// ordinary solo foe that actually saw a Shikai Mirror Cut briefly follows a
// false player-shaped image after the existing Recall. Not invulnerability,
// a second player, a new attack, a boss skip, or an invented canon Bankai.
public partial class Expedition
{
    Foe? kyokaSight;
    Node3D? kyokaReflection;
    StandardMaterial3D? kyokaReflectionPaint;
    Vector3 kyokaFalseOrigin,kyokaRecallDirection;
    float kyokaPendingUntil,kyokaPursuitUntil;
    const float KyokaReflectionSeconds=1f,KyokaRecallMin=.80f;

    bool KyokaShikai=>!Online&&!OnlineBusy&&!duel&&!inDojo&&!j.OpeningActive&&
        !Participating&&!ContractActive&&!RaidActive&&!WarActive&&Form==1&&Released&&!release.Bankai&&
        j.ActiveSchool?.Name=="Still Mirror";

    bool KyokaOrdinary(Foe f)=>FieldCastActor(f)&&!f.Heavyweight&&!f.ContractElite&&
        f!=bladeShadow&&f.Hp>0&&!Friendly(f)&&foes.Contains(f)&&!HuecoHunter(f);

    // Called only at the actual post-defense primary cost/damage boundary.
    void RecordKyokaSight(Foe foe,int dealt)
    {
        ClearKyokaHypnosis();
        if(dealt>0&&KyokaShikai&&KyokaOrdinary(foe)&&sequence.Marked(foe,time))
            kyokaSight=foe;
    }

    bool KyokaSightReady(Foe? foe)=>foe!=null&&foe==kyokaSight&&KyokaShikai&&
        KyokaOrdinary(foe)&&sequence.Marked(foe,time);

    bool BeginKyokaRecall(Foe target,Vector3 offset)
    {
        if(!KyokaSightReady(target)||offset.LengthSquared()<KyokaRecallMin*KyokaRecallMin||
            !ClearTownPath(body.Position,body.Position+offset))return false;
        // Capture the true departure point, but don't create an image or
        // mislead a foe until collision-resolved motion actually happens.
        kyokaFalseOrigin=body.Position;
        kyokaRecallDirection=offset.Normalized();
        kyokaPendingUntil=time+.25f;
        return true;
    }

    void ResolveKyokaMirage()
    {
        if(kyokaSight==null)return;
        if(!KyokaSightReady(kyokaSight)||life<=0){ClearKyokaHypnosis();return;}
        if(kyokaPendingUntil>0)
        {
            if(time>kyokaPendingUntil||dodge>0){ClearKyokaHypnosis();return;}
            if(Flat(body.Position-kyokaFalseOrigin).Dot(kyokaRecallDirection)<KyokaRecallMin)return;
            kyokaPendingUntil=0;
            ShowKyokaReflection();
            kyokaPursuitUntil=time+KyokaReflectionSeconds;
            hud.TrainingHint="False reflection · one marked foe · 1 s";
            trainingHintUntil=kyokaPursuitUntil;
        }
        if(kyokaPursuitUntil<=0)return;
        if(time>=kyokaPursuitUntil){ClearKyokaHypnosis();return;}
        if(kyokaReflectionPaint!=null)
        {
            float fade=Mathf.Clamp((kyokaPursuitUntil-time)/.19f,0,1);
            kyokaReflectionPaint.AlbedoColor=new Color(.29f,.73f,.76f,.37f*fade);
        }
    }

    // Only idle field steering consumes the false bearing. The actual
    // detection, ranged-cast gate, locked warning, hit volumes, mitigation
    // and attack timings all retain their original real-player logic.
    bool KyokaFalseBearing(Foe foe,out Vector3 position)
    {
        position=kyokaFalseOrigin;
        return KyokaSightReady(foe)&&kyokaPursuitUntil>time&&
            GodotObject.IsInstanceValid(kyokaReflection)&&!kyokaReflection!.IsQueuedForDeletion()&&
            foe.Windup<=0&&foe.CastUntil==0&&ClearTownPath(foe.A.Pos,position);
    }

    void ShowKyokaReflection()
    {
        kyokaReflection=new Node3D{Name="Canon_Kyoka_FalseReflection"};
        kyokaReflectionPaint=new StandardMaterial3D{
            ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor=new Color(.29f,.73f,.76f,.37f)
        };
        worldActors.AddChild(kyokaReflection,true);
        kyokaReflection.GlobalPosition=kyokaFalseOrigin;
        Vector3 offset=kyokaFalseOrigin-body.Position;
        // Same shared rigid-mesh snapshot strategy as ordinary LeaveEcho,
        // independently owned: a dodge cannot overwrite this false location.
        // No actor, collision, hitbox, animation or new network replica.
        int n=0;
        foreach(var source in player.Rig.VisualRoot.FindChildren("*","MeshInstance3D",true,false).OfType<MeshInstance3D>())
        {
            if(source==player.Rig.ReishiFootholdDisc||source.Mesh is null or ImmediateMesh||
                !source.IsVisibleInTree()||source.GetAabb().Size.LengthSquared()<.10f)continue;
            var image=new MeshInstance3D{Mesh=source.Mesh,MaterialOverride=kyokaReflectionPaint,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            kyokaReflection.AddChild(image);
            var pose=source.GlobalTransform;pose.Origin+=offset;
            image.GlobalTransform=pose;
            if(++n>=32)break;
        }
        kyokaReflection.AddChild(new MeshInstance3D{
            Name="ReflectionFootprint",Mesh=new TorusMesh{InnerRadius=.43f,OuterRadius=.48f,Rings=24,RingSegments=6},
            Position=Vector3.Up*.065f,MaterialOverride=kyokaReflectionPaint,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        Actor.Label(kyokaReflection,"FALSE REFLECTION",2.38f,new Color("9be5e8"));
        kyokaReflection.ResetPhysicsInterpolation();
    }

    void ClearKyokaHypnosis()
    {
        if(GodotObject.IsInstanceValid(kyokaReflection))
        {
            kyokaReflection!.Hide();
            kyokaReflection.GetParent()?.RemoveChild(kyokaReflection);
            kyokaReflection.QueueFree();
        }
        kyokaReflection=null;kyokaReflectionPaint=null;kyokaSight=null;
        kyokaPendingUntil=kyokaPursuitUntil=0;
    }
}
