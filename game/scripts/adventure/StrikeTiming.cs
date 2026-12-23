namespace Adventure;

// Visual sampling only. Movement, projectile release, damage and cancels
// continue to use simulation time. Reset for each new strike.
internal struct StrikeTiming
{
    float last;

    public float Sample(AttackBeat beat,float age,float dt,bool frozen,bool heavy,bool ranged){
        if(age>=beat.Recovery)return last=age;
        float after=age-beat.Contact;
        // Hit stop can start just before contact. Keep the drawing through
        // the pause and never rewind the pose on the first tick out of it.
        if(frozen && after>=-.034f)return last=Math.Max(last,beat.Contact);
        if(dt<=0)return last;
        if(after<0)return last=Math.Max(last,age);

        float span=beat.Recovery-beat.Contact;
        float hold=Math.Min(.22f*span,heavy?.031f:ranged?.012f:.019f);
        // Catch a skipped key down to 20 fps, without replaying a missed
        // attack after a long stall. Catch up by the end of recovery.
        if(after<=hold || (after<dt && after<=.05f))return last=beat.Contact;
        return last=beat.Contact+span*(after-hold)/(span-hold);
    }
}
