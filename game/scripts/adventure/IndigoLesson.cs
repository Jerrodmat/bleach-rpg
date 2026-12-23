using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    const string IndigoTitle="Indigo forms";
    Foe? indigoWitness;
    IndigoLesson indigoMode;
    float indigoUntil;
    bool IndigoLive=>j.Realm==1&&j.IndigoAvailable&&!duel&&!Online&&!OnlineBusy&&!inDojo;
    bool IndigoQuiet=>IndigoLive&&!HasFieldActivity&&invader==null&&CanReadHere;
    bool IndigoAllowed(Foe f)=>IndigoLive&&j.IndigoAccepted&&!HasFieldActivity&&invader==null&&
        !Participating&&f.FieldGuard&&f.Hp>0&&InDanger(body.Position)&&!Friendly(f)&&
        f!=practice&&f!=bladeShadow;
    void ResetIndigoWitness()
    {
        indigoWitness=null;indigoMode=IndigoLesson.None;indigoUntil=0;
    }

    void OfferIndigo(VBoxContainer list,int realm,int step)
    {
        if(realm==1&&step==2&&IndigoQuiet)
            Button(list,"Optional mastery · "+IndigoTitle,OpenIndigo);
    }
    void OpenIndigo()
    {
        if(!IndigoQuiet||NearFieldSite()!=2){Close();return;}
        var mode=j.IndigoStudy;
        string text="The Iron Bell Dojo used to teach how to move after a block, not merely how to endure it. Two indigo threads are still used by the watch. Learn one or both, but equip only one passive at a time.\n\n"+
            "Still Thread · Perfect parry an actual Iron Bell guard, then LAND the counter on that same guard. Learned passive: a confirmed counter grants a 1.5 s ward.\n\n"+
            "Wind Thread · Perfect dodge an actual Iron Bell guard, then jump once the counter window has cleared and LAND an aerial basic on that same guard. Learned passive: aerial combo finishers restore 6 SP.\n\n"+
            "Both use the existing passive cooldown (5 s); no bonus damage. No kills required.";
        if(j.IndigoAccepted)text+="\n\nAccepted · "+(mode==IndigoLesson.Still?"Still Thread":"Wind Thread")+
            ". Travel to the Iron Bell Dojo; perform the sequence within its real field circle.";
        if(j.IndigoProven)text+="\n\nThe live sequence is proved. Suzu can tie your indigo thread now.";
        var list=Menu("Suzu   /   "+IndigoTitle,text);
        if(j.IndigoProven)
            Button(list,mode==IndigoLesson.StillProven?"Learn Still Thread":"Learn Wind Thread",()=>{
                if(!IndigoQuiet||NearFieldSite()!=2){Close();return;}
                var learned=j.ClaimIndigo();Close();
                if(learned==Talent.None)return;
                Pulse(keeper.Pos,1.75f,cyan,.65f);audio.Play(AnimeSfxKind.KidoChime,1.23f,-9);
                Progress(Passive.Book[(int)learned].Name+" learned · Equip in F1 Passives or here");
                OpenIndigo();
            });
        else
        {
            void Offer(IndigoLesson which,Talent talent,string name)
            {
                if(j.IndigoThread(which))
                {
                    if(j.ActiveTalent!=talent)Button(list,"Equip "+name,()=>{
                        if(!IndigoQuiet||NearFieldSite()!=2||!j.EquipTalent(talent)){Close();return;}
                        SaveJourney();Notify(name+" equipped · One passive slot");OpenIndigo();
                    });
                    else Button(list,name+" · Equipped",Close);
                }
                else
                    Button(list,(j.IndigoStudy==which?"Mark drill · ":"Accept drill · ")+name,()=>{
                        if(!IndigoQuiet||NearFieldSite()!=2||!j.BeginIndigo(which)){Close();return;}
                        ResetIndigoWitness();
                        Progress(name+" drill accepted · Iron Bell Dojo");
                        SetTownPin("Iron Bell Dojo · "+name,Center(District.Danger));
                    });
            }
            Offer(IndigoLesson.Still,Talent.StillThread,"Still Thread");
            Offer(IndigoLesson.Wind,Talent.WindThread,"Wind Thread");
        }
        Button(list,"Return to field",Close);
    }

    void IndigoDefense(Foe f,string label)
    {
        if(!j.IndigoAccepted)return;
        // An unrelated perfect defense cannot reuse an earlier witness.
        ResetIndigoWitness();
        if(!IndigoAllowed(f))return;
        var mode=j.IndigoStudy;
        if(mode==IndigoLesson.Still&&label!="Perfect parry"||
            mode==IndigoLesson.Wind&&label!="Perfect dodge")return;
        indigoWitness=f;indigoMode=mode;
        // Counter contact can resolve slightly after its normal input
        // window; Wind allows the existing counter state to expire first.
        indigoUntil=time+(mode==IndigoLesson.Still?1.65f:4.5f);
        Notify(mode==IndigoLesson.Still?"Still Thread · Land the counter on this guard":
            "Wind Thread · Wait for counter prompt, then Space + LMB");
    }

    void IndigoContact(Foe f,bool counter,bool air)
    {
        // Caller is only the post-defense, positive-damage confirmed primary
        // basic hit in ApplyDamage. Lethal contacts qualify because damage
        // was actually accepted before death; no practice/guest/collateral.
        if(indigoWitness!=f||time>indigoUntil||!IndigoAllowed(f)||j.IndigoStudy!=indigoMode)return;
        bool qualified=indigoMode==IndigoLesson.Still?counter&&counterTarget==f:air&&!counter;
        if(!qualified)return;
        var lesson=indigoMode;
        ResetIndigoWitness();
        if(!j.ProveIndigo(lesson))return;
        if(townPin==null||townPin.Value.Name.StartsWith("Iron Bell Dojo · ",StringComparison.Ordinal))
            townPin=new("Suzu · Claim the indigo thread",Center(District.Haven));
        SaveJourney();
        Notify((lesson==IndigoLesson.Still?"Still Thread":"Wind Thread")+" proved · Return to Suzu");
        Pulse(f.A.Pos,1.9f,cyan,.55f);
        audio.Play(AnimeSfxKind.KidoChime,1.18f,-9);
    }

    string IndigoHint()
    {
        if(!IndigoLive||!j.IndigoAccepted||HasFieldActivity||invader!=null||
            body.Position.DistanceSquaredTo(Center(District.Danger))>24*24)return "";
        if(indigoWitness!=null&&(time>indigoUntil||indigoWitness.Hp<=0||!foes.Contains(indigoWitness)||
            !InDanger(body.Position)))ResetIndigoWitness();
        if(indigoWitness==null)return j.IndigoStudy==IndigoLesson.Still?
            "Still Thread · Perfect parry a guard":"Wind Thread · Perfect dodge a guard";
        return indigoMode==IndigoLesson.Still?$"Counter this guard · {Mathf.Max(0,flow.CounterUntil-time):0.0}s":
            time<flow.CounterUntil?$"Let counter clear · {flow.CounterUntil-time:0.0}s":
            $"Space + LMB on same guard · {indigoUntil-time:0.0}s";
    }
}
