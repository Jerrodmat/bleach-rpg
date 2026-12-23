using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Optional original lower-body acting study. No controller or save state.
    // Read the literal user flag (after Godot's command separator) once.
    bool groundReleaseBraceEnabled=OS.GetCmdlineUserArgs().Contains("ground-release-brace");
    readonly record struct GroundReleaseBraceFrame(float Drop,float Rest,float Age);

    GroundReleaseBraceFrame GroundReleaseBrace(float rest,float groundGather,float mix,bool moving,bool guarding)
    {
        if(!groundReleaseBraceEnabled||beast||race is <1 or >5||InAir||OnWall||Dashing||
            air>.08f||moving||guarding||mix>.012f||defense!=Defense.None||
            RegaliaFx is not {Ending:false} live||live.RevealAge<0||live.RevealAge>=.87f)return default;
        // Existing rest already fades with movement and action priority. Do
        // not queue a step, alter clock or hold a pose after cancellation.
        return new(.112f*groundGather,rest,live.RevealAge);
    }

    void ShapeGroundReleaseLeg(int index,GroundReleaseBraceFrame brace,ref Vector3 foot)
    {
        if(brace.Rest<.001f)return;
        // One planted support sole at a time while the other settles. Both
        // are down before the real visual spread peaks at .32s. Their
        // return steps are also non-overlapping, inside the .87s reveal.
        bool lead=index==(race is 2 or 5?1:0);
        float t=brace.Age;
        float outStart=lead?.020f:.126f,outEnd=lead?.120f:.236f;
        float inStart=lead?.545f:.665f,inEnd=lead?.660f:.790f;
        float stepOut=Ramp(t,outStart,outEnd),stepIn=Ramp(t,inStart,inEnd);
        float braced=stepOut*(1-stepIn)*brace.Rest;
        float lift=Mathf.Max(0,Mathf.Sin(Mathf.Pi*stepOut)+Mathf.Sin(Mathf.Pi*stepIn))*brace.Rest;
        float width=race switch{1=>.10f,2=>.082f,3=>.14f,4=>.125f,_=>.11f};
        float fore=lead?-.075f:.055f;
        float height=race==3?.071f:.056f;
        foot+=new Vector3((2*index-1)*width*braced,height*lift,fore*braced);
    }
}
