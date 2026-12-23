using BleachRpg.GodotGame.Audio;
using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public SchriftTarget SchriftState;
    }

    void OpenSchrift()
    {
        if (duel || Form != 2) return;
        bool engaged = Released || foes.Exists(f => f != practice && f.Hp > 0 && Engaged(f));
        var list = Menu("Quincy  /  Schrift", "Your cross shines with a single letter. " +
            (engaged ? "Finish combat and release to change your inscription." : "Choose a letter to change your power.") +
            "\nEvery enemy struck in the field counts toward the matching trial.");
        foreach (var letter in new[] { Schrift.Anchor, Schrift.Horizon, Schrift.Tithe, Schrift.Echo })
        {
            int count = j.SchriftCount(letter);
            bool unlocked = count == SchriftBook.Goal;
            bool equipped = j.CurrentSchrift == letter;
            string state = equipped ? "Equipped" : unlocked ? "Equip" : $"{count} / {SchriftBook.Goal}";
            var option = new Godot.Button {
                Text = $"{SchriftBook.Title(letter)}     /     {state}",
                Disabled = engaged || equipped || !unlocked,
                CustomMinimumSize = new(0, 40)
            };
            option.AddThemeColorOverride("font_disabled_color", equipped ? cyan : new Color("afbdd1"));
            option.Pressed += () =>
            {
                if (!j.EquipSchrift(letter)) return;
                Close();
                audio.Play(AnimeSfxKind.KidoChime);
                spirit.Burst();
                Progress($"Inscribed   ·   {SchriftBook.Title(letter)}");
            };
            list.AddChild(option);
            if (!unlocked)
                list.AddChild(new Label { Text = SchriftBook.Task(letter), Modulate = new Color("ffda84") });
            list.AddChild(new Label {
                Text = SchriftBook.Description(letter)+"\n"+j.ReleasePreview((int)letter-1),
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                Modulate = new Color("d4dfea")
            });
        }
        Button(list, "Back", Close);
    }

    int SchriftDamage(Foe foe, int slot, int power)
    {
        if (duel || Form != 2 || foe == practice) return power;
        float distance = foe.A.Pos.DistanceTo(body.Position);
        bool air = slot == 0 && flow.Aerial && !flow.Countering;
        var progress = j.RecordSchriftHit(slot, air, distance);
        if (progress != Schrift.None)
        {
            if (saveAt == 0) saveAt = time + 1;
            if (j.SchriftCount(progress) == SchriftBook.Goal)
            {
                SchriftCue(foe, SchriftBook.Title(progress) + " unlocked", new Color("ffe699"), 1.6f);
                audio.Play(AnimeSfxKind.KidoChime, 1.4f, -9);
            }
        }

        var impact = foe.SchriftState.Hit(j.CurrentSchrift, slot, flow.Step, air, flow.Countering,
            distance, time, power);
        switch (impact.Letter)
        {
            case Schrift.Anchor:
                if (foe.Boss)
                {
                    ward = Mathf.Max(ward, 1.2f);
                    Pulse(body.Position, 1.2f, cyan);
                    SchriftCue(foe, "A  ·  Ward", cyan);
                }
                else if (foe.Hp > power)
                {
                    ClearWarning(foe);
                    foe.A.CancelStrike();
                    // Brace prevents the standard light flinch from shortening the pin.
                    foe.Stun = Mathf.Max(foe.Stun, 1.2f);
                    foe.Brace = Mathf.Max(foe.Brace, 1.2f);
                    foe.Shove = Vector3.Zero;
                    Pulse(foe.A.Pos, 1, cyan);
                    SchriftCue(foe, "A  ·  Pinned", cyan);
                }
                break;
            case Schrift.Horizon:
                energy = Mathf.Min(100, energy + 10);
                Beam(body.Position + Vector3.Up * .6f, foe.A.Pos, cyan);
                SchriftCue(foe, $"H  ·  {Mathf.RoundToInt(distance)} m", cyan);
                break;
            case Schrift.Tithe:
                life = Mathf.Min(MaxLife, life + 10);
                dash = 0;
                var green = new Color("81ffac");
                Beam(foe.A.Pos, body.Position, green);
                SchriftCue(foe, "T  ·  Step ready", green);
                break;
            case Schrift.Echo:
                cooldown[0] = 0;
                var gold = new Color("f9d477");
                Beam(body.Position + Vector3.Right.Rotated(Vector3.Up, yaw) * 1.5f, foe.A.Pos, gold);
                SchriftCue(foe, "E  ·  Star Arrow ready", gold);
                break;
        }
        return impact.Damage;
    }

    // A separate indicator keeps unlocks visible when the hit also completes a bounty.
    void SchriftCue(Foe foe, string message, Color tint, float duration = .78f)
    {
        var cue = Actor.Label(worldActors, message, 0, tint);
        cue.Position = foe.A.Pos + Vector3.Up * ((foe.Boss ? 5.6f : 3.12f) + (duration > 1 ? .78f : 0));
        cue.FontSize = 41;
        var tween = cue.CreateTween();
        tween.TweenProperty(cue, "position", cue.Position + Vector3.Up * .64f, duration);
        tween.TweenCallback(Callable.From(cue.QueueFree));
    }
}
