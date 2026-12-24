using System;
using System.Linq;
using Godot;

namespace Adventure;

internal static class HotbarPairGuide
{
    internal static readonly bool Enabled=!OS.GetCmdlineUserArgs().Contains("--legacy-hotbar-pair-guide");
}

internal sealed partial class SkillBook
{
    // This is a loadout diagram, never a live availability or cooldown check.
    // Read the same snapshot as the field slots. The existing hotbar actions own edits.
    Control? pairGuide;
    Label pairCue=null!, pairWindow=null!, pairBonus=null!;
    sealed record PairStep(Button Button,Label Keycap,Label Role,Label Cost,Label Move);
    PairStep opener=null!, finale=null!;

    static Label PairText(Control parent,string name,int x,int y,int w,int h,int size,Color color,
        HorizontalAlignment align=HorizontalAlignment.Left)
    {
        var label=new Label { Name=name,Position=new(x,y),Size=new(w,h),Modulate=color,
            VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=align,
            ClipText=true,TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis,
            MouseFilter=MouseFilterEnum.Ignore };
        label.AddThemeColorOverride("font_color",Colors.White);
        label.AddThemeFontSizeOverride("font_size",size);
        parent.AddChild(label);
        return label;
    }

    void BuildPairGuide()
    {
        pairGuide=new Control{Name="HotbarPair",Position=new(603,392),Size=new(483,118),
            MouseFilter=MouseFilterEnum.Ignore,Visible=false};
        sheet.AddChild(pairGuide);
        pairCue=PairText(pairGuide,"PairCue",0,0,483,24,16,tint.Lightened(.3f));
        pairBonus=PairText(pairGuide,"PairBonus",0,92,483,26,16,Paper);
        pairWindow=PairText(pairGuide,"PairWindow",209,29,65,26,16,Gold,HorizontalAlignment.Center);
        PairText(pairGuide,"PairArrow",209,51,65,32,22,Gold,HorizontalAlignment.Center).Text="→";

        PairStep Step(int id,int x)
        {
            var b=new Button{Name="PairStep"+id,Position=new(x,28),Size=new(209,58),
                MouseDefaultCursorShape=CursorShape.PointingHand,FocusMode=FocusModeEnum.None};
            b.AddThemeStyleboxOverride("hover",Skin(Tile.Lightened(.1f),tint));
            b.AddThemeStyleboxOverride("pressed",Skin(Ink,Gold));
            b.Pressed+=()=>Select(id);
            pairGuide.AddChild(b);
            b.AddChild(new ColorRect{Position=new(8,4),Size=new(26,23),Color=Ink,MouseFilter=MouseFilterEnum.Ignore});
            return new(b,
                PairText(b,"Keycap",8,4,26,23,16,Gold,HorizontalAlignment.Center),
                PairText(b,"Role",42,4,103,23,14,Paper),
                PairText(b,"Cost",145,4,55,23,14,Muted,HorizontalAlignment.Right),
                PairText(b,"Move",9,28,191,25,16,Paper));
        }
        opener=Step(11,0);
        finale=Step(12,274);
    }

    static void FitPairText(Label label,string text)
    {
        label.Text=text;
        int size=16;
        var font=label.GetThemeFont("font");
        while(size>12 && font.GetStringSize(text,fontSize:size).X>label.Size.X-2)size--;
        label.AddThemeFontSizeOverride("font_size",size);
    }

    void RefreshPairGuide()
    {
        var school=j.ActiveSchool;
        bool show=selected is 11 or 12 && school!=null && j.LearnedSkill(11) && j.LearnedSkill(12);
        pairGuide!.Visible=show;
        hint.Visible=!show;
        if(!show || school==null)return;

        // The opener must connect. The finale needs release, plus Segunda for Black Antlers.
        // SchoolSequence.Left excludes its endpoint, while Blitz includes the 2 s boundary.
        FitPairText(pairCue,school.Name=="Black Antlers"?
            "Hit a live foe. Use V again for Segunda Etapa before finishing.":
            "Hit a live foe with the opener. The finale needs release (V).");
        pairWindow.Text=school.Pattern==Pattern.Blitz?"≤ 2 s":$"< {SchoolSequence.Window:0} s";
        FitPairText(pairBonus,school.Combo);

        void ShowStep(PairStep step,int id,string role)
        {
            int slot=Array.IndexOf(layout,id);
            string name=NameOf(id);
            step.Keycap.Text=slot<0?"+":Journey.KeyLabel(slot);
            step.Role.Text=slot<0?"BIND "+role:role;
            step.Role.Modulate=slot<0?Gold:Paper;
            step.Cost.Text=$"{j.TechniqueFor(id).Cost} SP";
            FitPairText(step.Move,name);
            step.Button.TooltipText=$"{role}   /   {name}\n"+(slot<0?
                "Select this move, then choose a hotbar slot.":"Select to inspect or move this binding.");
            Highlight(step.Button,selected==id,tint);
        }
        ShowStep(opener,11,"OPENER");
        ShowStep(finale,12,"FINALE");
    }
}
