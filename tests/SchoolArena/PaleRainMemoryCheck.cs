using Godot;
using System.IO;
namespace Adventure;

public partial class PaleRainMemoryCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/pale-rain-smoke"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Pale Rain smoke profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        base._Ready();Callable.From(()=>{_=CheckPaleRainMemory();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckPaleRainMemory()
    {
        static void Need(bool b,string why){if(!b)throw new Exception(why);}
        async Task Wait(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Until(Func<bool> ok,int n,string why)
        {for(int i=0;i<n&&!ok();i++)await Wait(1);Need(ok(),why);}
        static void Tap(Key key)
        {
            Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=true});
            Input.ParseInputEvent(new InputEventKey{Keycode=key,Pressed=false});
        }
        void Click(string text)
        {
            Need(panel!=null,"actual melody menu "+text);
            var buttons=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                .Where(b=>b.IsVisibleInTree()&&!b.Disabled&&b.Text==text).ToArray();
            Need(buttons.Length==1,"single existing live menu button "+text);
            buttons[0].EmitSignal(Godot.Button.SignalName.Pressed);
        }
        static Journey Frontier()
        {
            var j=new Journey();j.Choose(1);
            for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
            for(int realm=0;realm<2;realm++)
            {
                j.Investigate();for(int k=0;k<j.Goal;k++)j.Defeat();j.Defeat(true);j.Travel(realm+1);
            }
            j.Investigate();
            Need(j.Realm==2&&j.TrailAvailable&&!j.NeedsClue&&j.RealmVisitStep(2)==0,"original valid frontier state");
            return j;
        }
        async Task<string> Enter(Journey state,string name)
        {
            var look=Wardrobe.Starter(1);look.Name=name;
            var slot=characters.Create(state,look)??throw new Exception("isolated character creation");
            EnterJourney(slot,state,look);await Wait(9);Close();return slot;
        }
        async Task Place(RealmVisit visit)
        {
            // Navigation-only staging beside the actual solid .7m post;
            // E, menu selection and credited melody are real production.
            var p=visit.Point+Vector3.Back*2.25f;
            world.Stream(p,Vector3.Zero);
            body.Position=p;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
            await Wait(7);Need(Near(visit.Point)&&body.IsOnFloor(),"actual grounded legal E radius "+visit.Name);
        }
        async Task PlayVisit(int site,bool wrong)
        {
            var visit=RealmVisits.For(2)[site];await Place(visit);
            Need(NearVisit()==site&&j.RealmVisitStep(2)==site,"actual next field prompt "+site);
            Tap(Key.E);await Wait(3);
            Click(visit.Action);await Wait(3);
            if(wrong)
            {
                Click("Middle");await Wait(3);
                Need(j.RealmVisitStep(2)==site&&panel!=null,"wrong actual note cannot advance");
            }
            string[] labels=["Low","Middle","High"];
            for(int n=0;n<=site;n++){Click(labels[DuneMelody.Note(n)]);await Wait(3);}
            Need(j.RealmVisitStep(2)==site+1&&panel!=null,"actual melody completion "+site);
        }
        StaticBody3D Court()=>world.GetNode<StaticBody3D>("Block_0_-1");
        (MeshInstance3D Sky,MeshInstance3D Pool,OmniLight3D Light) Owners()
        {
            var c=Court();
            return(c.GetChildren().OfType<MeshInstance3D>().Single(m=>m.Mesh is PlaneMesh&&m.Position.IsEqualApprox(new Vector3(0,27.86f,-162))),
                c.GetChildren().OfType<MeshInstance3D>().Single(m=>m.Mesh is CylinderMesh&&m.Position.IsEqualApprox(new Vector3(0,.03f,-170))),
                c.GetChildren().OfType<OmniLight3D>().Single(l=>l.Position.IsEqualApprox(new Vector3(0,7.5f,-170))));
        }
        float Strength(MeshInstance3D m)=>((ShaderMaterial)m.MaterialOverride!).GetShaderParameter("rain_memory_strength").AsSingle();
        float Clock(MeshInstance3D m)=>((ShaderMaterial)m.MaterialOverride!).GetShaderParameter("rain_memory_clock").AsSingle();
        void Calm()
        {
            var a=Owners();
            Need(Strength(a.Sky)==0&&Strength(a.Pool)==0&&Clock(a.Sky)==0&&Clock(a.Pool)==0,"actual exact quiet canopy/pool parameter restore");
        }
        string[] Collision()=>Court().GetChildren().OfType<CollisionShape3D>()
            .Select(n=>$"{n.Transform}:{n.Shape?.GetClass()}:{(n.Shape is BoxShape3D b?b.Size:Vector3.Zero)}:{n.Disabled}").ToArray();
        (bool Hit,Vector3 At,Vector3 Normal) Ray(Vector3 a,Vector3 b)
        {
            using var q=PhysicsRayQueryParameters3D.Create(a,b,1);
            using var h=GetWorld3D().DirectSpaceState.IntersectRay(q);
            return h.Count==0?default:(true,h["position"].AsVector3(),h["normal"].AsVector3());
        }
        (bool Hit,Vector3 At,Vector3 Normal)[] Rays()
        {
            var result=new List<(bool,Vector3,Vector3)>();
            foreach(float x in new[]{0,-8f,8f})
            foreach(float z in new[]{-140f,-170f,-181f})result.Add(Ray(new(x,3,z),new(x,-3,z)));
            result.Add(Ray(new(0,33,-170),new(0,20,-170)));
            result.Add(Ray(new(0,20,-170),new(0,33,-170)));
            result.Add(Ray(new(0,8,-162.6f),new(23,8,-162.6f)));
            result.Add(Ray(new(0,8,-162.6f),new(-23,8,-162.6f)));
            return result.ToArray();
        }
        async Task<Vector3[]> Routes()
        {
            var cap=new CharacterBody3D{CollisionLayer=0,CollisionMask=1,MotionMode=CharacterBody3D.MotionModeEnum.Floating};
            cap.AddChild(new CollisionShape3D{Position=Vector3.Up*.93f,Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f}});
            AddChild(cap);await Wait(2);var result=new List<Vector3>();
            void Move(Vector3 p,Vector3 d,bool blocked)
            {
                cap.GlobalPosition=p;cap.ResetPhysicsInterpolation();using var c=cap.MoveAndCollide(d);
                Need((c!=null)==blocked&&(blocked||cap.GlobalPosition.DistanceTo(p+d)<.008f),"actual court passage "+cap.GlobalPosition);
                result.Add(cap.GlobalPosition);
            }
            foreach(float x in new[]{-8f,8f})
                Move(new(x,.11f,-136),Vector3.Forward*46,false);
            Move(new(0,16,-136),Vector3.Forward*46,false);
            Move(new(0,8,-162.6f),Vector3.Right*23,true);
            Move(new(0,20,-170),Vector3.Up*13,true);
            cap.QueueFree();await Wait(2);return result.ToArray();
        }
        bool SameRays((bool Hit,Vector3 At,Vector3 Normal)[] a,(bool Hit,Vector3 At,Vector3 Normal)[] b)=>
            a.Length==b.Length&&a.Zip(b).All(p=>p.First.Hit==p.Second.Hit&&(!p.First.Hit||
                p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f));
        async Task DrainOwnedWorld()
        {
            SetPhysicsProcess(false);
            foreach(var p in FindChildren("*","AudioStreamPlayer",true,false).OfType<AudioStreamPlayer>())
            {p.Stop();p.Stream=null;}
            foreach(var p in FindChildren("*","AudioStreamPlayer3D",true,false).OfType<AudioStreamPlayer3D>())
            {p.Stop();p.Stream=null;}
            ulong began=Time.GetTicksMsec();int frames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);frames++;}
            while(frames<4||Time.GetTicksMsec()-began<250);
            if(GodotObject.IsInstanceValid(world)){world.QueueFree();await Wait(6);}
        }
        try
        {
            bool art=RainMemoryArt.Enabled;
            var state=Frontier();string slot=await Enter(state,"Pale rain memory QA");
            int coins=j.Coins;var main=(j.Cleared,j.StoryChapter,j.Kills);
            await PlayVisit(0,true);Close();await Wait(3);
            await PlayVisit(1,true);Close();await Wait(3);
            await Place(RealmVisits.For(2)[2]);Calm();
            var owners=Owners();var shapes=Collision();var rays=Rays();var paths=await Routes();
            Need(rays.Length==13&&rays.All(r=>r.Hit),"actual physical floor/column/roof rays");
            var m=visitMarkers[2].Rain;
            Need(art?m!=null&&!m.Pending&&!m.Active&&!m.Visible:
                m==null&&visitMarkers[2].Restored.GetChildren().OfType<CpuParticles3D>().Single().Amount==110,
                "actual classic versus earned new rain owner before final note");
            await PlayVisit(2,true);
            Need(j.RealmVisitStep(2)==3&&j.TrailComplete&&j.BossReady&&j.Coins==coins+15&&
                main==(j.Cleared,j.StoryChapter,j.Kills)&&visitMarkers[2].Restored.Visible,
                "original credited finale and guardian readiness, once-only existing reward");
            Calm();await Wait(10);Calm();
            if(art)
            {
                Need(m!.Pending&&!m.Active&&!m.Visible,"real result menu defers earned rain");
                var streak=m.GetNode<MeshInstance3D>("PaleRainStreaks");
                using var arrays=streak.Mesh!.SurfaceGetArrays(0);
                var verts=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var tags=arrays[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
                Need(streak.Mesh is ArrayMesh a&&a.GetSurfaceCount()==1&&verts.Length==1320&&tags.Length==1320&&
                    tags.Select(t=>t.X).Distinct().Count()==110&&verts.All(v=>new Vector2(v.X,v.Z).Length()<7.7f)&&
                    verts.Max(v=>v.Y)>.6f&&streak.CustomAabb.Size.Y==12&&m.FindChildren("*","CollisionObject3D",true,false).Count==0,
                    "actual bounded 440-triangle 110-streak surface and conservative GPU-motion cull box");
                var mat=(ShaderMaterial)streak.MaterialOverride!;
                Need(mat.Shader.Code.Contains("rain_memory_age*.99")&&!mat.Shader.Code.Contains("TIME")&&
                    owners.Sky.MaterialOverride is ShaderMaterial sky&&sky.Shader.Code.Contains("float beam=")&&
                    owners.Pool.MaterialOverride is ShaderMaterial pool&&pool.Shader.Code.Contains("float crest="),
                    "actual elapsed shader and original false-sky/pool source");
                Click("Return");await Until(()=>m.Active&&m.Age>.65f,100,"real return starts original earned rain memory");
                Need(m.Visible&&Strength(owners.Sky)>.9f&&Mathf.Abs(Strength(owners.Sky)-Strength(owners.Pool))<.0001f&&
                    Mathf.Abs(Clock(owners.Pool)-m.Age)<.0001f&&mat.GetShaderParameter("rain_memory_strength").AsSingle()>.9f,
                    "actual same-time streak and chamber/pool response");
                Need(SameRays(rays,Rays())&&paths.Zip(await Routes()).All(p=>p.First.DistanceTo(p.Second)<.003f)&&
                    shapes.SequenceEqual(Collision())&&owners==Owners(),"actual route, same owner/shape and light parity during dramatic rain");
                await Until(()=>!m.Active,200,"actual bounded rain duration retires");Calm();
                Need(!m.Pending&&!m.Visible&&mat.GetShaderParameter("rain_memory_strength").AsSingle()==0,
                    "actual one-shot fully retired after authored duration");
            }
            else
            {
                Click("Return");await Wait(12);Calm();
                Need(SameRays(rays,Rays())&&paths.Zip(await Routes()).All(p=>p.First.DistanceTo(p.Second)<.003f)&&
                    shapes.SequenceEqual(Collision())&&owners==Owners(),"actual classic route and environment owner parity");
            }
            await Place(RealmVisits.For(2)[2]);
            Need(j.AdvanceVisit(2,2)==""&&j.Coins==coins+15,"same original replay rejected");
            Tap(Key.E);await Wait(4);Close();await Wait(12);Calm();
            if(art)Need(!m!.Pending&&!m.Active,"actual recall menu cannot rearm");
            // Reload from a real earned Journey in the isolated profile.
            var saved=characters.List(()=>Wardrobe.Starter(1)).Single(s=>s.Path==slot&&!s.Legacy);
            Need(saved.Journey.RealmVisitStep(2)==3&&saved.Journey.Coins==coins+15,"actual isolated disk receipt");
            EnterJourney(saved.Path,saved.Journey,saved.Wardrobe);await Wait(8);Close();
            await Place(RealmVisits.For(2)[2]);Calm();
            var restored=visitMarkers[2].Rain;
            Need(j.RealmVisitStep(2)==3&&j.Coins==coins+15&&visitMarkers[2].Restored.Visible&&
                (!art||restored!=null&&!restored.Pending&&!restored.Active&&!restored.Visible),
                "real completed state reload never replays memory");
            if(art)
            {
                // Second independently legal prior-two-note state, actual
                // final interaction again; cancel on loss of field tick.
                var second=Frontier();Need(second.AdvanceVisit(2,0)!=""&&second.AdvanceVisit(2,1)!="","actual prior-stop receipts for cancel trial");
                await Enter(second,"Pale rain cancel QA");await PlayVisit(2,false);
                var interrupted=visitMarkers[2].Rain!;Click("Return");
                await Until(()=>interrupted.Active&&interrupted.Age>.18f,80,"actual second earned event");
                OpenTownMap();await Wait(8);
                Need(!interrupted.Pending&&!interrupted.Active&&!interrupted.Visible,"actual paused field retires active memory; never resumes");
                Calm();Close();await Wait(12);Calm();Need(!interrupted.Active,"closing later menu does not replay");
            }
            GD.Print($"PASS PALE RAIN {(art?"CANDIDATE":"CLASSIC")} actual ordered native melody including wrong notes, same +15 reward and frontier guardian, 13 physical rays/5 capsule routes, same court owner/light; earned deferred transient/cancel/reload controls. Native shader payload only; no rendered proof.");
            await DrainOwnedWorld();GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());await DrainOwnedWorld();GetTree().Quit(1);}
    }
}
