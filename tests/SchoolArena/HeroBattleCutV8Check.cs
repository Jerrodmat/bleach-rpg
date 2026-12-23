using Godot;
namespace Adventure;

// Actual native geometry and CPU reconstructed skin pose. Does not
// claim GPU cloth deformation, game viewport or screenshot assessment.
public partial class HeroBattleCutV8Check:Node3D
{
    public override async void _Ready(){
        try{await Actor.CheckHeroBattleCutV8(this);GetTree().Quit();}
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
internal sealed partial class Actor
{
    static (Vector3[] Points,int[] Faces) BattlePosed(Actor actor,MeshInstance3D mesh)
    {
        using var d=mesh.Mesh.SurfaceGetArrays(0);
        var p=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var w=d[(int)Mesh.ArrayType.Weights].AsFloat32Array();var ids=d[(int)Mesh.ArrayType.Bones].AsInt32Array();
        var ix=d[(int)Mesh.ArrayType.Index].AsInt32Array();
        var skin=mesh.Skin!;var bind=new Transform3D[skin.GetBindCount()];
        for(int i=0;i<bind.Length;i++){
            var name=skin.GetBindName(i);
            int b=name.ToString().Length>0?actor.bones.FindBone(name.ToString()):skin.GetBindBone(i);
            CutNeed(b>=0&&b<actor.bones.GetBoneCount(),"V8 actual skin bind");
            bind[i]=actor.bones.GetBoneGlobalPose(b)*skin.GetBindPose(i);
        }
        var world=actor.Root.GlobalTransform.AffineInverse()*mesh.GlobalTransform;
        CutNeed(w.Length==p.Length*4&&ids.Length==w.Length,"V8 actual four skin weights");
        for(int i=0;i<p.Length;i++){
            var q=Vector3.Zero;float norm=0;
            for(int k=0;k<4;k++){
                int j=i*4+k;if(w[j]<=0)continue;
                CutNeed(ids[j]>=0&&ids[j]<bind.Length,"V8 valid bind index");
                q+=(bind[ids[j]]*p[i])*w[j];norm+=w[j];
            }
            CutNeed(Mathf.Abs(norm-1)<.001f,"V8 normalized native skin");
            p[i]=world*q;
        }
        return (p,ix);
    }
    static (float Min,float Max)? BattleSpan((Vector3[] Points,int[] Faces) data,float y)
    {
        float lo=float.PositiveInfinity,hi=float.NegativeInfinity;
        void Edge(Vector3 p,Vector3 q){
            if((p.Y<y&&q.Y<y)||(p.Y>y&&q.Y>y)||Mathf.Abs(q.Y-p.Y)<.000001f)return;
            float t=(y-p.Y)/(q.Y-p.Y);
            float x=Mathf.Lerp(p.X,q.X,t);lo=Mathf.Min(lo,x);hi=Mathf.Max(hi,x);
        }
        for(int i=0;i<data.Faces.Length;i+=3){
            var a=data.Points[data.Faces[i]];var b=data.Points[data.Faces[i+1]];var c=data.Points[data.Faces[i+2]];
            Edge(a,b);Edge(b,c);Edge(c,a);
        }
        return float.IsFinite(lo)&&float.IsFinite(hi)?(lo,hi):null;
    }
    static float[] BattleGaps(Actor a)
    {
        var meshes=a.bones.GetChildren().OfType<MeshInstance3D>().Where(n=>n.Skin!=null&&n.MaterialOverride==a.hakama).ToArray();
        CutNeed(meshes.Length==2,"V8 actual two trouser skin owners");
        var left=BattlePosed(a,meshes[0]);var right=BattlePosed(a,meshes[1]);
        // Mesh insertion order is left/right, but root X is the measured
        // side of current actual CPU geometry, not a guessed bone label.
        if(left.Points.Average(v=>v.X)>right.Points.Average(v=>v.X))(left,right)=(right,left);
        return new[]{.29f,.39f,.51f,.63f,.75f}.Select(y=>{
            var lo=BattleSpan(left,y);var hi=BattleSpan(right,y);
            return lo is {} l&&hi is {} h?h.Min-l.Max:float.NaN;
        }).ToArray();
    }
    static async Task BattlePair(Node3D scene,Look look)
    {
        var packet=look.Pack();
        HeroBattleCutV8Enabled=false;var old=new Actor(scene,1,"V6 flowing hem",look:look);
        HeroBattleCutV8Enabled=true;var fresh=new Actor(scene,1,"V8 battle cut",look:look);
        try{
            CutNeed(!old.heroBattleCutV8&&fresh.heroBattleCutV8&&fresh.heroCutV4&&
                fresh.heroWardrobe6==old.heroWardrobe6&&look.Pack().SequenceEqual(packet),"V8 literal scope and original packet");
            CutNeed(CutMeshes(old).Length==CutMeshes(fresh).Length,"V8 no extra draw owners");
            float medial=0,raised=0;
            for(int i=0;i<2;i++){
                int side=2*i-1;var a=old.trouser[i]!;var b=fresh.trouser[i]!;
                var p=CutPoints(a.Mesh);var q=CutPoints(b.Mesh);
                CutNeed(p.Length==97*31&&p.Length==q.Length&&WardrobeNear(p.Take(97),q.Take(97)),"V8 exact waist seat");
                // Existing Wardrobe6 turned hem is row 27. Both real
                // exterior side edges retain their old XZ outline.
                int outer=side>0?0:48,inner=side>0?48:0;
                for(int row=9;row<=27;row++){
                    int k=row*97+outer;
                    CutNeed(Mathf.Abs(p[k].X-q[k].X)<.0001f&&Mathf.Abs(p[k].Z-q[k].Z)<.0001f,"V8 retained outer sweep");
                }
                for(int row=15;row<=27;row++){
                    int k=row*97+inner;
                    medial+=side*(q[k].X-p[k].X);
                }
                raised+=q[27*97+outer].Y-p[27*97+outer].Y;
                CutSurface(b.Mesh,"V8 actual pants");CutSkin(fresh,b,"V8 actual pants");
            }
            CutNeed(medial/26>.06f&&raised*.5f>.044f,"V8 actual substantial medial clearance and raised ankle");
            var oldSleeves=CutMeshes(old).Where(m=>m.Name.ToString()=="Sleeve").ToArray();
            var newSleeves=CutMeshes(fresh).Where(m=>m.Name.ToString()=="Sleeve").ToArray();
            CutNeed(oldSleeves.Length==2&&newSleeves.Length==2,"V8 two true sleeves");
            for(int i=0;i<2;i++){
                var a=CutPoints(oldSleeves[i].Mesh);var b=CutPoints(newSleeves[i].Mesh);
                CutNeed(a.Length==49*31&&b.Length==a.Length&&WardrobeNear(a.Take(49),b.Take(49)),"V8 exact shoulder seat");
                for(int row=0;row<=30;row++)for(int u=24;u<=48;u++){
                    int at=row*49+u;
                    CutNeed(a[at].DistanceTo(b[at])<.0001f,"V8 front-facing sleeve and wrist opening exact");
                }
                CutNeed(b[24*49+12].Y>a[24*49+12].Y+.055f,"V8 elevated rear hanging wing");
                CutSurface(newSleeves[i].Mesh,"V8 sleeve");CutSkin(fresh,newSleeves[i],"V8 sleeve");
            }
            CutNeed(old.hakama!.GetShaderParameter("pigment").AsColor()==fresh.hakama!.GetShaderParameter("pigment").AsColor()&&
                fresh.hakama.GetShaderParameter("hero_battle_cut_v8").AsBool()&&!old.hakama.GetShaderParameter("hero_battle_cut_v8").AsBool(),
                "V8 palette and separate shared GPU bridge flag");
            for(int i=0;i<2;i++){
                var oldFoot=(MeshInstance3D)old.feet[i].GetNode("WarajiSole");var newFoot=(MeshInstance3D)fresh.feet[i].GetNode("WarajiSole");
                CutNeed(CutPoints(oldFoot.Mesh).SequenceEqual(CutPoints(newFoot.Mesh)),"V8 unchanged foot and contact sole");
            }
            // Actual native neutral posed skin gaps, not merely raw local
            // arrays; leave enough lower leg space to read both floor feet.
            for(int k=0;k<75;k++){old.Pose(1+k/60f,1/60f,false);fresh.Pose(1+k/60f,1/60f,false);}
            var before=BattleGaps(old);var after=BattleGaps(fresh);
            var pairs=before.Zip(after).Where(p=>float.IsFinite(p.First)&&float.IsFinite(p.Second)).ToArray();
            var improvement=pairs.Select(p=>p.Second-p.First).ToArray();
            CutNeed(pairs.Length>=3&&improvement.Average()>.025f&&pairs.Count(p=>p.Second>.012f)>=2,
                "V8 actual posed lower leg negative space");
            // Existing travel, exact weapon/skin rig and real ground/air
            // strike animation remain authoritative.
            CutPose(old,fresh);
            GD.Print($"HERO BATTLE CUT 8 {look.Outfit} female={look.Female} build={look.Build} actual posed gap {string.Join(",",before.Select(v=>v.ToString("F3")))}->{string.Join(",",after.Select(v=>v.ToString("F3")))}");
        }finally{old.Root.QueueFree();fresh.Root.QueueFree();await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);}
    }
    internal static async Task CheckHeroBattleCutV8(Node3D scene)
    {
        bool p=HeroBattleCutV8Enabled,v4=HeroCutV4Enabled,v6=HeroWardrobe6Enabled,v5=HeroCutV5Enabled,
            atelier=HeroAtelier2Enabled,portrait=HeroPortraitV3Enabled,academy=AcademyTailorV2Enabled,
            eyes=MangaEyeArtEnabled,uniform=HeroUniformSculptEnabled;
        try{
            HeroCutV4Enabled=HeroWardrobe6Enabled=true;HeroCutV5Enabled=HeroAtelier2Enabled=HeroPortraitV3Enabled=AcademyTailorV2Enabled=false;
            MangaEyeArtEnabled=HeroUniformSculptEnabled=true;
            for(int sex=0;sex<2;sex++)foreach(int outfit in new[]{7,Look.Academy})foreach(int build in new[]{0,1,2})
                await BattlePair(scene,(sex==0?Look.Dusk:Look.Dawn)with{Outfit=outfit,Build=build});
            HeroBattleCutV8Enabled=true;
            var nonrobe=new Actor(scene,1,"V8 nonrobe",look:Look.Dusk with{Outfit=6});
            CutNeed(!nonrobe.heroBattleCutV8,"V8 nonrobe unchanged");nonrobe.Root.QueueFree();
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            foreach(int r in new[]{0,2,3,4,5}){
                var a=new Actor(scene,r,"V8 other origin",look:Look.Default(r));
                CutNeed(!a.heroBattleCutV8,"V8 excluded origin");a.Root.QueueFree();
                await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            }
            HeroCutV4Enabled=false;
            var alone=new Actor(scene,1,"V8 without V4",look:Look.Dusk);
            CutNeed(!alone.heroBattleCutV8,"V8 requires explicitly opted-in V4");alone.Root.QueueFree();
            await scene.ToSignal(scene.GetTree(),SceneTree.SignalName.ProcessFrame);
            GD.Print("HERO BATTLE CUT 8 PASS 12 native paired builds and actual posed medial spacing, 12x72 rig/weapon parity, exact outer/wrist/waist/sole seats, 7 controls");
        }finally{
            HeroBattleCutV8Enabled=p;HeroCutV4Enabled=v4;HeroWardrobe6Enabled=v6;HeroCutV5Enabled=v5;
            HeroAtelier2Enabled=atelier;HeroPortraitV3Enabled=portrait;AcademyTailorV2Enabled=academy;
            MangaEyeArtEnabled=eyes;HeroUniformSculptEnabled=uniform;
        }
    }
}
