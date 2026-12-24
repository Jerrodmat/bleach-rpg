using Godot;
using System;

namespace Adventure;

internal sealed partial class SkillBook
{
    const int PerPage=12;
    Control? library;
    TechniqueDiscoveries? discoveries;
    internal void TrackDiscoveries(TechniqueDiscoveries state,bool inspectNew)
    {
        discoveries=state;
        int i=state.Next(j);
        if(inspectNew&&i>=0)Library(1,i);
    }

    internal void InspectPassive(Talent perk)=>Library(2,(int)perk);

    void BackToBar()
    {
        library?.Hide();
        library?.QueueFree();
        library=null;
        Refresh();
        Select(selected);
    }

    void Library(int tab,int? preview=null)
    {
        library?.Hide();
        library?.QueueFree();
        if(pairGuide!=null)pairGuide.Hide();
        library=new Control { Size=sheet.Size };
        sheet.AddChild(library);
        library.AddChild(new ColorRect{Color=Ink,Size=sheet.Size});
        library.AddChild(new ColorRect{Color=tint,Size=new(1120,3)});
        int[]? passives=tab==2?OathRole.VisiblePassives():null;
        int IdAt(int index)=>passives?[index]??index;
        int count=tab switch { 0=>j.Schools.Length+1,1=>j.Disciplines.Length,_=>passives!.Length };
        int active=tab switch { 0=>j.SchoolIndex+1,1=>j.DisciplineIndex,_=>(int)j.ActiveTalent };
        int pick=preview??(tab==0 && active==0 ? 1 : Math.Max(0,active));
        int position=passives==null?Math.Clamp(pick,0,count-1):Math.Max(0,Array.IndexOf(passives,pick));
        pick=IdAt(position);
        var role=tab==2?OathRole.For((Talent)pick):null;
        bool folio=tab==2&&TrainingFolioBook.IsFolio((Talent)pick);
        bool discovered=tab==1 && discoveries?.Review(j,pick)==true;
        var courier=tab==2?CourierMemory.For((Talent)pick):null;
        var courierAction=courier==null?CourierMemoryAction.None:j.CourierRoute(courier.Perk);
        bool trackCourier=courier!=null&&CourierMemory.CanTrack(courierAction);
        int page=position/PerPage;
        int pages=(count+PerPage-1)/PerPage;
        bool Available(int i)=>tab switch
        {
            0=>i==0 || j.CanStudy(j.Schools[i-1]),
            1=>j.Awakened && j.Disciplines[i].Learned(j),
            _=>j.HasTalent((Talent)i)
        };
        string NameAt(int i)=>tab switch
        {
            0=>i==0?"Origin path":j.Schools[i-1].Title,
            1=>j.Disciplines[i].Name,
            _=>Passive.Book[i].Name
        };
        Motif? IconAt(int i)=>tab switch
        {
            0 when i>0=>j.Schools[i-1].Motif,
            1=>j.Disciplines[i].Motif,
            _=>null
        };
        Copy($"{Journey.RouteName(j.Route).ToUpperInvariant()}    /    LV {j.Level}",34,17,310,22,14,Gold);
        Copy("Schools & perks",32,39,305,44,31,Paper,true);
        string[] labels=["Releases","Techniques","Passives"];
        for(int i=0;i<labels.Length;i++)
        {
            int n=i;
            var b=Add(labels[i],338+163*i,27,153,44,()=>Library(n));
            b.Name="SkillLibraryTab"+n;
            Highlight(b,tab==n,tint);
        }
        Add("Back to hotbar",902,27,184,44,BackToBar);
        Copy(tab switch{0=>"RELEASE SCHOOL",1=>"RACE TECHNIQUE",_=>"OPTIONAL PASSIVE"}+
            $"     /     {count} CHOICES",34,100,510,26,14,Gold);
        for(int i=page*PerPage;i<Math.Min(count,(page+1)*PerPage);i++)
        {
            int n=IdAt(i);
            bool open=Available(n);
            var b=Add("",34+268*(i%2),142+67*((i%PerPage)/2),257,58,()=>Library(tab,n));
            if(tab==2)b.Name="PassiveOption"+n;
            b.Draw+=()=>
            {
                Color accent=open?tint:Muted.Darkened(.32f);
                if(IconAt(n) is {} motif)SchoolGlyph.Draw(b,new(28,28),19,motif,accent);
                else b.DrawString(ThemeDB.FallbackFont,new(7,34),n==0?"—":$"{n:00}",HorizontalAlignment.Center,40,17,accent);
                int size=17;
                while(size>11 && ThemeDB.FallbackFont.GetStringSize(NameAt(n),fontSize:size).X>178)size--;
                b.DrawString(ThemeDB.FallbackFont,new(56,25),NameAt(n),HorizontalAlignment.Left,181,size,open?Paper:Muted);
                string tag=tab==0 && n>0 ? j.Schools[n-1].AdvancedTitle??j.Schools[n-1].Starter.Name :
                    tab==1 ? j.Disciplines[n].Source.Split(" · ")[0] : n==active?"Equipped":!open?"Locked":"Available";
                bool isNew=tab==1 && discoveries?.IsNew(j,n)==true;
                if(isNew)tag="NEW · "+tag;
                if(n==active || !open || isNew)
                    b.DrawCircle(new(241,18),4,n==active?Gold:isNew?tint:Muted.Darkened(.4f));
                int fontSize=13;
                while(fontSize>10 && ThemeDB.FallbackFont.GetStringSize(tag,fontSize:fontSize).X>194)fontSize--;
                b.DrawString(ThemeDB.FallbackFont,new(56,45),tag,HorizontalAlignment.Left,196,fontSize,n==active?Gold:accent);
            };
            Highlight(b,n==pick,tint);
        }
        if(pages>1)
        {
            Add("‹   Previous",34,564,152,44,()=>Library(tab,IdAt(((page+pages-1)%pages)*PerPage)));
            Copy($"Page  {page+1}  /  {pages}",243,564,154,44,16,Muted);
            Add("Next   ›",407,564,152,44,()=>Library(tab,IdAt(((page+1)%pages)*PerPage)));
        }
        var border=new ColorRect{Color=Edge,Position=new(580,102),Size=new(1,503)};
        library.AddChild(border);
        Copy(discovered?"NEW TECHNIQUE":pick==active?"EQUIPPED":Available(pick)?"PREVIEW":"LOCKED",607,100,450,26,14,Gold);
        int titleSize=30;
        while(titleSize>16 && heading.GetStringSize(NameAt(pick),fontSize:titleSize).X>470)titleSize--;
        Copy(NameAt(pick),605,135,475,42,titleSize,Paper,true);
        if(tab==0)
        {
            var school=pick==0?null:j.Schools[pick-1];
            var style=school?.Style??ReleaseStyle.At(j.Route,ReleaseStyle.Index(j));
            var start=(school?.Starter??Technique.Get(11,j.Route)).AtHealth(j.BaseHp);
            var end=(school?.Finale??Technique.Get(12,j.Route,ReleaseStyle.Index(j))).AtHealth(j.BaseHp);
            string subtitle=Available(pick) ? school?.AdvancedTitle??school?.Condition??style.Name : j.SchoolRequirement(school!);
            string line=school==null&&j.ReleaseBuildStages().Split?j.ReleaseBuildCaption(j.Stats):
                $"{style.Stat}   +{j.Stats.Bonus(style.Stat)}%   /   {subtitle}";
            int lineSize=16;
            while(lineSize>12 && ThemeDB.FallbackFont.GetStringSize(line,fontSize:lineSize).X>470)lineSize--;
            Copy(line,607,181,480,28,lineSize,tint);
            Copy($"Opener    ·    {start.Name}",607,218,480,28,18,Gold);
            Copy(school==null?start.Guide:start.AreaGuide(school.Play.Opener),607,247,477,63,16,Paper);
            bool split=school==null&&j.ReleaseBuildStages().Split;
            if(split)
            {
                var first=j.TechniqueFor(12,false);
                Copy($"First V    ·    {first.Name}",607,316,480,27,18,Gold);
                Copy(first.Guide,607,344,477,57,15,Paper);
                Copy($"Second V    ·    {end.Name}",607,405,480,27,18,Gold);
                Copy(end.Guide,607,433,477,72,15,Paper);
            }
            else
            {
                Copy($"Release    ·    {end.Name}    /    V",607,316,480,27,18,Gold);
                Copy(school==null?end.Guide:end.AreaGuide(school.Play.Finale),607,344,477,63,16,Paper);
                string bonus=school?.Payoff.Describe(j.Route)??"";
                string combo=school==null ? "Follow the path you develop in M." :
                    $"Pair within 5 s. {school.Combo}."+(bonus.Length==0?"":" "+bonus+".");
                Copy(combo,607,409,477,63,15,tint);
                if(school!=null)Copy(school.Play.Guide,607,475,477,40,15,Gold);
            }
            string note=split?
                $"First V   /   {ReleaseStyle.For(j,false).Reward(j).Text(j)} · Second V   /   {style.Reward(j).Text(j)}":
                $"During V   /   {style.Cue} → {style.Reward(j).Text(j)}";
            if(school?.Pattern==Pattern.Sting)
            {
                var hit=new SchoolCast(0,0,false,false,1,1,100,j.Stats);
                note=$"Armor {hit.Armor} · −15% per Hakuda focus, −2% per Hakuda training point, −35% warded. Repeat Pinprick for +20%.";
            }
            Copy(note,607,516,479,45,14,Muted);
        }
        else if(tab==1)
        {
            var art=j.Disciplines[pick];
            Copy(art.Source,607,186,475,58,18,tint);
            Copy(j.DisciplineGuide(art),607,263,475,123,20,Paper);
            Copy("Equip one race technique. Its key and cooldown carry over when you switch. Assign it to a free slot on the hotbar.",607,410,474,104,17,Muted);
        }
        else
        {
            var perk=Passive.Book[pick];
            bool familiar=CompanionBondBook.Enabled&&(Talent)pick==Talent.Companion;
            Copy(role?.Progress(j)??perk.Source,607,186,475,58,18,tint);
            Copy(familiar?CompanionBondBook.Effect(j.SelectedCompanionBond):role?.Effect(j)??perk.Effect,
                607,263,475,courier==null&&role==null?123:103,20,Paper).Name="PassiveEffect";
            if(courier!=null)
            {
                Copy(courierAction==CourierMemoryAction.None&&j.Errands[courier.Realm]!=3?"No available memory route.":
                    courier.Hint(courierAction),607,378,475,73,17,tint).Name="CourierMemoryHint";
                Copy($"One passive at a time. Qualifying live hit · {PassiveTracker.Delay} s cooldown.",607,464,474,77,16,Muted);
            }
            else if(role!=null)
            {
                Copy(role.Guide(j),607,378,475,73,17,tint).Name="OathRoleGuide";
                Copy($"Solo only · One passive · {PassiveTracker.Delay} s cooldown. Keep it after switching factions. Every two renown add 0.5 s to the cut.",607,464,474,83,16,Muted);
            }
            else if(familiar)
            {
                string note=j.Companion==0?"Choose a found companion on the F1 hotbar page.":
                    $"{petName(j.Companion)} · {j.CompanionRoosts(j.Companion)}/2 roosts. "+
                    "Both discoveries grant a choice at either local roost. J tracks it.";
                Copy(note,607,378,475,73,16,tint).Name="CompanionBondHint";
                Copy($"One Familiar slot · {PassiveTracker.Delay}s shared cooldown. Bonds: confirmed solo hostile hits; classic +8 SP otherwise.",607,464,474,77,16,Muted);
            }
            else if(folio)
            {
                Copy(j.OwnsTrainingFolio((Talent)pick)?"Purchased permanently. Equip in this existing single passive slot.":
                    "Visit Nao at the crossing (E → Training folios). Awakened level 4+ and 55 coins. No remote purchase.",607,378,475,73,17,tint).Name="TrainingFolioHint";
                Copy($"One passive at a time. Confirmed live hit · existing {PassiveTracker.Delay} s shared cooldown.",607,464,474,77,16,Muted);
            }
            else
                Copy($"One passive at a time. Triggers once every {PassiveTracker.Delay} seconds against live enemies. Story choices are unique to this origin.",607,410,474,104,17,Muted);
        }
        var status=Copy(trackCourier?"Track this memory · Q follows the green pin · E at the marked destination.":
            busy()?"Leave combat and end release to make changes.":
            !Available(pick) && !j.Awakened?"Awaken first to start unlocking these choices.":
            folio&&!Available(pick)?"J · Training folios tracks Nao. E at the crossing to buy; then equip here.":
            tab==0&&!Available(pick)?"G · Pin this school. J shows every requirement and the next action.":
            tab==0?"Changing schools replaces your opener and release technique. Both keep their hotbar keys.":
            "Changes are saved for this origin.",34,621,1048,36,16,Muted);
        string action=courier!=null&&courierAction!=CourierMemoryAction.None?courier.TrackLabel(courierAction):
            pick==active?"Equipped":!Available(pick)?"Locked":$"Equip   /   {NameAt(pick)}";
        var use=Add(action,607,564,479,44,()=>
        {
            if(trackCourier)
            {
                if(routeToCourier(courier!.Perk))return;
                Library(tab,pick);
                return;
            }
            if(busy()){status.Text="Leave combat and end release to make changes.";return;}
            bool ok=tab switch {0=>j.Study(pick-1),1=>j.ChooseDiscipline(pick),_=>j.EquipTalent((Talent)pick)};
            if(!ok)return;
            save();
            if(tab!=2)selected=tab==0?12:14;
            BackToBar();
        });
        if(tab==2)use.Name=trackCourier?"PassiveTrack":"PassiveEquip";
        use.Disabled=!trackCourier&&(pick==active || !Available(pick));
        Highlight(use,!use.Disabled,Gold);
    }
}
