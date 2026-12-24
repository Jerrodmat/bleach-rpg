using Godot;

namespace Adventure;

internal partial class PathBook
{
    const int Rows=7;
    void Arsenal()
    {
        Head(true);
        search=new LineEdit{Position=new(32,107),Size=new(309,44),PlaceholderText="Find a name, move or element",
            ClearButtonEnabled=true,MaxLength=54};
        search.AddThemeStyleboxOverride("normal",Skin(PanelInk,Line));
        search.AddThemeColorOverride("font_color",Paper);
        page.AddChild(search);
        search.TextChanged+=_=>Browse(-1);
        search.TextSubmitted+=_=>search.ReleaseFocus();
        ready=false;
        filter=null;
        Browse(chosen);
    }

    void Browse(int index)
    {
        if(IsInstanceValid(cards)){cards.Hide();cards.QueueFree();}
        cards=new Control{Size=page.Size,MouseFilter=MouseFilterEnum.Ignore};
        page.AddChild(cards);
        Act(cards,ready?"Ready only   ✓":"Ready only",352,107,139,44,()=>{ready=!ready;Browse(-1);},ready);
        for(int i=0;i<=4;i++)
        {
            Discipline? stat=i==0?null:(Discipline)(i-1);
            int x=i==0?32:92+(i-1)*101;
            Act(cards,stat?.ToString()??"All",x,163,i==0?54:95,36,()=>{filter=stat;Browse(-1);},stat==filter);
        }

        var matches=j.FindSchools(search!.Text,filter,ready);
        int start=Math.Max(0,Array.IndexOf(matches,index));
        int first=start/Rows*Rows;
        if(matches.Length==0)
        {
            Write(cards,ready && !j.ReleaseUnlocked ? "Earn your first release to equip a school. You can still try every school at Mirror Lake." :
                "No matching schools. Try a different name or clear the filters.",46,269,411,111,18,Faint,wrap:true);
            Act(cards,"Clear filters",46,386,231,42,Arsenal);
            return;
        }
        chosen=matches[start];
        for(int i=first;i<Math.Min(matches.Length,first+Rows);i++)
        {
            int n=matches[i];
            var item=j.Schools[n];
            bool pick=n==chosen;
            var tint=Tone(item.Motif);
            var b=Act(cards,"",32,214+55*(i-first),458,50,()=>Browse(n));
            b.AddThemeStyleboxOverride("normal",Skin(pick?PanelInk.Lerp(tint,.15f):PanelInk,pick?tint:Line));
            b.Draw+=()=>SchoolGlyph.Draw(b,new(26,25),16,item.Motif,tint);
            Write(b,item.Title,54,2,285,25,17,Paper);
            Write(b,item.Stat+"    /    "+item.Condition,54,25,313,21,13,pick?tint:Faint);
            string tag=j.SchoolIndex==n?"Equipped":j.PinIndex==n?"Pinned":j.Proven(item)?"Mastered":
                j.CanStudy(item)?"Ready":item.Gate==0?"Release":$"Gate {item.Gate}";
            Write(b,tag,373,10,81,30,14,j.PinIndex==n?Gold:j.CanStudy(item)?Jade:Faint);
        }
        int pages=(matches.Length+Rows-1)/Rows;
        Act(cards,"‹    Prev",32,608,118,44,()=>Browse(matches[first-Rows]),disabled:first==0);
        Write(cards,$"{start/Rows+1} / {pages}    ·    {matches.Length} found",190,608,173,44,16,Faint);
        Act(cards,"Next    ›",372,608,118,44,()=>Browse(matches[first+Rows]),disabled:first+Rows>=matches.Length);
        DrawSchool(j.Schools[chosen]);
    }

