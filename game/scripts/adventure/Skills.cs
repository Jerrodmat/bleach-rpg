using System;
using System.Linq;
using Godot;

namespace Adventure;

public partial class Expedition
{
    readonly TechniqueDiscoveries newTechniques=new();
    readonly CoreArtDiscoveries newCoreArts=new();
    string CombatTechniqueName(int id)
    {
        if(Form==1 && j.ActiveSchool is {} school && id is 11 or 12)
            return SchoolSignatureTitles.Name(school.Name,id,Released && release.Bankai,
                Released && release.LegacyZabimaru,Released && release.TrueTwin,Released && release.DemiActive,
                Released && release.ReforgedBankai) ?? j.TechniqueName(id);
        if(Form==5 && id==12)return j.TechniqueFor(id,release.Segunda).Name ?? "Release art";
        return j.TechniqueName(id);
    }

    void RefreshSkills()
    {
        if (duel) return;
        newTechniques.Observe(j);
        newCoreArts.Observe(j);
        // The opening teaches the default attacks before hotbar editing becomes available.
        hud.SkillIds=j.OpeningActive ? [1,2] : j.EquippedSkills();
        hud.SchoolIcon=j.ActiveSchool?.Motif;
        hud.DisciplineIcon=j.ActiveDiscipline?.Motif;
        hud.ExtraCooldowns=extraCooldowns;
        hud.SkillNames=hud.SkillIds.Select(id=>id switch {
            0=>"",
            >4=>CombatTechniqueName(id),
            4 when GranRey=>"Gran Rey Cero",
            _ when j.Unlocked(id)=>j.Skill(id),
            2=>"Locked · Awaken",
            3=>"Locked · Lv 4",
            _=>"Locked · Lv 6"
        }).ToArray();
    }

    void PressSkillKey(Key key)
    {
        if(Participating)return;
        int index=SkillBook.Index(key);
        if (duel) { if (index<4) InputStrike(index+1); return; }
        int id=hud.SkillIds[index];
        if (id==0) { Notify("Empty slot   ·   F1 to assign a skill"); return; }
        if (id<=4) InputStrike(id);
        else if (j.LearnedSkill(id)) InputTechnique(id);
    }

    bool SkillEditLocked()=>Released||MovementCombat||
        foes.Exists(f=>f!=practice&&f.Hp>0&&Engaged(f));

    void OpenSkills()=>OpenSkills(false);
    void OpenSkills(bool inspectNew,int? selectedCore=null,Talent? selectedPassive=null)
    {
        if (duel || j.Route==0) return;
        Close();
        Input.MouseMode = Input.MouseModeEnum.Visible;
        var book=new SkillBook();
        menus.AddChild(book);
        panel=book;
        book.Open(j,SpiritTone,SkillEditLocked,
            ()=>{ClearSetup(); RefreshSkills(); SaveJourney();},RoostHint,CompanionName,TrackRoost,TrackCourierMemory,OpenArts,OpenTraining,Close,selectedCore);
        bool inspect=selectedCore==null&&selectedPassive==null&&inspectNew&&!SkillEditLocked()&&!j.OpeningActive&&!j.IsTestRun;
        bool coreFirst=inspect&&newCoreArts.Next(j)>0;
        book.TrackCoreDiscoveries(newCoreArts,coreFirst);
        book.TrackDiscoveries(newTechniques,inspect&&!coreFirst);
        if(selectedPassive is {} perk)book.InspectPassive(perk);
    }
}

// Render the same marks on the field bar and in the collection.
internal static class SkillGlyph
{
    public static void Draw(CanvasItem canvas,Vector2 pos,float radius,int route,int id,Color color,Motif? motif=null)
    {
        if(id<=4){ ArtIcons.Draw(canvas,pos,radius,route,id-1,color); return; }
        // The outer seal distinguishes techniques from the four trainable arts.
        int sides=id switch { 5 or 6=>3, 7 or 8=>4, 9 or 10=>6, 11=>5, 12=>8, 14=>4, _=>7 };
        float angle=id%2==0 ? 0 : -Mathf.Pi/2;
        Vector2 Corner(int n)=>pos+Vector2.FromAngle(angle+Mathf.Tau*n/sides)*radius;
        for(int i=0;i<sides;i++)
        {
            canvas.DrawLine(Corner(i),Corner(i+1),new Color(color,.76f),1.4f,true);
            canvas.DrawCircle(Corner(i),1.7f,color);
        }
        if(id is 11 or 12 or 14 && motif is {} mark)
        {
            SchoolGlyph.Draw(canvas,pos,radius*.71f,mark,color.Lightened(.18f));
            return;
        }
        int glyph=id switch { 5=>1, 6=>0, 7=>2, 8=>3, 9=>2,10=>1,11=>0,12=>3,_=>2 };
        int origin=id switch { 5 or 6=>2, 7 or 8=>1,9 or 10=>3,13=>4,_=>route };
        ArtIcons.Draw(canvas,pos,radius*.73f,origin,glyph,color.Lightened(.18f));
    }
}
