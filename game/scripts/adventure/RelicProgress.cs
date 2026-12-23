namespace Adventure;

internal enum DrainStage { Waiting, Draining, Broken, Fed }

// This is one attack within the opening ambush. A checkpoint retry always
// starts a fresh attempt. Only the kill can pay out the optional rescue.
internal sealed class RelicDrain(bool sentry)
{
    internal const float Window=4.5f;
    internal const int Prize=15;
    internal DrainStage Stage { get; private set; }
    internal float Left { get; private set; }
    internal int BreakArt => sentry ? 1 : 2;
    internal bool Active => Stage==DrainStage.Draining;

    internal int Hit(int hp,int max,int damage,int art,bool finish)
    {
        if(damage<=0 || hp<=0)return damage;
        if(Active)
        {
            if(art!=BreakArt && !finish)return Math.Min(hp-1,damage/4);
            Stage=DrainStage.Broken;
            return damage+max/6;
        }
        if(Stage==DrainStage.Waiting && (hp-damage)*3<=max*2)
        {
            Stage=DrainStage.Draining;
            Left=Window;
            return Math.Min(damage,hp-1);
        }
        return damage;
    }

    internal bool Tick(float dt)
    {
        if(!Active)return false;
        Left=Math.Max(0,Left-dt);
        if(Left>0)return false;
        Stage=DrainStage.Fed;
        return true;
    }
}

public sealed partial class Journey
{
    internal string FinishAmbush(RelicDrain drain)
    {
        if(Opening!=OpeningStep.Ambush)return "";
        int before=Coins;
        return WithFightCoins(before,FinishOpeningFight(drain.Stage==DrainStage.Broken));
    }
}
