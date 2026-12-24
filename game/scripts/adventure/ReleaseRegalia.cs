using Godot;

namespace Adventure;

public partial class Expedition
{
    float ReleaseAge => ReleaseState.Duration-release.Remaining;
    ReleaseVisual CurrentVisual => new(Form,j.ActiveSchool?.Motif??BaseMotif(0),
        j.ActiveSchool?.Pattern??Pattern.Duel,Form==5?(int)j.Aspect:0,j.SchoolIndex,
        release.Bankai,release.FinalForm,release.Vollstandig,release.Segunda,
        Form switch { 3=>j.HollowEvolutionStage, 4=>j.Attunement(j.Treasure), _=>0 },
        LegacyZabimaru:release.LegacyZabimaru && !Online && !OnlineBusy,
        TrueTwin:release.TrueTwin && !Online && !OnlineBusy,
        RimeCompletionPath:release.RimeCompletionPath && !Online && !OnlineBusy && !inDojo,
        RimeComplete:release.RimeComplete && !Online && !OnlineBusy && !inDojo,
        DemiActive:release.DemiActive && !Online && !OnlineBusy && !inDojo,
        ReforgedBankai:release.ReforgedBankai && !Online && !OnlineBusy && !inDojo);

    void EndRegalia()
    {
        player?.ClearRelease();
        if (IsInstanceValid(spirit)) { spirit.Scale=Vector3.One; spirit.InRelease(false); }
    }

    void ShowRegalia(bool revealFromStart=false)
    {
        player.WearRelease(CurrentVisual,revealFromStart?0:ReleaseAge);
        spirit.InRelease(true);
    }

    void AnimateRegalia(float dt) => player.AdvanceRelease(dt);
}

internal sealed partial class Actor
{
    internal ReleaseRegalia? RegaliaFx { get; private set; }

    internal void ClearRelease()
    {
        ClearReleaseCharacterActing();
        if(twinTraceOwner!=null||orchidTraceOwner!=null)ClearTrails();
        RegaliaFx?.Dispose();
        RegaliaFx=null;
    }

    internal void WearRelease(ReleaseVisual visual,float age)
    {
        using var qa=QaPhaseTape.Measure(QaPhase.RegaliaWear);
        ClearRelease();
        RegaliaFx=new(this,visual,spiritColor,age);
    }

    internal void AdvanceRelease(float dt)
    {
        if(RegaliaFx?.Tick(dt)==false)ClearRelease();
    }
}

// A single animated field plus a handful of articulated, batched meshes.
// All children live under the model or weapon, never on the collision body.
internal sealed partial class ReleaseRegalia
{
    internal ReleaseVisual Visual {get;}
    internal Manifestation Stage {get;private set;}
    internal float Gather {get;private set;}
    internal float Spread {get;private set;}
    readonly Actor actor;
    readonly Node3D root=new(){Name="Manifestation"};
    readonly Node3D weapon=new(){Name="SpiritEdge"};
    readonly MeshInstance3D field;
    readonly List<(Node3D node,int side,int tier)> fans=[];
    readonly Color tone,edge,ink,bone=new("fff2d3"),gold=new("ffbf56");
    Node3D? orbit;
    internal float BowScale => weapon.Visible ? weapon.Scale.Y : 1f;
    internal void SetGrip(Vector3 grip) => field.SetInstanceShaderParameter("grip",grip);
    float elapsed,clock;
    bool ending;
    internal bool Ending => ending;
    internal float RevealAge => elapsed;
    internal bool Peak => Stage is Manifestation.Bankai or Manifestation.Vollstandig or Manifestation.Segunda;
    // A presentation ownership check only, not a player form/progression flag.
    bool HasPairedBladeMount => Visual.IsTrueTwin || Visual.Race==1 &&
        (Visual.Equipped?.Name is "Shadow Play" or "Twin Rivers");

