using System;
using System.Linq;
using Godot;

namespace Adventure;

public partial class Expedition
{
    string? BattleSetLock()
    {
        if(!j.CanManageBattleSets)return "Finish your first release and cross into Karakura to record a set.";
        if(Online||OnlineBusy)return "Leave the online party before equipping or changing battle sets.";
        if(life<=0||PathBusy()||HasFieldActivity||Participating||recovery>0||dodge>0||Flying||AirWalking)
            return "Return to safety and finish the current activity before changing your set.";
        return null;
    }

    string? BattleSetRehearsalLock(int slot)
    {
        if(BattleSetLock() is {} locked)return locked;
        if(DraftRehearsalLock(requireCurrentSchool:false) is {} reason)return reason;
        if(j.CombatLevel!=j.Level)return "Return to your ordinary level before rehearsing.";
        if(!j.BattleSetAvailable(slot)||j.SavedBattleSet(slot) is not {SchoolKey:not null})
            return "Record a valid kit with an earned school to rehearse.";
        return null;
    }

    void TryBattleSet(int slot)
    {
        if(BattleSetRehearsalLock(slot) is {} reason){Notify(reason);return;}
        if(j.RehearseBattleSet(slot) is not {} copy){Notify("This recorded kit cannot be rehearsed.");return;}
        MountRehearsal(copy,OpenBattleSets,$"Battle set {slot+1:00}");
    }

    string SetSummary(BattleSet set)
    {
        var school=j.SetSchool(set);
        var technique=j.SetTechnique(set);
        var trophy=set.Trophy==0?default:new BossTrophy(set.Trophy,j.TrophyRank(set.Trophy-1));
        var plan=j.CombatLevel<j.Level?set.Training.AtLevel(j.CombatLevel):set.Training;
        var stats=j.Stats with{Points=set.Focus,Training=plan.Points};
        string skillKeys=string.Join("     /     ",new[]{11,12,14}.Select(id=>{
            int index=Array.IndexOf(set.Bar,id);
            string name=id switch{11=>school?.Starter.Name??"Opener",12=>school?.Finale.Name??"Release art",_=>technique?.Name??"Race technique"};
            return (index<0?"—":Journey.KeyLabel(index))+" "+name;
        }));
        string role=OathRole.Enabled&&OathRole.For(set.Talent) is {} oath ?
            "\n"+oath.KitGuide(j,set.Bar):"";
        return $"{school?.Title??"Origin path"}   ·   {school?.Stat.ToString()??"Origin scaling"}\n"+
            $"{technique?.Name??"No race technique"}   /   {Passive.Book[(int)set.Talent].Name}\n"+
            $"{trophy.Name}{(trophy.Id>0?" · "+trophy.Effect:"")}   /   {plan.Signature}\n"+
            $"Ground +{stats.Bonus(Discipline.Zanjutsu)}%   ·   Air +{stats.Bonus(Discipline.Hoho)}%   ·   Counter +{stats.Bonus(Discipline.Hakuda)}%   ·   Art +{stats.Bonus(Discipline.Arts)}%\n"+
            $"HP {j.BaseHp+stats.Health}   ·   Dodge {stats.DodgeCost} SP"+
            (j.CombatLevel<j.Level?$"   ·   Synced Lv {j.CombatLevel}":"")+"\n"+skillKeys+role;
    }

    string SharedMasteryCaption()=>j.Route switch
    {
        1=>$"Bellflower bond {j.SpiritBond}/3   ·   {Kendo.Styles[swordStyle].Name} stance. Release variant preferences stay in G.",
        2=>SchriftBook.Title(j.CurrentSchrift),
        3=>j.HollowTitle+"   ·   Mutations: "+(j.EquippedMutations==0?"None":
            string.Join(", ",Enum.GetValues<HollowMutation>().Where(j.HasMutation))),
        4=>$"{Journey.KeepsakeName(j.Treasure)}   ·   Attunement {j.Attunement(j.Treasure)}/{Journey.AttunementGoal}",
        5=>Journey.AspectName(j.Aspect),
        _=>""
    };

