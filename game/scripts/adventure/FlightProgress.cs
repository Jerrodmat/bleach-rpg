using System;
using System.Numerics;

namespace Adventure;

// Local flight axes are right, up and back. The camera is allowed a little
// downward pitch for visibility without steering a level flight into the road.
internal static class FlightProgress
{
    public const float Ceiling = 100;
    public static float SpiritDrain(int control) => 10 - 2 * control;

    static float CameraLift(float pitch)
    {
        float angle = pitch - Math.Clamp(pitch, -.10f, .22f);
        return -MathF.Sin(Math.Clamp(angle, -1.25f, 1.25f));
    }

    // Resolve elevation once at step start. The remaining horizontal distance
    // can still turn during Hirenkyaku without extending the step.
    public static float StepLift(Vector2 input, int lift, float pitch)
    {
        if (lift != 0) return input == Vector2.Zero ? lift : lift / MathF.Sqrt(2);
        float forward = input == Vector2.Zero ? 1 : Vector2.Normalize(input).Y;
        return Math.Max(0, forward) * CameraLift(pitch);
    }

    public static Vector3 Goal(float right, float forward, int lift, float pitch,
        float pace, float climb, float? targetHeight, bool boosting, float? targetGap=null)
    {
        var planar = new Vector2(right, forward);
        if (planar.LengthSquared() > 1) planar = Vector2.Normalize(planar);
        if (lift != 0)
        {
            float vertical = climb * (lift < 0 ? -1.5f : 1);
            if (boosting) vertical = lift * Math.Max(Math.Abs(vertical),pace*(lift<0?.85f:.65f));
            var goal = new Vector3(planar.X*pace*.8f,vertical,-planar.Y*pace*.8f);
            float limit = Math.Max(pace, Math.Abs(vertical));
            return goal.LengthSquared() > limit*limit ? Vector3.Normalize(goal)*limit : goal;
        }
        float verticalAim = 0;
        if (planar.Y > 0)
        {
            if (targetHeight is float height)
                verticalAim = Math.Clamp(height*3,-climb,climb) * planar.Y;
            else if (boosting)
                verticalAim = CameraLift(pitch) * planar.Y * pace;
        }
        float depth = planar.Y * pace;
        float z = MathF.Sqrt(Math.Max(0, depth*depth-verticalAim*verticalAim));
        // Track deliberately preserves yaw inside 0.55m. Match altitude
        // without walking forward out of that deadband and orbiting the lock.
        // Explicit rise/dive was handled above; lateral/backward inputs keep
        // their original freedom. The controller still sweeps every move.
        if(planar.Y>0 && targetHeight.HasValue && targetGap is float gap && float.IsFinite(gap))
            z=Math.Min(z,Math.Max(0,gap-.55f)*4f*planar.Y);
        return new(planar.X * pace,verticalAim,-MathF.CopySign(z,depth));
    }

    public static float ApproachSurface(float speed, float distance)
    {
        // Start the flare according to stopping distance. Retain enough movement
        // to actually touch down and let the character controller own contact.
        return Math.Min(speed, MathF.Sqrt(16 + 160 * Math.Max(0, distance)));
    }
}
