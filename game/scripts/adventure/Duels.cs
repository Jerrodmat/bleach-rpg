using Godot;
using System;
using System.Net;
using System.Net.Sockets;

namespace Adventure;

public partial class Expedition : Node3D
{
    private const int DuelPort = 7777;
    private bool duel, hosting, rivalGuard;
    private DuelProgress duelSet = new();
    private bool DuelActive => duel && rival != null && duelSet.Fighting && duelContest == null;
    private int rivalMeleeForce, rivalArtForce;
    private int MeleeForce => DuelImpact.Force(j,Discipline.Zanjutsu);
    private int ArtForce => DuelImpact.Force(j,Discipline.Arts);
    private float duelClock;
    private string[] adventureControls = [];
    private Vector3 returnPos;
    private float returnLife, returnEnergy, returnWard, returnYaw;
    private readonly float[] returnCooldowns = new float[4];
    private float MaxLife => duel ? 150 : j.MaxHp;
    private long rivalId;
    private Actor? rival;
    private Pressure? rivalPressure;
    private Color rivalTone;
    private Vector3 rivalPos;
    private float rivalYaw, rivalLife, syncTimer, waitTime;
    private string connection = "", address = "127.0.0.1";

    private void SetupNetwork()
    {
        Multiplayer.PeerConnected += id =>
        {
            if (!duel || rivalId != 0 || (!hosting && id != 1)) return;
            rivalId = id;
            waitTime = 0;
            RpcId(id, nameof(DuelHello), Form, j.Realm,wardrobe.Name,CurrentLook.Pack(),swordStyle,MeleeForce,ArtForce);
        };
        Multiplayer.PeerDisconnected += id =>
        {
            if (duel && id == rivalId) EndConnection("Opponent disconnected.");
        };
        Multiplayer.ConnectionFailed += () => EndConnection("Connection failed. Check the host address.");
        Multiplayer.ServerDisconnected += () => EndConnection("Host disconnected.");
    }

    private void EndConnection(string reason)
    {
        if (!duel) return;
        // SceneMultiplayer may still be polling the peer in this signal.
        var oldPeer = Multiplayer.MultiplayerPeer;
        Callable.From(() =>
        {
            if (duel && Multiplayer.MultiplayerPeer == oldPeer) LeaveDuel(reason);
        }).CallDeferred();
    }

