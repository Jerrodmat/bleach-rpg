using Godot;
namespace Adventure;

internal static class MasterReleaseGuide
{
    // Presentation-only audition. No saved configuration or gameplay state.
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("master-release-guide");
}

public partial class Expedition
{
    School? MasterReleaseSchool()=>MasterReleaseGuide.Enabled&&!duel&&!j.OpeningActive&&
        !j.IsTestRun&&j.ReleaseUnlocked&&j.ActiveSchool is {} school&&!j.Proven(school)?school:null;

    int MasterReleaseMissingArt()
    {
        foreach(int id in new[]{11,12})
            if(j.LearnedSkill(id)&&j.KeyForArt(id)=="Equip via F1")return id;
        return 0;
    }

    string MasterReleaseAction(School school)
    {
        if(MasterReleaseMissingArt() is int missing&&missing>0)
        {
            string art=missing==11?"opener":"finale";
            return SkillEditLocked()?"Finish combat and release, then bind the "+art+" in F1.":
                "Bind the learned "+art+" in F1. Choose a hotbar slot.";
        }
        if(Online||OnlineBusy||PartyJoined||Guest)return "First mastery is a solo live-enemy proof. Return to a solo field.";
        if(practice!=null||inDojo||j.IsTestRun)return "Practice is rehearsal only. Return to the field for the first live proof.";
        if(!Released)
            return release.Charge>=100?"V · Activate "+j.ReleaseTitle+" beside a live foe.":
                $"Land live hits to charge V · {release.Charge}% / 100%.";
        if(school.Name=="Black Antlers"&&!release.Segunda)
            return "V again · Invoke Segunda Etapa for the finale.";
        if(schoolTarget!=null&&(!school.SameTarget||schoolTarget.Hp>0)&&sequence.Marked(schoolTarget,time))
            return "Opener landed. Return to the live link cue to time your finale.";
        return $"Land the opener on a live foe, then the qualified finale within {SchoolSequence.Window:0} s.";
    }

    void AddMasterReleaseCard(VBoxContainer column)
    {
        if(MasterReleaseSchool() is not {} school)return;
        var card=LedgerCard(column,"MASTER EQUIPPED RELEASE","f4c574",school.Motif,"MasterReleaseCard");
        LedgerText(card,school.Title,21,"fff4df").Name="MasterReleaseTitle";
        LedgerText(card,"Optional first mastery · +"+(j.Level<100?$"{Journey.ProofXp} XP and ":"")+
            $"{Journey.ProofCoins} coins. One qualified solo pair on a live foe.",15,"d8e4ee");
        string KeyText(int id)=>j.KeyForArt(id)=="Equip via F1"?"UNBOUND":j.KeyForArt(id);
        LedgerText(card,$"Opener  {KeyText(11)}  ·  {CombatTechniqueName(11)}",16,"d8e4ee").Name="MasterReleaseOpener";
        LedgerText(card,$"Finale  {KeyText(12)}  ·  {CombatTechniqueName(12)}",16,"d8e4ee").Name="MasterReleaseFinale";
        LedgerText(card,$"Qualified pair · {school.Condition}",15,"b9c9dc").Name="MasterReleaseCondition";
        LedgerText(card,"NEXT ACTION",13,"89dfd4");
        LedgerText(card,MasterReleaseAction(school),16,"fff4df").Name="MasterReleaseNext";
        if(MasterReleaseMissingArt() is int missing&&missing>0)
        {
            string caption=(SkillEditLocked()?"View ":"Bind ")+(missing==11?"opener":"finale")+"   /   F1";
            Button(card,caption,()=>OpenSkills(false,missing));
            card.GetChild<Button>(-1).Name="MasterReleaseBind";
        }
        else
        {
            Button(card,"Review this style   /   G",()=>OpenPath(j.SchoolIndex));
            card.GetChild<Button>(-1).Name="MasterReleaseReview";
        }
    }
}
