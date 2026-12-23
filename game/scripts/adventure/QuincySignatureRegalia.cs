using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Two authored silhouettes rather than crest swaps. The original bowstring
    // draw sockets, attack logic, collision and network variants remain intact.
    // Both release peaks are gameplay adaptations; Yhwach has no implied
    // canonical Vollstandig. The royal manifestation is original to this game.
    void QuincySignature(bool royal)
    {
        int stage=Stage switch
        {
            Manifestation.FinalForm=>1, Manifestation.FinalForm2=>2,
            Manifestation.Vollstandig=>3,_=>0
        };
        var dark=new Color(royal?"14101c":"164a86");
        var face=new Color(royal?"302032":"68d8ff");
        var light=new Color(royal?"f4606b":"e9fbff");
        var mark=new Color(royal?"a31130":"1189cc");

        var bow=new Forge();
        bow.Stroke(BowDepth(-.16f,0),BowDepth(.16f,0),.066f,.066f,dark,light,Vector3.Right);
        for(int side=-1;side<=1;side+=2)
        {
            // End at the original solver's nock, even in a larger release.
            var heel=BowDepth(.20f*side,-.04f);
            var bend=BowDepth(.43f*side,royal?-.40f:-.26f);
            var upper=BowDepth(.66f*side,royal?-.48f:-.36f);
            var tip=BowDepth(.816f*side,.118f);
            float width=royal?.091f:.045f;
            bow.Stroke(BowDepth(.11f*side,0),heel,.035f,width,dark,face,Vector3.Right);
            bow.Stroke(heel,bend,width,width*1.17f,dark,face,Vector3.Right);
            bow.Stroke(bend,upper,width*1.17f,width*.54f,face,light,Vector3.Right);
            bow.Stroke(upper,tip,width*.54f,.015f,face,light,Vector3.Right);
            bow.Stroke(heel+Vector3.Right*.037f,bend+Vector3.Right*.037f,.013f,.012f,light,light,Vector3.Right);
            bow.Stroke(bend+Vector3.Right*.037f,upper+Vector3.Right*.037f,.012f,.002f,light,light,Vector3.Right);

            if(stage>0)
            {
                var flare=BowDepth((.91f+stage*.065f)*side,-.20f-stage*.042f);
                bow.Stroke(heel,flare,.021f,0,mark,light,Vector3.Right);
                bow.Stroke(upper,flare,width*.64f,0,face,light,Vector3.Right);
                if(royal)
                {
                    // Serrated, black-backed edges and a red reishi channel.
                    for(int i=0;i<stage+1;i++)
                    {
                        float a=.37f+.14f*i;
                        bow.Stroke(BowDepth(a*side,-.38f),BowDepth((a+.15f)*side,-.58f),.052f,0,dark,mark,Vector3.Right);
                    }
                }
                else
                {
                    // Thin white fletching at every split: light, not bronze.
                    for(int i=0;i<stage+1;i++)
                    {
                        float a=.44f+.10f*i;
                        bow.Stroke(BowDepth(a*side,-.23f),BowDepth((a+.16f)*side,-.45f),.026f,0,face,light,Vector3.Right);
                    }
                }
            }
        }
        bow.Mount(weapon);
        if(royal&&stage>0)ShowAlmightyEyes(stage==3);
        if(royal && stage==3)
        {
            RoyalTorrentMantle();
            return; // fitted royal peak replaces detached wing / halo ornaments
        }
        if(!royal && stage==3)
        {
            UryuPeakRegalia();
            return;
        }

        if(stage==0)
        {
            var badge=new Forge();
            if(royal)QuincyEye(badge,Vector3.Zero,.28f,dark,light,mark);
            else QuincyStar(badge,.32f,face,light);
            Attach(badge,new(0,1.50f,.29f),MotionKind.Float);
            return;
        }

        for(int side=-1;side<=1;side+=2)
        {
            if(stage==1 && side<0)continue;
            var wings=new Forge();
            if(royal)
            {
                // A descending ink-like mantle with multiple distinct future
                // eyes. Each stage reveals another blade of the mantle.
                int panels=stage+1;
                for(int i=0;i<panels;i++)
                {
                    float f=i/(float)(panels-1);
                    var shoulder=new Vector3(side*(.09f+.17f*f),.22f-.11f*f,.06f);
                    var elbow=new Vector3(side*(.56f+.41f*f),.31f-.64f*f,.11f);
                    var point=new Vector3(side*(.87f+.57f*f),.17f-1.04f*f,.18f);
                    wings.Stroke(shoulder,elbow,.12f+.025f*stage,.20f,dark,face);
                    wings.Stroke(elbow,point,.20f,0,dark,face);
                    wings.Stroke(shoulder+Vector3.Back*.08f,point+Vector3.Back*.08f,.018f,0,mark,light);
                    QuincyEye(wings,elbow+Vector3.Back*.15f,.20f+.035f*stage,dark,light,mark);
                }
            }
            else
            {
                // Uryu's angular, silver-blue arrow vanes, stepped upward at
                // the shoulder. These create a recognisable archery silhouette.
                int feathers=2+stage*2;
                for(int i=0;i<feathers;i++)
                {
                    float f=i/(float)(feathers-1);
                    var basePoint=new Vector3(side*(.04f+.19f*f),.16f-.44f*f,.035f);
                    var elbow=new Vector3(side*(.42f+.38f*f),.43f-.33f*f,.075f);
                    var point=new Vector3(side*(1.02f+.49f*f),.98f-1.65f*f,.16f);
                    wings.Stroke(basePoint,elbow,.047f,.085f,face,light);
                    wings.Stroke(elbow,point,.085f,0,face,light);
                    wings.Stroke(basePoint+Vector3.Back*.035f,point+Vector3.Back*.035f,.012f,0,mark,light);
                }
            }
            Attach(wings,new(.23f*side,1.43f,.30f),royal?MotionKind.Shield:MotionKind.Flap,side);
        }

        if(stage<2)return;
        var halo=new Forge();
        if(royal)
        {
            QuincyEye(halo,Vector3.Zero,stage==3?.52f:.34f,dark,light,mark);
            if(stage==3)
            {
                QuincyEye(halo,new(-.64f,-.14f,-.04f),.28f,dark,light,mark);
                QuincyEye(halo,new(.64f,-.14f,-.04f),.28f,dark,light,mark);
                halo.Arc(Vector3.Zero,Vector3.Right*.72f,Vector3.Up*.39f,.018f,mark,0,Mathf.Pi,24);
            }
        }
        else
        {
            QuincyStar(halo,stage==3?.52f:.32f,face,light);
            halo.Arc(Vector3.Zero,Vector3.Right*.52f,Vector3.Up*.52f,.012f,face,count:32);
        }
        Attach(halo,new(0,2.24f,.31f),royal?MotionKind.Drift:MotionKind.Crown);
    }

    static void QuincyEye(Forge g,Vector3 center,float size,Color ink,Color rim,Color pupil)
    {
        var x=Vector3.Right*size;
        var y=Vector3.Up*(size*.43f);
        for(int i=0;i<4;i++)
        {
            float a=-1f+.5f*i,b=a+.5f;
            Vector3 Top(float t)=>center+x*t+y*(1-Mathf.Abs(t));
            Vector3 Bottom(float t)=>center+x*t-y*(1-Mathf.Abs(t));
            g.Stroke(Top(a),Top(b),.017f,.017f,rim,pupil);
            g.Stroke(Bottom(a),Bottom(b),.017f,.017f,pupil,rim);
        }
        g.Arc(center+Vector3.Back*.027f,Vector3.Right*size*.20f,Vector3.Up*size*.29f,.018f,pupil,count:18);
        g.Stroke(center-y*.64f+Vector3.Back*.04f,center+y*.64f+Vector3.Back*.04f,size*.077f,size*.077f,ink,ink);
        g.Stroke(center-y*.20f+Vector3.Back*.065f,center+y*.35f+Vector3.Back*.065f,.009f,.009f,rim,rim);
    }

    static void QuincyStar(Forge g,float size,Color blue,Color white)
    {
        for(int i=0;i<5;i++)
        {
            float a=i*Mathf.Tau/5+Mathf.Pi*.5f;
            var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
            g.Stroke(d*size*.08f,d*size*.52f,.017f,.047f,blue,white);
            g.Stroke(d*size*.52f,d*size,.047f,0,blue,white);
        }
    }
}
