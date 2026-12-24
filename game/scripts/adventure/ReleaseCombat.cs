using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    ReleaseState release = new();
    bool Released => !duel && release.Active;

    void ActivateRelease()
    {
        if (duel) return;
        flow.DropTechnique();
        if (!j.ReleaseUnlocked)
        {
            Notify(!j.Awakened ? "Awaken first, then finish your origin trial." :
                Form==5 && j.OriginComplete ? j.ArrancarQuestHint : j.OriginHint);
            return;
        }
        if (Released)
        {
            if(release.DemiPath)
            {
                if(Online || OnlineBusy || inDojo)return;
                if(release.DemiActive)
                {
                    if(!release.TryInvokeReforgedBankai(j,true))
                    {
                        Notify("Demi-Hollow · Land a qualified Cero pair, then V for reforged Bankai.");
                        return;
                    }
                    // Continue through the EXACT ordinary Bankai reveal,
                    // clock/energy/audio and skill refresh below.
                }
                else
                {
                    if(!release.TryInvokeDemi())
                    {
                        Notify("Demi-Hollow path · Land a perfect counter on its original foe, then V.");
                        return;
                    }
                    using var qaDemiAccepted=QaPhaseTape.Measure(QaPhase.ReleaseAccepted);
                    dash=0;
                    ShowRegalia(revealFromStart:true);
                    CueReleaseCamera(ReleaseAge);
                    RefreshSkills();
                    AbilityEffect(0,body.Position,body.Position,0);
                    Notify("Demi-Hollow · Step ready. First qualified Cero pair +15 SP.");
                    return;
                }
            }
            else if(release.RimeCompletionPath)
            {
                if(Online || OnlineBusy || inDojo)return;
                if(release.RimeComplete)
                {
                    Notify("Complete Bankai active · No further release.");
                    return;
                }
                if(!release.TryCompleteRime())
                {
                    Notify($"Daiguren · {release.RimeFlowers} ice flowers remain.");
                    return;
                }
                // Reveal is local presentation; the actual Bankai clock and SP stay unchanged.
                using var qaRimeAccepted=QaPhaseTape.Measure(QaPhase.ReleaseAccepted);
                ShowRegalia(revealFromStart:true);
                CueReleaseCamera(ReleaseAge);
                RefreshSkills();
                // The school signature owns its cast audio; do not double-play a generic burst.
                AbilityEffect(0,body.Position,body.Position,0);
                Notify("Complete Daiguren · First qualified aerial finale briefly holds an ordinary foe.");
                return;
            }
            else if (!release.Advance(j,allowLegacy:!Online && !OnlineBusy,
                allowRime:!Online && !OnlineBusy && !inDojo))
            {
                if(release.TrueTwin){Notify("Twin Shikai only · Select Demi for reforged or Original for early Bankai after release.");return;}
                if(Form==1 && !j.BankaiUnlocked && !j.OpeningActive)Notify("Bankai locked   ·   J   The unstruck bell");
                if(Form==2 && j.CanSurvey && !j.VollstandigUnlocked)Notify(j.SurveyForm+" locked   ·   J   "+j.SurveyTitle);
                if(Form==5 && !j.SegundaEtapa)Notify("Segunda Etapa locked   ·   J   "+j.ArrancarQuestTitle);
                return;
            }
        }
        else if (!release.Start(j,allowTwin:!Online && !OnlineBusy && !inDojo)) { Notify("Build release with live hits, finishers and counters."); return; }
        using var qaAccepted=QaPhaseTape.Measure(QaPhase.ReleaseAccepted);
        // Accepted ordinary Bankai only: the previous visual still owns
        // the actual living flame until ShowRegalia exchanges the sword.
        var zankaHeat=release.Bankai && !Guest && !inDojo && practice==null &&
            ReleaseRegalia.ZankaHeatCondensationEnabled
            ?player.RegaliaFx?.CaptureZankaHeat():null;
        ShowRegalia();
        if(zankaHeat is {} heat)player.RegaliaFx?.BeginZankaHeatCondensation(heat);
        if(ReleaseRegalia.FloodSharkRevealEnabled && Form==5 && j.ActiveSchool?.Name=="Flood Shark" &&
            AllowFloodSharkReveal())player.RegaliaFx?.BeginFloodSharkReveal();
        CueReleaseCamera();
        RefreshSkills();
        bool signature=Form==1 && SchoolSignatures.Has(j.ActiveSchool?.Name);
        if(!signature && !PlayFactionCue(j.ActiveSchool?.Name,true,false))
            audio.Play(AnimeSfxKind.BankaiBurst, .85f + Form * .06f, -7);
        bool secondarySignature=Form==1 && ZanSecondarySignatures.Has(j.ActiveSchool?.Name);
        bool quincyReveal=Form==2 && QuincyActivationInk.Has(j.ActiveSchool?.Name);
        if(signature || secondarySignature || quincyReveal || Form==4 || (Form==3 && HollowInkEffects.Has(j.ActiveSchool?.Name)) || AQSecondarySignatures.Has(Form,j.ActiveSchool?.Name))
            AbilityEffect(0,body.Position,body.Position,0);
        energy = 100;
        if(j.DemonstrateShikai(release))
        {
            ShowOpeningStep();
            Progress("Shikai   ·   Bloom, Bellflower!   /   Graduation approved");
            return;
        }
        if(release.DemiPath)
        {
            Notify("Demi path · Counter → V → qualified Cero pair → V for reforged Bankai.");
            return;
        }
        if(release.TrueTwin){Notify("Twin Shikai · First paired finale +15 SP and step. Select Demi path for reforged Bankai.");return;}
        if(release.Bankai)
        {
            if(release.ReforgedBankai)
            {
                Notify("Reforged Bankai · Tensa Zangetsu (solo) · Ordinary +25% damage; no further release.");
                return;
            }
            if(release.RimeCompletionPath)
            {
                Notify("Daiguren · Solo completion: press V after all 3 ice flowers fade in 6s (game timing).");
                return;
            }
            Notify(release.LegacyZabimaru
                ? "Hihiō Zabimaru · Solo recall · +15% damage / +12 SP on live ground finishers"
                : "Bankai   ·   "+(j.ActiveSchool?.AdvancedTitle??j.ActiveSchool?.Title??"Bellflower")+"   /   +25% damage");
            return;
        }
        if(release.Vollstandig){Notify("Vollständig   ·   +30% damage   /   +5 SP per hit");return;}
        if(release.Segunda){Notify("Segunda Etapa   ·   "+Journey.AspectName(j.Aspect));return;}
        string next=release.NextForm(j,allowLegacy:!Online && !OnlineBusy,allowRime:!Online && !OnlineBusy && !inDojo);
        if(release.FinalForm || next.Length>0)
        {
            string form=release.FinalForm ? "Final Form   ·   +20% damage" : j.ReleaseTitle;
            Notify(form+(next.Length>0 ? "   /   V again for "+next : ""));
            return;
        }
        var style=ReleaseStyle.For(j,release.Segunda);
        Notify($"{j.ActiveSchool?.Title??style.Name}   ·   {style.Stat}   /   {j.KeyForArt(12)}   {CombatTechniqueName(12)}");
    }

    void TickRelease(float dt)
    {
        if(player.ReleaseCharacterActingArmed&&!ReleaseCharacterActingLocal)
            player.ClearReleaseCharacterActing();
        if(ReleaseRegalia.FloodSharkRevealEnabled && player.RegaliaFx is { ShowingFloodSharkReveal:true } tide &&
            (!Released || !AllowFloodSharkReveal()))tide.ClearFloodSharkReveal();
        if (!Released) { if(!duel)AnimateRegalia(dt); return; }
        release.Tick(dt);
        if (!Released) {
            releaseRevealPower=-1;
            player.RegaliaFx?.Fold();
            if(ReleaseCharacterActingLocal)player.CueReleaseCharacterFold();
            audio.Play(AnimeSfxKind.KidoChime,.67f,-13);
            spirit.Scale=Vector3.One;
            spirit.InRelease(false);
            RefreshSkills();
            return;
        }
        AnimateRegalia(dt);
        if(Form==4)spirit.Scale = Vector3.One * (1.18f + .06f * Mathf.Sin(time * 5));
    }

    void CreditOrigin(int slot, float distance, ref string reward)
    {
        if (!j.Awakened) return;
        if(j.IsDraftRehearsal)
        {
            // Same already-earned release charging, no origin progression.
            release.Land(false,slot==0&&flow.Countering,slot==0&&flow.Step==3,slot>0);
            return;
        }
        bool wasComplete = j.ReleaseUnlocked;
        string trial = j.OriginHit(slot,flow.Step,flow.Aerial,flow.Countering,distance);
        if (!wasComplete && j.ReleaseUnlocked) trial+=j.OpeningActive ? "   /   Choose a school after the crossing" :
            $"   /   G   Choose from {j.SchoolsAt(0)} schools";
        if (trial.Length > 0) reward = reward.Length == 0 ? trial : reward + " · " + trial;
        if (j.ReleaseUnlocked)
            release.Land(!wasComplete,slot==0 && flow.Countering,slot==0 && flow.Step==3,slot>0);
    }

    // Project along the same three-dimensional axis as the visible beam.
    bool Piercing(int slot) => (Form==5 && (slot==4 || Released && slot==1))
        || (Released && Form==2 && slot<=1);

    bool InStrike(Foe foe, Foe target, int slot, float range, Vector3 axis)
    {
        if (foe.Hp <= 0) return false;
        var delta = foe.A.Pos - body.Position;
        if (Released && Form==4 && slot==0) return foe.A.Pos.DistanceTo(target.A.Pos) <= 7;
        if (Released && Form==1 && slot==0 && flow.Step==3 && foe.A.Pos.DistanceTo(target.A.Pos)<=(release.Bankai?8:5)) return true;
        if (delta.Length() > range) return false;
        if (foe==target) return true;
        if (!Piercing(slot)) return slot>1;
        float along = delta.Dot(axis);
        float width = Form==5 ? 1.8f : 1.1f;
        return along>0 && (delta-axis*along).LengthSquared() <= width*width;
    }

    void StrikeEffect(Foe foe, Foe target, int slot)
    {
        if (Form==4 && (slot is 1 or 2 || Released && slot==0 && foe!=target))
        {
            Chain(slot==0 ? target.A.Pos : body.Position,foe.A.Pos);
            if (foe.Hp>0 && !foe.Heavyweight && !(foe.ContractElite&&foe.Windup>0) && slot!=0)
            {
                // The existing hit-reaction integrator checks walls along this pull.
                var toward = Flat(body.Position-foe.A.Pos);
                ClearWarning(foe);
                foe.Stun=.39f;
                foe.Shove=toward.Normalized()*Mathf.Clamp((toward.Length()-1.8f)*8.8f,0,70);
            }
        }
        if (Released && Form==1 && slot==0 && flow.Step==3 && foe==target)
            Pulse(foe.A.Pos,release.Bankai?8:5,SpiritTone,.26f);
        if (Released && Form==3 && foe!=practice)
        {
            life=Mathf.Min(MaxLife,life+6);
            if (foe.Hp<=0) { cooldown[1]=0; dash=0; }
        }
    }

    void Chain(Vector3 from, Vector3 to)
    {
        var span = to-from;
        if (span.LengthSquared()<.01f) return;
        int links = Mathf.Clamp(Mathf.CeilToInt(span.Length()/.32f),3,60);
        var mesh = new TorusMesh { InnerRadius=.064f, OuterRadius=.098f, Rings=12, RingSegments=5 };
        var basis = Basis.LookingAt(span, Mathf.Abs(span.Normalized().Y)>.98f ? Vector3.Right : Vector3.Up);
        var batch = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh=mesh, InstanceCount=links };
        for (int i=0;i<links;i++)
        {
            float t=(i+.5f)/links;
            var frame=basis.Rotated(span.Normalized(),(i%2)*Mathf.Pi/2).ScaledLocal(new(1,1,span.Length()/links*6.6f));
            batch.SetInstanceTransform(i,new Transform3D(frame,span*t+Vector3.Up*(1-.24f*Mathf.Sin(t*Mathf.Pi))));
        }
        var chain=new MultiMeshInstance3D { Multimesh=batch, Position=from, MaterialOverride=Glow(SpiritTone.Lightened(.28f)) };
        worldActors.AddChild(chain);
        var tween=chain.CreateTween();
        tween.TweenInterval(.09f);
        tween.TweenProperty(chain,"scale",Vector3.One*.04f,.15f);
        tween.TweenCallback(Callable.From(chain.QueueFree));
    }
}
