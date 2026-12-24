using Godot;
using BleachRpg.GodotGame.Combat;
namespace Adventure;

internal sealed partial class Actor
{
    public readonly Node3D Root = new();
    public readonly FighterVisualRig Rig;
    public Label3D Tag;
    public float Swing, Flash;
    public int StrikeStep;
    public bool Dashing;
    readonly Node3D[] tails=new Node3D[2], ribbons=new Node3D[2], knees=new Node3D[2];
    readonly Node3D fringe=new(), head;
    readonly Node3D?[] hollowBaseHorns=new Node3D?[2];

    // Presentation only. Suppress these actual original base horns in the
    // single Menos silhouette; never hide monsters or any other gear.
    internal void SetMenosBaseSilhouette(bool enabled)
    {
        if(beast || race!=3)return;
        foreach(var horn in hollowBaseHorns)
            if(GodotObject.IsInstanceValid(horn))horn!.Visible=!enabled;
    }
    readonly bool beast;
    readonly bool female;
    readonly bool school;
    float wind, rush, block, stride, motion, arc;
    readonly int race;
    internal int MovementAudioForm=>race; // Actual constructor origin, never the player or the current realm.
    readonly Color spiritColor;
    internal readonly int PressureStyle;
    Pressure? pressure;

    internal Pressure AttachPressure()
    {
        pressure=new Pressure();
        Root.AddChild(pressure);
        pressure.Configure(spiritColor,PressureStyle,race);
        return pressure;
    }
    public Vector3 Pos { get => Root.Position; set => Root.Position=value; }

    public static Label3D Label(Node3D root, string text, float height, Color color)
    {
        var t=new Label3D {Text=text, Position=Vector3.Up*height, Billboard=BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize=39,OutlineSize=10,PixelSize=.006f,Modulate=color, VisibilityRangeBegin=4, VisibilityRangeEnd=34};
        root.AddChild(t);
        return t;
    }

    // Elliptical cross sections run from crown to tip. Offsetting the rings
    // bends the profile without a visible seam at the curve.
    readonly record struct Ring(float Y,float W,float D,float Z=0,float X=0);
    static ArrayMesh Shape(params Ring[] rings)=>Profile(20,rings);
    static Ring[] Refine(Ring[] source){
        if(source.Length<3)return source;
        var result=new Ring[2*source.Length-1];
        for(int i=0;i<source.Length;i++){
            result[2*i]=source[i];
            if(i+1==source.Length)break;
            Ring a=source[Math.Max(0,i-1)],b=source[i],c=source[i+1],d=source[Math.Min(i+2,source.Length-1)];
            static float Mid(float a,float b,float c,float d)=>
                Mathf.Clamp((9*(b+c)-(a+d))/16,Mathf.Min(b,c),Mathf.Max(b,c));
            result[2*i+1]=new((b.Y+c.Y)/2,Mid(a.W,b.W,c.W,d.W),Mid(a.D,b.D,c.D,d.D),
                Mid(a.Z,b.Z,c.Z,d.Z),Mid(a.X,b.X,c.X,d.X));
        }
        return result;
    }
    static ArrayMesh Profile(int sides,params Ring[] rings)
    {
        
        if(sides<=24)rings=Refine(rings);
        var st=new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for(int n=0;n<rings.Length;n++){
            var r=rings[n];
            for(int i=0;i<sides;i++){
                float a=Mathf.Tau*i/sides;
                st.AddVertex(new(r.X+r.W*Mathf.Cos(a),r.Y,r.Z+r.D*Mathf.Sin(a)));
            }
        }
        for(int n=0;n<rings.Length-1;n++)
            for(int i=0;i<sides;i++){
                int a=n*sides+i,b=n*sides+(i+1)%sides;
                st.AddIndex(a);st.AddIndex(a+sides);st.AddIndex(b);
                st.AddIndex(b);st.AddIndex(a+sides);st.AddIndex(b+sides);
            }
        st.GenerateNormals();
        return st.Commit();
    }
    static MeshInstance3D Part(Node3D root,Material mat,Mesh mesh,Vector3 at,Vector3 angles=default)
    {
        var part=new MeshInstance3D{Mesh=mesh,MaterialOverride=mat,Position=at,RotationDegrees=angles};
        root.AddChild(part);
        return part;
    }
    static ShaderMaterial Dye(Color color,bool lit=false,int kind=0){
        var mat=new ShaderMaterial{Shader=GD.Load<Shader>("res://shaders/portrait.gdshader")};
        mat.SetShaderParameter("pigment",color);
        mat.SetShaderParameter("surface_kind",kind);
        mat.SetShaderParameter("glow",lit?1.15f:0f);
        return mat;
    }

