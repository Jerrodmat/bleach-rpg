using Godot;
namespace Adventure;

internal static partial class FullbringSignatureEffects
{
    static void DrawSupplemental(Art a,string name,bool release,bool finale,bool radial,bool contact,
        float reach,float y,float z,float scale,float radius)
    {
        float s=scale;
        var teal=new Color("56d5c9");var aqua=new Color("74dcff");var jade=new Color("77ca94");
        var steel=new Color("aeb8ce");var violet=new Color("9b88c9");
        Vector3 P(float x,float h,float d)=>a.P(x,y+h,z+d);
        Vector3 Q(float x,float h,float d)=>a.P(x*s,y+h*s,z+d*s);
        Vector3 Source(float x,float h,float d)=>a.P(x,h,d);
        void Path(Color c,float width=.045f)
        {
            if(contact&&!radial)a.Brush(Source(0,0,0),P(0,0,0),width,.008f,c,.14f,.81f);
        }
        void FloorRing(Color c,float r,float start=.30f)
        {
            a.Ring(z,y-1.02f,radial?Mathf.Min(radius,r):r,.027f,c,start,.93f,true,36,.22f);
        }
        // Geometric, faceted bead with depth-profile ribs rather than a recolored diamond.
        void Bead(float cx,float cy,float cz,float size,Color c,float birth,float end)
        {
            var top=a.P(cx,cy+size,cz);var bot=a.P(cx,cy-size,cz);
            Vector3 At(float angle)=>a.P(cx+Mathf.Cos(angle)*size,cy,cz+Mathf.Sin(angle)*size*.66f);
            for(int k=0;k<8;k++)
            {
                var l=At(k*Mathf.Tau/8f);var r=At((k+1)*Mathf.Tau/8f);
                a.Tri(top,l,r,k%3==0?Paper:c,birth,end,.10f);a.Tri(bot,r,l,k%2==0?Iron:c.Darkened(.31f),birth,end,.10f);
                if(k%2==0)a.Line(top,l,.018f,0,Ink,birth,end,.10f);
            }
            a.Diamond(cx,cy+size*.21f,cz+size*.70f,size*.20f,size*.24f,Paper,birth+.035f,end,.10f);
        }
        // Plate foot silhouette, built at the existing target/caster ground position.
        void Step(float x,float cy,float cz,float size,float born)
        {
            var heel=a.P(x-size*.20f,cy,cz-size*.30f);
            var toe=a.P(x+size*.21f,cy,cz+size*.48f);
            var l=a.P(x-size*.31f,cy,cz+size*.16f);
            var r=a.P(x+size*.25f,cy,cz-size*.28f);
            a.Quad(heel,l,toe,r,new Color(teal,.30f),born,.86f,0,.10f);
            a.Brush(l,toe,.032f,.016f,Lime,born,.88f,floor:true);
            a.Brush(heel,r,.024f,.028f,Paper,born+.04f,.86f,floor:true);
            for(int k=0;k<3;k++)
            {
                float d=cz+size*(-.12f+k*.14f);
                a.Line(a.P(x-size*.19f,cy+.025f,d),a.P(x+size*.17f,cy+.025f,d+.06f),.022f,.022f,Paper,born+.035f*k,.87f,floor:true);
            }
        }
        switch(name)
        {
            case "Loose Laces":
            {
                // Alternating soles and lace crosses, with green Bringer Light
                // peels directed away from push-off. No additional movement.
                int n=release?2:finale?5:3;
                for(int i=0;i<n;i++)
                {
                    float t=(i+1f)/n,side=i%2==0?-1:1;
                    float at=release?(i-.5f)*.36f:radial?s*(i-(n-1)*.5f)*.48f:reach*t;
                    float h=!contact||radial?-1.015f:-1.015f+y*t;
                    float x=side*(.18f+.07f*t)*s,b=.045f+.075f*i;
                    Step(x,h,at,.50f*s,b);
                    a.Brush(a.P(x,h+.04f,at-s*.25f),a.P(x-side*s*.15f,h+.35f*s,at-s*.68f),.055f,0,Lime,b+.07f,.91f);
                }
                if(!release&&radial)FloorRing(teal,s*1.2f,.16f);
                if(finale&&!radial)a.Brush(a.P(0,-.61f,0),a.P(0,y-.65f,z),.027f,.004f,Paper,.21f,.76f);
                break;
            }
            case "Rubber Band":
            {
                // Twin flexible loops stretch the object-soul surface. The
                // return cue folds the loops back into compact curved ribbons.
                int strips=release?2:finale?3:2;
                for(int layer=0;layer<strips;layer++)
                {
                    float sign=layer%2==0?1:-1,b=.04f+.10f*layer;
                    for(int k=0;k<24;k++)
                    {
                        float t=k/24f,u=(k+1)/24f;
                        Vector3 Band(float m)
                        {
                            float hump=Mathf.Sin(Mathf.Pi*m),x=sign*hump*s*(.43f+layer*.16f);
                            if(release)return a.P(Mathf.Cos(m*Mathf.Tau)*s*.64f,hump*.19f*s-.30f+layer*.12f,Mathf.Sin(m*Mathf.Tau)*s*.42f);
                            if(radial)return a.P(Mathf.Cos(m*Mathf.Tau)*s*(.88f+layer*.17f),y-.79f+hump*.28f*s*Mathf.Cos(layer),Mathf.Sin(m*Mathf.Tau)*s*(.68f+layer*.20f));
                            return a.P(x,y*m-.35f+hump*.47f*s,reach*m);
                        }
                        a.Brush(Band(t),Band(u),.038f*s,.038f*s,layer==2?Paper:teal,b,.86f,.07f,radial?.12f:0f,floor:release||radial);
                    }
                }
                for(int i=0;i<(finale?5:2);i++)a.Diamond((i-(finale?2f:.5f))*.26f*s,y-.24f,z,.08f*s,.13f*s,Ice,.27f+i*.035f,.94f,0,.24f);
                break;
            }
            case "Coal Ring":
            {
                // Goethe's center is mineral, not just light. Flames rise from
                // an articulated stone core; a second wave reassembles it.
                float n=release?.46f:finale?.57f:.39f;
                a.Ring(z,y-.25f*s,n*s,.055f,Gold,.02f,.91f,false,24,.14f);
                Bead(0,y+.03f,z,n*s,Mud,.07f,.85f);
                int count=finale?9:5;
                for(int i=0;i<count;i++)
                {
                    float ang=(i-(count-1)*.5f)*.28f*s,b=.09f+i*.035f,x=Mathf.Sin(ang)*s*.81f;
                    var basep=Q(x/s,-.42f,.12f+(i%2)*.14f);
                    var bend=Q(x/s*.83f,.16f+(i%3)*.08f,.16f);
                    var tip=Q(x/s*1.55f,.50f+(i%3)*.21f,.06f);
                    a.Tri(basep,bend,tip,Blood,b,.91f,.12f,.30f);
                    a.Brush(basep,bend,.095f*s,.13f*s,Coral,b,.84f,.12f,.22f);
                    a.Brush(bend,tip,.13f*s,0,Amber,b+.035f,.93f,.12f,.30f);
                }
                if(finale)for(int i=0;i<6;i++){float t=i*Mathf.Tau/6f;Bead(Mathf.Cos(t)*s*.88f,y-.54f,Mathf.Sin(t)*s*.70f+z,.12f*s,Iron,.27f+i*.04f,.95f);}
                if(!release){Path(Coral,.055f);if(radial)FloorRing(Amber,s*1.36f,.28f);}
                break;
            }
            case "Silver Beads":
            {
                // Dalk iron orbs linked into an eight-legged articulated metal
                // silhouette. Finale increases the surrounding bead lattice.
                Bead(0,y+.16f*s,z,.38f*s,steel,.07f,.89f);
                Bead(0,y-.21f*s,z+.42f*s,.23f*s,steel,.13f,.91f);
                for(int side=-1;side<=1;side+=2)
                for(int i=0;i<4;i++)
                {
                    float d=(i-1.5f)*.25f,b=.16f+i*.045f;
                    var root=Q(side*.17f,.09f,d);
                    var knee=Q(side*(.64f+.10f*(i%2)),.41f+.06f*i,d-.18f);
                    var point=Q(side*(1.02f+.07f*(i%2)),-.56f,d+.17f);
                    a.Brush(root,knee,.085f*s,.058f*s,steel,b,.87f);
                    a.Brush(knee,point,.058f*s,0,Paper,b+.045f,.94f);
                    Bead(side*(.64f+.10f*(i%2))*s,y+(.41f+.06f*i)*s,z+(d-.18f)*s,.075f*s,Iron,b,.90f);
                }
                if(finale)for(int i=0;i<8;i++){float t=i*Mathf.Tau/8f;Bead(Mathf.Cos(t)*s*1.26f,y-.66f,z+Mathf.Sin(t)*s*1.26f,.16f*s,steel,.25f+i*.022f,.97f);}
                if(!release)Path(steel,.038f);
                break;
            }
            case "Scale Belt":
            {
                // Fried: long serpentine bodies, dark edge and individual
                // diamond scales. Ward finale raises the heads into a screen.
                int count=release?1:2;
                for(int i=0;i<count;i++)
                {
                    float sign=i==0?1f:-1f,b=.07f+i*.11f;
                    Vector3 Snake(float t)
                    {
                        float angle=t*Mathf.Tau*1.22f+sign*.95f;
                        if(radial||release)return Q(Mathf.Cos(angle)*(.40f+.68f*t),-.86f+.55f*t,Mathf.Sin(angle)*(.40f+.68f*t));
                        return a.P(sign*Mathf.Sin(t*Mathf.Pi*1.65f)*s*.74f,y*t+.38f*s*Mathf.Sin(t*Mathf.Pi)-.32f,z*t);
                    }
                    for(int k=0;k<28;k++){
                        float f=k/28f,g=(k+1)/28f;
                        a.Brush(Snake(f),Snake(g),s*(.055f+.055f*f),s*(.055f+.055f*g),jade,b+f*.18f,.92f);
                    }
                    for(int k=1;k<8;k++)
                    {
                        var m=Snake(k/8f);var u=Snake(k/8f+.021f);var d=(u-m).Normalized();
                        var across=d.Cross(Vector3.Up).Normalized();if(across.LengthSquared()<.001f)across=Vector3.Right;
                        a.Tri(m+across*.08f*s,m-across*.08f*s,m+d*.17f*s,Gold,b+.10f+k*.016f,.91f);
                    }
                    var head=Snake(1);var neck=Snake(.91f);var straight=(head-neck).Normalized();
                    if(straight.LengthSquared()<.001f)straight=a.Forward;
                    var flank=straight.Cross(Vector3.Up).Normalized();if(flank.LengthSquared()<.001f)flank=Vector3.Right;
                    a.Tri(neck+flank*.19f*s,neck-flank*.19f*s,head+straight*.19f*s,Paper,.28f,.94f);
                    a.Line(head-flank*.09f*s,head+flank*.09f*s,.024f,.024f,Blood,.34f,.93f);
                    if(finale&&!radial&&!release)
                        a.Brush(head,a.P(sign*.68f*s,y+.83f*s,z+.09f),.09f*s,.025f,jade,.30f,.92f);
                }
                if(finale)FloorRing(jade,s*1.17f,.24f);
                break;
            }
            case "Bottle Caps":
            {
                // Two water vessels, two visible independent crests. No single
                // generic water beam; each crest curls into the shared spill.
                for(int side=-1;side<=1;side+=2)
                {
                    float b=side<0?.035f:.13f;
                    a.Ring(z-.12f*s,y-.43f*s,.25f*s,.043f,steel,b,.86f,false,24,0,side*.42f*s);
                    for(int k=0;k<24;k++)
                    {
                        float t=k/24f,u=(k+1)/24f;
                        Vector3 Curl(float f)=>Q(side*(.44f+.53f*Mathf.Sin(f*Mathf.Pi*1.30f)), -.49f+1.42f*f-.40f*f*f,
                            (side<0?-.20f:.20f)+.38f*Mathf.Sin(f*Mathf.Pi));
                        var v=Curl(t);var p=Curl(u);
                        float w=s*(.045f+.20f*Mathf.Sin(t*Mathf.Pi));
                        a.Brush(v,p,w,w,side<0?aqua:teal,b+t*.15f,.91f,0,.13f);
                        a.Line(v+Vector3.Up*.045f*s,p+Vector3.Up*.045f*s,.017f,.013f,Paper,b+t*.15f+.03f,.90f,0,.13f);
                    }
                }
                if(!release&&contact&&!radial)
                {
                    for(int side=-1;side<=1;side+=2)
                        a.Brush(a.P(side*.40f,-.21f,0),P(side*.42f*s,-.39f*s,0),.075f,.025f,aqua,.10f,.76f);
                }
                if(finale)FloorRing(aqua,s*1.52f,.28f);
                break;
            }
            case "Folding Fan":
            {
                // Ribbed iron fan attached to slim sword by a segmented chain.
                // Release/starter display a fan; payoff fans out the blade train.
                var pivot=Q(-.32f,-.37f,.05f);int ribs=release?7:9;
                for(int i=0;i<ribs;i++)
                {
                    float t=(i/(ribs-1f)-.5f)*2.10f,b=.05f+i*.033f;
                    Vector3 Tip(float angle)=>Q(-.32f+Mathf.Sin(angle)*.95f,-.37f+Mathf.Cos(angle)*.98f,.05f);
                    var tip=Tip(t);
                    if(i+1<ribs){float u=((i+1)/(ribs-1f)-.5f)*2.10f;
                        a.Tri(pivot,tip,Tip(u),i%2==0?Iron:new Color(steel,.55f),b,.84f);}
                    a.Brush(pivot,tip,.025f*s,.042f*s,Paper,b,.90f);
                }
                int blades=finale?3:1;
                for(int i=0;i<blades;i++)
                {
                    float x=.56f+i*.27f,b=.20f+i*.09f;
                    var basep=Q(x,-.43f,.18f+i*.18f);var mid=Q(x+.14f,.13f,.18f+i*.18f);var tip=Q(x+.34f,.91f,.18f+i*.18f);
                    a.Brush(basep,mid,.038f*s,.065f*s,steel,b,.86f);a.Brush(mid,tip,.065f*s,0,Paper,b+.035f,.93f);
                    a.Brush(Q(x-.17f,-.22f,.18f+i*.18f),Q(x+.18f,-.22f,.18f+i*.18f),.035f*s,.035f*s,Gold,b,.88f);
                    if(i==0)
                    {
                        for(int k=0;k<5;k++){float t=k/5f,u=(k+1)/5f;var p=pivot.Lerp(basep,t)-Vector3.Up*(.22f*s*Mathf.Sin(t*Mathf.Pi));var q=pivot.Lerp(basep,u)-Vector3.Up*(.22f*s*Mathf.Sin(u*Mathf.Pi));a.Brush(p,q,.032f*s,.032f*s,Iron,.12f+k*.025f,.87f);}
                    }
                }
                if(!release)Path(Paper,.03f);
                break;
            }
            case "Marked Cards":
            {
                // Gesell's lights project a cast shadow, from which the
                // physical attack emerges. The cards are game keepsake motifs.
                int n=finale?4:release?3:2;
                for(int i=0;i<n;i++)
                {
                    float x=(i-(n-1)*.5f)*.35f*s,cy=y+.39f*s+(i%2)*.13f,b=.025f+.055f*i;
                    var left=a.P(x-.15f*s,cy-.25f*s,z-.32f*s);var right=a.P(x+.15f*s,cy-.25f*s,z-.32f*s);
                    var lt=a.P(x-.15f*s,cy+.25f*s,z-.32f*s);var rt=a.P(x+.15f*s,cy+.25f*s,z-.32f*s);
                    a.Quad(left,right,rt,lt,Ink,b,.80f,.11f);
                    a.Line(left,lt,.022f,.022f,violet,b,.82f,.11f);a.Line(right,rt,.022f,.022f,violet,b,.82f,.11f);a.Line(lt,rt,.022f,.022f,Paper,b,.82f,.11f);
                    a.Diamond(x,cy,z-.30f*s,.08f*s,.042f*s,Paper,b+.045f,.84f,.11f);
                    var pool=a.P(x,y-.98f,z+.24f*s);
                    a.Tri(a.P(x-.10f*s,cy,z-.25f*s),a.P(x+.10f*s,cy,z-.25f*s),pool,new Color(violet,.20f),b+.12f,.88f);
                    a.Quad(pool+a.P(-.16f*s,0,0),pool+a.P(.16f*s,0,0),pool+a.P(.30f*s,0,.58f*s),pool+a.P(-.30f*s,0,.58f*s),Ink,b+.13f,.93f);
                }
                if(finale)
                {
                    // Five hooked fingers emerging from one angular shadow palm.
                    var origin=Q(0,-.52f,.27f);
                    a.Quad(Q(-.29f,-.63f,.22f),Q(.31f,-.63f,.22f),Q(.43f,.06f,.25f),Q(-.38f,.06f,.25f),Ink,.31f,.88f,.07f,.14f);
                    for(int i=0;i<5;i++){float x=(i-2)*.19f;var k=Q(x,.18f,.27f);var mid=Q(x*1.55f,.65f-Mathf.Abs(i-2)*.075f,.27f);var tip=Q(x*1.78f,.75f-Mathf.Abs(i-2)*.08f,.43f);
                        a.Brush(origin,k,.085f*s,.072f*s,Ink,.32f+i*.028f,.88f);
                        a.Brush(k,mid,.072f*s,.049f*s,Ink,.35f+i*.028f,.92f);
                        a.Brush(mid,tip,.049f*s,0,violet,.39f+i*.028f,.94f);}
                }
                if(!release)Path(violet,.045f);
                break;
            }
        }
    }
}
