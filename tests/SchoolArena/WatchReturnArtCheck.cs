using Godot;
using System.IO;
namespace Adventure;
public partial class WatchReturnArtCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/watch-return-smoke"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PrintErr("Use isolated Watch Return smoke profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        base._Ready();Callable.From(()=>{_=CheckWatchReturnArt();}).CallDeferred();
    }
}
public partial class Expedition
{
    protected async Task CheckWatchReturnArt()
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
        Button[] Buttons()=>panel?.FindChildren("*","Button",true,false).OfType<Button>()
            .Where(b=>b.IsVisibleInTree()&&!b.Disabled).ToArray()??[];
        void Click(string text)
        {
            var found=Buttons().Where(b=>b.Text==text).ToArray();
            Need(found.Length==1,"single existing letter menu choice "+text);
            found[0].EmitSignal(Godot.Button.SignalName.Pressed);
        }
        static Journey Frontier()
        {
            var j=new Journey();j.Choose(1);
            for(int i=0;i<3;i++){j.RecordUse((Discipline)i,true);j.Defeat();}
            j.Investigate();for(int i=0;i<j.Goal;i++)j.Defeat();j.Defeat(true);j.Travel(1);j.Investigate();
            Need(j.Realm==1&&j.TrailAvailable&&!j.NeedsClue&&j.RealmVisitStep(1)==0,"original valid Seireitei frontier");
            return j;
        }
        async Task<string> Enter(Journey j,string name)
        {
            var look=Wardrobe.Starter(1);look.Name=name;
            var slot=characters.Create(j,look)??throw new Exception("isolated character creation");
            EnterJourney(slot,j,look);await Wait(9);Close();return slot;
        }
        async Task Place(RealmVisit visit)
        {
            // Only navigation staged. Choose a real clear sidewalk beside
            // the existing solid letter post; do not teleport onto it.
            var approach=visit.Point+Vector3.Back*5.2f;
            world.Stream(approach,Vector3.Zero);body.Position=approach;body.Velocity=Vector3.Zero;
            body.ResetPhysicsInterpolation();await Wait(5);
            foreach(var d in new[]{Vector3.Back,Vector3.Right,Vector3.Left,Vector3.Forward,
                Vector3.Back+Vector3.Right,Vector3.Back+Vector3.Left})
            {
                var dir=d.Normalized();var from=visit.Point+dir*5.2f;var to=visit.Point+dir*2.25f;
                var side=dir.Cross(Vector3.Up)*.42f;
                if(!ClearTownPath(from,to)||!ClearTownPath(from+side,to+side)||!ClearTownPath(from-side,to-side))continue;
                body.Position=to;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                await Wait(7);
                if(Near(visit.Point)&&body.IsOnFloor()){GD.Print("NAVIGATION-ONLY letter site "+visit.Name+" "+body.Position);return;}
            }
            throw new Exception("old legal grounded E radius "+visit.Name);
        }
        async Task Visit(int i)
        {
            var v=RealmVisits.For(1)[i];await Place(v);
            Need(NearVisit()==i&&j.RealmVisitStep(1)==i,"actual next letter stop "+i);
            Tap(Key.E);await Wait(3);Click(v.Action);await Wait(3);
            Need(panel!=null&&j.RealmVisitStep(1)==i+1,"actual accepted letter stop "+i);
        }
        StaticBody3D Gate()=>world.GetNode<StaticBody3D>("Block_0_-1");
        static Vector3 G(float x,float y,float z)=>new(x,y,-189+z);
        (bool Hit,Vector3 At,Vector3 Normal) Ray(Vector3 a,Vector3 b)
        {
            using var q=PhysicsRayQueryParameters3D.Create(a,b,1);
            using var h=GetWorld3D().DirectSpaceState.IntersectRay(q);
            return h.Count==0?default:(true,h["position"].AsVector3(),h["normal"].AsVector3());
        }
        (bool Hit,Vector3 At,Vector3 Normal)[] Rays()
        {
            var result=new List<(bool,Vector3,Vector3)>();
            foreach(float z in new[]{-14,-7,0,7,14})result.Add(Ray(G(0,10,z),G(0,-4,z)));
            foreach(float y in new[]{1.2f,8,17,20,33})result.Add(Ray(G(0,y,14),G(0,y,-14)));
            foreach(float x in new[]{-14.45f,14.45f,-34,34})result.Add(Ray(G(x,8,14),G(x,8,-14)));
            foreach(float x in new[]{-14.45f,14.45f})result.Add(Ray(G(x,29,14),G(x,29,-14)));
            foreach(float x in new[]{-14.45f,14.45f})result.Add(Ray(new(x,1.14f,-177),new(x,1.14f,-182)));
            result.Add(Ray(new(4,1.29f,-184),new(8,1.29f,-184)));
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
                Need((c!=null)==blocked&&(blocked||cap.GlobalPosition.DistanceTo(p+d)<.008f),"actual old north gate path "+cap.GlobalPosition);
                result.Add(cap.GlobalPosition);
            }
            foreach(float y in new[]{.11f,8,15})Move(G(0,y,14),Vector3.Forward*28,false);
            Move(G(0,17.2f,14),Vector3.Forward*28,true);
            cap.QueueFree();await Wait(2);return result.ToArray();
        }
        string[] Shapes()=>Gate().GetChildren().OfType<CollisionShape3D>()
            .Select(n=>$"{n.Transform}:{n.Shape?.GetClass()}:{(n.Shape is BoxShape3D b?b.Size:Vector3.Zero)}:{n.Disabled}").ToArray();
        (ulong,string,Transform3D)[] Owners()=>Gate().GetChildren().OfType<Node3D>()
            .Where(n=>n is MeshInstance3D||n is MultiMeshInstance3D||n is OmniLight3D)
            .Select(n=>(n.GetInstanceId(),n.GetClass().ToString(),n.Transform)).ToArray();
        bool SameRays((bool Hit,Vector3 At,Vector3 Normal)[] a,(bool Hit,Vector3 At,Vector3 Normal)[] b)=>
            a.Length==b.Length&&a.Zip(b).All(p=>p.First.Hit==p.Second.Hit&&(!p.First.Hit||
                p.First.At.DistanceTo(p.Second.At)<.003f&&p.First.Normal.DistanceTo(p.Second.Normal)<.003f));
        static Vector3 Power(WatchReturnArt art)=>((ShaderMaterial)art.GetNode<MeshInstance3D>("ThreeWatchWicks").MaterialOverride!)
            .GetShaderParameter("flare_power").AsVector3();
        async Task Drain()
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
            bool artEnabled=WatchReturnArt.Enabled;var state=Frontier();
            string slot=await Enter(state,"Watch lamps QA");
            int coins=j.Coins;var main=(j.Cleared,j.StoryChapter,j.Kills);
            var north=RealmVisits.For(1)[2];
            await Place(north);Tap(Key.E);await Wait(3);
            Need(panel!=null&&Buttons().All(b=>b.Text!=north.Action)&&j.RealmVisitStep(1)==0,"actual premature gate letter withheld");
            Click("Leave");await Wait(3);
            await Visit(0);Click("Return");await Wait(3);
            await Visit(1);Click("Return");await Wait(3);
            await Place(north);
            var lamp=visitMarkers[2].WatchReturn;
            Need(artEnabled?lamp!=null&&!lamp.IsVisibleInTree()&&!lamp.Pending&&!lamp.Active:lamp==null,
                "unearned third marker never displays new lamp art");
            var shapes=Shapes();var owners=Owners();var rays=Rays();var paths=await Routes();
            Need(rays.Length==19&&rays.Take(5).All(r=>r.Hit)&&!rays[5].Hit&&!rays[6].Hit&&!rays[7].Hit&&
                rays[8].Hit&&!rays[9].Hit&&rays.Skip(10).All(r=>r.Hit),"actual ground/flight lintel/side wall and three real lamp posts");
            // Existing actual two gate lamp solid support collars, plus old
            // third visit post. No authored prop or physical body added.
            foreach(int side in new[]{-1,1})
                Need(Gate().GetChildren().OfType<CollisionShape3D>().Any(c=>c.Position.IsEqualApprox(new Vector3(side*14.45f,1.14f,-180))&&
                    c.Shape is BoxShape3D box&&box.Size.IsEqualApprox(new Vector3(.5f,2.28f,.5f))),"original real side lamp solid");
            var post=visitMarkers[2].Root.GetChildren().OfType<StaticBody3D>().Single();
            Need(post.GetChildren().OfType<CollisionShape3D>().Single().Shape is CylinderShape3D cylinder&&cylinder.Radius==.7f&&
                Mathf.Abs(cylinder.Height-1.92f)<.001f,"original real offering post");
            ArrayMesh? mesh=null;
            if(artEnabled)
            {
                var model=lamp!.GetNode<MeshInstance3D>("ThreeWatchWicks");
                mesh=(ArrayMesh)model.Mesh!;
                using var data=mesh.SurfaceGetArrays(0);
                var vertices=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();var tags=data[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
                Need(mesh.GetSurfaceCount()==1&&vertices.Length==810&&tags.Length==810&&
                    lamp.FindChildren("*","CollisionObject3D",true,false).Count==0&&lamp.FindChildren("*","Light3D",true,false).Count==0&&
                    model.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off,"actual single 270-triangle glint surface, no fixture lights/colliders");
                Vector3[] wicks=[new(6,1.29f,-184),new(14.45f,2.34f,-180),new(-14.45f,2.34f,-180)];
                for(int id=0;id<3;id++)
                {
                    Need((lamp.GlobalPosition+WatchReturnArt.Wick(id)).DistanceTo(wicks[id])<.002f,"actual old lamp anchor "+id);
                    var top=WatchReturnArt.Top(id);
                    var group=vertices.Where((v,i)=>tags[i].X==id).ToArray();
                    Need(group.Length==270&&group.All(v=>new Vector2(v.X-top.X,v.Z-top.Z).Length()<.30f)&&
                        group.Min(v=>v.Y)>=top.Y&&group.Max(v=>v.Y)>top.Y+.50f&&
                        model.CustomAabb.HasPoint(top+Vector3.Up*3)&&model.CustomAabb.HasPoint(top+Vector3.Right),
                        "actual bounded real authored lamp layer "+id);
                }
            }
            await Visit(2);
            Need(j.TrailComplete&&j.BossReady&&j.Coins==coins+15&&main==(j.Cleared,j.StoryChapter,j.Kills)&&
                visitMarkers[2].Restored.Visible,"actual final letter credits one original reward and frontier guardian");
            await Wait(10);
            if(artEnabled)
            {
                Need(lamp!.Pending&&!lamp.Active&&lamp.IsVisibleInTree()&&Power(lamp)==Vector3.Zero,
                    "only subdued earned glints while actual result menu open, transient deferred");
                Click("Return");await Until(()=>lamp.Active&&lamp.Age>.29f,80,"real field Return begins lamp sequence");
                var first=Power(lamp);Need(first.X>.98f&&first.Y==0&&first.Z==0,"first actual offering flare");
                await Until(()=>lamp.Age>.74f,60,"next actual north gate flare");
                var second=Power(lamp);Need(second.X>0&&second.Y>.98f&&second.Z==0,"second actual east lamp flare");
                await Until(()=>lamp.Age>1.20f,60,"third actual north gate flare");
                var third=Power(lamp);Need(third.X<.04f&&third.Y>0&&third.Z>.98f,"third actual west lamp flare");
                Need(SameRays(rays,Rays())&&paths.Zip(await Routes()).All(p=>p.First.DistanceTo(p.Second)<.003f)&&
                    shapes.SequenceEqual(Shapes())&&owners.SequenceEqual(Owners()),"actual gate/traveler/flight geometry unchanged during earned flare");
                await Until(()=>!lamp.Active,160,"actual finite 2.55s event ends");
                Need(!lamp.Pending&&lamp.IsVisibleInTree()&&Power(lamp)==Vector3.Zero,"settled earned glints remain, no transient");
            }
            else
            {
                Click("Return");await Wait(8);
                Need(SameRays(rays,Rays())&&paths.Zip(await Routes()).All(p=>p.First.DistanceTo(p.Second)<.003f)&&
                    shapes.SequenceEqual(Shapes())&&owners.SequenceEqual(Owners()),"actual classic gate paths unchanged");
            }
            await Place(north);Need(j.AdvanceVisit(1,2)==""&&j.Coins==coins+15,"old replay rejected");
            Tap(Key.E);await Wait(3);Close();await Wait(8);
            if(artEnabled)Need(!lamp!.Pending&&!lamp.Active&&Power(lamp)==Vector3.Zero,"actual recall cannot rearm lamp event");
            var saved=characters.List(()=>Wardrobe.Starter(1)).Single(s=>s.Path==slot&&!s.Legacy);
            Need(saved.Journey.RealmVisitStep(1)==3&&saved.Journey.Coins==coins+15,"isolated earned actual disk receipt");
            EnterJourney(saved.Path,saved.Journey,saved.Wardrobe);await Wait(8);Close();
            await Place(north);
            var restored=visitMarkers[2].WatchReturn;
            Need(j.RealmVisitStep(1)==3&&j.Coins==coins+15&&visitMarkers[2].Restored.Visible&&
                (!artEnabled||restored!=null&&!restored.Pending&&!restored.Active&&restored.IsVisibleInTree()&&
                 Power(restored)==Vector3.Zero&&restored.GetNode<MeshInstance3D>("ThreeWatchWicks").Mesh==mesh),
                "actual disk reload only existing earned glints and shared mesh, no replay");
            if(artEnabled)
            {
                var second=Frontier();Need(second.AdvanceVisit(1,0)!=""&&second.AdvanceVisit(1,1)!="","valid existing prior letter receipts");
                await Enter(second,"Watch lamps cancel QA");await Visit(2);
                var interrupted=visitMarkers[2].WatchReturn!;Click("Return");
                await Until(()=>interrupted.Active&&interrupted.Age>.27f,80,"actual second accepted letter event");
                OpenTownMap();await Wait(8);
                Need(!interrupted.Pending&&!interrupted.Active&&Power(interrupted)==Vector3.Zero&&interrupted.IsVisibleInTree(),
                    "real pause cancels transient and keeps only earned glints");
                Close();await Wait(8);Need(!interrupted.Active&&Power(interrupted)==Vector3.Zero,"resume cannot replay");
            }
            GD.Print($"PASS WATCH RETURN {(artEnabled?"CANDIDATE":"CLASSIC")} actual premature guard and three accepted original letters, same +15 reward/guardian, 19 real physics rays/4 capsules, exact north gate body/lamp and post ownership, earned deferred sequential three-wick glints/cancel/reload. Native shader payload only, not raster proof.");
            await Drain();GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());await Drain();GetTree().Quit(1);}
    }
}