    // Blender assets are authored in joint space. Enemies retain the exaggerated
    // monster silhouette, and the procedural surfaces remain the asset fallback.
    Mesh? Garment(string name)=>beast ? null : HeroCutGarment(name,HeroAtelierMesh(name)??Sculpt(name));
    Mesh? Cut(string name)=>Garment((female?"Female":"Male")+name);

    // These measurements only fit the visual rig. The character controller,
    // target capsule and movement distances stay the same for every build.
    readonly record struct Figure(Vector3 Chest,Vector3 Arm,Vector3 Leg,float Shoulder,float Hip,float Head);
    static Figure Proportions(bool female,int build){
        var body=female
            ?new Figure(new(.584f,.785f,.676f),new(.73f,1.36f,.80f),new(.608f,1.218f,.69f),.281f,.094f,.514f)
            :new Figure(new(.665f,.832f,.723f),new(.80f,1.32f,.87f),new(.654f,1.232f,.748f),.291f,.093f,.533f);
        // The rib cage and deltoids change more than the pelvis. Keep limb
        // length and the face consistent when comparing silhouettes.
        float size=build switch{Look.Lean=>-1,Look.Broad=>1,_=>0};
        return body with{
            Chest=body.Chest*new Vector3(1+.094f*size,1,1+.081f*size),
            Shoulder=body.Shoulder+.014f*size,
            Arm=body.Arm*new Vector3(1+.067f*size,1,1+.066f*size),
            Leg=body.Leg*new Vector3(1+.075f*size,1,1+.063f*size),
            Hip=body.Hip+.005f*size
        };
    }
    readonly Figure figure;

