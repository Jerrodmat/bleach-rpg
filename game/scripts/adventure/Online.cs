using Godot;
using System.Net;
using System.Net.Sockets;
using RandomNumberGenerator = System.Security.Cryptography.RandomNumberGenerator;

namespace Adventure;

public partial class Expedition
{
    private bool Online { get; set; }
    private bool OnlineHost { get; set; }
    private bool OnlineBusy => !Online && (onlinePeer != null || onlineLookup != null);
    private ENetMultiplayerPeer? onlinePeer;
    private Task<IPAddress[]>? onlineLookup;
    private string onlineAddress = "", onlineCode = "";
    private int onlinePort = OnlineRules.DefaultPort;
    private float onlineWait;
    private readonly Dictionary<int, byte[]> onlineChallenges = new();
    private bool savedRelay;
    private double savedTimeout;
    private Callable savedAuth;
    private SceneMultiplayer OnlineApi => (SceneMultiplayer)Multiplayer;

    private void StartOnline(bool host, string endpoint, string code = "")
    {
        if (duel || Online || OnlineBusy) return;
        if (release.Active && (release.LegacyZabimaru || release.TrueTwin || release.ReforgedBankai || release.RimeCompletionPath))
        {
            OnlineLobby("Let the solo form end before joining. Parties use standard forms; your solo choice is saved.");
            return;
        }
        if (host)
        {
            if (!OnlineRules.ReadPort(endpoint, out int port))
            {
                OnlineLobby("Choose a UDP port between 1 and 65535.");
                return;
            }
            var peer = new ENetMultiplayerPeer();
            var status = peer.CreateServer(port, 3);
            if (status != Error.Ok)
            {
                peer.Dispose();
                OnlineLobby($"Could not host on UDP {port}. Try another port. ({status})");
                return;
            }
            onlinePort = port;
            onlineCode = OnlineRules.NewCode();
            OnlineHost = true;
            AttachOnline(peer);
            PartyTransportReady();
            return;
        }

        onlineAddress = endpoint.Trim();
        if (!OnlineRules.ReadEndpoint(onlineAddress, out string name, out int remotePort))
        {
            OnlineLobby("Enter an IPv4 address or DNS name, optionally followed by a colon and port.");
            return;
        }
        onlineCode = code.Trim();
        if (!OnlineRules.ValidCode(onlineCode))
        {
            OnlineLobby("Enter the six digits shown on the host’s invite screen.");
            return;
        }
        onlinePort = remotePort;
        onlineWait = 0;
        ShowJoining();
        if (IPAddress.TryParse(name, out var address)) ConnectOnline(address);
        else onlineLookup = Dns.GetHostAddressesAsync(name, AddressFamily.InterNetwork);
    }

    private void ConnectOnline(IPAddress ip)
    {
        var peer = new ENetMultiplayerPeer();
        var status = peer.CreateClient(ip.ToString(), onlinePort);
        if (status != Error.Ok)
        {
            peer.Dispose();
            OnlineLobby($"Could not join. Check the address and try again. ({status})");
            return;
        }
        AttachOnline(peer);
    }

    private void AttachOnline(ENetMultiplayerPeer peer)
    {
        onlinePeer = peer;
        var api = OnlineApi;
        savedRelay = api.ServerRelay;
        savedTimeout = api.AuthTimeout;
        savedAuth = api.AuthCallback;
        api.ServerRelay = false;
        api.AuthTimeout = 7;
        api.AuthCallback = Callable.From<int,byte[]>(CheckInvite);
        api.PeerAuthenticating += ChallengeGuest;
        api.PeerAuthenticationFailed += FailedInvite;
        api.ConnectedToServer += PartyTransportReady;
        api.PeerConnected += PartyPeerJoined;
        api.PeerDisconnected += PartyPeerLeft;
        api.ConnectionFailed += FailedJoin;
        api.ServerDisconnected += LostHost;
        api.MultiplayerPeer = peer;
    }

