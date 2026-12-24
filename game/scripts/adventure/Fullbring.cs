using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    Node3D? keepsake;

    void OpenFullbring()
    {
        if (duel || Form != 4) return;
        bool busy = Released || foes.Exists(f => f != practice && f.Hp > 0 && Engaged(f));
        var list = Menu("Fullbring   /   Keepsakes",
            "Your sister left three things at the crossing. Carry one memory with you. The chain and Last Link stay with every choice.\n\n" +
            $"Trigger a keepsake {Journey.AttunementGoal} times on live foes to deepen its power. " +
            (busy ? "Leave combat and release before switching." : "Switch freely outside combat."));
        foreach (var item in Enum.GetValues<Keepsake>())
        {
            int hits = j.Attunement(item);
            bool selected = j.Treasure == item;
            string memory = item switch
            {
                Keepsake.Bracelet => "Two tugs meant she was safe. Pulse Reel binds the main non-boss target for 1 → 1.5 s and wards you for 1 → 2 s. Link from a punch for another 0.5 s of ward.",
                Keepsake.Watch => "The last train never came. A basic finisher or counter turns back all art cooldowns by 0.8 → 1.5 s.",
                _ => "You used to race the train. Open an air combo with a punch to refresh Bringer Light and recover 12 → 20 SP."
            };
            string level = hits == Journey.AttunementGoal ? "Mastered" : $"{hits}/{Journey.AttunementGoal}";
            Button(list, Journey.KeepsakeName(item) + "    /    " + level + (selected ? "    ·    Carried" : "    ·    Carry"), () =>
            {
                if (busy || !j.EquipKeepsake(item)) return;
                Close();
                FitKeepsake();
                spirit.Burst();
                audio.Play(AnimeSfxKind.KidoChime);
                Progress("Carrying   ·   " + Journey.KeepsakeName(item));
            });
            var option = list.GetChild<Godot.Button>(-1);
            option.Disabled = busy || selected;
            if (selected) option.AddThemeColorOverride("font_disabled_color", cyan);
            list.AddChild(new Label { Text = memory+"\n"+j.ReleasePreview((int)item), AutowrapMode = TextServer.AutowrapMode.WordSmart,
                Modulate = new Color("d3dfed") });
        }
        Button(list,"Return",Close);
    }

    void FullbringContact(Foe victim,int slot,bool linked,bool confirmedGroundFinisher)
    {
        if (duel || hud.ArtRoute != 4 || Form != 4 || victim == practice) return;
        int before = j.Attunement(j.Treasure);
        var effect = j.TouchKeepsake(slot,flow.Step,flow.Aerial,linked);
        if (effect == default) return;
        if (before < Journey.AttunementGoal && saveAt == 0) saveAt = time + 1;
        if (effect.Ward > 0)
        {
            ward = Mathf.Max(ward,effect.Ward);
            if (!victim.Heavyweight && victim.Hp > 0)
            {
                victim.Stun = Mathf.Max(victim.Stun,effect.Bind);
                victim.Brace = Mathf.Max(victim.Brace,effect.Bind);
            }
            Pulse(victim.A.Pos,1.2f,new Color("f5c278"));
        }
        if (effect.Rewind > 0)
        {
            int shortened=0;
            for (int i=0;i<cooldown.Length;i++)
            {
                float previous=cooldown[i];
                cooldown[i] = Mathf.Max(0,cooldown[i]-effect.Rewind);
                if(previous-cooldown[i]>.01f)shortened++;
            }
            WitnessBorrowedSecond(victim,confirmedGroundFinisher,slot,effect.Rewind,shortened);
        }
        if (effect.Spirit > 0)
        {
            dash = 0;
            energy = Mathf.Min(100,energy+effect.Spirit);
            Pulse(body.Position,.86f,cyan,.22f);
        }
        if (effect.Mastered)
        {
            audio.Play(AnimeSfxKind.KidoChime,1.3f,-9);
            FitKeepsake();
        }
        string cue = j.Treasure switch
        {
            Keepsake.Bracelet => $"Promise   ·   Ward {effect.Ward:0.#} s",
            Keepsake.Watch => $"Rewind   ·   −{effect.Rewind:0.#} s",
            _ => $"Step ready   ·   +{effect.Spirit} SP"
        };
        var word = Actor.Label(worldActors,effect.Mastered ? Journey.KeepsakeName(j.Treasure)+" mastered" : cue,
            0,effect.Mastered ? new Color("ffda84") : cyan);
        word.FontSize = 36;
        word.Position = body.Position + Vector3.Up * 2.3f;
        var tween = word.CreateTween();
        tween.TweenProperty(word,"position",word.Position+Vector3.Up*.48f,effect.Mastered?1.6f:.78f);
        tween.TweenCallback(Callable.From(word.QueueFree));
    }

    // A spirit emblem rides just outside the shoulder, visible from the chase camera.
    void FitKeepsake()
    {
        if (IsInstanceValid(keepsake)) keepsake!.QueueFree();
        keepsake = null;
        if (duel || Form != 4) return;
        var charm = new Node3D { Position = new(.48f,1.52f,.22f), Name = "Keepsake" };
        keepsake = charm;
        player.Root.AddChild(charm);
        var shine = Glow(SpiritTone.Lightened(.46f));
        var gold = Glow(new Color("ffcc74"));
        void Place(Mesh mesh,Material coat,Vector3 point,Vector3 angles)
        {
            charm.AddChild(new MeshInstance3D { Mesh=mesh,MaterialOverride=coat,Position=point,RotationDegrees=angles,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
        }
        if (j.Attunement(j.Treasure)==Journey.AttunementGoal)
            Place(new TorusMesh { InnerRadius=.158f,OuterRadius=.165f },gold,default,new(90,0,0));
        if (j.Treasure == Keepsake.Watch)
        {
            Place(new TorusMesh { InnerRadius=.092f, OuterRadius=.111f },gold,default,new(90,0,0));
            Place(new BoxMesh { Size=new(.014f,.085f,.015f) },shine,new(0,.039f,0),default);
            Place(new BoxMesh { Size=new(.064f,.014f,.015f) },shine,new(.026f,-.015f,0),new(0,0,-30));
        }
        else if (j.Treasure == Keepsake.Wings)
        {
            var feather = new PrismMesh { Size=new(.045f,.115f,.027f) };
            foreach (int side in new[]{-1,1})
                for (int n=0;n<3;n++)
                    Place(feather,n==0?gold:shine,new((.07f-n*.014f)*side,.055f-.045f*n,0),new(0,0,-side*58));
        }
        else
        {
            var link = new TorusMesh { InnerRadius=.049f,OuterRadius=.064f };
            for (int i=-1;i<=1;i++)
                Place(link,i==0?gold:shine,new(.062f*i,.045f*i,0),new(90,i==0?38:0,0));
        }
    }
}
