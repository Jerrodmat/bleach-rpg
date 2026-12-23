// Test-only scene. See tests/SchoolArena/README.md.
using Godot;
using System.IO;
namespace Adventure;

public partial class SchoolStudio : Expedition
{
    public override void _Ready()=>StudioCheck();
    public override void _PhysicsProcess(double dt){}
    public override void _UnhandledInput(InputEvent e){}
}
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

public partial class Expedition
{
    // Explicit optional/advanced ownership audit. This is a visual fixture,
    // not a shortcut in Journey or a new playable transformation.
    async Task StudioOwnedCheck()
    {
        (int Race,string Key,string Mode)[] cases=
        [
            (5,"Blue Prowler","base"),(5,"Blue Prowler","segunda"),
            (5,"Sky Panther","base"),(5,"Sky Panther","segunda"),
            (5,"Dark Pinion","base"),(5,"Dark Pinion","segunda"),
            (5,"Black Antlers","base"),(5,"Black Antlers","segunda"),
            (5,"Flood Shark","base"),(5,"Rain Shark","segunda"),
            (2,"Polar Shift","base"),(2,"Polar Shift","final"),(2,"Polar Shift","voll"),
            (2,"Forked Future","voll"),
            (1,"Night Arc","twin"),(1,"Night Arc","demi"),(1,"Night Arc","reforged"),(1,"Red Loom","base"),(1,"Red Loom","bankai"),(1,"Winter Veil","bankai"),
            (1,"Spine Whip","base"),(1,"Spine Whip","bankai"),(1,"Spine Whip","legacy"),
            (1,"Wild Cleaver","base"),(1,"Wild Cleaver","bankai"),
            (1,"Iron Regent","base"),(1,"Iron Regent","bankai"),
            (1,"Rime Crown","rime"),(1,"Rime Crown","complete"),
            (1,"Viper Reed","bankai"),(1,"Ember Compass","base"),(1,"Ember Compass","bankai"),
            (4,"Lucky Charm","base"),(4,"Lucky Charm","attuned"),
            (4,"Flower Pins","base"),(4,"Flower Pins","attuned"),
            (4,"Black Badge","base"),(4,"Black Badge","attuned"),
            (4,"Cross Pendant","base"),(4,"Cross Pendant","attuned"),
            (4,"Empty Pendant","base"),(4,"Empty Pendant","attuned"),
            (5,"Mantid Guard","base"),(5,"Mantid Guard","segunda"),
            (5,"Pink Marionette","base"),(5,"Pink Marionette","segunda"),
            (5,"Many Eyes","base"),(5,"Many Eyes","segunda"),
            (5,"Grey Breath","base"),(5,"Grey Breath","segunda"),
            (2,"Giant Heart","base"),(2,"Giant Heart","final"),(2,"Giant Heart","voll"),
            (2,"Dread Briar","base"),(2,"Dread Briar","final"),(2,"Dread Briar","voll")
        ];
        int passed=0;
        foreach(var (race,key,mode) in cases)
        {
            var school=SchoolCatalog.Routes[race].Single(s=>s.Name==key);
            int index=Array.IndexOf(SchoolCatalog.Routes[race],school);
            var visual=new ReleaseVisual(race,school.Motif,school.Pattern,0,index,
                Bankai:mode is "bankai" or "legacy" or "rime" or "complete" or "reforged",
                FinalForm:mode=="final",Vollstandig:mode=="voll",Segunda:mode=="segunda",
                Progress:mode=="attuned"?Journey.AttunementGoal:0,
                LegacyZabimaru:mode=="legacy",TrueTwin:mode is "twin" or "demi",
                RimeCompletionPath:mode is "rime" or "complete",RimeComplete:mode=="complete",DemiActive:mode=="demi",
                ReforgedBankai:mode=="reforged");
            var actor=new Actor(worldActors,race,"Studio Owned QA",look:Look.Portrait(race,false).Style);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            try
            {
                var initial=new List<MeshInstance3D>();
                actor.WearRelease(visual,.7f);
                var report=actor.RegaliaFx!.Geometry(initial);
                void Validate(ReleaseRegalia.StudioGeometry result)
                {
                    if(result.BodyMeshes!=report.BodyMeshes||result.WeaponMeshes!=report.WeaponMeshes)
                        throw new Exception(key+" "+mode+": owned geometry count changed");
                    if(key=="Ember Compass"&&(result.WeaponMeshes!=2||result.BodyMeshes!=1))
                        throw new Exception(key+" "+mode+": precise held fire/charred stage ownership mismatch");
                    if(key=="Flower Pins"&&(result.WeaponMeshes!=2||result.BodyMeshes!=6))
                        throw new Exception(key+" "+mode+": actual six spirits / two hairpin gear mismatch");
                    if(key=="Forked Future"&&mode=="voll"&&(result.BodyMeshes!=4||result.WeaponMeshes!=1))
                        throw new Exception(key+" "+mode+": actual royal torso and facial owners mismatch");
                    if((key is "Cross Pendant" or "Empty Pendant")&&(result.WeaponMeshes!=1||result.BodyMeshes!=1))
                        throw new Exception(key+" "+mode+": actual necklace / native greatsword ownership mismatch");
                    if(key=="Dread Briar"&&(result.WeaponMeshes!=1||result.BodyMeshes!=(mode=="voll"?4:1)))
                        throw new Exception(key+" "+mode+": actual Tatar Foras fitted silhouette and original bow ownership mismatch");
                    if(key=="Many Eyes"&&(result.WeaponMeshes!=1||result.BodyMeshes!=2))
                        throw new Exception(key+" "+mode+": actual Brujeria shell/torso and unchanged weapon ownership mismatch");
                    if(key=="Pink Marionette"&&(result.WeaponMeshes!=2||result.BodyMeshes!=(mode=="segunda"?6:5)))
                        throw new Exception(key+" "+mode+": real Fornicaras connected lobe / puppet ownership mismatch");
                    if(key=="Black Badge"&&(result.WeaponMeshes!=1||result.BodyMeshes!=7))
                        throw new Exception(key+" "+mode+": actual completed armor / art blade ownership mismatch");
                    int plain=ReleaseRegalia.StudioShikaiWeaponOnlyCount(key);
                    if(plain>0&&mode=="base"&&(result.Body!=null||result.BodyMeshes!=0||result.WeaponMeshes!=plain)||
                       plain>0&&mode=="bankai"&&(result.Body==null||result.BodyMeshes<=0))
                        throw new Exception(key+" "+mode+": ordinary costume / advanced body distinction lost");
                    if(mode=="twin"&&(result.Body!=null||result.BodyMeshes!=0||result.WeaponMeshes!=2)||
                       mode=="demi"&&(result.Body==null||result.BodyMeshes!=2||result.WeaponMeshes!=2)||
                       mode=="reforged"&&(result.Body==null||result.BodyMeshes!=2||result.WeaponMeshes!=2)||
                       key=="Polar Shift"&&mode=="voll"&&(result.BodyMeshes!=3||result.WeaponMeshes!=1)||
                       key=="Red Loom"&&(result.WeaponMeshes!=1||mode=="bankai"&&result.BodyMeshes<5))
                        throw new Exception(key+" "+mode+": iconic mesh ownership mismatch");
                }
                Validate(report);
                for(int i=1;i<=24;i++)
                {
                    float t=i/60f;
                    actor.LocalMotion=new(2.5f,0,-3.5f);
                    actor.Root.Position=new(2*t,.15f*Mathf.Sin(4*t),-1.8f*t);
                    actor.Root.Rotation=Vector3.Up*t;
                    actor.InAir=i>15&&i<20;
                    if(i==9)actor.BeginStrike(3);
                    actor.AdvanceRelease(1f/60f);
                    actor.Pose(t,1f/60f,true,i>20);
                    var active=new List<MeshInstance3D>();
                    Validate(actor.RegaliaFx!.Geometry(active));
                    if(!active.Select(n=>n.GetInstanceId()).ToHashSet().SetEquals(initial.Select(n=>n.GetInstanceId())))
                        throw new Exception(key+" "+mode+": animation regenerated owned mesh identities");
                }
                // Verify replacement ownership, not animated transform equality.
                actor.RegaliaFx!.Change(.7f);
                var rebuilt=new List<MeshInstance3D>();
                Validate(actor.RegaliaFx!.Geometry(rebuilt));
                if(rebuilt.Any(initial.Contains))throw new Exception(key+" "+mode+": stale mesh after resculpt");
                actor.WearRelease(visual,.7f);
                var rewear=new List<MeshInstance3D>();
                Validate(actor.RegaliaFx!.Geometry(rewear));
                if(rewear.Any(n=>rebuilt.Contains(n)||initial.Contains(n)))
                    throw new Exception(key+" "+mode+": stale mesh after rewear");
                actor.RegaliaFx!.Fold();actor.AdvanceRelease(1);
                if(actor.RegaliaFx!=null)throw new Exception(key+" "+mode+": fold failed");
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(initial.Concat(rebuilt).Concat(rewear).Any(n=>GodotObject.IsInstanceValid(n)))
                    throw new Exception(key+" "+mode+": owned mesh leaked on disposal");
                GD.Print($"STUDIO OWNED PASS {key} {mode} body={report.BodyMeshes} weapon={report.WeaponMeshes}");
                passed++;
            }
            finally
            {
                actor.Root.QueueFree();
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            }
        }
        GD.Print($"STUDIO OWNED COMPLETE {passed}");
        if(passed!=cases.Length)throw new Exception("Incomplete owned audit");
    }

