using System.Text.Json.Serialization;

namespace Adventure;

public sealed partial class Journey
{
    [JsonInclude] private int WindChime { get; set; }
    internal int ChimeStep => WindChime is >=0 and <=3 ? WindChime : 0;
    internal string CarryChime(int site)
    {
        if(Route==0 || Realm!=0 || site!=ChimeStep || site is <0 or >2)return "";
        WindChime=site+1;
        return site switch{
            0=>"Paper strip found   ·   Take the west stairs at Karakura High",
            1=>"Wind chime repaired   ·   Follow the river east",
            _=>Reward(30,12,"A breeze from home   ·   +12 coins")
        };
    }
}
