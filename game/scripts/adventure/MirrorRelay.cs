using Godot;

namespace Adventure;

public partial class Expedition
{
    // Mounted only after v123's real-parent mastered rival check. The
    // preview's level, copied hotkeys or practice hits never unlock this.
    bool CanMountMirrorRelay(Journey guest)=>
        OS.GetCmdlineUserArgs().Contains("mirror-relay")&&
        !j.IsTestRun&&!j.IsDraftRehearsal&&j.ActiveSchool is {} school&&
        school==guest.ActiveSchool&&j.ArtRank(1)==2&&
        guest.IsTestRun&&!guest.IsDraftRehearsal&&guest.EquippedSkills().Contains(1);

    // Lives on the disposable Mirror Lake child only. No unlocks, drops,
    // save fields, or new timers. R retries the current unfinished bout.
    sealed class MirrorRelayRun
    {
        internal bool Active,Passed,SawSweep;
        internal float Armed,Until;
        internal int Clears;
        internal void ClearWindow(){Armed=Until=0;SawSweep=false;}
        internal void Leave(){Active=Passed=false;ClearWindow();}
    }
    MirrorRelayRun? mirrorRelay;

    void NextMirrorRelay()
    {
        if(mirrorRelay is not {} run||!inDojo||!dojoMasteredRival||
            dojoTrial.Mode!=DojoTrialMode.Free||run.Active&&!run.Passed)return;
        dojoRival=run.Active?MasteredRivalBook.Next(dojoRival):MasteredRival.Hunter;
        run.Active=true;
        run.Passed=false;
        dojoDuel=true;
        ResetDojo();
    }

    void ResetMirrorRelay()
    {
        var run=mirrorRelay!;
        // A reset from intermission restarts the full set. A cleared
        // Sentry can never be farmed by pressing R on the last bout.
        if(run.Passed){dojoRival=MasteredRival.Hunter;run.Passed=false;dojoDuel=true;}
        run.ClearWindow();
    }

    bool RelayOpponent(Foe f)=>dojoDuel&&DojoTrialReflection(f)&&dojoMasteredRival&&
        f.WorldId==(int)dojoRival&&dojoTrial.Mode==DojoTrialMode.Free&&
        mirrorRelay is {Active:true,Passed:false};

    void MirrorRelayDefense(Foe f,string timing)
    {
        if(!RelayOpponent(f)||dojoRival==MasteredRival.Sentry)return;
        var run=mirrorRelay!;
        run.ClearWindow();
        if(counterTarget!=f||flow.CounterUntil<=time||perfectUntil<=time)return;
        if(dojoRival==MasteredRival.Hunter?timing!="Perfect parry":timing!="Perfect dodge")return;
        run.Armed=time;
        run.Until=Mathf.Min(perfectUntil,flow.CounterUntil);
    }

    // TickEnemy runs first. A parried sweep also kneels, so require both
    // an actual threatening tell and grounded clearance at its resolution.
    void ObserveMirrorSweep(Foe f)
    {
        if(!RelayOpponent(f)||!MasteredSentry(f))return;
        var run=mirrorRelay!;
        if(f.Windup>0&&f.Warning!=null)
        {
            if(InsideAttack(f))run.SawSweep=true;
            return;
        }
        if(!run.SawSweep)return;
        run.ClearWindow();
        if(f.SentryRest!=SentryRecovery.Kneel||time>=f.SentryUntil||!body.IsOnFloor()||
            Flat(body.Position-f.A.Pos).Length()<=EnemyProgress.Radius(f.WorldId))return;
        run.Armed=time;
        run.Until=f.SentryUntil;
    }

    // DojoTrialContact is already downstream of accepted positive primary
    // damage. Only the matching source and the real committed action count.
    void MirrorRelayContact(Foe f,int slot)
    {
        if(!RelayOpponent(f))return;
        var run=mirrorRelay!;
        if(run.Until<=0)return;
        bool basic=slot==0&&flow.Confirmed&&lastHit==f&&flow.Started>=run.Armed;
        bool passed=dojoRival switch
        {
            // A counter started legally just before expiry still has its
            // ordinary windup and contact. Never shorten the defense lease.
            MasteredRival.Hunter=>basic&&flow.Countering&&counterTarget==f&&flow.Started<run.Until,
            MasteredRival.Flanker=>slot==1&&cooldown[0]>0&&counterTarget==f&&time<run.Until,
            MasteredRival.Sentry=>basic&&!flow.Aerial&&!flow.Countering&&body.IsOnFloor()&&
                f.SentryRest==SentryRecovery.Kneel&&time<run.Until&&time<f.SentryUntil,
            _=>false
        };
        if(!passed)return;
        run.ClearWindow();
        run.Passed=true;
        dojoDuel=false;
        if(dojoRival==MasteredRival.Sentry&&run.Clears<int.MaxValue)run.Clears++;
    }

    void MirrorRelayHud()
    {
        var run=mirrorRelay!;
        if(dojoTrial.Mode!=DojoTrialMode.Free)return;
        if(!run.Active){hud.TrainingHint="J Relay · "+hud.TrainingHint;return;}
        int leg=(int)dojoRival;
        int done=run.Passed?leg:leg-1;
        bool ready=time<run.Until;
        string cue=run.Passed?(leg==3?"Set complete · J for a rematch":"Bout won · J for the next rival"):
            !dojoDuel?"F · Resume this bout":dojoRival switch
        {
            MasteredRival.Hunter=>ready?"LMB · Land your counter":"Parry with RMB at impact",
            MasteredRival.Flanker=>ready?$"{j.KeyForArt(1)} · Hit with {j.Skill(1)}":"Shift as the circle closes",
            _=>ready?"Close in · Land a grounded LMB":"Step outside the sweep on foot"
        };
        string clock=ready?$" · {run.Until-time:0.0} s":"";
        hud.Track(new("Mirror relay · "+dojoRival,cue+clock,Done:done,Total:3),$"Clears {run.Clears} · No saves");
        hud.BuildHint=run.Passed?"J Continue · R Restart · T Exit":
            (dojoDuel?"R Retry · F Pause · T Exit":"R Reset · F Resume · T Exit");
        hud.IdentityLine="Hunter · Parry   /   Flanker · Dodge   /   Sentry · Step clear";
    }
}
