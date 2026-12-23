using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    const float OrreryReadSeconds=.55f;
    static readonly string[] OrreryNames=["Horizon","Moon","Star"];
    static readonly int[] OrreryOrder=[1,0,2];
    static readonly Color OrreryGold=new("ffd065"),OrreryBlue=new("8fdce9"),OrreryMint=new("a5f4d9");
    Node3D? orreryCalibration;
    readonly Label3D?[] orreryDials=new Label3D?[3];
    readonly MeshInstance3D?[] orrerySeals=new MeshInstance3D?[3];
    int orreryStep,orreryReadDial=-1;
    float orreryReadHeld;

    // These are the actual engraved brass divisions of the original
    // observatory: HuecoOrrery P(8.67,.057), indices 0,24,48 of 72.
    static Vector3 OrreryDialPoint(int dial)
    {
        float a=dial*24*Mathf.Tau/72;
        return new Vector3(DistrictLife.All[2].Station.X,0,DistrictLife.All[2].Station.Z)+
            new Vector3(8.67f*Mathf.Sin(a),0,8.67f*Mathf.Cos(a));
    }
    bool OrreryActive=>IsInstanceValid(orreryCalibration);
    bool OrreryAvailable=>j.Realm==2&&j.Awakened&&!j.HasDeed(0)&&
        !duel&&!Online&&!OnlineBusy&&!inDojo&&!HasFieldActivity&&invader==null&&!Participating;
    bool OrreryGround=>body.IsOnFloor()&&!Flying&&!AirWalking;
    bool OrreryStill=>body.GetRealVelocity().LengthSquared()<=.64f;
    int NearOrreryDial()
    {
        if(!OrreryActive||!OrreryAvailable)return -1;
        for(int i=0;i<3;i++)
        {
            var delta=body.Position-OrreryDialPoint(i);
            if(Mathf.Abs(delta.Y)<4&&Flat(delta).LengthSquared()<=1.9f*1.9f)return i;
        }
        return -1;
    }
    void ClearOrreryReading(){orreryReadDial=-1;orreryReadHeld=0;}
    void StopOrreryCalibration()
    {
        if(IsInstanceValid(orreryCalibration))
        {
            orreryCalibration!.Hide();
            if(!orreryCalibration.IsQueuedForDeletion())orreryCalibration.QueueFree();
        }
        orreryCalibration=null;orreryStep=0;
        Array.Clear(orreryDials);Array.Clear(orrerySeals);
        ClearOrreryReading();
    }
    void OfferOrreryCalibration(VBoxContainer list,int realm,int step)
    {
        if(realm!=2||step!=0||!OrreryAvailable||!CanReadHere||!OrreryGround)return;
        if(OrreryActive)
        {
            Button(list,"Cancel hand calibration",()=>{
                if(j.Realm==2&&NearFieldSite()==0){StopOrreryCalibration();Close();Notify("Hand calibration canceled.");}
            });
            return;
        }
        Button(list,"Calibrate the rings by hand",()=>{
            if(!OrreryAvailable||!CanReadHere||!OrreryGround||NearFieldSite()!=0){Close();return;}
            var page=Menu("Vela / Hand calibration",
                "The engraved dials of the observatory carry a moon, a horizon, and a broken star. Wake the moon before the horizon. The star must be last. "+
                "Stand still on each of the three marked engravings, hold Q until its name is revealed, then press E to align it. "+
                "A wrong alignment slips all three. Stay on the ground; there is no timer. You can cancel here or leave the observatory. "+
                "I can still align it with you instead. Both methods give the same protection against the sand.");
            Button(page,"Begin hand calibration",()=>{
                if(!OrreryAvailable||!CanReadHere||!OrreryGround||NearFieldSite()!=0){Close();return;}
                StartOrreryCalibration();
            });
            Button(page,"Return to Vela",()=>FieldConversation(0));
        });
    }
    void StartOrreryCalibration()
    {
        StopOrreryCalibration();
        orreryCalibration=new Node3D{Name="OrreryHandCalibration"};
        worldActors.AddChild(orreryCalibration);
        for(int i=0;i<3;i++)
        {
            var dial=new Node3D{Name="EngravedDial"+i,Position=OrreryDialPoint(i)};
            orreryCalibration.AddChild(dial);
            var tint=i==1?OrreryBlue:OrreryGold;
            dial.AddChild(new MeshInstance3D{
                Mesh=new TorusMesh{InnerRadius=.72f,OuterRadius=.82f,Rings=24,RingSegments=8},
                Position=Vector3.Up*.10f,MaterialOverride=Glow(tint),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
            orrerySeals[i]=new MeshInstance3D{
                Mesh=new PrismMesh{Size=new(.38f,.55f,.38f)},Position=Vector3.Up*.38f,
                MaterialOverride=Glow(OrreryMint),Visible=false,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            dial.AddChild(orrerySeals[i]!);
            orreryDials[i]=Actor.Label(dial,"◇ Engraved dial",1.36f,tint);
            orreryDials[i]!.VisibilityRangeEnd=18;
            orreryDials[i]!.FontSize=30;
        }
        Close();Notify("Vela · Moon first, horizon next, star last. Hold Q at each dial.");
    }
    void TickOrreryCalibration(float dt)
    {
        if(!OrreryActive)return;
        if(!OrreryAvailable||body.Position.DistanceSquaredTo(Center(District.Station))>24*24)
        {
            StopOrreryCalibration();return;
        }
        int dial=NearOrreryDial();
        bool ready=dial>=0&&CanReadHere&&OrreryGround&&OrreryStill&&panel==null;
        if(!ready||orreryReadDial!=dial)ClearOrreryReading();
        if(ready&&Input.IsKeyPressed(Key.Q))
        {
            orreryReadDial=dial;
            orreryReadHeld=Mathf.Min(OrreryReadSeconds,orreryReadHeld+dt);
        }
        else if(orreryReadHeld<OrreryReadSeconds)ClearOrreryReading();
        for(int i=0;i<3;i++)
        {
            bool aligned=OrreryOrder.Take(orreryStep).Contains(i);
            orrerySeals[i]!.Visible=aligned;
            var label=orreryDials[i]!;
            label.Text=aligned?"◆ "+OrreryNames[i]:
                orreryReadDial==i?(orreryReadHeld>=OrreryReadSeconds?"◇ "+OrreryNames[i]+" · E Align":
                $"Q · Read {orreryReadHeld/OrreryReadSeconds*100:0}%"):"◇ Engraved dial";
        }
    }
    string OrreryCalibrationPrompt()
    {
        int dial=NearOrreryDial();
        if(dial<0)return "";
        if(!CanReadHere)return "Leave combat to read the dial";
        if(!OrreryGround)return "Land to read the engraved dial";
        if(OrreryOrder.Take(orreryStep).Contains(dial))return "◆ Aligned "+OrreryNames[dial];
        return orreryReadDial==dial&&orreryReadHeld>=OrreryReadSeconds&&OrreryStill?
            "E Align "+OrreryNames[dial]:"Hold Q · Read the engraved dial";
    }
    bool InteractOrreryCalibration()
    {
        int dial=NearOrreryDial();
        if(dial<0)return false;
        if(!CanReadHere||!OrreryGround||!OrreryStill||orreryReadDial!=dial||orreryReadHeld<OrreryReadSeconds)
        {Notify("Stand on the ground and hold Q to read this dial.");return true;}
        if(OrreryOrder.Take(orreryStep).Contains(dial))return true;
        ClearOrreryReading();
        if(dial!=OrreryOrder[orreryStep])
        {
            orreryStep=0;
            for(int i=0;i<3;i++)orrerySeals[i]!.Hide();
            Pulse(OrreryDialPoint(dial),.8f,ember,.35f);
            audio.Play(AnimeSfxKind.KidoChime,.75f,-11);
            Notify("The alignment slips · Moon, horizon, then star.");
            return true;
        }
        orreryStep++;
        Pulse(OrreryDialPoint(dial),1.35f,OrreryMint,.55f);
        audio.Play(AnimeSfxKind.KidoChime,.85f+orreryStep*.17f,-10);
        if(orreryStep==OrreryOrder.Length)
        {
            StopOrreryCalibration();
            // No new receipt: the original Vela deed and the original
            // hazard-halving effect are the sole durable outcome.
            CommitFieldDeed(2,0);
        }
        else Notify($"Rings aligned · {orreryStep}/3");
        return true;
    }
}
