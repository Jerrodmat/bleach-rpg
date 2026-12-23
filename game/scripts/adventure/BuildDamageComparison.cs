using Godot;
using System;

namespace Adventure;

public partial class TrainingMenu
{
    Button compareDamage=null!;
    ColorRect? damagePage;
    void CloseDamageComparison()
    {
        damagePage?.Hide();damagePage?.QueueFree();damagePage=null;
        sheet.Show();
    }
    void OpenDamageComparison()
    {
        if(damagePage!=null)return;
        var rows=journey.BuildDamageComparison(DraftStats);
        // Like a common ruler: every card and both builds use the same
        // absolute zero-to-maximum damage scale. Per-card normalization made
        // a small opener and a powerful finale look deceptively equal.
        int sharedMax=1;
        foreach(var row in rows)sharedMax=Math.Max(sharedMax,Math.Max(row.Equipped,row.Draft));
        sheet.Hide();
        var shade=damagePage=new ColorRect{Name="BuildDamageComparison",Color=new("060a12f2")};
        AddChild(shade);shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var outer=new VBoxContainer{Name="BuildDamageShell"};outer.AddThemeConstantOverride("separation",6);
        shade.AddChild(outer);outer.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        outer.OffsetLeft=12;outer.OffsetRight=-12;outer.OffsetTop=12;outer.OffsetBottom=-12;
        // One persistent return action stays outside the scrolling body. A
        // mouse player can always leave the read-only view, at every width.
        var headerCenter=new CenterContainer{Name="BuildDamageHeader",SizeFlagsHorizontal=SizeFlags.ExpandFill};
        outer.AddChild(headerCenter);
        var headerFrame=new PanelContainer();headerFrame.AddThemeStyleboxOverride("panel",new StyleBoxFlat{
            BgColor=Ink,BorderColor=Gold,BorderWidthTop=3,ContentMarginLeft=18,ContentMarginRight=18,
            ContentMarginTop=10,ContentMarginBottom=11});headerCenter.AddChild(headerFrame);
        var header=new GridContainer{Name="BuildDamageHeaderGrid",Columns=2};
        header.AddThemeConstantOverride("h_separation",12);header.AddThemeConstantOverride("v_separation",8);headerFrame.AddChild(header);
        var scroll=new ScrollContainer{Name="BuildDamageScroll",FollowFocus=true,SizeFlagsVertical=SizeFlags.ExpandFill,
            HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};outer.AddChild(scroll);
        var center=new CenterContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};scroll.AddChild(center);
        var frame=new PanelContainer();frame.AddThemeStyleboxOverride("panel",new StyleBoxFlat{
            BgColor=Ink,BorderColor=Edge,BorderWidthTop=1,ShadowColor=new Color("03040a99"),ShadowSize=8,
            ContentMarginLeft=18,ContentMarginRight=18,ContentMarginTop=12,ContentMarginBottom=18});center.AddChild(frame);
        var list=new VBoxContainer{Name="BuildDamageContent"};list.AddThemeConstantOverride("separation",10);frame.AddChild(list);
        var legend=new GridContainer{Name="BuildDamageLegend",SizeFlagsHorizontal=SizeFlags.ExpandFill};
        legend.AddThemeConstantOverride("h_separation",16);legend.AddThemeConstantOverride("v_separation",7);
        var grid=new GridContainer{Name="BuildDamageGrid",SizeFlagsHorizontal=SizeFlags.ExpandFill};
        grid.AddThemeConstantOverride("h_separation",12);grid.AddThemeConstantOverride("v_separation",12);
        void Fit()
        {
            float width=Mathf.Clamp(shade.Size.X-88,232,1040);
            list.CustomMinimumSize=header.CustomMinimumSize=new(width,0);
            grid.Columns=legend.Columns=shade.Size.X>=1000?2:1;
            header.Columns=shade.Size.X>=700?2:1;
            // Equal track widths are part of the shared quantitative ruler,
            // not just equal MaxValue. Set equal card minima at each width.
            float cardWidth=grid.Columns==2?(width-12)/2:width;
            foreach(var child in grid.GetChildren())
                if(child is Control card)card.CustomMinimumSize=new(cardWidth,0);
        }
        shade.Resized+=Fit;Fit();
        Label Copy(Container parent,string label,int size,Color tone,string name="")
        {
            var l=new Label{Text=label,Modulate=tone,AutowrapMode=TextServer.AutowrapMode.WordSmart};
            if(name.Length>0)l.Name=name;
            l.AddThemeFontSizeOverride("font_size",size);l.AddThemeConstantOverride("line_spacing",3);parent.AddChild(l);return l;
        }
        Button Return()
        {
            var b=new Button{Name="BuildDamageBack",Text="←  Back to draft   ·   Esc",CustomMinimumSize=new(190,40),
                SizeFlagsHorizontal=SizeFlags.ShrinkEnd,SizeFlagsVertical=SizeFlags.ShrinkCenter};
            b.AddThemeFontSizeOverride("font_size",16);
            b.AddThemeStyleboxOverride("normal",Box(Panel,Gold));b.AddThemeStyleboxOverride("hover",Box(Panel.Lightened(.1f),Gold));
            b.Pressed+=CloseDamageComparison;return b;
        }
        var intro=new HBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};intro.AddThemeConstantOverride("separation",12);header.AddChild(intro);
        var seal=new Control{CustomMinimumSize=new(54,54),SizeFlagsVertical=SizeFlags.ShrinkCenter};intro.AddChild(seal);
        seal.Draw+=()=>{
            var p=seal.Size*.5f;seal.DrawCircle(p,24,Ink);seal.DrawArc(p,24,-.7f,4.7f,34,Gold,2,true);
            SchoolGlyph.Draw(seal,p,19,journey.ActiveSchool?.Motif??Motif.Star,Gold);
        };
        var headings=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};intro.AddChild(headings);
        var title=Copy(headings,"Skill damage comparison",28,Paper);title.AddThemeFontOverride("font",serif);
        Copy(headings,$"{journey.ReleaseStyleName}   ·   EQUIPPED {(journey.UsingB?"B":"A")} → DRAFT {(useB?"B":"A")}",15,Gold);
        Copy(headings,"Read-only · nothing equipped or saved here.",13,Muted,"BuildDamageReadOnly");
        header.AddChild(Return());
        void Legend(string titleText,string text,string name)
        {
            var block=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};block.AddThemeConstantOverride("separation",3);
            legend.AddChild(block);Copy(block,titleText,13,Gold,name);Copy(block,text,14,Muted);
        }
        Legend(rows.Length>0?$"RAW HIT   /   ALL BARS 0–{sharedMax}":"RAW HIT   /   NO LEARNED ATTACKS",
            "Single primary before foe defenses, situational buffs/perks and splash; not DPS.","BuildDamageScaleLegend");
        Legend("RELEASE   /   QUALIFIED PAIR",
            "First V only (Segunda +20% when shown). Bankai, Vollständig, Final Form excluded. Pair assumes listed condition; alternate forms may rename the base move.","BuildDamageStageLegend");
        list.AddChild(legend);
        if(journey.CombatLevel<journey.Level)Copy(list,$"Level synced to {journey.CombatLevel}; previews use the projected effective points, not the full saved training.",15,Mint);
        list.AddChild(grid);
        foreach(var row in rows)
        {
            var card=new PanelContainer{Name="Damage"+row.Key,SizeFlagsHorizontal=SizeFlags.ExpandFill};
            card.SetMeta("equipped",row.Equipped);card.SetMeta("draft",row.Draft);card.SetMeta("skill_id",row.Id);card.SetMeta("phase",row.Phase);
            card.AddThemeStyleboxOverride("panel",new StyleBoxFlat{BgColor=Panel,BorderColor=Gold.Darkened(.35f),BorderWidthLeft=3,
                ContentMarginLeft=13,ContentMarginRight=13,ContentMarginTop=11,ContentMarginBottom=13});grid.AddChild(card);
            var stack=new VBoxContainer();stack.AddThemeConstantOverride("separation",5);card.AddChild(stack);
            Copy(stack,row.Phase,13,Gold);Copy(stack,row.Name,21,Paper);
            Copy(stack,$"{row.Stat}   ·   {row.Cost} SP   ·   {row.Cooldown:0.#} s cooldown",14,Muted);
            void Measure(string key,string label,int value,Color tone)
            {
                Copy(stack,label,17,tone,key+row.Key);
                var rail=new ProgressBar{Name=key+"Bar"+row.Key,CustomMinimumSize=new(0,7),ShowPercentage=false,MaxValue=sharedMax,Value=value,
                    MouseFilter=MouseFilterEnum.Ignore};
                rail.AddThemeStyleboxOverride("background",new StyleBoxFlat{BgColor=Ink});
                rail.AddThemeStyleboxOverride("fill",new StyleBoxFlat{BgColor=tone});stack.AddChild(rail);
            }
            Measure("Equipped",$"Equipped  {row.Equipped}",row.Equipped,Muted);
            int delta=row.Draft-row.Equipped;
            Color change=delta>0?Mint:delta<0?new Color("ffad9b"):Paper;
            Measure("Draft",$"Draft  {row.Draft}   ·   {delta:+0;-0;0}",row.Draft,change);
            Copy(stack,row.Note,14,Muted);
        }
        if(rows.Length==0)Copy(list,"Awaken to learn attack techniques. Finish the origin trial for the first V finale.",17,Mint);
        else if(!journey.ReleaseUnlocked)Copy(list,"The finale remains locked until your origin release trial is complete.",15,Mint);
        else if(journey.ActiveSchool==null)Copy(list,"Equip a release school in G to compare its qualified pairing payoff.",15,Mint);
        if(journey.ActiveSchool?.Name=="Black Antlers")Copy(list,"Black Antlers finale requires Segunda Etapa; first V finale is unavailable.",15,Mint);
        if(journey.ActiveDiscipline is {} optional)
        {
            if(optional.MinLevel>journey.CombatLevel)Copy(list,$"{optional.Name} is unavailable at synced level {journey.CombatLevel}; its damage is omitted.",15,Mint);
            else if(!journey.TechniqueFor(14).Attack)Copy(list,$"{optional.Name} is a support art, not a direct damage hit; see F1 for its effect.",15,Mint);
        }
        Fit(); // card minima now include every concrete native row
    }
}
