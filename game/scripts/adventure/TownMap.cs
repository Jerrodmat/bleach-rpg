using Godot;

namespace Adventure;

public partial class Expedition
{
    // Static destinations keep their original two-argument behavior.
    // A voluntary Name Trail resident pin also retains the exact scene it
    // was requested for; a different pin naturally replaces it.
    readonly record struct Destination(string Name,Vector3 Point,int NameRoad=-1,
        int NameRealm=-1,NameTrailStage NameStage=NameTrailStage.Offered,int ArrowRoad=-1);
    Destination? townPin;
    readonly record struct PinApproach(Vector3 Point,string Hint,string Caption="Via stairs");

    // Route only the known, physically verified approaches for existing goals.
    // The selected destination remains the quest itself, not a temporary pin.
    // No pathfinding, movement, quest credit or teleport is performed here.
    PinApproach MapApproach(Destination selected)
    {
        var goal=selected.Point;
        if(PaleCourtGateApproach(goal) is {} gate)return gate;
        var p=body.Position;
        if(j.Realm!=0 || Flying || AirWalking ||
            (!goal.IsEqualApprox(SchoolChime) && (j.Route!=2 || !goal.IsEqualApprox(EchoSite))))
            return new(goal,"");
        const float x=-180.8f,startZ=-137f,run=19,rise=13;
        // Roof and west landing are already on the upper walkable plane.
        if(p.Y>=12.85f && p.X>=-182.65f && p.X<=-138.9f &&
            p.Z>=-158.1f && p.Z<=-140.5f)return new(goal,"");
        float stairY=rise*Mathf.Clamp((startZ-p.Z)/run,0,1);
        bool onAscent=Mathf.Abs(p.X-x)<=1.45f && p.Z>=-156.8f && p.Z<=-135.3f &&
            Mathf.Abs(p.Y-stairY)<=1.1f;
        return onAscent
            ? new(new Vector3(x,rise,-156.75f),"Climb the west stairs")
            : new(new Vector3(x,0,-135.7f),"Go to the west stair entrance");
    }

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

    void SetTownPin(string name,Vector3 point)=>SetTownPin(new(name,point));

    void SetTownPin(Destination destination)
    {
        townPin=destination;
        Close();
        Notify(destination.Name+"   ·   Hold Q to follow the green signal");
    }

    void CheckTownPin()
    {
        if(WaitForArrowResident())return;
        RefreshNameResidentPin();
        if(townPin is not {} target)return;
        if(target.NameRoad>=0)
        {
            // A moving story conversation is reached only when the actual
            // resident is the available native E interaction, never merely
            // when we pass a previously sampled position.
            if(!NameTrailQuiet||NearbyResident()!=target.NameRoad||
                Prompt()!="E Speak with "+walkers[target.NameRoad].Person.Name)return;
        }
        else if(target.Point.DistanceSquaredTo(body.Position)>12.25f)return;
        townPin=null;
        Notify("Arrived   ·   "+target.Name);
    }

