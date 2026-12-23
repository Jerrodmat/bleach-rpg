using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    // One guardian per region. Discarding its world also discards all ground markers.
    sealed partial class Foe
    {
        public float NextArt, SealUntil;
        public int SealedSlot, Notes;
        public MeshInstance3D? Echo;
        public float EchoRadius, EchoDuration, EchoEnd;
        public int EchoDamage;
        public string EchoName = "";

        public void ClearArt()
        {
            ResetTactics();
            ClearSignature();
            Echo?.QueueFree();
            Echo=null;
            NextArt=SealUntil=0;
            Notes=SealedSlot=0;
        }
    }

    Foe? Guardian => foes.Find(f=>f.Boss && f.Hp>0);
    int SealedSlot => !duel && Guardian is {} f && f.SealUntil>time ? f.SealedSlot : 0;

    string GuardianHint()
    {
        if (Guardian is not {} f) return "";
        if(SignatureHint(f) is {} hint)return hint;
        if(!Online && GuardianTacticsHint(f) is {} action)return action;
        if (f.SealUntil>time)
            return $"{j.Skill(f.SealedSlot)} sealed · {Mathf.CeilToInt(f.SealUntil-time)} s   /   Land a finisher or counter to break it";
        if (f.Echo!=null) return f.EchoName + "   /   Leave the marked area";
        return "";
    }

    void MarkGround(Foe f,string name,float radius,float duration,int damage, Vector3? origin=null)
    {
        f.EchoName=name;
        f.EchoEnd=time+duration;
        f.EchoDuration=duration;
        f.EchoRadius=radius;
        f.EchoDamage=damage;
        var paint=new ShaderMaterial { Shader=warningShader };
        paint.SetShaderParameter("echo_mark",true);
        var mark=new MeshInstance3D {
            Mesh=new PlaneMesh { Size=Vector2.One*radius*2 },
            Position=(origin??body.Position)+Vector3.Up*.085f, MaterialOverride=paint,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        };
        worldActors.AddChild(mark);
        f.Echo=mark;
        audio.Play(AnimeSfxKind.KidoChime, .78f+f.Notes*.24f, -9);
    }

    int GuardianDamage(Foe boss,int damage)
    {
        if(OnlineHost){
            int count=Form!=0&&life>0&&body.Position.DistanceTo(boss.A.Pos)<=SharedStoryProgress.Radius?1:0;
            foreach(var (id,m) in PartyMembers)
                if(id!=1&&m.Form!=0&&m.Hp>0&&m.Position.DistanceTo(boss.A.Pos)<=SharedStoryProgress.Radius)count++;
            damage=Balance.GuardianHit(damage,count);
        }
        if(!Online && boss.OpenUntil>time)damage=damage*6/5;
        int dealt=SignatureDamage(boss,damage);
        if(TracingToll && dealt>0)
            GD.Print($"[toll {time:F2}] dealt={dealt} stagger={boss.SignatureUntil<0} boss={boss.Hp-dealt} defeated={dealt==boss.Hp}");
        return dealt;
    }

    void OnGuardianHit(Foe f,int slot, Vector3? origin=null,int? step=null,string? technique=null)
    {
        if(SignatureHit(f))return;
        if (j.Realm==1 && f.SealUntil>time && slot==0 && (step??flow.Step)==3)
        {
            cooldown[f.SealedSlot-1]=0;
            f.SealUntil=0;
            Pulse(f.A.Pos,2.5f,cyan);
            audio.Play(AnimeSfxKind.SwordClash);
            return;
        }
        if (time<f.NextArt) return;
        if (j.Realm==0)
        {
            if(!Online && (f.Windup>0 || f.OpenUntil>time))return;
            // The Tollkeeper returns the first attack of each phrase to its point of origin.
            bool heavy=slot==4||slot==0&&(step??flow.Step)==3;
            string name=technique??(slot==0 ? flow.Beat.Name : j.Skill(slot));
            MarkGround(f,"Echo · "+name,heavy?3.6f:2.35f,heavy?1.35f:1.05f,heavy?30:17,origin);
            f.NextArt=time+3.6f;
        }
        else if (j.Realm==1 && slot>0 && technique==null)
        {
            f.SealedSlot=slot;
            f.SealUntil=time+7;
            f.NextArt=time+10;
            Beam(f.A.Pos,body.Position,new Color("bf78ff"),.18f);
            audio.Play(AnimeSfxKind.GargantaTear,1.2f,-10);
        }
    }

    void TickGuardian(Foe f)
    {
        bool aggro=Engaged(f);
        var target=OnlineHost?HuntTarget(f,body.Position,ref aggro):body.Position;
        if (!aggro) { f.ClearArt(); return; }
        if (j.Realm==2 && time>=f.NextArt && f.Echo==null &&
            (Online || f.Mind.Turns>0 && f.Windup<=0 && f.OpenUntil<=time && ClearTownPath(f.A.Pos,target)))
        {
            // Each voice aims afresh. A short pause separates the three-note phrases.
            if (f.Notes==0) f.Notes=3;
            int note=4-f.Notes--;
            MarkGround(f,$"Bone Choir · {note}/3",1.7f+.35f*note,.84f,10+4*note,target);
            f.NextArt=time+(f.Notes==0?5.2f:1.08f);
        }
        if (f.Echo is not {} mark) return;
        float left=f.EchoEnd-time;
        ((ShaderMaterial)mark.MaterialOverride).SetShaderParameter("progress",1-Mathf.Max(left,0)/f.EchoDuration);
        if (left>0) return;
        f.Echo=null;
        var center=mark.Position-Vector3.Up*.085f;
        mark.QueueFree();
        Pulse(center,f.EchoRadius,new Color("d295ff"),.2f);
        audio.Play(AnimeSfxKind.HitImpact,.74f,-9);
        if(OnlineHost)PartyBlast(f,center,f.EchoRadius,false,f.EchoDamage);
        else if (InsideBlast(body.Position,center,f.EchoRadius,false)) Hurt(f.EchoDamage,f);
    }
}
