using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Body pieces use actor space. The weapon is authored along the grip's local Y
    // axis so the ordinary stance and attack poses carry the new mesh.
    void MaskSchool(string name)
    {
        var hand = new Forge();
        float growth = Peak ? 1.22f : 1;
        Vector3 H(float x,float y,float z=0) => new(x*growth,y*growth,z*growth);

        void Cut(float x,float y,float endX,float endY,float width,float bow=0,float z=0)
        {
            var a=H(x,y,z);
            var c=H(endX,endY,z);
            var b=a.Lerp(c,.46f)+H(bow,0);
            hand.Stroke(a,b,width*.47f,width,ink,bone);
            hand.Stroke(b,c,width,0,bone,edge);
            hand.Stroke(a+H(.018f,.015f,.023f),b+H(.024f,0,.032f),.016f,.028f,tone,edge);
        }

        void Grip(float top,float width=.039f)
        {
            hand.Stroke(H(0,-.17f),H(0,top),width,width*.73f,ink,bone);
            for(int i=0;i<4;i++)
                hand.Arc(H(0,-.12f+i*.057f),H(width*1.2f,0),H(0,0,width*.94f),.008f,i%2==0?gold:tone,count:10);
        }

        void Yoke(float y,float width,float height=.07f)
        {
            var a=H(-width,y+height);
            var b=H(0,y);
            var c=H(width,y+height);
            hand.Stroke(a,b,0,.05f,bone,edge);
            hand.Stroke(b,c,.05f,0,bone,edge);
        }

        void Head(float x,float y,float width,float height,int sides=0)
        {
            var p=H(x,y);
            if(sides>2)
                hand.Arc(p,H(width,0),H(0,height),.026f,bone,Mathf.Pi/2,Mathf.Tau,sides);
            else
            {
                hand.Stroke(p-H(0,height),p,0,width,ink,edge);
                hand.Stroke(p,p+H(0,height),width,0,bone,tone);
            }
            hand.Stroke(p-H(0,height*.64f),p+H(0,height*.64f),.018f,.018f,tone,edge);
        }

        void Jaws(float low,float height,float spread,int teeth,float slant=0)
        {
            Grip(low+.1f,.063f);
            for(int s=-1;s<=1;s+=2)
            {
                var root=H(s*.07f,low);
                var hinge=H(s*spread+slant*.45f,low+height*.46f);
                var tip=H(s*spread*.41f+slant,low+height);
                hand.Stroke(root,hinge,.064f,.092f,ink,bone);
                hand.Stroke(hinge,tip,.092f,0,bone,edge);
                for(int i=1;i<=teeth;i++)
                {
                    var p=hinge.Lerp(tip,i/(teeth+1f));
                    hand.Stroke(p,p+H(-s*.13f,.06f),.037f,0,bone,tone);
                }
            }
        }

        void Talons(int count,float start,float length,float spread,float rake)
        {
            Grip(start+.12f,.068f);
            Yoke(start,spread*.63f);
            for(int i=0;i<count;i++)
            {
                float f=2f*i/(count-1)-1;
                Cut(f*spread*.57f,start,f*spread+rake,start+length*(1-.24f*Mathf.Abs(f)),.068f,rake*.38f,.022f*i);
            }
        }

        void Spines(int count,float length,float width,float bias)
        {
            Grip(length,.061f);
            Cut(0,.11f,bias,length,width*.45f,bias*.28f);
            for(int i=0;i<count;i++)
            {
                int s=i%2==0?1:-1;
                float y=.19f+i*(length-.31f)/count;
                Cut(bias*y/length,y,s*width+bias*y/length,y+.23f,width*.27f);
            }
        }

        void Axe(float reach,float span,float height,bool doubleHead=false,float slant=0)
        {
            Grip(reach,.059f);
            for(int s=doubleHead?-1:1;s<=1;s+=2)
            {
                var heel=H(0,reach-height*.56f);
                var crest=H(s*span*.7f+slant,reach);
                var outer=H(s*span+slant,reach-height*.71f);
                hand.Stroke(heel,crest,.063f,height*.42f,ink,bone);
                hand.Stroke(crest,outer,height*.42f,0,bone,edge);
                hand.Stroke(heel,outer,.068f,0,tone,edge);
            }
        }

        void ArcBlade(float y,float width,float length,float start,float sweep,float thickness)
        {
            Grip(y+.13f,.052f);
            Vector3 P(float a) => H(width*Mathf.Cos(a),y+length*Mathf.Sin(a));
            const int segments=16;
            for(int i=0;i<segments;i++)
            {
                float t=i/(float)segments;
                float a=start+t*sweep;
                float b=start+(i+1f)/segments*sweep;
                hand.Stroke(P(a),P(b),thickness*(1-t),thickness*(1-(i+1f)/segments),bone,edge);
            }
            hand.Stroke(H(0,y-.21f),P(start),.059f,.058f,ink,bone);
        }

        void Links(int count,float length,float drift,bool spur=false)
        {
            Grip(.26f);
            for(int i=0;i<count;i++)
            {
                float t=(i+1f)/count;
                var c=H(drift*t*t,length*t);
                hand.Arc(c,i%2==0?H(.093f,0):H(0,0,.093f),H(0,length/count*.71f),.021f,bone,count:12);
                if(spur && i%2==0)Cut(drift*t*t,length*t,drift*t*t+.22f,length*t+.12f,.046f);
            }
        }

        void Rails(float length,float radius,int tubes,float shift=0,bool capped=false)
        {
            Grip(.33f,.075f);
            for(int i=0;i<tubes;i++)
            {
                float a=i*Mathf.Tau/tubes;
                var radial=H(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);
                var muzzle=H(shift,length)+radial;
                hand.Stroke(H(0,.27f),H(0,.45f)+radial,.067f,.061f,ink,bone);
                hand.Stroke(H(0,.45f)+radial,muzzle,.061f,.048f,bone,edge);
                hand.Arc(muzzle,H(.059f,0),H(0,0,.059f),.014f,tone,count:10);
                if(capped)hand.Stroke(muzzle,H(shift,length+.23f),.05f,0,bone,edge);
            }
            hand.Arc(H(shift*.24f,length*.63f),H(radius+.053f,0),H(0,0,radius+.053f),.024f,gold,count:18);
        }

        void Lattice(float y,float width,float height,int corners,bool cross=false)
        {
            Grip(y,.053f);
            Head(0,y,width,height,corners);
            Head(0,y,width*.57f,height*.58f,corners);
            if(cross)
            {
                Yoke(y,width*1.14f,-.035f);
                Cut(-width,y-height*.4f,width,y+height*.4f,.041f);
            }
        }

        void Panther(bool darts)
        {
            MaskHorns(2,.17f,.19f,.04f,branch:false);
            WhipTail(.63f,1.43f,bone);
            Talons(darts?4:5,.08f,darts?.39f:.60f,.22f,.08f);
            if(!darts)PantherArmor();
            if(!darts)return;
            // The ranged path grows racks of elbow darts behind both arms.
            for(int side=-1;side<=1;side+=2)
            {
                var rack=new Forge();
                for(int n=0;n<3;n++)
                {
                    var joint=new Vector3(side*(.12f+.09f*n),.08f-.14f*n,.08f);
                    rack.Stroke(default,joint,.07f,.092f,ink,bone);
                    rack.Stroke(joint,new(side*(.83f+.1f*n),.36f-.27f*n,.22f),.092f,0,bone,tone);
                }
                Attach(rack,new(.31f*side,1.37f,.18f),MotionKind.Shield,side);
            }
            for(int i=-1;i<=1;i++)
            {
                var root=H(.12f*i,-.06f);
                hand.Stroke(root,H(.23f*i,-.52f),.058f,0,bone,edge);
            }
        }

        void WhipTail(float drift,float reach,Color hue)
        {
            var tail=new Forge();
            Vector3 P(float t)=>new(drift*Mathf.Sin(t*4.3f),t*t-.53f*Mathf.Sin(t*Mathf.Pi),reach*t);
            for(int i=0;i<16;i++)
                tail.Stroke(P(i/16f),P((i+1)/16f),.076f-.003f*i,.073f-.003f*i,hue,hue.Lightened(.20f),Vector3.Up);
            Attach(tail,new(0,.88f,.20f),MotionKind.Tail);
        }

        void BatLance(bool second)
        {
            BatMembranes(second);
            if(second)BatHide();
            MaskHorns(2,.19f,second?.88f:.42f,second?.43f:.11f,branch:false);
            if(second)WhipTail(-.49f,1.70f,ink);
            var jade=new Color("37f9aa");
            for(int s=-1;s<=1;s+=2)
            {
                var mid=H(s*.035f,s*.74f);
                var tip=H(0,s*(second?1.37f:1.02f));
                hand.Stroke(Vector3.Zero,mid,.032f,.056f,jade,Colors.White);
                hand.Stroke(mid,tip,.056f,0,jade,Colors.White);
                if(second && name=="Black Antlers")
                {
                    var kink=mid+H(s*.16f,.13f*s);
                    hand.Stroke(mid,kink,.048f,.021f,jade,edge);
                    hand.Stroke(kink,tip,.021f,0,jade,edge);
                }
            }
        }

        void SharkTooth(bool rain)
        {
            MaskFin(2,rain?.88f:1.18f,1.44f,rain?.23f:.63f);
            MaskPauldron(2,.42f,.13f,.27f);
            if(!rain)SharkArmor();
            Grip(.24f,.11f);
            var heel=H(.04f,.28f);
            var point=H(-.13f,rain?1.24f:1.51f);
            hand.Stroke(H(0,-.20f),heel,.09f,.21f,ink,bone);
            hand.Stroke(heel,point,.21f,0,bone,Colors.White);
            for(int i=0;i<3;i++)
                hand.Stroke(H(-.11f,.29f+.087f*i,.085f),H(.12f,.36f+.087f*i,.085f),.021f,0,ink,tone);
            if(rain)
                for(int i=-2;i<=2;i++)
                    hand.Stroke(H(i*.16f,.60f,.18f),H(i*.22f,.94f-.08f*Mathf.Abs(i),.18f),.052f,0,new Color("4acfff"),edge);
        }

        void Pistol(Forge gun)
        {
            gun.Stroke(H(-.21f,-.12f),H(.095f,.04f),.057f,.086f,ink,bone);
            gun.Stroke(H(.11f,-.15f),H(.11f,.52f),.104f,.085f,bone,ink);
            gun.Stroke(H(.11f,.52f),H(.11f,.79f),.072f,.065f,ink,edge);
            gun.Arc(H(.11f,.79f),H(.069f,0),H(0,0,.069f),.018f,bone,count:12);
            gun.Arc(H(-.025f,.15f),H(.105f,0),H(0,.11f),.017f,gold,count:12);
            for(int i=0;i<3;i++)
                gun.Stroke(H(.02f,.26f+.08f*i),H(-.08f,.19f+.08f*i),.039f,0,bone,edge);
        }

        switch(name)
        {
            // Hollow mutations start at the mask, ribcage and spine.
            case "Caustic Coil":
                MaskRibs(4,.47f,-.18f,.20f); MaskTail(8,1.32f,.82f,.32f);
                Jaws(.27f,.84f,.29f,5,.13f); break;
            case "Fish Spines":
                MaskFin(7,.66f,1.25f,.86f); MaskHorns(2,.34f,.43f,-.3f);
                Spines(8,.99f,.32f,0); break;
            case "Six Footfalls":
                MaskLegs(3,1.12f,-.50f,.47f); MaskHorns(1,.21f,.43f,.21f);
                Talons(3,.15f,.55f,.32f,.28f); break;
            case "Screech Nest":
                MaskPods(5,.57f,1.41f,.38f); MaskWreath(7,.64f,1.83f,.37f,1.42f);
                Grip(.88f); Head(0,.94f,.27f,.35f,5); Cut(-.26f,1.03f,-.18f,1.44f,.08f); break;
            case "Deep Angler":
                MaskTail(7,1.03f,1.06f,-.37f); MaskPods(1,.0f,2.42f,.26f);
                Links(7,.96f,.25f); Jaws(1.0f,.43f,.22f,3,-.10f); break;
            case "Nettle Lamp":
                MaskWreath(10,.75f,1.95f,.32f,2.8f); MaskCape(5,.56f,.92f,.07f);
                Grip(.98f); Lattice(1.06f,.29f,.33f,6); Talons(4,.54f,.49f,.31f,-.04f); break;
            case "Broken Shackle":
                MaskWreath(4,1.03f,1.46f,.26f,3.8f); MaskCape(2,.43f,1.06f,.44f);
                Links(5,1.13f,-.34f,true); Yoke(.21f,.29f,-.11f); break;
            case "Lion Mask":
                MaskWreath(14,.58f,1.82f,.24f,5.9f); MaskRibs(3,.61f,-.13f,.40f);
                Axe(.97f,.38f,.39f,true); Talons(3,.14f,.35f,.20f,0); break;
            case "Sand Eel":
                MaskFin(4,.39f,1.04f,.21f); MaskTail(11,1.56f,-.34f,.49f);
                ArcBlade(.73f,.31f,.41f,-.20f,2.41f,.12f); Cut(0,.41f,-.31f,.71f,.079f); break;
            case "Sun Worm":
                MaskWreath(11,.55f,1.72f,.42f,5.25f); MaskTail(5,1.08f,-.49f,-.29f);
                Grip(.67f,.075f); Lattice(.80f,.34f,.31f,10); Jaws(.89f,.42f,.24f,4); break;
            case "Dune Giant":
                MaskPauldron(3,.87f,.35f,.60f); MaskFin(3,.59f,1.41f,.29f);
                Grip(.83f,.071f); Head(0,.96f,.36f,.19f); Yoke(.91f,.42f,.12f); break;
            case "Body Thief":
                MaskCape(3,.62f,1.35f,-.37f); MaskLegs(2,.84f,.45f,.67f);
                Spines(5,1.23f,.27f,.31f); Cut(.04f,.31f,-.41f,1.06f,.075f,-.21f); break;
            case "Choir Maw":
                MaskCape(7,.93f,1.46f,.18f,true); MaskRibs(3,.39f,.03f,.25f);
                Grip(.42f); Head(0,.54f,.22f,.28f,3);
                hand.Stroke(H(0,.51f),H(0,1.36f),.13f,0,new Color("e21c30"),Colors.White); break;
            case "Golden Cage":
                MaskWreath(6,1.01f,1.34f,.29f,6.25f); MaskRibs(3,.51f,-.21f,.19f);
                Lattice(.92f,.33f,.39f,4,true); break;
            case "Lone Hunter":
                MaskHorns(2,.40f,.78f,.41f); MaskTail(7,1.12f,.06f,-.53f);
                Talons(2,.20f,.67f,.19f,-.23f); Cut(.01f,.19f,.24f,.39f,.07f); break;
            case "Deep Brood":
                MaskPods(8,.83f,1.18f,.32f); MaskLegs(2,1.28f,-.45f,.52f);
                Rails(.85f,.24f,5); Head(0,.58f,.12f,.25f); break;
            case "Reef Shield":
                MaskPauldron(4,.78f,-.42f,.48f); MaskFin(4,.66f,1.27f,.46f);
                Grip(.72f,.079f); Lattice(.56f,.42f,.40f,8,true); Cut(0,.61f,0,1.20f,.11f); break;
            case "Green Grip":
                MaskLegs(2,1.13f,.59f,.52f); MaskTail(10,1.35f,.52f,.63f);
                Jaws(.23f,.70f,.23f,2,-.14f); Links(4,.74f,.10f); break;
            case "Tall Tusk":
                MaskHorns(2,.53f,1.10f,-.24f); MaskPauldron(2,.76f,.32f,.61f);
                Talons(2,.16f,1.04f,.34f,.10f); Head(0,.38f,.18f,.18f,4); break;
            case "Night Sniffer":
                MaskHorns(2,.30f,.70f,-.51f); MaskCape(3,.43f,.84f,.20f);
                ArcBlade(.75f,.43f,.32f,1.6f,-2.32f,.088f); Cut(0,.20f,.44f,.58f,.075f); break;
            case "Hound Pack":
                MaskWreath(3,.96f,1.61f,.37f,3.14f); MaskTail(3,.70f,-.31f,.21f);
                Talons(3,.29f,.69f,.22f,-.11f); Jaws(.18f,.32f,.29f,2); break;
            case "Knit Bone":
                MaskRibs(7,.64f,.20f,.22f); MaskCape(2,.54f,.61f,-.22f);
                Jaws(.23f,.84f,.35f,6); Head(0,.66f,.11f,.28f); break;
            case "Rift Stalker":
                MaskWreath(5,.95f,1.72f,.54f,4.4f); MaskCape(4,.72f,1.06f,.60f);
                Grip(1.16f); Cut(0,.14f,.18f,1.34f,.103f,-.11f); Lattice(.65f,.25f,.38f,4); break;
            case "Twin Husk":
                MaskRibs(4,.52f,.14f,.29f); MaskHorns(2,.19f,.67f,.47f,branch:false);
                Grip(.19f); Cut(0,.08f,.18f,1.17f,.14f,-.14f);
                var sabre=new Forge();
                sabre.Stroke(default,new(-.21f,.96f,-.24f),.13f,0,ink,bone);
                Attach(sabre,new(-.55f,.87f,-.21f),MotionKind.Shield,-1); break;
            case "Ivory Hunter":
                MaskHorns(4,.43f,.66f,-.18f); MaskCape(3,.77f,1.32f,.24f);
                Grip(.75f); Cut(0,.12f,-.15f,1.37f,.092f,.10f); Yoke(.25f,.32f,.11f); break;
            case "Broken Horn":
                MaskHorns(2,.20f,.74f,-.24f,branch:false); MaskCape(5,.46f,1.15f,.04f);
                Grip(.22f); hand.Stroke(H(0,.18f),H(.04f,1.49f),.086f,.021f,ink,ink);
                Links(4,-.43f,.17f); break;

            // Arrancar change the carried weapon as well as the mask remnants.
            case "Blue Prowler":
                Panther(false); break;
            case "Steel Skin":
                MaskPauldron(4,.71f,.17f,.60f); MaskRibs(5,.45f,.10f,.19f);
                Axe(.74f,.35f,.31f,true); Head(0,.70f,.25f,.20f,8); break;
            case "Echo Step":
                MaskCape(3,.64f,1.08f,.45f); MaskWreath(4,.82f,1.31f,.18f,3.2f);
                Grip(.79f); Cut(-.12f,.2f,-.31f,1.07f,.061f,-.05f); Cut(.12f,.2f,.26f,.82f,.057f,.06f); break;
            case "Pulse Hunter":
                MaskWreath(3,.57f,1.71f,.29f,5.6f); MaskPods(3,.72f,1.40f,.23f);
                Rails(1.04f,.13f,2,.09f); Lattice(.50f,.14f,.17f,5); break;
            case "Eight Ribbons":
                MaskLegs(4,1.61f,.87f,.47f);
                Links(8,1.19f,.42f); ArcBlade(.71f,.27f,.48f,-1.05f,2.7f,.073f); break;
            case "Jade Lancer":
                MaskLegs(2,.56f,-.48f,1.11f); MaskHorns(2,.21f,.49f,-.58f);
                Cut(0,-.11f,0,-.91f,.12f,-.04f);
                Grip(1.02f); Cut(0,.78f,.03f,1.58f,.14f,.07f); Yoke(.88f,.21f,-.11f); break;
            case "Windmill":
                MaskWreath(4,.88f,1.50f,.52f,6.26f); MaskCape(2,.64f,.81f,-.60f);
                Lattice(.77f,.29f,.26f,6); Yoke(.79f,.43f,.02f); Yoke(.79f,.43f,-.02f); break;
            case "Wing Sickle":
                MaskFin(6,1.36f,1.60f,.34f); MaskCape(2,.46f,1.28f,.25f);
                ArcBlade(.95f,.48f,.44f,-.45f,2.88f,.13f); Cut(0,.75f,-.33f,1.24f,.12f); break;
            case "Sun Fists":
                MaskPauldron(3,.74f,.47f,.61f); MaskWreath(8,.62f,1.44f,.21f,5.5f);
                Grip(.45f,.11f); Head(0,.44f,.26f,.24f,8); Talons(5,.27f,.36f,.30f,0); break;
            case "Lava Horn":
                MaskHorns(3,.41f,.92f,.27f); MaskFin(5,.70f,1.32f,.41f);
                Rails(1.22f,.13f,3,-.18f,true); Yoke(.36f,.24f,.12f); break;
            case "Brass Bull":
                MaskHorns(2,.64f,.62f,-.14f); MaskPauldron(2,.83f,-.11f,.43f);
                Jaws(.18f,.59f,.41f,0); Head(0,.31f,.19f,.22f,4); break;
            case "Split Jaw":
                MaskRibs(3,.66f,.37f,.25f); MaskHorns(4,.30f,.39f,.27f);
                Jaws(.18f,.89f,.31f,1); Yoke(.52f,.21f,-.10f); break;
            case "Spike Tail":
                MaskTail(9,1.62f,.95f,0);
                for(int s=-1;s<=1;s+=2)MaskTail(7,1.24f,.39f,s*.95f);
                Links(6,.94f,-.41f,true); Cut(-.39f,.88f,-.54f,1.28f,.105f,-.05f); break;
            case "Iron Tumble":
                MaskPauldron(5,.76f,-.26f,.58f); MaskWreath(6,.59f,.91f,.22f,5.95f);
                Grip(.71f,.075f); Lattice(.49f,.35f,.30f,10,true); Yoke(.34f,.43f,-.12f); break;
            case "Split Teeth":
                MaskRibs(6,.66f,-.32f,.36f); MaskPods(4,.73f,1.62f,.20f);
                Talons(5,.27f,.65f,.33f,-.12f); Yoke(.53f,.37f,.10f); break;
            case "Cannon Arm":
                MaskPauldron(2,.94f,.25f,-.45f); MaskPods(1,.83f,1.56f,.31f);
                Grip(.28f,.09f);
                for(int s=-1;s<=1;s+=2)
                    hand.Stroke(H(0,.22f),H(s*.22f,1.09f),.096f,.063f,bone,ink);
                hand.Stroke(H(0,.22f),H(0,1.21f),.084f,0,gold,Colors.White); break;
            case "Flood Shark":
                SharkTooth(false); break;
            case "Dark Pinion":
                // The beam path keeps a smooth javelin and long coat. Only
                // the thunder lance grows barbs on the shaft.
                BatLance(Peak); MaskCape(4,.52f,1.31f,.13f); break;
            case "Mantid Guard":
                MaskLegs(2,1.51f,.59f,.64f); MaskRibs(3,.50f,-.33f,.23f);
                ArcBlade(.69f,.39f,.41f,-.48f,3.12f,.09f); Jaws(.34f,.50f,.29f,3); break;
            case "Many Eyes":
                MaskPods(9,.84f,1.89f,.18f); MaskWreath(4,.69f,1.40f,.19f,5.80f);
                Lattice(.76f,.25f,.42f,6,true); Head(.35f,.74f,.12f,.19f,4); Head(-.35f,.74f,.12f,.19f,4); break;
            case "Pink Marionette":
                MaskLegs(3,.99f,.79f,.43f); MaskCape(3,.49f,1.31f,-.41f);
                Grip(.80f); Yoke(.85f,.39f,.02f); Yoke(.94f,.30f,-.07f); Links(4,.58f,-.26f); break;
            case "Glass Hunger":
                MaskWreath(8,.70f,1.31f,.32f,4.8f); MaskRibs(5,.63f,-.19f,.29f);
                Jaws(.29f,.70f,.37f,4); Head(0,.65f,.13f,.22f,6); break;
            case "Anger Engine":
                MaskPauldron(3,.87f,.52f,.39f); MaskLegs(5,1.34f,-.33f,.89f);
                MaskTail(6,1.47f,.22f,.21f); Grip(.40f,.17f); Head(0,.38f,.33f,.32f); break;
            case "Gold Eagle":
                MaskFin(8,1.63f,1.49f,.67f); MaskHorns(3,.33f,.33f,-.11f);
                Talons(3,.30f,.84f,.32f,-.14f); Yoke(.28f,.32f,-.11f); break;
            case "Briar Queen":
                MaskWreath(9,.82f,1.86f,.42f,6.21f); MaskLegs(2,1.26f,-.21f,.36f);
                Links(9,1.32f,.29f,true); Head(0,1.23f,.23f,.22f,7); break;
            case "Red Claw":
                MaskPauldron(2,.67f,.18f,-.52f); MaskLegs(2,.97f,-.31f,.35f);
                Talons(3,.22f,.92f,.39f,.04f); Cut(0,.52f,0,1.31f,.09f); break;
            case "Tusk Wall":
                MaskPauldron(6,.92f,.08f,.57f); MaskHorns(2,.57f,.78f,-.46f);
                Lattice(.56f,.40f,.47f,6,true); Cut(-.37f,.44f,-.55f,.97f,.082f); Cut(.37f,.44f,.55f,.97f,.082f); break;
            case "Leaping Whale":
                MaskFin(3,1.47f,1.23f,-.48f); MaskTail(4,1.41f,.59f,.03f);
                Axe(1.01f,.41f,.58f,false,-.17f); Cut(.10f,.47f,-.35f,.82f,.15f,-.08f); break;
            case "Saber Cat":
                MaskHorns(2,.19f,.28f,-.11f,branch:false); WhipTail(.45f,1.19f,bone);
                if(Peak)MaskPauldron(4,.72f,.35f,.31f);
                Jaws(.23f,1.13f,.25f,0,-.15f); Yoke(.40f,.27f,.14f); break;
            case "White Stag":
                MaskHorns(6,.58f,1.0f,.27f); MaskCape(2,.44f,1.16f,-.40f);
                Spines(5,1.32f,.41f,.05f); Talons(2,.68f,.49f,.32f,.04f); break;
            case "Gold Pride":
                MaskWreath(12,.75f,1.72f,.20f,6.15f); MaskTail(5,1.14f,.38f,.52f);
                Grip(.76f,.079f); Head(0,.50f,.29f,.26f,6); Talons(3,.56f,.36f,.26f,.06f); break;
            case "River Coil":
                MaskTail(12,1.50f,.46f,-.62f); MaskRibs(4,.60f,.21f,.31f);
                ArcBlade(.68f,.32f,.43f,.32f,4.92f,.097f); Cut(0,.17f,-.32f,.64f,.096f); break;
            case "Paired Suns":
                MaskWreath(6,.64f,1.78f,.32f,6.20f); MaskPods(2,.91f,1.51f,.31f);
                Grip(.88f); Head(-.24f,.65f,.18f,.18f,12); Head(.23f,.99f,.23f,.23f,12); Cut(-.28f,.63f,.26f,.92f,.05f); break;
            case "Skull Orchard":
                MaskLegs(3,1.18f,.92f,.56f); MaskPods(5,.85f,1.75f,.23f);
                Spines(7,1.25f,.33f,-.08f); Head(.22f,1.04f,.17f,.16f,6); break;
            case "Fire Eater":
                MaskPauldron(3,.81f,.21f,-.55f); MaskRibs(5,.49f,-.15f,.19f);
                Jaws(.20f,.67f,.42f,7); Head(0,.28f,.23f,.13f,6); break;
            case "Cricket Wings":
                MaskWeb(5,1.58f,.28f); MaskLegs(1,.90f,-.58f,.45f);
                Lattice(.65f,.28f,.31f,5); Cut(0,.73f,.16f,1.47f,.075f); break;
            case "Chimera Heart":
                MaskHorns(5,.58f,.83f,.57f); MaskLegs(3,1.27f,-.31f,.77f); MaskTail(6,1.03f,.23f,.36f);
                Talons(3,.23f,.83f,.34f,-.10f); Axe(.72f,.42f,.21f,false); break;
            case "Wolf Arsenal":
                MaskPauldron(5,.48f,.26f,.11f);
                Pistol(hand);
                var companion=new Forge();
                Pistol(companion);
                Attach(companion,new(-.78f,1.04f,-.13f),MotionKind.Float,-1); break;
            case "Grey Breath":
                MaskCape(6,.84f,1.44f,-.17f,true);
                var crown=new Forge();
                crown.Arc(default,Vector3.Right*.28f,Vector3.Back*.28f,.045f,gold,count:16);
                for(int i=0;i<8;i++)
                {
                    var p=new Vector3(Mathf.Cos(i*Mathf.Tau/8),0,Mathf.Sin(i*Mathf.Tau/8));
                    crown.Stroke(p*.28f,p*.37f+Vector3.Up*(i%2==0?.33f:.19f),.078f,0,gold,bone,p);
                }
                Attach(crown,new(0,2.12f,0),MotionKind.Crown);
                Axe(1.39f,.61f,.71f); Links(5,-.81f,-.31f); break;
            case "Royal Scar":
                MaskWreath(3,.82f,1.74f,.35f,4.25f); MaskCape(3,.56f,1.34f,.72f);
                Grip(1.07f); Cut(0,.13f,.18f,1.54f,.16f,-.18f); Yoke(.40f,.38f,-.14f); break;
            case "Black Antlers":
                BatLance(Peak); break;
            case "Exile Box":
                MaskWreath(4,.97f,1.28f,.33f,6.24f); MaskCape(4,.74f,1.14f,-.65f);
                Lattice(.83f,.33f,.38f,4,true); Rails(.96f,.31f,4); break;
            case "Poison Legs":
                MaskLegs(5,1.25f,-.45f,.47f); MaskHorns(2,.32f,.39f,.43f);
                Links(7,1.26f,-.40f,true); Talons(2,.25f,.72f,.34f,-.19f); break;
            case "Beast Tusks":
                MaskPauldron(3,.78f,-.31f,.65f); MaskHorns(3,.53f,.58f,-.39f);
                Jaws(.11f,.60f,.36f,2,.08f); Axe(.47f,.26f,.26f,true); break;
            case "Twin Flare":
                MaskPods(2,.97f,1.48f,.47f); MaskFin(3,.83f,1.51f,.52f);
                Rails(1.12f,.24f,2,.0f,true); Head(0,.58f,.28f,.20f,4); break;
            case "Rain Shark":
                SharkTooth(true); break;
            case "Sky Panther":
                Panther(true); break;
            default: throw new ArgumentOutOfRangeException(nameof(name),name,"Missing Hollow or Arrancar model");
        }

        if(Peak && name is not ("Dark Pinion" or "Black Antlers" or "Wolf Arsenal" or "Grey Breath" or
            "Flood Shark" or "Rain Shark" or "Blue Prowler" or "Sky Panther"))
        {
            // The second release exposes separated chisels around the original
            // handpiece. Keep its principal profile visible between the rails.
            Cut(-.27f,.30f,-.40f,.79f,.062f,-.11f);
            Cut(.27f,.30f,.40f,.79f,.062f,.11f);
            MaskWreath(4,.77f,.92f,.21f,5.6f);
        }
        hand.Mount(weapon);
    }

    void MaskHorns(int count,float spread,float rise,float hook,bool branch=true)
    {
        var horns=new Forge();
        float height=Peak?rise*1.16f:rise;
        for(int i=0;i<count;i++)
        {
            float f=count==1 ? .63f : 2f*i/(count-1)-1;
            float side=f<0?-1:1;
            var baseOfHorn=new Vector3(spread*f,-.03f,.075f*Mathf.Abs(f));
            var brow=new Vector3(spread*f*1.17f+side*.04f,height*.36f,-.06f);
            var bend=new Vector3(spread*f*1.48f+side*hook*.27f,height*(.60f+.20f*Mathf.Abs(f)),.06f);
            var tip=new Vector3(spread*f*1.58f+side*hook*.64f,height*(.70f+.30f*Mathf.Abs(f)),hook*.41f);
            float thick=count>4?.061f:.10f;
            horns.Stroke(baseOfHorn,brow,thick,thick*.81f,ink,bone);
            horns.Stroke(brow,bend,thick*.81f,thick*.46f,bone,edge);
            horns.Stroke(bend,tip,thick*.46f,0,bone,tone);
            if(branch && (Peak || count>=4))
                horns.Stroke(brow.Lerp(bend,.68f),bend+new Vector3(side*.24f,.14f,.09f),.049f,0,tone,edge);
        }
        Attach(horns,new(0,1.95f,.08f),MotionKind.Rise);
    }

    void MaskRibs(int count,float reach,float curl,float depth)
    {
        for(int side=-1;side<=1;side+=2)
        {
            var ribs=new Forge();
            for(int i=0;i<count;i++)
            {
                float f=i/(float)(count-1);
                float x=reach*(1-.27f*f)*(Peak?1.12f:1);
                var heel=new Vector3(side*.04f,-.52f*f,.04f);
                var arch=new Vector3(side*x,-.49f*f+curl*(1-f),depth);
                var hook=new Vector3(side*x*.76f,-.56f*f+curl-.12f,-depth*.67f);
                ribs.Stroke(heel,arch,.067f,.10f,ink,bone);
                ribs.Stroke(arch,hook,.10f,0,bone,edge);
                ribs.Stroke(heel+Vector3.Up*.048f,arch+Vector3.Up*.043f,.012f,.017f,tone,edge);
            }
            Attach(ribs,new(.19f*side,1.45f,.23f),MotionKind.Shield,side);
        }
    }

    void MaskTail(int count,float length,float lift,float drift)
    {
        var tail=new Forge();
        Vector3 At(float t)=>new(drift*t*t,(Peak?1.16f:1)*lift*t*t,length*t);
        for(int i=0;i<count;i++)
        {
            float t=i/(float)count;
            float end=(i+1f)/count;
            var a=At(t);
            var b=At(end);
            float w=.133f*(1-.74f*t);
            var spine=a.Lerp(b,.57f);
            tail.Stroke(a,spine,w*.64f,w,bone,edge,Vector3.Up);
            tail.Stroke(spine,b,w,w*.49f,ink,bone,Vector3.Up);
            tail.Stroke(spine,spine+new Vector3((i%2==0?1:-1)*w,.05f+w*.88f,-.14f),w*.60f,0,bone,tone);
        }
        var barb=At(1);
        tail.Stroke(barb,barb+new Vector3(drift*.28f,.12f,.29f),.095f,0,bone,edge,Vector3.Up);
        if(Peak)
            tail.Stroke(barb,barb+new Vector3(-drift*.45f,-.14f,.28f),.082f,0,tone,edge,Vector3.Up);
        Attach(tail,new(0,.93f,.19f),MotionKind.Tail,drift<0?-1:1);
    }

    void MaskFin(int count,float span,float height,float rake)
    {
        float reach=span*(Peak?1.15f:1);
        for(int side=-1;side<=1;side+=2)
        {
            var fin=new Forge();
            for(int i=0;i<count;i++)
            {
                float f=i/(float)(count-1);
                var rootOfFin=new Vector3(.036f*side,-f*.31f,.036f*f);
                var shoulder=new Vector3(side*reach*(.31f+.34f*f),rake*(.49f-.75f*f),.14f);
                var tip=new Vector3(side*reach*(.94f-.39f*f),rake*(1-.75f*f)-.48f*f,.26f+.29f*f);
                float w=.136f*(1-.45f*f);
                fin.Stroke(rootOfFin,shoulder,w*.54f,w,ink,bone);
                fin.Stroke(shoulder,tip,w,0,bone,edge);
                fin.Stroke(shoulder+new Vector3(-side*w,-.075f,.025f),tip,.037f,0,tone,edge);
            }
            Attach(fin,new(.23f*side,height,.29f),MotionKind.Flap,side);
        }
    }

    void MaskWeb(int count,float span,float rise,bool bat=false)
    {
        float reach=span*(Peak?1.16f:1);
        for(int side=-1;side<=1;side+=2)
        {
            var web=new Forge();
            var apex=new Vector3(side*reach*.57f,rise,.07f);
            web.Stroke(Vector3.Zero,apex,.10f,.13f,ink,bone);
            web.Stroke(apex,apex+new Vector3(side*.23f,.21f,0),.083f,0,bone,edge);
            var previous=apex;
            for(int i=0;i<count;i++)
            {
                float t=i/(count-1f);
                var tip=new Vector3(side*reach*(1-.77f*t),rise*(.49f-t)-.79f*t,.14f+.12f*t);
                var joint=apex.Lerp(tip,.45f)+new Vector3(side*.07f,.05f,.09f);
                float width=.11f+.11f*t;
                var membrane=bat?new Color("241c35"):tone;
                web.Stroke(apex,joint,.093f,width,ink,membrane);
                web.Stroke(joint,tip,width,0,ink,membrane);
                web.Stroke(apex,tip,.029f,0,bat?ink:bone,bat?membrane:edge);
                web.Stroke(previous,tip,.038f,.016f,membrane,bat?ink:edge);
                previous=tip;
            }
            Attach(web,new(.20f*side,1.54f,.26f),MotionKind.Flap,side);
        }
    }

    void MaskPauldron(int count,float reach,float crown,float bias)
    {
        for(int side=-1;side<=1;side+=2)
        {
            var plates=new Forge();
            float span=reach*(bias<0 && side<0?.61f:1)*(Peak?1.13f:1);
            for(int i=0;i<count;i++)
            {
                float f=i/(count-1f);
                var mid=new Vector3(side*span*(1-.37f*f),crown*.52f-.36f*f,.09f+Mathf.Abs(bias)*.22f);
                var from=new Vector3(side*.11f,-.31f*f,-.09f);
                var tip=mid+new Vector3(side*span*.24f,crown*.74f-.16f*f,.29f*f);
                var w=.16f-.058f*f;
                plates.Stroke(from,mid,w*.62f,w,bone,edge);
                plates.Stroke(mid,tip,w,0,ink,bone);
                plates.Stroke(from+Vector3.Up*.09f,mid+Vector3.Up*.09f,.015f,.022f,tone,edge);
            }
            Attach(plates,new(.20f*side,1.44f,.17f),MotionKind.Shield,side);
        }
    }

    void MaskLegs(int count,float reach,float knee,float depth)
    {
        for(int side=-1;side<=1;side+=2)
        {
            var legs=new Forge();
            for(int i=0;i<count;i++)
            {
                float f=count==1 ? .5f : i/(count-1f);
                float span=reach*(1-.27f*f)*(Peak?1.13f:1);
                var hip=new Vector3(side*.035f,-.38f*f,.055f*f);
                var hinge=new Vector3(side*span*.60f,knee-.53f*f,depth*.67f);
                var ankle=new Vector3(side*span*.91f,knee*.37f-.77f*f,depth);
                var tip=new Vector3(side*span,ankle.Y-.27f,depth*.58f);
                float w=.096f*(1-.36f*f);
                legs.Stroke(hip,hinge,w*.43f,w,bone,edge);
                legs.Stroke(hinge,ankle,w,w*.52f,ink,bone);
                legs.Stroke(ankle,tip,w*.52f,0,bone,edge);
                legs.Stroke(hinge,hinge+new Vector3(.15f*side,.14f,.035f),w*.61f,0,tone,edge);
            }
            Attach(legs,new(.19f*side,1.33f,.31f),MotionKind.Coil,side);
        }
    }

    void MaskPods(int count,float spread,float height,float width)
    {
        var pods=new Forge();
        for(int i=0;i<count;i++)
        {
            float angle=i*Mathf.Tau/count;
            float z=count==1?.18f:.40f+.29f*Mathf.Sin(angle);
            var p=new Vector3(spread*Mathf.Cos(angle),.24f*Mathf.Sin(angle),z);
            var fin=p+new Vector3(.15f*Mathf.Cos(angle),width*1.32f,-.09f);
            pods.Stroke(p-Vector3.Up*width,p,0,width,ink,bone);
            pods.Stroke(p,fin,width,0,bone,edge);
            pods.Arc(p,Vector3.Right*(width*.64f),Vector3.Up*(width*.48f),.017f,tone,count:11);
            pods.Stroke(p-Vector3.Right*.063f,p+Vector3.Right*.063f,.025f,.025f,ink,edge);
        }
        Attach(pods,new(0,height,.12f),MotionKind.Float);
    }

    void MaskWreath(int count,float radius,float height,float barb,float sweep)
    {
        var wreath=new Forge();
        float r=radius*(Peak?1.12f:1);
        bool closed=sweep>6;
        float from=Mathf.Pi*.5f-sweep*.5f;
        wreath.Arc(default,Vector3.Right*r,Vector3.Up*r*.65f,.024f,tone,from,sweep,Mathf.Max(12,count*4));
        for(int i=0;i<count;i++)
        {
            float step=i/(closed?count:count-1f);
            float a=from+sweep*step;
            var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
            var side=new Vector3(-d.Y,d.X,0);
            var baseOfShard=new Vector3(d.X*r,d.Y*r*.65f,0);
            var shoulder=baseOfShard+d*barb*.32f;
            var tip=baseOfShard+d*barb+side*.075f;
            wreath.Stroke(baseOfShard-d*.11f,shoulder,.036f,.068f,ink,bone);
            wreath.Stroke(shoulder,tip,.068f,0,bone,edge);
        }
        Attach(wreath,new(0,height,.50f),closed?MotionKind.Spin:MotionKind.Float);
    }

    void MaskCape(int count,float width,float length,float drift,bool dark=false)
    {
        for(int side=-1;side<=1;side+=2)
        {
            var cape=new Forge();
            for(int i=0;i<count;i++)
            {
                float f=(i+.5f)/count;
                var shoulder=new Vector3(side*width*f*.70f,-.030f*i,.022f*i);
                var knee=new Vector3(side*width*f,-length*.49f,.18f+drift*f*.15f);
                var tip=new Vector3(side*(width*f+drift*.55f),-length*(.99f-.22f*f),
                    .36f+Mathf.Abs(drift)*.55f);
                float w=(.11f+width*.21f)/Mathf.Sqrt(count);
                var cloth=dark?ink.Lightened(.09f):tone;
                cape.Stroke(shoulder,knee,w*.62f,w,ink,cloth);
                cape.Stroke(knee,tip,w,0,cloth,dark?ink:bone);
                cape.Stroke(knee+Vector3.Right*(side*w*.71f),tip,.018f,0,bone,edge);
            }
            Attach(cape,new(.15f*side,1.50f,.25f),MotionKind.Drift,side);
        }
    }
}
