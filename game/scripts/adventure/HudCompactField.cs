using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Adventure;

public partial class AdventureHud
{
    // Logical coordinates shared by the renderer and the native layout check.
    // Only ordinary field HUD uses this compact presentation. No timers,
    // controller state, key binding, target selection or menu is changed.
    internal readonly record struct CompactStatus(string Text,float Baseline,Color Tint);
    internal sealed record CompactFieldLayout(float Width,float Height,float Scale,
        Rect2 PlayerDetail,Rect2 Quest,float ReleaseY,CompactStatus[] PlayerRows,
        string[] Instructions,string[] Context,string[] Rewards,float Footer,
        float SkillPitch,float SkillCenter);
    private bool CompactField => CompactAt(GetViewport().GetVisibleRect().Size);
    internal static float HudScale(Vector2 viewport)
    {
        float scale=Mathf.Min(viewport.X/1120,viewport.Y/610);
        return Mathf.Min(scale,Mathf.Max(1,Mathf.Min(viewport.X/1440,viewport.Y/900)));
    }
    internal bool CompactAt(Vector2 viewport)=>viewport.Y<=800 && viewport.X>=1200 && !OpeningScene && !Rehearsing &&
        !Sensing && !Directing && Tracked!=null;

    // Caption readability is independent of the panel density above it.
    // Preserve full Mirror Lake, guardian, raid and sense HUD; only reserve
    // the second caption line for the normal ten-key bar on a roomy display.
    internal readonly record struct SkillBarLayout(float Width,float Height,float Scale,float Pitch,
        float CenterY,bool Wrapped)
    {
        internal Vector2 Center(int index,int count)=>new(Mathf.Round(Width/2+(index-(count-1)/2f)*Pitch),
            Mathf.Round(CenterY));
    }
    internal SkillBarLayout BuildSkillBar(Vector2 viewport)
    {
        float scale=HudScale(viewport),w=viewport.X/scale,h=viewport.Y/scale;
        bool compact=CompactAt(viewport);
        bool wrapped=compact || SkillNames.Length==Journey.BarSize && viewport.X>=1200 && viewport.Y>=610;
        // Existing field compact y−80 unchanged. Full HUD's newly wrapped
        // row uses y−78, two extra pixels below the live notice so even the
        // 35 px ready ring has its own space. The second baseline is y−15.
        return new(w,h,scale,Mathf.Min(96,(w-360)/Math.Max(1,SkillNames.Length)),
            h-(compact?80:wrapped?78:66),wrapped);
    }

    private string[] MeasuredLines(string text,float width,int size,bool heading=false)
    {
        var lines=new List<string>();
        var font=heading?_heading:_body;
        foreach(string paragraph in text.Split('\n'))
        {
            string line="";
            foreach(string word in paragraph.Split(' ',StringSplitOptions.RemoveEmptyEntries))
            {
                string next=line.Length==0?word:line+" "+word;
                if(line.Length>0 && Width(font,next,size)>width)
                {lines.Add(line);line=word;}
                else line=next;
                // No unbroken long word is allowed to run into another tile.
                while(line.Length>1 && Width(font,line,size)>width)
                {
                    int cut=line.Length-1;
                    while(cut>1 && Width(font,line[..cut],size)>width)cut--;
                    lines.Add(line[..cut]);line=line[cut..];
                }
            }
            if(line.Length>0)lines.Add(line);
        }
        return lines.ToArray();
    }

    internal CompactFieldLayout BuildCompactField(Vector2 viewport)
    {
        float scale=HudScale(viewport),w=viewport.X/scale,h=viewport.Y/scale;
        float y=92,releaseY=0;
        var rows=new List<CompactStatus>();
        if(ReleaseLabel.Length>0){releaseY=y;y+=28;}
        void Row(string text,Color tint)
        {
            if(text.Length==0)return;
            foreach(var line in MeasuredLines(text,298,14,true))
            {rows.Add(new(line,y,tint));y+=18;}
        }
        Row(IdentityLine,IdentityLine.StartsWith('◆')?Gold:Paper);
        Row(PressureHint,Spirit);
        Row(TrainingHint,Spirit);
        Row(BuildHint,Gold);
        float panelHeight=y==92?0:y-80;
        var instructions=MeasuredLines(Objective,306,15);
        // Same original narrative filtering during actual fights; preserve all
        // stakes and reward text while exploring. Action comes before context.
        var context=MeasuredLines(Fighting?"":Stakes,306,14);
        var rewards=MeasuredLines(Stakes.Length>0?Reward:"",306,14,true);
        float footer=59+instructions.Length*18+context.Length*17+rewards.Length*17+
            (context.Length>0?4:0)+(rewards.Length>0?4:0);
        var bar=BuildSkillBar(viewport);
        return new(w,h,scale,new Rect2(96,103,319,panelHeight),
            new Rect2(w-346,20,326,footer+23),releaseY,rows.ToArray(),instructions,context,rewards,
            footer,bar.Pitch,bar.CenterY);
    }
    private CompactFieldLayout? _compactLayout;

    private void DrawCompactPlayerDetails(CompactFieldLayout layout)
    {
        Origin(24,23);
        float height=layout.PlayerDetail.Size.Y;
        if(height>0)
        {
            // Small local wash only, with the outlined type carrying contrast.
            Fade(72,80,319,height,new Color(Ink,.50f),new Color(Ink,0));
            Line(72,80,72,80+height,new Color(Gold,.32f));
        }
        if(layout.ReleaseY>0)
        {
            float y=layout.ReleaseY;
            var tint=ArtTint.Lightened(.5f);
            string status=ReleaseSeconds>0?$"{Mathf.CeilToInt(ReleaseSeconds)} s":
                ReleaseFraction>=1?"READY":$"{Mathf.RoundToInt(ReleaseFraction*100)}%";
            Text("V   "+ReleaseLabel,79,y,14,tint,247,heading:true);
            Text(status,326,y,13,Gold,48,HorizontalAlignment.Right);
            Meter(79,y+7,295,4,ReleaseFraction,1,tint);
        }
        foreach(var row in layout.PlayerRows)
            Text(row.Text,79,row.Baseline,14,row.Tint,298,heading:true);
    }

