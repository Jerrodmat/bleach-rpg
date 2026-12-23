using Godot;

namespace Adventure;

public partial class Expedition
{
    readonly record struct Destination(string Name,Vector3 Point);
    Destination? townPin;
    float TownClock=>WorldTime+(Online?0:world.LocalTimeOffset);
    static readonly Vector3 RiverLookout=new(256,0,6);
    string DistrictLabel(Vector3 point)
    {
        if(j.Realm==1)return point switch{
            {X:<-192 or >192} or {Z:<-192 or >192} => "Rukongai",
            {X:<-12 and >-64,Z:<-66 and >-127} => "Sōkyoku Hill",
            {Z:<-158} => "Seireitei  /  North gate",
            {X:>13 and <62,Z:<-13 and >-63} => "Division courtyard",
            _=>"Seireitei    ·    Z  Map"
        };
        if(j.Realm==2)return point switch{
            {X:>-64 and <64,Z:<-106 and >-193}=>"Las Noches",
            {X:>10 and <64,Z:<-64 and >-108}=>"Leviathan Ribs",
            {X:<-14 and >-64,Z:<-14 and >-64}=>"Quartz Hollow",
            _=>"Hueco Mundo    ·    Z  Map"
        };
        var block=WorldLayout.CellAt(point.X,point.Z);
        return point switch {
        {X:<-138 and >-191,Z:>9 and <62} => "West shrine",
        {X:<-10 and >-62,Z:<-65 and >-118} => "Lantern market",
        {X:>138 and <191,Z:>-62 and <-10} => "Riverside ballpark",
        {X:>=192 and <320} => "Karakura  /  Riverwalk",
        {X:<-128 and >-193,Z:<-128 and >-193} => "Karakura High",
        {X:>40 and <57} => "Karakura  /  Rail line",
        {X:>-64 and <64,Z:>64 and <150} => "Karakura  /  Clinic",
        {X:>-30 and <30,Z:<-12 and >-64} => "Shopping arcade",
        _ => TownPlan.Quarter(block.X,block.Z) switch {
            TownQuarter.Heights=>"Karakura Heights",
            TownQuarter.OldTown=>"Old Karakura",
            TownQuarter.Industrial=>"East workshops",
            TownQuarter.Campus=>"School district",
            TownQuarter.Market=>"Market district",
            TownQuarter.Riverside=>"West riverbank",
            TownQuarter.Residential=>"South Karakura",
            _=>"Karakura Town    ·    Z  Map"
        }};
    }

    void SetTownPin(string name,Vector3 point)
    {
        townPin=new(name,point);
        Close();
        Notify(name+"   ·   Hold Q to follow the green signal");
    }

    void CheckTownPin()
    {
        if(townPin is not {} target || target.Point.DistanceSquaredTo(body.Position)>12.25f)return;
        townPin=null;
        Notify("Arrived   ·   "+target.Name);
    }

