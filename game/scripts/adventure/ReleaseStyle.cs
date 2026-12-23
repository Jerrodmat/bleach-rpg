using Godot;

namespace Adventure;

public partial class Expedition
{
    ReleaseStyleProgress releaseStyle=new();
    float releaseNoticeUntil;
    string releaseCue="";

    void ResetReleaseStyle()
    {
        releaseStyle=new();
        releaseNoticeUntil=0;
    }

    void ApplyReleaseStyle(int slot,bool link,float distance)
    {
        var style=ReleaseStyle.For(j,release.Segunda);
        if(!style.Reward(j).CanGrant(cooldown,MaxLife-life,100-energy,ward))return;
        var hit=new ReleaseHit(slot,flow.Step,slot==0?flow.Aerial:InFlight,
            flow.Countering,link,distance,ward>0);
        var bonus=releaseStyle.Apply(j,Released,time,hit,release.Segunda);
        if(bonus==default)return;
        if(bonus.Art!=0){
            int index=bonus.Art-1;
            cooldown[index]=Mathf.Max(0,cooldown[index]-bonus.Seconds);
        }
        life=Mathf.Min(MaxLife,life+bonus.Heal);
        energy=Mathf.Min(100,energy+bonus.Spirit);
        ward=Mathf.Max(ward,bonus.Ward);
        releaseNoticeUntil=time+1.8f;
        releaseCue=$"{j.ActiveSchool?.Title??style.Name}   ·   {bonus.Text(j)}";
        Pulse(body.Position+Vector3.Up*.7f,.65f,SpiritTone.Lightened(.28f),.24f);
    }

    string ReleaseStyleLine()
    {
        if(time<releaseNoticeUntil)return releaseCue;
        var style=ReleaseStyle.For(j,release.Segunda);
        var art=style.Reward(j).Art;
        string cue=art>0 && cooldown[art-1]<=0 ? $"Use {j.Skill(art)} first" : style.Cue;
        return $"{style.Stat}   ·   {cue}";
    }
}
