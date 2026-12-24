using Godot;

namespace Adventure;

public partial class Expedition
{
    bool GuardianPatternKnown => !duel && j.Awakened && !j.OpeningActive && !j.NeedsClue;

    // Available from the actual examined clue and from the ready guardian's
    // journey objective. Neither viewing nor closing changes encounter state.
    void OpenGuardianPattern(Action back)
    {
        if(!GuardianPatternKnown)return;
        int realm=j.Realm;
        var pattern=Toll;
        int beats=SignatureProgress.Count(realm);
        var list=LedgerShell("GuardianPatternGuide",j.BossName,
            "FIELD RECORD   /   "+SignatureProgress.Title(realm),out var surface);
        LedgerText(list,"55% HP   ·   The guardian shields itself. Read each red warning and move to a safe area before it strikes.",17,"fff4df").Name="GuardianGateLesson";
        LedgerText(list,"Top-down, north up. Red = danger on level ground. Mint marks example safe positions relative to the guardian. Live warnings and clear paths take priority.",15,"b9c9dc");
        var grid=LedgerColumns(list,surface);
        grid.Name="GuardianBeatGrid";
        void Fit()=>grid.Columns=surface.Size.X>=1000?beats:1;
        surface.Resized+=Fit;Fit();
        for(int beat=0;beat<beats;beat++)
        {
            var card=LedgerCard(grid,$"BEAT {beat+1} / {beats}", "f4c574",
                realm switch{0=>Motif.Bell,1=>Motif.Petal,_=>Motif.Bone},"GuardianBeat"+beat);
            LedgerText(card,SignatureProgress.Cue(realm,beat,pattern),19,"fff4df").Name="GuardianBeatCue"+beat;
            LedgerText(card,$"{SignatureProgress.Seconds(realm,beat):0.##} s before this strike",15,"b9c9dc").Name="GuardianBeatTime"+beat;
            card.AddChild(new GuardianSignatureDiagram(realm,beat,pattern){Name="GuardianDiagram"+beat});
        }
        var opening=LedgerCard(list,"WHEN THE SHIELD FALLS","89dfd4",Motif.Star,"GuardianOpeningLesson");
        LedgerText(opening,$"+25% damage   ·   {SignatureProgress.Recovery:0.0} s stagger",21,"fff4df");
        if(pattern==TollPattern.Returning)
            LedgerText(opening,$"If the final toll hurts you instead of being avoided or guarded: {SignatureProgress.ShortRecovery:0.0} s stagger, then a volley.",15,"f4c574");
        LedgerText(opening,"Attack during the stagger. Do not spend your release into the shield.",15,"d8e4ee");
        if(!Online && !OnlineBusy)
        {
            var tells=LedgerCard(list,"SOLO FIGHT   /   READ THE TELL","b8cce2",Motif.Needle,"GuardianOrdinaryTells");
            GuardianMove[] moves=realm switch
            {
                0=>[GuardianMove.Arrow,GuardianMove.Rain,GuardianMove.Volley],
                1=>[GuardianMove.FlashCut,GuardianMove.DrawCut,GuardianMove.Binding],
                _=>[GuardianMove.Pounce,GuardianMove.Tremor,GuardianMove.Cero]
            };
            foreach(var move in moves)
            {
                var attack=GuardianAttack.For(move);
                LedgerText(tells,attack.Name+"   ·   "+attack.CounterplayCue(true,false),16,"d8e4ee");
            }
            if(realm==0)
                LedgerText(tells,"A timed parry of Reishi burst may earn a close Heilig Pfeil answer after the usual opening. Read the narrow lane and sidestep; the familiar timing defense still works.",15,"d8e4ee");
            if(realm==1&&WardenFourGatesEnabled)
                LedgerText(tells,"After Prison Lattice, a midrange Shunpo cut may begin Four Gates. Sidestep the lane, move diagonally between Crosscut arms, then leave Skyfall's locked landing. Read the final seal circle or close Iai. Attack during any normal opening to interrupt; other defenses are still safe.",16,"89dfd4");
            if(realm==2)
            {
                LedgerText(tells,"Optional chorus route: step about 3 m out of the first note, let the second note lock there, return to the mint memory, then leave the third note. Three clean ground exits silence one ordinary breath; other safe escapes still work.",15,"89dfd4");
                LedgerText(tells,"Choir Cero: lock on and face the boss while grounded, inside its committed beam at 4–18 m. X (15 SP), or a ready offensive art key, can challenge its actual beam. Read the strength and timing; stepping out is still safe.",15,"d8e4ee");
            }
            LedgerText(tells,"Watch for the actual Exposed or Staggered cue after a successful defense.",15,"89dfd4");
        }
        Button(list,"Back",back);
        Button(list,"Return to field",Close);
    }
}