    private void ChallengeGuest(long id)
    {
        if (!OnlineHost) return;
        var nonce = RandomNumberGenerator.GetBytes(OnlineRules.NonceLength);
        onlineChallenges[(int)id] = nonce;
        OnlineApi.SendAuth((int)id, nonce);
    }

    private void CheckInvite(int id, byte[] data)
    {
        var api = OnlineApi;
        if (OnlineHost)
        {
            if (!onlineChallenges.Remove(id, out var nonce) ||
                !OnlineRules.ValidProof(onlineCode, nonce, data))
            {
                api.DisconnectPeer(id);
                return;
            }
            api.SendAuth(id, new byte[] { 1 });
        }
        else
        {
            if (id != 1) return;
            if (data.Length == OnlineRules.NonceLength)
            {
                api.SendAuth(1, OnlineRules.Proof(onlineCode, data));
                return;
            }
            // Wait for the acceptance packet. Otherwise a rejected guest
            // would send CompleteAuth after the host has removed that peer.
            if (data is not [1]) return;
        }
        api.CompleteAuth(id);
    }

    private void FailedInvite(long id)
    {
        onlineChallenges.Remove((int)id);
        if (!OnlineHost) OnlineLost("Could not verify the invite. Check the code and game version.");
    }
    private void FailedJoin() => OnlineLost("No response. Check the address, UDP port and available party slots.");
    private void LostHost() => OnlineLost("Host disconnected.");
    private void PartyTransportReady()
    {
        if (Online || onlinePeer == null) return;
        Online = true;
        Close();
        OnPartyStarted();
        if (Online) OpenParty();
    }
    private void PartyPeerJoined(long id)
    {
        if (OnlineHost && Online && id > 1) OnPartyConnected(id);
    }
    private void PartyPeerLeft(long id)
    {
        if (OnlineHost && Online && id > 1) OnPartyDisconnected(id);
    }

    // Disconnect signals can run inside a peer poll. Release it on the next
    // idle frame, unless this session was already cancelled or superseded.
    private void OnlineLost(string reason)
    {
        var failed = onlinePeer;
        Callable.From(() => {
            if (failed != null && onlinePeer == failed) OnlineFailure(reason);
        }).CallDeferred();
    }

    private void OnlineFailure(string reason)
    {
        LeaveOnline(reason);
        OnlineLobby(reason);
    }

    private void LeaveOnline(string reason)
    {
        bool started = Online;
        Online = OnlineHost = false;
        onlineLookup = null;
        if (onlinePeer is { } peer)
        {
            onlinePeer = null;
            var api = OnlineApi;
            api.PeerAuthenticating -= ChallengeGuest;
            api.PeerAuthenticationFailed -= FailedInvite;
            api.ConnectedToServer -= PartyTransportReady;
            api.PeerConnected -= PartyPeerJoined;
            api.PeerDisconnected -= PartyPeerLeft;
            api.ConnectionFailed -= FailedJoin;
            api.ServerDisconnected -= LostHost;
            peer.Close();
            api.MultiplayerPeer = new OfflineMultiplayerPeer();
            api.AuthCallback = savedAuth;
            api.AuthTimeout = savedTimeout;
            api.ServerRelay = savedRelay;
            peer.Dispose();
        }
        onlineCode = "";
        onlineChallenges.Clear();
        Close();
        if (started) OnPartyEnded();
        Notify(reason);
    }

    private void TickOnline(float dt)
    {
        if (!OnlineBusy) return;
        onlineWait += dt;
        if (onlineWait > 15)
        {
            OnlineFailure("Connection timed out. Check that the host is reachable on the selected UDP port.");
            return;
        }
        if (onlineLookup is not { IsCompleted:true } lookup) return;
        onlineLookup = null;
        if (lookup.IsCompletedSuccessfully && lookup.Result.FirstOrDefault(OnlineRules.ValidAddress) is {} ip)
            ConnectOnline(ip);
        else
        {
            _ = lookup.Exception;
            OnlineFailure("Could not resolve this host. Try its IPv4 address.");
        }
    }
}
