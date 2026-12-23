using BleachRpg.Core.Combat;
using Godot;

namespace Adventure;

internal sealed partial class ClashGauge : Node2D
{
    static readonly Color Gold=new("ffcf7c"), Ivory=new("fffaef"), Mint=new("94efde"), Red=new("ff8d83");
    public ClashProgress Match=null!;
    public string Feedback="";
    public string Pair="";
    public int FeedbackUntil;

    public override void _Draw()
    {
        var viewport=GetViewportRect().Size;
        float scale=Mathf.Min(1,Mathf.Min(viewport.X/740,viewport.Y/620));
        DrawSetTransform(new(viewport.X/2,viewport.Y*.73f),0,new(scale,scale));
        void Box(float x,float y,float w,float h,Color color)=>DrawRect(new(x,y,w,h),color);
        void Caption(string value,float y,int size,Color color)=>
            DrawString(ThemeDB.FallbackFont,new(-330,y),value,HorizontalAlignment.Center,660,size,color);
        Box(-340,-79,680,154,new Color("091321f7"));
        Box(-340,-79,680,2,Gold);
        string title=Match.Ranged?"BEAM STRUGGLE":"WEAPON CLASH";
        string verdict=Match.Tick<FeedbackUntil?Feedback:"Tap X in each gold band";
        Caption(title+"     /     "+verdict,-49,19,!Match.Ready?Red:Ivory);
        Box(-300,-24,600,6,new Color("425061"));
        float unit=600f/Match.Duration;
        foreach(int t in Match.Beats)
        {
            float x=-300+t*unit;
            float w=SwordClashSession.GoodWindowTicks*unit;
            Color color=Match.Scored(t)?Mint:t+SwordClashSession.GoodWindowTicks<Match.Tick?Red:Gold;
            Box(x-w,-30,w*2,18,color.Darkened(.42f));
            Box(x-w*.57f,-30,w*1.14f,18,color);
        }
        Box(-302+Match.Tick*unit,-36,4,30,Colors.White);
        float balance=300+300*Match.Push;
        Box(-300,6,balance,5,Mint);
        Box(-300+balance,6,600-balance,5,Red);
        Box(-1,3,2,11,Colors.White);
        Caption(Match.Ranged?"Hold Shift to pour spirit   ·   14 SP per second":
            "Shift + X for a stronger beat   ·   15% of spirit if above 33 SP",38,16,Mint);
        Caption($"{Pair}      ·      {Mathf.CeilToInt(Match.Spirit)} SP     /     Esc  Concede",61,14,Gold);
    }
}
