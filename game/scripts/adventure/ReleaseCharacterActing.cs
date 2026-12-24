using Godot;

namespace Adventure;

public partial class Expedition
{
    bool releaseCharacterActingEnabled=OS.GetCmdlineUserArgs().Contains("release-character-acting");
    bool ReleaseCharacterActingLocal=>releaseCharacterActingEnabled&&cinematic&&!duel&&!Online&&!OnlineBusy&&
        !PartyJoined&&PartyMembers.Count<=1&&!j.OpeningActive;

    // Only the accepted local V path calls CueReleaseCamera. Never arm on
    // ShowRegalia/refit, rehearsal hydration or received party snapshots.
    void CueReleaseCharacterActing()
    {
        CueTwinRiversDraw();
        if(ReleaseCharacterActingLocal)player.CueReleaseCharacterActing();
        else player.ClearReleaseCharacterActing();
    }
}

internal sealed partial class Actor
{
    readonly record struct ReleaseCharacterFrame(float Weight,float Focus,float Exert,float Resolve,Vector3 Head)
    {
        internal bool Active=>Weight>.0001f;
    }
    ReleaseRegalia? releaseCharacterOwner;
    bool releaseCharacterUnfold,releaseCharacterFold;

    internal bool ReleaseCharacterActingArmed=>releaseCharacterOwner!=null;
    internal void ClearReleaseCharacterActing()
    {
        releaseCharacterOwner=null;
        releaseCharacterUnfold=releaseCharacterFold=false;
    }
    internal void CueReleaseCharacterActing()
    {
        ClearReleaseCharacterActing();
        if(beast||expression==null||RegaliaFx is not {} owner||owner.Ending)return;
        releaseCharacterOwner=owner;releaseCharacterUnfold=true;
    }

    // Actual gameplay clock already expired and called the real Fold().
    // A previously accepted owner is required, even for its quiet return.
    internal void CueReleaseCharacterFold()
    {
        if(releaseCharacterOwner==null||releaseCharacterOwner!=RegaliaFx||
            !releaseCharacterOwner.Ending)return;
        releaseCharacterUnfold=false;releaseCharacterFold=true;
    }

    ReleaseCharacterFrame ReleaseCharacterActing(bool moving,bool guarding,bool action,float mix)
    {
        if(releaseCharacterOwner==null)return default;
        var owner=releaseCharacterOwner;
        if(owner!=RegaliaFx){ClearReleaseCharacterActing();return default;}
        // No state is written into ordinary facial follow, guard, strike,
        // stance, skeleton hands or combat. A new input or actual hit wins
        // this pose, not just the next animation frame.
        if(moving||guarding||action||mix>.005f||motion>.015f||block>.015f||Dashing||
            InAir||Flying||OnWall||LocalMotion.LengthSquared()>.04f||Flash>.001f||
            recoil>.025f||flinch.LengthSquared()>.0001f||painAmount>.01f||
            ExpressionPreview!=0)
        {
            if(owner.Ending)releaseCharacterFold=false;
            else releaseCharacterUnfold=false;
            return default;
        }
        float age=owner.RevealAge;
        if(owner.Ending)
        {
            if(!releaseCharacterFold||age>=.64f){releaseCharacterFold=false;return default;}
            // Release pressure, then let the actual sealed weapon and
            // established idle stance own the return. No new event or time.
            float foldWeight=Ramp(age,.015f,.13f)*(1-Ramp(age,.34f,.64f));
            float bow=owner.Gather;
            var foldHead=new Vector3(-.115f*bow+.025f*Ramp(age,.24f,.42f),0,0)*foldWeight;
            return new(foldWeight,.43f*bow,0,0,foldHead);
        }
        if(!releaseCharacterUnfold||age>=.87f){releaseCharacterUnfold=false;return default;}
        var visual=owner.Visual;
        string? name=visual.Equipped?.Name;
        // Real existing face keys, not copied voice footage or additional
        // ability. Quiet identities remain restrained; the intense releases
        // actually exert at peak rather than smile/blink through the reveal.
        float force=name switch
        {
            "Night Arc" or "Ember Compass"=>.90f,
            "Still Mirror" or "Winter Veil" or "Viper Reed" or "Dark Pinion" or "Black Antlers"=>.055f,
            "Orchid Rain" or "Red Loom"=>.19f,
            "Rime Crown"=>.43f,
            "Polar Shift" or "Broken Glove" or "Silver Kite" or "Forked Future"=>.10f,
            "Blue Prowler" or "Sky Panther"=>.88f,
            "Flood Shark"=>.43f,
            "Giant Cuff"=>.75f,
            _=>race switch{1=>.61f,2=>.16f,3=>.86f,4=>.66f,5=>.60f,_=>0}
        };
        bool peak=visual.Bankai||visual.Vollstandig||visual.Segunda||visual.IsDemiHollow;
        force*=peak||race is 3 or 4?1f:.83f;
        float weight=Ramp(age,.012f,.10f)*(1-Ramp(age,.63f,.87f));
        float flare=Ramp(age,.12f,.25f)*(1-Ramp(age,.38f,.54f));
        float exert=force*flare;
        float focus=(.82f+.16f*owner.Gather)*(1-exert);
        float resolved=force>.4f&&race==4?.055f*Ramp(age,.39f,.55f)*(1-Ramp(age,.55f,.72f)):0;
        // Quiet slight chin bow during gather, lift at actual regalia spread.
        // This is a one-pose local offset, never accumulated or smoothed into
        // the existing head/weapon/actor state.
        float slant=force<.20f?.024f:.039f;
        var head=new Vector3(-.165f*owner.Gather+(.095f+.045f*force)*owner.Spread,
            slant*(owner.Gather-owner.Spread),slant*owner.Spread).LimitLength(.20f)*weight;
        return new(weight,focus,exert,resolved,head);
    }
}
