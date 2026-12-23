using System.Text.Json.Serialization;
using System.Numerics;

namespace Adventure;

// Stable IDs by realm, independent of the streamed terrain's generation order.
internal sealed record ChronicleSite(int Id,string Name,Vector3 Anchor,Vector3 Axis,
    string Clue,string Memory,string Closure,string[] Choices,int Correct)
{
    internal int Realm=>Id/3;
    internal Vector3 Trace=>Anchor+Axis*22;
    internal Vector3 Rest=>Anchor-Axis*22;
    internal Vector3 Point(int stage)=>stage==0?Anchor:stage==1?Trace:Rest;
}

internal static class SpiritChronicle
{
    internal static readonly ChronicleSite[] All=[
        new(0,"The absent umbrella",new(-384,0,-128),Vector3.UnitZ,
            "The umbrella stand holds a blue umbrella. A note says the owner always shared it with the neighbor's daughter. The handle has a paper crane tied around it.",
            "The girl returned the umbrella every morning except the last. Her father is waiting beside the old crossing, not at the station. She remembers the crane, not the rain.",
            "The umbrella opens without a hand. A second shadow walks under it, and both disappear down the lane.",
            ["Return the paper crane","Ring the station bell","Leave the umbrella closed"],0),
        new(1,"The silent workshop",new(384,0,-128),Vector3.UnitZ,
            "A shift whistle is scratched onto a brass tag. The night mechanic marked every completed repair with three vertical lines.",
            "The last engine did not fail. His apprentice finished the work after dawn and left three marks on the repaired part. He never got to show his teacher.",
            "The whistle gives one warm note. Two workers salute each other in the reflection of a dark window.",
            ["Call another shift","Show the completed repair","Hide the brass tag"],1),
        new(2,"The empty lunchbox",new(-128,0,384),Vector3.UnitZ,
            "A child's lunchbox has two compartments. Inside the clean one is a note: 'For you tomorrow, if you forget again.'",
            "A friend has been leaving food for a missing classmate every day. The missing child wants the friend to eat, instead of waiting.",
            "Two tiny hands draw a circle on the lid, then the lunchbox closes. An ordinary morning begins.",
            ["Keep both portions forever","Call the missing child to school","Give the saved portion to the friend"],2),
        new(3,"The Rukongai lantern",new(-384,0,0),Vector3.UnitZ,
            "The lantern keeper's tally lists seven strangers. The eighth entry is blank except for a charcoal arrow pointing toward the western road.",
            "A traveler feared giving his name. The keeper recognized him by an old torn sleeve and offered him a seat, not a ledger entry.",
            "A new flame lights without a name beside it. No one on the road has to walk alone.",
            ["Leave a lantern without a name","Write a false name in the tally","Extinguish the last flame"],0),
        new(4,"The bamboo seal",new(384,0,0),Vector3.UnitZ,
            "A delivery slip carries two marks: a bamboo leaf and a closed circle. One is drawn over the other.",
            "The second mark was made by the recipient, not the courier. The closed circle means the parcel arrived safely; the bamboo leaf belongs to its sender.",
            "A black butterfly folds its wings at the mark, then rises toward the walls with its message.",
            ["Erase both marks","Keep the recipient's closed circle","Stamp a third seal over them"],1),
        new(5,"The unclaimed sword cloth",new(0,0,-384),Vector3.UnitZ,
            "An old sword wrapping is clean except for a red seam. A recruit had wrapped his blade before leaving for the north road.",
            "His squad carried him home. He had asked them to leave his blade wrapped until he could thank the one who taught him, rather than display it as a trophy.",
            "A folded cloth rests under a white lantern. Someone whispers the teacher's name; the wind carries an answer.",
            ["Hang the blade as a trophy","Burn the cloth","Return the blade still wrapped"],2),
        new(6,"The moon fragment",new(-384,0,128),Vector3.UnitZ,
            "A shard of white mask rests on the sand beside a deep groove. A smaller groove curves away from it toward shelter.",
            "The larger Hollow shielded the smaller one from the storm. The shard fell while it pushed the cub away from the wind, not during a fight.",
            "The shard settles beneath a crescent of blue light. Small tracks cross the sand toward shelter.",
            ["Mark the sheltered trail","Follow the strongest pressure","Scatter the mask shard"],0),
        new(7,"The pale bell",new(384,0,128),Vector3.UnitZ,
            "A buried bell carries three notches. Two were cut together and a third sits far away from them.",
            "Two companions called at the same time. The last call is a reply from someone who was still listening beyond the dunes.",
            "A distant tone answers the bell. The wind carries a voice instead of swallowing it.",
            ["Strike all three together","Wait for the answering note","Mute the distant voice"],1),
        new(8,"The water beneath bone",new(0,0,384),Vector3.UnitX,
            "Someone carved a small bowl into a rib bone. Its edge points away from the strongest wind. There is no water in it.",
            "The scout left a bowl for the return journey. A faint reflection gleams behind the bone, where the wind cannot reach.",
            "A drop holds the false sky in miniature. The wind goes quiet around the remembered refuge.",
            ["Break the bowl","Face the bowl toward the storm","Shelter the bowl behind the bone"],2)
    ];
    internal static IEnumerable<ChronicleSite> For(int realm)=>All.Where(x=>x.Realm==realm);
    internal static ChronicleSite? Find(int id)=>id is >=0 and <9?All[id]:null;
}

public sealed partial class Journey
{
    // 2 bits per site: 0 investigate, 1 sense, 2 resolve, 3 restored.
    // Old saves default to zero; no migration or new character necessary.
    [JsonInclude] private int ChronicleBits { get; set; }
    internal int ChronicleStage(int id)=>id is >=0 and <9?(ChronicleBits>>(id*2))&3:0;
    internal int ChronicleCount(int realm)=>SpiritChronicle.For(realm).Count(x=>ChronicleStage(x.Id)==3);
    internal int ChronicleTotal=>SpiritChronicle.All.Count(x=>ChronicleStage(x.Id)==3);
    internal bool ChronicleOpen=>Route>0&&Awakened&&!OpeningActive;
    internal bool ChroniclePathOpen(int id)=>ChronicleOpen&&SpiritChronicle.Find(id) is {} site&&site.Realm==Realm&&ChronicleStage(id)==3;
    internal bool AdvanceChronicle(int id,int expected)
    {
        if(!ChronicleOpen||SpiritChronicle.Find(id) is not {} site||site.Realm!=Realm||
            expected is <0 or >1||ChronicleStage(id)!=expected)return false;
        ChronicleBits=(ChronicleBits&~(3<<(id*2)))|((expected+1)<<(id*2));
        return true;
    }
    internal string ResolveChronicle(int id,int answer)
    {
        if(!ChronicleOpen||SpiritChronicle.Find(id) is not {} site||site.Realm!=Realm||
            ChronicleStage(id)!=2||answer!=site.Correct)return "";
        ChronicleBits|=3<<(id*2);
        bool complete=ChronicleCount(Realm)==3;
        return Reward(complete?53:18,complete?23:8,site.Name+
            (complete?" · Region chronicle complete · +23 coins":" · Refuge restored · +8 coins"));
    }
}
