using Godot;

namespace Adventure;

public partial class Expedition
{
    FormationCitationRun? formationCitation;
    void ResetFormationCitation()=>formationCitation=null;

    bool FormationFieldFree=>FormationCitationBook.Enabled&&!duel&&!inDojo&&!Online&&!OnlineBusy&&
        !PartyJoined&&PartyMembers.Count<=1&&life>0&&!HasFieldActivity&&!Participating&&
        j.Invasion==RiftPhase.Quiet&&invader==null;
    bool FormationContext(FormationCitationRun run)=>FormationFieldFree&&
        j.CanStartFormationCitation(run.Side)&&j.Realm==run.Realm&&j.Route==run.Route&&
        j.ActiveSchool?.Name==run.School&&run.Live(time);
    string? FormationCitationLock(bool atWatch)
    {
        if(!FormationCitationBook.Enabled||j.OpeningActive||j.IsTestRun||!j.Awakened)
            return "Awaken and finish the opening journey.";
        if(!FormationFieldFree)return "Finish the current solo field activity first.";
        if(j.Allegiance==Banner.None)return "Pledge a faction in T first.";
        if(j.FormationCitation(j.Allegiance)!=null)return "This banner’s formation citation is already earned.";
        if(j.WestOwner!=j.Allegiance)return "Capture this realm’s West watch for your own banner first.";
        if(j.Reputation(j.Allegiance)<FormationCitationBook.RenownGate)return "Reach Sentinel · 4 faction renown.";
        if(j.ActiveSchool is not {} school||!j.Proven(school))return "Master and equip a release school in G first.";
        if(j.KeyForArt(12)=="Equip via F1")return "Bind the mastered release finale in F1 first.";
        if(!atWatch||!Near(westPost))return "Visit your own West watch to accept.";
        if(!CanReadHere||SkillEditLocked()||Flying||AirWalking||!body.IsOnFloor())
            return "Land and return to safety at the watch.";
        return j.CanStartFormationCitation(j.Allegiance)?null:"Earn your banner’s prerequisites first.";
    }

    void OpenFormationCitations()
    {
        if(!FormationCitationBook.Enabled||duel||j.Route==0)return;
        string? locked=FormationCitationLock(Near(westPost));
        var list=LedgerShell("FormationCitations","Formation citations   /   Banner’s witness",
            "Territory means more than a flag. Stand where your allies can protect you, read a real rival’s attack, and answer with the release you already mastered.\n"+
            (formationCitation!=null?FormationStatus():locked??"Ready here at your watch."),out var surface);
        var grid=LedgerColumns(list,surface);
        foreach(var side in new[]{Banner.Home,Banner.Lantern})
        {
            var earned=j.FormationCitation(side);
            string title=side==Banner.Home?j.HomeFaction:"Lantern Pact";
            string color=side==Banner.Home?"f4c574":"89dfd4";
            var card=LedgerCard(grid,earned!=null?"CITATION EARNED":side==j.Allegiance?"YOUR BANNER":"ANOTHER BANNER",color,
                earned?.Motif??(side==Banner.Home?Motif.Fang:Motif.Star),"FormationCitation"+side);
            LedgerText(card,title,23,"fff4df");
            LedgerText(card,earned!=null?"Witnessed release · "+earned.Title:"Stand beside your banner",18,color);
            if(earned!=null)LedgerText(card,"Permanent citation. No additional damage buff or passive slot.",15,"d8e4ee");
            else
            {
                LedgerText(card,"Sentinel (4 renown) · own West watch · one mastered, equipped release school.",15,"d8e4ee");
                LedgerText(card,"First citation · +30 XP, +12 coins and +1 renown (cap 6). One per banner.",15,"b9c9dc");
            }
        }
        if(j.ActiveSchool is {} current)
        {
            var kit=LedgerCard(list,"YOUR RELEASE", "c7aaff",current.Motif,"FormationActiveSchool");
            LedgerText(kit,current.Title+" · "+(j.Proven(current)?"MASTERED":"Not yet mastered"),20,"fff4df");
            LedgerText(kit,$"V · {j.FirstRelease} then {j.KeyForArt(12)} · {j.TechniqueFor(12).Name}",16,"d8e4ee");
        }
        LedgerText(list,"1  ·  Engage a regular rival patrol. Ctrl+Tab selects an allied patrol; Ctrl+E rallies it.\n"+
            "2  ·  Wait for the same ally to reach its original 4 m cover range. Perfect parry or dodge that same rival. No need to take a hit.\n"+
            "3  ·  With the same ally still guarding, use V and your mastered release finale against that rival, then defeat it. An expired or changed formation must be rallied again.\n"+
            "Trial lasts 90 s. Ordinary patrol rewards stay unchanged; travel, reload, switching schools/banners or another activity ends the unfinished trial.",17,"d8e4ee");
        if(formationCitation!=null)
            Button(list,"Stand down from formation trial",()=>{ResetFormationCitation();Close();Notify("Formation trial ended · No citation awarded");});
        else if(locked==null)
        {
            Button(list,"Accept formation trial",BeginFormationCitation);
            list.GetChild<Button>(-1).Name="BeginFormationCitation";
        }
        else if(j.Allegiance!=Banner.None&&j.WestOwner==j.Allegiance&&!Near(westPost)&&j.FormationCitation(j.Allegiance)==null)
            Button(list,"Track your West watch",()=>SetTownPin("West watch · Formation citation",westPost));
        Button(list,"Faction ledger   /   T",OpenFactions);
        Button(list,"West watch",OpenWar);
        Button(list,"Return to field",Close);
    }

