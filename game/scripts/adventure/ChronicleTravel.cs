using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    // Gate (-1) and earned local rest sites only. This is an explicit field
    // interaction, never a remote atlas teleport or a cross-realm shortcut.
    bool ChroniclePathOrigin(int id)=>ChronicleReady&&!PartyJoined&&
        (id==-1?Near(gatePos):j.ChroniclePathOpen(id)&&SpiritChronicle.Find(id) is {} site&&Near(ChroniclePoint(site,2)));
    bool ChroniclePathDestination(int id)=>id==-1||j.ChroniclePathOpen(id);
    Vector3 ChroniclePathPoint(int id)=>id==-1?gatePos:ChroniclePoint(SpiritChronicle.Find(id)!,2);
    string ChroniclePathName(int id)=>id==-1?"Realm gate":SpiritChronicle.Find(id)!.Name;
    string ChroniclePathLock()
    {
        if(!ChronicleReady||PartyJoined)return "Spirit paths are available in solo play.";
        if(!body.IsOnFloor()||Flying||AirWalking||InFlight)return "Land before taking a spirit path.";
        if(life<=0||HasFieldActivity||invader!=null||Participating)return "Finish the current activity first.";
        if(TownActivityLock() is {Length:>0} reason)return reason;
        return ChronicleQuiet?"":"Leave combat before taking a spirit path.";
    }
    void OfferChroniclePaths(VBoxContainer list,int source)
    {
        if(!ChroniclePathOrigin(source))return;
        int realm=j.Realm;
        var destinations=SpiritChronicle.For(realm).Where(s=>j.ChroniclePathOpen(s.Id)&&s.Id!=source).Select(s=>s.Id).ToList();
        if(source!=-1)destinations.Insert(0,-1);
        if(destinations.Count==0)return;
        string blocked=ChroniclePathLock();
        LedgerText(list,"RESTORED SPIRIT PATHS   /   LOCAL REALM",14,"89dfd4");
        foreach(int id in destinations)
        {
            int dest=id;
            Button(list,"Echo path   ·   "+ChroniclePathName(dest),()=>TravelChroniclePath(realm,source,dest));
            var b=list.GetChild<Button>(-1);b.Name="ChroniclePath"+(dest==-1?"Gate":dest.ToString());
            b.Disabled=blocked.Length>0;
            b.TooltipText=blocked.Length>0?blocked:"Free local passage · Already restored · No new reward";
        }
        if(blocked.Length>0)LedgerText(list,blocked,15,"f4c574");
    }
    void TravelChroniclePath(int realm,int source,int dest)
    {
        Close();
        if(j.Realm!=realm||source==dest||!ChroniclePathOrigin(source)||!ChroniclePathDestination(dest))return;
        if(ChroniclePathLock() is {Length:>0} reason){Notify(reason);return;}
        // Same gate landing as the existing realm passages. For a refuge,
        // arrive on its already-authored road approach from the anchor,
        // inside the existing 4.5 m refuge circle and off the visual sigil.
        // Each real Chronicle route already walks this axis to the rest site.
        Vector3 landing=ChroniclePathPoint(dest);
        landing+=dest==-1?Vector3.Back*1.9f:
            (ChroniclePoint(SpiritChronicle.Find(dest)!,0)-landing).Normalized()*1.4f;
        world.Stream(landing,Vector3.Zero);
        ResetFlow();
        PlacePartyPlayer(landing);
        CheckTownPin();
        audio.Play(AnimeSfxKind.KidoChime,1.15f,-9);
        Notify(ChroniclePathName(dest)+"   ·   Restored spirit path");
    }
}
