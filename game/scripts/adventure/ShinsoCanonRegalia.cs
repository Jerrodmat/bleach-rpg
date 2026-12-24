using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Blade extends along its own local +Y. Hilt, cross-guard, socket and
    // attack range remain independent of the cosmetic stretch.
    Node3D? shinsoBlade;
    float shinsoCueStart=-1;
    int shinsoCueId;
    Vector3 shinsoCueDirection;
    const float ShinsoRestReach=.49f, ShinsoTipBend=.033f;
    // The primary cast can bridge the real moving blade hilt toward the
    // previously authored strike endpoint. Only a presentation owner.
    internal Node3D? ShinsoBladeAnchor=>!Ending&&GodotObject.IsInstanceValid(shinsoBlade)&&
        !shinsoBlade!.IsQueuedForDeletion()&&weapon.Visible?shinsoBlade:null;

    void ClearShinsoCue()
    {
        shinsoBlade=null;
        shinsoCueStart=-1;
        shinsoCueId=0;
        shinsoCueDirection=Vector3.Zero;
        shinsoAcceptedWorldPoint=null;
    }

    void ShinsoCanon(Forge grip)
    {
        var binding=new Color("9aa8bb");
        var iron=new Color("29313d");
        var steel=new Color("8a97a4");
        var pale=new Color("e0e6e6");
        // Compact pale-blue grip and unclosed paired swirling guard.
        grip.Stroke(Vector3.Down*.235f,Vector3.Up*.115f,.037f,.041f,binding,steel,Vector3.Right);
        grip.Stroke(Vector3.Down*.24f,Vector3.Down*.205f,.042f,.041f,iron,steel,Vector3.Right);
        for(int i=0;i<5;i++)
            grip.Arc(Vector3.Up*(.07f-i*.057f),Vector3.Right*.039f,Vector3.Back*.041f,
                .0065f,iron,count:10);
        for(int s=-1;s<=1;s+=2)
        {
            grip.Arc(new(0,.112f,.053f*s),Vector3.Right*.073f*s,Vector3.Back*.084f*s,
                .014f,steel,-.36f,Mathf.Pi*1.41f,18);
            grip.Stroke(new(0,.113f,.012f*s),new(.052f*s,.112f,.048f*s),.014f,.012f,iron,pale,Vector3.Up);
        }
        var blade=new Forge();
        // A narrow, single intact steel blade: tiny kissaki geometry and
        // darker spine. Base at the local origin is fixed during extension.
        var a=Vector3.Zero;
        var b=new Vector3(0,.30f,0);
        var c=new Vector3(0,.416f,.009f);
        var tip=new Vector3(0,ShinsoRestReach,ShinsoTipBend);
        blade.Stroke(a,b,.043f,.038f,steel,pale,Vector3.Right);
        blade.Stroke(b,c,.038f,.030f,steel,pale,Vector3.Right);
        blade.Stroke(c,tip,.030f,0,steel,pale,Vector3.Right);
        blade.Stroke(a+Vector3.Back*.034f,b+Vector3.Back*.032f,.009f,.007f,iron,steel,Vector3.Right);
        blade.Stroke(b+Vector3.Back*.032f,c+Vector3.Back*.026f,.007f,.006f,iron,steel,Vector3.Right);
        blade.Stroke(c+Vector3.Back*.026f,tip,.006f,0,pale,pale,Vector3.Right);
        shinsoBlade=blade.Mount(weapon);
        shinsoBlade.Name="Canon_Shinso_ExtendingEdge";
        shinsoBlade.Position=Vector3.Up*.115f;

        // Root-owned tiny wake marks, not floating weapons or a bright
        // ring. Existing SchoolStudio requires one geometric root prop.
        var wake=new Forge();
        foreach(int s in new[]{-1,1})
        {
            var p=new Vector3(s*.22f,.12f,.27f);
            wake.Stroke(p,p+new Vector3(s*.025f,.027f,.22f),.012f,0,iron,binding);
            wake.Stroke(p+new Vector3(s*.068f,.027f,.05f),
                p+new Vector3(s*.116f,.039f,.30f),.008f,0,steel,pale);
        }
        CanonMountedPart(wake,actor.Root,"Canon_Shinso_QuietWake");
    }

    internal void CueShinso(int id,Vector3 from,Vector3 to)
    {
        if(Ending||!GodotObject.IsInstanceValid(shinsoBlade)||Visual.Equipped?.Name!="Viper Reed"||
            id is not (11 or 12))return;
        // The existing school line effect uses horizontal world direction.
        // Keep the local blade cue on that same axis, not a new target.
        Vector3 flat=to-from;flat.Y=0;
        float length=flat.LengthSquared();
        if(!float.IsFinite(length)||length<.01f)return;
        shinsoAcceptedWorldPoint=null;
        shinsoCueStart=clock;
        shinsoCueId=id;
        shinsoCueDirection=flat.Normalized();
    }

    internal void UpdateShinsoPose()
    {
        if(!GodotObject.IsInstanceValid(shinsoBlade))return;
        var blade=shinsoBlade!;
        float scale=1;
        if(!Ending&&shinsoCueStart>=0&&actor.Swing>0&&actor.Skill==(int)TechniqueShape.Shot&&
            !actor.Dashing&&weapon.Visible)
        {
            float t=Mathf.Max(0,clock-shinsoCueStart);
            // Display beat only. Faster peak, slight finisher distinction.
            // Actor's current .34s skill motion remains unchanged.
            float arrive=Peak?.047f:.070f;
            float hold=Peak?.071f:.089f;
            float end=Peak?.114f:.153f;
            float pulse=Mathf.SmoothStep(.014f,arrive,t)*(1-Mathf.SmoothStep(hold,end,t));
            if(shinsoAcceptedWorldPoint is {} accepted)
            {
                var aim=accepted-blade.GlobalPosition;
                if(aim.LengthSquared()>.0001f)shinsoCueDirection=aim.Normalized();
            }
            float alignment=Mathf.Clamp(weapon.GlobalBasis.Y.Normalized().Dot(shinsoCueDirection),-1,1);
            float aimed=Mathf.SmoothStep(.50f,.82f,alignment);
            float max=Peak?(shinsoCueId==12?2.6f:2.4f):(shinsoCueId==12?2.2f:2.05f);
            scale=1+(max-1)*pulse*aimed;
            if(t>=end)shinsoCueStart=-1;
        }
        else if(Ending||actor.Swing<=0||actor.Dashing||actor.Skill!=(int)TechniqueShape.Shot)
            shinsoCueStart=-1;
        if(shinsoCueStart<0)shinsoAcceptedWorldPoint=null;
        blade.Scale=new(1,scale,1);
    }

    internal bool TryShinsoTraceTip(out Vector3 tip)
    {
        tip=Vector3.Zero;
        if(!GodotObject.IsInstanceValid(shinsoBlade)||!weapon.Visible)return false;
        // Existing visual brush follows the actual tip instead of the
        // old fixed long katana. Pure rendering; never passed to hits.
        tip=shinsoBlade!.ToGlobal(new Vector3(0,ShinsoRestReach,ShinsoTipBend));
        return true;
    }
}