    void BeginFormationCitation()
    {
        if(formationCitation!=null){Notify("Formation trial already active");return;}
        if(FormationCitationLock(Near(westPost)) is {} reason){Notify(reason);return;}
        if(j.ActiveSchool is not {} school)return;
        formationCitation=new(j.Allegiance,j.Route,j.Realm,school.Name,time);
        if(townPin?.Point==westPost)townPin=null;
        Close();Notify("Formation trial · Engage a rival and rally an allied patrol");
    }

    bool FormationRival(Foe f,bool alive=true)=>foes.Contains(f)&&(!alive||f.Hp>0)&&
        f!=practice&&f!=bladeShadow&&!f.Heavyweight&&!f.FieldGuard&&!f.IsRaid&&!f.Boss&&
        f.ContractKind<0&&f.InvasionRole==RiftPhase.Quiet&&OnWatch(f)&&
        j.PatrolIdentity.Attitude(f.WorldId)>0&&!Friendly(f);
    bool FormationAlly(Foe f,Foe rival,bool protectedPosition)
    {
        if(!foes.Contains(f)||f==rival||f.Hp<=0||!OnWatch(f)||!Friendly(f)||
            f.Duty.Escort!=1||f.Duty.Until<=time||f.Assailant!=rival.WorldId||
            j.PatrolIdentity.CoverPercent(f.WorldId)<=0||!ClearTownPath(f.A.Pos,body.Position))return false;
        // This is exactly the original PatrolCover arrival/availability
        // gate; no new invisible shield or altered AI, damage, or leash.
        return !protectedPosition||f.Stun<=0&&f.A.Pos.DistanceSquaredTo(body.Position)<=16;
    }

    bool FormationPair(FormationCitationRun run,Foe target,bool protectedPosition,bool alive=true)=>
        FormationContext(run)&&run.Ally is Foe ally&&run.Rival is Foe rival&&
        run.Same(ally,target)&&ReferenceEquals(rival,target)&&FormationRival(target,alive)&&
        FormationAlly(ally,target,protectedPosition)&&!InDanger(body.Position)&&!InsideRaid(body.Position);

    void FormationRally(Foe ally,Foe rival)
    {
        if(formationCitation is not {} run||!FormationContext(run)||!FormationRival(rival)||
            !FormationAlly(ally,rival,false))return;
        // If the previous real escort expired, a successful admitted manual
        // Ctrl+E rally starts a fresh witness, never inherits its proof.
        run.LoseFormation();
        if(run.Rally(ally,rival,time,true))Notify("Formation · Wait for your ally within 4 m");
    }

    void FormationDefense(Foe? source,string label)
    {
        if(source==null||formationCitation is not {} run||run.Ally is not Foe ally||
            label is not ("Perfect parry" or "Perfect dodge")||!FormationPair(run,source,true))return;
        if(run.Defend(ally,source,time,true,true))
            Notify($"Formation · {j.KeyForArt(12)} after V · {j.ActiveSchool!.Title}");
    }

    void FormationContact(Foe foe,int id,int dealt,School? school)
    {
        // Called only by the existing positive post-defense accepted PRIMARY
        // path. No cast-only, splash, friendly, protected, ghost or practice.
        if(formationCitation is not {} run||run.Ally is not Foe ally||school==null||
            !FormationPair(run,foe,true))return;
        if(run.Finale(ally,foe,school.Name,time,true,Released,id,dealt,true))
            Notify("Formation · Defeat this rival while your ally guards");
    }

    void FormationDefeat(Foe foe,ref string reward)
    {
        // The real lethal local FactionKill path reaches here before the
        // ordinary PatrolKill may open a rift. Keep that original kill,
        // XP/coins, rank, and invasion transaction exactly as before.
        if(formationCitation is not {} run||run.Ally is not Foe ally||
            foe.Hp>0||!FormationPair(run,foe,true,false)||
            !run.Defeat(ally,foe,time,true,true))return;
        string receipt=j.ClaimFormationCitation(run);
        ResetFormationCitation();
        if(receipt.Length==0)return;
        shownWatch=null;
        reward=reward.Length==0?receipt:reward+" · "+receipt;
    }

    void TickFormationCitation()
    {
        if(formationCitation is not {} run)return;
        if(!FormationContext(run))
        {
            ResetFormationCitation();Notify("Formation trial ended · Return to your West watch to retry");return;
        }
        if(run.Ally is Foe ally&&run.Rival is Foe rival&&
            (!FormationRival(rival)||!FormationAlly(ally,rival,false)||InDanger(body.Position)||InsideRaid(body.Position)))
        {
            run.LoseFormation();
            Notify("Formation lost · Rally another allied patrol");
        }
    }

    string FormationStatus()
    {
        if(formationCitation is not {} run||!FormationContext(run))return "";
        string step=run.Stage switch
        {
            FormationStage.AwaitRally=>"Engage a rival · Ctrl+Tab then Ctrl+E ally",
            FormationStage.AwaitDefense=>run.Ally is Foe ally&&run.Rival is Foe foe&&FormationAlly(ally,foe,true)?
                "Ally guarding · Perfect parry or dodge this rival":"Wait beside your ally · ≤4 m cover",
            FormationStage.AwaitFinale=>!Released?
                (release.Charge>=100?$"V → {j.KeyForArt(12)} mastered finale":"Charge V · Keep this rival in formation"):
                $"{j.KeyForArt(12)} · {j.TechniqueFor(12).Name} on same rival",
            FormationStage.AwaitDefeat=>"Defeat same rival · Keep ally within 4 m",
            _=>"Recorded"
        };
        int progress=Math.Clamp((int)run.Stage,0,3);
        return $"Formation {progress}/3 · {run.Seconds(time)} s · {step}";
    }
}
