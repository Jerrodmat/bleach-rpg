using BleachRpg.GodotGame.Audio;
using Godot;

namespace Adventure;

public partial class Expedition
{
    static readonly Vector3 ShopCounter=new(-24,0,21.75f), SchoolChime=new(-150,13,-142);
    static readonly Vector3[] ChimeSites=[ShopCounter,SchoolChime,RiverLookout];
    static readonly string[] ChimeNames=["Shop counter","School roof","River bridge"];
    static readonly Color ChimeColor=new("b1f4e8");
    Node3D? hangingChime;

    void BuildChime()
    {
        hangingChime=null;
        if(j.Realm!=0 || duel)return;
        var roof=Actor.Label(worldActors,"School lookout",1.85f,ChimeColor);
        roof.Position+=SchoolChime;
        roof.VisibilityRangeEnd=17;
        var chime=hangingChime=WindChimeArt.Enabled?new WindChimeArt{Name="GlassChime"}:
            new Node3D{Name="GlassChime"};
        worldActors.AddChild(chime);
        if(chime is WindChimeArt){RefreshChime();return;}
        void Part(Mesh mesh,Vector3 point,string tint){
            chime.AddChild(new MeshInstance3D{Mesh=mesh,Position=point,MaterialOverride=new StandardMaterial3D{
                AlbedoColor=new Color(tint),Roughness=.18f,Metallic=.45f,EmissionEnabled=true,
                Emission=new Color(tint),EmissionEnergyMultiplier=.31f
            },VisibilityRangeEnd=55});
        }
        Part(new CylinderMesh{TopRadius=.009f,BottomRadius=.009f,Height=.64f},new(0,-.32f,0),"39273f");
        Part(new SphereMesh{Radius=.16f,Height=.32f,RadialSegments=14,Rings=6},new(0,-.39f,0),"39c9bd");
        Part(new TorusMesh{InnerRadius=.14f,OuterRadius=.166f},new(0,-.44f,0),"ffc960");
        Part(new BoxMesh{Size=new(.11f,.45f,.018f)},new(0,-.82f,0),"fff3bc");
        Part(new BoxMesh{Size=new(.07f,.18f,.023f)},new(0,-.87f,0),"d24332");
        RefreshChime();
    }

    void RefreshChime()
    {
        if(hangingChime==null)return;
        ApplyChimeStage(hangingChime,j.ChimeStep);
    }

    static void ApplyChimeStage(Node3D chime,int step)
    {
        chime.Visible=step!=2;
        chime.Position=step==3?new(256,4.02f,7.57f):new(-150,14.08f,-141.27f);
        if(chime is WindChimeArt art)art.SetStage(step);
    }

    void TickWindChime()
    {
        if(hangingChime is WindChimeArt art)
        {
            bool near=art.GlobalPosition.DistanceSquaredTo(body.Position)<=18*18;
            bool quiet=panel==null&&near&&j.ChimeStep==3&&RallyQuiet();
            art.Tick(WorldTime,TownClock,body.Position,quiet);
        }
        else if(hangingChime!=null)
            hangingChime.Rotation=new(.1f*Mathf.Sin(WorldTime*3),0,.24f*Mathf.Sin(WorldTime*2));
    }

    int NearbyChime()
    {
        if(duel||j.Realm!=0||practice!=null)return -1;
        for(int i=0;i<ChimeSites.Length;i++)
            if(Near(ChimeSites[i]))return i;
        return -1;
    }

    void OpenChimeGuide()
    {
        string text=j.ChimeStep switch{
            0=>"Look for the green curtains on the south side of the west road. Walk inside Urahara Shop and ring the bell on the counter.",
            1=>"The stairs run up the west wall of Karakura High. Climb to the roof, turn right at the landing and check the railing above the school entrance.",
            2=>"Take the main road east under the railway. Hang the wind chime from the lamp on the south side of the red bridge.",
            _=>"The chime is back on the bridge. The shop counter has a note for you."
        };
        var list=Menu("A breeze from home",text);
        int next=j.ChimeStep%3;
        if(next==1)Button(list,"Mark the foot of the stairs",()=>SetTownPin("School stairs",new(-181,0,-135)));
        Button(list,"Mark "+ChimeNames[next],()=>SetTownPin(ChimeNames[next],ChimeSites[next]));
        Button(list,"Back to map",OpenTownMap);
    }

    string ChimePrompt(int site)=>site switch{
        0=>"E Ring the counter bell",1=>"E Inspect the school rail",
        2=>j.ChimeStep==2?"E Hang the wind chime":"E Look out over the river",
        _=>""
    };

    void AtChime(int site)
    {
        audio.Play(AnimeSfxKind.KidoChime,site==0?1.25f:.85f,-9);
        string title=site switch{0=>"Urahara Shop",1=>"Karakura High",_=>"River bridge"};
        string story=site switch{
            0=>"A stack of lemon drops sits beside the till. A paper strip flutters under the brass bell.\n\n“Found on the bridge. Belongs to the glass chime on the school roof. Would someone take it back?”",
            1=>"A turquoise glass bell hangs from the school railing. The wind stirs the clapper, but no sound comes out.",
            _=>"In a patch of still water, the reflection of a girl in a school uniform leans against the rail. She looks up at the empty hook on the lamp."
        };
        if(j.ChimeStep==1)story+=site==1?
            "\n\nYou tie the paper strip to the clapper. A voice whispers through the glass. “Dad always heard it on his way home across the river.”":
            "\n\nThe steps climb the west side of the school. Look for the chime along the front rail.";
        if(j.ChimeStep==2)story=site==2?
            "The reflection reaches out. A gust pulls the paper strip toward the lamp. For a moment you hear two sets of footsteps on the bridge.":
            "The paper strip points east, toward a red bridge. The lamp on its south railing has an empty hook.";
        if(j.ChimeStep==3)story=site switch{
            0=>"The note is gone. Two lemon drops sit on a folded thank-you card. “We walked home together.”",
            1=>"A new strip of paper hangs from the railing. Someone has drawn two figures crossing a red bridge.",
            _=>"A glass note carries down the river. This time, your reflection is the only one in the water."
        };
        var list=Menu(title+"   /   A breeze from home",story);
        if(j.Route>0 && j.ChimeStep==site)
            Button(list,new[]{"Take the paper strip","Carry the chime to the bridge","Hang the chime on the lamp"}[site],()=>{
                if(NearbyChime()!=site){Close();return;}
                string result=j.CarryChime(site);
                Close();
                if(result.Length==0)return;
                RefreshChime();
                audio.Play(AnimeSfxKind.KidoChime,1.55f,-7);
                Pulse(ChimeSites[site],1.6f,ChimeColor);
                townPin=site<2?new(ChimeNames[site+1],ChimeSites[site+1]):null;
                Progress(result);
            });
        else if(j.ChimeStep<3){
            int step=j.ChimeStep;
            Button(list,"Mark "+ChimeNames[step],()=>SetTownPin(ChimeNames[step],ChimeSites[step]));
        }
        Button(list,"Leave",Close);
    }
}
