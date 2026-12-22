using BleachRpg.Core.Netcode;
using Godot;

namespace BleachRpg.GodotGame.Net;

public readonly record struct RemotePeerSnapshot(
    long PeerId,
    Vector3 Position,
    float Yaw,
    int CombatStateInt,
    bool HasBankai,
    bool HasMask,
    RealmId Realm);

/// <summary>
/// Hybrid Unified Authoritative Binary bootstrap + Live ENet Peer Synchronization:
/// - Solo Mode: local embedded authority (127.0.0.1 loopback).
/// - Friends Co-op ($0/mo): Direct ENet UDP (F5 Host / F6 Join) + drop-in EOS Connect P2P seam.
/// - Dedicated Headless VPS ($5.35/mo): Launch exact same binary with --headless --server.
/// </summary>
public partial class UnifiedServerBootstrap : Node
{
    public const int DefaultPort = 7777;
    public const int MaxPlayers = 12;

    public TransportMode ActiveMode { get; private set; } = TransportMode.SoloLoopback;
    public bool IsDedicatedHeadless { get; private set; }
    public string StatusLabel { get; private set; } = "SOLO LOOPBACK (60Hz)";

    private readonly Dictionary<long, RealmId> _peerRealms = new();
    private readonly Dictionary<long, RemotePeerSnapshot> _remotePeers = new();

    public IReadOnlyDictionary<long, RemotePeerSnapshot> RemotePeers => _remotePeers;

    public event Action<long>? OnRemotePeerJoined;
    public event Action<long>? OnRemotePeerLeft;
    public event Action<long, string, Vector3, float>? OnRemoteVfxBroadcast;

    public override void _Ready()
    {
        Multiplayer.PeerConnected += HandlePeerConnected;
        Multiplayer.PeerDisconnected += HandlePeerDisconnected;

        string[] cmdArgs = OS.GetCmdlineUserArgs();
        if (cmdArgs.Contains("--server") || DisplayServer.GetName() == "headless")
        {
            IsDedicatedHeadless = true;
            StartHostServer(DefaultPort);
        }
        else
        {
            StartSoloLoopback();
        }
    }

    public void StartSoloLoopback()
    {
        _remotePeers.Clear();
        Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();
        ActiveMode = TransportMode.SoloLoopback;
        _peerRealms.Clear();
        _peerRealms[1] = RealmId.KarakuraTown;
        StatusLabel = "SOLO LOOPBACK (60Hz)";
    }

    public Error StartHostServer(int port = DefaultPort)
    {
        _remotePeers.Clear();
        var peer = new ENetMultiplayerPeer();
        Error err = peer.CreateServer(port, MaxPlayers);
        if (err != Error.Ok)
        {
            GD.PushWarning($"Failed to start ENet server on port {port}: {err}");
            return err;
        }

        Multiplayer.MultiplayerPeer = peer;
        ActiveMode = TransportMode.DirectEnetUdp;
        _peerRealms[1] = RealmId.KarakuraTown;
        StatusLabel = IsDedicatedHeadless
            ? $"DEDICATED SERVER (UDP :{port})"
            : $"HOST SERVER (UDP :{port})";
        return Error.Ok;
    }

    public Error JoinServer(string address = "127.0.0.1", int port = DefaultPort)
    {
        _remotePeers.Clear();
        var peer = new ENetMultiplayerPeer();
        Error err = peer.CreateClient(address, port);
        if (err != Error.Ok)
        {
            GD.PushWarning($"Failed to connect to {address}:{port}: {err}");
            return err;
        }

        Multiplayer.MultiplayerPeer = peer;
        ActiveMode = TransportMode.DirectEnetUdp;
        StatusLabel = $"CLIENT ({address}:{port})";
        return Error.Ok;
    }

    public void SetPeerRealm(long peerId, RealmId realm) => _peerRealms[peerId] = realm;

    public RealmId GetPeerRealm(long peerId) =>
        _peerRealms.TryGetValue(peerId, out RealmId realm) ? realm : RealmId.KarakuraTown;

    public void BroadcastLocalState(Vector3 pos, float yaw, int combatStateInt, bool hasBankai, bool hasMask, RealmId realm)
    {
        if (ActiveMode == TransportMode.SoloLoopback || Multiplayer.MultiplayerPeer is OfflineMultiplayerPeer)
            return;
        if (Multiplayer.MultiplayerPeer.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Connected)
            return;

        Rpc(MethodName.ReceivePeerStateRpc, pos, yaw, combatStateInt, hasBankai, hasMask, (int)realm);
    }

    public void BroadcastAbilityVfx(string abilityId, Vector3 pos, float yaw)
    {
        if (ActiveMode == TransportMode.SoloLoopback || Multiplayer.MultiplayerPeer is OfflineMultiplayerPeer)
            return;
        if (Multiplayer.MultiplayerPeer.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Connected)
            return;

        Rpc(MethodName.ReceiveAbilityVfxRpc, abilityId, pos, yaw);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = false, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
    private void ReceivePeerStateRpc(Vector3 pos, float yaw, int combatStateInt, bool hasBankai, bool hasMask, int realmInt)
    {
        long senderId = Multiplayer.GetRemoteSenderId();
        var realm = (RealmId)realmInt;
        _peerRealms[senderId] = realm;
        _remotePeers[senderId] = new RemotePeerSnapshot(senderId, pos, yaw, combatStateInt, hasBankai, hasMask, realm);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, CallLocal = false, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReceiveAbilityVfxRpc(string abilityId, Vector3 pos, float yaw)
    {
        long senderId = Multiplayer.GetRemoteSenderId();
        OnRemoteVfxBroadcast?.Invoke(senderId, abilityId, pos, yaw);
    }

    private void HandlePeerConnected(long id)
    {
        _peerRealms[id] = RealmId.KarakuraTown;
        OnRemotePeerJoined?.Invoke(id);
    }

    private void HandlePeerDisconnected(long id)
    {
        _peerRealms.Remove(id);
        _remotePeers.Remove(id);
        OnRemotePeerLeft?.Invoke(id);
    }
}
