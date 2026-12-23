using Godot;
using System;
namespace Adventure;

public partial class Studio : Control
{
    static readonly Color Ink=new("10151f"), Ivory=new("f3ecdc"), Gold=new("f1c883"), Muted=new("a4afbf"),Tile=new("222b39");
    readonly Control sheet=new();
    readonly Node3D anchor=new();
    readonly SubViewport stage=new(){OwnWorld3D=true,TransparentBg=true,Msaa3D=Viewport.Msaa.Msaa4X};
    readonly Camera3D lens=new(){Projection=Camera3D.ProjectionType.Orthogonal,Current=true};
    readonly LineEdit nameField=new(){MaxLength=16,PlaceholderText="Character name"};
    readonly Control choices=new();
    readonly Label status=new();
    readonly Control tabs=new();
    readonly Control formButtons=new();
    readonly SoulIcon[] portraits=Look.Details.Select(_=>new SoulIcon()).ToArray();
    readonly Control studioButtons=new();
    readonly Font heading=new SystemFont{FontNames=["Georgia","Times New Roman"],FontWeight=700};
    Wardrobe draft=null!;
    int active,form,page;
    float clock,angle=.21f,zoom=1,displayAngle=.21f,displayZoom=1;
    bool dragging;
    public int SwordStyle;
    public int CreationRoute;
    float demo=-1;
    float actionFrame,previewHold;
    Button demoButton=null!;
    Button cinemaButton=null!;
    bool cinematic;
    Actor model=null!;
    Pressure pressure=null!;
    Func<Wardrobe,bool> accept=null!;
    Action cancel=null!;
    Look Style=>draft.Forms[form];
    const float H=800,W=1280;
    public void Open(Wardrobe source,int route,Func<Wardrobe,bool> save,Action dismiss){
        draft=source.Draft();active=form=route;accept=save;cancel=dismiss;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(new ColorRect{Color=Ink,MouseFilter=MouseFilterEnum.Ignore,LayoutMode=1,AnchorRight=1,AnchorBottom=1});
        AddChild(sheet);sheet.Size=new(W,H);
        Resized+=Resize;Resize();
        var backdrop=Put(sheet,new ColorRect{Material=Paper()},0,0,791,H);
        backdrop.MouseFilter=MouseFilterEnum.Ignore;
        AddChild(stage);
        stage.AddChild(anchor);
        anchor.PhysicsInterpolationMode=PhysicsInterpolationModeEnum.Off;
        lens.PhysicsInterpolationMode=PhysicsInterpolationModeEnum.Off;
        stage.AddChild(lens);
        stage.AddChild(new WorldEnvironment{Environment=new Godot.Environment{
            BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new Color(0,0,0,0),
            AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new Color("c9d8fa"),AmbientLightEnergy=.63f}});
        stage.AddChild(new DirectionalLight3D{RotationDegrees=new(-38,-28,0),LightColor=new Color("fff1d9"),LightEnergy=1.08f});
        stage.AddChild(new DirectionalLight3D{RotationDegrees=new(-24,155,0),LightColor=new Color("adcffa"),LightEnergy=.75f});
        var view=Put(sheet,new TextureRect{Texture=stage.GetTexture(),ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize},0,0,790,H);
        view.GuiInput+=Inspect;
        Text(sheet,Creating?"02    /    CREATE YOUR CHARACTER":"01    /    CHARACTER CREATION",35,27,440,24,13,Ink);
        foreach(var portrait in portraits)AddChild(portrait);
        Put(sheet,formButtons,32,54,730,74);
        Put(sheet,studioButtons,30,720,730,50);
        Put(sheet,portraitTools,32,665,722,43);
        var hint=Put(portraitTools,new ColorRect{Color=new Color("f3ecdcdd"),MouseFilter=MouseFilterEnum.Ignore},0,7,304,28);
        Text(hint,"DRAG TO ROTATE     /     SCROLL TO ZOOM",9,0,292,28,12,Ink);
        MakeExpressionBar(hint);
        Put(sheet,new ColorRect{Color=new Color("131a25")},790,0,490,H);
        Text(sheet,Creating?Journey.RouteName(CreationRoute):"Soul portrait",824,24,402,51,33,Ivory,true);
        Text(sheet,"NAME",825,90,62,39,12,Gold);
        Put(sheet,nameField,890,88,352,42);nameField.Text=draft.Name;
        nameField.AddThemeStyleboxOverride("normal",Box(Tile,new Color("3b4556")));
        nameField.AddThemeStyleboxOverride("focus",Box(Tile,Gold));
        nameField.AddThemeFontSizeOverride("font_size",18);
        Put(sheet,tabs,825,152,420,42);Put(sheet,choices,825,210,420,402);
        Put(sheet,status,825,622,418,60);
        status.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        status.AddThemeFontSizeOverride("font_size",15);status.AddThemeColorOverride("font_color",Muted);
        if(Creating){
            nameField.SelectAllOnFocus=true;
            nameField.TextSubmitted+=_=>Save();
            Btn(sheet,"Back to origins",825,706,155,50,cancel);
            Btn(sheet,"Begin journey",992,706,250,50,Save,true);
        }else{
            Btn(sheet,"Cancel",825,706,115,50,cancel);
            Btn(sheet,"Save all forms",952,706,290,50,Save,true);
        }
        Refresh();
    }
    void Resize(){
        var scale=Mathf.Min(Size.X/W,Size.Y/H);
        sheet.Scale=Vector2.One*scale;sheet.Position=(Size-new Vector2(W,H)*scale)/2;
        float res=Mathf.Clamp(scale*1.25f,1,2);
        stage.Size=new((int)(790*res),(int)(800*res));
    }
    static T Put<T>(Control parent,T child,float x,float y,float width,float height) where T:Control{
        parent.AddChild(child);child.Position=new(x,y);child.Size=new(width,height);return child;
    }
    static void Clear(Control c){foreach(Node n in c.GetChildren()){c.RemoveChild(n);n.QueueFree();}}
    static StyleBoxFlat Box(Color fill,Color border,int width=1){
        var box=new StyleBoxFlat{BgColor=fill,BorderColor=border,ContentMarginLeft=6,ContentMarginRight=6};
        box.SetBorderWidthAll(width);box.SetCornerRadiusAll(3);return box;
    }
    Label Text(Control p,string text,float x,float y,float w,float h,int size,Color color,bool title=false){
        var label=new Label{Text=text,VerticalAlignment=VerticalAlignment.Center,MouseFilter=MouseFilterEnum.Ignore};
        label.AddThemeFontSizeOverride("font_size",size);label.AddThemeColorOverride("font_color",color);
        if(title)label.AddThemeFontOverride("font",heading);
        return Put(p,label,x,y,w,h);
    }
    Button Btn(Control p,string text,float x,float y,float w,float h,Action? act,bool chosen=false){
        var btn=new Button{Text=text,MouseDefaultCursorShape=CursorShape.PointingHand,FocusMode=FocusModeEnum.None};
        btn.AddThemeFontSizeOverride("font_size",15);
        btn.AddThemeStyleboxOverride("normal",Box(chosen?Gold:Tile,chosen?Gold:new Color("374356")));
        btn.AddThemeStyleboxOverride("hover",Box(chosen?Ivory:new Color("344257"),Gold));
        btn.AddThemeStyleboxOverride("pressed",Box(Ink,Gold));
        btn.AddThemeColorOverride("font_color",chosen?Ink:Ivory);btn.AddThemeColorOverride("font_hover_color",chosen?Ink:Ivory);
        if(act!=null)btn.Pressed+=act;
        return Put(p,btn,x,y,w,h);
    }
    void Inspect(InputEvent input){
        if(input is InputEventMouseButton b){
            if(cinematic&&b.Pressed)StopPreview();
            if(b.ButtonIndex==MouseButton.Left)dragging=b.Pressed;
            if(b.Pressed&&b.ButtonIndex==MouseButton.WheelUp)zoom=Mathf.Min(form==3?3.4f:5.4f,zoom+.2f);
            if(b.Pressed&&b.ButtonIndex==MouseButton.WheelDown)zoom=Mathf.Max(1,zoom-.2f);
        }
        if(input is InputEventMouseMotion m&&dragging)angle-=m.Relative.X*.012f;
    }
    void Save(){
        draft.Name=Wardrobe.Clean(nameField.Text);
        if(draft.Name.Length==0){status.Text="Enter a name using letters or numbers.";return;}
        if(!accept(draft))status.Text="Unable to save the portrait. Your progress is unchanged.";
    }
    void ApplyLook(Look next){
        if(Creating&&form==1)next=next with{Accent=next.Female?3:7};
        if(Creating&&form==0)draft.SetStudent(CreationRoute,next);
        else draft.Forms[form]=next;
        Refresh();
    }
    void ReplaceModel(){
        if(model!=null){anchor.RemoveChild(model.Root);model.Root.QueueFree();}
        model=new Actor(anchor,form,"",look:Style){SwordStyle=SwordStyle};
        portraitHead=model.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot");
        armed=model.Rig.WeaponSocket.Visible;
        expressions[2].Text=form==3?"Flare":"Shout";
        expressions[4].Text=form==3?"Glare":"Smirk";
        pressure=model.AttachPressure();
        Pose(0);
    }
    void Pose(float dt){
        ShowExpressions(zoom>=2 && demo<0 && previewHold<=0);
        float frameTime=dt;
        if(cinematic)dt*=DirectPreview();
        displayAngle=Mathf.Lerp(displayAngle,angle,1-Mathf.Exp(-dt*(dragging?36:14)));
        displayZoom=Mathf.Lerp(displayZoom,zoom,1-Mathf.Exp(-dt*15));
        clock+=dt;
        model.Root.Rotation=Vector3.Up*(Mathf.Pi+displayAngle);
        bool moving=false;
        if(demo>=0){
            float before=demo;demo+=dt;
            moving=demo<1.42f;
            model.Dashing=demo is >=1.14f and <1.34f;
            model.LocalMotion=Vector3.Forward*6.4f;
            if(before<1.14f&&demo>=1.14f)pressure.Burst();
            float at=1.55f;
            for(int step=1;step<=3;step++){
                if(before<at&&demo>=at){
                    model.BeginStrike(step);
                    if(!cinematic)demoButton.Text=(form==1?AttackBeat.Sword(SwordStyle,step):AttackBeat.For(form,step)).Name;
                    if(step==3)pressure.Burst();
                }
                at+=(form==1?AttackBeat.Sword(SwordStyle,step):AttackBeat.For(form,step)).Recovery;
            }
            at+=.41f;
            float launch=at;
            float impact=launch+AttackBeat.Air(form,1).Recovery+AttackBeat.Air(form,2).Recovery+AttackBeat.Air(form,3).Contact;
            float lift=Mathf.SmoothStep(launch,launch+.26f,demo)*(1-Mathf.SmoothStep(impact-.16f,impact+(form==2?.19f:0),demo));
            model.InAir=lift>.005f;
            float altitude=lift*.88f;
            model.VerticalSpeed=dt>0?(altitude-model.Pos.Y)/dt:0;
            model.Pos=Vector3.Up*altitude;
            for(int step=1;step<=3;step++){
                var beat=AttackBeat.Air(form,step);
                if(before<at&&demo>=at){
                    model.BeginStrike(step,true);
                    if(!cinematic)demoButton.Text=beat.Name;
                    if(step==3)pressure.Burst();
                }
                at+=beat.Recovery;
            }
            if(cinematic){
                // A quiet beat after the landing separates the airborne
                // follow-through from the deflection and returning strike.
                at+=.32f;
                if(before<at&&demo>=at)model.Parry();
                at+=.24f;
                if(before<at&&demo>=at){
                    model.BeginStrike(1,false,true);
                    pressure.Burst();
                }
                at+=AttackBeat.Counter(form).Recovery+.32f;
            }
            if(demo>at+.45f)StopPreview();
        }
        model.Pose(clock,dt,moving);
        float height=form==3?2.43f:Style.Hair is 1 or 3 or 4 or 8 or 10?2.31f:2.13f;
        // Keep the same shot between successive skill previews so the
        // camera doesn't pump in and out on every recovery.
        previewHold=Mathf.Max(0,previewHold-dt);
        float framing=demo>=0?1:previewHold>0?.78f:0;
        actionFrame=Mathf.Lerp(actionFrame,framing,1-Mathf.Exp(-dt*(framing>actionFrame?13:7)));
        bool sword=form is 1 or 5;
        lens.Size=(height+1.02f+(sword?1.29f:.59f)*actionFrame)/displayZoom;
        float y=Mathf.Lerp(height*.51f,Style.Female?1.71f:1.765f,Mathf.Clamp((displayZoom-1)/1.37f,0,1));
        lens.Position=new(0,y+(sword?.39f:.105f)*actionFrame+model.Pos.Y*.69f,5);
        FramePortrait();
        FramePreview(frameTime);
    }
    public override void _Process(double delta){if(model!=null)Pose((float)delta);}
    void PreviewArt(int index){
        StopPreview();
        model.Skill=index+1;
        model.Swing=.34f;
        zoom=displayZoom=1;
        previewHold=.85f;
        pressure.Burst();
    }

