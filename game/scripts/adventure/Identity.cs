using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    sealed record StyleLesson(string Name, string Start, string Next, string Explanation, string Reward);
    static readonly StyleLesson[] StylesByOrigin =
    [
        new("","","","",""),
        new("Swordplay","Ground finisher or counter","Wind Cut or Bell Sweep",
            "Finish a grounded three-hit sword combo, or counter with LMB after a perfect parry or dodge. Follow with Wind Cut or Bell Sweep.",
            "Gain a 1.5 s ward and 10 SP. Link the art during your sword recovery for a 2 s ward."),
        new("Crossfire","Star Arrow at 8 m+","Move 3 m, then LMB from 6 m+",
            "Hit with Star Arrow from at least 8 m. Move at least 3 m from where you fired, then land a basic shot from 6 m or farther. Try a sideways Hirenkyaku with Tab locked.",
            "Recover 18 SP and cut 1.5 s from Star Arrow’s cooldown."),
        new("Pounce","Jump and hit with LMB","Land, then LMB or Rend",
            "Land a claw hit in the air. Come down and strike on the ground with LMB or Rend.",
            "Recover 3% of base HP (at least 14 HP) and 10 SP."),
        new("Chain pull","Chain Snare","LMB or Pulse Reel within 3.5 m",
            "Catch an enemy with Chain Snare. Punch or use Pulse Reel within 3.5 m. Step in with Bringer Light against foes too heavy to pull.",
            "Recover 10 SP and cut 1 s from both Chain Snare and Pulse Reel cooldowns."),
        new("Breakaway","Sword hit within 4 m","Bala or Cero from 6 m+",
            "Cut with LMB within 4 m, retreat with Sonído and hit with Bala from at least 6 m. Cero also works once unlocked at level 6.",
            "Recover 10 SP and ready Sonído.")
    ];

    IdentityProgress identity=new(), rehearsal=new();
    string styleResult="";
    float styleNoticeUntil,identityVisibleUntil;

    void ResetIdentity()
    {
        identity=new();
        rehearsal=new();
        styleNoticeUntil=identityVisibleUntil=0;
        ResetReleaseStyle();
    }

    void IdentityHit(Foe foe,int slot,bool linked,float distance)
    {
        if (duel || Form==0 || foe.Hp<=0) return;
        // Sparring has its own sequence, so no prepared hit, healing or art
        // recovery can carry from the dummy into a hunt.
        bool training=foe==practice;
        identityVisibleUntil=time+3;
        if (!training && Released) ApplyReleaseStyle(slot,linked,distance);
        var track=training?rehearsal:identity;
        var reward=track.Connect(Form,time,slot,flow.Step,slot==0?flow.Aerial:InFlight,
            flow.Countering,linked,distance,body.Position.X,body.Position.Z,j.BaseHp);
        if (reward==default) return;

        string name=StylesByOrigin[Form].Name;
        styleNoticeUntil=time+1.8f;
        styleResult=name+"   ·   Practice complete";
        if (!training)
        {
            life=Mathf.Min(MaxLife,life+reward.Heal);
            energy=Mathf.Min(100,energy+reward.Spirit);
            ward=Mathf.Max(ward,reward.Ward);
            cooldown[0]=Mathf.Max(0,cooldown[0]-reward.First);
            cooldown[1]=Mathf.Max(0,cooldown[1]-reward.Second);
            if (reward.Step) dash=0;
            string effect=Form switch
            {
                1=>$"Ward {reward.Ward:0.#} s",
                2=>"Arrow −1.5 s",
                3=>$"+{reward.Heal} HP",
                4=>"Snare & Reel −1 s",
                _=>"Sonído ready"
            };
            styleResult=$"{name}   ·   {effect}   ·   +{reward.Spirit} SP";
        }
        Pulse(body.Position,.72f,SpiritTone,.25f);
        audio.Play(AnimeSfxKind.KidoChime,.95f+.07f*Form,-13);
    }

    void IdentityHud()
    {
        hud.IdentityLine="";
        if (duel || Form==0 || hud.Sensing) return;
        var track=practice==null?identity:rehearsal;
        var style=StylesByOrigin[Form];
        if (SchoolHint() is { Length:>0 } setup)
            hud.IdentityLine=setup;
        else if (time<styleNoticeUntil)
            hud.IdentityLine=styleResult;
        else if (track.Prepared(time))
        {
            string next=Form==2 && track.Repositioned(body.Position.X,body.Position.Z)
                ? "LMB from 6 m or farther" : style.Next;
            hud.IdentityLine=$"◆  {next}   ·   {track.Remaining(time)} s";
        }
        else if (Released && practice==null && j.ActiveSchool is {} school && !j.Proven(school))
        {
            // A deliberate unbind is not an attack sequence. Keep the
            // original live link/identity priority above this quiet fallback.
            hud.IdentityLine=MasterReleaseGuide.Enabled&&MasterReleaseMissingArt() is int missing&&missing>0?
                "After release · F1 bind "+(missing==11?"opener":"finale"):
                $"{j.KeyForArt(11)}  →  {j.KeyForArt(12)}   ·   {school.Condition}";
        }
        else if (Released && practice==null)
            hud.IdentityLine=ReleaseStyleLine();
        else if (practice!=null || focus!=null || time<combatUntil || time<identityVisibleUntil || InsideRaid(body.Position))
            hud.IdentityLine=track.Resting(time)
                ? $"{style.Name}   ·   Ready in {track.Remaining(time)} s"
                : $"{style.Name}   ·   {style.Start}";
        else if(MasterReleaseGuide.Enabled&&MasterReleaseSchool()!=null&&!HasFieldActivity&&
            !MovementCombat&&!Online&&!OnlineBusy&&!PartyJoined&&!j.StoryReady&&
            townPin==null&&!trackingLights&&j.PinnedSchool==null&&j.Invasion==RiftPhase.Quiet)
            hud.IdentityLine=MasterReleaseMissingArt() switch
            {
                11=>"Master style · F1 bind opener",
                12=>"Master style · F1 bind finale",
                _=> "Master equipped style · J"
            };
    }

    void OpenIdentity()
    {
        if (duel || j.Route==0) return;
        var style=StylesByOrigin[j.Route];
        string note=j.Awakened ? "Try it with Nao’s practice Hollow. Practice shows the cue without granting the bonus." :
            "Unlock this combination by awakening. Finish Nao’s drills and your first hunt.";
        var list=Menu($"{Journey.RouteName(j.Route)}   /   {style.Name}",
            style.Explanation+"\n\n"+style.Reward+
            $"\n\nFinish within {IdentityProgress.Window} seconds. The bonus recharges in {IdentityProgress.Recovery} seconds. Hits can land on different enemies.\n\n"+
            note+"\n\n"+j.ReleaseTitle+"\n"+(j.ReleaseUnlocked?"":j.Route==5 && j.OriginComplete ?
                j.ArrancarQuestHint+"\n":"Complete your origin trial first.\n")+j.ReleaseStyleGuide);
        Button(list,j.ReleaseBuildStages().Split?"Train both V disciplines   ·   B":$"Train {j.ReleaseStat}   ·   B",OpenTraining);
        Button(list,"Back to journal",Journal);
        Button(list,"Return to the field",Close);
    }
}

public partial class AdventureHud
{
    public string IdentityLine="";
    void DrawIdentity()
    {
        if (IdentityLine.Length==0) return;
        Origin(24,23);
        Text(IdentityLine,79,170,14,IdentityLine.StartsWith('◆')?Gold:Paper,292,heading:true);
    }
}