    void OpenTownMap()=>ShowDistrictMap(false);
    void OpenFieldMap()=>ShowDistrictMap(true);
    void ShowDistrictMap(bool fields)
    {
        if(duel)return;
        // Reuse the actual resolved HUD destination, not a second quest
        // selector. No explicit pin or quest state gets changed by opening Z.
        if(!j.OpeningActive&&!inDojo)UpdateStoryObjective();
        bool circuit=!fields&&courseGate!=null&&!j.OpeningActive;
        int roostPin=PinnedRoostIndex();
        // An explicit green pin survives a circuit. The actual live gold
        // gate remains visible beside it until the circuit ends or cancels.
        bool contractGuide=ContractWaveGuideTarget()!=null;
        Vector3? mapObjective=(contractGuide||!fields&&(townPin==null||circuit))&&!j.OpeningActive?trackedMapGoal:null;
        bool town=j.Realm==0;
        bool society=j.Realm==1;
        var passage=!fields?AftermathPassageStop():null;
        var trail=RealmVisits.For(j.Realm);
        string title=town?"Karakura Town":society?"Soul Society":"Hueco Mundo";
        // Switching map mode or clearing a pin replaces the current panel in
        // the same callback. Its reserved Z-toggle name must be vacated first.
        if(panel?.Name=="KarakuraMap")panel.Name="RetiringKarakuraMap";
        Close();
        Input.MouseMode=Input.MouseModeEnum.Visible;
        var shade=new ColorRect{Color=new("050d18db"),Name="KarakuraMap"};
        panel=shade;
        menus.AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var sheet=new Control{Name="TownMapSheet",Size=new(1110,650)};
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
            // Header text is native bounded controls below. Drawing it as
            // unbounded strings here caused a deterministic overlap at any scale.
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
            if(townPin is {} pin){
                var approach=MapApproach(pin);
                var guide=ClampToMap(Project(approach.Point));
                sheet.DrawDashedLine(here,guide,mint,2,6);
                if(approach.Hint.Length>0)
                    sheet.DrawCircle(guide,8,mint,false,1.7f,true);
            }
            if(mapObjective is Vector3 objective)
                sheet.DrawDashedLine(here,ClampToMap(Project(objective)),gold,1.8f,7);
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
            if(mapObjective==null&&roostPin<0)Text(townPin is {} current?"Tracking   /   "+current.Name+
                (MapApproach(current) is {Hint.Length:>0} footerApproach?"   ·   "+footerApproach.Caption:""):"No waypoint selected",329,612,16,paper);
        }
        sheet.Draw+=Paint;
        // Reserve independent title/context, action/status and destination
        // columns. Only the header changes: keep every authored map projection,
        // map button row, objective diamond, green pin and roof approach.
        Label Header(string name,string value,Rect2 bounds,int size,Color color)
        {
            while(size>13 && font.GetStringSize(value,fontSize:size).X>bounds.Size.X-4)size--;
            var label=new Label{Name=name,Text=value,Position=bounds.Position,Size=bounds.Size,
                Modulate=color,VerticalAlignment=VerticalAlignment.Center,MouseFilter=Control.MouseFilterEnum.Ignore,
                ClipText=true,TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis};
            label.AddThemeFontOverride("font",font);label.AddThemeFontSizeOverride("font_size",size);
            sheet.AddChild(label);
            return label;
        }
        Header("MapHeaderTitle",title,new Rect2(28,17,352,36),29,paper);
        Header("MapHeaderContext",fields?"FIELD SITES   /   NORTH UP":town?"CENTRAL DISTRICTS   /   NORTH UP":
            society?"SEIREITEI   /   NORTH UP":"WHITE DESERT   /   NORTH UP",
            new Rect2(30,57,350,30),16,mint);
        Label? clockLabel=null,stampLabel=null;
        if(town)
        {
            if(!fields)stampLabel=Header("MapHeaderStamps",$"Stamp rally   ·   {j.TownVisits} / 3",new Rect2(400,57,190,30),16,paper);
            clockLabel=Header("MapHeaderClock","TIME  "+TownPlan.Clock(TownClock),new Rect2(608,57,116,30),16,gold);
        }
        Header("MapHeaderDestination",fields?District.Story:"Select a destination",new Rect2(754,17,328,36),23,gold);
        Header("MapHeaderHint",circuit?(townPin!=null?"Gold gate · Green pin · Q sense":"Gold gate · Q sense in field"):
            contractGuide?(townPin!=null?"Gold wave · Green pin · Q sense":"Gold wave · Q sense in field"):
            roostPin>=0?"Green roost · Q sense · E to learn":"Hold Q in the field to follow your pin.",new Rect2(754,57,328,30),16,paper);
        if(passage is {} ride)
        {
            // The two linked rings are beside (not over) the numbered
            // destination circle and existing gold/green objective marks.
            var p=ClampToMap(Project(ride.Point)+new Vector2(28,-23));
            var marker=new Control{Name="EarnedPassageMapMarker",Position=p-new Vector2(15,11),
                Size=new(30,22),MouseFilter=Control.MouseFilterEnum.Ignore};
            marker.SetMeta("world_goal",ride.Point);sheet.AddChild(marker);
            marker.Draw+=()=>{
                marker.DrawRect(new Rect2(0,0,30,22),new Color("0d1a2c"));
                marker.DrawCircle(new(10,11),6,mint,false,2,true);
                marker.DrawCircle(new(20,11),6,mint,false,2,true);
            };
        }
        if(roostPin>=0)
        {
            var roostGoal=RoostSites[roostPin];var position=ClampToMap(Project(roostGoal));
            var marker=new Control{Name="TrackedRoostMapMarker",Position=position-new Vector2(12,12),
                Size=new(24,24),MouseFilter=Control.MouseFilterEnum.Ignore};
            marker.SetMeta("world_goal",roostGoal);marker.SetMeta("roost_index",roostPin);sheet.AddChild(marker);
            marker.Draw+=()=>{
                Vector2[] diamond=[new(12,1),new(23,12),new(12,23),new(1,12),new(12,1)];
                marker.DrawPolyline(diamond,new Color("0a101c"),4,true);marker.DrawPolyline(diamond,mint,2,true);
            };
            // A course can share the map with the green pin. Its existing
            // gold active-objective caption keeps the footer in that case.
            if(mapObjective==null)
            {
                var caption=new Label{Name="TrackedRoostMapCaption",Position=new(329,590),Size=new(390,28),
                    Text="◇ Roost   /   "+j.TechniqueName(5+roostPin)+(Project(roostGoal)!=position?"   ·   Beyond map":""),
                    Modulate=mint,ClipText=true,TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis,
                    MouseFilter=Control.MouseFilterEnum.Ignore};
                caption.AddThemeFontSizeOverride("font_size",15);sheet.AddChild(caption);
            }
        }
        if(mapObjective is Vector3 goal)
        {
            var position=ClampToMap(Project(goal));
            var marker=new Control{Name="TrackedObjectiveMapMarker",Position=position-new Vector2(14,14),
                Size=new(28,28),MouseFilter=Control.MouseFilterEnum.Ignore};
            marker.SetMeta("world_goal",goal);
            sheet.AddChild(marker);
            marker.Draw+=()=>{
                Vector2[] diamond=[new(14,1),new(27,14),new(14,27),new(1,14),new(14,1)];
                marker.DrawPolyline(diamond,new Color("0a101c"),4,true);
                marker.DrawPolyline(diamond,gold,2,true);
            };
            var caption=new Label{Name="TrackedObjectiveMapCaption",Position=new(329,590),Size=new(390,28),
                Text=(circuit?"◇ Circuit   /   ":contractGuide?"◇   ":"◇ Objective   /   ")+trackedMapName+
                    (Project(goal)!=position?"   ·   Beyond map":""),Modulate=gold,ClipText=true,
                TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis,MouseFilter=Control.MouseFilterEnum.Ignore};
            caption.AddThemeFontSizeOverride("font_size",15);sheet.AddChild(caption);
        }
        if(Online){
            var timer=new Godot.Timer{WaitTime=.1,Autostart=true};
            timer.Timeout+=()=>{
                if(clockLabel!=null)clockLabel.Text="TIME  "+TownPlan.Clock(TownClock);
                if(stampLabel!=null)stampLabel.Text=$"Stamp rally   ·   {j.TownVisits} / 3";
                sheet.QueueRedraw();
            };
            sheet.AddChild(timer);
        }
        Godot.Button AddButton(string caption,int x,int y,int w,Action click,int h=41){
            var b=new Godot.Button{Text=caption,Position=new(x,y),Size=new(w,h),MouseDefaultCursorShape=Control.CursorShape.PointingHand};
            b.AddThemeStyleboxOverride("normal",new StyleBoxFlat{BgColor=new("213447"),BorderWidthLeft=2,BorderColor=new("4f7f86")});
            b.Pressed+=click;
            sheet.AddChild(b);
            return b;
        }
        AddButton(fields?"Central map":"Field sites",400,18,143,fields?OpenTownMap:OpenFieldMap,34).Name="MapModeButton";
        for(int i=0;i<stops.Length;i++){
            int index=i;
            AddButton($"{i+1}    {stops[i].Name}",754,105+i*(fields?84:town?36:46),328,()=>Pin(index),town&&!fields?32:41);
        }
        if(town&&!Online)AddButton("Pass the time",558,18,166,WaitInTown,34).Name="MapTimeButton";
        if(fields){
            if(j.NextDeed<3)AddButton("Mark next stop",754,512,328,()=>MarkField(j.NextDeed));
        }else if(town){
            AddButton("The last bus",754,541,155,OpenTownGuide);
            AddButton("Wind chime",922,541,160,OpenChimeGuide);
        }else{
            int step=j.RealmVisitStep(j.Realm);
            // Hueco uses seven standard rows. This bounded extra button fits
            // the existing 43px gap below row 7 and retains old fixed buttons.
            if(!society&&WindwardSurveyReady)
                AddButton(WindwardSurveyMapCaption(),754,425,328,TrackWindwardSurvey,35).Name="WindwardSurveyMapButton";
            AddButton((society?"The unwritten return":"Rain under bone")+$"   ·   {step} / 3",754,465,328,()=>Pin(1+Math.Min(step,2)));
            AddButton("Mark realm gate",754,519,passage==null?328:155,()=>SetTownPin("Realm gate",gatePos));
            if(passage is {} routeStop)
            {
                var pin=AddButton("Mark free ride",922,519,160,()=>{
                    if(AftermathPassageStop()==routeStop)SetTownPin(routeStop.Name,routeStop.Point);
                });
                pin.Name="MapPassagePin";pin.TooltipText=routeStop.Name+" · Free ride; E at either endpoint.";
            }
        }
        AddButton("Outer atlas   /   Chronicle",28,620,190,OpenChronicle,25);
        AddButton("Clear pin",754,590,155,()=>{
            if(townPin==null)return;
            townPin=null;
            Notify("Map pin cleared");
            ShowDistrictMap(fields);
        });
        AddButton("Esc    Return",922,590,160,Close);
        sheet.GuiInput+=e=>{
            if(e is not InputEventMouseButton{Pressed:true,ButtonIndex:MouseButton.Left} mouse)return;
            for(int i=0;i<stops.Length;i++)if(Project(stops[i].Point).DistanceSquaredTo(mouse.Position)<15*15){Pin(i);break;}
        };
    }
}