    void ArtButtons(){
        Text(choices,"PREVIEW SKILLS",0,286,416,20,13,Gold);
        for(int i=0;i<4;i++){
            int index=i;
            var tile=Btn(choices,"",i*105,312,100,86,()=>PreviewArt(index));
            string name=Journey.ArtName(form,index);
            tile.TooltipText=name;
            tile.Draw+=()=>ArtIcons.Draw(tile,new Vector2(50,31),23,form,index,Style.AuraColor);
            Text(tile,name,0,56,100,22,name.Length>12?11:13,Ivory).HorizontalAlignment=HorizontalAlignment.Center;
        }
    }
    void Cycle(string title,int y,string[] names,int current,Action<int> change){
        Text(choices,title,0,y,420,20,13,Gold);
        Btn(choices,"‹",0,y+25,48,39,()=>change((current+names.Length-1)%names.Length));
        Btn(choices,names[current],57,y+25,302,39,()=>change((current+1)%names.Length));
        Btn(choices,"›",368,y+25,48,39,()=>change((current+1)%names.Length));
    }
    void Palette(string title,int y,string[] colors,int current,Action<int> change){
        Text(choices,title,0,y,420,20,13,Gold);
        for(int i=0;i<colors.Length;i++){
            int n=i;var tint=new Color(colors[n]);
            var b=Btn(choices,n==current?"◆":"",i*35,y+27,30,32,()=>change(n));
            b.AddThemeStyleboxOverride("normal",Box(tint,n==current?Ivory:new Color("475063"),n==current?2:1));
            b.AddThemeStyleboxOverride("hover",Box(tint,Gold,2));
            b.AddThemeColorOverride("font_color",tint.Luminance>.4f?Ink:Ivory);
            if(!Creating)b.TooltipText="#"+colors[i].ToUpperInvariant();
        }
    }
    void Equipment(Look look,bool garment,int top){
        string[] names=garment?Look.Layers:Look.Details[form];
        if(!garment&&form==0&&look.Outfit==Look.School)names=[..names[..3],"None"];
        int selected=garment?look.Outfit:look.Detail;
        string title=garment?"OUTFIT":new[]{"ACCESSORY","SWORD","SPIRIT BOW","MASK","CHAIN CHARM","MASK FRAGMENT"}[form];
        Text(choices,title+"    /    "+names[selected],0,top,416,20,14,Gold);
        int columns=garment?6:4;
        float width=420f/columns, height=garment?56:88;
        for(int i=0;i<names.Length;i++){
            int index=i;
            var tile=Btn(choices,"",i%columns*width,top+26+i/columns*height,width-5,height-5,
                ()=>ApplyLook(garment?look with{Outfit=index}:look with{Detail=index}));
            tile.TooltipText=names[i];
            if(selected==i){
                tile.AddThemeStyleboxOverride("normal",Box(new Color("394050"),Gold,2));
            }
            tile.Draw+=()=>WardrobeIcons.Paint(tile,look,form,index,garment);
        }
    }
    void Refresh(){
        Clear(choices);Clear(formButtons);Clear(tabs);Clear(studioButtons);
        if(Creating)StartingLook();
        else for(int i=0;i<draft.Forms.Length;i++){
            int n=i;
            var selector=Btn(formButtons,"",i*122,0,115,74,()=>{form=n;zoom=1;Refresh();},i==form);
            selector.TooltipText=Journey.RouteName(i)+(i==active?"   ·   Active form":"   ·   Preview");
            var style=draft.Forms[i];
            var badge=SoulIcon.Badge(portraits[i].Render(i,style),44,style.AuraColor);
            selector.AddChild(badge);badge.Position=new(35,4);
            Text(selector,Journey.RouteName(i),0,48,115,22,14,i==form?Ink:Ivory).HorizontalAlignment=HorizontalAlignment.Center;
            if(i==active)Text(selector,"◆",9,4,16,18,12,i==form?Ink:Gold);
        }
        if(!Creating)for(int i=0;i<4;i++){
            int n=i;
            Btn(tabs,new[]{"Character","Attire","Reiatsu","Presets"}[i],i*106,0,98,39,()=>{page=n;Refresh();},i==page);
        }
        Btn(studioButtons,"Full body",0,0,101,41,()=>{if(cinematic)StopPreview();zoom=1;angle=.21f;});
        Btn(studioButtons,"Portrait",108,0,94,41,ShowPortrait);
        Btn(studioButtons,"Turn around",209,0,119,41,()=>{if(cinematic)StopPreview();angle+=Mathf.Pi;});
        demo=-1;previewHold=0;cinematic=false;
        if(Creating){
            Btn(studioButtons,"Reset body",602,0,119,41,()=>ApplyLook(Wardrobe.Starter(CreationRoute).Forms[form]));
        }else{
            demoButton=Btn(studioButtons,"Motion test",335,0,142,41,()=>StartPreview(false));
            cinemaButton=Btn(studioButtons,"Cinematic",484,0,111,41,()=>StartPreview(true));
            cinemaButton.TooltipText="Slow the strikes and orbit the fighter through a combo, parry and counter.";
            Btn(studioButtons,"Reset form",602,0,119,41,()=>ApplyLook(Look.Default(form) with{Female=Style.Female,Build=Style.Build}));
        }
        var a=Style;
        switch(page){
        case 0:
            Text(choices,"MODEL",0,0,164,20,13,Gold);
            Btn(choices,"Male",0,25,67,39,()=>ApplyLook(a with{Female=false}),!a.Female);
            Btn(choices,"Female",72,25,84,39,()=>ApplyLook(a with{Female=true}),a.Female);
            Text(choices,"BUILD",174,0,242,20,13,Gold);
            Btn(choices,"Lean",174,25,66,39,()=>ApplyLook(a with{Build=Look.Lean}),a.Build==Look.Lean);
            Btn(choices,"Athletic",245,25,91,39,()=>ApplyLook(a with{Build=Look.Athletic}),a.Build==Look.Athletic);
            Btn(choices,"Broad",341,25,75,39,()=>ApplyLook(a with{Build=Look.Broad}),a.Build==Look.Broad);
            Cycle("HAIRSTYLE",68,Look.Haircuts,a.Hair,n=>ApplyLook(a with{Hair=n}));
            Palette("HAIR COLOR",136,Look.Dyes,a.Pigment,n=>ApplyLook(a with{Pigment=n}));
            Palette(form==3?"BONE TONE":"SKIN TONE",202,form==3?Look.Bone:Look.Tones,a.Skin,n=>ApplyLook(a with{Skin=n}));
            Palette("EYES",268,Look.Dyes,a.Iris,n=>ApplyLook(a with{Iris=n}));
            if(form!=3)Cycle("FACE MARKING",334,Look.Marks,a.Mark,n=>ApplyLook(a with{Mark=n}));
            else Cycle("MASK",334,Look.Details[3],a.Detail,n=>ApplyLook(a with{Detail=n}));
            break;
        case 1:
            Equipment(a,true,0);
            Palette("FABRIC",145,a.Outfit==Look.School?Look.SchoolDyes:Look.Dyes,a.Fabric,n=>ApplyLook(a with{Fabric=n}));
            Palette("ACCENT",210,Look.Dyes,a.Accent,n=>ApplyLook(a with{Accent=n}));
            Equipment(a,false,282);
            break;
        case 2:
            Cycle("SPIRIT PRESSURE",0,Look.Effects,a.PressureStyle,n=>ApplyLook(a with{PressureStyle=n}));
            Palette("REIATSU COLOR",85,Look.Dyes,a.Aura,n=>ApplyLook(a with{Aura=n}));
            Btn(choices,"Release pressure",0,182,416,46,()=>pressure.Burst());
            Text(choices,"Your color carries into skills and combat effects.",0,246,420,42,15,Muted);
            ArtButtons();
            break;
        default:
            Btn(choices,"River haori",0,0,202,38,()=>ApplyLook(Look.River with{Female=a.Female,Build=a.Build}));
            Btn(choices,"Ivory haori",213,0,203,38,()=>ApplyLook(Look.Ivory with{Female=a.Female,Build=a.Build}));
            for(int i=0;i<2;i++){
                var preset=Look.Portrait(form,i==1);
                string label=preset.Name+(i==0?"  ·  Male":"  ·  Female");
                Btn(choices,label,i*213,52,202,38,()=>ApplyLook(preset.Style with{Build=a.Build}));
            }
            Text(choices,"SAVED STYLES",0,102,420,24,13,Gold);
            for(int i=0;i<3;i++){
                int n=i;var stored=draft.Slots[i];int top=133+i*55;
                Text(choices,$"0{i+1}   "+(stored==null?"Empty":Look.Haircuts[stored.Hair]),0,top,190,40,15,Ivory);
                Btn(choices,stored==null?"Store":"Replace",192,top,106,40,()=>{draft.Slots[n]=a;Refresh();});
                if(stored!=null)Btn(choices,"Apply",309,top,107,40,()=>ApplyLook(stored));
            }
            Btn(choices,"Copy model and face to every form",0,310,416,42,()=>{
                for(int i=0;i<draft.Forms.Length;i++)draft.Forms[i]=draft.Forms[i] with{Female=a.Female,Build=a.Build,Hair=a.Hair,Pigment=a.Pigment,Iris=a.Iris,Skin=i==3||form==3?draft.Forms[i].Skin:a.Skin,Mark=a.Mark};
                Refresh();status.Text="Model and face copied. Save all forms to keep these changes.";
            });
            break;
        }
        status.Text=Creating?CreationHint():form==active?"Active form   ·   "+Journey.RouteName(active)+"\nYour level, quests and skills stay unchanged.":
            "Preview only   ·   "+Journey.RouteName(form)+"\nYour current form stays "+Journey.RouteName(active)+".";
        ReplaceModel();
    }