// A readable schematic, not a second combat engine. Draw contiguous
// half-metre runs from the SAME predicate used by the actual strike. The
// chart samples flat unobstructed ground; no world aim or player coordinates.
internal sealed partial class GuardianSignatureDiagram:Control
{
    readonly int realm,beat;
    readonly TollPattern pattern;
    public GuardianSignatureDiagram():this(0,0,TollPattern.Classic){}
    internal GuardianSignatureDiagram(int realm,int beat,TollPattern pattern)
    {
        this.realm=realm;this.beat=beat;this.pattern=pattern;
        CustomMinimumSize=new(0,216);
        MouseFilter=MouseFilterEnum.Ignore;
        SetMeta("realm",realm);SetMeta("beat",beat);SetMeta("pattern",(int)pattern);
        Resized+=QueueRedraw;
    }

    internal bool DangerAt(Vector2 point)=>SignatureProgress.Hits(realm,beat,point.X,0,point.Y,pattern);
    internal Vector2[] SafeMarks()
    {
        if(realm==2)return Enumerable.Range(0,3).Select(i=>{
            var point=SignatureProgress.Refuge(beat,i);return new Vector2(point.X,point.Y);
        }).ToArray();
        if(realm==1)return [beat==0?new Vector2(3.6f,3.6f):new Vector2(0,5)];
        return [new Vector2(0,beat==0 || SignatureProgress.Band(beat,pattern).Disc>0?6:2)];
    }

    public override void _Draw()
    {
        const float half=SignatureProgress.Radius,cell=.5f;
        const int n=(int)(2*half/cell);
        float unit=Mathf.Max(.1f,Mathf.Min(Size.X-24,Size.Y-30)/(2*half));
        var center=new Vector2(Size.X*.5f,(Size.Y-8)*.5f);
        var mint=new Color("89dfd4");var red=new Color("ad443d");
        DrawRect(new Rect2(Vector2.Zero,Size),new Color("101823"));
        DrawCircle(center,half*unit,new Color("24323b"));
        for(int y=0;y<n;y++)
        {
            int x=0;
            while(x<n)
            {
                if(!DangerAt(new(-half+(x+.5f)*cell,-half+(y+.5f)*cell))){x++;continue;}
                int from=x++;
                while(x<n&&DangerAt(new(-half+(x+.5f)*cell,-half+(y+.5f)*cell)))x++;
                DrawRect(new Rect2(center+new Vector2(-half+from*cell,-half+y*cell)*unit,
                    new Vector2((x-from)*cell,cell)*unit),red);
            }
        }
        DrawArc(center,half*unit,0,Mathf.Tau,80,new Color("89929d"),1.35f,true);
        DrawCircle(center,3,new Color("fff4df"));
        foreach(var p in SafeMarks())
        {
            Vector2 position=center+p*unit;
            DrawCircle(position,8,new Color("101823"));
            DrawCircle(position,7,mint,false,2,true);
            DrawCircle(position,2.5f,mint);
        }
        DrawString(ThemeDB.FallbackFont,new Vector2(8,17),"N ↑",fontSize:13,modulate:new Color("c8d7e5"));
        DrawString(ThemeDB.FallbackFont,new Vector2(0,Size.Y-7),
            "● Guardian      ◉ Safe example",HorizontalAlignment.Center,Size.X,13,new Color("c8d7e5"));
    }
}
