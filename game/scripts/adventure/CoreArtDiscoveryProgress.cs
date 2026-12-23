namespace Adventure;

// Session review only. Core 1/2 are learned through the authored opening;
// only level-gated core 3/4 can be newly usable on the field. Older loaded
// characters have their current arts baseline; no new archive field.
internal sealed class CoreArtDiscoveries
{
    Journey? owner;
    int route=-1,known,unread;
    bool wasOpening;
    static int Available(Journey j)=>(j.LearnedSkill(3)?1<<3:0)|(j.LearnedSkill(4)?1<<4:0);

    internal void Observe(Journey j)
    {
        bool baseline=!ReferenceEquals(owner,j)||route!=j.Route;
        int available=Available(j);
        if(baseline||j.OpeningActive||j.IsTestRun||j.Route==0)
        {
            owner=j;route=j.Route;known=available;unread=0;
            wasOpening=j.OpeningActive;
            return;
        }
        // The opening HUD uses only the fixed art 1/2 keys. If a core art
        // was earned before crossing, it first becomes usable now.
        if(wasOpening)known=0;
        wasOpening=false;
        unread=(unread|(available&~known))&available;
        known|=available;
    }

    internal int Next(Journey j)
    {
        if(!ReferenceEquals(owner,j)||route!=j.Route||j.OpeningActive||j.IsTestRun)return 0;
        for(int i=3;i<=4;i++)if((unread&(1<<i))!=0&&j.LearnedSkill(i))return i;
        return 0;
    }
    internal bool Review(Journey j,int id)
    {
        if(id is <3 or >4||!ReferenceEquals(owner,j)||route!=j.Route||j.OpeningActive||j.IsTestRun||
            (unread&(1<<id))==0||!j.LearnedSkill(id))return false;
        unread&=~(1<<id);return true;
    }
    internal string Label(Journey j)
    {
        int id=Next(j);
        if(id==0)return "";
        string key=j.KeyForArt(id);
        return key=="Equip via F1"?"New core · Unbound":$"New core · {key}";
    }
}