    public Actor(Node3D parent, int route, string name, bool monster=false, bool boss=false, Look? look=null)
    {
        parent.AddChild(Root);
        beast=monster;race=route;
        female=!monster && look?.Female==true;
        school=look?.Outfit==Look.School;
        figure=Proportions(female,look?.Build??Look.Athletic);
        useSkeleton=!monster && !Classic && Sculpt(female?"FemaleTorso":"MaleTorso")!=null;
        hollowTarsusV9=HollowTarsusV9Enabled&&useSkeleton&&race==3&&look?.Outfit is 3 or 9;
        heroAtelier2=useSkeleton&&SelectHeroAtelier(look);
        heroCutV5=SelectHeroCutV5(look);
        heroFaceV7=SelectHeroFaceV7(look);
        heroFaceV7B=heroFaceV7&&(HeroFaceV7BEnabled||HeroFaceV7CEnabled);
        heroFaceV7C=heroFaceV7&&HeroFaceV7CEnabled;
        heroCutV4=SelectHeroCutV4(look)||heroCutV5;
        // The portrait study is deliberately separate from the earlier
        // optional Hero Atelier import and old-eye A/B.
        heroPortraitV3=useSkeleton&&!heroAtelier2&&!heroCutV4&&MangaEyeArtEnabled&&HeroPortraitV3Enabled&&
            race==1&&!female&&look is {Hair:12,Outfit:7};
        Color ink=new("18202e"), ivory=new("f8ecd1"), red=new("e44736"), teal=new("43cfcc");
        Color trim=route switch {1=>ivory,2=>new("285896"),3=>red,_=>new("df4536")};
        trim=look?.TrimColor??trim;
        Color locks=look?.HairColor??new Color(route==2?"e0d6bd":"292438");
        Color aura=look?.AuraColor??(route==3?red:teal);
        spiritColor=aura;
        PressureStyle=look?.PressureStyle??0;
        Rig=FighterVisualFactory.BuildStylizedFighter(Root,GD.Load<Shader>("res://shaders/bleach_cel.gdshader"),
            GD.Load<Shader>("res://shaders/bleach_outline.gdshader"),look?.ClothColor??(route==2?ivory:ink),trim,
            locks,aura,false,route==2);
        Rig.WeaponSocket.Visible=route is 1 or 2 or 5;
        Rig.AuraRingMesh.Visible=false;
        var coat=Rig.BodyMaterial;
        coat.Shader=GD.Load<Shader>("res://shaders/portrait.gdshader");
        coat.SetShaderParameter("pigment",look?.ClothColor??(route==2?ivory:ink));
        ApplyHeroPaint(coat,3);
        HeroCutPaint(coat);
        ((ShaderMaterial)coat.NextPass).SetShaderParameter("outline_width",.008f);
        var upper=Rig.UpperBodyPivot;
        // Keep weapon thickness consistent across different shoulder and forearm builds.
        if(!monster) Rig.WeaponSocket.Scale=female?new(1.62f,.98f,1.49f):new(1.26f,.94f,1.27f);
        head=upper.GetNode<Node3D>("head_pivot");
        for(int i=0;i<3;i++)upper.GetChild<Node3D>(i).Hide();
        for(int i=0;i<8;i++)head.GetChild<Node3D>(i).Hide();
        var hair=Dye(locks,kind:1);
        var sheen=Dye(locks.Lerp(new Color("d4d0ed"),.14f),kind:1);
        TraceHair(hair,sheen);
        var cloth=Dye(trim);
        var dark=Dye(new Color("121626"));
        var gold=Dye(new Color("f0ab57"),kind:3);
        var bone=Dye(route==3&&look!=null?new Color(Look.Bone[look.Skin]):ivory,kind:4);
        TraceClothing(dark,cloth,bone);
        haircut=look?.Hair??0;
        var glow=Dye(aura,true);
        Material eyeGlow=route==3&&look!=null?Ink(look.EyeColor):glow;
        head.AddChild(eyes);
        if(!monster&&route!=3)Portrait(look?.SkinColor??new Color("f6c8ae"),look?.EyeColor??teal,locks,gold,look?.Mark??0);
        Part(upper,coat,Cut("Torso")??Shape(new(.75f,.10f,.11f),new(.605f,.31f,.172f),new(.495f,.275f,.195f),new(.432f,.265f,.18f),new(.412f,.273f,.192f),
            new(.266f,.205f,.143f),new(.23f,.222f,.146f),new(.208f,.21f,.148f),new(.17f,.233f,.16f),new(.02f,.25f,.18f),new(-.059f,.276f,.19f),new(-.066f,0,0)),default).Name="Tunic";
        if(look?.Outfit is not (4 or 5 or 7 or 8 or 9 or Look.School or Look.Academy))Part(upper,cloth,Garment("ShirtScarf")??Shape(new(.726f,.131f,.138f),new(.71f,.196f,.213f),new(.661f,.207f,.232f),new(.606f,.225f,.218f),new(.57f,.265f,.202f),new(.544f,.25f,.196f),
            new(.51f,0,0)),new(0,.137f,-.03f),new(-8,0,-6)).Scale=new(.82f,.8f,.84f);
        if(route!=3 && look?.Outfit is 4 or 5 or 7 or Look.Academy && Garment("Throat") is Mesh inset)
            Part(upper,Dye(look.SkinColor.Lerp(new Color("92493e"),.23f),kind:2),inset,default).Scale=new(.49f,1,.85f);
        if((look?.Outfit??route)<4)Part(upper,dark,Shape(new(.14f,.232f,.17f),new(.04f,.26f,.19f)),default,new(0,0,7));
        if(!school && look?.Outfit!=Look.Academy){
            var clasp=Shape(new(.085f,0,0),new(0,.055f,.025f),new(-.085f,0,0));
            Part(upper,gold,clasp,new(0,.47f,.19f));
            Part(upper,glow,clasp,new(0,.47f,.212f)).Scale=Vector3.One*.6f;
        }

        var menosHairBefore=MenosV4Before(head);
        HairStyle(look?.Hair??0,hair,sheen,cloth,gold);
        MenosV4RememberNew(head,menosHairBefore);

        var boot=Shape(new(.025f,.097f,.104f),new(-.21f,.086f,.084f,.032f),
            new(-.27f,.078f,.10f),new(-.35f,.105f,.18f,-.071f),new(-.4f,.112f,.184f,-.07f),new(-.405f,0,0));
        var streamer=Shape(new(0,.065f,.017f),new(-.3f,.07f,.019f,.08f),new(-.58f,.054f,.015f,.19f,.09f),
            new(-.83f,.07f,.013f,.24f,.12f),new(-.99f,0,0,.3f,.18f));
        var talon=Shape(new(0,.075f,.085f),new(-.18f,.048f,.048f,-.038f),new(-.315f,0,0,-.18f));
        for(int i=0;i<2;i++){
            int side=i*2-1;
            var leg=Rig.VisualRoot.GetChild<MeshInstance3D>(i);
            // The shared Y scale keeps the stride and sole contact points in sync with Plant().
            if(!monster)leg.Scale=figure.Leg;
            leg.Mesh=Cut("Thigh")??(female
                ?Shape(new(.035f,.155f,.15f),new(-.08f,.157f,.158f),new(-.18f,.137f,.14f),
                    new(-.27f,.113f,.121f),new(-.36f,.097f,.102f),new(-.42f,.094f,.10f),new(-.48f,0,0))
                :Shape(new(.035f,.14f,.134f),new(-.11f,.136f,.145f),new(-.245f,.115f,.119f),new(-.264f,.124f,.117f),new(-.29f,.108f,.111f),new(-.312f,.117f,.11f),new(-.42f,.094f,.10f),new(-.48f,0,0)));
            knees[i]=Part(leg,dark,boot,new(0,-.43f,0));
            Part(knees[i],cloth,Shape(new(-.07f,.105f,.111f),new(-.11f,.101f,.106f)),new(0,0,.014f));
            tails[i]=Part(upper,coat,Shape(new(0,.14f,.07f),new(-.25f,.178f,.054f,.09f),
                new(-.55f,.16f,.038f,.174f,side*.065f),new(-.77f,0,0,.25f,side*.18f)),new(.126f*side,.045f,.14f));
            Part(tails[i],cloth,streamer,new(side*.075f,0,.067f)).Scale=new(.63f,.71f,.8f);
            ribbons[i]=Part(upper,i==0?cloth:gold,streamer,new(-.134f,.63f,.19f));
            ribbons[i].Scale=i==0?new(1.04f,1.1f,1):new(.41f,.81f,1);
            var arm=i==0?Rig.LeftArmPivot:Rig.RightArmPivot;
            if(!monster)arm.Scale=figure.Arm;
            arm.GetChild<Node3D>(0).Hide();
            arm.Position=new((monster?.289f:figure.Shoulder)*side,female?.56f:.57f,0);
            Part(arm,coat,Cut("Sleeve")??Shape(new(.082f,0,0),new(.06f,.078f,.072f),new(.015f,.12f,.115f),new(-.11f,.115f,.108f),new(-.126f,.125f,.118f),new(-.14f,.107f,.109f),new(-.21f,.106f,.108f),
                new(-.31f,.135f,.133f)),default,new(17,0,0));
            if(!school)Part(arm,cloth,Shape(new(-.265f,.131f,.132f),new(-.305f,.137f,.138f)),default,new(17,0,0));
            Part(arm,school?coat:dark,Garment("Bracer")??Shape(new(-.244f,.092f,.086f),new(-.326f,.092f,.094f),new(-.505f,.062f,.059f)),default,new(22,0,0));
            if(!monster&&route!=3&&!useSkeleton)Glove(arm,side,dark,cloth,gold);
            if(!monster&&route==3)ClawHand(arm,side,dark,cloth,bone);
            if(monster)
                for(int k=-1;k<=1;k++)Part(arm,bone,talon,new(k*.072f,-.47f,-.175f),new(8,0,12*k));
        }
        if(monster||route==3){
            if(monster){
                upper.Scale=new(1.35f,1.04f,1.2f);
                Rig.LeftArmPivot.Scale=Rig.RightArmPivot.Scale=Vector3.One*1.28f;
                Root.Scale=Vector3.One*(boss?2.35f:1.23f);
            }
            var mask=Cut("Mask")??(female
                ?Shape(new(.25f,0,0),new(.17f,.226f,.135f),new(.015f,.215f,.154f),
                    new(-.075f,.154f,.146f,-.018f),new(-.18f,.088f,.103f,-.057f),new(-.261f,0,0,-.135f))
                :Shape(new(.25f,0,0),new(.17f,.25f,.135f),new(.015f,.23f,.154f),
                    new(-.105f,.157f,.146f,-.018f),new(-.29f,.06f,.07f,-.091f),new(-.35f,0,0,-.155f)));
            Part(head,bone,mask,new(0,0,-.17f));
            if(!monster)MaskInk(mask,eyeGlow);
            var horn=Shape(new(.72f,0,0,.31f,.15f),new(.39f,.052f,.064f,.184f,.18f),
                new(.22f,.096f,.099f,.094f,.142f),new(0,.108f,.101f),new(-.08f,0,0));
            foreach(int s in new[]{-1,1}){
                var h=Part(head,bone,horn,new(.17f*s,.102f,-.135f));
                if(!monster && route==3)
                {
                    hollowBaseHorns[s>0?1:0]=h;
                    h.Name=s>0?"HollowBaseHornRight":"HollowBaseHornLeft";
                }
                if(look?.Detail==2)h.RotationDegrees=new(-30,0,-48*s);
                else if(female)h.RotationDegrees=new(9,0,-17*s);
                h.Scale=new Vector3(s,1,1)*(boss?1.36f:monster?.87f:.62f);
                var eye=Part(head,dark,Cut("Socket")??new SphereMesh{Radius=.1f,Height=.082f},
                    new((female?.096f:.101f)*s,.009f,monster?-.31f:female?-.301f:-.304f),
                    new(0,-s*18,s*(monster?24:female?29:18)));
                eye.Scale=monster?new(1,1,.32f):female?new(.91f,1.07f,.225f):new(1,1,.218f);
                if(!monster)MaskEye(eye,s,eyeGlow);
                else{
                    Part(eye,eyeGlow,new SphereMesh{Radius=.057f,Height=.032f},new(0,0,-.093f));
                    Part(eye,Ink(new Color("fff8ec")),new SphereMesh{Radius=.011f,Height=.021f},new(.015f,.005f,-.159f));
                }
                if(monster){
                    Part(upper,bone,horn,new(.34f*s,.56f,0),new(40,0,-48*s)).Scale=new(.65f*s,.66f,.66f);
                    Part(head,red==trim?cloth:dark,talon,new(.134f*s,-.08f,-.269f),new(-26,0,-25*s)).Scale=Vector3.One*.65f;
                }
            }
        }
        if(!monster){
            upper.Scale=figure.Chest;
            float headSize=route==3?(female?.683f:.724f):figure.Head;
            head.Position+=Vector3.Up*.047f;
            head.Scale=Vector3.One*headSize/upper.Scale;
            Dress(route,look?.Outfit??route,look?.Detail??0,coat,cloth,dark,gold,bone,glow);
            FitClothing(look?.Outfit??route);
        }
        handTone=look?.SkinColor??new Color("f6c8ae");
        BindMotion(bone);
        if(useSkeleton) BindSkeleton();
        RefreshFieldLight(initial:true);
        Pose(0,0,false);
        Tag=Label(Root,name,monster?2.86f:2.48f,monster?new Color("ffc5ac"):ivory);
    }

}
