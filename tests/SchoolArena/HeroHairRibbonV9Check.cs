using Godot;
namespace Adventure;

// Actual native owner/mesh/motion evidence. Never a GPU result.
public partial class HeroHairRibbonV9Check:Node3D
{
    public override async void _Ready(){
        try{await Actor.CheckHeroHairRibbonV9(this);GetTree().Quit();}
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
internal sealed partial class Actor
{
    static bool RibbonV9Paint(MeshInstance3D part)=>part.MaterialOverride is ShaderMaterial m&&
        (m.Shader?.ResourcePath is "res://shaders/portrait.gdshader" or "res://shaders/portrait_society.gdshader")&&m.GetShaderParameter("hero_hair_ribbon_v9").AsBool();
    static int RibbonV9VisibleTris(Actor a)=>CutMeshes(a).Where(m=>m.IsVisibleInTree()&&m.Layers!=0&&m.Mesh is not ImmediateMesh&&m.Mesh!=null).Sum(m=>m.Mesh.GetFaces().Length/3);
    static void RibbonV9Morph(Mesh m,string id)
    {
        CutSurface(m,id);var p=CutPoints(m);
        using var ar=m.SurfaceGetArrays(0);var uv=ar[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        CutNeed(uv.Length==p.Length&&uv.All(v=>v.IsFinite()&&v.X>=0&&v.X<=1&&v.Y>=0&&v.Y<=1)&&uv.Any(v=>v.Y<.001f)&&uv.Any(v=>v.Y>.999f),id+" actual arc UV");
        CutNeed(m is ArrayMesh a&&a.GetBlendShapeCount()==3&&a.SurfaceGetBlendShapeArrays(0).Count==3,id+" three native morphs");
        foreach(var key in m.SurfaceGetBlendShapeArrays(0)){
            var v=key[(int)Mesh.ArrayType.Vertex].AsVector3Array();var n=key[(int)Mesh.ArrayType.Normal].AsVector3Array();
            CutNeed(v.Length==p.Length&&n.Length==p.Length&&v.All(x=>x.IsFinite())&&n.All(x=>x.IsFinite()&&Mathf.Abs(x.LengthSquared()-1)<.07f),id+" normalized full morph arrays");
        }
    }
    static void RibbonV9Skin(Actor a)
    {
        var raw=a.fringe.GetNode<MeshInstance3D>("Nape");CutSkin(a,raw,"Ribbon V9 nape");
        var actual=CutMeshes(a).Single(m=>m.Skin!=null&&m.MaterialOverride==raw.MaterialOverride&&CutPoints(m.Mesh).Length==CutPoints(raw.Mesh).Length);
        using var r=raw.Mesh.SurfaceGetArrays(0);using var b=actual.Mesh.SurfaceGetArrays(0);
        var local=r[(int)Mesh.ArrayType.Vertex].AsVector3Array();var u=r[(int)Mesh.ArrayType.TexUV].AsVector2Array();var v=b[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var xy=b[(int)Mesh.ArrayType.TexUV2].AsVector2Array();var col=r[(int)Mesh.ArrayType.Color].AsColorArray();
        var w=b[(int)Mesh.ArrayType.Weights].AsFloat32Array();var ids=b[(int)Mesh.ArrayType.Bones].AsInt32Array();
        CutNeed(u.SequenceEqual(v)&&xy.Length==local.Length,"Ribbon V9 weighted UV1/UV2");
        for(int i=0;i<local.Length;i++){
            var q=col[i];float sum=q.R+q.G+q.B;
            CutNeed(xy[i].DistanceTo(new(local[i].X,local[i].Y))<.00001f,"Ribbon V9 UV2 local XY");
            CutNeed(ids[4*i]==a.skullJoint&&ids[4*i+1]==a.nape&&ids[4*i+2]==a.tips&&Mathf.Abs(w[4*i]-q.R/sum)<.001f&&Mathf.Abs(w[4*i+1]-q.G/sum)<.001f&&Mathf.Abs(w[4*i+2]-q.B/sum)<.001f,"Ribbon V9 exact source RGB bind");
        }
        CutNeed(RibbonV9Paint(actual)&&((ShaderMaterial)actual.MaterialOverride).GetShaderParameter("weighted_hair").AsBool(),"Ribbon V9 actual weighted paint owner");
    }
    static void RibbonV9Owners(Actor old,Actor fresh)
    {
        CutNeed(old.ponytail!=null&&fresh.ponytail!=null&&old.ponytail.GetParent()==old.head&&fresh.ponytail.GetParent()==fresh.head,"Ribbon V9 original tie parent");
        CutNeed(old.ponytail.Position==new Vector3(0,.227f,.167f)&&fresh.ponytail.Position==old.ponytail.Position,"Ribbon V9 exact tie-local attachment");
        CutNeed(old.tailLocks is {Length:5}&&fresh.tailLocks is {Length:5}&&old.ponytail.GetChildCount()==5&&fresh.ponytail.GetChildCount()==5,"Ribbon V9 five existing tail owners");
        CutNeed(old.bowEnds!=null&&fresh.bowEnds!=null&&old.bowEnds.GetParent()==old.head&&fresh.bowEnds.GetParent()==fresh.head&&old.bowEnds.Position==fresh.bowEnds.Position&&fresh.bowEnds.GetChildCount()==2,"Ribbon V9 original bow parent/children");
        for(int j=0;j<5;j++){
            var a=old.tailLocks![j];var b=fresh.tailLocks![j];int i=j-2;
            CutNeed(a.GetParent()==old.ponytail&&b.GetParent()==fresh.ponytail&&a.Position==b.Position&&a.Rotation.IsEqualApprox(b.Rotation),"Ribbon V9 exact original tail owner/rotation");
            CutNeed(b.Skin==null&&a.Skin==null&&b.GetBlendShapeCount()==0&&a.GetBlendShapeCount()==0,"Ribbon V9 local tails retain old unskinned owner");
            CutNeed(RibbonV9Paint(b)&&!RibbonV9Paint(a),"Ribbon V9 actual tail paint only");
            CutNeed(((ShaderMaterial)a.MaterialOverride).GetShaderParameter("pigment").AsColor()==((ShaderMaterial)b.MaterialOverride).GetShaderParameter("pigment").AsColor(),"Ribbon V9 exact dye");
            using var d=b.Mesh.SurfaceGetArrays(0);var p=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();var uv=d[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var offset=i switch{-2=>.142f,-1=>-.053f,1=>.067f,2=>.106f,_=>0};float length=.129f+.595f*(1-.056f*i*i);
            CutNeed(p.Any(v=>v.DistanceTo(new(0,.073f,.023f))<.0003f)&&p.Any(v=>v.DistanceTo(new(.058f,-length,.29f+offset))<.0003f),"Ribbon V9 exact same root and tip");
            CutNeed(uv.Length==p.Length&&uv.All(v=>v.IsFinite()&&v.X>=0&&v.X<=1&&v.Y>=0&&v.Y<=1)&&uv.Any(v=>v.Y<.001f)&&uv.Any(v=>v.Y>.999f),"Ribbon V9 tail UV");
            CutSurface(b.Mesh,"Ribbon V9 closed tail");
        }
        // Every unchanged visible surface, including band, knot, gathered
        // cap root, bow cloth and all body/face/weapon meshes, remains exact.
        var before=CutMeshes(old);var after=CutMeshes(fresh);
        CutNeed(before.Length==after.Length,"Ribbon V9 same draw owners");
        int newVisible=0;
        for(int j=0;j<after.Length;j++){
            var a=before[j];var b=after[j];
            if(!b.IsVisibleInTree()||b.Layers==0||b.Mesh==null||b.Mesh is ImmediateMesh)continue;
            if(RibbonV9Paint(b)){
                newVisible++;
                CutNeed(!RibbonV9Paint(a)&&((ShaderMaterial)a.MaterialOverride).GetShaderParameter("pigment").AsColor()==((ShaderMaterial)b.MaterialOverride).GetShaderParameter("pigment").AsColor(),"Ribbon V9 exact original paint/dye owner");
            }
            else CutNeed(a.Mesh!=null&&CutPoints(a.Mesh).SequenceEqual(CutPoints(b.Mesh)),"Ribbon V9 original non-study visible mesh unchanged");
        }
        CutNeed(newVisible==8,"Ribbon V9 exactly eight existing replacement owners (three cap/nape + five tails)");
        for(int j=0;j<2;j++){
            var a=old.bowEnds.GetChild<MeshInstance3D>(j);var b=fresh.bowEnds.GetChild<MeshInstance3D>(j);
            CutNeed(CutPoints(a.Mesh).SequenceEqual(CutPoints(b.Mesh))&&!RibbonV9Paint(b),"Ribbon V9 original cloth ribbons exact");
            CutSame(a.Transform,b.Transform,"Ribbon V9 original cloth ribbon transform");
        }
    }
    static void RibbonV9Pose(Actor old,Actor fresh)
    {
        CutNeed(old.bones.GetBoneCount()==fresh.bones.GetBoneCount()&&old.bones.GetBoneCount()>=50,"Ribbon V9 skeleton parity");
        old.SwordStyle=fresh.SwordStyle=0;
        for(int phase=0;phase<4;phase++){
            if(phase==1){old.BeginStrike(3);fresh.BeginStrike(3);}
            if(phase==2){old.CancelStrike();fresh.CancelStrike();old.InAir=fresh.InAir=true;old.VerticalSpeed=fresh.VerticalSpeed=2;old.BeginStrike(2,true);fresh.BeginStrike(2,true);}
            if(phase==3){old.CancelStrike();fresh.CancelStrike();old.InAir=fresh.InAir=false;old.VerticalSpeed=fresh.VerticalSpeed=-2;}
            for(int i=0;i<24;i++){
                float t=phase+i/60f;
                old.LocalMotion=fresh.LocalMotion=phase==0?new(1,0,-2):phase==3?new(-2,0,1):Vector3.Zero;
                old.Pose(t,1/60f,phase is 0 or 3);fresh.Pose(t,1/60f,phase is 0 or 3);
                CutSame(old.Rig.WeaponSocket.GlobalTransform,fresh.Rig.WeaponSocket.GlobalTransform,"Ribbon V9 weapon");
                CutSame(old.head.GlobalTransform,fresh.head.GlobalTransform,"Ribbon V9 head anchor");
                CutSame(old.ponytail!.GlobalTransform,fresh.ponytail!.GlobalTransform,"Ribbon V9 live tie root");
                CutSame(old.bowEnds!.GlobalTransform,fresh.bowEnds!.GlobalTransform,"Ribbon V9 live bow ends");
                for(int j=0;j<5;j++){
                    CutSame(old.tailLocks![j].GlobalTransform,fresh.tailLocks![j].GlobalTransform,"Ribbon V9 live delayed tail "+j);
                    var p=new Vector3(0,.073f,.023f);CutNeed(old.tailLocks[j].ToGlobal(p).DistanceTo(fresh.tailLocks[j].ToGlobal(p))<.0002f,"Ribbon V9 live tie-local root");
                }
                for(int j=0;j<2;j++)CutSame(old.bowEnds.GetChild<Node3D>(j).GlobalTransform,fresh.bowEnds.GetChild<Node3D>(j).GlobalTransform,"Ribbon V9 live cloth ribbon "+j);
                for(int j=0;j<old.bones.GetBoneCount();j++)CutSame(old.bones.GetBoneGlobalPose(j),fresh.bones.GetBoneGlobalPose(j),"Ribbon V9 live bone "+j);
            }
        }
    }
    internal static async Task CheckHeroHairRibbonV9(Node3D scene)
    {
        bool v4=HeroCutV4Enabled,v5=HeroCutV5Enabled,v6=HeroHairV6Enabled,v7=HeroHairFrostV7Enabled,v8=HeroHairDistanceV8Enabled,v9=HeroHairRibbonV9Enabled,
            atelier=HeroAtelier2Enabled,portrait=HeroPortraitV3Enabled,academy=AcademyTailorV2Enabled,manga=MangaEyeArtEnabled,uniform=HeroUniformSculptEnabled;
        try{
            HeroCutV4Enabled=HeroCutV5Enabled=HeroHairV6Enabled=HeroHairFrostV7Enabled=HeroHairDistanceV8Enabled=true;
            HeroAtelier2Enabled=HeroPortraitV3Enabled=AcademyTailorV2Enabled=false;
            MangaEyeArtEnabled=HeroUniformSculptEnabled=true;
            CutNeed(LoadRibbonV9("res://models/missing-ribbon-v9-fixture.glb")==null&&HeroHairRibbonV9Meshes.Value is {Count:8},"Ribbon V9 atomic 8 loaded layers/missing fallback");
            foreach(bool female in new[]{false,true})foreach(int build in new[]{Look.Lean,Look.Athletic,Look.Broad})foreach(int outfit in new[]{7,Look.Academy}){
                var look=Look.Default(1) with{Female=female,Build=build,Outfit=outfit,Pigment=female?8:0};var packet=look.Pack();
                HeroHairRibbonV9Enabled=false;var old=new Actor(scene,1,"Ribbon baseline",look:look);
                HeroHairRibbonV9Enabled=true;var fresh=new Actor(scene,1,"Ribbon V9",look:look);
                try{
                    CutNeed(!old.HeroHairRibbonV9Active&&fresh.HeroHairRibbonV9Active&&fresh.ribbonTailV9Applied&&look.Pack().SequenceEqual(packet),"Ribbon V9 scope and packet");
                    RibbonV9Morph(fresh.crownLocks!.Mesh,"Ribbon V9 crown");RibbonV9Morph(fresh.forelock!.Mesh,"Ribbon V9 glint");RibbonV9Skin(fresh);RibbonV9Owners(old,fresh);
                    var material=(ShaderMaterial)fresh.tailLocks![0].MaterialOverride;
                    CutNeed(material.GetShaderParameter("hero_hair_distance_v8").AsBool(),"Ribbon V9 existing V8 option inherited");
                    CutNeed(FringeDepth.TryGetValue((9008,false),out var shade)&&shade==fresh.fringeReceiver!.GetShaderParameter("bang_depth").AsGodotObject()&&shade!=old.fringeReceiver!.GetShaderParameter("bang_depth").AsGodotObject(),"Ribbon V9 independent baked fringe");
                    int l=RibbonV9VisibleTris(old),r=RibbonV9VisibleTris(fresh);
                    CutNeed(r-l==5700&&r<=l*1.20f,"Ribbon V9 triangle budget");
                    if(outfit==7)RibbonV9Pose(old,fresh);
                    GD.Print($"RIBBON V9 sex={female} build={build} outfit={outfit} visible tris {l}->{r}");
                }
                finally{old.Root.QueueFree();fresh.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
            }
            foreach(int style in Enumerable.Range(0,14).Where(i=>i!=8)){
                var look=Look.Dusk with{Hair=style};HeroHairRibbonV9Enabled=false;var old=new Actor(scene,1,"Ribbon fallback old",look:look);
                HeroHairRibbonV9Enabled=true;var fresh=new Actor(scene,1,"Ribbon fallback new",look:look);
                try{
                    CutNeed(!fresh.HeroHairRibbonV9Active&&!fresh.ribbonTailV9Applied,"Ribbon V9 other styles unchanged");
                    CutNeed(CutPoints(old.crownLocks!.Mesh).SequenceEqual(CutPoints(fresh.crownLocks!.Mesh))&&CutPoints(old.forelock!.Mesh).SequenceEqual(CutPoints(fresh.forelock!.Mesh)),"Ribbon V9 untouched other crown/glint");
                    CutNeed(CutPoints(old.fringe.GetNode<MeshInstance3D>("Nape").Mesh).SequenceEqual(CutPoints(fresh.fringe.GetNode<MeshInstance3D>("Nape").Mesh)),"Ribbon V9 untouched other nape");
                    if(style==1){CutNeed(old.tailLocks is {Length:5}&&fresh.tailLocks is {Length:5},"Ribbon V9 high knot actual owners unchanged");for(int j=0;j<5;j++)CutNeed(CutPoints(old.tailLocks![j].Mesh).SequenceEqual(CutPoints(fresh.tailLocks![j].Mesh)),"Ribbon V9 high knot tail fallback exact");}
                }
                finally{old.Root.QueueFree();fresh.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
            }
            GD.Print("HERO RIBBON V9 PASS 12 native Ribbon body/outfit combinations, 6x96 paired actual tail/bow/rig poses, 8 existing visible replacement owners, exact roots and original knot/band/bows, all 13 other cuts, V5/V6/V7/V8 precedence; triangle budget. NOT GPU pixels.");
        }
        finally{
            HeroCutV4Enabled=v4;HeroCutV5Enabled=v5;HeroHairV6Enabled=v6;HeroHairFrostV7Enabled=v7;HeroHairDistanceV8Enabled=v8;HeroHairRibbonV9Enabled=v9;
            HeroAtelier2Enabled=atelier;HeroPortraitV3Enabled=portrait;AcademyTailorV2Enabled=academy;MangaEyeArtEnabled=manga;HeroUniformSculptEnabled=uniform;
        }
    }
}
