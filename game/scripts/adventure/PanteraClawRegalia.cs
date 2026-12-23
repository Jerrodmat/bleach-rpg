using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    // Classic rig already has visible fingertip links, even though it lacks
    // a deform skeleton. Preserve their actual endpoint for fallback art.
    readonly MeshInstance3D?[,] panteraClassicTips=new MeshInstance3D?[2,5];

    internal Node3D MakePanteraClawMount(int side,int finger)
    {
        string name="PanteraClawMount_"+side+"_"+finger;
        if(useSkeleton)
        {
            var mount=new BoneAttachment3D{Name=name};bones.AddChild(mount);
            mount.BoneIdx=limbs[side].Finger[finger,2];
            mount.Transform=bones.GetBoneGlobalPose(mount.BoneIdx);
            return mount;
        }
        var link=panteraClassicTips[side,finger]!;
        float length=((CylinderMesh)link.Mesh!).Height;
        var classic=new Node3D{Name=name,Position=new(0,length*.5f,0),
            Rotation=Vector3.Right*Mathf.Pi};
        link.AddChild(classic);return classic;
    }

    // Sample the exact just-solved distal joint for trails, not the
    // deferred attachment signal from the previous display frame.
    internal Transform3D PanteraClawPose(int side,int finger,Node3D mount)=>useSkeleton
        ?bones.GlobalTransform*bones.GetBoneGlobalPose(limbs[side].Finger[finger,2])
        :mount.GlobalTransform;
}

internal sealed partial class ReleaseRegalia
{
    sealed record PanteraClaw(Node3D Mount,MeshInstance3D Part,int Side,int Finger,Vector3 Base,Vector3 Tip);
    readonly List<PanteraClaw> panteraClaws=[];
    readonly List<MeshInstance3D> panteraForearms=[];
    internal bool PanteraClawsOwned=>panteraClaws.Count>0;
    internal bool PanteraClawsActive=>PanteraClawsOwned&&!Ending;
    internal Node3D? PanteraTracePart=>panteraClaws.FirstOrDefault(c=>c.Side==1&&c.Finger==1)?.Part;

    void PanteraHands(bool darts)
    {
        var white=new Color("f2eee4");var grey=new Color("aebdcb");
        var blue=new Color("58a8d1");var black=new Color("252938");var dark=new Color("151822");
        for(int side=0;side<2;side++)
        {
            int s=2*side-1;
            for(int finger=0;finger<5;finger++)
            {
                float length=(darts?.076f:.103f)*(finger==4?.77f:finger==3?.86f:1)*(Peak?1.10f:1);
                float hook=-s*(darts?.020f:.029f);
                var mount=actor.MakePanteraClawMount(side,finger);
                var nail=new BenihimeSkin();
                float width=finger==4?.0165f:.0175f;
                // Narrow ivory nail bed surrounds the actual distal
                // fingertip; obsidian, curved talon grows out from it.
                nail.Loft(white,8,new(.006f,width*.87f,.017f),
                    new(-.008f,width*1.14f,.019f),new(-.022f,width*.93f,.016f,hook*.08f));
                nail.Loft(black,8,new(-.014f,width,.016f,hook*.03f),new(-.035f,width*.93f,.014f,hook*.25f),
                    new(-length*.68f,width*.65f,.011f,hook*.57f),
                    new(-length*.91f,width*.29f,.005f,hook*.85f),
                    new(-length,.0015f,.0015f,hook,-.004f));
                nail.Bar(new(s*width*.78f,-.018f,-.006f),
                    new(hook*.65f,-length*.76f,-.007f),.003f,.001f,blue);
                var part=nail.Mount(mount,"Canon_PanteraClaw_"+side+"_"+finger);
                panteraClaws.Add(new(mount,part,side,finger,new(0,-.014f,0),new(hook,-length,-.004f)));
            }
            // White feline forearm armor follows the solved forearm, not
            // the old torso ornament. The ranged style's darts grow from
            // this real elbow; their old strike/skill logic stays intact.
            var arm=new BenihimeSkin();
            arm.Loft(white,12,new(-.27f,.060f,.071f,0,-.087f),new(-.23f,.092f,.091f,0,-.08f),
                new(-.13f,.105f,.104f,0,-.04f),new(-.016f,.112f,.106f),new(.060f,.080f,.079f));
            arm.Bar(new(s*.078f,-.25f,-.113f),new(s*.116f,-.071f,-.049f),.019f,.017f,blue);
            arm.Bar(new(s*.10f,-.06f,.033f),new(s*.063f,.052f,.047f),.015f,.009f,grey);
            if(darts)
            {
                // Three individually pointed bone darts sweep from the
                // elbow in three directions, all rooted in its own shell.
                for(int k=0;k<3;k++)
                {
                    var start=new Vector3(s*(.061f+.012f*k),.005f-.025f*k,.063f+.018f*k);
                    var mid=new Vector3(s*(.139f+.025f*k),.12f-.03f*k,.15f+.055f*k);
                    var tip=new Vector3(s*(.22f+.033f*k),.27f-.045f*k,.29f+.06f*k)*(Peak?1.10f:1);
                    arm.Bar(start,mid,.043f,.049f,grey);
                    arm.Bar(mid,tip,.049f,.0015f,white);
                }
            }
            var forearm=arm.Mount(actor.SegundaForearm(side),"Canon_PanteraForearm_"+side);
            panteraForearms.Add(forearm);
        }
    }

    internal bool TryPanteraTrace(out Vector3 hilt,out Vector3 tip)
    {
        hilt=tip=default;
        // Existing FangMotion's melee contact is right-handed; the left
        // hand can still perform the original palm casts. Do not create
        // a fake extra damage strike or an offhand slash.
        if(!PanteraClawsActive)return false;
        var claw=panteraClaws.First(c=>c.Side==1&&c.Finger==1);
        if(claw.Part.Scale.X<.15f||!claw.Part.IsVisibleInTree())return false;
        var t=actor.PanteraClawPose(claw.Side,claw.Finger,claw.Mount)*claw.Part.Transform;
        hilt=t*claw.Base;tip=t*claw.Tip;
        return hilt.DistanceSquaredTo(tip)>.00001f;
    }

    void ScalePanteraHands(float size)
    {
        foreach(var claw in panteraClaws)claw.Part.Scale=Vector3.One*Mathf.Max(.001f,size);
        foreach(var arm in panteraForearms)arm.Scale=Vector3.One*Mathf.Max(.001f,size);
    }

    void ClearPanteraHands()
    {
        void Remove(Node3D part)
        {
            if(!GodotObject.IsInstanceValid(part))return;
            part.Hide();part.QueueFree();part.GetParent()?.RemoveChild(part);
        }
        foreach(var c in panteraClaws)Remove(c.Mount);
        foreach(var m in panteraForearms)Remove(m);
        panteraClaws.Clear();panteraForearms.Clear();
    }
}
