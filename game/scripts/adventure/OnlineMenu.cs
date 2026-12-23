using Godot;
using System.Net;

namespace Adventure;

public partial class Expedition
{
    private void OpenOnline()
    {
        if (duel) return;
        if (Online) { OpenParty(); return; }
        if (OnlineBusy) { ShowJoining(); return; }
        if (RaidActive || WarActive || ContractActive) { BattleInProgress(); return; }
        if (j.Route == 0)
        {
            var list = Menu("Online co-op", "Choose a journey before joining a party.");
            Button(list, "Choose an origin", OpenJourneys);
            Button(list, "Back", Close);
            return;
        }
        OnlineLobby();
    }

    private void OnlineLobby(string error = "")
    {
        var list = Menu("Online co-op   /   Four players",
            $"Meet in {j.RealmName} using the same game version. Share an address and invite code with friends you trust. Internet play needs a reachable host. Game traffic is unencrypted.");
        if (error.Length > 0)
            list.AddChild(new Label { Text=error, Modulate=new Color("ffb698"),
                AutowrapMode=TextServer.AutowrapMode.WordSmart });
        LineEdit Field(string title, string placeholder, string value, int max)
        {
            list.AddChild(new Label { Text=title, Modulate=cyan });
            var field = new LineEdit { Text=value, PlaceholderText=placeholder,
                MaxLength=max, CustomMinimumSize=new Vector2(0,40) };
            list.AddChild(field);
            return field;
        }
        var remote = Field("Friend’s IPv4 address or DNS name   /   Default UDP 7788",
            "example.net:7788", onlineAddress, 259);
        var pin = Field("Six-digit invite code", "000000", "", 6);
        void Join() => StartOnline(false, remote.Text, pin.Text);
        remote.TextSubmitted += _ => pin.GrabFocus();
        pin.TextSubmitted += _ => Join();
        Button(list, "Join party", Join);
        list.AddChild(new HSeparator());
        var port = Field("Host a party   /   UDP port", "7788", onlinePort.ToString(), 5);
        Button(list, "Host party", () => StartOnline(true, port.Text));
        Button(list, "Return to adventure", Close);
    }

    private void ShowJoining()
    {
        var list = Menu("Joining party", $"Connecting to {onlineAddress}…");
        Button(list, "Cancel", () => LeaveOnline("Connection canceled."));
    }

    private void OpenInvite()
    {
        if (!OnlineHost || !Online) return;
        var list = Menu("Invite a friend", $"Meet in {j.RealmName}. Your friend enters the address and code under Join party. This code expires when the party ends.");
        void Copy(string label, string value)
        {
            Button(list, label + "     /     " + value, () =>
            {
                DisplayServer.ClipboardSet(value);
                list.GetChild<Label>(-1).Text = label + " copied.";
            });
        }
        Copy("Copy invite code", onlineCode);
        list.AddChild(new Label { Text="Local network   /   Tap to copy", Modulate=cyan });
        bool found = false;
        foreach (string host in IP.GetLocalAddresses().Distinct())
        {
            if (!IPAddress.TryParse(host, out var ip) || !OnlineRules.ValidAddress(ip) ||
                IPAddress.IsLoopback(ip) || host.StartsWith("169.254.")) continue;
            Copy("Address", $"{host}:{onlinePort}");
            found = true;
        }
        if (!found) list.AddChild(new Label { Text="No local IPv4 address found." });
        list.AddChild(new Label { Text="Internet   /   Direct connection", Modulate=cyan });
        list.AddChild(new Label {
            Text=$"Share your reachable IPv4 address or DNS name followed by :{onlinePort}. The host network must allow inbound UDP on that port. There is no automatic port forwarding or relay.",
            AutowrapMode=TextServer.AutowrapMode.WordSmart });
        Button(list, "Back to party", OpenParty);
        list.AddChild(new Label { Text="", Modulate=cyan });
    }
}
