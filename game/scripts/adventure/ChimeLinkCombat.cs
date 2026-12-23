using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public Foe? LinkedAlly;
        public bool TetherSnapped;
    }

    bool ChimeSolo(Foe moth)=>moth.ContractKind==1&&!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1;
    static bool ChimeAvailable(Foe moth,Foe ally)=>ally.ContractKind>=0&&ally!=moth&&ally.Hp>0;
    bool ChimeConnected(Foe moth,Foe ally)=>ChimeLinkProgress.Connected(
        ally.A.Pos.DistanceSquaredTo(moth.A.Pos),true)&&ClearTownPath(ally.A.Pos,moth.A.Pos);
    Foe? FindChimeAlly(Foe moth)
    {
        foreach(var ally in foes)
            if(ChimeAvailable(moth,ally)&&ChimeConnected(moth,ally))return ally;
        return null;
    }

    // A live tether belongs to one actual beneficiary. Geometry uses the
    // same 3D eight metres and LOS as the original shield. Snapping it
    // consumes precisely the old on-hit mute, not a second timer or bonus.
    // Guest/host keep the legacy dynamic lookup and replicated flags.
    void RefreshChimeLink(Foe moth)
    {
        if(!ChimeSolo(moth))
        {
            moth.LinkedAlly=null;
            if(moth.TetherSnapped)
            {
                // A new party must not inherit a solo-only geometry mute.
                moth.TetherUntil=0;moth.TetherMuted=false;moth.TetherSnapped=false;
            }
            return;
        }
        if(moth.Hp<=0||!ContractActive||contractRetry||life<=0)
        {
            moth.LinkedAlly=null;return;
        }
        moth.TetherMuted=time<moth.TetherUntil;
        if(moth.TetherMuted){moth.LinkedAlly=null;return;}
        moth.TetherSnapped=false;
        if(moth.LinkedAlly is {} linked)
        {
            if(!ChimeAvailable(moth,linked)||!foes.Contains(linked))moth.LinkedAlly=null;
            else if(ChimeConnected(moth,linked))return;
            else
            {
                moth.LinkedAlly=null;
                moth.TetherUntil=time+ChimeLinkProgress.Mute;
                moth.TetherMuted=moth.TetherSnapped=true;
                if(moth.A.Pos.DistanceTo(body.Position)<=ContractRange||
                    linked.A.Pos.DistanceTo(body.Position)<=ContractRange)
                {
                    Pulse(moth.A.Pos,1.1f,cyan,.24f);
                    Notify("Chime Moth · Thread snapped");
                }
                syncWorldAt=0;
                return;
            }
        }
        moth.LinkedAlly=FindChimeAlly(moth);
    }

    string? ChimeSupportHint()
    {
        var moth=foes.Find(f=>ChimeSolo(f)&&f.Hp>0&&
            (f.A.Pos.DistanceSquaredTo(body.Position)<=20*20||
             f.LinkedAlly is {} ally&&ally.A.Pos.DistanceSquaredTo(body.Position)<=16*16)&&
            ClearTownPath(f.A.Pos,body.Position));
        if(moth==null)return null;
        if(moth.TetherMuted)
            return $"Chime Moth · {(moth.TetherSnapped?"Thread snapped":"Thread silenced")} · Shield down · {Mathf.Max(0,moth.TetherUntil-time):0.0}s";
        if(TetherTarget(moth) is not {} linked)return null;
        float distance=moth.A.Pos.DistanceTo(linked.A.Pos);
        return $"Chime Moth · {(distance>=ChimeLinkProgress.Strain?"Thread strained":"Linked shield")} {distance:0.0}/8m · Hit moth or separate";
    }
}