    internal ReleaseRegalia(Actor owner,ReleaseVisual visual,Color aura,float age)
    {
        actor=owner;
        Visual=visual;
        tone=visual.Light is {} light?new Color(light.Tint).Lerp(aura,.085f):AbilityInk.Pigment(visual.Theme,aura);
        if(visual.Race==2 && visual.Index<0)tone=new Color("26baff").Lerp(tone,.30f);
        if(visual.Equipped?.Name=="Night Arc")tone=new Color("343a49");
        edge=tone.Lightened(.78f);
        ink=new Color("121127").Lerp(tone,.15f);
        owner.Root.AddChild(root);
        if(visual.Equipped!=null || visual.Race is 1 or 2)ReplaceWeapon();
        owner.Rig.WeaponSocket.AddChild(weapon);
        field=visual.Race==4 ? Radiance() : Pressure.Field(aura,owner.PressureStyle,visual.Race,true);
        root.AddChild(field);
        Change(age);
    }

    internal void Change(float age)
    {
        RestoreHakkaFrost();
        ClearZankaHeatCondensation();
        ClearFloodSharkReveal();
        clock=age;
        Stage=Visual.At(age);
        elapsed=age;
        ClearPanteraHead();
        ClearPanteraHands();
        ClearSegundaAnatomy();
        ClearDemiAnatomy();
        foreach(var n in root.GetChildren())if(n!=field)n.QueueFree();
        foreach(var n in weapon.GetChildren())n.QueueFree();
        orbit=null;
        fans.Clear();
        ornaments.Clear();
        canonStageParts.Clear();
        ClearKyokaVeil();
        ClearSogyoCord();
        ClearTwinWeapon();
        ClearUryuPeak();
        ClearJilliel();
        ClearGerard();
        ClearTatarforas();
        ClearFullbringLimbs();
        ClearOrihimeRegalia();
        ClearCompletedFullbring();
        ClearGinjo();
        ClearJackpotKnuckle();
        ClearSantaTeresa();
        ClearStarrk();
        ClearGamuza();
        ClearFornicaras();
        ClearBrujeria();
        ClearBarragan();
        ClearAlmightyEyes();
        ClearRoyalMantle();
        benihime=null;
        ClearBenihimeRestructureActing();
        ClearShinsoCue();
        RestoreRimeStature();
        rimeFlowers.Clear();
        orchidStreams.Clear();
        orchidTraceSources?.Clear();
        using(QaPhaseTape.Measure(QaPhase.RegaliaSculpt)) Sculpt();
        CaptureHakkaFrost();
        field.SetInstanceShaderParameter("burst_power",Visual.BurstPower);
        Tick(0);
    }

    internal void Fold()
    {
        if(ending)return;
        ending=true;
        ClearZankaHeatCondensation();
        ClearFloodSharkReveal();
        ClearBenihimeRestructureActing();
        ClearDemiAnatomy();
        RestoreRimeStature();
        elapsed=0;
        field.SetInstanceShaderParameter("returning",true);
    }