    void OpenTownMap()=>ShowDistrictMap(false);
    void OpenFieldMap()=>ShowDistrictMap(true);
    void ShowDistrictMap(bool fields)
    {
        if(duel)return;
        bool town=j.Realm==0;
        bool society=j.Realm==1;
        var trail=RealmVisits.For(j.Realm);
        string title=town?"Karakura Town":society?"Soul Society":"Hueco Mundo";
        Close();
        Input.MouseMode=Input.MouseModeEnum.Visible;
        var shade=new ColorRect{Color=new("050d18db"),Name="KarakuraMap"};
        panel=shade;
        menus.AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var sheet=new Control{Size=new(1110,650)};
        shade.AddChild(sheet);
        void Fit(){
            var scale=Mathf.Min(shade.Size.X/1150,shade.Size.Y/690);
            sheet.Scale=Vector2.One*scale;
            sheet.Position=(shade.Size-sheet.Size*scale)*.5f;
        }
        shade.Resized+=Fit;Fit();
        Destination[] stops=fields?new[]{District.Haven,District.Station,District.Danger}
            .Select(site=>new Destination(site.Name,Center(site))).ToArray():town?[
            new("Nao  /  Crossing",mentorPos),
            new("Route 7  /  Crossing",BusPoints[0]),
            new("Urahara Shop",ShopCounter),
            new("Shopping arcade",new(0,0,-44)),
            new("West road vending",BusPoints[2]),
            new("School bus stop",BusPoints[1]),
            j.ChimeStep==1?new("School roof",SchoolChime):new("School roof stairs",new(-181,0,-135)),
            new("Clinic bus stop",BusPoints[3]),
            new("River bridge",RiverLookout),
            .. StampSites
        ]:[
            new("Nao  /  Crossing",mentorPos),
            .. trail.Select(v=>new Destination(v.Name,v.Point)),
            new(Settlement.All.First(p=>p.Realm==j.Realm).Name,PostPosition(Settlement.All.First(p=>p.Realm==j.Realm))),
            new(society?"Rukongai  /  Outer road":"West dunes",society?new(-211,0,0):new(-128,0,0)),
            new(society?"Hill stairs":"East dunes",society?new(-49,0,-76):new(128,0,0))
        ];
        var mint=new Color("85f3cd");
        var gold=new Color("ffd896");
        var paper=new Color("f4f3eb");
        var font=ThemeDB.FallbackFont;
        Vector2 Project(Vector3 v)=>fields?
            (town?new Vector2(303,361):society?new Vector2(376,443):new Vector2(376,270))+new Vector2(v.X,v.Z)*(town?1.01f:1.24f):
            town?new(324+v.X*1.32f,368+v.Z*1.32f):new(399+v.X*1.58f,444+v.Z*1.58f);
        Vector2 ClampToMap(Vector2 v)=>v.Clamp(new Vector2(41,120),new Vector2(711,556));
        void Text(string text,float x,float y,int size,Color color)=>
            sheet.DrawString(font,new(x,y),text,HorizontalAlignment.Left,-1,size,color);
        void Box(float x,float y,float w,float h,string fill)=>sheet.DrawRect(new(x,y,w,h),new Color(fill));
        void Pin(int i){
            var stop=stops[i];SetTownPin(stop.Name,stop.Point);
        }
        void FieldTerrain(){
            if(town){
                for(int i=0;i<32;i++)for(int k=0;k<21;k++){
                    float x=31+21.55f*i,y=109+k*22;
                    if(x>500&&x<604)continue;
                    Box(x,y,17,17,(i+k)%3==0?"405360":"364b56");
                }
                Box(497,105,118,466,"33584f");
                Box(539,105,46,466,"2e7193");
                for(int k=-1;k<=1;k++)Box(496,355+k*129,120,12,"71919b");
                Box(348,105,6,466,"121f2c");
                for(int k=108;k<569;k+=10)Box(347,k,8,3,"a19f90");
                Box(112,170,58,58,"615453");
                Box(176,426,61,61,"3d6659");
                for(int k=0;k<4;k++)Box(629+17*k,300,12,47,k%2==0?"694f48":"555355");
                Text("SCHOOL",115,190,12,paper);
                Text("RAIL",359,133,12,paper);
                Text("RIVER",544,133,12,paper);
            }else if(society){
                for(int i=0;i<21;i++)for(int k=0;k<19;k++)
                    Box(38+i*32,113+k*24,23,16,(i+k)%3==0?"524942":"5a5144");
                Box(134,201,484,370,"b2a788");
                Box(141,208,470,363,"3c3940");
                for(int i=0;i<6;i++)for(int k=0;k<5;k++){
                    float x=146+i*79,y=213+k*79;
                    Box(x,y,65,Mathf.Min(65,569-y),"615747");
                    for(int row=0;row<3;row++)if(y+row*19<548)Box(x+5,y+5+row*19,55,14,"726855");
                }
                sheet.DrawCircle(new(330,329),34,new("476353"));
                Text("RUKONGAI",155,153,13,paper);
                Text("SŌKYOKU",296,333,13,paper);
                Text("SEIREITEI",463,363,14,paper);
            }else{
                for(int k=0;k<21;k++){
                    Vector2 last=new(32,128+20*k);
                    for(int i=1;i<=43;i++){
                        Vector2 p=new(32+16*i,128+20*k+14*Mathf.Sin(k*.7f+i*.21f));
                        sheet.DrawLine(last,p,new("384660"),1,true);
                        last=p;
                    }
                }
                Box(138,105,476,38,"556883");
                Box(143,105,466,33,"314160");
                for(int i=0;i<9;i++)sheet.DrawCircle(new(139+59*i,142),8,new("91a6c5"));
                Text("LAS NOCHES",334,128,13,paper);
                Text("WHITE DUNES",481,469,13,paper);
                for(int i=0;i<6;i++)sheet.DrawArc(new(410+i*10,190-i*4),19+i,3.6f,5.6f,14,new("93a6bc"),2,true);
            }
        }
        void Paint(){
            Box(0,0,1110,650,"101c28");
            Box(0,0,1110,3,"8edcce");
            Text(title,28,49,29,paper);
            Text(fields?"FIELD SITES    /    NORTH UP":town?"CENTRAL DISTRICTS    /    NORTH UP":society?"SEIREITEI    /    NORTH UP":"WHITE DESERT    /    NORTH UP",30,79,14,mint);
            if(town){
                Text(TownPlan.Clock(TownClock),269,46,21,gold);
                if(!fields)Text($"Stamp rally   ·   {j.TownVisits} / 3",257,79,15,paper);
            }
            Text(fields?District.Story:"Select a destination",754,48,23,gold);
            Text("Hold Q in the field to follow your pin.",754,79,15,paper);
            Box(28,105,696,466,"253846");
            if(fields){
                var origin=Project(Vector3.Zero);
                var roads=new Color(town?"4e6570":society?"837867":"435577");
                Box(28,105,696,466,town?"293b46":society?"413f39":"1d2740");
                FieldTerrain();
                for(int n=-4;n<=4&&(town||society);n++){
                    var grid=Project(new(128*n,0,128*n));
                    float width=n==0?7:2;
                    if(grid.X>32&&grid.X<720)sheet.DrawLine(new(grid.X,105),new(grid.X,571),roads,width);
                    if(grid.Y>109&&grid.Y<568)sheet.DrawLine(new(28,grid.Y),new(724,grid.Y),roads,width);
                }
                sheet.DrawCircle(origin,5,paper);
                Text("CROSSING",origin.X+10,origin.Y-12,12,paper);
                for(int n=0;n<3;n++){
                    var spot=Project(stops[n].Point);
                    var color=n==0?mint:n==1?gold:Calm?mint:new Color("ff977d");
                    sheet.DrawCircle(spot,23,new Color(color,.18f));
                    sheet.DrawCircle(spot,23,color,false,1.5f,true);
                    float width=font.GetStringSize(stops[n].Name,HorizontalAlignment.Left,-1,14).X;
                    float left=Mathf.Clamp(spot.X-width/2,36,716-width);
                    Box(left-6,spot.Y+28,width+12,22,"12232df0");
                    Text(stops[n].Name,left,spot.Y+44,14,paper);
                }
                Text("Restore 8 HP/s and double SP regen",761,177,15,mint);
                Text(j.HasDeed(0)?"Protection active   ·   Hazard halved":"Help "+District.Worker+" to halve the hazard",761,261,15,gold);
                Text(Calm?$"Calm for {PeaceLeft}s":HazardText,761,345,15,Calm?mint:new Color("ffae92"));
                Text("Guards detect every race and rank.",755,384,16,paper);
                Text("Defeat both, then use E at the center.",755,408,16,paper);
                Text("Return to "+District.Keeper+" after helping both sites.",755,432,15,paper);
                Text(j.NextDeed==3?"Rescue complete":("Next   /   "+Site(j.NextDeed).Name),755,490,17,mint);
            }else if(town){
            for(int i=0;i<32;i++)for(int k=0;k<21;k++){
                float x=30+21.55f*i,y=109+k*22;
                if(x>575&&x<704)continue;
                Box(x,y,16,16,(i+k)%4==0?"344853":"30434e");
            }
            Box(577,105,130,466,"34574e");
            Box(633,105,57,466,"2e7193");
            Box(73,114,78,75,"495865");
            for(int n=-1;n<=2;n++){
                if(n!=2)Box(317+n*128*1.32f,105,14,466,"627078");
                if(n<2)Box(28,361+n*128*1.32f,696,14,"627078");
            }
            Box(384,105,6,466,"121f2c");
            for(int i=108;i<569;i+=10)Box(383,i,8,3,"a19f90");
            Text("SCHOOL",79,134,12,paper);
            Text("RAIL",400,138,12,paper);
            Text("RIVER",639,138,12,paper);
            Box(74,384,67,64,"416653");
            Box(243,214,67,67,"714446");
            Box(507,287,66,66,"446b56");
            Text("SHRINE",76,472,12,paper);
            Text("MARKET",252,275,12,paper);
            Text("FIELD",525,306,12,paper);
            }else if(society){
                Box(28,105,696,466,"464230");
                Box(90,135,618,436,"c7b89b");
                Box(97,142,604,429,"353945");
                for(int x=0;x<6;x++)for(int z=0;z<4;z++){
                    float a=104+x*101,b=150+z*101;
                    Box(a,b,84,84,"605649");
                    for(int row=0;row<3;row++)Box(a+6,b+7+row*25,72,18,"787161");
                }
                Box(32,437,687,14,"cfc6aa");
                Box(392,108,14,453,"cfc6aa");
                for(int r=42;r>=10;r-=8)sheet.DrawCircle(new(342,283),r,new("52715d"),true,-1,true);
                Text("SŌKYOKU",265,254,13,paper);
                Text("SEIREITEI",489,405,16,paper);
                Text("RUKONGAI",105,126,13,paper);
            }else{
                Box(28,105,696,466,"1d2740");
                for(int line=0;line<21;line++){
                    var last=new Vector2(32,128+20*line);
                    for(int n=1;n<=43;n++){
                        var p=new Vector2(32+16*n,128+20*line+14*Mathf.Sin(line*.7f+n*.21f));
                        sheet.DrawLine(last,p,new("384660"),1,true);
                        last=p;
                    }
                }
                Box(87,133,606,145,"8392ac");
                Box(96,142,588,129,"384660");
                for(int x=0;x<9;x++)sheet.DrawCircle(new(95+74*x,267),12,new("91a6c5"),true,-1,true);
                Box(306,151,186,110,"8994a4");
                Box(312,157,174,98,"242e46");
                Text("LAS NOCHES",349,230,16,paper);
                Text("WHITE DUNES",277,524,15,paper);
                for(int i=0;i<7;i++)sheet.DrawArc(new(463+i*12,331-i*6),25+i*1.8f,3.6f,5.6f,14,new("93a6bc"),2,true);
            }
            var playerPos=Project(body.Position);
            var here=ClampToMap(playerPos);
            if(townPin is {} pin)
                sheet.DrawDashedLine(here,ClampToMap(Project(pin.Point)),mint,2,6);
            for(int i=0;i<stops.Length;i++){
                var pos=Project(stops[i].Point);
                bool selected=townPin?.Point==stops[i].Point;
                sheet.DrawCircle(pos,14,new Color("0d1a2c"),true,-1,true);
                bool complete=fields?j.HasDeed((i+2)%3):town?i>=9&&j.VisitedTownSite(i-9):i>0&&i<=j.RealmVisitStep(j.Realm);
                sheet.DrawCircle(pos,11,selected?mint:complete?new Color("acd7ff"):gold,true,-1,true);
                Text((i+1).ToString(),pos.X-(i>8?8:4.5f),pos.Y+5,14,new("132134"));
            }
            if(!stops.Any(site=>Project(site.Point).DistanceSquaredTo(here)<144))
                sheet.DrawCircle(here,6,mint,true,-1,true);
            sheet.DrawCircle(here,17,mint,false,1.5f,true);
            var dir=new Vector2(Forward.X,Forward.Z);
            sheet.DrawLine(here+dir*9,here+dir*21,mint,3,true);
            Text(playerPos==here?"●   You":"●   You are beyond this map",28,612,16,mint);
            Text(townPin is {} current?"Tracking   /   "+current.Name:"No waypoint selected",329,612,16,paper);
        }
        sheet.Draw+=Paint;
        if(Online){
            var timer=new Godot.Timer{WaitTime=.1,Autostart=true};
            timer.Timeout+=sheet.QueueRedraw;
            sheet.AddChild(timer);
        }
        void AddButton(string caption,int x,int y,int w,Action click,int h=41){
            var b=new Godot.Button{Text=caption,Position=new(x,y),Size=new(w,h),MouseDefaultCursorShape=Control.CursorShape.PointingHand};
            b.AddThemeStyleboxOverride("normal",new StyleBoxFlat{BgColor=new("213447"),BorderWidthLeft=2,BorderColor=new("4f7f86")});
            b.Pressed+=click;
            sheet.AddChild(b);
        }
        AddButton(fields?"Central map":"Field sites",400,30,143,fields?OpenTownMap:OpenFieldMap);
        for(int i=0;i<stops.Length;i++){
            int index=i;
            AddButton($"{i+1}    {stops[i].Name}",754,105+i*(fields?84:town?36:46),328,()=>Pin(index),town&&!fields?32:41);
        }
        if(town&&!Online)AddButton("Pass the time",558,30,166,WaitInTown);
        if(fields){
            if(j.NextDeed<3)AddButton("Mark next stop",754,512,328,()=>MarkField(j.NextDeed));
        }else if(town){
            AddButton("The last bus",754,541,155,OpenTownGuide);
            AddButton("Wind chime",922,541,160,OpenChimeGuide);
        }else{
            int step=j.RealmVisitStep(j.Realm);
            AddButton((society?"The unwritten return":"Rain under bone")+$"   ·   {step} / 3",754,465,328,()=>Pin(1+Math.Min(step,2)));
            AddButton("Mark realm gate",754,519,328,()=>SetTownPin("Realm gate",gatePos));
        }
        AddButton("Clear pin",754,590,155,()=>{
            if(townPin==null)return;
            townPin=null;
            Notify("Map pin cleared");
            sheet.QueueRedraw();
        });
        AddButton("Esc    Return",922,590,160,Close);
        sheet.GuiInput+=e=>{
            if(e is not InputEventMouseButton{Pressed:true,ButtonIndex:MouseButton.Left} mouse)return;
            for(int i=0;i<stops.Length;i++)if(Project(stops[i].Point).DistanceSquaredTo(mouse.Position)<15*15){Pin(i);break;}
        };
    }
}
