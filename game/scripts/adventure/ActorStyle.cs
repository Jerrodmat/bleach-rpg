using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    void HairStyle(int style,Material hair,Material sheen,Material cloth,Material metal)
    {
        head.AddChild(fringe);
        if(SculptedHair(style,hair,sheen,cloth,metal))return;
        // Rounded crown, short at the temples and longer down the nape.
        Part(head,hair,Profile(24,new(.267f,0,0,.027f),new(.234f,.128f,.147f,.021f),
            new(.17f,.193f,.199f,.018f),new(.114f,.212f,.22f,.023f),new(.062f,.219f,.185f,.055f),
            new(-.08f,.201f,.122f,.109f),new(-.138f,.105f,.076f,.103f),new(-.141f,0,0)),default);
        if(style is 5 or 6){LayeredHair(style,hair,sheen,metal);return;}
        CutFringe(style,hair,sheen);
        BackLayers(style,hair,sheen);
        if(style is 1 or 8 or 10)TieHair(style,hair,cloth,metal);
    }
    static MeshInstance3D Link(Node3D root,Material mat,Vector3 a,Vector3 b,float radius,float? end=null)
    {
        Vector3 d=b-a;
        var m=Part(root,mat,new CylinderMesh{TopRadius=end??radius,BottomRadius=radius,Height=d.Length(),RadialSegments=7},
            (a+b)*.5f);
        m.Quaternion=new Quaternion(Vector3.Up,d.Normalized());
        return m;
    }

    void Glove(Node3D arm,int side,Material dark,Material cloth,Material gold)
    {
        var palm=Part(arm,dark,Shape(new(.065f,.054f,.057f),new(.012f,.065f,.075f),
            new(-.051f,.053f,.069f),new(-.064f,0,0)),new(0,-.502f,-.205f),new(17,0,0));
        palm.Scale=new(1.21f,1.10f,1.11f);
        var fingertip=Dye(new Color("333448"));
        for(int k=0;k<4;k++){
            float z=.047f-k*.031f;
            float len=k==0?.042f:k==2?.069f:.058f;
            var joint=new Vector3(-side*.008f,-.035f-len,z);
            Link(palm,fingertip,new(.023f*side,-.03f,z),joint,.020f,.016f);
            var tip=Link(palm,dark,joint,new(-.051f*side,-.026f-len,z-.004f),.016f,.012f);
            if(race==5)panteraClassicTips[side>0?1:0,k]=tip;
        }
        var thumb=Link(palm,fingertip,new(0,.023f,-.048f),new(-.053f*side,-.046f,-.06f),.024f,.017f);
        if(race==5)panteraClassicTips[side>0?1:0,4]=thumb;
        Part(palm,cloth,Shape(new(.047f,.06f,.069f),new(.027f,.066f,.076f)),default);
        Part(palm,gold,new SphereMesh{Radius=.014f,Height=.028f},new(side*.061f,.026f,0));
    }

    void ClawHand(Node3D arm,int side,Material dark,Material trim,Material bone)
    {
        var paw=(claws??=new Talons[2])[side>0?1:0]=new Talons();
        var hand=Part(arm,dark,Shape(new(.096f,.066f,.068f),new(.036f,.095f,.074f),
            new(-.042f,.114f,.088f),new(-.098f,.076f,.063f)),new(0,-.494f,-.198f),new(18,0,0));
        paw.Wrist=hand;
        Part(hand,bone,Shape(new(.128f,0,0),new(.052f,.088f,.036f),new(-.042f,.111f,.032f),
            new(-.115f,0,0,-.015f)),new(0,.012f,-.061f));
        var claw=Shape(new(.024f,.022f,.03f),new(0,.039f,.042f),new(-.037f,.031f,.043f,-.009f),
            new(-.095f,.019f,.026f,-.043f),new(-.159f,0,0,-.11f));
        for(int k=-1;k<=1;k++){
            float x=k*.077f;
            var joint=Part(hand,dark,Shape(new(.027f,.038f,.045f),new(-.034f,.035f,.043f),
                new(-.08f,.028f,.033f)),new(x,-.067f,-.01f),new(0,k*-9,k*11));
            Part(joint,trim,Shape(new(-.04f,.037f,.046f),new(-.057f,.037f,.044f)),default);
            paw.Knuckle[k+1]=joint;
            paw.Tip[k+1]=Part(joint,bone,claw,new(0,-.076f,0),new(9,0,0));
            paw.Tip[k+1].Scale=new(1,k==0?1.18f:.86f,1);
        }
        Part(hand,bone,claw,new(-.095f*side,0,.027f),new(27,side*37,-side*52)).Scale=Vector3.One*.78f;
    }

    void Dress(int route,int outfit,int detail,Material coat,Material trim,Material dark,
        Material gold,Material bone,Material glow)
    {
        var upper=Rig.UpperBodyPivot;
        var gem=Shape(new(.091f,0,0),new(0,.052f,.023f),new(-.091f,0,0));
        var fang=Shape(new(.103f,0,0),new(.021f,.102f,.062f),new(-.105f,.079f,.042f,-.04f),
            new(-.265f,0,0,-.121f,.076f));
        if(outfit>=4){
            if(outfit is 4 or 5 or 7 or Look.Academy)Robes(outfit,coat,trim,bone);
            else if(school)SchoolUniform(coat,trim,gold);
            else{
                Regalia(outfit,coat,trim,dark,gold,bone,gem);
                HangingCloth(outfit,coat,trim);
            }
            if(!(school && route==0 && detail==3))Accessories(route,detail,trim,dark,gold,bone,glow,fang,gem);
            return;
        }
        for(int i=0;i<2;i++){
            int s=i*2-1;
            var arm=i==0?Rig.LeftArmPivot:Rig.RightArmPivot;
            Part(arm,gold,Shape(new(0,.087f,.088f),new(-.025f,.088f,.087f)),new(0,-.447f,-.17f),new(24,0,0));
            Part(knees[i],trim,gem,new(0,-.046f,-.095f)).Scale=new(.83f,.85f,.66f);
            var fold=Dye(new Color("444760"));
            var thigh=Rig.VisualRoot.GetChild<Node3D>(i);
            Link(thigh,fold,new(.121f*s,-.123f,-.064f),new(.086f*s,-.332f,-.078f),.011f,.004f);
            Link(thigh,trim,new(.119f*s,-.12f,.06f),new(.09f*s,-.339f,.061f),.008f,.004f);
            Link(arm,fold,new(.113f*s,-.023f,-.012f),new(.102f*s,-.191f,-.085f),.007f,.004f);
            // Contrasting lapels and a pair of matching seams under the cape.
            foreach(int f in new[]{-1,1}){
                var p=new Vector3(s*.205f,.59f,.152f*f);
                var q=new Vector3(s*.108f,.32f,.175f*f);
                var r=new Vector3(s*.067f,.119f,.178f*f);
                Link(upper,trim,p,q,.021f,.013f);
                Link(upper,gold,q,r,.009f,.004f);
            }
            switch(outfit){
                case 0:
                    tails[i].Scale=new(.85f,.67f,1);
                    Part(arm,dark,gem,new(.102f*s,-.142f,-.036f),new(0,90,0));
                    Part(upper,trim,gem,new(.147f*s,.043f,-.157f),new(0,-s*36,5)).Scale=new(.82f,.48f,.8f);
                    break;
                case 1:
                    tails[i].Scale=new(1.28f,1.16f,1);
                    Part(arm,coat,Shape(new(-.06f,.113f,.122f),new(-.27f,.15f,.16f),
                        new(-.47f,.173f,.176f)),default,new(19,0,0)).Name="Sleeve";
                    Part(arm,trim,Shape(new(-.442f,.174f,.177f),new(-.474f,.178f,.18f)),default,new(19,0,0)).Name="SleeveTrim";
                    var lining=Silk(((ShaderMaterial)trim).GetShaderParameter("pigment").AsColor(),12);
                    lining.SetShaderParameter("piping",((ShaderMaterial)coat).GetShaderParameter("pigment").AsColor());
                    var fan=ClothGrid(18,32,(u,t)=>{
                        float width=.152f+.055f*Mathf.Sin(3.8f*t);
                        float fall=t*(.91f-.119f*Mathf.Abs(2*u-1));
                        float fold=.031f*Mathf.Sin(11*u+2*t);
                        return new Vector3(s*((u*2-1)*width+.147f*t),-fall,.035f+.235f*t+fold);
                    },s);
                    Part(upper,lining,fan,new(.146f*s,.591f,.151f),new(-16,0,8*s));
                    break;
                case 2:
                    ribbons[i].Visible=false;
                    var plate=ShoulderCap(i);
                    Part(plate,gold,Shape(new(.099f,0,0),new(.068f,.13f,.132f),new(.027f,.141f,.129f)),default);
                    for(int k=-2;k<=2;k++)
                        Link(plate,gold,new(.112f*s,.049f,k*.034f),new(.13f*s,-.096f,k*.034f-.04f),.009f,.005f);
                    for(int k=0;k<3;k++)
                        Part(upper,gold,gem,new(.072f*s,.4f-.088f*k,-.18f+.011f*k)).Scale=Vector3.One*.28f;
                    break;
                case 3:
                    tails[i].Scale=new(.65f,.75f,1);
                    var scales=ShoulderCap(i);
                    for(int k=0;k<3;k++)
                        Part(scales,k==1?trim:bone,fang,new(.068f*s,.086f-k*.078f,.033f-k*.035f),new(0,0,82*s))
                            .Scale=new(s*.71f,.85f-.12f*k,1.28f);
                    Part(knees[i],bone,fang,new(0,.01f,-.089f)).Scale=new(s*.75f,.71f,.46f);
                    Part(upper,bone,fang,new(.139f*s,.435f,-.141f),new(-14,0,-21*s)).Scale=new(-s,.93f,.57f);
                    break;
            }
        }
        HangingCloth(outfit,coat,trim);
        Part(upper,trim,Shape(new(.652f,.18f,.189f),new(.634f,.196f,.206f),new(.616f,.194f,.197f)),default,new(-8,0,-6));
        Part(upper,gold,gem,new(0,.093f,-.189f)).Scale=new(.86f,.69f,.82f);
        Part(upper,glow,gem,new(0,.094f,-.201f)).Scale=new(.55f,.48f,.62f);
        Accessories(route,detail,trim,dark,gold,bone,glow,fang,gem);
    }

    void Accessories(int route,int detail,Material trim,Material dark,Material gold,Material bone,Material glow,
        Mesh fang,Mesh gem)
    {
        var upper=Rig.UpperBodyPivot;
        var socket=Rig.WeaponSocket;
        switch(route){
            case 0:
                if(detail==3){
                    foreach(int side in new[]{-1,1})
                        Link(upper,gold,new(.119f*side,.571f,-.193f),new(.019f*side,.414f,-.226f),.006f);
                    Part(upper,gold,new TorusMesh{InnerRadius=.041f,OuterRadius=.051f},
                        new(0,.368f,-.227f),new(90,0,0));
                    Part(upper,glow,gem,new(0,.368f,-.227f)).Scale=new(.415f,.44f,.56f);
                }else if(detail==0){
                    var at=new Vector3(-.19f,.106f,-.123f);
                    for(int n=0;n<4;n++)
                        Part(head,gold,gem,at,new(0,28,n*45)).Scale=new(.32f,.58f,.52f);
                    Part(head,glow,new SphereMesh{Radius=.021f,Height=.041f},at+new Vector3(-.013f,0,-.019f));
                }else if(detail==1){
                    for(int n=-7;n<=7;n++)
                        Part(upper,gold,new TorusMesh{InnerRadius=.013f,OuterRadius=.021f},
                            new(n*.029f,.419f+.0029f*n*n,-.206f+.00089f*n*n),new(89,n%2*61,0));
                    Part(upper,glow,gem,new(0,.369f,-.205f)).Scale=Vector3.One*.64f;
                }else{
                    foreach(int s in new[]{-1,1}){
                        Part(head,dark,new CylinderMesh{TopRadius=.079f,BottomRadius=.081f,Height=.07f},new(.215f*s,-.024f,0),new(0,0,90));
                        Part(head,glow,new TorusMesh{InnerRadius=.044f,OuterRadius=.055f},new(.251f*s,-.024f,0),new(0,0,90));
                        Link(head,trim,new(.25f*s,0,0),new(.18f*s,.214f,.019f),.016f);
                    }
                    Link(head,dark,new(-.25f,0,0),new(-.093f,-.121f,-.233f),.008f);
                }
                break;
            case 4:
                Heirloom(detail,trim,gold,glow,gem);
                break;
            case 5:
                BrokenMask(detail,bone,dark,glow,gem);
                // The same blade profile slides into the sheath on either sword rig.
                goto case 1;
            case 1:
                Rig.SwordBladeMesh.Hide();
                socket.RotationDegrees=new(-48,0,-33);
                var sharp=Shape(new(1.43f,0,0,.133f),new(1.27f,.024f,.055f,.066f),new(.73f,.028f,.059f),
                    new(.09f,.034f,.069f),new(.036f,.036f,.072f));
                var blade=Part(socket,Rig.BladeMaterial,sharp,default);
                blade.Scale=new(.49f,detail==1?1.1f:1,detail==2?1.06f:.54f);
                ((ShaderMaterial)Rig.BladeMaterial.NextPass).SetShaderParameter("outline_width",.009f);
                Part(blade,trim,sharp,new(0,0,.018f)).Scale=new(1.05f,.96f,.52f);
                Part(socket,gold,new CylinderMesh{TopRadius=.05f,BottomRadius=.05f,Height=.13f},new(0,.099f,0));
                if(route==5){
                    for(int i=0;i<3;i++)
                        Part(socket,bone,fang,new(0,.045f,.089f),new(-120,i*120,0)).Scale=new(.37f,.72f,.56f);
                    Part(socket,glow,new TorusMesh{InnerRadius=.048f,OuterRadius=.057f},new(0,.119f,0));
                    break;
                }
                if(detail==1)
                    Part(socket,gold,new TorusMesh{InnerRadius=.064f,OuterRadius=.084f},new(0,.043f,0));
                if(detail==3){
                    var petal=new TorusMesh{InnerRadius=.034f,OuterRadius=.05f,Rings=20,RingSegments=8};
                    for(int i=0;i<6;i++){
                        float a=i*Mathf.Tau/6;
                        Part(socket,gold,petal,new(.057f*Mathf.Sin(a),.044f,.057f*Mathf.Cos(a)),new(0,i*60,0))
                            .Scale=new(.65f,1,1);
                    }
                    Part(socket,glow,gem,new(0,.103f,-.056f)).Scale=new(.44f,.59f,.44f);
                }
                for(int s=-1;s<=1;s+=2){
                    if(detail==2)
                        Part(socket,trim,fang,new(0,.082f,.068f*s),new(-133*s,0,0));
                    if(detail==0)
                        Link(socket,gold,new(0,.044f,0),new(0,.067f,.21f*s),.029f,.008f);
                }
                break;
            case 2:
                foreach(var child in socket.GetChildren())if(child is Node3D item)item.Hide();
                socket.RotationDegrees=new(-12,-57,-9);
                var grip=Part(socket,dark,new CylinderMesh{TopRadius=.028f,BottomRadius=.028f,Height=.34f},default);
                foreach(int s in new[]{-1,1}){
                    Vector3 a=new(0,s*.12f,0),b=new(0,s*.31f,-.139f),c=new(0,s*.599f,-.063f),d=new(0,s*.816f,.118f);
                    // The gold limb folds back into a fine point, leaving
                    // a hollow channel between the stave and luminous inlay.
                    var bend=new Vector3(0,s*.472f,-.124f);
                    Link(grip,gold,a,b,.026f,.036f);
                    Link(grip,trim,b,bend,.038f,.043f);
                    Link(grip,trim,bend,c,.043f,.024f);
                    Link(grip,gold,c,d,.026f,.003f);
                    Link(grip,glow,a,b+Vector3.Forward*.05f,.009f,.015f);
                    Link(grip,glow,b+Vector3.Forward*.05f,d,.013f,.001f);
                    strings[s<0?0:1]=Part(grip,glow,new CylinderMesh{TopRadius=1,BottomRadius=1,Height=1,RadialSegments=6},default);
                    if(detail==3){
                        Vector3 fork=new(0,s*.545f,-.263f),tip=new(0,s*.754f,-.188f);
                        Link(grip,bone,b,fork,.039f,.054f);
                        Link(grip,bone,fork,tip,.054f,.002f);
                        Link(grip,glow,tip,d,.012f,.004f);
                        Part(grip,glow,gem,(fork+c)*.5f,new(0,90,0)).Scale=new(1,1.36f,1.1f);
                    }else if(detail==1){
                        for(int i=0;i<3;i++)Part(grip,glow,gem,b,new(30+i*60,90,0)).Scale=new(.56f,1.63f,1);
                    }else if(detail==2){
                        for(int i=0;i<4;i++)
                            Part(grip,i%2==0?bone:glow,fang,b+new Vector3(0,s*.071f*i,0),new(s*118+18*i,0,0))
                                .Scale=new(.39f,1.73f-i*.21f,.71f);
                    }
                }
                break;
            case 3:
            {
                var menosAccessoryBefore=MenosV4Before(head);
                Part(head,glow,gem,new(0,.106f,-.325f)).Scale=new(.47f,.77f,.34f);
                foreach(int s in new[]{-1,1}){
                    Part(head,trim,fang,new(.131f*s,-.057f,-.291f),new(-24,0,-s*22)).Scale=new(.36f*s,.69f,.29f);
                    if(detail==0)
                        Part(head,dark,fang,new(.167f*s,.153f,-.166f),new(159,0,-27*s)).Scale=new(.66f*s,.83f,.73f);
                    else if(detail==1){
                        for(int k=0;k<3;k++)
                            Part(head,k==1?gold:bone,fang,new(s*(.034f+.065f*k),.175f,-.225f),new(138,0,-s*(9+12*k)))
                                .Scale=new(.57f*s,1.1f-k*.15f,.77f);
                    }else if(detail==3){
                        var fin=Shape(new(.292f,0,0,.206f,.218f*s),new(.104f,.05f,.07f,.059f,.079f*s),
                            new(.02f,.05f,.066f),new(-.139f,0,0,-.059f,-.049f*s));
                        var at=new Vector3(s*.202f,-.021f,-.203f);
                        Part(head,bone,fin,at);
                        Part(head,trim,fin,at+Vector3.Forward*.039f).Scale=new(.88f,.86f,.61f);
                    }else{
                        Part(head,bone,fang,new(s*.088f,-.174f,-.299f),new(147,0,11*s)).Scale=new(.52f*s,.57f,.66f);
                        Part(head,dark,gem,new(s*.033f,-.157f,-.332f),new(0,0,-s*52)).Scale=new(.49f,.71f,.34f);
                    }
                }
                MenosV4RememberNew(head,menosAccessoryBefore);
                break;
            }
        }
    }
}



