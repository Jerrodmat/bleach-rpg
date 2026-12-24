using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    string? TrainingFolioShopLock()
    {
        if(!TrainingFolioBook.Enabled||duel||inDojo||Online||OnlineBusy||PartyJoined||j.IsTestRun||j.OpeningActive||!j.Awakened)
            return "Training folios are available to your ordinary awakened solo journey.";
        if(!Near(mentorPos))return "Visit Nao at the crossing to buy a folio.";
        if(life<=0||SkillEditLocked()||HasFieldActivity||Participating||invader!=null||Flying||AirWalking||!body.IsOnFloor())
            return "Land, leave combat and finish the current activity first.";
        if(j.Level<TrainingFolioBook.RequiredLevel)return "Awakened level 4 required.";
        return null;
    }

    void TrackTrainingFolios()
    {
        if(!TrainingFolioBook.Enabled||j.OpeningActive||!j.Awakened)return;
        SetTownPin("Nao · Training folios",mentorPos);
        if(Near(mentorPos)){Close();Notify("E · Speak with Nao for training folios");}
    }

    void OpenTrainingFolios()
    {
        // The journal can mark Nao, but only a live nearby E conversation
        // can actually purchase. Each click revalidates physical/field state.
        if(!TrainingFolioBook.Enabled||duel||inDojo||Online||OnlineBusy||j.OpeningActive||!j.Awakened)return;
        if(!Near(mentorPos)){SetTownPin("Nao · Training folios",mentorPos);return;}
        string? locked=TrainingFolioShopLock();
        var list=LedgerShell("TrainingFolios","Nao   /   Training folios",
            $"{j.Coins} coins   ·   {j.TrainingFolioCount}/3 learned   ·   A permanent training investment. Learn any number, but equip just one existing optional passive in F1. Current passive stays equipped.\n"+
            (locked??"Choose a folio for your fighting style · one-time 55 coins each."),out var surface);
        var grid=LedgerColumns(list,surface);
        foreach(var perk in TrainingFolioBook.Offers)
        {
            bool owned=j.OwnsTrainingFolio(perk);var item=Passive.Book[(int)perk];
            string color=perk==Talent.CounterBreath?"f4c574":perk==Talent.FarRhythm?"89dfd4":"c7aaff";
            Motif glyph=perk==Talent.CounterBreath?Motif.Fang:perk==Talent.FarRhythm?Motif.Star:Motif.Wing;
            var card=LedgerCard(grid,owned?"LEARNED":$"55 COINS   /   LV {TrainingFolioBook.RequiredLevel}",color,glyph,"TrainingFolioCard"+(int)perk);
            LedgerText(card,item.Name,23,"fff4df");
            LedgerText(card,perk==Talent.CounterBreath?"PARRY & COUNTER":perk==Talent.FarRhythm?"RANGED CORE ARTS":"AERIAL COMBOS",13,color);
            LedgerText(card,item.Effect,18,"d8e4ee");
            LedgerText(card,"One existing optional passive · confirmed live contact · shared 5 s cooldown.",15,"b9c9dc");
            if(owned)
            {
                Button(card,j.ActiveTalent==perk?"View equipped passive in F1":"Inspect / equip in F1",()=>OpenSkills(false,selectedPassive:perk));
                card.GetChild<Button>(-1).Name="TrainingFolioEquip"+(int)perk;
                continue;
            }
            bool affordable=j.Coins>=TrainingFolioBook.Cost;
            string label=locked!=null?"Locked · "+(j.Level<4?"Level 4":"Return to safety"):affordable?"Buy "+item.Name+" · 55 coins":"Need 55 coins";
            Button(card,label,()=>{
                if(TrainingFolioShopLock() is {} reason){Notify(reason);return;}
                if(!j.BuyTrainingFolio(perk)){Notify("Folio already learned or not enough coins.");return;}
                Pulse(mentorPos,1.2f,SpiritTone,.5f);audio.Play(AnimeSfxKind.KidoChime,1.1f,-9);
                Progress(item.Name+" learned · −55 coins · Equip in F1 Passives");
                OpenTrainingFolios();
            });
            var buy=card.GetChild<Button>(-1);buy.Name="TrainingFolioBuy"+(int)perk;
            buy.Disabled=locked!=null||!j.CanBuyTrainingFolio(perk);
            buy.TooltipText=locked??(affordable?"Permanent ownership, no auto-equip, one shared passive slot.":"Insufficient coins for this lesson.");
        }
        Button(list,"Back to Nao",Guide);
        Button(list,"Return to field",Close);
    }
}
