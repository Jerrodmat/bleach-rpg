using System;
namespace Adventure;

/// <summary>Only visual orbit clearance. The physics ray always wins on inward moves.</summary>
internal struct CombatCameraArm
{
    internal const float ReturnRate = 18f;
    internal const float MaxReturnSpeed = 18f; // metres per simulation second
    bool primed;
    float fraction;

    public void Reset()
    {
        primed=false;
        fraction=1f;
    }

    public float Resolve(float desired,float raySafe,float dt)
    {
        if(!float.IsFinite(desired)||desired<=.0001f){Reset();return 0f;}
        float safe=float.IsFinite(raySafe)?Math.Clamp(raySafe,0f,desired):0f;
        float limit=safe/desired;
        if(!primed||limit<=fraction)
        {
            // Never retain a longer orbit than the live ray permits.
            primed=true;
            fraction=limit;
            return safe;
        }
        // A paused frame retains the camera distance, but a new wall above
        // still immediately shortens it. Long stalls cannot snap the recovery.
        if(!float.IsFinite(dt)||dt<=0f)return MathF.Min(safe,desired*fraction);
        dt=MathF.Min(.10f,dt);
        float gap=limit-fraction;
        float speed=MaxReturnSpeed/desired;
        float crossover=speed/ReturnRate;
        // Integrate d(gap)/dt = -min(ReturnRate*gap,speed) exactly.
        // The capped linear interval ends where the exponential starts.
        if(gap>crossover)
        {
            float cappedTime=(gap-crossover)/speed;
            if(dt<=cappedTime)gap-=speed*dt;
            else gap=crossover*MathF.Exp(-ReturnRate*(dt-cappedTime));
        }
        else gap*=MathF.Exp(-ReturnRate*dt);
        fraction=Math.Clamp(limit-gap,0f,limit);
        return MathF.Min(safe,desired*fraction);
    }
}