    static ShaderMaterial Paper()=>new(){Shader=new Shader{Code="""
        shader_type canvas_item;
        float grain(vec2 p){return fract(sin(dot(p,vec2(41.13,139.17)))*17482.1);}
        void fragment(){
            vec2 p=UV-vec2(.5,.475);
            float r=length(p);
            float a=atan(p.y,p.x);
            float n=grain(floor(UV*900.));
            vec3 paper=mix(vec3(.975,.953,.894),vec3(.68,.704,.72),smoothstep(.04,.74,r));
            float brush=sin(a*4.+1.)*.005+sin(a*29.)*.002+n*.003;
            float d=r+brush;
            float shape=1.-smoothstep(.266,.27,d);
            vec3 red=mix(vec3(.61,.144,.114),vec3(.88,.272,.194),UV.y);
            vec3 ink=mix(paper,red,shape*.95);
            if(abs(d-.3)<.008&&sin(a*3.2+.7)>.08)ink=mix(ink,vec3(.06,.082,.112),.68);
            if(abs(r-.323)<.0009)ink*=.64;
            if(abs(r-.33)<.0005)ink*=.68;
            float foot=length((UV-vec2(.5,.849))*vec2(4.,32.));
            ink*=1.-.32*exp(-foot*foot);
            COLOR=vec4(ink+.041*(n-.5),1.);
        }
        """}};
}
