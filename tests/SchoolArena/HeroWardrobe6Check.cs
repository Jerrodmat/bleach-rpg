using Godot;
namespace Adventure;

// Actual constructed garment surfaces, connected anatomical shoe and
// unchanged physical pose. Native headless test, not visual approval.
public partial class HeroWardrobe6Check:Node3D
{
    public override async void _Ready(){
        try{await Actor.CheckHeroWardrobe6(this);GetTree().Quit();}
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
internal sealed partial class Actor
{
    static int WardrobeDetail(MeshInstance3D m)
    {
        if(m.MaterialOverride is not ShaderMaterial s)return 0;
        var detail=s.GetShaderParameter("hero_wardrobe_detail");
        return detail.VariantType==Variant.Type.Int?detail.AsInt32():0;
    }
    static void WardrobeWeights(Actor actor,MeshInstance3D m)
    {
        using var d=m.Mesh.SurfaceGetArrays(0);
        var p=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var w=d[(int)Mesh.ArrayType.Weights].AsFloat32Array();var ids=d[(int)Mesh.ArrayType.Bones].AsInt32Array();
        CutNeed(m.Skin!=null&&w.Length==p.Length*4&&w.Length==ids.Length,"V6 actual deformed skin owner");
        for(int i=0;i<w.Length;i+=4){
            CutNeed(Mathf.Abs(w[i]+w[i+1]+w[i+2]+w[i+3]-1)<.001f,"V6 original normalized weights");
            for(int j=0;j<4;j++)if(w[i+j]>.0001f)CutNeed(ids[i+j]>=0&&ids[i+j]<actor.bones.GetBoneCount(),"V6 actual atlas bone id");
        }
    }
    static void WardrobeManifold(Mesh mesh)
    {
        using var d=mesh.SurfaceGetArrays(0);var p=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();var ix=d[(int)Mesh.ArrayType.Index].AsInt32Array();
        var edge=new Dictionary<(int,int),int>();var links=new List<int>[p.Length];
        for(int k=0;k<links.Length;k++)links[k]=[];
        for(int i=0;i<ix.Length;i+=3)for(int j=0;j<3;j++){
            int a=ix[i+j],b=ix[i+(j+1)%3];var pair=(Math.Min(a,b),Math.Max(a,b));
            edge[pair]=edge.GetValueOrDefault(pair)+1;links[a].Add(b);links[b].Add(a);
        }
        CutNeed(edge.Values.All(n=>n==2),"V6 toe shell is closed/manifold");
        var visited=new HashSet<int>();var todo=new Stack<int>();todo.Push(0);
        while(todo.Count>0){int n=todo.Pop();if(!visited.Add(n))continue;foreach(int x in links[n])todo.Push(x);}
        CutNeed(visited.Count==p.Length,"V6 real connected vamp/toe shell not floating lobes");
    }
    static bool WardrobeNear(IEnumerable<Vector3> a,IEnumerable<Vector3> b,float eps=.0002f)
    {
        var x=a.ToArray();var y=b.ToArray();
        return x.Length==y.Length&&x.Zip(y).All(v=>v.First.DistanceTo(v.Second)<eps);
    }
    static async Task WardrobePair(Node3D scene,Look look)
    {
        byte[] packet=look.Pack();
        HeroWardrobe6Enabled=false;var old=new Actor(scene,1,"Wardrobe V4",look:look);
        HeroWardrobe6Enabled=true;var fresh=new Actor(scene,1,"Wardrobe V6",look:look);
        try{
            CutNeed(!old.heroWardrobe6&&fresh.heroWardrobe6&&fresh.heroCutV4&&look.Pack().SequenceEqual(packet),"V6 scoped look and packet");
            var prior=CutMeshes(old);var next=CutMeshes(fresh);
            CutNeed(prior.Length==next.Length,"V6 no extra draw owners");
            int oldTris=prior.Where(x=>x.Mesh!=null).Sum(x=>x.Mesh.GetFaces().Length/3),newTris=next.Where(x=>x.Mesh!=null).Sum(x=>x.Mesh.GetFaces().Length/3);
            CutNeed(newTris<oldTris*1.2f,"V6 geometry triangle budget");
            var collars=next.Where(x=>WardrobeDetail(x)==1&&x.Skin==null).ToArray();
            CutNeed(collars.Length==2&&collars.All(x=>CutPoints(x.Mesh).Length==17*33),"V6 actual curved doubled lapel sections");
            foreach(var c in collars){CutSurface(c.Mesh,"V6 collar");CutSkin(fresh,c,"V6 collar");}
            var oldSleeves=prior.Where(m=>m.Name.ToString()=="Sleeve").ToArray();
            var sleeves=next.Where(m=>m.Name.ToString()=="Sleeve").ToArray();
            CutNeed(oldSleeves.Length==2&&sleeves.Length==2,"V6 actual two sleeves");
            for(int i=0;i<2;i++){
                var a=old.trouser[i]!;var b=fresh.trouser[i]!;
                var p=CutPoints(a.Mesh);var q=CutPoints(b.Mesh);
                CutNeed(p.Length==q.Length&&p.Length==97*31&&WardrobeNear(p.Take(97),q.Take(97)),"V6 original exact waist seam");
                CutNeed(WardrobeNear(p.Skip(30*97),q.Skip(27*97).Take(97)),"V6 original exterior lowest hem lip preserved");
                CutNeed(q.Skip(30*97).Zip(q.Skip(27*97).Take(97)).All(x=>x.First.Y>x.Second.Y+.025f),"V6 actual inward turned hem");
                CutSurface(b.Mesh,"V6 hakama");CutSkin(fresh,b,"V6 hakama");
                var a0=CutPoints(oldSleeves[i].Mesh);var b0=CutPoints(sleeves[i].Mesh);
                CutNeed(a0.Length==b0.Length&&WardrobeNear(a0.Take(25*49),b0.Take(25*49))&&
                    !WardrobeNear(a0.Skip(25*49),b0.Skip(25*49),.002f),"V6 pinned shoulder and outer cuff, real interior roll");
                CutSurface(sleeves[i].Mesh,"V6 sleeve");CutSkin(fresh,sleeves[i],"V6 sleeve");
                var sock=(MeshInstance3D)fresh.feet[i].GetNode("TabiSock");
                var sole=(MeshInstance3D)fresh.feet[i].GetNode("WarajiSole");
                var strap=(MeshInstance3D)fresh.feet[i].GetNode("WarajiTies");
                WardrobeManifold(sock.Mesh);
                foreach(var item in new[]{sock,sole,strap}){CutSurface(item.Mesh,"V6 footwear");CutSkin(fresh,item,"V6 footwear");}
                var box=sole.Mesh.GetAabb();var foot=sock.Mesh.GetAabb();
                CutNeed(Mathf.Abs(box.Position.Y+.120f)<.0002f&&Mathf.Abs(box.Position.Z+.284f)<.0002f&&
                    Mathf.Abs(box.End.Z-.100f)<.0002f&&foot.Position.Y>box.Position.Y+.008f,"V6 exact original sole/contact and natural lower foot");
            }
            CutNeed(old.hakama!.GetShaderParameter("pigment").AsColor()==fresh.hakama!.GetShaderParameter("pigment").AsColor(),"V6 preserved robe dye");
            var digits=next.Where(m=>m.Skin!=null&&WardrobeDetail(m)==4).ToArray();
            var palms=next.Where(m=>m.Skin!=null&&WardrobeDetail(m)==6).ToArray();
            CutNeed(digits.Length==10&&palms.Length==2,"V6 two anatomical hands, ten original articulated digits");
            foreach(var item in digits.Concat(palms)){CutSurface(item.Mesh,"V6 anatomy");WardrobeWeights(fresh,item);}
            // Test all old rig and weapon sockets; the visual surfaces do
            // not alter reach, grip or the existing finger animation.
            CutPose(old,fresh);
            old.CancelStrike();fresh.CancelStrike();
            old.InAir=fresh.InAir=false;old.Skill=fresh.Skill=3;old.Swing=fresh.Swing=.5f;
            for(int k=0;k<24;k++){
                old.Pose(4+k/60f,1/60f,false);fresh.Pose(4+k/60f,1/60f,false);
                CutSame(old.Rig.WeaponSocket.GlobalTransform,fresh.Rig.WeaponSocket.GlobalTransform,"V6 open hand skill grip");
                for(int n=0;n<old.bones.GetBoneCount();n++)CutSame(old.bones.GetBoneGlobalPose(n),fresh.bones.GetBoneGlobalPose(n),"V6 original open-hand skin pose");
            }
            GD.Print($"HERO WARDROBE 6 outfit={look.Outfit} female={look.Female} build={look.Build} triangles {oldTris}->{newTris}, closed tabi={CutPoints(((MeshInstance3D)fresh.feet[0].GetNode("TabiSock")).Mesh).Length}");
        }
        finally{old.Root.QueueFree();fresh.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
    }
    internal static async Task CheckHeroWardrobe6(Node3D scene)
    {
        bool prior=HeroWardrobe6Enabled,priorBattle=HeroBattleCutV8Enabled,v4=HeroCutV4Enabled,v5=HeroCutV5Enabled,atelier=HeroAtelier2Enabled,
            portrait=HeroPortraitV3Enabled,academy=AcademyTailorV2Enabled,manga=MangaEyeArtEnabled,uniform=HeroUniformSculptEnabled;
        try{
            HeroBattleCutV8Enabled=false;
            HeroCutV4Enabled=true;HeroCutV5Enabled=HeroAtelier2Enabled=HeroPortraitV3Enabled=AcademyTailorV2Enabled=false;
            MangaEyeArtEnabled=HeroUniformSculptEnabled=true;
            for(int sex=0;sex<2;sex++)foreach(int outfit in new[]{7,Look.Academy})foreach(int build in new[]{0,1,2})
                await WardrobePair(scene,(sex==0?Look.Dusk:Look.Dawn) with{Outfit=outfit,Build=build});
            HeroWardrobe6Enabled=true;
            foreach(int race in new[]{0,2,3,4,5}){
                var control=new Actor(scene,race,"V6 excluded",look:Look.Default(race));CutNeed(!control.heroWardrobe6,"V6 unchanged other origin");
                control.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            }
            var excluded=new Actor(scene,1,"V6 nonrobe",look:Look.Dusk with{Outfit=6});
            CutNeed(!excluded.heroWardrobe6,"V6 excluded nonrobe");excluded.Root.QueueFree();
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            HeroCutV4Enabled=false;var lone=new Actor(scene,1,"V6 without V4",look:Look.Dusk);
            CutNeed(!lone.heroWardrobe6,"V6 requires explicit V4 composition");lone.Root.QueueFree();
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            GD.Print("HERO WARDROBE 6 PASS 12 paired native outfits/sexes/builds, 12x96 exact poses, connected tabi, original contact/skin/grip, 7 controls");
        }
        finally{
            HeroWardrobe6Enabled=prior;HeroBattleCutV8Enabled=priorBattle;HeroCutV4Enabled=v4;HeroCutV5Enabled=v5;HeroAtelier2Enabled=atelier;
            HeroPortraitV3Enabled=portrait;AcademyTailorV2Enabled=academy;MangaEyeArtEnabled=manga;HeroUniformSculptEnabled=uniform;
        }
    }
}
