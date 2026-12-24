using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    // One guardian per region. Discarding its world also discards all ground markers.
    sealed partial class Foe
    {
        public float NextArt, SealUntil, SealPrimingUntil;
        public MeshInstance3D? SealMark;
        public int SealedSlot, Notes;
        public MeshInstance3D? Echo;
        public float EchoRadius, EchoDuration, EchoEnd;
        public int EchoDamage;
        public string EchoName = "";
        public Vector3? EchoBowOrigin; // committed solo Tollkeeper direction only

        public void ClearArt()
        {
            ResetTactics();
            ClearMagistrateWrit(reset:true);
            ClearSignature();
            Echo?.QueueFree();
            Echo=null;
            EchoBowOrigin=null;
            ClearChoirRoute();
            ClearSealTell();
            NextArt=SealUntil=0;
            Notes=SealedSlot=0;
        }

        public void ClearSealTell()
        {
            SealMark?.QueueFree();
            SealMark=null;
            SealPrimingUntil=0;
        }
    }

    Foe? Guardian => foes.Find(f=>f.Boss && f.Hp>0);
    int SealedSlot => !duel && Guardian is {} f
        ? WardenSealProgress.ActiveSlot(f.SealedSlot,time,f.SealUntil,f.SealPrimingUntil):0;
    int PrimedSealSlot=>!duel&&!Online&&!OnlineBusy&&j.Realm==1&&Guardian is {} f&&
        WardenSealProgress.Priming(time,f.SealUntil,f.SealPrimingUntil)?f.SealedSlot:0;

    string WardenSealHint(Foe f)
    {
        if(j.Realm!=1||f.SealUntil<=time||f.SealedSlot is <1 or >4)return "";
        string key=j.KeyForArt(f.SealedSlot);
        if(WardenSealProgress.Priming(time,f.SealUntil,f.SealPrimingUntil))
            return $"Seal {key} priming · Finisher or counter · {f.SealPrimingUntil-time:0.0}s";
        if(!Online&&!OnlineBusy)return $"{key} sealed · Finisher or counter · {f.SealUntil-time:0.0}s";
        return $"{j.Skill(f.SealedSlot)} sealed · {Mathf.CeilToInt(f.SealUntil-time)} s   /   Land a finisher or counter to break it";
    }

    string GuardianHint()
    {
        if (Guardian is not {} f) return "";
        if(SignatureHint(f) is {} hint)return hint;
        // A reflected attack is the live danger when the archer is moving.
        // Do not let a generic pursuit or follow-up cue hide the actual mark.
        if(j.Realm==0&&!Online&&!OnlineBusy&&f.Echo is {} echo)
        {
            var center=echo.Position-Vector3.Up*.085f;
            bool inMark=InsideBlast(body.Position,center,f.EchoRadius,false);
            string reply=f.EchoBowOrigin is {} bow?
                TollEchoApproach(f,center,bow)? "Advance clear · Hold for opening":
                inMark?"Advance past mint edge · Or leave circle":"Safe · Advance toward mint edge for opening":
                inMark?"Leave the marked circle":"Safe";
            return $"{f.EchoName} · {reply} / {Mathf.Max(0,f.EchoEnd-time):0.0}s";
        }
        if(ChoirReturnHint(f) is {} choir)return choir;
        if(!Online && GuardianTacticsHint(f) is {} action)return action;
        if (WardenSealHint(f) is {Length:>0} seal)return seal;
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
        f.EchoBowOrigin=null;
        if(j.Realm==0&&!Online&&!OnlineBusy&&f.Boss&&
            TollEchoAdvance.CanMark(TollEchoValue(mark.Position-Vector3.Up*.085f),TollEchoValue(f.A.Pos),radius))
        {
            f.EchoBowOrigin=f.A.Pos;
            PaintTollEchoArrow(mark,f.A.Pos,radius);
        }
        audio.Play(AnimeSfxKind.KidoChime, .78f+f.Notes*.24f, -9);
    }

    static System.Numerics.Vector3 TollEchoValue(Vector3 p)=>new(p.X,p.Y,p.Z);

    bool TollEchoApproach(Foe f,Vector3 center,Vector3 bow)=>
        !Online&&!OnlineBusy&&j.Realm==0&&f.Boss&&f.Hp>0&&life>0&&
        f.OpenUntil<=time&&f.Windup<=0&&f.SignatureUntil==0&&
        TollEchoAdvance.Qualifies(TollEchoValue(center),TollEchoValue(bow),
            TollEchoValue(body.Position),f.EchoRadius)&&Engaged(f)&&
        ClearTownPath(f.A.Pos,body.Position)&&ClearTownPath(bow,body.Position);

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
        // A real accepted hit during the earned punish/step cancels the optional reply.
        if(f.TollReangleSign!=0||f.TollReangleGoal!=null)ClearTollVolleyReangle(f);
        if(f.FourGates!=WardenGateStage.None)f.ClearFourGates();
        if(SignatureHit(f))return;
        if (j.Realm==1 && f.SealUntil>time && slot==0 && (step??flow.Step)==3)
        {
            cooldown[f.SealedSlot-1]=0;
            f.SealUntil=0;
            f.ClearSealTell();
            Pulse(f.A.Pos,2.5f,cyan);
            audio.Play(AnimeSfxKind.SwordClash);
            return;
        }
        if (time<f.NextArt) return;
        if (j.Realm==0)
        {
            if(!Online && (f.Windup>0 || f.OpenUntil>time || f.ParriedUntil>time))return;
            // The Tollkeeper returns the first attack of each phrase to its point of origin.
            bool heavy=slot==4||slot==0&&(step??flow.Step)==3;
            string name=technique??(slot==0 ? flow.Beat.Name : j.Skill(slot));
            MarkGround(f,"Echo · "+name,heavy?3.6f:2.35f,heavy?1.35f:1.05f,heavy?30:17,origin);
            f.NextArt=time+3.6f;
        }
        else if (j.Realm==1 && slot>0 && technique==null)
        {
            // Honor a solo earned opening; keep any prior seal intact.
            if(!Online && (f.OpenUntil>time || f.ParriedUntil>time))return;
            f.SealedSlot=slot;
            f.SealUntil=time+WardenSealProgress.Lease;
            f.NextArt=time+WardenSealProgress.Cooldown;
            // An explicitly solo seal starts with a readable commitment.
            // Its absolute old expiry never moves; this is time to interrupt,
            // not an extra attack, damage, or longer lock.
            if(!Online&&!OnlineBusy)
            {
                f.SealPrimingUntil=time+WardenSealProgress.Prime;
                PrimeWardenSealMark(f);
            }
            Beam(f.A.Pos,body.Position,new Color("bf78ff"),.18f);
            audio.Play(AnimeSfxKind.GargantaTear,1.2f,-10);
        }
    }

    void TickGuardian(Foe f)
    {
        bool aggro=Engaged(f);
        var target=OnlineHost?HuntTarget(f,body.Position,ref aggro):body.Position;
        if (!aggro) { f.ClearArt(); return; }
        if(j.Realm==1)TickWardenSealMark(f);
        if (j.Realm==2 && time>=f.NextArt && f.Echo==null &&
            (Online || f.Mind.Turns>0 && f.Windup<=0 && f.OpenUntil<=time && f.ParriedUntil<=time && ClearTownPath(f.A.Pos,target)))
        {
            // Each voice aims afresh. A short pause separates the three-note phrases.
            if (f.Notes==0) f.Notes=3;
            int note=4-f.Notes--;
            MarkGround(f,$"Bone Choir · {note}/3",1.7f+.35f*note,.84f,10+4*note,target);
            f.NextArt=time+(f.Notes==0?5.2f:1.08f);
            BeginChoirReturnNote(f,note,target);
        }
        if (f.Echo is not {} mark) return;
        float left=f.EchoEnd-time;
        ((ShaderMaterial)mark.MaterialOverride).SetShaderParameter("progress",1-Mathf.Max(left,0)/f.EchoDuration);
        if (left>0) return;
        f.Echo=null;
        var bow=f.EchoBowOrigin;
        f.EchoBowOrigin=null;
        var center=mark.Position-Vector3.Up*.085f;
        mark.QueueFree();
        Pulse(center,f.EchoRadius,new Color("d295ff"),.2f);
        audio.Play(AnimeSfxKind.HitImpact,.74f,-9);
        if(OnlineHost)PartyBlast(f,center,f.EchoRadius,false,f.EchoDamage);
        else
        {
            bool inside=InsideBlast(body.Position,center,f.EchoRadius,false);
            float before=life;
            if(inside)Hurt(f.EchoDamage,f);
            ResolveChoirReturnNote(f,center,inside,before);
            // Only a physical exit towards the committed bow origin gives
            // a counter window. Retreat/side/jump remains safe, but cannot
            // turn unrelated evasion, guard or a hit into this opening.
            if(!inside&&bow is {} origin&&TollEchoApproach(f,center,origin))
            {
                float lease=GuardianAttack.For(GuardianMove.Arrow).Recovery;
                f.Repositioning=false;
                f.OpenUntil=time+lease;
                f.Delay=Mathf.Max(f.Delay,lease+.6f);
                BossMotion(f,Vector3.Zero);
                f.A.Dashing=false;
                f.A.Tag.Text="EXPOSED";
                GuardianOpeningFlash(f,false);
                Notify("Returning echo outpaced · Exposed");
            }
        }
    }
}