    internal bool Tick(float dt)
    {
        elapsed+=dt;
        clock+=dt;
        float t=elapsed;
        if(ending && t>=.93f)return false;
        float Ease(float start,float end)=>Mathf.SmoothStep(start,end,t);
        Gather=ending?Ease(0,.22f)*(1-Ease(.24f,.64f)):Ease(0,.13f)*(1-Ease(.13f,.29f));
        Spread=ending?0:Ease(.13f,.32f)*(1-Ease(.39f,.87f));
        float open=ending?1-Ease(.05f,.48f):Ease(.09f,.43f)+.10f*Spread;
        float pulse=Mathf.Sin(3.1f*clock);
        float speed=Mathf.Min(1,actor.LocalMotion.Length()*.12f);
        float size=Mathf.Max(.001f,open);
        // Reishi arrives before the limbs unfold. Keep the sealed blade in
        // hand through the draw, then exchange it for the released edge.
        if(Visual.Race is 1 or 2)
        {
            bool sealedView=ending ? t>=.30f : Stage==Manifestation.Shikai && t<.17f;
            float form=Visual.Race==2 ? Ease(.15f,.51f) : .76f+.24f*Ease(.17f,.33f);
            if(ending)form=1-Ease(.08f,.37f);
            ShowSealed(sealedView);
            weapon.Visible=!sealedView;
            weapon.Scale=Vector3.One*Mathf.Max(.001f,form);
        }
        else weapon.Scale=Vector3.One*size;
        MoveZankaHeatCondensation();
        MoveFloodSharkReveal();
        MoveOrnaments(size,speed);
        UpdateKyokaVeil();
        UpdateRimeFlowers();
        MoveCanonStageParts(size);
        MoveHakkaFrost(size);
        rimeJointOpen=size;
        ScalePanteraHead(size);
        ScalePanteraHands(size);
        ScaleSegundaAnatomy(size);
        ScaleDemiAnatomy(size);
        UpdateTwinWeapon();
        UpdateSogyoCord();
        MoveUryuPeak(size,speed);
        MoveJilliel(size,speed);
        MoveGerard(size,speed);
        MoveTatarforas(size,speed);
        ScaleFullbringLimbs(size);
        MoveOrihimeRegalia(size,speed);
        MoveCompletedFullbring(size);
        MoveGinjo(size);
        ScaleJackpotKnuckle(size);
        ScaleSantaTeresa(size);
        MoveStarrk(size);
        MoveGamuza(size);
        MoveFornicaras(size,speed);
        MoveBrujeria(size);
        MoveBarragan(size);
        MoveAlmightyEyes(size);
        MoveRoyalMantle(size,speed);
        MoveBenihime(size,speed);
        UpdateShinsoPose();
        MoveOrchidStreams(size);
        foreach(var (node,side,tier) in fans)
        {
            float beat=Mathf.Sin(3.15f*clock-.45f*tier);
            node.Scale=Vector3.One*size;
            node.Rotation=new(.05f*beat,-side*(.23f+.17f*beat+.42f*speed+.87f*(1-open)),
                side*(.065f*pulse-.87f*(1-open)+.05f*speed));
            node.Position=new(.136f*side,
                1.43f+.047f*beat,.21f+.065f*tier);
        }
        if(orbit!=null)
        {
            bool crown=Visual.Race is 2 or 5;
            orbit.Scale=Vector3.One*size;
            orbit.Position=new(0,crown?2.32f+.049f*pulse:1.19f+.1f*pulse,0);
            orbit.Rotation=new(crown?.08f:.19f,clock*(Visual.Race==4?2.8f:1.22f)+1.46f*(1-open),crown?.05f:.29f);
        }
        field.SetInstanceShaderParameter("phase",elapsed);
        field.SetInstanceShaderParameter("clock",clock);
        return true;
    }

    internal void Dispose()
    {
        ClearZankaHeatCondensation();
        ClearFloodSharkReveal();
        RestoreHakkaFrost();
        ClearPanteraHead();
        ClearPanteraHands();
        ClearSegundaAnatomy();
        ClearDemiAnatomy();
        RestoreWeapon();
        ClearKyokaVeil();
        ClearSogyoCord();
        ClearTwinWeapon();
        ClearUryuPeak();
        ClearJilliel();
        ClearGerard();
        ClearTatarforas();
        ClearFullbringLimbs();
        ClearOrihimeRegalia();
        ClearCompletedFullbring();
        ClearGinjo();
        ClearJackpotKnuckle();
        ClearSantaTeresa();
        ClearStarrk();
        ClearGamuza();
        ClearFornicaras();
        ClearBrujeria();
        ClearBarragan();
        ClearAlmightyEyes();
        ClearRoyalMantle();
        RestoreRimeStature();
        if(GodotObject.IsInstanceValid(root))
        {
            root.QueueFree();
            if(HasPairedBladeMount){root.Hide();root.GetParent()?.RemoveChild(root);}
        }
        if(GodotObject.IsInstanceValid(weapon))
        {
            weapon.QueueFree();
            if(HasPairedBladeMount){weapon.Hide();weapon.GetParent()?.RemoveChild(weapon);}
        }
    }
}
