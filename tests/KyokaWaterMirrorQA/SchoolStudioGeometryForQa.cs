using Godot;
using System.IO;
namespace Adventure;
internal sealed partial class ReleaseRegalia
{
    // Audit the actual authored ownership graph, not just the old root's
    // immediate mesh children. Keep hashes pose/material/name independent.
    internal readonly record struct StudioGeometry(int? Body,int Weapon,int BodyMeshes,int WeaponMeshes);

    // Exact authored ordinary Shikai exceptions, not a fallback for a
    // missing model. The wielder retains ordinary costume in these cases.
    // SpineWhipShikai/WildCleaverShikai are sword-only; IronRegentCanon
    // mounts Tenken's giant arm and sword on the primary weapon socket.
    internal static int StudioShikaiWeaponOnlyCount(string key)=>key switch
    {
        "Spine Whip"=>1,
        "Wild Cleaver"=>1,
        "Iron Regent"=>2,
        "Gold Miasma"=>2,
        _=>0
    };

    internal StudioGeometry Geometry(List<MeshInstance3D>? owned=null,List<Vector3>? exactWeapon=null)
    {
        var body=new List<MeshInstance3D>();
        var arms=new List<MeshInstance3D>();
        var seen=new HashSet<ulong>();
        string school=Visual.Equipped?.Name??"unequipped";
        void Need(bool ok,string message)
        {
            if(!ok)throw new Exception(school+" "+Stage+": "+message);
        }
        bool Live(Node? n)=>n!=null&&GodotObject.IsInstanceValid(n)&&!n.IsQueuedForDeletion();
        void Tree(Node node,List<MeshInstance3D> bucket)
        {
            if(node==field||!Live(node))return;
            if(node is MeshInstance3D part)
            {
                Need(part.Mesh!=null,"missing mesh surface");
                Need(seen.Add(part.GetInstanceId()),"duplicate owned mesh reference");
                bucket.Add(part);
            }
            foreach(var child in node.GetChildren())Tree(child,bucket);
        }
        void External(Node3D? part,Node3D? joint,List<MeshInstance3D> bucket)
        {
            Need(Live(part)&&Live(joint)&&part!.GetParent()==joint&&actor.Root.IsAncestorOf(joint!),
                "missing / detached direct joint cosmetic");
            Tree(part!,bucket);
        }
        Need(Live(root)&&root.GetParent()==actor.Root&&Live(weapon)&&weapon.GetParent()==actor.Rig.WeaponSocket,
            "lost disposable manifestation / weapon parent");
        Tree(root,body);Tree(weapon,arms);
        var upper=actor.Rig.UpperBodyPivot;
        var head=upper.GetNode<Node3D>("head_pivot");
        bool pantera=Visual.Race==5&&(school is "Blue Prowler" or "Sky Panther");
        Need(pantera==(panteraHead!=null),"Pantera ownership state");
        if(pantera)External(panteraHead,head,body);
        Need(panteraClaws.Count==(pantera?10:0)&&panteraForearms.Count==(pantera?2:0),
            "Actual Pantera fingertip / forearm ownership");
        if(pantera)
        {
            Need(panteraClaws.Select(c=>(c.Side,c.Finger)).Distinct().Count()==10,
                "Duplicate Pantera tip identity");
            foreach(var claw in panteraClaws)External(claw.Part,claw.Mount,arms);
            for(int i=0;i<2;i++)External(panteraForearms[i],actor.SegundaForearm(i),body);
        }

        bool segunda=Visual.Race==5&&Stage==Manifestation.Segunda&&(school is "Dark Pinion" or "Black Antlers");
        Need(segundaParts.Count==(segunda?5:0),"Segunda anatomy ownership count");
        if(segunda)
        {
            Node3D[] joints=[head,actor.SegundaForearm(0),actor.SegundaShin(0),
                actor.SegundaForearm(1),actor.SegundaShin(1)];
            for(int i=0;i<joints.Length;i++)External(segundaParts[i],joints[i],body);
        }
        bool uryu=Visual.Race==2&&Stage==Manifestation.Vollstandig&&school=="Polar Shift";
        Need(uryuPeakParts.Count==(uryu?3:0),"Uryu wing/ring ownership count");
        if(uryu)
        {
            Need(uryuPeakParts.Select(x=>x.Side).OrderBy(x=>x).SequenceEqual(new[]{-1,0,1}),"invalid Uryu wing sides");
            foreach(var (part,side) in uryuPeakParts)External(part,side==0?head:upper,body);
        }
        bool jilliel=Visual.Race==2&&Stage==Manifestation.Vollstandig&&school=="White Barrel";
        Need(jillielParts.Count==(jilliel?10:0),"Jilliel wing/halo/mantle ownership count");
        if(jilliel)
        {
            Need(jillielParts.Count(x=>x.Side==-1)==4&&jillielParts.Count(x=>x.Side==1)==4&&
                jillielParts.Count(x=>x.Side==0)==2,"Jilliel fan membership");
            foreach(var part in jillielParts)
                External(part.Part,part.Side==0&&part.Tier==0?head:upper,body);
        }
        bool gerard=Visual.Race==2&&school=="Giant Heart"&&Stage is Manifestation.FinalForm or Manifestation.FinalForm2 or Manifestation.Vollstandig;
        Need(gerardParts.Count==(gerard?(Stage==Manifestation.Vollstandig?6:4):0),"Miracle fitted metal ownership");
        foreach(var part in gerardParts)
        {
            var joint=part.Mount switch
            {
                GerardMount.Helmet=>head,GerardMount.Shoulder=>part.Side<0?actor.Rig.LeftArmPivot:actor.Rig.RightArmPivot,
                _=>upper
            };
            Need(part.Joint==joint,"Wrong Miracle fitted joint");
            External(part.Mesh,joint,body);
        }
        bool tatar=Visual.Race==2&&school=="Dread Briar"&&Stage==Manifestation.Vollstandig;
        Need(tatar==(tatarMask!=null)&&tatar==(tatarOriginal.Count>0)&&tatarParts.Count==(tatar?3:0),
            "Actual Tatar Foras fitted form ownership");
        if(tatar)
        {
            External(tatarMask,head,body);
            Need(tatarParts.Select(x=>x.Side).OrderBy(x=>x).SequenceEqual(new[]{-1,0,1}),"Tatar Foras part identity");
            foreach(var part in tatarParts)External(part.Part,upper,body);
        }
        bool giant=Visual.Race==4&&school=="Giant Cuff";
        bool devil=Visual.Race==4&&school=="Skull Glove";
        bool boots=Visual.Race==4&&school=="Storm Boots";
        Need(fullbringLimbs.Count==(giant?2:devil||boots?4:0),"Fullbring fitted limb ownership");
        foreach(var item in fullbringLimbs)
        {
            var joint=FullbringLimbJoint(item.Side,item.Mount);
            Need(boots==(item.Mount is FullbringMount.Shin or FullbringMount.Foot),
                "wrong authored form limb kind");
            Need(!giant||item.Side==1,"Giant arm mounted on wrong side");
            External(item.Part,joint,item.Mount is FullbringMount.Forearm or FullbringMount.Foot?arms:body);
        }
        bool flowers=Visual.Race==4&&school=="Flower Pins";
        Need(orihimePins.Count==(flowers?2:0)&&orihimeSpirits.Count==(flowers?6:0),"Six flower spirit ownership");
        foreach(var pin in orihimePins)External(pin,head,arms);
        foreach(var spirit in orihimeSpirits)
            Need(Live(spirit)&&spirit.GetParent()==root&&seen.Contains(spirit.GetInstanceId()),
                "Detached or duplicated owned six-flower spirit");
        bool finishedBadge=Visual.Race==4&&school=="Black Badge";
        Need(completedFullbring.Count==(finishedBadge?7:0)&&finishedBadge==(completedBlade!=null),
            "Actual completed Fullbring regalia ownership");
        foreach(var item in completedFullbring)
        {
            var joint=item.Piece switch
            {
                CompletedPiece.Torso=>upper,
                CompletedPiece.Shoulder=>item.Side==0?actor.Rig.LeftArmPivot:actor.Rig.RightArmPivot,
                CompletedPiece.Forearm=>actor.SegundaForearm(item.Side),
                _=>actor.SegundaShin(item.Side)
            };
            Need(item.Joint==joint,"Completed armor detached from authored joint");
            External(item.Mesh,joint,body);
        }
        if(finishedBadge)Need(Live(completedBlade)&&completedBlade!.GetParent()==weapon&&
            seen.Contains(completedBlade.GetInstanceId()),"Actual completed cast blade owner");
        bool ginjo=Visual.Race==4&&(school is "Cross Pendant" or "Empty Pendant");
        Need(ginjo==(ginjoPendant!=null)&&ginjo==(ginjoPalm!=null)&&ginjo==(ginjoBlade!=null),
            "Cross of Scaffold native pendant / hand owner state");
        if(ginjo)
        {
            External(ginjoPendant,upper,body);External(ginjoPalm,actor.GinjoPalmParent,arms);
            Need(Live(ginjoBlade)&&ginjoBlade!.GetParent()==ginjoPalm&&seen.Contains(ginjoBlade.GetInstanceId()),
                "Detached actual Cross of Scaffold greatsword");
        }
        bool jackpot=Visual.Race==4&&school=="Lucky Charm";
        Need(jackpot==(jackpotPalm!=null)&&jackpot==(jackpotKnuckle!=null),"Jackpot palm ownership state");
        if(jackpot)External(jackpotKnuckle,jackpotPalm,arms);
        bool santa=Visual.Race==5&&school=="Mantid Guard";
        Need(santa==(santaPrimary!=null)&&santa==(santaLeftPalm!=null)&&
            santa==(santaLeftScythe!=null)&&santaArms.Count==(santa?(Stage==Manifestation.Segunda?4:2):0),
            "Santa Teresa articulation ownership state");
        if(santa)
        {
            Need(Live(santaPrimary)&&santaPrimary!.GetParent()==weapon&&seen.Contains(santaPrimary.GetInstanceId()),
                "Missing Santa primary scythe");
            External(santaLeftScythe,santaLeftPalm,arms);
            foreach(var arm in santaArms)
            {
                Need(Live(arm.Root)&&Live(arm.Elbow)&&Live(arm.Grip)&&arm.Root.GetParent()==upper&&
                    arm.Elbow.GetParent()==arm.Root&&arm.Grip.GetParent()==arm.Elbow,"Detached Santa shoulder / elbow / grip");
                External(arm.UpperMesh,arm.Root,body);External(arm.ForeMesh,arm.Elbow,body);
                External(arm.Scythe,arm.Grip,arms);
            }
        }
        bool gamuza=Visual.Race==5&&school=="Jade Lancer";
        Need(gamuza==(gamuzaPelvis!=null)&&gamuza==(gamuzaBody!=null)&&gamuza==(gamuzaTail!=null)&&
            gamuza==(gamuzaHorns!=null)&&gamuza==(gamuzaForehead!=null)&&gamuzaFront.Count==(gamuza?6:0)&&
            gamuzaRear.Count==(gamuza?2:0)&&gamuza==(gamuzaOriginal.Count>0),"Gamuza connected body / exact four limbs");
        if(gamuza)
        {
            External(gamuzaPelvis,actor.Rig.VisualRoot,body);
            Need(Live(gamuzaBody)&&Live(gamuzaTail)&&gamuzaBody!.GetParent()==gamuzaPelvis&&
                gamuzaTail!.GetParent()==gamuzaPelvis,"Detached Gamuza body / tail");
            External(gamuzaForehead,head,body);External(gamuzaHorns,head,body);
            foreach(var item in gamuzaFront)
            {
                var leg=actor.GamuzaLeg(item.Side);
                var joint=item.Kind switch{GamuzaJoint.Thigh=>leg.Thigh,GamuzaJoint.Shin=>leg.Knee,_=>leg.Foot};
                Need(item.Joint==joint,"wrong Gamuza actual front joint");External(item.Mesh,joint,body);
            }
            foreach(var rear in gamuzaRear)
                Need(Live(rear.Hip)&&Live(rear.Knee)&&Live(rear.Foot)&&rear.Hip.GetParent()==gamuzaPelvis&&
                    rear.Knee.GetParent()==rear.Hip&&rear.Foot.GetParent()==rear.Knee&&
                    Live(rear.Upper)&&Live(rear.Shin)&&Live(rear.Hoof)&&rear.Upper.GetParent()==rear.Hip&&
                    rear.Shin.GetParent()==rear.Knee&&rear.Hoof.GetParent()==rear.Foot&&
                    seen.Contains(rear.Upper.GetInstanceId())&&seen.Contains(rear.Shin.GetInstanceId())&&
                    seen.Contains(rear.Hoof.GetInstanceId()),"Detached Gamuza rear chain");
        }
        bool bru=Visual.Race==5&&school=="Many Eyes";
        Need(bru==(brujeriaPelvis!=null)&&bru==(brujeriaGourd!=null)&&bru==(brujeriaTorso!=null)&&
            bru==(brujeriaLegs.Count>0),"Brujeria real shell / embedded eye torso ownership");
        if(bru)
        {
            External(brujeriaPelvis,actor.Rig.VisualRoot,body);External(brujeriaTorso,upper,body);
            Need(Live(brujeriaGourd)&&brujeriaGourd!.GetParent()==brujeriaPelvis&&seen.Contains(brujeriaGourd.GetInstanceId()),
                "Detached actual Brujeria pelvic shell");
        }
        bool forni=Visual.Race==5&&school=="Pink Marionette";
        Need(forni==(forniBack!=null)&&forni==(forniPalm!=null)&&forni==(forniDoll!=null)&&
            forniLobes.Count==(forni?4:0),"Fornicaras organic back and native puppet ownership");
        if(forni)
        {
            External(forniBack,upper,body);External(forniPalm,actor.ForniPalmParent,arms);
            Need(Live(forniDoll)&&forniDoll!.GetParent()==forniPalm&&seen.Contains(forniDoll.GetInstanceId()),
                "Detached actual Fornicaras puppet");
            Need(forniLobes.Select(l=>(l.Side,l.Lower)).Distinct().Count()==4,"Fornicaras lobe identity duplication");
            foreach(var l in forniLobes)
            {
                External(l.Joint,upper,body);
                Need(Live(l.Mesh)&&l.Mesh.GetParent()==l.Joint&&seen.Contains(l.Mesh.GetInstanceId()),
                    "Detached actual Fornicaras organic lobe");
            }
        }
        bool starrk=Visual.Race==5&&school=="Wolf Arsenal";
        Need(starrk==(starrkPalm!=null)&&starrk==(starrkLeft!=null)&&starrk==(starrkRight!=null),
            "Los Lobos held pair ownership state");
        if(starrk)
        {
            Need(Live(starrkRight)&&starrkRight!.GetParent()==weapon&&seen.Contains(starrkRight.GetInstanceId()),
                "Missing actual right Los Lobos prop");
            External(starrkLeft,starrkPalm,arms);
        }
        bool barragan=Visual.Race==5&&school=="Grey Breath";
        Need(barragan==(barraganSkull!=null)&&barragan==(barraganAxe!=null)&&
            barragan==(barraganOriginal.Count>0),"Arrogante crowned head ownership");
        if(barragan)
        {
            External(barraganSkull,head,body);
            Need(Live(barraganAxe)&&barraganAxe!.GetParent()==weapon&&seen.Contains(barraganAxe.GetInstanceId()),
                "Arrogante held axe ownership");
        }
        bool almighty=Visual.Race==2&&school=="Forked Future"&&
            Stage is Manifestation.FinalForm or Manifestation.FinalForm2 or Manifestation.Vollstandig;
        Need(almighty==(AlmightyEyes!=null),"Almighty iris ownership state");
        if(almighty)External(AlmightyEyes,head,body);
        bool royalMantle=Visual.Race==2&&school=="Forked Future"&&Stage==Manifestation.Vollstandig;
        Need(royalMantleParts.Count==(royalMantle?3:0),"Royal fitted torrent mantle ownership");
        foreach(var (mesh,_) in royalMantleParts)External(mesh,upper,body);
        // The new explicit Demi variant is not the ordinary weapon-only
        // twin form; its horn and projected ink are real head attachments.
        bool demi=(Visual.IsDemiHollow||Visual.IsReforgedBankai)&&!Ending;
        Need(demi==(demiHorn!=null)&&demi==(demiMark!=null),"Demi anatomy ownership state");
        if(demi)
        {
            External(demiHorn,head,body);
            External(demiMark,head,body);
        }
        bool paired=Visual.IsTrueTwin||Visual.Race==1&&(school is "Shadow Play" or "Twin Rivers");
        Need(paired==(twinWeapon!=null),"paired weapon ownership state");
        if(paired)External(twinWeapon,actor.TwinBladeSocket,arms);
        bool sogyo=Visual.Race==1&&school=="Twin Rivers";
        Need(sogyo==(sogyoCord!=null)&&sogyo==(sogyoTags!=null),"Sogyo cord ownership state");
        if(sogyo)Need(Live(sogyoCord)&&Live(sogyoTags)&&sogyoCord!.GetParent()==root&&
            sogyoTags!.GetParent()==root&&sogyoCord.Multimesh.InstanceCount==SogyoCordCount&&
            sogyoTags.Multimesh.InstanceCount==SogyoTagCount,"Sogyo cord detached or incomplete");

        bool kyoka=Visual.Race==1&&school=="Still Mirror"&&Stage==Manifestation.Shikai;
        Need(kyoka==(kyokaPaint!=null)&&kyokaVeil.Count==(kyoka?KyokaShardCount:0),"Kyoka veil ownership state");
        foreach(var (piece,_) in kyokaVeil)
            Need(Live(piece)&&piece.GetParent()==root&&seen.Contains(piece.GetInstanceId()),
                "Kyoka shard not owned by manifestation");

        // Root-mounted parts are already counted by Tree(). Validate registry
        // references rather than hashing the same triangles twice.
        var registered=new HashSet<ulong>();
        foreach(var (part,joint) in canonStageParts)
            Need(Live(part)&&Live(joint)&&part.GetParent()==root&&
                (joint==actor.Root||actor.Root.IsAncestorOf(joint))&&seen.Contains(part.GetInstanceId())&&
                registered.Add(part.GetInstanceId()),"invalid canonical mounted part");
        foreach(var flower in rimeFlowers)
            Need(Live(flower)&&flower.GetParent()==root&&seen.Contains(flower.GetInstanceId())&&
                registered.Add(flower.GetInstanceId()),"invalid Daiguren flower registry");
        if(shinsoBlade!=null)
            Need(Live(shinsoBlade)&&shinsoBlade.GetParent()==weapon&&seen.Contains(shinsoBlade.GetInstanceId()),
                "Shinso blade missing from primary weapon");
        bool avatar=Visual.Race==1&&Stage==Manifestation.Bankai&&school=="Red Loom";
        Need(avatar==(benihime!=null),"Benihime avatar ownership state");
        if(benihime is {} doll)
        {
            Need(Live(doll.Body)&&doll.Body.GetParent()==root&&
                seen.Contains(doll.Body.GetInstanceId()),"missing Benihime torso");
            foreach(var (sleeve,palm) in new[]{(doll.LeftSleeve,doll.LeftPalm),(doll.RightSleeve,doll.RightPalm)})
            {
                Need(Live(sleeve)&&Live(palm)&&sleeve.GetParent()==doll.Body&&palm.GetParent()==sleeve,
                    "detached Benihime arm hierarchy");
                foreach(var joint in new[]{sleeve,palm})
                {
                    var pieces=joint.GetChildren().OfType<MeshInstance3D>().Where(Live).ToArray();
                    Need(pieces.Length==1&&seen.Contains(pieces[0].GetInstanceId()),"missing nested Benihime mesh");
                }
            }
        }
        // Catch a new unregistered iconic direct node without hashing any
        // persistent clothing, eyes, rig, skeleton or cosmetic pressure mesh.
        void VerifyCanonical(Node node)
        {
            if(!Live(node)||node==field)return;
            if(node is MeshInstance3D mesh&&mesh.Name.ToString().StartsWith("Canon_",StringComparison.Ordinal))
                Need(seen.Contains(mesh.GetInstanceId()),"untracked iconic mesh "+mesh.Name);
            foreach(var child in node.GetChildren())VerifyCanonical(child);
        }
        VerifyCanonical(actor.Root);

        int Hash(List<MeshInstance3D> meshes,string kind,List<Vector3>? exact=null)
        {
            var key=new HashCode();
            foreach(var part in meshes)
            {
                var faces=part.Mesh!.GetFaces();
                Need(faces.Length>0&&faces.Length%3==0,"empty / malformed "+kind+" surface");
                foreach(Vector3 v in faces)
                {
                    Need(float.IsFinite(v.X+v.Y+v.Z),"nonfinite "+kind+" vertex");
                    key.Add(v.Snapped(Vector3.One*.002f));
                    exact?.Add(v);
                }
            }
            return key.ToHashCode();
        }
        // These exact existing Shikai leave the ordinary costume intact.
        // The optional twin variant has a separately owned second weapon.
        int weaponOnly=Visual.IsTrueTwin&&!demi?2:
            Visual.Race==1&&Stage==Manifestation.Shikai?StudioShikaiWeaponOnlyCount(school):0;
        Need(arms.Count>0,"empty weapon geometry");
        Need(!paired||arms.Count==2,"expected actual paired weapon owners");
        if(weaponOnly>0)
            Need(body.Count==0&&arms.Count==weaponOnly,"expected explicit weapon-only form");
        else Need(body.Count>0,"empty body geometry");
        owned?.AddRange(body);owned?.AddRange(arms);
        return new StudioGeometry(body.Count==0?null:Hash(body,"body"),
            Hash(arms,"weapon",exactWeapon),body.Count,arms.Count);
    }
}
