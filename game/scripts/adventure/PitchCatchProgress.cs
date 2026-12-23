using System;
using System.Numerics;

namespace Adventure;

// Session-only ball flight. There is no character receipt, reward, or new
// progression gate. The accepted catch uses the same position as the mesh.
internal enum PitchCatchPhase { Ready, Flight, Miss, Complete }

internal sealed class PitchCatchRun
{
    internal const int Goal=3;
    internal const float ReadySeconds=2.0f, FlightSeconds=2.2f;
    internal static readonly Vector3 Thrower=new(151,0,-24), Friend=new(148,0,-24);
    static readonly Vector3[] Marks=[new(157,0,-29),new(166,0,-27),new(174,0,-32)];
    internal int Catches {get;private set;}
    internal float Age {get;private set;}
    internal PitchCatchPhase Phase {get;private set;}
    internal Vector3 Mark=>Marks[Math.Min(Catches,Goal-1)];
    internal Vector3 Source
    {
        get
        {
            var facing=Vector3.Normalize(Mark-Thrower);
            return Thrower+Vector3.UnitY*1.35f+facing*.52f;
        }
    }
    internal static bool InField(Vector3 p)=>p.X is >=145 and <=182&&p.Z is >=-43 and <=-17&&
        MathF.Abs(p.Y)<.65f;
    internal static Vector3 Arc(Vector3 source,Vector3 mark,float fraction)
    {
        float t=Math.Clamp(fraction,0,1);
        return Vector3.Lerp(source,mark+Vector3.UnitY*1.12f,t*(2-t))+Vector3.UnitY*(2.85f*MathF.Sin(MathF.PI*t));
    }
    internal Vector3 Ball=>Phase switch
    {
        PitchCatchPhase.Flight=>Arc(Source,Mark,Age/FlightSeconds),
        PitchCatchPhase.Miss=>Mark+Vector3.UnitY*.16f,
        _=>Source
    };
    internal bool Window=>Phase==PitchCatchPhase.Flight&&Age>=FlightSeconds*.84f&&Ball.Y<=2.05f;
    internal bool Reach(Vector3 feet)=>Vector3.Distance(Ball,feet+Vector3.UnitY*1.12f)<=1.2f;
    internal bool Tick(float dt)
    {
        if(!float.IsFinite(dt)||dt<=0||Phase is PitchCatchPhase.Miss or PitchCatchPhase.Complete)return false;
        Age+=dt;
        if(Phase==PitchCatchPhase.Ready&&Age>=ReadySeconds)
        {
            Age-=ReadySeconds;Phase=PitchCatchPhase.Flight;return true;
        }
        if(Phase==PitchCatchPhase.Flight&&Age>=FlightSeconds)
        {
            Age=FlightSeconds;Phase=PitchCatchPhase.Miss;return true;
        }
        return false;
    }
    internal bool Catch(Vector3 feet,bool grounded)
    {
        if(!grounded||!InField(feet)||!Window||!Reach(feet))return false;
        Catches++;Age=0;
        Phase=Catches==Goal?PitchCatchPhase.Complete:PitchCatchPhase.Ready;
        return true;
    }
    internal bool Retry()
    {
        if(Phase!=PitchCatchPhase.Miss)return false;
        Age=0;Phase=PitchCatchPhase.Ready;return true;
    }
}
