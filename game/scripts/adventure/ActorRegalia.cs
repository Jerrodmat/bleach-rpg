using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    void Regalia(int outfit,Material coat,Material trim,Material dark,Material gold,
        Material bone,Mesh gem)
    {
        var upper=Rig.UpperBodyPivot;
        Color tint=((ShaderMaterial)coat).GetShaderParameter("pigment").AsColor();
        Color edge=((ShaderMaterial)trim).GetShaderParameter("pigment").AsColor();
        bool glacier=outfit==8;
        // A continuous seat bridges the thigh pivots when one knee lifts.
        // Keep the side high and tuck both lower edges inside the trouser.
        Part(upper,Dye(tint.Darkened(.055f)),Shape(new(.081f,.216f,.151f),
            new(.014f,.248f,.159f),new(-.054f,.269f,.165f),
            new(-.093f,.265f,.144f),new(-.126f,.17f,.091f),
            new(-.137f,.071f,.041f),new(-.14f,0,0)),default);
        if(glacier){
            haori=Silk(tint,8);
            haori.SetShaderParameter("piping",edge);
            // A short stand collar leaves enough space for the chin in a crouch.
            Part(upper,trim,Shape(new(.728f,.113f,.116f),new(.713f,.126f,.126f),
                new(.653f,.164f,.147f)),default);
            Part(upper,gold,gem,new(0,.669f,-.147f)).Scale=new(.32f,.42f,.43f);
        }
        if(outfit==6){
            // The shallow yoke tapers to a ribbed waist, with a bias seam
            // running around the armhole and down each side of the spine.
            var jacket=Silk(tint,9);
            jacket.SetShaderParameter("piping",edge);
            var pattern=ClothGrid(72,26,(u,v)=>{
                float a=u*Mathf.Tau;
                float waist=Mathf.SmoothStep(.21f,.88f,v);
                float tension=Mathf.Sin(a*5+v*1.9f)*.006f*Mathf.Sin(v*Mathf.Pi);
                float fold=.012f*Mathf.Sin(19*v+.72f*Mathf.Cos(a*3))*waist;
                // Short creases radiate from the side seam towards the zip.
                float crease=Mathf.Sin(v*31+.72f*Mathf.Sin(3*a)-4*Mathf.Abs(Mathf.Sin(a)));
                fold+=.009f*crease*Mathf.SmoothStep(.37f,.93f,v)*Mathf.Abs(Mathf.Sin(2*a));
                float yoke=1-Mathf.SmoothStep(0,.156f,v);
                float w=.316f-.084f*waist+tension+fold-.059f*yoke;
                float d=.207f-.035f*waist+tension+.52f*fold-.042f*yoke;
                float rise=.023f*Mathf.Cos(a*2)*(1-v);
                return new(w*Mathf.Sin(a),.646f-.48f*v+rise,-d*Mathf.Cos(a));
            });
            Part(upper,jacket,pattern,default);
            Part(upper,dark,Shape(new(.208f,.236f,.181f),new(.182f,.239f,.184f),
                new(.141f,.225f,.17f)),default);
        }

        // The raised belt seats at the narrowest part of the torso. The hip
        // flares below it, leaving the leg line uninterrupted.
        float ease=glacier?.014f:0;
        Part(upper,dark,Shape(new(.155f,.229f+ease,.174f+ease),new(.139f,.238f+ease,.182f+ease),
            new(.068f,.254f+ease,.19f+ease),new(.062f,.245f+ease,.185f+ease)),default);
        if(glacier)
            Part(upper,trim,Shape(new(.151f,.25f,.199f),new(.14f,.255f,.201f)),default);
        float buckle=-.193f-ease;
        Part(upper,gold,gem,new(0,.107f,buckle),new(0,0,90)).Scale=new(.66f,.64f,.58f);
        Part(upper,trim,gem,new(0,.107f,buckle-.011f),new(0,0,90)).Scale=new(.46f,.44f,.41f);

        for(int i=0;i<2;i++){
            int s=2*i-1;
            var arm=i==0?Rig.LeftArmPivot:Rig.RightArmPivot;
            if(outfit!=9)tails[i].Hide();
            if(outfit!=6)ribbons[i].Hide();
            // The full sleeve and the armored gauntlet have their own cuff.
            foreach(var child in arm.GetChildren())
                if(child is MeshInstance3D m && m.MaterialOverride==trim)m.Hide();
            switch(outfit){
                case 6:
                    // Independent hip vents, cut on a bias from the belt.
                    // Allow the leading half to lift without opening the back.
                    var facing=Silk(tint,13);
                    facing.SetShaderParameter("piping",edge);
                    var tab=ClothGrid(34,16,(u,t)=>{
                        float a=Mathf.Lerp(.14f+.24f*t,Mathf.Pi-.027f*t,u);
                        float hip=Mathf.Sin(a);
                        float dart=.008f*Mathf.Sin(8*a+1.25f*t)*t;
                        float width=.234f+.063f*t+dart;
                        float depth=.172f+.052f*t+.5f*dart;
                        float drop=.13f+.039f*hip+.022f*Mathf.Cos(3*a)-.017f*s;
                        return new Vector3(s*hip*width,.111f-drop*t,-depth*Mathf.Cos(a));
                    },s);
                    Part(upper,facing,tab,default);
                    // A cropped sleeve leaves a long stretch of fitted forearm.
                    // Narrow double stripes sit on the same bias as its cuff.
                    var sleeve=Silk(tint,10);
                    sleeve.SetShaderParameter("piping",edge);
                    var cut=ClothGrid(40,20,(u,v)=>{
                        float a=u*Mathf.Tau;
                        float inset=.013f*Mathf.Sin(Mathf.Pi*v);
                        float w=.129f+.017f*v-inset+.004f*Mathf.Sin(a*4+v*5)
                            -.025f*(1-Mathf.SmoothStep(0,.149f,v));
                        float y=.031f-.357f*v-.027f*Mathf.Cos(a-.48f*s)*v;
                        return new(w*Mathf.Cos(a),y,w*Mathf.Sin(a));
                    },s);
                    Part(arm,sleeve,cut,default,new(17,0,0));
                    Part(arm,dark,Shape(new(-.32f,.119f,.119f),new(-.352f,.101f,.105f),
                        new(-.385f,.088f,.092f)),default,new(21,0,0));
                    break;
                case 8:
                    // The fitted waist gives way to two tails. Keep the
                    // slit clear of the leading leg during the high kick.
                    var panel=ClothGrid(52,48,(u,t)=>{
                        float skirt=Mathf.SmoothStep(.35f,.94f,t);
                        float split=Mathf.SmoothStep(.348f,.757f,t);
                        float a=Mathf.Lerp(.087f+1.18f*split,Mathf.Pi-.098f*skirt,u);
                        float waist=Mathf.SmoothStep(.055f,.296f,t);
                        float flare=Mathf.SmoothStep(.32f,.51f,t);
                        // A knife pleat unrolls on either side of the rear vent.
                        // Its valley starts just below the belt. Taper the
                        // front corner to keep the facing clear of a raised knee.
                        float pleat=Mathf.SmoothStep(.38f,.87f,t);
                        float valley=Mathf.Max(0,1-Mathf.Abs(u-.81f-.067f*pleat)*15f);
                        float seam=Mathf.Sin(a*7+.7f*t)-1.36f*valley;
                        float folds=.024f*seam*skirt+.004f*Mathf.Cos(t*34+a*4)*(1-skirt);
                        float yoke=1-Mathf.SmoothStep(0,.08f,t);
                        float easeHip=flare*(1-Mathf.SmoothStep(.61f,.8f,t));
                        float w=.32f-.091f*waist+.063f*flare+.31f*skirt+folds-.151f*yoke+.03f*easeHip;
                        float d=.208f-.033f*waist+.034f*flare+.163f*skirt+folds*.5f-.061f*yoke+.052f*easeHip;
                        float turnback=1-Mathf.SmoothStep(0,.15f,u);
                        float fall=1.371f*t-.24f*skirt*Mathf.Cos(a)+.045f*skirt*seam
                            -.097f*turnback*skirt+.036f*skirt*Mathf.Sin(3*a);
                        return new Vector3(s*w*Mathf.Sin(a),.626f+.045f*yoke-fall,
                            -d*Mathf.Cos(a)+.141f*skirt-.029f*valley*pleat-.051f*turnback*easeHip);
                    },s);
                    Part(upper,haori!,panel,default);
                    for(int j=0;j<3;j++)
                        Part(upper,gold,gem,new(.086f*s,.49f-.12f*j,-.209f+.015f*j))
                            .Scale=new(.295f,.222f,.54f);
                    // Flatten the epaulette into a pointed cap over the deltoid.
                    var epaulette=ShoulderCap(i);
                    Part(epaulette,trim,Shape(new(.098f,.038f,.042f),new(.071f,.097f,.106f),
                        new(.033f,.145f,.129f,0,.022f*s),new(.012f,.132f,.122f,0,.013f*s)),default);
                    Part(epaulette,gold,Shape(new(.035f,.147f,.13f,0,.023f*s),
                        new(.023f,.146f,.131f,0,.02f*s)),default);
                    Part(arm,coat,Shape(new(-.218f,.106f,.113f),new(-.275f,.129f,.134f),
                        new(-.316f,.135f,.134f),new(-.356f,.111f,.116f),
                        new(-.428f,.083f,.091f)),default,new(21,0,0));
                    break;
                case 9:
                    tails[i].Scale=new(.74f,i==0?.86f:.73f,1);
                    // Thin, swept ribs grow from the back and break just
                    // before the sternum, tapering into the waist.
                    for(int j=0;j<3;j++){
                        float w=1-j*.103f;
                        var rib=Shape(new(.079f,0,0,.187f,.04f*s),new(.069f,.044f,.031f,.141f,.19f*s),
                            new(.048f,.044f,.045f,.038f,.266f*s),new(.035f,.042f,.054f,-.083f,.241f*s),
                            new(.022f,.052f,.044f,-.151f,.172f*s),new(-.008f,.057f,.034f,-.188f,.101f*s),
                            new(-.064f,0,0,-.206f,.024f*s));
                        Part(upper,bone,rib,new(0,.482f-.105f*j,0)).Scale=new(w,1,w);
                    }
                    var carapace=ShoulderCap(i);
                    Part(carapace,bone,Shape(new(.188f,0,0,.087f,.197f*s),new(.104f,.103f,.119f,.035f,.092f*s),
                        new(.025f,.155f,.138f,0,.023f*s),new(-.055f,.136f,.134f,-.018f,.013f*s),
                        new(-.114f,.081f,.096f,-.049f,.059f*s),new(-.159f,0,0,-.073f,.113f*s)),default);
                    Part(carapace,trim,gem,new(.067f*s,.009f,-.139f),new(0,-18*s,-24*s)).Scale=new(.66f,.91f,.71f);
                    Part(knees[i],bone,Shape(new(.077f,0,0),new(.008f,.098f,.048f),new(-.228f,0,0)),
                        new(0,0,-.088f));
                    break;
            }
        }
    }
}

