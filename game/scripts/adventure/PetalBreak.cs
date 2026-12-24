using Godot;

namespace Adventure;

public partial class Expedition
{
    PetalRead? petalRead;
    bool PetalSolo=>!duel&&!Guest&&!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&
        !inDojo&&!Participating&&practice==null&&life>0;
    bool PetalBound=>Array.IndexOf(hud.SkillIds,11)>=0&&Array.IndexOf(hud.SkillIds,12)>=0;
    bool PetalAvailable=>!RaidActive&&RaidLock==null&&PetalSolo&&j.CanReadPetals&&
        OS.GetCmdlineUserArgs().Contains("petal-break");
    string PetalKey(int id)
    {
        int k=Array.IndexOf(hud.SkillIds,id);
        return k>=0?Journey.KeyLabel(k):"F1";
    }
    float PetalGap=>Flat(body.Position-RaidSite).Length();

    void OfferPetalBreak(VBoxContainer list)
    {
        var owner=j;
        var origin=panel;
        Button(list,"Petal Break   /   Kageyoshi solo",()=>{
            if(panel!=origin||owner!=j||!PetalAvailable)return;
            var page=Menu("Petal Break   /   The eye of the storm",
                "Charge V on the road or land sword hits during a shield opening. If you hit hard, spare the Bell Eater until the petals are ready. Its shield returns at half health.\n\n"+
                "Wait for a Gather that drops the shield. Stand on the ground inside 2 m as it lands. A second painted reply means wait for a later Gather.\n\n"+
                $"Use V for Shikai and V again for Bankai. In one opening, cast Petal Storm [{PetalKey(11)}] in the center. Press it again to leap back. Keep moving out, turn and land Blade Torrent [{PetalKey(12)}] from 8–11 m. Both hits must land on foot.\n\n"+
                "Missed it? Save the next opening for a clean Gather. You can end the raid and call again. Session only · normal raid rewards."+
                (PetalBound?"":"\nF1 · Equip both Orchid Rain arts first."));
            var offer=panel;
            if(PetalBound)Button(page,"Call for Petal Break",()=>{
                if(panel!=offer||owner!=j||!PetalAvailable||!PetalBound)return;
                StartRaid(false);
                if(RaidActive&&raid.Responsive)petalRead=new();
            });
            Button(page,"Back to South raid",OpenRaid);
        });
    }

    void ReadPetalWave(RaidPhase? wave)
    {
        if(!PetalSolo||!raid.Responsive||factionOath!=null||!PetalBound||!j.CanReadPetals){
            petalRead=null;Notify("Petal Break ended · ordinary raid continues");return;
        }
        petalRead!.Observe(raid,wave,time,!InFlight,PetalGap);
    }

    void PetalHit(int id,int dealt,bool paired)
    {
        ReadPetalWave(null);
        if(petalRead is not {} run||run.Won)return;
        // OpenPlay resets playSpent. Only the real Retreat recast can spend
        // this school's play, and the paid finale already consumed the mark.
        run.Hit(raid,time,id,dealt,Released&&release.Bankai,!InFlight,PetalGap,playSpent,paired);
        if(run.Won)Notify("Petal Break complete · finish the raid or end it in I");
    }

    string PetalCue(PetalRead run)
    {
        if(run.Won)return "Petal Break complete";
        if(run.Spread)return !playSpent?$"Recast [{PetalKey(11)}] · leap back":
            $"[{PetalKey(12)}] Torrent 8–11 m · {PetalGap:0.0}";
        if(run.Open){
            if(!Released&&release.Charge<100)return "Charge V · LMB on boss";
            if(!Released||!release.Bankai)return "V → Bankai · stay inside 2 m";
            return $"[{PetalKey(11)}] Petal Storm · inside 2 m";
        }
        if(raid.Phase==RaidPhase.Gather&&!raid.ReplyFirst)return $"Gather on foot · <2 m · {PetalGap:0.0}";
        if(run.Miss.Length>0)return run.Miss+" · retry on Gather";
        return !Released&&release.Charge<100?"Charge V with live hits":"Hold for Gather → shield down";
    }
}
