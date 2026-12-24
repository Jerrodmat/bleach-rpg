using Godot;

namespace Adventure;

internal sealed partial class ArtsBook
{
    Control? overview;
    Button? overviewToggle;
    Label? detailHint;

    void ToggleArtOverview()
    {
        bool compare=!overview!.Visible;
        overview.Visible=compare;
        detail.Visible=detailHint!.Visible=!compare;
        overviewToggle!.Text=compare?"C   Details":"C   Compare";
    }

    void InstallArtOverview(Label title,Label hint,string[] keys)
    {
        detailHint=hint;
        title.Name="ArtCompareTitle";
        title.Size=new(215,48);
        int points=34;
        while(points>23&&heading.GetStringSize(title.Text,fontSize:points).X>212)points--;
        title.AddThemeFontSizeOverride("font_size",points);
        overviewToggle=Add("C   Compare",263,53,164,43,ToggleArtOverview);
        overviewToggle.Name="ArtCompareToggle";
        overviewToggle.TooltipText="Compare both ranks of all four arts and inspect the moves they affect.";
        overview=new Control{Name="ArtComparison",Size=sheet.Size,Visible=false,MouseFilter=MouseFilterEnum.Ignore};
        sheet.AddChild(overview);
        var view=ArtOverview.Read(state,keys);
        Text(overview,$"{view.Earned} / 8 effects earned    ·    {view.Bound} / {view.Learned} learned arts equipped",
            475,15,575,28,18,Paper).Name="ArtCompareCount";
        Text(overview,view.Next,475,45,575,28,17,accent).Name="ArtCompareNext";
        Text(overview,"Select a link on the right to inspect the art it affects.",
            475,75,575,26,16,Muted).Name="ArtCompareHelp";
        // Two effects line up with their source art in the existing left column.
        for(int i=0;i<4;i++)
        {
            int top=134+i*107;
            Fill(overview,Panel,475,top,575,94);
            Fill(overview,Edge,483,top+46,559,1);
            foreach(var row in view.Rows.AsSpan(i*2,2))
            {
                int y=top+3+(row.Tier-1)*47;
                string suffix=row.Id+"_"+row.Tier;
                Text(overview,$"R{row.Tier}   {row.State}",486,y,103,40,16,row.Earned?accent:Muted)
                    .Name="ArtCompareState"+suffix;
                Text(overview,row.Effect,596,y,row.Target==0?441:329,40,16,row.Earned?Paper:Muted)
                    .Name="ArtCompareEffect"+suffix;
                if(row.Target==0)continue;
                int target=row.Target;
                var button=new Button{Name="ArtCompareLink"+suffix,Text=row.Link,
                    Position=new(932,y+2),Size=new(109,36),MouseDefaultCursorShape=CursorShape.PointingHand,
                    TooltipText=Learned(target)?"Inspect "+NameOf(target)+" in Details. Use F1 there to edit the hotbar.":
                        "Preview "+NameOf(target)+" · Unlock at "+Gate(target)};
                button.AddThemeFontSizeOverride("font_size",16);
                button.AddThemeStyleboxOverride("normal",Style(Ink,row.Link=="Unbound"?Gold:Edge));
                button.AddThemeStyleboxOverride("hover",Style(new("34455b"),accent));
                button.AddThemeStyleboxOverride("pressed",Style(Ink,Gold));
                button.Pressed+=()=>Inspect(target);
                overview.AddChild(button);
            }
        }
    }
}
