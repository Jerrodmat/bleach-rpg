using System;
using System.Text.Json.Serialization;

namespace Adventure;

public enum ArrancarAspect { Halcon, Escorpion, Toro }

public sealed partial class Journey
{
    [Flags] public enum Memory { None=0, Sky=1, Sting=2, Horn=4 }

    [JsonInclude] private ArrancarAspect Beast { get; set; }
    [JsonInclude] private Memory Remembered { get; set; }

    public ArrancarAspect Aspect => ResurreccionUnlocked && Enum.IsDefined(Beast) ? Beast : ArrancarAspect.Halcon;
    public Memory Memories => ResurreccionUnlocked && (int)Remembered is >=0 and <=7 ? Remembered : Memory.None;

    public static string AspectName(ArrancarAspect aspect) => aspect switch
    {
        ArrancarAspect.Halcon => "Halcón",
        ArrancarAspect.Escorpion => "Escorpión",
        ArrancarAspect.Toro => "Toro",
        _ => ""
    };

    public static string AspectEffect(ArrancarAspect aspect,bool evolved) => aspect switch
    {
        ArrancarAspect.Halcon => evolved ? "Air strikes deal +45% and refresh Sonído." :
            "Air strikes deal +30%. Air finishers refresh Sonído.",
        ArrancarAspect.Escorpion => evolved ? "Bala marks for 4 s. A sword hit consumes the mark for +80% damage and 15 HP." :
            "Bala marks for 4 s. A sword hit consumes the mark for +60% damage and 8 HP.",
        ArrancarAspect.Toro => evolved ? "Crescent gives a 3 s ward. Sword hits during any ward deal +40%." :
            "Crescent gives a 2 s ward. Sword hits during any ward deal +25%.",
        _ => ""
    };

    public string ArrancarTitle => "Resurrección · " + AspectName(Aspect);
    public string ArrancarDescription => ArrancarTitle + " — " + AspectEffect(Aspect,false) +
        (SegundaEtapa ? "\nV again   ·   Segunda Etapa   /   "+AspectEffect(Aspect,true) : "");

    public bool EquipAspect(ArrancarAspect aspect)
    {
        if (!ResurreccionUnlocked || !Enum.IsDefined(aspect)) return false;
        Beast=aspect;
        return true;
    }

    public Memory RecallAspect(int slot,bool air)
    {
        if (!ResurreccionUnlocked) return Memory.None;
        var mark = slot switch { 0 when air => Memory.Sky, 1 => Memory.Sting, 2 => Memory.Horn, _ => Memory.None };
        if ((Memories & mark)!=0 || mark==Memory.None) return Memory.None;
        Remembered=Memories|mark;
        return mark;
    }

    public readonly record struct AspectHit(int Damage, bool Refresh, int Heal, float Ward, bool Mark);
    public AspectHit AspectStrike(int power,int slot,bool air,bool finisher,bool marked,bool guarded,bool segunda=false)
    {
        AspectHit plain=new(power,false,0,0,false);
        if (!ResurreccionUnlocked) return plain;
        bool evolved=segunda && SegundaEtapa;
        int Raise(int percent) => power + (power*percent+50)/100;
        return Aspect switch
        {
            ArrancarAspect.Halcon when slot==0 && air =>
                plain with { Damage=Raise(evolved?45:30), Refresh=finisher || evolved },
            ArrancarAspect.Escorpion when slot==1 => plain with { Mark=true },
            ArrancarAspect.Escorpion when slot==0 && marked =>
                plain with { Damage=Raise(evolved?80:60), Heal=evolved?15:8 },
            ArrancarAspect.Toro when slot==2 => plain with { Ward=evolved?3:2 },
            ArrancarAspect.Toro when slot==0 && guarded => plain with { Damage=Raise(evolved?40:25) },
            _ => plain
        };
    }
}
