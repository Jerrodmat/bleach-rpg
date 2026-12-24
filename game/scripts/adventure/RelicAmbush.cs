using Godot;
using BleachRpg.GodotGame.Audio;
namespace Adventure;

public partial class Expedition
{
    RelicDrain? drain;
    float nextThread;

    void BeginAmbush()
    {
        drain=new RelicDrain(j.SecondAnswer(0));
        // A real opening checkpoint retry/knockout is a new attempt, not a
        // persisted attack receipt. The fresh actor also starts unspent.
        foreach(var foe in foes)
            if(foe.WorldId==4&&!foe.Boss&&!foe.FieldGuard&&foe.ContractKind<0)foe.OpeningRushSpent=false;
        relic.Hide();
    }

    string BreakInstruction
    {
        get
        {
            int art=drain!.BreakArt;
            string range=art==2?"within 6 m":"on target";
            return $"{art}   {j.Skill(art)} {range} or finish an LMB combo";
        }
    }

    int DefendRelic(Foe foe,int damage,int slot)
    {
        var attack=drain!;
        var previous=attack.Stage;
        int result=attack.Hit(foe.Hp,foe.Max,damage,slot,slot==0 && (flow.Step==3 || flow.Countering));
        if(previous==attack.Stage)return result;
        ClearWarning(foe);
        if(attack.Active)
        {
            relic.Show();
            nextThread=time;
            cooldown[attack.BreakArt-1]=0;
            energy=Math.Max(40,energy);
            Pulse(relic.Position,1.45f,ember,.55f);
            Notify($"The Hollow is draining the {j.OpeningRelic}!");
            audio.Play(AnimeSfxKind.BeamRoar,.85f,-12);
        }
        else
        {
            relic.Hide();
            Beam(foe.A.Pos,relic.Position,cyan,.19f);
            Pulse(foe.A.Pos,1.8f,cyan);
            foe.Delay=2;
            spirit.Burst();
            audio.Play(AnimeSfxKind.KidoChime,1.22f,-6);
            Notify("Drain broken   ·   Finish the Hollow for 15 extra coins");
        }
        return result;
    }

    bool TickDrain(Foe f,float dt)
    {
        if(!j.OpeningFight || drain is not {Active:true})return false;
        if(drain.Tick(dt))
        {
            relic.Hide();
            f.Hp=Math.Min(f.Max,f.Hp+f.Max/3);
            f.Delay=0;
            Pulse(f.A.Pos,2,ember);
            Notify("The Hollow fed on the echo and healed. Take it down!");
            return false;
        }
        if(time>=nextThread)
        {
            nextThread=time+.12f;
            Beam(relic.Position,f.A.Pos,ember,.048f);
            if(!f.A.InAir)Pulse(f.A.Pos,.35f+.8f*drain.Left/RelicDrain.Window,ember,.32f);
        }
        if(!TickReaction(f,dt))
        {
            f.A.LocalMotion=Vector3.Zero;
            f.A.Root.Rotation=Vector3.Up*Facing(Flat(relic.Position-f.A.Pos));
            f.A.Pose(time,dt,false,true);
        }
        f.A.Tag.Text=$"DRAIN   {drain.Left:0.0} s";
        return true;
    }
}
