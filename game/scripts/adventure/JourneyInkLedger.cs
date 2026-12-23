using Godot;

namespace Adventure;

public partial class Expedition
{
    // The two real books share a scalable ink ledger shell. No fixed-page
    // scaling: readable native fonts/buttons, scroll at all viewport sizes.
    VBoxContainer LedgerShell(string name,string title,string subtitle,out ColorRect surface)
    {
        Close();Input.MouseMode=Input.MouseModeEnum.Visible;
        var shade=new ColorRect{Name=name,Color=new("060a12ed")};
        surface=shade;menus.AddChild(shade);panel=shade;
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var scroll=new ScrollContainer{Name="LedgerScroll",FollowFocus=true,
            HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        shade.AddChild(scroll);scroll.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        scroll.OffsetLeft=12;scroll.OffsetRight=-12;scroll.OffsetTop=12;scroll.OffsetBottom=-12;
        var center=new CenterContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        scroll.AddChild(center);
        var frame=new PanelContainer();
        frame.AddThemeStyleboxOverride("panel",new StyleBoxFlat{
            BgColor=new Color("111925"),BorderColor=new Color("b48b59"),BorderWidthTop=3,
            ShadowColor=new Color("03040a99"),ShadowSize=12,ContentMarginLeft=20,
            ContentMarginRight=20,ContentMarginTop=18,ContentMarginBottom=20});
        center.AddChild(frame);
        var list=new VBoxContainer{Name="LedgerContent"};list.AddThemeConstantOverride("separation",12);
        frame.AddChild(list);
        void Fit()=>list.CustomMinimumSize=new(Mathf.Clamp(shade.Size.X-92,232,1080),0);
        shade.Resized+=Fit;Fit();
        var top=new HBoxContainer();top.AddThemeConstantOverride("separation",12);list.AddChild(top);
        top.AddChild(LedgerSeal("LedgerCrest",SpiritTone.Lightened(.35f),j.ActiveSchool?.Motif??Motif.Bell,58));
        var words=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        words.AddThemeConstantOverride("separation",4);top.AddChild(words);
        var h=LedgerText(words,title,29,"fff2db");
        h.AddThemeFontOverride("font",menuHeading);
        LedgerText(words,subtitle,15,"b9c9dc");
        return list;
    }

    static Label LedgerText(VBoxContainer parent,string text,int size,string color)
    {
        var label=new Label{Text=text,Modulate=new Color(color),AutowrapMode=TextServer.AutowrapMode.WordSmart};
        label.AddThemeFontSizeOverride("font_size",size);
        label.AddThemeConstantOverride("line_spacing",3);
        parent.AddChild(label);return label;
    }

    static GridContainer LedgerColumns(VBoxContainer list,ColorRect surface)
    {
        var grid=new GridContainer{Name="LedgerColumns",SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        grid.AddThemeConstantOverride("h_separation",12);grid.AddThemeConstantOverride("v_separation",12);
        list.AddChild(grid);
        void Fit()=>grid.Columns=surface.Size.X>=1000?2:1;
        surface.Resized+=Fit;Fit();
        return grid;
    }

    static VBoxContainer LedgerColumn(GridContainer grid,string name)
    {
        var column=new VBoxContainer{Name=name,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        column.AddThemeConstantOverride("separation",9);grid.AddChild(column);
        return column;
    }

    static Control LedgerSeal(string name,Color color,Motif motif,int size)
    {
        var tile=new Control{Name=name,CustomMinimumSize=Vector2.One*size,
            SizeFlagsHorizontal=Control.SizeFlags.ShrinkCenter,SizeFlagsVertical=Control.SizeFlags.ShrinkCenter,
            MouseFilter=Control.MouseFilterEnum.Ignore};
        tile.Draw+=()=>{
            var p=tile.Size*.5f;
            float r=Mathf.Min(tile.Size.X,tile.Size.Y)*.43f;
            tile.DrawCircle(p,r,new Color("070c15"));
            // Broken concentric ink rings, brush slash, tiny vermilion seal.
            // The motif itself is this game's existing school glyph.
            tile.DrawArc(p,r, -.75f,2.20f,24,color.Darkened(.18f),2.1f,true);
            tile.DrawArc(p,r,2.38f,5.28f,24,color.Darkened(.48f),1.2f,true);
            tile.DrawArc(p,r*.78f,.28f,5.82f,28,new Color(color,.27f),1,true);
            tile.DrawLine(p+new Vector2(-r*.88f,r*.67f),p+new Vector2(r*.95f,-r*.87f),
                new Color(color,.18f),2.3f,true);
            SchoolGlyph.Draw(tile,p,r*.57f,motif,color.Lightened(.12f));
            tile.DrawRect(new Rect2(p+new Vector2(r*.65f,r*.55f),new Vector2(4,4)),new Color("b6534d"));
        };
        tile.Resized+=tile.QueueRedraw;return tile;
    }

    static VBoxContainer LedgerCard(Container parent,string caption,string color,Motif motif,string name)
    {
        var frame=new PanelContainer{Name=name,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        frame.AddThemeStyleboxOverride("panel",new StyleBoxFlat{
            BgColor=new Color("192331"),BorderColor=new Color(color),BorderWidthLeft=3,
            BorderWidthBottom=1,ContentMarginLeft=13,ContentMarginRight=13,
            ContentMarginTop=11,ContentMarginBottom=13});
        parent.AddChild(frame);
        var body=new VBoxContainer();body.AddThemeConstantOverride("separation",6);frame.AddChild(body);
        var row=new HBoxContainer();row.AddThemeConstantOverride("separation",8);body.AddChild(row);
        row.AddChild(LedgerSeal(name+"Seal",new Color(color),motif,34));
        var words=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,
            SizeFlagsVertical=Control.SizeFlags.ShrinkCenter};
        row.AddChild(words);LedgerText(words,caption,15,color);
        return body;
    }

    static void LedgerProgress(VBoxContainer parent,string name,int done,int total,Color tone)
    {
        if(total<2)return;
        var bar=new Control{Name=name,CustomMinimumSize=new(0,12),MouseFilter=Control.MouseFilterEnum.Ignore};
        bar.SetMeta("done",done);bar.SetMeta("total",total);parent.AddChild(bar);
        bar.Draw+=()=>{
            int segments=Math.Min(total,12);
            float stride=bar.Size.X/segments;
            float fraction=Mathf.Clamp((float)done/total,0,1);
            for(int n=0;n<segments;n++)
            {
                var rect=new Rect2(n*stride,2,Mathf.Max(0,stride-3),7);
                bar.DrawRect(rect,new Color("0b1019"));
                bar.DrawRect(rect,new Color(tone,.24f),false,1);
                float fill=Mathf.Clamp(fraction*segments-n,0,1);
                if(fill>0)bar.DrawRect(new Rect2(rect.Position,new Vector2(rect.Size.X*fill,rect.Size.Y)),tone);
            }
        };
        bar.Resized+=bar.QueueRedraw;
    }

    void LedgerRealmTrail(VBoxContainer parent)
    {
        var realms=new GridContainer{Name="RealmTrail",Columns=3};
        realms.AddThemeConstantOverride("h_separation",4);parent.AddChild(realms);
        string[] names=["Karakura","Seireitei","Hueco Mundo"];
        Motif[] motifs=[Motif.Bell,Motif.Petal,Motif.Bone];
        for(int realm=0;realm<3;realm++)
        {
            var column=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
            realms.AddChild(column);
            bool done=j.Cleared>realm,open=j.CanTravel(realm);
            var color=new Color(done?"89dfd4":open?"f4c574":"667584");
            column.AddChild(LedgerSeal("RealmSeal"+realm,color,motifs[realm],34));
            var name=LedgerText(column,names[realm],13,done?"b4f5e1":"d8e4ee");
            name.HorizontalAlignment=HorizontalAlignment.Center;
            var status=LedgerText(column,done?"Cleared":open?"Open":"Sealed",12,done?"89dfd4":"9aaabf");
            status.HorizontalAlignment=HorizontalAlignment.Center;
        }
    }

    void LedgerHotbar(VBoxContainer parent,int[] ids,string name,BattleSet? set=null)
    {
        var grid=new GridContainer{Name=name,Columns=5};grid.AddThemeConstantOverride("h_separation",4);
        grid.AddThemeConstantOverride("v_separation",4);parent.AddChild(grid);
        var school=set==null?j.ActiveSchool:j.SetSchool(set);
        var technique=set==null?j.ActiveDiscipline:j.SetTechnique(set);
        // Exactly ten displayed slots; no mutation or binding on this overview.
        for(int slot=0;slot<ids.Length;slot++)
        {
            int n=slot,id=ids[slot];
            string move=id switch{0=>"Empty",>=1 and <=4=>j.Skill(id),11 when school!=null=>school.Starter.Name,
                12 when school!=null=>school.Finale.Name,14=>technique?.Name??"Race technique",
                _=>j.TechniqueName(id)};
            var tile=new Control{Name=$"Key{n}",CustomMinimumSize=new(38,40),
                SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,TooltipText=Journey.KeyLabel(n)+" · "+move,
                MouseFilter=Control.MouseFilterEnum.Pass};
            tile.SetMeta("skill_id",id);grid.AddChild(tile);
            tile.Draw+=()=>{
                var mid=tile.Size*.5f;var rect=new Rect2(0,0,tile.Size.X,tile.Size.Y);
                var paper=new Color("e5dcc7");var edge=new Color("384b5e");
                tile.DrawRect(rect,new Color("101723"));tile.DrawRect(rect,edge,false,1);
                tile.DrawString(ThemeDB.FallbackFont,new Vector2(4,12),Journey.KeyLabel(n),fontSize:11,modulate:paper);
                if(id>0)
                {
                    Color tint=SpiritTone.Lightened(.4f);
                    if(id<=4&&!j.LearnedSkill(id))tint=tint.Darkened(.55f);
                    SkillGlyph.Draw(tile,mid+Vector2.Down*3,13,j.Route,id,tint,id==14?technique?.Motif:school?.Motif);
                }
                else tile.DrawLine(mid-new Vector2(5,0),mid+new Vector2(5,0),new Color("64748a"),1.5f,true);
            };
            tile.Resized+=tile.QueueRedraw;
        }
    }
}