    void DrawSchool(School school)
    {
        Color tint=Tone(school.Motif);
        bool active=chosen==j.SchoolIndex,pinned=chosen==j.PinIndex;
        bool available=j.CanStudy(school) && !j.OpeningActive;
        Fill(cards,513,107,575,469,PanelInk);
        Fill(cards,513,107,575,3,tint);
        Emblem(cards,586,182,51,school.Motif,tint);
        Write(cards,$"{school.Stat.ToString().ToUpperInvariant()}    +{j.Stats.Bonus(school.Stat)}%    /    {school.Motif.ToString().ToUpperInvariant()}",657,126,405,22,14,tint);
        Write(cards,school.Title,655,151,414,45,30,Paper,true);
        bool renji=active && school.Name=="Spine Whip";
        bool twin=active && school.Name=="Night Arc";
        bool rime=active && school.Name=="Rime Crown";
        if(twin)
        {
            bool solo=trySchool!=null;
            string choice=!solo?"Original Zangetsu · automatic in party":
                j.DemiHollowSelected?"Demi path (solo) · switch to original":
                j.TwinZangetsuSelected?"Twin Shikai · switch to Demi path":
                j.TwinZangetsuUnlocked?"Original Zangetsu · switch to twin":"Original Zangetsu · twin locked";
            Act(cards,choice,657,198,403,43,()=>{
                if(!busy() && !j.OpeningActive && trySchool!=null)
                {
                    bool changed=j.DemiHollowSelected?j.SelectTwinZangetsu(false):
                        j.TwinZangetsuSelected?j.SelectDemiHollow():j.SelectTwinZangetsu(true);
                    if(changed)save();
                }
                Browse(chosen);
            },disabled:!solo||busy()||!j.TwinZangetsuUnlocked);
        }
        else if(renji)
        {
            bool solo=trySchool!=null;
            string choice=!solo?"Sōō Zabimaru · automatic in party":
                j.LegacyZabimaruSelected?"Hihiō Zabimaru · solo recall":
                j.LegacyZabimaruUnlocked?"Sōō Zabimaru · switch to Hihiō":"Sōō Zabimaru · recall locked";
            Act(cards,choice,657,198,403,43,()=>{
                if(!busy() && !j.OpeningActive && trySchool!=null && j.SelectLegacyZabimaru(!j.LegacyZabimaruSelected))
                    save();
                Browse(chosen);
            },disabled:!solo||busy()||!j.LegacyZabimaruUnlocked);
        }
        else if(rime)
        {
            bool solo=trySchool!=null;
            string choice=!solo?"Daiguren · ordinary in party":
                j.RimeCompletionSelected?"Daiguren · solo completion path":
                j.RimeCompletionUnlocked?"Daiguren · enable completion":"Daiguren · completion locked";
            Act(cards,choice,657,198,403,43,()=>{
                if(!busy() && !j.OpeningActive && trySchool!=null && j.SelectRimeCompletion(!j.RimeCompletionSelected))
                    save();
                Browse(chosen);
            },disabled:!solo||busy()||!j.RimeCompletionUnlocked);
        }
        else Write(cards,school.AdvancedTitle??school.Play.Entry,657,200,403,26,16,Faint);
        Fill(cards,536,252,529,1,Line);
        void Move(int id,string label,Technique move,Area area,int y)
        {
            string key=!j.OpeningActive && j.LearnedSkill(id)?j.KeyForArt(id):"";
            if(key.Length>0)key+="    /    ";
            Write(cards,key+label+"    ·    "+move.Name,536,y,528,28,18,Paper);
            Write(cards,move.AtHealth(j.BaseHp).AreaGuide(area),536,y+28,528,23,15,Faint);
        }
        Move(11,"Opener",school.Starter,school.Play.Opener,266);
        Move(12,"During V",school.Finale,school.Play.Finale,329);
        Fill(cards,536,395,529,1,Line);
        Write(cards,"PAIR WITHIN 5 SECONDS     /     +"+school.Bonus+"% FINALE",536,406,530,25,14,tint);
        Write(cards,school.Condition+". "+school.Play.Guide+".",536,432,528,52,16,Paper,wrap:true);
        string reward=j.Proven(school)?(MasteredRivalBook.Available(j,school)?"Mastered   ·   Rival training at Mirror Lake":"Mastered   ·   First solo pair complete"):
            j.Level>=100?$"First solo pair on a live foe   +{Journey.ProofCoins} coins":
            $"First solo pair on a live foe   +{Journey.ProofXp} XP   +{Journey.ProofCoins} coins";
        Write(cards,reward,536,490,528,23,15,Gold);
        string gate=active?"Equipped   ·   "+j.ReleaseTitle:j.SchoolRequirement(school);
        Write(cards,gate,536,529,528,30,17,tint);
        if(!available)Write(cards,pinned?"Pinned · J shows the exact requirements and next step.":"Pin goal, then J to see all requirements.",536,555,528,19,14,Faint);

        Act(cards,trySchool==null?"Solo practice only":"Try at Mirror Lake",513,597,206,49,()=>trySchool?.Invoke(chosen),true,trySchool==null);
        if(active)
            Act(cards,"Return to origin path",731,597,357,49,()=>Equip(-1),disabled:busy());
        else
        {
            Act(cards,pinned?"Unpin":"Pin goal",731,597,151,49,()=>{
                if(j.PinSchool(pinned?-1:chosen))pinSave();
                Browse(chosen);
            });
            Act(cards,!available?"Locked":busy()?"In combat":"Equip",894,597,194,49,()=>Equip(chosen),disabled:!available||busy());
        }
        string note=busy()?"Finish combat and end release to change schools.":
            twin && trySchool==null?"Party uses original Zangetsu / Tensa. Solo twin choice is retained.":
            twin && !j.TwinZangetsuUnlocked?"Earn Bankai + master Zangetsu on a live foe to unlock solo twin.":
            twin && j.DemiHollowSelected?"Demi: live counter → V → paired finale → V for reforged Bankai (solo).":
            twin && j.TwinZangetsuSelected?"Twin: first pair +15 SP and step. Choose Demi for reforged Bankai.":
            twin?"Original Shikai → early Bankai. Select Twin or Demi above.":
            rime && trySchool==null?"Party: ordinary Daiguren. Solo completion choice retained.":
            rime && !j.RimeCompletionUnlocked?"Earn Bankai + master Hyōrinmaru on a live foe to unlock.":
            rime? "Solo: V after 6s; first aerial pair briefly holds a normal foe.":
            renji && trySchool==null?"Party: true Sōō (+25% damage). Solo Hihiō choice is retained.":
            renji && !j.LegacyZabimaruUnlocked?"Earn Bankai + master Zabimaru on a live foe to unlock solo recall.":
            renji?"Sōō: +25% damage / Hihiō (solo): +15%, +12 SP on live ground finisher.":
            active?$"Opener   {j.KeyForArt(11)}     /     V + finale   {j.KeyForArt(12)}     /     F1 to rebind":
            "Practice uses a level 6 copy. Your character and story stay intact.";
        Write(cards,note,514,653,575,24,15,Faint);
    }

    void Equip(int index)
    {
        if(!busy() && !j.OpeningActive && j.Study(index))save();
        Browse(chosen);
    }
}
