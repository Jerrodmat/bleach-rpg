using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public float StingUntil;
        public Label3D? Sting;

        public void ClearSting()
        {
            StingUntil=0;
            if (GodotObject.IsInstanceValid(Sting)) Sting!.QueueFree();
            Sting=null;
        }
    }

    bool MaskInCombat => Released || foes.Exists(f=>f!=practice && f.Hp>0 && Engaged(f));

    void ArrancarQuest()
    {
        if(duel || Form!=5 || j.OpeningActive || j.SegundaEtapa)return;
        bool second=j.ResurreccionUnlocked;
        string reward=second ? "Segunda Etapa" : "Resurrección";
        string scene=(second,j.ArrancarQuestStarted,j.ArrancarQuestReady) switch
        {
            (false,false,_)=>"“The tooth you recovered fits the gap in your mask. There’s a second row of letters inside it. I need you to cut along those lines, first from a distance, then close enough to feel the edge bite.”",
            (false,true,false)=>"“Bala cuts the long stroke. Let your sword finish the short one. Listen for the voice beneath the enamel.”",
            (false,true,true)=>"“Hear the wings? That’s Halcón. Say the name and the mask will open. Keep the tooth. Someone inside is still holding on to it.”",
            (true,false,_)=>"“Two voices share this tooth. Give the other one room. Call each beast in turn and leave its mark where the voices part. When the last guardian falls, I can cut two names without breaking either one.”",
            (true,true,false)=>"“Follow the three scars. Wings for the cut in the sky. A sting for the tiny puncture. Horns for the wide curve. Every mark needs its own beast.”",
            _=>"“The Choir has gone quiet. Now the other voice can answer you. Two signatures, side by side. Call out once to free the beast and again to let both of you speak.”"
        };
        string instructions=j switch
        {
            { ArrancarQuestReady:true } when second => "Claim Segunda Etapa. Press V once for Resurrección, then V again to invoke the second release.",
            { ArrancarQuestReady:true } => "Claim Resurrección to fill your gauge. Press V to release. M lets you choose your aspect between fights.",
            { ArrancarNeedsGuardians:true } => "The three beasts have signed. Defeat the remaining guardians to finish the carving.",
            { ResurreccionUnlocked:true } => "Choose an aspect in M outside combat. Press V at full charge and strike a live foe. Change aspects between releases.",
            { OriginComplete:false } => "Finish the three-strike trial to accept the commission.",
            _ => "Land both hits on live foes in order. You may switch targets."
        };
        var list=Menu(j.ArrancarQuestTitle,"Vela   /   "+reward+"\n\n"+scene+"\n\n"+instructions+"\n\n"+j.ArrancarRequirements);
        if(!j.ArrancarQuestStarted && j.OriginComplete)
            Button(list,second?"Accept   ·   Let both voices speak":"Accept   ·   Trace the letters",()=>{
                if(!j.BeginArrancarQuest())return;
                Close();
                Progress(j.ArrancarQuestTitle+"   ·   "+j.ArrancarQuestHint);
            });
        else if(j.ArrancarQuestReady)
        {
            Button(list,MaskInCombat?"Leave combat and end release to claim":"Claim "+reward,()=>{
                if(MaskInCombat || !j.ClaimArrancarQuest())return;
                Close();
                release.Land(true,false,false,false);
                RefreshSkills();
                spirit.Burst();
                audio.Play(AnimeSfxKind.KidoChime);
                Progress(second ? "Segunda Etapa earned   ·   Press V again during Resurrección" :
                    "Resurrección earned   ·   V to release   /   M to change aspect");
                if(!second && !Online)FirstSchool();
            });
            list.GetChild<Godot.Button>(-1).Disabled=MaskInCombat;
        }
        else if(second)Button(list,"Choose an aspect   ·   M",OpenArrancar);
        Button(list,"Back to Journey",JourneyOverview);
    }

    void OpenArrancar()
    {
        if (duel || Form!=5) return;
        if(j.ResurreccionUnlocked){OpenMaskMemoryLedger();return;}
        bool fighting=MaskInCombat;
        string Mark(Journey.Memory id) => (j.Memories & id)!=0 ? "◆" : "◇";
        string trial = !j.ResurreccionUnlocked ? "J   /   Earn Resurrección before choosing an aspect." :
            fighting ? "Wait for combat and release to end before changing your aspect." :
            "Choose which beast answers your next release. Changes are free.";
        string progress = j.SegundaEtapa ? "All three memories restored   /   Both releases earned" :
            $"Memories during V     {Mark(Journey.Memory.Sky)}  Air strike     {Mark(Journey.Memory.Sting)}  Bala     {Mark(Journey.Memory.Horn)}  Crescent";
        var list=Menu("Arrancar   /   "+j.ArrancarTitle,
            "The name carved into the bell belonged to three beasts. Your broken mask remembers all of them.\n\n"+
            "During V, Bala pierces and damage taken drops by a third. Collect all three memories to turn Cero into Gran Rey Cero during V at level 6.\n"+trial+"\n\n"+j.ArrancarQuestHint);
        if(!j.OpeningActive && !j.SegundaEtapa)Button(list,"J   /   "+j.ArrancarQuestTitle,ArrancarQuest);
        foreach(var aspect in Enum.GetValues<ArrancarAspect>())
        {
            bool chosen=j.Aspect==aspect;
            Button(list,Journey.AspectName(aspect)+(chosen?"   ·   Selected":"   ·   Equip"),()=>{
                if(!j.EquipAspect(aspect))return;
                Close();
                spirit.Burst();
                audio.Play(AnimeSfxKind.KidoChime);
                Progress("Next release   ·   "+j.ArrancarTitle);
            });
            var option=list.GetChild<Godot.Button>(-1);
            option.Disabled=chosen||fighting||!j.ResurreccionUnlocked;
            option.AddThemeColorOverride("font_disabled_color",chosen?cyan:new Color("adbcd3"));
            string effect=Journey.AspectEffect(aspect,false)+"\n"+j.ReleasePreview((int)aspect);
            if(j.SegundaEtapa)effect+="\nSegunda Etapa   /   "+Journey.AspectEffect(aspect,true);
            list.AddChild(new Label { Text=effect,
                AutowrapMode=TextServer.AutowrapMode.WordSmart,Modulate=new Color("d3dfed") });
        }
        list.AddChild(new Label { Text=progress,AutowrapMode=TextServer.AutowrapMode.WordSmart,
            Modulate=new Color("ffda84") });
        Button(list,"Return",Close);
    }

    int ArrancarDamage(Foe foe,int slot,int power)
    {
        if (!Released || Form!=5 || foe==practice) return power;
        bool air=slot==0 && flow.Aerial && !flow.Countering;
        var hit=j.AspectStrike(power,slot,air,flow.Step==3,time<foe.StingUntil,ward>0,release.Segunda);
        if(hit.Refresh) dash=0;
        if(hit.Ward>0) ward=Mathf.Max(ward,hit.Ward);
        if(hit.Mark || hit.Heal>0 || foe.Hp<=hit.Damage) foe.ClearSting();
        if(hit.Mark && foe.Hp>hit.Damage)
        {
            foe.StingUntil=time+Mathf.Min(release.Remaining,4);
            Pulse(foe.A.Pos,1.4f,new Color("f974ac"));
            foe.Sting=Actor.Label(foe.A.Root,"◆",3.33f,new Color("f974ac"));
        }
        if (hit.Heal>0)
        {
            life=Mathf.Min(MaxLife,life+hit.Heal);
            Beam(foe.A.Pos,body.Position,new Color("ff70ae"));
        }
        return hit.Damage;
    }
}
