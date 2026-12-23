using Godot;
namespace Adventure;

internal static partial class FullbringSignatureEffects
{
    static void DrawFinalDolls(Art a,string name,bool release,bool finale,bool radial,bool contact,
        float reach,float y,float z,float scale,float radius)
    {
        float s=scale;
        var mint=new Color("9af6dd");var bolt=new Color("f8da78");
        var lilac=new Color("ad92d5");var abyss=new Color("263554");
        var moss=new Color("7ba766");var lime=new Color("c4e78c");
        Vector3 Q(float x,float h,float d=0)=>a.P(x*s,y+h*s,z+d*s);
        void Ring(Color tint,float r,float start=.29f)
        {a.Ring(z,y-1.02f,radial?Mathf.Min(radius,r):r,.028f,tint,start,.94f,true,40,.18f);}
        void ToTarget(Color tint,float width=.034f)
        {if(contact&&!radial)a.Brush(a.P(0,0,0),Q(0,0),width,.006f,tint,.13f,.80f);}
        // Staggered, forged blade volumes instead of generic colored trail.
        void Hook(Vector3 joint,Vector3 elbow,Vector3 tip,float width,Color c,float start)
        {
            a.Brush(joint,elbow,width*.45f,width,c,start,.85f,.10f);
            a.Brush(elbow,tip,width,0,Paper,start+.055f,.94f,.13f);
            var edge=elbow.Lerp(tip,.35f)+Vector3.Up*(width*.58f);
            a.Tri(joint,edge,elbow,Ink,start+.02f,.86f,.10f);
        }
        switch(name)
        {
            case "Storm Locket":
            {
                // Open pendant/key with a split rotating wind column. Air
                // crescents appear first; electrical forks follow the charged gale.
                a.Ring(z,y+.11f*s,.26f*s,.032f,Gold,.02f,.77f,false,28);
                a.Brush(Q(0,.14f,.035f),Q(0,-.43f,.05f),.035f*s,.026f*s,Gold,.04f,.80f);
                a.Brush(Q(0,-.39f,.045f),Q(.20f,-.39f,.045f),.026f*s,.023f*s,Paper,.08f,.81f);
                int streams=finale?4:release?2:3;
                for(int i=0;i<streams;i++)
                {
                    float b=.07f+.048f*i;
                    for(int k=0;k<28;k++)
                    {
                        float t=k/28f,u=(k+1)/28f;
                        Vector3 Wind(float h)
                        {
                            float angle=h*Mathf.Tau*(finale?1.45f:1.08f)+i*Mathf.Tau/streams;
                            float r=radial?.83f+.52f*h:.25f+.53f*h;
                            return Q(Mathf.Cos(angle)*r,-.89f+1.74f*h,Mathf.Sin(angle)*r);
                        }
                        float w=(.025f+.075f*Mathf.Sin(t*Mathf.Pi))*s,v=(.025f+.075f*Mathf.Sin(u*Mathf.Pi))*s;
                        a.Brush(Wind(t),Wind(u),w,v,mint,b+t*.16f,.88f,.055f,.13f);
                        if(k%4==0)a.Line(Wind(t)+Vector3.Up*.085f*s,Wind(u)+Vector3.Up*.085f*s,.015f,.009f,Paper,b+t*.16f+.04f,.92f);
                    }
                }
                if(finale)
                {
                    for(int i=0;i<4;i++)
                    {
                        float angle=i*Mathf.Tau/4f+.32f,b=.32f+i*.042f;
                        var p=Q(0,1.16f);var q=Q(Mathf.Cos(angle)*.45f,.49f,Mathf.Sin(angle)*.45f);
                        var r=Q(Mathf.Cos(angle)*.31f,.17f,Mathf.Sin(angle)*.31f+.16f);
                        var e=Q(Mathf.Cos(angle)*1.27f,-.83f,Mathf.Sin(angle)*1.27f);
                        a.Brush(p,q,.046f*s,.030f*s,bolt,b,.83f);
                        a.Brush(q,r,.030f*s,.043f*s,bolt,b+.045f,.89f);
                        a.Brush(r,e,.043f*s,0,Paper,b+.08f,.93f);
                    }
                    Ring(mint,1.42f*s,.22f);
                }
                if(!release)ToTarget(mint,.038f);
                break;
            }
            case "Seed Earrings":
            {
                // Seed sways from a paired earring. The small Doll light rises
                // from it; narrow threads briefly evoke the borrowed gesture.
                for(int i=-1;i<=1;i+=2)
                {
                    a.Ring(z-.05f*s,y+.57f*s,.13f*s,.023f,Gold,.02f,.84f,false,20,0,i*.24f*s);
                    a.Brush(Q(i*.24f,.46f,-.05f),Q(i*.24f,.20f,.13f),.019f*s,.018f*s,Gold,.055f,.83f);
                    a.Diamond(i*.24f*s,y+.10f*s,z+.13f*s,.11f*s,.19f*s,lilac,.085f,.87f,.12f,.15f);
                }
                float x=release?0:.09f;
                var core=Q(x,.25f,.20f);
                a.Diamond(x*s,y+.25f*s,z+.20f*s,.095f*s,.17f*s,Paper,.10f,.90f,.11f,.27f);
                for(int i=-1;i<=1;i+=2)
                {
                    // Small seed-light wings; unlike swarm Bitto, one central
                    // Doll is the entire focus, with thin control threads.
                    var top=Q(x+i*.38f,.65f,.29f);var fold=Q(x+i*.25f,.28f,.29f);var low=Q(x+i*.22f,-.03f,.28f);
                    a.Tri(core,top,fold,new Color(lilac,.65f),.13f,.86f,.12f,.16f);
                    a.Tri(core,fold,low,new Color(mint,.46f),.18f,.89f,.12f,.16f);
                    a.Brush(core,top,.016f*s,0,lilac,.14f,.92f,.12f,.16f);
                    a.Brush(core,low,.018f*s,0,Paper,.17f,.91f,.12f,.16f);
                }
                if(!release&&contact&&!radial)
                    for(int i=0;i<3;i++){float d=(i-1)*.12f;a.Line(a.P(d,.35f,0),Q(d*.50f,.09f,.16f),.018f,.008f,lilac,.08f+i*.045f,.85f);}
                if(finale)
                {
                    var basep=Q(-.38f,-.48f,.11f);var wrist=Q(-.13f,-.03f,.25f);var palm=Q(.12f,.22f,.30f);
                    a.Brush(basep,wrist,.19f*s,.12f*s,Ink,.27f,.88f);
                    a.Quad(Q(-.24f,-.06f,.24f),Q(.10f,-.12f,.29f),Q(.29f,.26f,.29f),Q(-.07f,.27f,.26f),abyss,.30f,.88f);
                    a.Brush(wrist,palm,.12f*s,.13f*s,Ink,.31f,.89f);
                    for(int i=0;i<4;i++)
                    {
                        float t=i*.10f;
                        var hinge=Q(.12f+t,.28f+t*.44f,.31f);
                        var tip=Q(.38f+t,.12f+t*.61f,.40f);
                        a.Brush(palm,hinge,.052f*s,.044f*s,abyss,.33f+i*.032f,.88f);
                        a.Brush(hinge,tip,.044f*s,.016f*s,lilac,.37f+i*.032f,.92f);
                        a.Line(core,hinge,.011f,.009f,Paper,.30f+i*.025f,.90f);
                    }
                }
                break;
            }
            case "Whale Brooch":
            {
                // Whale-shaped object in release, side-on breach in the
                // strike, oval pocket-space mouth in the payoff. Faceted
                // blowhole/body/paired flukes are tangible, not a generic ring.
                float w=release?.58f:finale?1.43f:1.12f;
                float cy=finale?-.05f:.13f;
                Vector3 W(float x,float h,float d=0)=>Q(x*w,cy+h*w,d*w);
                var tail=W(-.66f,0);
                var shoulder=W(.38f,.12f,.09f);
                var head=W(.80f,.10f,.05f);
                var belly=W(.23f,-.33f,.06f);
                var ridge=W(-.16f,.43f,.04f);
                a.Tri(tail,ridge,shoulder,abyss,.07f,.86f,.13f,.24f);
                a.Tri(ridge,shoulder,head,new Color("5e7390"),.08f,.86f,.13f,.24f);
                a.Tri(shoulder,head,belly,abyss,.09f,.86f,.13f,.24f);
                a.Tri(tail,shoulder,belly,Iron,.08f,.86f,.13f,.24f);
                a.Tri(W(-.65f,0),W(-1.05f,.27f,.08f),W(-.94f,-.02f,.02f),abyss,.095f,.87f,.13f,.24f);
                a.Tri(W(-.65f,0),W(-1.05f,-.31f,.08f),W(-.94f,-.02f,.02f),new Color("5e7390"),.095f,.87f,.13f,.24f);
                a.Tri(W(.24f,-.07f,.12f),W(-.10f,-.59f,.06f),W(.49f,-.30f,.12f),abyss,.14f,.88f,.13f,.24f);
                a.Diamond(.61f*w*s,y+(cy+.19f*w)*s,z+.12f*w*s,.055f*w*s,.040f*w*s,Paper,.14f,.87f,.13f,.24f);
                a.Brush(W(.46f,-.12f,.16f),W(.78f,.01f,.10f),.022f*s,.026f*s,Paper,.16f,.87f,.13f,.24f);
                if(!release)
                {
                    // Distorted border and dark opening: a brief 2D visual
                    // impression only, never a collision/blocker/teleport.
                    for(int k=0;k<40;k++)
                    {
                        float t=k*Mathf.Tau/40f,u=(k+1)*Mathf.Tau/40f,b=.20f+(k%5)*.014f;
                        Vector3 Outer(float angle)=>Q(Mathf.Cos(angle)*(finale?1.46f:.88f),Mathf.Sin(angle)*(finale?.94f:.67f),-.10f);
                        Vector3 Inner(float angle)=>Q(Mathf.Cos(angle)*(finale?1.18f:.72f),Mathf.Sin(angle)*(finale?.74f:.52f),-.09f);
                        a.Quad(Outer(t),Outer(u),Inner(u),Inner(t),k%4==0?Paper:abyss,b,.91f);
                        if(finale)a.Tri(Q(0,0,-.10f),Inner(t),Inner(u),new Color(Ink,.30f),.29f,.86f);
                        if(k%5==0)a.Brush(Outer(t),Q(Mathf.Cos(t)*1.71f,Mathf.Sin(t)*1.10f,-.16f),.045f*s,0,abyss,.27f+k*.004f,.94f);
                    }
                    if(finale)Ring(abyss,1.55f*s,.27f);
                    else ToTarget(new Color("80aacc"),.071f);
                }
                break;
            }
            case "Mantis Pin":
            {
                // Existing game-original mantis silhouette: triangular head,
                // pin body, paired bent forelimbs, blades unfolding in steps.
                // No additional canon claim or new attack.
                a.Diamond(0,y+.46f*s,z,.16f*s,.19f*s,moss,.045f,.86f);
                a.Quad(Q(-.14f,.25f),Q(.14f,.25f),Q(.08f,-.36f,.08f),Q(-.08f,-.36f,.08f),Ink,.08f,.89f);
                a.Tri(Q(-.10f,-.12f,.07f),Q(.10f,-.12f,.07f),Q(0,-.62f,.18f),moss,.10f,.90f);
                for(int i=-1;i<=1;i+=2)
                {
                    a.Diamond(i*.11f*s,y+.48f*s,z+.055f*s,.052f*s,.043f*s,Paper,.09f,.87f);
                    a.Brush(Q(i*.10f,.58f),Q(i*.35f,.93f,.04f),.018f*s,0,moss,.10f,.88f);
                    float b=i<0?.16f:.24f;
                    var shoulder=Q(i*.13f,.18f,.10f);
                    var elbow=Q(i*.54f,.66f,.16f);
                    var tip=Q(i*(finale?1.03f:.75f),finale?-.61f:-.34f,.26f);
                    a.Brush(shoulder,elbow,.055f*s,.083f*s,moss,b,.85f);
                    Hook(elbow,Q(i*.76f,.20f,.23f),tip,.105f*s,lime,b+.045f);
                    for(int k=0;k<3;k++)
                    {
                        var mid=elbow.Lerp(tip,(k+1)*.22f);
                        a.Tri(mid,mid+Vector3.Up*.10f*s,Q(i*.57f,.40f-k*.17f,.24f),Gold,b+.095f+k*.030f,.92f);
                    }
                    if(finale)
                    {
                        a.Brush(Q(i*1.27f,.60f,.36f),Q(i*.37f,-.43f,.39f),.115f*s,0,Paper,b+.15f,.92f);
                        a.Brush(Q(i*1.02f,.83f,.28f),Q(i*.48f,-.24f,.31f),.043f*s,0,moss,b+.19f,.93f);
                    }
                }
                if(!release)ToTarget(lime,.037f);
                break;
            }
            case "Blood Vial":
            {
                // Stoppered container releases a swarm. Each insect has
                // tapered abdomen, twin membranes, tiny proboscis. Spirit
                // flows in return to the container, not a generic red beam.
                float x=release?0:-.31f,w=.20f,h=.33f;
                var p=Q(x-w,-h,.06f);var q=Q(x+w,-h,.06f);
                var r=Q(x+w,h*.76f,.06f);var t=Q(x-w,h*.76f,.06f);
                a.Quad(p,q,r,t,new Color(Blood,.45f),.03f,.85f);
                a.Quad(Q(x-w,-h*.9f,.08f),Q(x+w,-h*.9f,.08f),Q(x+w,-.03f,.08f),Q(x-w,-.03f,.08f),Blood,.055f,.83f);
                a.Brush(p,t,.025f*s,.026f*s,Paper,.035f,.85f);a.Brush(q,r,.025f*s,.026f*s,Paper,.035f,.85f);
                a.Brush(p,q,.026f*s,.026f*s,Paper,.035f,.85f);
                a.Quad(Q(x-.13f,.34f,.075f),Q(x+.13f,.34f,.075f),Q(x+.13f,.45f,.075f),Q(x-.13f,.45f,.075f),Mud,.04f,.84f,0,finale?.43f:.13f);
                int count=release?4:finale?12:5;
                for(int i=0;i<count;i++)
                {
                    float angle=i*2.399963f,spread=(release?.52f:finale?.90f:.48f)+.17f*(i%3);
                    float cx=Mathf.Cos(angle)*s*spread,cy=y+(Mathf.Sin(angle)*spread*.69f+.19f)*s;
                    float cz=z+Mathf.Sin(i*1.91f)*s*.44f,b=.09f+i*.021f,k=s*(.12f+.035f*(i%3));
                    var head=a.P(cx,cy+k*.54f,cz);var belly=a.P(cx,cy-k*.90f,cz);
                    var waist=a.P(cx,cy,cz);
                    a.Quad(head,a.P(cx+k*.36f,cy,cz),belly,a.P(cx-k*.36f,cy,cz),Blood,b,.90f,.13f,.23f);
                    a.Tri(waist,a.P(cx-k*1.20f,cy+k*.55f,cz+.045f),a.P(cx-k*.90f,cy-k*.25f,cz+.035f),new Color(Paper,.62f),b+.035f,.91f,.13f,.23f);
                    a.Tri(waist,a.P(cx+k*1.20f,cy+k*.55f,cz+.045f),a.P(cx+k*.90f,cy-k*.25f,cz+.035f),new Color(Paper,.62f),b+.035f,.91f,.13f,.23f);
                    a.Line(head,a.P(cx,cy+k*1.16f,cz+.02f),.012f,.004f,Coral,b,.92f,.13f,.23f);
                    if(finale)
                    {
                        var pool=Q(x,-.14f,.10f);var mid=waist.Lerp(pool,.47f)+Vector3.Up*.18f*s;
                        a.Line(waist,mid,.018f,.013f,Coral,b+.19f,.92f);
                        a.Line(mid,pool,.013f,.007f,Paper,b+.24f,.96f);
                    }
                }
                if(finale)Ring(Blood,1.32f*s,.28f);
                else if(!release)ToTarget(Coral,.035f);
                break;
            }
        }
    }
}
