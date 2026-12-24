using Godot;
using System.IO;
using System.Security.Cryptography;
using FileAccess=Godot.FileAccess;

namespace Adventure;

// Fresh native process for each chosen real res:// bank state. Tests exercise
// the same production loader and original actual world audio route, not a
// simulated parser or a test-only mutable cache/path. Never modifies assets.
public partial class RealmAtmosphereBankCheck:Node3D
{
    static readonly string[][] Labels={new[]{"TownAir","TownNight","TownRain"},new[]{"CourtAir","CourtSilk"},new[]{"DuneAir","DuneHollow"}};
    static void Need(bool ok,string why){if(!ok)throw new InvalidOperationException("PIPE09 bank: "+why);}
    static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes));
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/realm-atmosphere-bank-test"));
        string user=Path.GetFullPath(ProjectSettings.GlobalizePath("user://"));
        if(DisplayServer.GetName()!="headless"||!user.StartsWith(sandbox+Path.DirectorySeparatorChar,
            OperatingSystem.IsWindows()?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal))
        {GD.PushError("Use isolated headless realm-atmosphere-bank-test profile.");GetTree().Quit(1);return;}
        Callable.From(()=>{_=Run();}).CallDeferred();
    }
    async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    async Task Retire(WorldArt w)
    {
        foreach(var p in w.FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>()){p.Stop();p.Stream=null;}
        foreach(var p in w.FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>()){p.Stop();p.Stream=null;}
        ulong since=Time.GetTicksMsec();int count=0;
        do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);count++;}
        while(count<4||Time.GetTicksMsec()-since<250);
        w.QueueFree();await Frames(6);Need(!GodotObject.IsInstanceValid(w),"world retired");
    }
    static bool ShouldHit(string mode,int bed)=>mode=="valid"||mode=="slot-corrupt"&&bed!=2;
    static void CheckActualFile(string mode)
    {
        if(mode=="missing") {Need(!FileAccess.FileExists(RealmAtmosphereBank.Path),"real missing resource fixture");return;}
        using var f=FileAccess.Open(RealmAtmosphereBank.Path,FileAccess.ModeFlags.Read);
        Need(f!=null,"real resource expected");
        if(mode=="truncated") {Need(f!.GetLength()==RealmAtmosphereBank.Size-1,"real one-byte truncation");return;}
        Need(f!.GetLength()==RealmAtmosphereBank.Size,"real original fixed resource size");
        byte[] header=f.GetBuffer(32);
        if(mode=="header") {Need(header[0]==(byte)'X',"real corrupted magic");return;}
        if(mode=="version") {Need(header[8]==9,"real corrupted version");return;}
        Need(header[0]==(byte)'I'&&header[8]==1,"real original header fixture");
        // Check corruption is confined to actual slot 2. All actual playing
        // PCM is independently checked later; no fake malformed parser input.
        if(mode=="slot-corrupt")
        {
            f.Seek(32+2*1152000);
            Need(Hash(f.GetBuffer(1152000))!=RealmAtmosphereBank.ExpectedHash(RealmAtmosphereSynth.Bed.TownRain),"real TownRain payload tampered");
        }
    }
    async Task Run()
    {
        try
        {
            string[] flags=OS.GetCmdlineUserArgs().Where(x=>x.StartsWith("bank-test=",StringComparison.Ordinal)).ToArray();
            Need(flags.Length==1,"one chosen bank fixture mode");string mode=flags[0]["bank-test=".Length..];
            Need(mode is "off" or "valid" or "missing" or "truncated" or "header" or "version" or "slot-corrupt" or "unsupported","known bank mode");
            bool requested=OS.GetCmdlineUserArgs().Contains(RealmAtmosphereBank.Flag),enabled=mode!="off"&&mode!="unsupported";
            Need(requested==(mode!="off")&&RealmAtmosphereBank.Eligible==(mode!="unsupported")&&RealmAtmosphereBank.Enabled==enabled,
                "actual native platform/flag admission; unsupported host must use source");
            Need(RealmAtmosphereSynth.CachedCount==0&&RealmAtmosphereBank.ReadAttempts==0&&RealmAtmosphereBank.ReadHits==0,
                "fresh process, no eager bank read or audio cache");
            CheckActualFile(mode);
            int expectedAttempts=0,expectedHits=0,index=0;
            foreach(var beds in Labels)
            {
                int realm=Array.IndexOf(Labels,beds);int before=RealmAtmosphereSynth.CachedCount;
                var oldIds=new Dictionary<string,ulong>();
                var perBed=new Dictionary<string,string>();
                for(int visit=0;visit<2;visit++)
                {
                    var w=new WorldArt();AddChild(w);w.Build(realm);await Frames(3);
                    Node owner=realm==0?w.GetChildren().OfType<TownAmbience>().Single():w.GetChildren().OfType<SpiritAmbience>().Single();
                    var players=owner.GetChildren().OfType<AudioStreamPlayer>().ToArray();
                    var spatial=owner.GetChildren().OfType<AudioStreamPlayer3D>().ToArray();
                    Need(players.Length==beds.Length&&spatial.Length==(realm==0?5:2)&&players.Select(x=>x.Name.ToString()).ToHashSet().SetEquals(beds),
                        "original native loop/spatial voices and names unchanged");
                    foreach(string name in beds)
                    {
                        var p=players.Single(x=>x.Name.ToString()==name);var bed=Enum.Parse<RealmAtmosphereSynth.Bed>(name);
                        Need(p.Stream is AudioStreamWav&&p.Playing&&Mathf.IsEqualApprox(p.PitchScale,1)&&p.Bus=="Master","original native player route "+name);
                        var wave=(AudioStreamWav)p.Stream!;var data=wave.Data;
                        Need(wave.Format==AudioStreamWav.FormatEnum.Format16Bits&&wave.Stereo&&wave.MixRate==24000&&
                            wave.LoopMode==AudioStreamWav.LoopModeEnum.Forward&&wave.LoopBegin==0&&wave.LoopEnd==288000&&data.Length==1152000&&
                            Math.Abs(wave.GetLength()-12)<.05,"original native loop metadata "+name);
                        string sha=Hash(data);
                        if(visit==0)
                        {
                            Need((int)bed==index++,"original enum/physical slot order");
                            Need(data.SequenceEqual(RealmAtmosphereSynth.RenderBed(bed)),"exact original native source/playing PCM "+name);
                            if(mode!="unsupported")Need(sha==RealmAtmosphereBank.ExpectedHash(bed),"exact old Linux pinned PCM "+name);
                            if(enabled)expectedAttempts++;
                            if(ShouldHit(mode,(int)bed))expectedHits++;
                            oldIds[name]=wave.GetInstanceId();perBed[name]=sha;
                        }
                        else Need(wave.GetInstanceId()!=oldIds[name]&&sha==perBed[name],"new scene-local stream; unchanged cached bytes "+name);
                    }
                    Need(RealmAtmosphereSynth.CachedCount==before+beds.Length&&RealmAtmosphereBank.ReadAttempts==expectedAttempts&&RealmAtmosphereBank.ReadHits==expectedHits,
                        "only actual requested cold slots read; warm no I/O or fallback; unrelated valid slot survives corruption");
                    GD.Print($"PIPE09 {mode} realm={realm} visit={visit} cache={RealmAtmosphereSynth.CachedCount} attempts={expectedAttempts} hits={expectedHits}");
                    await Retire(w);
                }
            }
            Need(index==7&&RealmAtmosphereSynth.CachedCount==7,"all actual original beds");
            GD.Print($"PIPE09 BANK PASS {mode}, seven original native PCM, attempts={expectedAttempts}, hits={expectedHits}; six actual WorldArt.Build; original routing/loop/source parity");
            GetTree().Quit(0);
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
