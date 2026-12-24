using Godot;

namespace Adventure;

public partial class Expedition
{
    readonly bool cupEnabled=OS.GetCmdlineUserArgs().Contains("empty-cup");
    EmptyCupTrial? emptyCup;
    bool CupLocal=>cupEnabled&&j.CanHearEmptyCup&&!duel&&!inDojo&&!Online&&!OnlineBusy&&!Guest&&
        !PartyJoined&&PartyMembers.Count<=1&&life>0&&!HasFieldActivity&&!Participating&&
        j.Invasion==RiftPhase.Quiet&&invader==null&&clash==null;
    bool CupHere=>CupLocal&&!InFlight&&!Flying&&!AirWalking&&!Released&&!PitchCatchActive&&
        NearbyResident()==0&&TownActivityLock(reading:true).Length==0;

    string CupLine()
    {
        if(emptyCup==null||!emptyCup.Mine(j))return "E · Meet Luz, the water carrier on Hueco Mundo’s south road.";
        if(emptyCup.Answered)return "Cup answered · Revisit Luz on the south road with E.";
        int earned=j.SchriftCount(Schrift.Echo);
        if(earned<SchriftBook.Goal)
            return $"Space + LMB · Land airborne basic hits on live foes · {earned}/{SchriftBook.Goal}. Then inscribe Echo in M.";
        if(j.CurrentSchrift!=Schrift.Echo)
            return "Echo learned · Equip Echo in M when safe and out of release. Thread Walker is also available in F1 → Schools & perks → Techniques.";
        int key=Array.IndexOf(hud.SkillIds,1);
        if(key<0)return "Bind Star Arrow in F1, then return to the road with Echo equipped.";
        return $"{Journey.KeyLabel(key)} · Hit with Star Arrow, then Space and three LMB hits in one jump before Star Arrow recovers. Stay out of release.";
    }

    void EmptyCupReminder(VBoxContainer card)
    {
        if(CupLocal)LedgerText(card,"The Empty Cup   /   "+CupLine(),16,"a2ebce").Name="EmptyCupCue";
    }

    void OfferEmptyCup(VBoxContainer list)
    {
        if(!CupHere)return;
        var owner=j;
        var host=worldActors;
        var previous=emptyCup;
        var page=panel;
        bool StillHere(Control? view)=>ReferenceEquals(panel,view)&&ReferenceEquals(j,owner)&&
            ReferenceEquals(worldActors,host)&&ReferenceEquals(previous,emptyCup)&&CupHere;
        PauseNameResident(0);
        Button(list,"The Empty Cup   /   Luz",()=>{
            if(!StillHere(page))return;
            bool heard=previous?.Answered==true;
            string tale=heard?
                "Luz tips the cup over. A few grains of sand fall into her palm. “I used to count the drops to see how much I could spare. That last sound was always the one I missed.” She fits the little cup inside the big one.":
                "“Some people ask to hear the water. I’ve one cup left and two more dunes to cross.” Luz lays a fingernail against the empty cup. Tap. Tap. Tap. “Can you give them the sound without spending the last mouthful?”";
            string lesson=previous==null?
                "Learn Echo by hitting live foes three times with airborne basics. Inscribe it in M. If you know Echo already, start with the second part.":
                CupLine();
            if(!heard)
            {
                if(previous==null||j.CurrentSchrift!=Schrift.Echo)
                    lesson+="\n\nWithout release, hit with Star Arrow. Answer with Echo’s three-hit air combo before Star Arrow recovers.";
                lesson+="\n\nUse a hostile road patrol. You can change targets. Keep your feet over one spot so Crossfire doesn’t shorten the window.";
            }
            var scene=Menu("The Empty Cup   /   Luz",tale+"\n\n"+(heard?"The echo settles.":lesson)+
                "\n\nYour letters stay learned. This performance ends on travel or reload. Visit Luz to play again.");
            var stage=panel;
            PauseNameResident(0);
            if(previous==null||heard)
                Button(scene,heard?"Play another echo":"Take the empty cup",()=>{
                    if(!StillHere(stage))return;
                    emptyCup=new(j);
                    Close();Notify("Luz   ·   "+CupLine());
                });
            if(!heard&&previous!=null)
            {
                Button(scene,"Inspect inscriptions   /   M",()=>{if(StillHere(stage))OpenSchrift();});
                Button(scene,"Set down the cup",()=>{if(StillHere(stage)){emptyCup=null;Close();}});
            }
            Button(scene,"Return to the field",Close);
        });
    }

    // Only non-extra, non-practice strikes reach SchriftDamage. With release off,
    // Quincy basics and Star Arrow have one target. Observe the real Echo before
    // the original zeroing of the cooldown, without performing that reset here.
    bool ListenForEcho(Foe foe,int slot,bool air,SchriftTarget.Impact impact)
    {
        if(emptyCup is not {} trial||trial.Answered)return false;
        if(!CupLocal||Released||foe.WorldId is <1 or >6||foe.Hp<=0||impact.Damage<=0||
            Friendly(foe)||foe.FieldGuard||foe.ContractKind>=0||foe.Heavyweight||!foes.Contains(foe)||
            slot==0&&(!flow.Confirmed||lastHit!=foe))
        {trial.BreakRhythm();return false;}
        return trial.Contact(j,slot,air,flow.Step,impact.Letter,cooldown[0]);
    }
}