    protected async void StudioCheck()
    {
        try
        {
            var folder=ProjectSettings.GlobalizePath("res://.godot/school-studio/");
            Directory.CreateDirectory(folder);
            bool render=DisplayServer.GetName()!="headless";
            bool hero=OS.GetCmdlineUserArgs().Contains("dragon");
            bool early=OS.GetCmdlineUserArgs().Contains("early");
            bool library=OS.GetCmdlineUserArgs().Contains("library");
            bool variants=OS.GetCmdlineUserArgs().Contains("variants");
            AddChild(body);AddChild(camera);AddChild(hud);AddChild(menus);
            hud.Hide();hud.Cooldowns=cooldown;
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            if(render){world=new WorldArt();AddChild(world);world.Build(2);}
            worldActors=new();AddChild(worldActors);
            if(OS.GetCmdlineUserArgs().Contains("owned"))
            {
                await StudioOwnedCheck();
                GD.Print("STUDIO COMPLETE");
                GetTree().Quit();
                return;
            }
            async Task Draw(string? name=null)
            {
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!render)return;
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(name==null)return;
                using var img=GetViewport().GetTexture().GetImage();
                if(hero)img.SavePng(folder+name+".png");
                else img.SaveWebp(folder+name+".webp",true,.91f);
            }
            int number=0;
            Dictionary<int,string> shapes=[],weapons=[];
            HashSet<string> intentionalWeaponOnly=[];
            // Only the two actual Ulquiorra schools share a first-release
            // weapon. Verify their raw geometry, not just a hash collision.
            string? murcielagoFirst=null;
            Vector3[]? murcielagoTriangles=null;
            int murcielagoHash=0;
            bool murcielagoCompared=false;
            for(int race=1;race<=5;race++)
            {
                string file=folder+"preview.json";
                File.WriteAllText(file,$$"""
                  {"Route":{{race}},"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,
                  "Remembered":7,"SurveyRank":2,"BellflowerRank":3,
                  "BladeQuestStarted":true,"BladeProofs":7,"BladePact":true}
                  """);
                // Unlock the same catalog in both gallery passes. "Early"
                // means a base manifestation, not an unearned character.
                // Journey.CanStudy still gates Broken Glove on Final Form
                // and Black Antlers on Segunda even when posing base forms.
                j=Journey.Load(file);
                if(j.Route!=race||!j.ReleaseUnlocked||
                    race==1&&!j.BankaiUnlocked||
                    race==2&&(!j.FinalFormUnlocked||!j.VollstandigUnlocked)||
                    race==5&&!j.SegundaEtapa)
                    throw new Exception($"Studio synthetic progression invalid route={race} ({Journey.RouteName(race)}) " +
                        $"loadedRoute={j.Route} release={j.ReleaseUnlocked} guardians={j.Cleared} " +
                        $"bankai={j.BankaiUnlocked} final={j.FinalFormUnlocked} voll={j.VollstandigUnlocked} segunda={j.SegundaEtapa}");
                wardrobe.Forms[race]=Look.Portrait(race,false).Style;
                release=new();
                Refit();
                body.Position=new(0,0,8);
                body.ResetPhysicsInterpolation();
                if(library){
                    if(race!=1)continue;
                    j.Study(22);
                    OpenSkills();
                    var book=(SkillBook)panel!;
                    book.Handle(Key.Tab);
                    for(int wait=0;wait<5;wait++)await Draw();
                    await Draw("picker");
                    break;
                }
                for(int n=0;n<j.Schools.Length;n++,number++)
                {
                    if(hero && number!=22)continue;
                    if(variants && number!=179 && number!=202)continue;
                    release=new();
                    var candidate=j.Schools[n];
                    if(!j.Study(n)||j.ActiveSchool?.Name!=candidate.Name)
                        throw new Exception($"Studio equip failed pass={(early?"base":"advanced")} route={race} ({Journey.RouteName(race)}) " +
                            $"index={n} school={candidate.Name} gate={candidate.Gate} cleared={j.Cleared} " +
                            $"requirement={j.SchoolRequirement(candidate)} active={j.ActiveSchool?.Name??"none"} " +
                            $"release={j.ReleaseUnlocked} bankai={j.BankaiUnlocked} final={j.FinalFormUnlocked} " +
                            $"voll={j.VollstandigUnlocked} segunda={j.SegundaEtapa}");
                    camera.Fov=38;
                    void Frame(float angle,float dist)
                    {
                        camera.Position=body.Position+new Vector3(0,1.62f,-dist).Rotated(Vector3.Up,angle);
                        camera.LookAt(body.Position+Vector3.Up*1.33f);
                    }
                    Frame(.29f,6.4f);
                    if(hero)
                    {
                        release.Land(true,false,false,false);
                        for(int i=0;i<408;i++){
                            float a=i<144?.52f*Mathf.Sin(i*.053f):Mathf.SmoothStep(144,352,i)*Mathf.Tau+.50f;
                            Frame(a,6.66f-.69f*Mathf.Cos(i*.035f));
                            if(i==10)ActivateRelease();
                            time+=1/30f;
                            TickRelease(1/30f);
                            player.Pose(time,1/30f,false);
                            await Draw($"dragon{i:D3}");
                        }
                        continue;
                    }
                    // Age now controls only animation, not advanced stage.
                    // Exercise normal ReleaseState gates with the synthetic
                    // unlocked preview profile, never a player save.
                    release.Land(true,false,false,false);
                    if(!release.Start(j,allowTwin:false))throw new Exception("Studio release start failed");
                    if(!early&&race is 1 or 2 or 5)
                    {
                        int advances=race==2?2:1;
                        for(int i=0;i<advances;i++)
                            if(!release.Advance(j,allowLegacy:false,allowRime:false))
                                throw new Exception("Synthetic late preview lacks actual form unlock "+j.ActiveSchool!.Name);
                    }
                    var preview=CurrentVisual;
                    var expected=race switch
                    {
                        1=>early?Manifestation.Shikai:Manifestation.Bankai,
                        2=>early?Manifestation.Bow:Manifestation.Vollstandig,
                        3=>Manifestation.Instinct,
                        4=>Manifestation.Fullbring,
                        _=>early?Manifestation.Resurreccion:Manifestation.Segunda
                    };
                    if(preview.At(0)!=expected)throw new Exception("Wrong gallery stage "+j.ActiveSchool!.Name);
                    player.WearRelease(preview,early?0:9);
                    spirit.InRelease(true);
                    for(int i=0;i<36;i++){
                        player.AdvanceRelease(1/30f);
                        player.Pose(10+i/30f,1/30f,false);
                    }
                    string key=j.ActiveSchool!.Name;
                    bool murcielago=race==5&&(key is "Dark Pinion" or "Black Antlers");
                    List<Vector3>? exactWeapon=murcielago?new():null;
                    var report=player.RegaliaFx!.Geometry(exactWeapon:exactWeapon);
                    void Audit(Dictionary<int,string> seen,int code,string kind){
                        if(!seen.TryAdd(code,key))throw new Exception($"Duplicate {kind} {seen[code]} and {key}");
                    }
                    if(report.Body is {} shape)Audit(shapes,shape,"body");
                    else
                    {
                        int explicitCount=ReleaseRegalia.StudioShikaiWeaponOnlyCount(key);
                        if(!early||race!=1||expected!=Manifestation.Shikai||explicitCount==0||
                            report.BodyMeshes!=0||report.WeaponMeshes!=explicitCount||!intentionalWeaponOnly.Add(key))
                            throw new Exception("Unexpected catalog body absence "+key);
                        GD.Print($"STUDIO WEAPON-ONLY SHIKAI {key} weapon={report.WeaponMeshes}");
                    }
                    if(murcielago&&exactWeapon!=null)
                    {
                        if(murcielagoTriangles==null)
                        {
                            murcielagoFirst=key;
                            murcielagoTriangles=exactWeapon.ToArray();
                            murcielagoHash=report.Weapon;
                            Audit(weapons,report.Weapon,"weapon");
                        }
                        else
                        {
                            if(murcielagoCompared||murcielagoFirst==key||exactWeapon.Count==0)
                                throw new Exception("Unexpected Murciélago weapon pair membership");
                            bool same=exactWeapon.SequenceEqual(murcielagoTriangles);
                            // BatLance(Peak) gives both schools the same smooth
                            // shaft in Resurrección; only Black Antlers' actual
                            // Segunda authoring adds the lightning-lance barbs.
                            if(same!=early||expected!=(early?Manifestation.Resurreccion:Manifestation.Segunda))
                                throw new Exception($"Murciélago weapon equivalence incorrect stage={expected} same={same}");
                            if(early)
                            {
                                if(report.Weapon!=murcielagoHash||!weapons.TryGetValue(report.Weapon,out var owner)||
                                    owner!=murcielagoFirst)
                                    throw new Exception("Shared Murciélago base weapon has incorrect owner/hash");
                                GD.Print($"STUDIO SHARED BASE WEAPON {murcielagoFirst} + {key} vertices={exactWeapon.Count}");
                            }
                            else
                            {
                                Audit(weapons,report.Weapon,"weapon");
                                GD.Print($"STUDIO DISTINCT SEGUNDA WEAPONS {murcielagoFirst} + {key}");
                            }
                            murcielagoCompared=true;
                        }
                    }
                    else Audit(weapons,report.Weapon,"weapon");
                    await Draw();
                    if(render)await Draw((early?"early":"school")+$"{number:D3}");
                    player.ClearRelease();
                    await Draw(); // drain disposed cosmetics before re-equipping
                }
                GD.Print($"RACE {race} {shapes.Count} shapes {weapons.Count} weapons");
            }
            if(!hero&&!library&&!variants)
            {
                string[] expectedWeaponOnly=early?new[]{"Spine Whip","Wild Cleaver","Iron Regent","Gold Miasma"}:Array.Empty<string>();
                int sharedBasePairs=early?1:0;
                if(!intentionalWeaponOnly.SetEquals(expectedWeaponOnly)||shapes.Count!=209-expectedWeaponOnly.Length||
                    weapons.Count!=209-sharedBasePairs||!murcielagoCompared)
                    throw new Exception("Incomplete 209-school gallery inventory, incorrect explicit body set, or Murciélago equivalence");
                GD.Print($"STUDIO INVENTORY COMPLETE body={shapes.Count} intentional-weapon-only={intentionalWeaponOnly.Count} weapon={weapons.Count} shared-base-weapon-pairs={sharedBasePairs}");
            }
            for(int f=0;f<4;f++)await Draw();
            GD.Print("STUDIO COMPLETE");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e);GetTree().Quit(1);}
        finally{audio.Free();}
    }
}