    private void DrawCompactQuest(CompactFieldLayout layout,StoryGuide step)
    {
        float x=layout.Quest.Position.X,y=layout.Quest.Position.Y;
        Origin(x,y);
        // A translucent gradient and open lower edge, not an opaque card.
        Fade(0,0,326,layout.Quest.Size.Y,new Color(Ink,.12f),new Color(Ink,.56f));
        Line(0,0,0,layout.Quest.Size.Y-8,new Color(Gold,.64f),2);
        Diamond(11,15,5,Gold);
        Text(Stakes.Length>0?"STORY":"OBJECTIVE",23,20,12,Gold,168,heading:true);
        Text($"{step.Done} / {step.Total}",230,20,15,Gold,86,HorizontalAlignment.Right,true);
        Text(step.Heading,8,43,19,Paper,306,heading:true);
        float baseline=62;
        foreach(var line in layout.Instructions)
        {Text(line,8,baseline,15,Stakes.Length>0?Spirit:Paper,306);baseline+=18;}
        if(layout.Context.Length>0)baseline+=4;
        foreach(var line in layout.Context)
        {Text(line,8,baseline,14,Muted,306);baseline+=17;}
        if(layout.Rewards.Length>0)baseline+=4;
        foreach(var line in layout.Rewards)
        {Text(line,8,baseline,14,Gold,306,heading:true);baseline+=17;}
        Line(8,layout.Footer-1,316,layout.Footer-1,new Color(Paper,.30f));
        DrawTrackedBearing(x,y,8,layout.Footer+17,174,16);
        bool offer=!Fighting&&PendingReleaseQuest.Length>0;
        Text(offer?$"J  →  {PendingReleaseQuest}":"J   Journey",182,layout.Footer+17,14,
            offer?Spirit:Gold,134,HorizontalAlignment.Right,true);
    }

    internal readonly record struct SkillCaption(string[] Lines,int Size,float XScale=1);

    // Skill titles get a true word line-break pass before any character
    // splitting. Keep the existing 13–14 px height and tile pitch. A modest
    // horizontal-only condensation is preferable to splitting a proper name
    // (e.g. Gets / uga) when a whole-word pair is just a little too wide.
    internal SkillCaption CompactSkillCaption(string name,float width)
    {
        name=name.Trim();
        if(name.Length==0)return new([],14);
        var boundaries=StringInfo.ParseCombiningCharacters(name);
        (string[] Lines,float Span)? Best(int size,bool wholeWords)
        {
            string[]? lines=null;float span=float.MaxValue,balance=float.MaxValue;
            foreach(int cut in boundaries)
            {
                if(cut==0||wholeWords && !char.IsWhiteSpace(name[cut-1]) && !char.IsWhiteSpace(name[cut]))continue;
                string a=name[..cut].TrimEnd(),b=name[cut..].TrimStart();
                if(a.Length==0||b.Length==0)continue;
                float aw=Width(_body,a,size),bw=Width(_body,b,size),wide=Mathf.Max(aw,bw),diff=Mathf.Abs(aw-bw);
                if(wide<span || Mathf.IsEqualApprox(wide,span)&&diff<balance)
                {lines=[a,b];span=wide;balance=diff;}
            }
            return lines==null?null:(lines,span);
        }
        for(int size=14;size>=13;size--)
        {
            if(Width(_body,name,size)<=width)return new([name],size);
            if(Best(size,true) is {} split && split.Span<=width)return new(split.Lines,size);
        }
        float Fit(float span)=>Mathf.Min(1,Mathf.Max(0,width-.25f)/Mathf.Max(1,span));
        // Never shrink glyph height below 13. Keep word boundaries even if
        // a natural line needs measured horizontal condensation, bounded
        // to 25%; ordinary titles need much less or none at all.
        if(Best(13,true) is {} words && Fit(words.Span)>=.75f)
            return new(words.Lines,13,Fit(words.Span));
        // Long unbroken compounds: split only at a text-element boundary;
        // do not break surrogate pairs or combining marks. Retain all letters
        // when two reasonably wide lines can fit the actual cell.
        for(int size=14;size>=13;size--)
        {
            if(Best(size,false) is {} split && split.Span<=width)return new(split.Lines,size);
        }
        if(Best(13,false) is {} compound && Fit(compound.Span)>=.75f)
            return new(compound.Lines,13,Fit(compound.Span));
        // Only extraordinarily long captions can reach this fallback. Keep
        // a visible overflow indication, without cutting a text element.
        // The full name remains in F1 or the rehearsal's objective details.
        int Prefix(string value,string suffix)
        {
            int end=0;
            foreach(int cut in StringInfo.ParseCombiningCharacters(value))
                if(Width(_body,value[..cut]+suffix,13)<=width)end=cut;
            if(Width(_body,value+suffix,13)<=width)end=value.Length;
            return end;
        }
        int first=Prefix(name,"");
        string rest=name[first..].TrimStart();
        if(first==name.Length)return new([name],13);
        return new([name[..first].TrimEnd(),rest[..Prefix(rest,"…")].TrimEnd()+"…"],13);
    }
}
