using System;

namespace Adventure;

// Local, short-lived combinations. The target can change between hits so a
// party finishing the first enemy never invalidates another player's setup.
internal sealed class IdentityProgress
{
    internal const int Window = 3, Recovery = 6;
    internal static int PounceHeal(int baseHp) => Math.Max(14,(3*baseHp+50)/100);
    internal readonly record struct Bonus(int Spirit, float Ward=0, int Heal=0,
        float First=0, float Second=0, bool Step=false);

    int origin;
    float end, ready, startX, startZ;
    internal bool Prepared(float now) => now<end;
    internal bool Resting(float now) => now<ready;
    internal int Remaining(float now) => (int)MathF.Ceiling(MathF.Max(0,MathF.Max(ready,end)-now));
    internal bool Repositioned(float x,float z) => (x-startX)*(x-startX)+(z-startZ)*(z-startZ)>=9;

    internal Bonus Connect(int form, float now, int slot, int step, bool air, bool counter, bool linked,
        float range, float x, float z, int baseHp=0)
    {
        if (form is <1 or >5 || slot is not (0 or 1 or 2 or 4) || now<0 ||
            !float.IsFinite(now) || range<0 || !float.IsFinite(range) ||
            !float.IsFinite(x) || !float.IsFinite(z)) return default;
        if (origin!=form)
        {
            origin=form;
            end=ready=0;
        }
        if (Resting(now)) return default;

        if (Prepared(now))
        {
            Bonus result = form switch
            {
                1 when slot is 1 or 2 => new(10,Ward:linked?2:1.5f),
                2 when slot==0 && range>=6 && Repositioned(x,z) => new(18,First:1.5f),
                3 when !air && slot is 0 or 2 => new(10,Heal:PounceHeal(baseHp)),
                4 when slot is 0 or 2 && range<=3.5f => new(10,First:1,Second:1),
                5 when slot is 1 or 4 && range>=6 => new(10,Step:true),
                _ => default
            };
            if (result!=default)
            {
                end=0;
                ready=now+Recovery;
                return result;
            }
        }

        bool start = form switch
        {
            1 => slot==0 && (counter || !air && step==3),
            2 => slot==1 && range>=8,
            3 => slot==0 && air,
            4 => slot==1,
            5 => slot==0 && range<=4,
            _ => false
        };
        if (start)
        {
            end=now+Window;
            startX=x;
            startZ=z;
        }
        return default;
    }
}
