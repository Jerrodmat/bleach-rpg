using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Read only the actual pose's Plant cycle; its timing, blend and
    // rig are never changed by the audio observer.
    internal float GroundAudioStride=>stride;
    internal bool NativeBipedPlantForAudio=>!beast&&!Dashing&&!InAir&&!OnWall&&!Flying&&
        Swing<=0&&!groundedTouchdownActive&&defense==Defense.None&&
        !(RegaliaFx is {Ending:false} live&&live.RevealAge<.87f)&&wind*(1-rush)*(1-air)*(1-currentMix)>.30f;
}

public partial class Expedition
{
    float groundAudioDistance;
    ulong groundAudioOwner;

    void ObserveGroundFootfall(float previousStride,Vector3 start,Vector3 wish,float dt,
        bool wasAirborne,bool actualFloor,bool approached)
    {
        ulong owner=player.Root.GetInstanceId();
        if(groundAudioOwner!=owner)
        {
            groundAudioOwner=owner;
            groundAudioDistance=0;
        }
        // Conservative accurate humanoid scope. Hollow feet and the
        // varied released Arrancar anatomies do not borrow shoe foley.
        // No peer/NPC, passive platform, airborne traversal or attack slide.
        bool shoes=Form is 0 or 1 or 2 or 4||Form==5&&!Released;
        if(!shoes||duel||inDojo||Online||OnlineBusy||PartyJoined||PartyMembers.Count>1||
            Participating||panel!=null||wasAirborne||!actualFloor||approached||
            dodge>0||FlashChase||AirWalking||WallRunning||Flying||flow.Attacking||recovery>0||
            wish.LengthSquared()<.01f||!player.NativeBipedPlantForAudio||dt<=0)
        {
            groundAudioDistance=0;
            return;
        }
        // Both native collision result and actual displacement are
        // subtracting passive platform motion. Neither desired speed nor
        // input alone can create a footfall against a wall or on the train.
        Vector3 displacement=Flat(body.Position-start-FloorMotion*dt);
        float speed=player.LocalMotion.Length(),distance=displacement.Length();
        if(!float.IsFinite(speed)||!float.IsFinite(distance)||speed<1||distance<.006f||
            displacement.Dot(wish)<=.002f||distance>Mathf.Max(.08f,speed*dt*1.5f+.04f))
        {
            groundAudioDistance=0;
            return;
        }
        groundAudioDistance=Mathf.Min(2,groundAudioDistance+distance);
        // Plant: cycle=PosMod(stride/Tau + index*.5,1). Phase π wraps
        // foot 1, phase 0 wraps foot 0. Never run an independent sound clock.
        int before=(int)Mathf.Floor(previousStride/Mathf.Pi);
        int after=(int)Mathf.Floor(player.GroundAudioStride/Mathf.Pi);
        if(before==after||groundAudioDistance<.22f)return;
        groundAudioDistance=0;
        // Deliberate regional fallback, not a claimed surface material
        // classifier. Tight, quiet hard-ground or grainy contact pair.
        audio.PlayGroundFootfall(j.Realm==2,after==1,Traveling&&speed>7.4f,guard);
    }
}
