using Godot;

namespace Adventure;

public partial class Expedition
{
    // Two commuters visit the market after their shifts. Keep their routes
    // anchored to the stalls, independent of the nearest sidewalk block.
    static readonly FootTraffic[] MarketWalks=[
        new(false,-32.6f,-88,-74,1.2f,5,11),
        new(false,-39.4f,-95,-81,1.4f,4,4)
    ];
    readonly List<Actor> vendors=[];

    void BuildStalls()
    {
        vendors.Clear();
        if(duel||j.Realm!=0)return;
        void Counter(Vector3 pos,Look appearance)
        {
            var vendor=new Actor(worldActors,0,"",look:appearance){Pos=pos};
            vendor.Rig.WeaponSocket.Hide();
            vendor.Tag.Hide();
            vendor.Root.Hide();
            vendors.Add(vendor);
        }
        Counter(new(-29.2f,0,-74),new Look(6,6,1,Fabric:7,Pigment:1,Build:Look.Broad));
        Counter(new(-42.8f,0,-81),new Look(2,6,0,Fabric:2,Accent:10,Female:true));
    }

    void TickStalls(float dt,float hour)
    {
        foreach(var vendor in vendors){
            var offset=body.Position-vendor.Pos;
            bool open=hour is >=12 and <23 && offset.LengthSquared()<40*40;
            if(!open){
                if(vendor.Root.Visible)vendor.Root.Hide();
                continue;
            }
            bool entering=!vendor.Root.Visible;
            var towardAisle=Vector3.Right*MathF.Sign(-36-vendor.Pos.X);
            var facing=offset.LengthSquared()<20 && offset.Dot(towardAisle)>0 ? offset : towardAisle;
            vendor.Root.Rotation=Vector3.Up*Mathf.LerpAngle(vendor.Root.Rotation.Y,Facing(facing),entering?1:dt*7);
            if(entering){
                vendor.Root.Show();
                vendor.Root.ResetPhysicsInterpolation();
            }
            vendor.Pose(WorldTime+vendor.Pos.X+45,dt,false);
        }
    }

    int? NearbyStall()
    {
        if(duel||j.Realm!=0||practice!=null)return null;
        for(int i=0;i<vendors.Count;i++){
            var vendor=vendors[i];
            var offset=body.Position-vendor.Pos;
            if(vendor.Root.Visible && offset.LengthSquared()<12 &&
                offset.X*MathF.Sign(-36-vendor.Pos.X)>1)return i;
        }
        return null;
    }

    void TalkStall(int index)
    {
        bool soup=index==0;
        string remark=j.VisitedTownSite(1) ? "There it is again. That last beat makes the bowls dance." :
            "The drummer went home an hour ago. Walk up to the stage and listen.";
        var list=Menu(soup?"Lantern market   /   Ramen stand":"Lantern market   /   Melon seller",
            "“"+remark+"”\n\n"+(soup?"The first bowl is on the house.":"Try a slice straight from the ice box."));
        if(drinkReady>time)Button(list,$"Next serving   ·   {Mathf.CeilToInt(drinkReady-time)} s",Close);
        else Button(list,soup?"Shoyu ramen   ·   +25 HP":"Chilled melon   ·   +35 SP",()=>TakeDrink(soup,index));
        Button(list,"Mark the drum",()=>SetTownPin(StampSites[1].Name,StampSites[1].Point));
        Button(list,"Leave",Close);
    }
}
