using Godot;
using BleachRpg.Core.Combat;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    ClashGauge? clash;
    Foe clashFoe=null!;
    float clashReady;
    int clashSlot,clashDamage;
    bool challenged,clashChoirCero,clashGuardianMelee;
    float clashFoeRecovery=1.2f;
    MeshInstance3D clashSpark=null!, playerBeam=null!, hostileBeam=null!;
    Vector3 clashFrom, clashTo;
    Transform3D? clashView;
    ProceduralAnimeAudio.BeamStruggleLease? struggleAudio;

    (Foe? Target,bool Beam) FindClash()
    {
        if (Participating || time<clashReady || InFlight || dodge>0 || recovery>0 || practice!=null) return default;
        if(focus is {} choir&&ChoirCeroContest(choir)&&cooldown[0]<=0&&SealedSlot!=1&&
            energy>=ClashProgress.BeamCost)return(choir,true);
        bool MeleeWarning(Foe f)=>f.Hp>0 && f.Windup>0 && !f.Ring && f.MawMove==MawPattern.None &&
            (!f.Boss || f.AttackPlan.Melee) && InsideAttack(f) && Engaged(f);
        // In an overlapping pack, the explicitly locked legal warning is
        // the intended weapon exchange. Keep the original roster fallback
        // when that target cannot actually be clashed at this instant.
        if(focus is {} locked&&foes.Contains(locked)&&MeleeWarning(locked))return(locked,false);
        foreach(var f in foes)
            if(MeleeWarning(f))return(f,false);
        if (focus is { Hp:>0, Stun:<=0, Windup:<=0, SignatureUntil:0 } && !focus.A.InAir && cooldown[0]<=0 && SealedSlot!=1
            && energy>=ClashProgress.BeamCost && focus.A.Pos.DistanceTo(body.Position) is >=4 and <=18
            && Flat(focus.A.Pos-body.Position).Normalized().Dot(Forward)>.65f)
            return (focus,true);
        return default;
    }

    // Exact normal core-input resource and recovery gate (shared with the
    // Choir). Range is the original Attack slot 1/Cero targeting range, not
    // FindClash's shorter elective X range. This helper owns no input/state.
    bool FieldCastCoreReady(Foe f,int slot)
    {
        if(OnlineBusy||Participating||dodge>0||time<clashReady||f!=focus||f.Hp<=0||
            f.CastUntil<=time||Shielded(f)||f.SignatureLocked||!ChoirCoreReady(slot))return false;
        float range=slot==4&&Form==5||slot==1&&Form==2?30:20;
        return f.A.Pos.DistanceTo(body.Position)<=range&&ClearTownPath(body.Position,f.A.Pos);
    }

    void OfferClash()
    {
        if (duel || Online || panel!=null || !j.Awakened || clash!=null) return;
        // Prefer the earned short re-entry cue over an idle elective clash
        // offer. Actual X input still uses its original unchanged rules.
        if(GroundCounterPursuitReady)
        {
            hud.CombatHint="W + Shift  Pursue   /   LMB  Counter";
            return;
        }
        var (target,beam)=FindClash();
        if(focus is {} choir&&ChoirCeroContest(choir))
        {
            var choices=new List<string>(3);
            if(target==choir&&beam)
            {
                var contest=ContestAgainst(choir,1);
                choices.Add(contest.Close?"X Beam struggle · 15 SP":contest.FirstWins?
                    $"X Overpower {contest.BlockedPercent}% blocked · 15 SP":"X Outmatched");
            }
            foreach(int slot in new[]{1,4})
                if(ChoirCoreReady(slot))choices.Add(j.KeyForArt(slot)+" intercept");
            hud.CombatHint=choices.Count==0?"Choir Cero · Sidestep":
                string.Join(" / ",choices)+" · Sidestep";
            return;
        }
        if (focus is {} caster && caster.CastUntil>time){
            // A committed ordinary field cast uses the unchanged Attack/FindClash
            // authorities. Show only inputs which can intercept now, never
            // suggest an offensive (non-contest) shot while the contest cools.
            // The rival and other specialized cast hints keep their old path.
            if(FieldCastActor(caster))
            {
                var choices=new List<string>(3);
                if(target==caster&&beam)
                {
                    var castImpact=ContestAgainst(caster,1);
                    choices.Add(castImpact.Close?"X Beam struggle · 15 SP":castImpact.FirstWins?
                        $"X Overpower {castImpact.BlockedPercent}% blocked · 15 SP":"X Outmatched · 15 SP");
                }
                foreach(int slot in new[]{1,4})
                    if(FieldCastCoreReady(caster,slot))
                        choices.Add(Journey.KeyLabel(Array.IndexOf(hud.SkillIds,slot))+
                            (slot==1 && QuincyCrossfireReady(caster) ? " crossfire · 10 SP" : $" intercept · {slot*10} SP"));
                string defense=OfferQuincyOrbit(caster) ? "Sidestep or A/D + Shift for crossfire" :
                    caster.HadoWarning!=null?"Sidestep or Shift dodge":"Shift to dodge";
                hud.CombatHint=IncomingName(caster)+"   ·   "+
                    (choices.Count>0?string.Join(" / ",choices)+" · ":"")+defense;
                return;
            }
            int first=Array.IndexOf(hud.SkillIds,1), burst=Array.IndexOf(hud.SkillIds,4);
            string option=first<0?"":Journey.KeyLabel(first);
            if(Form==5&&burst>=0&&j.Unlocked(4)&&cooldown[3]<=0)
                option+=(option.Length>0?" or ":"")+Journey.KeyLabel(burst);
            if(caster.HadoWarning!=null)
            {
                string name=IncomingName(caster);
                hud.CombatHint=option.Length==0?$"{name}   ·   Sidestep or Shift dodge":
                    $"{name}   ·   {option} intercept / Sidestep";
                return;
            }
            if(option.Length==0){hud.CombatHint=$"{IncomingName(caster)}   ·   Shift to dodge";return;}
            hud.CombatHint=$"{IncomingName(caster)}   ·   {option} to intercept or Shift to dodge";
            return;
        }
        if (target==null) return;
        // A selected allied patrol can still be deliberately challenged by
        // the original X input, but an idle elective beam offer must not
        // conceal its rally affordance. Committed hostile tells still win.
        if(beam&&target==allyFocus&&Friendly(target))return;
        var impact=ContestAgainst(target,beam?1:0);
        string result=impact.Close?(beam?"Beam struggle":"Weapon clash"):
            impact.FirstWins?$"Overpower   ·   {impact.BlockedPercent}% blocked":"Outmatched   ·   Dodge instead";
        hud.CombatHint="X   "+result+(beam?"   /   "+IncomingName(target)+"   ·   15 SP":"")+
            (!beam&&BannerClashFirst(target)?impact.Close||impact.FirstWins?
                " · Win to stop echo":" · Loss leaves echo":"");
    }

    bool ClashInput(InputEvent input)
    {
        if (duel || Online || panel!=null || !j.Awakened) return false;
        if (input is not InputEventKey {Pressed:true,Echo:false} key) return clash!=null;
        if (clash!=null)
        {
            if (key.Keycode==Key.Escape) FinishClash(ClashWinner.FighterB);
            else if (key.Keycode==Key.X)
            {
                var grade=clash.Match.Press(key.ShiftPressed);
                bool scored=grade!=BeatRating.MissOrSpamLockout;
                clash.Feedback=scored?grade.ToString():"Miss";
                clash.FeedbackUntil=clash.Match.Tick+17;
                if (scored)
                {
                    audio.Play(clash.Match.Ranged?AnimeSfxKind.KidoChime:AnimeSfxKind.SwordClash,1.2f,-9);
                    HitSparks(clashSpark.Position,(clashTo-clashFrom).Normalized(),grade==BeatRating.Perfect);
                    spirit.Burst();
                    if (!clash.Match.Ranged) player.Parry(true);
                }
            }
            return true;
        }
        if (key.Keycode!=Key.X) return false;
        var (foe,beam)=FindClash();
        if (foe==null)
        {
            Notify(time<clashReady?$"Clash ready in {Mathf.CeilToInt(clashReady-time)} s":
                $"X inside a direct warning, or lock on at 4–18 m with {j.Skill(1)} ready and 15 SP.");
            return true;
        }
        BeginContest(foe,beam?1:0,true);
        return true;
    }

    void BeginContest(Foe foe,int slot,bool challenge)
    {
        bool beam=slot!=0;
        bannerClashReply=!beam&&BannerClashFirst(foe);
        bannerClashWave=contractSerial;
        // Snapshot the actual committed boss attack before ClearWarning.
        // Its existing damage and recovery, not a generic Gran Rey cast,
        // own this one contest whether it resolves instantly or via timing.
        clashChoirCero=beam&&ChoirCeroContest(foe);
        // A close weapon contest settles the actual committed melee blow,
        // not the larger legacy generic blast. Keep all existing contest outcomes.
        clashGuardianMelee=!beam&&GuardianMeleeClash(foe);
        clashFoeRecovery=clashChoirCero||clashGuardianMelee?foe.AttackPlan.Recovery:1.2f;
        var impact=ContestAgainst(foe,slot);
        clashSlot=slot;
        challenged=challenge;
        clashDamage=foe.ContractKind>=0?Contracts.Enemy(foe.ContractTier,foe.ContractKind).Damage:
            beam?IncomingDamage(foe):(foe.Boss?26:9)+4*j.Realm;
        // X against an already committed thrust interrupts one beat,
        // not the entire two-beat contract budget. Preserve its authored
        // first/echo share before ClearWarning cancels the current tell.
        // Elective ranged challenges and single-beat attacks are unchanged.
        if(!beam && foe.Windup>0 && foe.ContractKind>=0)
            clashDamage=ContractAttack.Damage(foe.ContractKind,clashDamage,foe.SecondBeat);
        if(clashChoirCero||clashGuardianMelee)clashDamage=foe.AttackPlan.Damage;
        if(beam&&challenge){energy-=ClashProgress.BeamCost;cooldown[0]=2;}
        foe.NextCast=time+8;
        CancelBasic();
        flow=new CombatFlow();
        guard=false;
        body.Velocity=Vector3.Zero;
        player.LocalMotion=Vector3.Zero;
        ClearWarning(foe);
        var delta=Flat(foe.A.Pos-body.Position);
        player.Root.Rotation=Vector3.Up*Facing(delta);
        foe.A.Root.Rotation=Vector3.Up*Facing(-delta);
        foe.A.Rig.VisualRoot.Show();
        foe.A.Tag.Hide();
        foe.A.Swing=.34f;
        clashFrom=body.Position+Vector3.Up*1.24f;
        clashTo=foe.A.Pos+Vector3.Up*(foe.Boss?2.05f:1.27f);
        if(!impact.Close){
            BreakThrough(foe,slot,impact);
            return;
        }
        clashFoe=foe;
        clash=new ClashGauge { Match=new ClashProgress(beam,energy,paid:true),
            Pair=$"{(beam?slot==4&&GranRey?"Gran Rey Cero":j.Skill(slot):"Strike")}  {impact.FirstPower}   /   {(beam?(clashChoirCero?"Choir Cero":IncomingName(foe)):"Strike")}  {impact.SecondPower}" };
        menus.AddChild(clash);
        clashSpark=new MeshInstance3D { Mesh=new SphereMesh(),MaterialOverride=Glow(new Color("fff0b5")),
            Position=clashFrom.Lerp(clashTo,.5f),Scale=Vector3.One*.55f };
        worldActors.AddChild(clashSpark);
        if (beam)
        {
            playerBeam=MakeRay(SpiritTone);
            hostileBeam=MakeRay(ember);
            player.Skill=slot;
            player.Swing=.34f;
        }
        else player.Parry(true);
        // Only the actual close solo ranged match owns the long energy
        // field. Nonclose BreakThrough, blade and PvP retain their old cues.
        if(beam)struggleAudio=audio.PlayBeamStruggle();
        else audio.Play(AnimeSfxKind.SwordClash,1,-8);
        hud.Message=hud.Prompt=hud.CombatHint="";
        hud.Sensing=false;
    }

    MeshInstance3D MakeRay(Color tint)
    {
        var ray=new MeshInstance3D { Mesh=new BoxMesh { Size=new(.58f,.58f,1) },
            MaterialOverride=Glow(tint.Lightened(.76f)) };
        worldActors.AddChild(ray);
        var corona=new ShaderMaterial { Shader=GD.Load<Shader>("res://shaders/bleach_energy_beam.gdshader") };
        corona.SetShaderParameter("core_color",tint.Lightened(.16f));
        corona.SetShaderParameter("outer_color",tint);
        corona.SetShaderParameter("energy_intensity",1.65f);
        corona.SetShaderParameter("alpha_fade",.52f);
        ray.AddChild(new MeshInstance3D {
            Mesh=new CylinderMesh { TopRadius=1.1f,BottomRadius=.62f,Height=1,RadialSegments=20 },
            RotationDegrees=new(-90,0,0),MaterialOverride=corona,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        });
        return ray;
    }

    // A sideways view makes the contact point readable. Fall back to the regular
    // orbit in alleys and whenever reduced camera movement is enabled.
    void FrameClash()
    {
        var span=Flat(clashTo-clashFrom);
        if(!cinematic || span.Length()<.2f)return;
        var side=span.Normalized().Cross(Vector3.Up);
        var center=(clashTo+clashFrom)*.5f;
        float distance=Mathf.Max(!duel&&clashFoe.Boss?8:5.2f,span.Length()*.84f);
        foreach(int sign in new[]{1,-1})
        {
            var pos=center+distance*(side*sign+Vector3.Up*.26f);
            bool Clear(Vector3 to)
            {
                using var ray=PhysicsRayQueryParameters3D.Create(pos,to,1,[body.GetRid()]);
                using var hit=GetWorld3D().DirectSpaceState.IntersectRay(ray);
                return hit.Count==0;
            }
            if(!Clear(center)||!Clear(clashFrom)||!Clear(clashTo))continue;
            clashView=camera.Transform;
            camera.Position=pos;
            camera.LookAt(center-Vector3.Up*.26f);
            camera.ResetPhysicsInterpolation();
            break;
        }
    }

    bool TickClash()
    {
        if (clash==null) return false;
        var match=clash.Match;
        if(match.Tick==0)FrameClash();
        match.Advance(Input.IsKeyPressed(Key.Shift));
        energy=hud.Energy=match.Spirit;
        float clock=time+match.Tick/60f;
        float size=.23f+.05f*Mathf.Sin(clock*21);
        clashSpark.Position=clashFrom.Lerp(clashTo,.5f+match.Push*.43f);
        clashSpark.Scale=Vector3.One*(match.Ranged?3:1.6f)*size;
        void Aim(MeshInstance3D ray,Vector3 start)
        {
            var end=clashSpark.Position;
            ray.Position=start.Lerp(end,.5f);
            ray.Scale=new(size,size,Mathf.Max(.01f,start.DistanceTo(end)));
            ray.LookAt(end);
        }
        if(match.Ranged)
        {
            Aim(playerBeam,clashFrom);
            Aim(hostileBeam,clashTo);
        }
        // Hold the cast at contact and let the moving sphere carry the struggle.
        if(!match.Ranged||match.Tick<=9)player.Pose(clock,1f/60,false,!match.Ranged);
        if(match.Tick<=9)clashFoe.A.Pose(clock,1f/60,false);
        clash.QueueRedraw();
        if(match.Result!=ClashWinner.InProgress) FinishClash(match.Result);
        return true;
    }

    void FinishClash(ClashWinner result)
    {
        var match=clash!.Match;
        energy=match.Spirit;
        clash.QueueFree();
        clash=null;
        if(clashView is {} view)
        {
            camera.Transform=view;
            camera.ResetPhysicsInterpolation();
            clashView=null;
        }
        clashReady=time+ClashProgress.Recovery;
        clashSpark.QueueFree();
        if(match.Ranged)
        {
            audio.StopBeamStruggle(struggleAudio);
            struggleAudio=null;
            audio.PlayBeamStruggleCollapse(); // real terminal only; not a hit
            playerBeam.QueueFree();
            hostileBeam.QueueFree();
        }
        var foe=clashFoe;
        clashFoe=null!;
        foe.Delay=clashFoeRecovery;
        foe.A.Swing=0;
        player.CancelStrike();
        if(result==ClashWinner.FighterA)
        {
            Pulse(foe.A.Pos,2,SpiritTone);
            if(match.Ranged)
            {
                Notify("Beam breakthrough");
                Beam(body.Position,foe.A.Pos,SpiritTone,.58f);
                ApplyDamage(clashSlot,foe,challenged?j.Power*4:ArtPower(clashSlot),challenged?18:30);
            }
            else
            {
                // A genuinely won timed melee clash leaves the guardian
                // planted only for its existing recovery. No exposure,
                // launch token, extra spirit, or new automatic attack.
                if(clashGuardianMelee&&GuardianMeleeRecoilOwner(foe))
                    foe.MeleeClashRestUntil=time+clashFoeRecovery;
                Notify("Clash won   ·   Riposte");
                flow.RewardTiming(time);
                counterTarget=foe;
                Attack(0);
            }
        }
        else if(result==ClashWinner.FighterB)
        {
            Notify(match.Ranged?"Beam overpowered":"Guard broken");
            Pulse(body.Position,2,ember);
            Hurt(clashDamage,foe);
        }
        else Notify("Stalemate   ·   No damage");
        ResolveBannerClash(foe,result==ClashWinner.FighterA,!match.Ranged);
    }
}
