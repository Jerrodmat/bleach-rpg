using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Optional original grounded Soul Reaper parry/riposte leg acting. No
    // controller writes, weapon poses, progression, clocks or new actions.
    bool precisionPlantEnabled=OS.GetCmdlineUserArgs().Contains("precision-plant");
    bool precisionPlantActive;
    int precisionPlantFront;
    float precisionPlantEntry;
    readonly Vector3[] precisionPlantFeet=new Vector3[2];
    readonly float[] precisionPlantToe=new float[2];

    void CapturePrecisionPlant(bool active,bool counter)
    {
        // Do not drag a prior floor stance into a fast dodge-reentry or air
        // counter. Capture actual prior solved coordinates, not a canned step.
        bool retain=precisionPlantActive&&counter&&defense==Defense.Deflect;
        precisionPlantActive=precisionPlantEnabled&&active&&race==1&&!beast&&
            posed&&!InAir&&!OnWall&&!Dashing&&air<.08f&&rush<.15f;
        if(!precisionPlantActive)return;
        if(!retain)
        {
            // Actual most forward sole. Freeze the choice so a guard's
            // turn cannot swap knees at the accepted counter boundary.
            float gap=feet[0].Position.Z-feet[1].Position.Z;
            precisionPlantFront=Mathf.Abs(gap)>.015f?(gap<0?0:1):(SwordStyle>=3?0:1);
        }
        precisionPlantEntry=counter?0:defenseAge;
        for(int i=0;i<2;i++){
            precisionPlantFeet[i]=feet[i].Position;
            precisionPlantToe[i]=feet[i].Rotation.X;
        }
    }

    void ShapePrecisionPlant(int index,float mix,float sampledAge,ref Vector3 foot,out float toe,out float carry)
    {
        toe=carry=0;
        if(!precisionPlantActive||InAir||OnWall||Dashing||air>.08f||rush>.15f||
            mix<=0||cancelFade>0)return;
        bool parry=defense==Defense.Deflect;
        bool riposte=countering&&!AirStrike&&StrikeStep>0&&Skill==0&&defense==Defense.None;
        if(!parry&&!riposte)return;
        int side=2*index-1;
        bool front=index==precisionPlantFront;
        if(parry)
        {
            float age=defenseAge;
            float brace=Ramp(age,.025f,.090f)*(1-Ramp(age,.145f,.270f));
            float lift=Ramp(age,.005f,.032f)*(1-Ramp(age,.032f,.075f));
            // The guard's front knee catches the blade and the rear sole
            // keeps the pelvis supported instead of both legs drifting.
            foot+=mix*new Vector3(side*.060f*brace,front?.045f*lift:0,0);
            // The generic clip points the default opposite foot forward.
            // Keep the captured choice continuously through the guard;
            // do not reintroduce its sign while brace power fades.
            float hold=1-Ramp(age,.180f,.285f);
            float step=front?-.180f-.095f*brace:.170f+.065f*brace;
            foot.Z=Mathf.Lerp(foot.Z,step,hold);
            carry=1-Ramp(age-precisionPlantEntry,0,.072f);
        }
        else
        {
            float contact=attackBeat.Contact,recovery=attackBeat.Recovery;
            float t=Mathf.Clamp(sampledAge,0,recovery),span=recovery-contact;
            float chamber=Ramp(t,contact*.05f,contact*.33f)*(1-Ramp(t,contact*.38f,contact*.82f));
            float drive=Ramp(t,contact*.28f,contact*.93f)*(1-Ramp(t,contact+span*.20f,recovery));
            float settle=Ramp(t,contact,contact+span*.30f)*(1-Ramp(t,contact+span*.55f,recovery));
            // Lead heel lands before the old contact; the rear leg steps
            // through as the existing rising-backhand cut recovers. Only
            // one heel lifts at a time. The upper clip is never retimed.
            foot+=mix*new Vector3(side*.042f*drive,
                front?.060f*chamber:.055f*settle,0);
            float step=front?-.190f-.154f*drive:.170f+.070f*drive-.124f*settle;
            // Step ownership is separate from its force. The old generic
            // counter key has the opposite fore/aft sign for many styles.
            // The prior-foot carry must go directly to our stable stance,
            // not briefly return to that key until drive grows. Remain
            // on this stance through recovery, then fade with the exact
            // existing CounterClips last-key .103s exit tail.
            float hold=1-Ramp(attackAge,recovery,recovery+.103f);
            foot.Z=Mathf.Lerp(foot.Z,step,hold);
            toe=front?0:-.18f*settle*mix;
            carry=1-Ramp(t,0,Mathf.Min(.085f,contact*.65f));
        }
        if(carry>0)foot=foot.Lerp(precisionPlantFeet[index],carry);
    }
}
