using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    void OpenMaskMemoryLedger()
    {
        if(duel||Form!=5||!j.ResurreccionUnlocked)return;
        bool busy=MaskInCombat;
        int memories=System.Numerics.BitOperations.PopCount((uint)j.Memories);
        int signatures=j.ArrancarQuestCount;
        bool accepted=j.ArrancarQuestStarted||j.SegundaEtapa;
        var list=LedgerShell("MaskMemoryLedger","Arrancar   /   The three beasts",
            "M   /   Your broken mask remembers three beasts. Memory and signature proofs require live core hits during the first Resurrección (V), not Segunda Etapa.",out var surface);
        if(busy)LedgerText(list,"Wait for release and combat to end before changing your aspect.",15,"f4c574");
        var overview=LedgerCard(list,"VELA’S CARVING   /   TWO NAMES IN BONE","f4c574",Motif.Bone,"MaskCarvingOverview");
        LedgerText(overview,$"Mask memories   {memories}/3   ·   Any aspect",18,"fff4df").Name="MaskMemoriesCount";
        LedgerProgress(overview,"MaskMemoriesProgress",memories,3,new Color("89dfd4"));
        LedgerText(overview,memories==3
            ?"Gran Rey Cero restored during V (when Cero is learned at Lv 6)."
            :"Restore three memories to empower Cero during V at Lv 6.",15,"b9c9dc");
        LedgerText(overview,$"Commission signatures   {signatures}/3   ·   Guardians   {j.Cleared}/3",18,"fff4df").Name="MaskSignaturesCount";
        LedgerProgress(overview,"MaskSignaturesProgress",signatures,3,new Color("f4c574"));
        LedgerText(overview,j.SegundaEtapa?"Segunda Etapa earned · press V again during Resurrección.":
            !accepted?"Accept Vela’s separate commission before carving signatures. Memories earned earlier remain yours.":
            "Each signature needs its own matching equipped beast; all three signatures, all three memories and three guardians are required.",16,"d8e4ee")
            .Name="MaskCommissionStatus";
        LedgerText(overview,j.ArrancarQuestHint,17,"f4c574").Name="MaskNextAction";
        if(!j.OpeningActive&&!j.SegundaEtapa)
        {
            Button(overview,"J   /   "+j.ArrancarQuestTitle,ArrancarQuest);
            overview.GetChild<Button>(-1).Name="MaskCommissionButton";
        }
        if(j.ActiveSchool is {} school)
            LedgerText(list,$"V uses your equipped {school.Title} school: {school.Stat} · {j.TechniqueFor(12,false).Name}. Aspect hit effects below still apply. Origin-only release previews apply without a school.",16,"89dfd4").Name="MaskReleaseContext";
        else LedgerText(list,"Your aspect determines the origin-path release stat and finale. A school equipped in G replaces those, not the aspect hit effects.",16,"89dfd4").Name="MaskReleaseContext";
        LedgerText(list,"During V, Bala pierces and incoming damage drops by a third.",16,"d8e4ee");
        var grid=LedgerColumns(list,surface);grid.Name="MaskBeastGrid";
        foreach(var aspect in Enum.GetValues<ArrancarAspect>())
        {
            string id=aspect.ToString();
            bool chosen=j.Aspect==aspect;
            string name=Journey.AspectName(aspect),color=chosen?"f4c574":"89dfd4";
            var card=LedgerCard(grid,chosen?"SELECTED BEAST":"AVAILABLE BEAST",color,
                aspect switch{ArrancarAspect.Halcon=>Motif.Wing,ArrancarAspect.Escorpion=>Motif.Needle,_=>Motif.Bone},"MaskBeast"+id);
            LedgerText(card,name,22,"fff4df");
            var memory=aspect switch{ArrancarAspect.Halcon=>Journey.Memory.Sky,ArrancarAspect.Escorpion=>Journey.Memory.Sting,_=>Journey.Memory.Horn};
            bool remembered=(j.Memories&memory)!=0,signed=j.HasArrancarSignature(aspect);
            LedgerText(card,"MEMORY   ·   "+(remembered?"Restored":"Not restored"),16,remembered?"89dfd4":"b9c9dc").Name="MaskMemory"+id;
            LedgerText(card,"SIGNATURE   ·   "+(signed?"Carved":!accepted?"Accept commission first":"Not carved"),16,signed?"f4c574":"b9c9dc").Name="MaskSignature"+id;
            int art=aspect switch{ArrancarAspect.Escorpion=>1,ArrancarAspect.Toro=>2,_=>0};
            string key=art>0?j.KeyForArt(art):"Space + LMB";
            bool unbound=art>0&&key=="Equip via F1";
            LedgerText(card,(unbound?"Not on hotbar":key)+"   ·   "+
                (art>0?"Land "+j.Skill(art):"Land an air sword hit")+" during first V",16,"fff4df").Name="MaskAction"+id;
            if(!signed)
                LedgerText(card,!accepted?"This hit can restore a memory now; signatures only after acceptance.":
                    chosen?"Your current aspect qualifies for this signature.":"Equip "+name+" before releasing to carve this signature.",15,"b9c9dc");
            LedgerText(card,Journey.AspectEffect(aspect,false),16,"d8e4ee");
            if(j.SegundaEtapa)LedgerText(card,"Second V · "+Journey.AspectEffect(aspect,true),16,"d8e4ee");
            LedgerText(card,"ORIGIN PATH ONLY",13,"b9c9dc");
            LedgerText(card,j.ReleasePreview((int)aspect),15,"b9c9dc").Name="MaskOriginPreview"+id;
            if(j.SegundaEtapa)LedgerText(card,j.ReleasePreview((int)aspect+3),15,"b9c9dc");
            if(unbound)
            {
                Button(card,$"{(busy?"View":"Bind")} {j.Skill(art)}   /   F1",()=>OpenSkills(false,art));
                card.GetChild<Button>(-1).Name="MaskBind"+id;
            }
            card.AddChild(new Control{SizeFlagsVertical=Control.SizeFlags.ExpandFill});
            // Preserve the exact native campaign interaction labels.
            Button(card,name+(chosen?"   ·   Selected":"   ·   Equip"),()=>{
                if(MaskInCombat||!j.EquipAspect(aspect))return;
                Close();
                spirit.Burst();
                audio.Play(AnimeSfxKind.KidoChime);
                Progress("Next release   ·   "+j.ArrancarTitle);
            });
            var option=card.GetChild<Button>(-1);option.Name="MaskEquip"+id;
            option.Disabled=chosen||busy;
        }
        Button(list,"Return",Close);
    }
}
