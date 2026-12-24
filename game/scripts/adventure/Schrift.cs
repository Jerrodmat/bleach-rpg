using BleachRpg.GodotGame.Audio;
using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public SchriftTarget SchriftState;
    }

    bool SchriftBusy()=>Released || foes.Exists(f=>f!=practice && f.Hp>0 && Engaged(f));

    void OpenSchrift()
    {
        if(duel||Form!=2)return;
        bool engaged=SchriftBusy();
        var list=LedgerShell("SchriftLedger","Quincy   /   Inscriptions",
            "M   /   One letter at a time. Every qualifying enemy you hit in the field counts toward its trial; practice does not.",out var surface);
        if(engaged)LedgerText(list,"Finish combat and release before changing your inscription.",15,"f4c574");
        if(j.ActiveSchool is {} school)
            LedgerText(list,$"V uses your equipped {school.Title} school: {school.Stat} · {j.TechniqueFor(12,false).Name}. Your Schrift's separate hit effect stays active; the origin-path release previews below apply only without a school.",16,"89dfd4")
                .Name="SchriftReleaseContext";
        else LedgerText(list,"Your inscription also determines the origin-path release style. Equipping a school in G replaces that release's stat and finale, not the letter's own hit effect.",16,"89dfd4")
                .Name="SchriftReleaseContext";
        if(j.CanSurvey&&!j.VollstandigUnlocked)
        {
            var survey=LedgerCard(list,"IORI’S SURVEY   /   "+j.SurveyForm,"f4c574",Motif.Star,"SchriftSurvey");
            LedgerText(survey,$"Schrifts beyond Anchor   {Math.Min(j.SurveyLetters,j.SurveyGate)}/{j.SurveyGate}   ·   "+
                (j.SurveyActive?"Accepted":"Accept the survey first"),16,"fff4df").Name="SchriftSurveyCount";
            Button(survey,j.SurveyActive?"Review Iori’s survey":"View Iori’s survey   /   J",QuincyQuest);
            survey.GetChild<Button>(-1).Name="SchriftSurveyButton";
        }
        if(FoldedSkyEnabled)OfferFoldedSky(list);
        var grid=LedgerColumns(list,surface);grid.Name="SchriftGrid";
        foreach(var letter in new[]{Schrift.Anchor,Schrift.Horizon,Schrift.Tithe,Schrift.Echo})
        {
            int count=j.SchriftCount(letter);
            bool unlocked=count==SchriftBook.Goal,equipped=j.CurrentSchrift==letter;
            string color=equipped?"f4c574":"89dfd4";
            string id=letter.ToString();
            var card=LedgerCard(grid,equipped?"INSCRIBED":unlocked?"LEARNED":"TRIAL",color,
                letter switch{Schrift.Anchor=>Motif.Glass,Schrift.Horizon=>Motif.Star,Schrift.Tithe=>Motif.Tide,_=>Motif.Wing},"SchriftCard"+id);
            LedgerText(card,SchriftBook.Title(letter),22,"fff4df");
            LedgerText(card,letter==Schrift.Anchor?"Learned on awakening":$"Proof   {count}/{SchriftBook.Goal}",16,color).Name="SchriftCount"+id;
            LedgerProgress(card,"SchriftProgress"+id,count,SchriftBook.Goal,new Color(color));
            int art=letter switch{Schrift.Horizon=>1,Schrift.Tithe=>2,_=>0};
            string key=art>0?j.KeyForArt(art):letter==Schrift.Echo?"Space + LMB":"LMB";
            bool unbound=art>0&&key=="Equip via F1";
            string action=letter==Schrift.Anchor?"LMB   ·   Ground combo opener":
                (unbound?"Not on hotbar":key)+"   ·   "+SchriftBook.Task(letter);
            LedgerText(card,action,16,"fff4df").Name="SchriftTask"+id;
            LedgerText(card,SchriftBook.Description(letter),16,"d8e4ee").Name="SchriftEffect"+id;
            LedgerText(card,"ORIGIN PATH ONLY",13,"b9c9dc");
            LedgerText(card,j.ReleasePreview((int)letter-1),15,"b9c9dc").Name="SchriftOriginPreview"+id;
            if(letter==Schrift.Echo)EmptyCupReminder(card);
            if(unbound)
            {
                Button(card,$"{(engaged?"View":"Bind")} {j.Skill(art)}   /   F1",()=>OpenSkills(false,art));
                card.GetChild<Button>(-1).Name="SchriftBind"+id;
            }
            card.AddChild(new Control{SizeFlagsVertical=Control.SizeFlags.ExpandFill});
            Button(card,equipped?"Inscribed":unlocked?"Equip   /   "+SchriftBook.Title(letter):$"Learn first   /   {count}/{SchriftBook.Goal}",()=>{
                if(SchriftBusy()||!j.EquipSchrift(letter))return;
                Close();
                audio.Play(AnimeSfxKind.KidoChime);
                spirit.Burst();
                Progress($"Inscribed   ·   {SchriftBook.Title(letter)}");
            });
            var option=card.GetChild<Button>(-1);
            option.Name="SchriftEquip"+id;option.Disabled=engaged||equipped||!unlocked;
        }
        Button(list,"Back",Close);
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
        bool answered=emptyCup!=null&&ListenForEcho(foe,slot,air,impact);
        switch (impact.Letter)
        {
            case Schrift.Anchor:
                // The ward replaces a pin against every guardian-class
                // foe, including contract guardians and raid bosses.
                if (foe.Heavyweight)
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
                SchriftCue(foe,answered?"E · Star Arrow ready · Return to Luz":"E  ·  Star Arrow ready",gold);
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
