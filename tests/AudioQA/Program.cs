using System.Diagnostics;
using System.Security.Cryptography;
using BleachRpg.GodotGame.Audio;
using Voice=BleachRpg.GodotGame.Audio.InkSoundSynth.Voice;
if(args.Length==2 && args[0]=="--bake")
{
    string path=Path.GetFullPath(args[1]);
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    string temp=path+".tmp";
    try
    {
        using(var file=File.Create(temp))InkSoundBank.Write(file);
        using(var input=File.OpenRead(temp))
        {
            if(!InkSoundBank.TryRead(input,out var parsed) ||
               parsed.Count!=InkSoundBank.ExpectedKeys().Count)
                throw new InvalidDataException("PCM bank failed full re-read.");
            foreach(var entry in parsed)
            {
                var k=entry.Key;
                var expected=InkSoundSynth.Render(k.Voice,k.Peak,k.Release,k.Finisher,k.HollowBand).Pcm;
                if(!expected.AsSpan().SequenceEqual(entry.Value))throw new InvalidDataException($"Bank PCM mismatch for {k}");
            }
            Console.WriteLine($"BANK VERIFIED {parsed.Count} cues, {input.Length} bytes, exact PCM match.");
        }
        var bytes=File.ReadAllBytes(temp);
        static bool Parses(byte[] value){using var stream=new MemoryStream(value,false);return InkSoundBank.TryRead(stream,out _);}
        var corrupt=(byte[])bytes.Clone(); corrupt[0]^=0x80;
        if(Parses(corrupt)||Parses(bytes[..^1]))throw new InvalidDataException("Corrupt/truncated bank accepted.");
        var duplicate=(byte[])bytes.Clone();
        int next=26+BitConverter.ToInt32(bytes,22);
        Array.Copy(duplicate,16,duplicate,next,6);
        if(Parses(duplicate))throw new InvalidDataException("Duplicate bank key accepted.");
        Console.WriteLine("BANK REJECTION PASS corrupt header, truncation, duplicate key.");
        File.Move(temp,path,true);
        return 0;
    }
    finally {if(File.Exists(temp))File.Delete(temp);}
}

if(args.Length==2 && args[0]=="--movement-bank")
    return MovementCheck.Run(Path.GetFullPath(args[1]));
if(args.Length==2 && args[0] is "--bake-cinematic" or "--cinematic-bank")
    return CinematicCheck.Run(Path.GetFullPath(args[1]),args[0]=="--bake-cinematic");

var sw=Stopwatch.StartNew();
var seen=new HashSet<string>();
bool ok=true;
int tested=0;
float peakMin=1,peakMax=0,rmsMin=1,rmsMax=0,durationMin=10,durationMax=0;
var rows=new List<string>{"Voice,PeakForm,Mode,HollowStage,Seconds,Peak_dBFS,RMS_dBFS,MaxDelta,EndsAtZero,ClippedSamples"};
float Db(float x)=>20*MathF.Log10(MathF.Max(x,1e-9f));
void Wav(string name,byte[] data)
{
    using var fs=File.Create("samples/"+name+".wav");
    using var w=new BinaryWriter(fs);
    w.Write("RIFF"u8);w.Write(36+data.Length);w.Write("WAVEfmt "u8);w.Write(16);
    w.Write((short)1);w.Write((short)1);w.Write(InkSoundSynth.SampleRate);w.Write(InkSoundSynth.SampleRate*2);
    w.Write((short)2);w.Write((short)16);w.Write("data"u8);w.Write(data.Length);w.Write(data);
}
Directory.CreateDirectory("samples");
foreach(Voice voice in Enum.GetValues<Voice>())
{
    if(InkSoundSynth.IsCinematicBasic(voice))continue; // v2 reference
    bool generic=(int)voice<=(int)Voice.Portal || InkSoundSynth.IsStepVariant(voice);
    bool hollow=(int)voice>=(int)Voice.HollowClaw&&(int)voice<=(int)Voice.HollowPull;
    foreach(int band in hollow?new[]{0,3,5}:new[]{0})
    for(int n=0;n<(generic?1:6);n++)
    {
        bool peak=(n&1)!=0;
        int mode=n/2;
        var c=InkSoundSynth.Render(voice,peak,mode==2,mode==1,band);
        var hash=Convert.ToHexString(SHA256.HashData(c.Pcm));
        if(!seen.Add(hash)){Console.WriteLine("Unexpected duplicate: "+voice+n+band);ok=false;}
        int clipping=0,maxDelta=0;
        short last=0,first=0;
        for(int i=0;i<c.Pcm.Length;i+=2)
        {
            short x=(short)(c.Pcm[i]|c.Pcm[i+1]<<8);
            if(i==0)first=x;
            if(Math.Abs((int)x)>=32760)clipping++;
            if(i>0)maxDelta=Math.Max(maxDelta,Math.Abs(x-last));
            last=x;
        }
        bool ends=first==0&&last==0;
        if(c.Peak>.80f||c.Rms<.012f||clipping!=0||!ends||maxDelta>24000)
        {
            ok=false;Console.WriteLine($"FAIL {voice}/{n}/{band} {c.Peak:F3} {c.Rms:F3} clips={clipping} first={first} last={last} maxDelta={maxDelta}");
        }
        tested++;
        peakMin=Math.Min(peakMin,c.Peak);peakMax=Math.Max(peakMax,c.Peak);
        rmsMin=Math.Min(rmsMin,c.Rms);rmsMax=Math.Max(rmsMax,c.Rms);
        durationMin=Math.Min(durationMin,c.Duration);durationMax=Math.Max(durationMax,c.Duration);
        string name=$"{voice}_{(peak?"advanced":"base")}_{(mode==2?"release":mode==1?"finisher":"opener")}_h{band}";
        rows.Add($"{voice},{peak},{mode},{band},{c.Duration:F3},{Db(c.Peak):F2},{Db(c.Rms):F2},{maxDelta},{ends},{clipping}");
        if(generic||voice is Voice.Getsuga or Voice.IceDragon or Voice.Bone or Voice.ArrancarBeam or Voice.HollowMaw or Voice.QuincyArrow or Voice.FullbringFist)
            if(!hollow||band==3)Wav(name,c.Pcm);
    }
}
if(tested!=284 || InkSoundBank.ExpectedKeys().Count!=280)
{
    ok=false;Console.WriteLine($"Unexpected cue counts: render={tested}, bank={InkSoundBank.ExpectedKeys().Count}");
}
File.WriteAllLines("metrics.csv",rows);
Console.WriteLine($"INK SOUND PCM TEST {tested} unique clips duration={durationMin:F3}-{durationMax:F3}s peak_dBFS={Db(peakMin):F2}..{Db(peakMax):F2} rms_dBFS={Db(rmsMin):F2}..{Db(rmsMax):F2} elapsed={sw.Elapsed.TotalSeconds:F1}s ok={ok}");
return ok?0:1;
