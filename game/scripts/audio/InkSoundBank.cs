using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BleachRpg.GodotGame.Audio;

/// <summary>Versioned PCM serialization. V2 is retained as an immutable
/// historical A/B reference; production loads exactly one V3 bank.</summary>
internal static class InkSoundBank
{
    internal const int Version=2;
    internal const int CinematicVersion=3;
    const int Magic=0x4B4E4942;
    internal const int MaxBankBytes=64*1024*1024;
    internal const int MaxClipBytes=InkSoundSynth.SampleRate*2*2;
    internal readonly record struct Key(InkSoundSynth.Voice Voice,bool Peak,bool Release,bool Finisher,int HollowBand);

    internal static List<Key> ExpectedKeys()
    {
        var keys=new List<Key>();
        foreach(InkSoundSynth.Voice voice in Enum.GetValues<InkSoundSynth.Voice>())
        {
            // This exact key order and PCM are frozen for old recordings.
            if(InkSoundSynth.IsStepVariant(voice)||InkSoundSynth.IsCinematicBasic(voice))continue;
            if((int)voice<=(int)InkSoundSynth.Voice.Portal)
            {
                keys.Add(new(voice,false,false,false,0));
                continue;
            }
            bool hollow=(int)voice>=(int)InkSoundSynth.Voice.HollowClaw &&
                        (int)voice<=(int)InkSoundSynth.Voice.HollowPull;
            foreach(int band in hollow?new[]{0,3,5}:new[]{0})
                for(int n=0;n<6;n++)
                    keys.Add(new(voice,(n&1)!=0,n/2==2,n/2==1,band));
        }
        return keys;
    }

    internal static List<Key> ExpectedCinematicKeys()
    {
        var keys=ExpectedKeys();
        foreach(var voice in Enum.GetValues<InkSoundSynth.Voice>())
            if(InkSoundSynth.IsStepVariant(voice)||InkSoundSynth.IsCinematicBasic(voice))
                keys.Add(new(voice,false,false,false,0));
        return keys;
    }

    internal static void Write(Stream output)=>WriteVersion(output,false);
    internal static void WriteCinematic(Stream output)=>WriteVersion(output,true);

    static void WriteVersion(Stream output,bool cinematic)
    {
        var keys=cinematic?ExpectedCinematicKeys():ExpectedKeys();
        using var w=new BinaryWriter(output,Encoding.UTF8,leaveOpen:true);
        w.Write(Magic);
        w.Write(cinematic?CinematicVersion:Version);
        w.Write(InkSoundSynth.SampleRate);
        w.Write(keys.Count);
        foreach(var key in keys)
        {
            var clip=cinematic?InkCinematicSynth.Render(key.Voice,key.Peak,key.Release,key.Finisher,key.HollowBand):
                InkSoundSynth.Render(key.Voice,key.Peak,key.Release,key.Finisher,key.HollowBand);
            if(clip.Pcm.Length<=0 || clip.Pcm.Length>MaxClipBytes || (clip.Pcm.Length&1)!=0)
                throw new InvalidDataException($"Invalid clip length for {key}");
            w.Write((int)key.Voice);
            w.Write((byte)((key.Peak?1:0)|(key.Release?2:0)|(key.Finisher?4:0)));
            w.Write((byte)key.HollowBand);
            w.Write(clip.Pcm.Length);w.Write(clip.Pcm);
        }
    }

    internal static bool TryRead(Stream input,out Dictionary<Key,byte[]> bank)=>ReadVersion(input,false,out bank);
    internal static bool TryReadCinematic(Stream input,out Dictionary<Key,byte[]> bank)=>ReadVersion(input,true,out bank);

    static bool ReadVersion(Stream input,bool cinematic,out Dictionary<Key,byte[]> bank)
    {
        bank=new();
        if(!input.CanRead||!input.CanSeek||input.Length<16||input.Length>MaxBankBytes)return false;
        try
        {
            using var r=new BinaryReader(input,Encoding.UTF8,leaveOpen:true);
            if(r.ReadInt32()!=Magic||r.ReadInt32()!=(cinematic?CinematicVersion:Version)||r.ReadInt32()!=InkSoundSynth.SampleRate)
                return false;
            var expected=new HashSet<Key>(cinematic?ExpectedCinematicKeys():ExpectedKeys());
            int count=r.ReadInt32();
            if(count!=expected.Count)return false;
            var loaded=new Dictionary<Key,byte[]>(count);
            for(int i=0;i<count;i++)
            {
                var voice=(InkSoundSynth.Voice)r.ReadInt32();
                byte flags=r.ReadByte(),band=r.ReadByte();
                if((flags&~7)!=0)return false;
                var key=new Key(voice,(flags&1)!=0,(flags&2)!=0,(flags&4)!=0,band);
                int length=r.ReadInt32();
                if(!expected.Remove(key)||length<=0||length>MaxClipBytes||(length&1)!=0||
                    length>input.Length-input.Position)return false;
                byte[] data=r.ReadBytes(length);
                if(data.Length!=length)return false;
                if(data[0]!=0||data[1]!=0||data[^2]!=0||data[^1]!=0)return false;
                loaded.Add(key,data);
            }
            if(expected.Count!=0||input.Position!=input.Length)return false;
            bank=loaded;
            return true;
        }
        catch(IOException){return false;}
        catch(ArgumentException){return false;}
    }
}
