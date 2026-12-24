using Godot;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using FileAccess=Godot.FileAccess;

namespace Adventure;

// Existing native v109 PCM only: a per-bed optimization, not an alternate
// sound. A Linux x64 opt-in under the verified toolchain. No Windows/macOS
// or unvalidated default behavior changes. No new persistent PCM cache.
internal static class RealmAtmosphereBank
{
    internal const string Path="res://audio/realm-atmosphere-v1.dat";
    internal const string Flag="--realm-atmosphere-bank";
    internal const int HeaderSize=32,BedSize=1152000,BedCount=7,Size=HeaderSize+BedSize*BedCount;
    internal const string BankSha256="2E1F4C7007FA02E75EA02D21EDE277336266BB90F5D080FE785A76548FCBF583";
    internal const string OriginalSourceSha256="2420107109274c0514ce2e55867ed7a3a52115e65db4ff124504778c35f50b23";
    static readonly byte[] Header=[73,78,75,65,77,66,48,49,1,0,0,0,192,93,0,0,2,0,0,0,16,0,0,0,0,101,4,0,7,0,0,0];
    static readonly string[] Hashes=[
        "422BDF81BC2E0CAC153C7049D98277E1D9B21B7B24D0AF7DF4FFBA9FF5162EE5", // TownAir
        "A06E60C425787B98BA3596519E7FDCFCF2EAEE6E72FFBC2937E52DFF2C96DF7F", // TownNight
        "04DF9D5FAF672872BF7B4436EE80261897D134834CFA7F9824DF8E3D92E1FCC3", // TownRain
        "C50FEB303A96B8B5EC1790D7C92010A9E81D93E6411A966E01A2845C819FA551", // CourtAir
        "B9D9478F2AA966CCA4D203D6D384DDD0455007127E11C49220F89017CF25D648", // CourtSilk
        "10B23EFE4EC353B64391CFC502B4CA0813E6D4BCE7F86C887B54138EB7E0D0D0", // DuneAir
        "52F47F26A8944A983B6F9538A36AB63BF2826CFD230B660855A4BE8AAE8EF3C6"  // DuneHollow
    ];
    internal static readonly bool Eligible=OperatingSystem.IsLinux()&&RuntimeInformation.ProcessArchitecture==Architecture.X64&&
        System.Environment.Version==new Version(10,0,16)&&Engine.GetVersionInfo()["string"].AsString()=="4.8-stable (official)";
    internal static readonly bool Enabled=Eligible&&OS.GetCmdlineUserArgs().Contains(Flag);
    // Diagnostics change only on the existing unique cache miss, never per
    // audio frame. A rejected slot falls through to existing native RenderBed.
    internal static int ReadAttempts{get;private set;}
    internal static int ReadHits{get;private set;}
    internal static string ExpectedHash(RealmAtmosphereSynth.Bed bed)=>Hashes[(int)bed];

    internal static byte[]? TryRead(RealmAtmosphereSynth.Bed bed)
    {
        if(!Enabled)return null;
        int index=(int)bed;
        if(index<0||index>=BedCount)return null;
        ReadAttempts++;
        // FileAccess resolves both loose res:// and Godot-mounted PCK data.
        // Header and length check precede a seek to one exact fixed slot.
        // No GetFileAsBytes, full-bank read, background task or extra copy/cache.
        try
        {
            using var file=FileAccess.Open(Path,FileAccess.ModeFlags.Read);
            if(file==null||file.GetLength()!=Size)return null;
            var header=file.GetBuffer(HeaderSize);
            if(!header.AsSpan().SequenceEqual(Header))return null;
            ulong offset=(ulong)(HeaderSize+index*BedSize);
            file.Seek(offset);
            if(file.GetPosition()!=offset)return null;
            byte[] pcm=file.GetBuffer(BedSize);
            if(pcm.Length!=BedSize||file.GetPosition()!=offset+BedSize||
                Convert.ToHexString(SHA256.HashData(pcm))!=Hashes[index])return null;
            ReadHits++;
            return pcm;
        }
        catch(System.IO.IOException){return null;}
    }
}