    void OpenBattleSets()
    {
        if(duel||j.Route==0||inDojo)return;
        string? locked=BattleSetLock();
        var list=LedgerShell("BattleSets","Battle sets   /   Soul ledger",
            "Record up to three combat kits. Equip into A or B without changing the other training draft. Focus, training, school, race technique, passive, trophy choice and hotbar travel together. No cooldowns reset.\n"+
            (locked??"Choose a fighting style and keep it ready for your next hunt. Test a recorded, earned school at Mirror Lake before equipping."),out var surface);
        var grid=LedgerColumns(list,surface);
        static Label Line(VBoxContainer box,string text,int size,string tone)
        {
            var label=new Label{Text=text,Modulate=new Color(tone),AutowrapMode=TextServer.AutowrapMode.WordSmart};
            label.AddThemeFontSizeOverride("font_size",size);
            label.AddThemeConstantOverride("line_spacing",3);
            box.AddChild(label);return label;
        }
        VBoxContainer Card(string caption,string color,string name,BattleSet? set)
            =>LedgerCard(grid,caption,color,set==null?Motif.Bell:j.SetSchool(set)?.Motif??Motif.Star,name);
        if(j.CanManageBattleSets)
        {
            // Sample the current equipment only for comparing explicitly
            // equipped snapshots. Ordinary record stays unchanged by default.
            var active=j.CurrentBattleSet(includeOriginGear:true);
            var current=Card($"EQUIPPED   /   BUILD {(j.UsingB?"B":"A")}","f4c574","ActiveBattleSet",active);
            Line(current,SetSummary(active),15,"fff0d2");
            LedgerHotbar(current,active.Bar,"ActiveSetHotbar",active);
            Line(current,"SHARED MASTERY   /   EARNED RANKS",13,"f4c574");
            Line(current,SharedMasteryCaption(),16,"fff0d2").Name="BattleSetSharedMastery";
            Line(current,j.CanCaptureOriginGear?
                "Ordinary kits leave this equipment alone. Choose Record + origin equipment to include the current selection only. Earned ranks and proof always stay shared.":
                "Your mastery choices and earned ranks stay with the journey when equipping a kit.",14,"becfe0");
            Button(current,"Origin mastery   /   M",OpenMastery);
            current.GetChild<Button>(-1).Name="BattleSetMasteryButton";
            if(j.Route==1)Button(current,"Sword stance   /   K",OpenKendo);
            for(int i=0;i<Journey.BattleSetCount;i++)
            {
                int slot=i;
                var saved=j.SavedBattleSet(slot);
                var group=Card($"INSCRIPTION {slot+1:00}","89dfd4",$"BattleSetCard{slot+1}",saved);
                if(saved!=null&&!TrainingFolioBook.Enabled&&TrainingFolioBook.IsFolio(saved.Talent)&&j.OwnsTrainingFolio(saved.Talent))
                    Line(group,"Recorded · Training folio audition disabled. This saved kit is retained; re-enable the feature to equip it.",15,"becfe0");
                else if(saved!=null&&!OathRole.Enabled&&OathRole.For(saved.Talent)?.Earned(j)==true)
                    Line(group,"Recorded · Oath roles disabled. Enable them to equip this saved kit.",15,"becfe0");
                else if(saved==null||!j.BattleSetAvailable(slot))
                    Line(group,"Unrecorded   ·   Save your currently equipped kit here.",15,"becfe0");
                else
                {
                    var changes=Journey.BattleSetChanges(active,saved);
                    var badge=Line(group,changes.Length==0?"MATCHES CURRENT KIT":
                        $"{changes.Length} {(changes.Length==1?"CHANGE":"CHANGES")} IF EQUIPPED",14,
                        changes.Length==0?"89dfd4":"f4c574");
                    badge.Name=$"BattleSetMatch{slot+1}";
                    badge.SetMeta("changes",changes.Length);
                    if(changes.Length>0)
                        Line(group,string.Join("   ·   ",changes),14,"becfe0").Name=$"BattleSetChanges{slot+1}";
                    Line(group,SetSummary(saved),15,"d8e4ee");
                    if(saved.OriginGear is {} gear)
                    {
                        Line(group,"ORIGIN EQUIPMENT INCLUDED",13,"f4c574");
                        Line(group,j.OriginGearCaption(gear),16,"fff0d2").Name=$"BattleSetOriginGear{slot+1}";
                    }
                    else if(j.CanCaptureOriginGear)
                        Line(group,"Origin equipment stays shared",14,"becfe0").Name=$"BattleSetOriginGear{slot+1}";
                    LedgerHotbar(group,saved.Bar,$"SetHotbar{slot+1}",saved);
                    Button(group,"Try this kit at Mirror Lake",()=>TryBattleSet(slot));
                    var trial=group.GetChild<Button>(-1);
                    trial.Name=$"RehearseBattleSet{slot+1}";
                    string? trialLock=BattleSetRehearsalLock(slot);
                    trial.Disabled=trialLock!=null;
                    trial.TooltipText=trialLock??"Practice a separate copy of this kit. No changes, mastery or rewards are saved.";
                    var row=new HBoxContainer();row.AddThemeConstantOverride("separation",7);group.AddChild(row);
                    for(int b=0;b<2;b++)
                    {
                        bool useB=b==1;
                        var equip=new Godot.Button{Name=$"EquipBattleSet{slot+1}{(useB?"B":"A")}",Text=$"Equip into {(useB?"B":"A")}",Disabled=locked!=null,
                            SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,CustomMinimumSize=new(0,42)};
                        row.AddChild(equip);
                        equip.Pressed+=()=>{
                            if(BattleSetLock() is {} reason){Notify(reason);return;}
                            var priorGear=j.CurrentOriginGear();
                            if(!j.EquipBattleSet(slot,useB))return;
                            Close();ClearSetup();life=Math.Min(life,MaxLife);
                            if(priorGear!=j.CurrentOriginGear())
                            {
                                if(Form==3)ApplyHollowForm();
                                if(Form==4)FitKeepsake();
                            }
                            Progress($"Battle set {slot+1}   ·   Build {(useB?"B":"A")}   /   {j.ActiveSchool?.Title??"Origin path"}");
                        };
                    }
                }
                void ChooseRecord(bool includeOriginGear)
                {
                    if(BattleSetLock() is {} reason){Notify(reason);return;}
                    if(includeOriginGear&&!j.CanCaptureOriginGear)return;
                    if(saved!=null)
                    {
                        string equipment=includeOriginGear&&j.CurrentOriginGear() is {} gear?
                            " Includes "+j.OriginGearCaption(gear)+". Earned ranks remain shared.":
                            saved.OriginGear!=null?" This ordinary record will remove the old origin-equipment snapshot. It will not change your currently equipped origin gear.":"";
                        var confirm=Menu($"Replace inscription {slot+1}?","The recorded set will be replaced with your currently equipped kit. Your other inscriptions and training draft stay unchanged."+equipment);
                        Button(confirm,"Replace set",()=>RecordBattleSet(slot,includeOriginGear));
                        Button(confirm,"Keep existing set",OpenBattleSets);
                    }
                    else RecordBattleSet(slot,includeOriginGear);
                }
                Button(group,saved==null?"Record current kit":"Replace with current kit",()=>ChooseRecord(false));
                var record=group.GetChild<Godot.Button>(-1);
                record.Name=$"RecordBattleSet{slot+1}";record.Disabled=locked!=null;
                if(j.CanCaptureOriginGear)
                {
                    Button(group,saved==null?"Record + origin equipment":"Replace + origin equipment",()=>ChooseRecord(true));
                    var origin=group.GetChild<Godot.Button>(-1);
                    origin.Name=$"RecordBattleSetOrigin{slot+1}";origin.Disabled=locked!=null;
                    origin.TooltipText="Include only the current equipped origin selection. Mastery ranks, progress and proof are never recorded.";
                }
            }
        }
        Button(list,"Skills & hotbar   /   F1",OpenSkills);
        Button(list,"Training & builds   /   B",OpenTraining);
        Button(list,"Back to Journey",JourneyOverview);
        Button(list,"Return to field",Close);
    }

    void RecordBattleSet(int slot,bool includeOriginGear=false)
    {
        if(BattleSetLock() is {} reason){Notify(reason);return;}
        if(!j.StoreBattleSet(slot,includeOriginGear))return;
        SaveJourney();
        OpenBattleSets();
    }
}
