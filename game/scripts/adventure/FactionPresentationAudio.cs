namespace Adventure;

public partial class Expedition
{
    // Existing release state remains authoritative; audio never changes gameplay.
    bool PlayFactionCue(string? school,bool activation,bool finisher)
    {
        // Secondary school VFX returns before SchoolSignatures' audio
        // owner. This existing dispatch point is shared by accepted arts
        // and both release stages, so success also suppresses the old chime.
        if(Form==1&&school=="Hornet Moon")
            return audio.PlayHornetSignature(Released&&release.Bankai,activation,finisher);
        if(Form==1&&school!=null&&!SchoolSignatures.Has(school)&&
            SchoolCatalog.Routes[1].FirstOrDefault(s=>s.Name==school) is {} zan)
            return audio.PlaySwordSecondary(zan.Name,zan.Motif.ToString(),Released&&release.Bankai,activation,finisher);
        // Only actual accepted featured Quincy V. Attack and other
        // school material families stay on the existing route below.
        if(Form==2&&activation&&Released&&audio.PlayFeaturedQuincyActivation(school,release.FinalForm,release.Vollstandig))
            return true;
        int stage=Form==3?j.HollowEvolutionStage:0;
        bool peak=Form switch
        {
            2=>Released&&(release.FinalForm||release.Vollstandig),
            3=>Released&&stage>=3,
            4=>j.Attunement(j.Treasure)>=Journey.AttunementGoal,
            5=>Released&&release.Segunda,
            _=>false
        };
        return audio.PlayFactionSignature(Form,school,peak,activation,finisher,stage);
    }
}
