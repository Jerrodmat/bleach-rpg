using Godot;
namespace Adventure;

public partial class Expedition
{
    void DrawParty()
    {
        if(partyStrip is not {} strip||!PartyJoined||hud.Sensing||panel!=null)return;
        var screen=strip.GetViewportRect().Size;
        float scale=Mathf.Min(screen.X/1120,screen.Y/610);
        scale=Mathf.Min(scale,Mathf.Max(1,Mathf.Min(screen.X/1440,screen.Y/900)));
        strip.DrawSetTransform(new Vector2(22,220)*scale,0,Vector2.One*scale);
        Color gold=seatTone[0],ink=new("081322d9");
        void Caption(int x,int y,string text,Color tint,int width=245)=>
            strip.DrawString(ThemeDB.FallbackFont,new(x,y),text,HorizontalAlignment.Left,width,14,tint);
        string Distance(Vector3 pos){
            var d=Flat(pos-body.Position).Rotated(Vector3.Up,-yaw);
            int dir=Mathf.PosMod(Mathf.RoundToInt(Mathf.Atan2(d.X,-d.Z)*4/Mathf.Pi),8);
            return $"{"↑↗→↘↓↙←↖"[dir]} {Mathf.RoundToInt(d.Length())} m";
        }
        int count=companions.Count;
        int h=48+36*(count-1)+(rallyFlag==null?0:22);
        strip.DrawRect(new Rect2(0,0,264,h),ink);
        Caption(10,17,$"O   PARTY    /    {count} of 4",gold);
        Caption(174,17,PartyReady?"Ready":"Forming",PartyReady?cyan:Colors.White);
        int top=24;
        foreach(var (id,m) in companions.OrderBy(kv=>seats.Number(kv.Key))){
            if(id==LocalId)continue;
            var tint=seatTone[seats.Number(id)];
            Caption(10,top+15,(m.Ready?"◆  ":"◇  ")+m.Name,tint,145);
            Caption(169,top+15,Distance(m.Position),Colors.White);
            strip.DrawRect(new Rect2(11,top+21,238,4),new Color("32435b"));
            strip.DrawRect(new Rect2(11,top+21,238*m.Hp/m.MaxHp,4),m.Hp<m.MaxHp*.3f?new Color("ff8f86"):tint);
            top+=36;
        }
        if(rallyFlag!=null){
            Caption(10,top+15,"Regroup   /   "+Distance(rallyFlag.Position),gold);
            top+=22;
        }
        Caption(10,top+15,partyClock<aidAvailable?$"Y   Aid   {Mathf.CeilToInt(aidAvailable-partyClock)} s":"Y   Aid   12 m",cyan);
        Caption(169,top+15,"U   Rally",gold);
    }
}
