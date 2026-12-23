using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public bool RivalPhaseSeen,RivalOpening,RivalAirApproach;
        public float RivalCrescentParryUntil;
    }

    bool RiftRivalFight(Foe foe)=>!Online&&!duel&&!inDojo&&!j.OpeningActive&&
        !ContractActive&&!RaidActive&&!WarActive&&j.LocalRift&&
        foe.InvasionRole==RiftPhase.Rival;
    bool RiftRivalEmpowered(Foe foe)=>RiftRivalFight(foe)&&RiftRivalProgress.Empowered(foe.Hp,foe.Max);

    // The normal delay is already the authoritative recovery. A genuine miss
    // pauses the rival for only that existing time; no extra damage multiplier,
    // forced stun or cooldown is invented.
    void RiftRivalMiss(Foe foe,float before,Vector3 playerBefore)
    {
        if(!RiftRivalFight(foe)||!Mathf.IsEqualApprox(before,life)||
            !body.Position.IsEqualApprox(playerBefore)||!Engaged(foe))return;
        foe.RivalOpening=true;
        foe.A.Tag.Text=RivalOpenCue(foe);
    }

    bool TickRiftRival(Foe foe,bool aggro,float dt)
    {
        if(!RiftRivalFight(foe)||!aggro)
        {
            foe.RivalOpening=false;
            foe.RivalCrescentParryUntil=0;
            return false;
        }
        if(RiftRivalEmpowered(foe)&&!foe.RivalPhaseSeen)
        {
            foe.RivalPhaseSeen=true;
            Pulse(foe.A.Pos,2.2f,new Color("f07aa6"),.43f);
            audio.Play(AnimeSfxKind.GargantaTear,1.1f,-11);
            Notify("Ena · Reversed pressure · Cero no longer needs your lock");
        }
        if(!foe.RivalOpening)return false;
        if(foe.Delay<=0||foe.Windup>0||foe.CastUntil>0||
            foe.A.Pos.DistanceTo(body.Position)>21)
        {
            foe.RivalOpening=false;
            foe.RivalCrescentParryUntil=0;
            return false;
        }
        foe.Delay=Mathf.Max(0,foe.Delay-dt);
        foe.A.LocalMotion=Vector3.Zero;
        foe.A.Tag.Text=RivalOpenCue(foe);
        foe.A.Pose(time,dt,false);
        return true;
    }

    // Dodge() calls this only when its existing melee check did not find
    // a threatened warning. A step across an already-safe lane is not a
    // perfect dodge; actual remaining cast time and position decide.
    bool RiftCeroThreat(Foe f)=>RiftRivalFight(f)&&f.Hp>0&&f.HadoWarning!=null&&
        f.CastUntil>time&&InHado(f,body.Position)&&ClearTownPath(f.HadoOrigin,body.Position);

    void RiftCeroDodge()
    {
        foreach(var f in foes)
        {
            if(!RiftCeroThreat(f)||f.CastUntil-time>dodge)continue;
            Perfect("Perfect dodge",f);
            return;
        }
    }

    // A committed Gran Rey has a wide, bright shaft and two exact boundary
    // rails. Only the existing lane predicate can hurt; this one retiring
    // mesh never follows the player or creates a second damage window.
    void RiftCeroImpact(Vector3 start,Vector3 end,bool contact)
    {
        var axis=end-start;
        float length=axis.Length(),w=RiftRivalProgress.HalfWidth;
        if(length<.1f)return;
        using var art=new AQInk.Drawing(axis,camera.GlobalTransform.Basis.Z);
        Vector3 P(float x,float y,float z)=>art.P(x,y,z);
        var edge=new Color("39132b");var red=new Color("ef477a");var white=new Color("ffe4e9");
        art.Quad(P(-w,-1.01f,0),P(w,-1.01f,0),P(w,-1.01f,length),P(-w,-1.01f,length),
            AQInk.Alpha(red,.32f),-.04f,.52f);
        foreach(int sign in new[]{-1,1})
        {
            art.Quad(P(sign*(w-.065f),-.98f,0),P(sign*w,-.98f,0),
                P(sign*w,-.98f,length),P(sign*(w-.065f),-.98f,length),AQInk.Alpha(white,.84f),-.04f,.54f);
        }
        art.Beam(length,w*.70f,edge,red,white);
        art.ChargeMotes(w*.86f,red,16);
        var impact=Vector3.Zero;
        if(contact)
        {
            impact=body.Position-start;
            impact.Y=0;
            art.Burst(impact,w*1.55f,white,10);
        }
        art.Play(worldActors,"RiftRival_CommittedGranRey",start+Vector3.Up*1.1f,
            impact,Vector3.Zero,.52f);
        audio.Play(AnimeSfxKind.BeamRoar,.94f,-8);
    }
}
