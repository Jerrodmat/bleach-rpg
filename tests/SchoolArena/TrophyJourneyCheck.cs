using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class TrophyJourneyCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=ProjectSettings.GlobalizePath("res://.godot/trophy-journey-test");
        if(!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                Path.GetFullPath(sandbox)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated trophy-journey-test profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(CheckTrophyJourney).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async void CheckTrophyJourney()
    {
        static void Check(bool pass,string detail)
        {
            if(!pass)throw new InvalidOperationException(detail);
        }
        async Task Frames(int n=3)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        async Task PhysicsFrames(int n=3)
        {
            for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
        }
        async Task Press(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=true});
            await Frames(1);
            Input.ParseInputEvent(new InputEventKey{Keycode=key,PhysicalKeycode=key,Pressed=false});
            await Frames(2);
        }
        Button[] Buttons()=>panel!.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.IsQueuedForDeletion()&&!b.Disabled).ToArray();
        string[] Labels()=>panel!.FindChildren("*","Label",true,false).OfType<Label>()
            .Where(l=>l.IsVisibleInTree()&&!l.IsQueuedForDeletion()).Select(l=>l.Text).ToArray();
        async Task Click(string text)
        {
            var b=Buttons().FirstOrDefault(x=>x.Text.Contains(text,StringComparison.Ordinal))
                ?? throw new InvalidOperationException("Missing actual button "+text);
            b.EmitSignal(Godot.Button.SignalName.Pressed);await Frames();
        }
        void PlaceSafe()
        {
            // Equivalent to returning to safety and waiting out recovery.
            ResetFlow();guard=false;recovery=dodge=dash=0;time+=4;
            body.Position=mentorPos+Vector3.Back;
            body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            UpdateHud();
        }
        async Task FinishBoss()
        {
            // This fixture exercises the real terminal hit/reward branch,
            // not the already independently replay-tested full guardian fight.
            var boss=Guardian??throw new InvalidOperationException("Expected actual guardian");
            Check(j.BossReady&&!boss.SignatureLocked,"Actual guardian not reward-eligible");
            body.Position=boss.A.Pos+Vector3.Back*2.6f;body.Velocity=Vector3.Zero;
            body.ResetPhysicsInterpolation();focus=boss;guard=false;recovery=dodge=0;energy=100;
            Array.Clear(cooldown);
            boss.Hp=1; // terminal health only; no full-fight claim
            await PhysicsFrames();
            Check(ClearTownPath(body.Position,boss.A.Pos),"Guardian finish lane");
            Attack(1); // actual core art and ApplyDamage -> SoloKillReward
            Check(boss.Hp==0&&Guardian==null,"Actual terminal hit did not defeat guardian");
            await Frames();
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string seed=ProjectSettings.GlobalizePath("user://trophy-journey-source.json");
            Directory.CreateDirectory(Path.GetDirectoryName(seed)!);
            File.WriteAllText(seed,"""{"Route":1,"Awakened":true,"Level":8,"Training":3,"OriginStep":3,"Pages":1,"Examined":[true,false,false],"Progress":[4,0,0]}""");
            var next=Journey.Load(seed);
            Check(next.Route==1&&next.Awakened&&!next.OpeningActive&&next.BossReady&&next.Cleared==0,
                "Valid first-guardian profile");
            var look=Wardrobe.Starter(1);look.Name="Trophy journey QA";
            string slot=characters.Create(next,look)??throw new InvalidOperationException("Isolated slot");
            EnterJourney(slot,next,look);await Frames(4);UpdateHud();
            await Press(Key.J);
            Check(!Labels().Contains("BOSS TROPHIES")&&!Buttons().Any(b=>b.Text.Contains("boss trophy")),
                "Unowned reward prompted gear");
            await Press(Key.J);Check(panel==null,"J return");

            await FinishBoss();
            Check(j.Cleared==1&&j.OwnedTrophies().SequenceEqual(new[]{new BossTrophy(1,1)})&&
                j.Trophy.Id==0,"First earned trophy missing or auto-equipped");
            Check(hud.Message.Contains("Cracked Clapper")&&hud.Message.Contains("+6% finisher damage")&&
                hud.Message.Contains("J · Boss trophies"),"Actual victory notice omitted usable reward");
            Check(TrophyEditLocked,"Expected existing post-strike recovery lock");
            await Press(Key.J);
            Check(Labels().Contains("No trophy equipped")&&Labels().Any(x=>x.Contains("Cracked Clapper · +6% finisher damage")),
                "Persistent first trophy not visible");
            await Click("Equip a boss trophy");
            Check(!Buttons().Any(b=>b.Text.Contains("Cracked Clapper")),"Recovery lock bypassed by direct J path");
            await Click("Return to field");
            PlaceSafe();Check(!TrophyEditLocked,"Returned to safe loadout state");
            int xp=j.Xp,coins=j.Coins,level=j.Level;
            await Press(Key.J);await Click("Equip a boss trophy");
            await Click("Cracked Clapper");
            Check(j.Trophy==new BossTrophy(1,1)&&j.Xp==xp&&j.Coins==coins&&j.Level==level,
                "Selection failed or changed progression/currency");
            await Click("Back to Journey");
            Check(panel?.Name=="JourneyOverview"&&Labels().Contains("Cracked Clapper · Rank 1/5")&&
                Labels().Any(x=>x.Contains("Equipped: Cracked Clapper · +6% finisher damage")),
                "Back path/active advantage missing");
            await Press(Key.J);

            // Set up the next boss through the existing legitimate campaign
            // progression functions; test the exact trophy effect on a real
            // live guardian ApplyDamage, not the reward's advertised number.
            Check(j.Travel(1).Length>0&&j.Realm==1,"Second realm unlock");
            j.Investigate();
            for(int i=0;i<j.Goal;i++)j.Defeat();
            Check(j.BossReady,"Second guardian eligible");
            string snapshot=ProjectSettings.GlobalizePath("user://trophy-journey-before-warden.json");
            Check(j.Save(snapshot),"Isolated measurement snapshot");
            Build();await Frames(4);

            async Task<int> Measure(bool equipped)
            {
                j=Journey.Load(snapshot);
                Check(j.BossReady&&j.Trophy==new BossTrophy(1,1),"Measurement seed");
                if(!equipped)Check(j.EquipTrophy(0),"Unequip control");
                j.StartTestRun();ResetFlow();release=new();EndRegalia();ResetReiatsu();Refit();
                var boss=Guardian??throw new InvalidOperationException("Expected actual Warden");
                boss.Recover();boss.ResetTactics();boss.ClearArt();ClearWarning(boss);
                boss.OpenUntil=0;boss.SignatureUntil=0;boss.Hp=boss.Max=100000;
                body.Position=boss.A.Pos+Vector3.Back*2.4f;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                focus=boss;time=10;recovery=dodge=dash=ward=0;guard=false;energy=100;life=MaxLife;
                await PhysicsFrames();
                Check(ClearTownPath(body.Position,boss.A.Pos),"Measurement contact lane");
                // Author actual third ground beat, then exercise the live
                // damage function with the same scaled base power both ways.
                var one=flow.Strike(time,Form,false,swordStyle);
                time+=one.Recovery;
                var two=flow.Strike(time,Form,false,swordStyle);
                time+=two.Recovery;
                var three=flow.Strike(time,Form,false,swordStyle);
                Check(flow.Step==3&&!flow.Countering,"Actual third ground beat");
                int raw=Balance.Basic(j.Power,Form,flow,three.PowerPercent);
                int before=boss.Hp;
                ApplyDamage(0,boss,raw,4);
                return before-boss.Hp;
            }

            int bare=await Measure(false),trophy=await Measure(true);
            Check(bare>0&&trophy==(bare*106+50)/100&&trophy>bare,
                $"Actual finisher damage ignored Clapper: {bare} vs {trophy}");
            GD.Print($"TROPHY JOURNEY DAMAGE actual same Warden ground finisher {bare} -> {trophy}");

            // Discard synthetic measurement and continue the real earned save.
            j=Journey.Load(snapshot);Build();await Frames(4);
            Check(j.Cleared==1&&j.Trophy==new BossTrophy(1,1),"Measurement leaked into campaign");
            await FinishBoss();
            Check(j.Cleared==2&&j.OwnedTrophies().SequenceEqual(new[]{new BossTrophy(1,1),new BossTrophy(2,1)})&&
                j.Trophy==new BossTrophy(1,1),"Second reward auto-changed selected item");
            Check(hud.Message.Contains("Warden’s Knot")&&hud.Message.Contains("+10% counter damage"),
                "Second victory notice omitted different earned advantage");
            PlaceSafe();xp=j.Xp;coins=j.Coins;level=j.Level;
            await Press(Key.J);
            Check(Labels().Any(x=>x.Contains("Equipped: Cracked Clapper · +6% finisher damage")&&
                x.Contains("Available: Warden’s Knot · +10% counter damage")),
                "J did not present both real owned choices");
            await Click("Change or remove boss trophy");
            Check(!Buttons().Any(b=>b.Text.Contains("Singing Fang")),"Third trophy gate bypassed");
            await Click("Warden’s Knot");
            Check(j.Trophy==new BossTrophy(2,1)&&j.Trophy.Damage(100,0,3,true)==110&&
                j.Trophy.Damage(100,0,3,false)==100&&j.Xp==xp&&j.Coins==coins&&j.Level==level,
                "Second choice stacked boosts or changed currency/progression");
            await Click("Back to Journey");
            Check(Labels().Contains("Warden’s Knot · Rank 1/5"),"Active choice not persisted in Journey");
            string save=ProjectSettings.GlobalizePath("user://trophy-journey-roundtrip.json");
            Check(j.Save(save),"Roundtrip isolated trophy save");
            var copy=Journey.Load(save);
            Check(copy.Trophy==j.Trophy&&copy.OwnedTrophies().SequenceEqual(j.OwnedTrophies())&&copy.Cleared==2,
                "Existing trophy save failed");
            GD.Print("TROPHY JOURNEY CHECK COMPLETE first/second actual terminal rewards; lock and J equip/back; live finisher; one slot, locked third, save.");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