    private void NetworkMenu()
    {
        if(Online||OnlineBusy){OpenOnline();return;}
        if(!duel&&(RaidActive||WarActive||ContractActive)){BattleInProgress();return;}
        if (duel)
        {
            if (rival != null && !DuelActive && !duelSet.CountingDown)
            {
                RoundCard();
                return;
            }
            var match = Menu("LAN duel", rival == null ? connection : $"{Scoreline}\nThe match continues while this menu is open.");
            Button(match, "Close", Close);
            Button(match, "Return to adventure", () => LeaveDuel("Back in " + j.RealmName));
            return;
        }
        var menu = Menu("LAN duel   /   First to two",
            $"Use the same game version and meet in {j.RealmName} on the same network. Host a duel and share the displayed IPv4 address, or enter your friend's address below.   ·   UDP {DuelPort}\n\n" +
            $"Each player starts with 150 HP, 100 SP and four duel arts, even before awakening. Knock out your opponent or lead on HP after {DuelProgress.RoundSeconds} seconds. Ties replay the round. Your journey stays separate.");
        Button(menu, "Host duel", () => StartDuel(true));
        var input = new LineEdit { Text = address, PlaceholderText = "Host IPv4 address", CustomMinimumSize = new(0, 42) };
        menu.AddChild(input);
        Button(menu, "Join duel", () =>
        {
            address = input.Text.Trim();
            if (!IPAddress.TryParse(address, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
            {
                input.Text = "";
                input.PlaceholderText = "Enter a valid IPv4 address";
                return;
            }
            StartDuel(false);
        });
        Button(menu, "Back", Close);
    }

    private void StartDuel(bool host)
    {
        if (duel||Online||OnlineBusy) return;
        var peer = new ENetMultiplayerPeer();
        var error = host ? peer.CreateServer(DuelPort, 1) : peer.CreateClient(address, DuelPort);
        Close();
        if (error != Error.Ok)
        {
            peer.Dispose();
            Notify($"LAN duel unavailable · {error}");
            return;
        }
        hosting = host;
        ResetReiatsu();
        EndPractice();
        duel = true;
        EndRegalia();
        duelSet = new();
        rivalId = 0;
        waitTime = syncTimer = 0;
        connection = host ? "Waiting for a challenger" : $"Connecting to {address}";
        if (host)
        {
            foreach (string ip in IP.GetLocalAddresses())
                if (ip.Contains('.') && !ip.Contains(':') && !ip.StartsWith("127.") && !ip.StartsWith("169.254."))
                    connection += $" · {ip}";
        }
        Multiplayer.MultiplayerPeer = peer;
        returnPos = body.Position;
        returnLife = life;
        returnEnergy = energy;
        returnWard = ward;
        returnYaw = yaw;
        cooldown.CopyTo(returnCooldowns, 0);
        adventureControls = hud.Controls;
        hud.Controls = ["P Duel menu", Form==5?"1 Bala":"1 Bolt", "2 Sweep", "Shift Dodge", "LMB Strike", "RMB Guard", "Space Jump"];
        hud.SkillNames = [Form == 5 ? "Bala" : "Bolt", "Sweep", "Ward", Form == 5 ? "Gran Rey" : "Burst"];
        ResetRound();
    }

    private void ResetRound()
    {
        ResetFlow();
        rivalChain = new();
        Array.Clear(duelHits);
        Array.Clear(cooldown);
        recovery = dash = 0;
        yaw = hosting ? 0 : Mathf.Pi;
        player.Root.Rotation = Vector3.Up * yaw;
        body.Velocity = Vector3.Zero;
        body.Position = new Vector3(0, 0, hosting ? 5 : -5);
        body.ResetPhysicsInterpolation();
        rivalYaw = hosting ? Mathf.Pi : 0;
        rivalPos = -body.Position;
        if (rival != null)
        {
            rival.CancelStrike();
            rival.Pos = rivalPos;
            rival.Root.Rotation = Vector3.Up * rivalYaw;
            rival.Root.ResetPhysicsInterpolation();
        }
        life = rivalLife = MaxLife;
        energy = 100;
        ward = dodge = 0;
        guard = rivalGuard = false;
        Array.Clear(nextStrike);
        rivalWardUntil = rivalDodgeUntil = nextRivalDodge = 0;
    }

    private void LeaveDuel(string message)
    {
        if (!duel) return;
        ClearDuelContest();
        ResetFlow();
        duel = false;
        hud.Controls = adventureControls;
        RefreshSkills();
        if (Released) ShowRegalia();
        rival?.Root.QueueFree();
        rival = null;
        rivalPressure=null;
        rivalId = 0;
        Multiplayer.MultiplayerPeer.Close();
        Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();
        Close();
        body.Position = returnPos;
        body.ResetPhysicsInterpolation();
        body.Velocity = Vector3.Zero;
        life = returnLife;
        energy = returnEnergy;
        ward = returnWard;
        returnCooldowns.CopyTo(cooldown, 0);
        yaw = returnYaw;
        player.Root.Rotation = Vector3.Up * yaw;
        dodge = recovery = dash = 0;
        guard = false;
        Notify(message);
    }

    private bool FromRival() => duel && rivalId != 0 && Multiplayer.GetRemoteSenderId() == rivalId;

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void DuelHello(int route, int realm,string nickname,byte[] appearance,int style,int meleeForce,int artForce)
    {
        if (!FromRival() || rival != null || !Kendo.Valid(style) || route < 0 || route > Journey.RouteCount) return;
        if (realm != j.Realm)
        {
            EndConnection("Both players must be in the same realm.");
            return;
        }
        var look=Look.Unpack(appearance,route);
        var title=Wardrobe.Clean(nickname);
        rivalForm=route;
        rivalMeleeForce=Math.Clamp(meleeForce,100,200);
        rivalArtForce=Math.Clamp(artForce,100,200);
        rival = new Actor(world,route,title.Length>0?title:"Rival",look:look){SwordStyle=style};
        rivalPressure=rival.AttachPressure();
        rivalTone=look.AuraColor;
        ResetRound();
        RoundCard();
    }

    private void TickNetwork(float dt)
    {
        if (rival == null)
        {
            waitTime += dt;
            if (waitTime > 12 && (!hosting || rivalId != 0)) EndConnection("Connection timed out.");
            return;
        }
        bool running = rival.Pos.DistanceSquaredTo(rivalPos) > .015f;
        rival.Pos = rival.Pos.Lerp(rivalPos, Mathf.Min(1, dt * 23));
        rival.Root.Rotation = Vector3.Up * rivalYaw;
        if(rival.InAir&&rivalPos.Y<=.045f)rivalChain.Land();
        rival.InAir=rivalPos.Y>.045f;
        rival.Dashing=time<rivalDodgeUntil;
        rival.Pose(time, dt, running, rivalGuard);
        if(hosting&&DuelActive){
            for(int i=0;i<2&&DuelActive;i++){
                if(duelHits[i] is not {} hit||time+AttackBeat.KeyTolerance<hit.At)continue;
                duelHits[i]=null;
                FinishStrike(i==1,hit.Slot,hit.Aim);
            }
        }
        if (!DuelActive)
        {
            if (duelSet.CountingDown)
            {
                duelClock -= dt;
                if (hosting && duelClock <= 0)
                {
                    RpcId(rivalId, nameof(DuelGo), duelSet.Serial);
                    BeginRound(duelSet.Serial);
                }
            }
            return;
        }
        duelClock -= dt;
        if (hosting && duelClock <= 0)
        {
            EndRound();
            return;
        }
        syncTimer -= dt;
        if (syncTimer > 0) return;
        syncTimer = .05f;
        RpcId(rivalId, nameof(DuelMotion), duelSet.Serial, body.Position, player.Root.Rotation.Y, guard, dodge > 0);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
    private void DuelMotion(int serial, Vector3 pos, float yaw, bool guarding, bool dodging)
    {
        if (!FromRival() || serial != duelSet.Serial || !DuelActive || rival == null || !pos.IsFinite() || !float.IsFinite(yaw) ||
            Mathf.Abs(pos.X) > 16 || Mathf.Abs(pos.Z) > 16 || pos.Y is < -5 or > 4) return;
        rival.VerticalSpeed=Mathf.Clamp((pos.Y-rivalPos.Y)/.05f,-14,8);
        rivalPos = pos;
        rivalYaw = yaw;
        rivalGuard = guarding;
        if (dodging && time >= nextRivalDodge)
        {
            if (duelHits[1]?.Slot == 0) duelHits[1]=null;
            rival.CancelStrike();
            rivalDodgeUntil = time + .19f;
            nextRivalDodge = time + .95f;
        }
    }

    private static readonly float[] DuelRanges = [3.5f, 20, 6, 0, 20];
    private static readonly float[] DuelCooldowns = [.38f, 2, 5, 12, 16];
    private readonly float[,] nextStrike = new float[2, 5];
    private float rivalWardUntil, rivalDodgeUntil, nextRivalDodge;

    private int rivalForm;
    private CombatFlow rivalChain=new();
    private sealed record DuelHit(float Start, float At, int Slot, Vector3 Aim, DuelImpact Impact);
    private readonly DuelHit?[] duelHits=new DuelHit?[2];

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    private void DuelGuard(){
        if(!FromRival()||!DuelActive||time<rivalDodgeUntil)return;
        if(rivalChain.RaiseGuard(time,Kendo.Window(rivalForm,rival!.SwordStyle)))rival.Parry();
    }

    private void ShowDeflect(bool local){
        if(local){
            duelSet.Parry();
            flow.RewardTiming(time);
            precision="Perfect parry";
            player.Parry(true);
            DefendCue(rivalPos,false);
            spirit.Burst();
            audio.Play(BleachRpg.GodotGame.Audio.AnimeSfxKind.PerfectParry);
        }else{
            rival!.Parry(true);
            rivalPressure?.Burst();
            Accent(rival.Pos+Vector3.Up*1.34f,Flat(body.Position-rival.Pos).Normalized(),rivalTone,rivalForm,1);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    private void DuelDeflect(bool guestDefended){
        if(!hosting&&FromRival()&&DuelActive)ShowDeflect(guestDefended);
    }

    private void DuelAttack(int slot)
    {
        if (!DuelActive) return;
        if(slot==0&&InReach(0,false,Forward)){
            duelStepUntil=time+flow.Beat.Contact;
            player.ShotTarget=rivalPos+Vector3.Up*1.25f;
        }
        if (hosting) ResolveStrike(false, slot, Forward);
        else RpcId(1, nameof(RequestStrike), duelSet.Serial, slot, Forward, slot==0&&flow.Aerial);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RequestStrike(int serial, int slot, Vector3 aim,bool aerial)
    {
        if (hosting && FromRival() && serial == duelSet.Serial && DuelActive && aim.IsFinite()) ResolveStrike(true, slot, aim.Normalized(),aerial);
    }

    private bool InReach(int slot, bool guest, Vector3 aim)
    {
        var delta = guest ? body.Position - rivalPos : rivalPos - body.Position;
        int route=guest?rivalForm:Form;
        float range=slot==0?(guest?rivalChain:flow).Beat.Range:DuelRanges[slot];
        bool aimed=slot is 1 or 4||slot==0&&route==2;
        return delta.Length()<=range&&(!aimed||Flat(delta).Normalized().Dot(aim.Normalized())>=.55f);
    }

    // Only the host changes HP. Guests request a slot, never a damage or health value.
    private void ResolveStrike(bool guest, int slot, Vector3 aim,bool aerial=false)
    {
        int index = guest ? 1 : 0;
        if (slot is < 0 or > 4 || time < nextStrike[index, slot] || time < nextStrike[index, 0]) return;
        if(slot==0){
            // Derive the guest cadence here. The peer never sends a step or a damage amount.
            if(guest)rivalChain.Strike(time,rivalForm,aerial,rival!.SwordStyle);
            var chain=guest?rivalChain:flow;
            int step=chain.Step;
            var beat=chain.Beat;
            nextStrike[index,0]=time+beat.Recovery-.035f;
            if(guest)ShowRivalBasic(step,InReach(0,true,aim),chain.Aerial,chain.Countering);
            else RpcId(rivalId,nameof(RivalBasic),step,InReach(0,false,aim),chain.Aerial,chain.Countering);
            QueueDuelImpact(index, slot, aim, beat.Contact);
            return;
        }
        nextStrike[index, 0] = time + .32f;
        nextStrike[index, slot] = time + DuelCooldowns[slot] - .04f;
        if (slot is 1 or 4) QueueDuelImpact(index, slot, aim, 0);
        else FinishStrike(guest,slot,aim);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode=MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RivalBasic(int step,bool aimed,bool aerial,bool counter){
        if(!hosting&&FromRival()&&DuelActive&&step is >=1 and <=3)ShowRivalBasic(step,aimed,aerial,counter);
    }

    private void ShowRivalBasic(int step,bool aimed,bool aerial,bool counter){
        rival!.BeginStrike(step,aerial,counter);
        rival.ShotTarget=aimed?body.Position+Vector3.Up*1.25f:null;
        if(step==3)rivalPressure?.Burst();
    }

    private void FinishStrike(bool guest,int slot,Vector3 aim)
    {
        float before = life, rivalBefore = rivalLife;
        if (slot == 3)
        {
            if (guest)
            {
                rivalLife = Mathf.Min(MaxLife, rivalLife + 40);
                rivalWardUntil = time + 5;
            }
            else
            {
                life = Mathf.Min(MaxLife, life + 40);
                ward = 5;
            }
        }
        else if (InReach(slot, guest, aim))
        {
            var defender=guest?flow:rivalChain;
            var attacker=guest?rivalChain:flow;
            bool dodged=guest?dodge>0:time<rivalDodgeUntil;
            if(slot==0&&!dodged&&defender.TryParry(time,guest?guard:rivalGuard)){
                ShowDeflect(guest);
                RpcId(rivalId,nameof(DuelDeflect),!guest);
                return;
            }
            float damage=slot==2?30:DuelImpact.From(guest?rivalForm:Form,slot,attacker).Damage;
            if (guest) {
                Hurt(damage);
                if(dodge<=0)player.React(1,slot==4||slot==0&&rivalChain.Step==3,false,guard);
            }
            else if (time >= rivalDodgeUntil)
            {
                float reduction = (rivalGuard ? .3f : 1) * (time < rivalWardUntil ? .5f : 1);
                rivalLife = Mathf.Max(0, rivalLife - damage * reduction);
                ImpactCue(rivalPos+Vector3.Up*1.36f,slot);
                rival!.React(-1,slot==4||slot==0&&flow.Step==3,false,rivalGuard);
            }
        }
        if (!guest) duelSet.RecordStrike(slot, life - before, rivalBefore - rivalLife);
        if (!guest) ShowLocalBeam(slot);
        RpcId(rivalId, nameof(StrikeResult), guest, slot, life, rivalLife);
        if (guest && slot!=0) ShowRivalStrike(slot);
        if (life <= 0 || rivalLife <= 0) EndRound();
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void StrikeResult(bool guest, int slot, float hostHp, float guestHp)
    {
        if (hosting || !FromRival() || !DuelActive) return;
        if (life > guestHp) player.React(1,slot==4||slot==0&&rival!.StrikeStep==3,false,guard);
        if (rivalLife > hostHp)ImpactCue(rivalPos+Vector3.Up*1.36f,slot);
        if (rivalLife > hostHp) rival!.React(-1,slot==4||slot==0&&flow.Step==3,false,rivalGuard);
        if (guest) duelSet.RecordStrike(slot, guestHp - life, rivalLife - hostHp);
        if (guest) ShowLocalBeam(slot);
        life = guestHp;
        rivalLife = hostHp;
        if (guest && slot == 3) ward = 5;
        if (!guest && slot!=0) ShowRivalStrike(slot);
    }

    private void ShowLocalBeam(int slot)
    {
        if (slot is 1 or 4)
            Beam(body.Position, InReach(slot,false,Forward) ? rivalPos : body.Position+Forward*20,
                SpiritTone, slot == 4 ? .6f : .1f);
    }

    private void ShowRivalStrike(int slot)
    {
        rival!.StrikeStep=0;
        rival.Swing = .34f;
        rival.Skill=slot;
        if(slot>0)rivalPressure?.Burst();
        if (slot is 1 or 4) Beam(rivalPos, body.Position,rivalTone, slot == 4 ? .6f : .1f);
        else if (slot == 3) Pulse(rivalPos, 2, rivalTone);
        else if (slot > 0) Pulse(rivalPos, DuelRanges[slot], rivalTone);
    }

    private void DuelHud()
    {
        hud.CombatHint=flow.CounterUntil>time?"Perfect parry   ·   LMB  Counter":flow.ChainUntil>time?$"{flow.Beat.Name}   {flow.Step} / 3":"";
        hud.QuestTitle = rival == null ? (hosting ? "LAN duel · Host" : "LAN duel · Challenger") : Scoreline;
        hud.Objective = rival == null ? connection : DuelActive
            ? $"Round {duelSet.Round}    /    {Math.Max(0, Mathf.CeilToInt(duelClock))} s\nFirst to two wins"
            : duelSet.CountingDown ? $"Round {duelSet.Round}    /    Stand by" : ReadyStatus;
        if (duelSet.CountingDown) hud.CombatHint = $"Round {duelSet.Round}    ·    {Math.Max(1, Mathf.CeilToInt(duelClock))}";
        hud.TargetName = rival == null ? "" : rival.Tag.Text;
        hud.TargetHp = rivalLife;
        hud.TargetMaxHp = MaxLife;
        hud.Prompt = rival == null ? "P   Cancel duel" : DuelActive || duelSet.CountingDown ? "" : "P   Open duel lobby";
    }
}
