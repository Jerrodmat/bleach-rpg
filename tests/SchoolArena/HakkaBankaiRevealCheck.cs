// Actual Bankai V and material lifecycle with an isolated native profile.
using Godot;
using System.IO;
namespace Adventure;

public partial class HakkaBankaiRevealCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/hakka-bankai-reveal-test"));
        if(DisplayServer.GetName()!="headless" ||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {
            GD.PushError("Use isolated headless Hakka Bankai reveal profile.");
            GetTree().Quit(1);SetPhysicsProcess(false);return;
        }
        SetPhysicsProcess(false);
        Callable.From(() => { _ = CheckHakkaBankaiReveal(); }).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    readonly record struct HakkaPalette(ShaderMaterial Mat,Color Pigment,Variant Piping,Variant Academy,int Kind);
    protected async Task CheckHakkaBankaiReveal()
    {
        bool previous=ReleaseRegalia.HakkaRevealArtEnabled;
        void Need(bool pass,string label){if(!pass)throw new Exception(label);}
        async Task Frames(int n=2){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        async Task Wait(float sec)=>await ToSignal(GetTree().CreateTimer(sec),SceneTreeTimer.SignalName.Timeout);
        MeshInstance3D[] WorldFx()=>worldActors.GetChildren().OfType<MeshInstance3D>()
            .Where(m=>m.Name.ToString().StartsWith("ZanHakkaBankaiRevealFx",StringComparison.Ordinal)).ToArray();
        HakkaPalette[] Palette(Actor a)=>a.Rig.VisualRoot.FindChildren("*","MeshInstance3D",true,false)
            .OfType<MeshInstance3D>().Where(m=>!a.Rig.WeaponSocket.IsAncestorOf(m)&&
                (a.TwinBladeSocket==null||!a.TwinBladeSocket.IsAncestorOf(m)))
            .Select(m=>m.MaterialOverride).OfType<ShaderMaterial>().Distinct()
            .Where(m=>m.Shader?.ResourcePath is "res://shaders/portrait.gdshader" or "res://shaders/portrait_society.gdshader")
            .Where(m=>m.GetShaderParameter("pigment").VariantType==Variant.Type.Color)
            .Select(m=>new HakkaPalette(m,m.GetShaderParameter("pigment").AsColor(),m.GetShaderParameter("piping"),
                m.GetShaderParameter("academy_blue"),m.GetShaderParameter("surface_kind").AsInt32()))
            .ToArray();
        void Original(HakkaPalette[] old,string label)
        {
            foreach(var entry in old)
                Need(entry.Mat.GetShaderParameter("pigment").AsColor().IsEqualApprox(entry.Pigment)&&
                    entry.Mat.GetShaderParameter("piping").Equals(entry.Piping)&&
                    entry.Mat.GetShaderParameter("academy_blue").Equals(entry.Academy),label+" original palette not restored");
        }
        void Frozen(HakkaPalette[] old)
        {
            var changed=old.Where(x=>!x.Mat.GetShaderParameter("pigment").AsColor().IsEqualApprox(x.Pigment)).ToArray();
            GD.Print($"HAKKA live wardrobe frozen materials {changed.Length}/{old.Length}, hair {changed.Count(x=>x.Kind==1)}, fabric {changed.Count(x=>x.Kind==0)}, skin {changed.Count(x=>x.Kind==2)}");
            Need(changed.Count(x=>x.Kind==0)>=5&&changed.Count(x=>x.Kind==1)>0&&changed.Count(x=>x.Kind==2)>0,
                "actual fabric, hair and skin were not all frozen");
            foreach(var x in changed){
                Color c=x.Mat.GetShaderParameter("pigment").AsColor();
                Need(x.Kind is 0 or 1 or 2&&c.B>.78f&&c.G>.72f,"unexpected frost dye or wrong material");
            }
            Need(old.Where(x=>x.Academy.VariantType==Variant.Type.Bool&&x.Academy.AsBool())
                .All(x=>!x.Mat.GetShaderParameter("academy_blue").AsBool()),
                "blue Academy cloth still visible in white Bankai");
        }
        void Geometry(MeshInstance3D mesh,Vector3 feet)
        {
            var mat=(ShaderMaterial)mesh.MaterialOverride;
            Need(mesh.GlobalPosition.DistanceTo(feet)<.001f&&mesh.Mesh!.GetSurfaceCount()==1&&
                mesh.CastShadow==GeometryInstance3D.ShadowCastingSetting.Off&&
                !mat.GetShaderParameter("moving").AsBool()&&mat.GetShaderParameter("phase").AsSingle()<.001f,
                "Bankai white-out not at real caster or wrong lifetime");
            using var data=mesh.Mesh.SurfaceGetArrays(0);
            var v=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var uv=data[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var c=data[(int)Mesh.ArrayType.Color].AsColorArray();
            Need(v.Length==1596&&uv.Length==v.Length&&c.Length==v.Length&&
                v.All(q=>float.IsFinite(q.X+q.Y+q.Z))&&uv.All(q=>q.X>=0&&q.Y<=1&&q.X<q.Y)&&
                c.All(q=>q.A<.86f),"unexpected white-out mesh budget/timing/opacity");
            float R(Vector3 q)=>new Vector2(q.X,q.Z).Length();
            var bottom=v.Where(q=>q.Y<.15f).ToArray();
            var top=v.Where(q=>q.Y>6.95f).ToArray();
            GD.Print($"HAKKA native mirrors {bottom.Length}/{top.Length}, max radii {bottom.Max(R):F2}/{top.Max(R):F2}, height {v.Max(q=>q.Y):F2}");
            Need(bottom.Length>500&&top.Length>500&&bottom.Max(R)>3.12f&&top.Max(R)>2.79f&&
                v.Max(q=>q.Y)>7.02f,"two huge suspended/ground frosted surfaces missing");
            Need(v.Count(q=>Mathf.Abs(q.Y-2.05f)<.001f&&R(q)<.82f)>30&&
                v.Count(q=>Mathf.Abs(q.Y-4.35f)<.001f&&R(q)<.82f)>30,
                "actual joined tall white pillar missing");
            Need(mesh.FindChildren("*","CollisionShape3D",true,false).Count==0,"cosmetic frost became collision");
        }

        try{
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://hakka-reveal-synthetic.json");
            File.WriteAllText(file,"""
                {"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,
                "SurveyRank":2,"Remembered":7,"BellflowerRank":3,
                "BladeQuestStarted":true,"BladeProofs":7,"BladePact":true}
                """);
            j=Journey.Load(file);j.StartTestRun();
            int index=Array.FindIndex(j.Schools,s=>s.Name=="Winter Veil");
            Need(index>=0&&j.Study(index)&&j.ReleaseUnlocked&&j.BankaiUnlocked,"seasoned Winter Veil fixture");
            wardrobe=Wardrobe.Starter(1);
            Build();await Frames(4);
            var palette=Palette(player);
            var school=j.ActiveSchool!;
            byte[] appearance=wardrobe.Forms[1].Pack();
            var spectator=new Actor(worldActors,1,"Hakka control",look:wardrobe.Forms[1]);
            var spectatorPalette=Palette(spectator);
            var before=foes.Select(f=>f.Hp).ToArray();
            var fileBefore=File.ReadAllText(file);
            body.Position=new(0,0,-10);body.Velocity=Vector3.Zero;
            Vector3 feet=body.Position;
            for(int pass=0;pass<2;pass++)
            {
                bool enabled=pass==1;
                ReleaseRegalia.HakkaRevealArtEnabled=enabled;
                release=new();EndRegalia();ResetFlow();ResetReiatsu();guard=false;ward=dodge=dash=recovery=0;
                energy=100;release.Land(true,false,false,false);ActivateRelease();
                Need(Released&&!release.Bankai&&WorldFx().Length==0,"Shikai incorrectly invoked white-out");
                player.AdvanceRelease(.4f);Original(palette,"Shikai");
                ActivateRelease();
                Need(Released&&release.Bankai&&release.Remaining==ReleaseState.Duration&&release.BankaiBonus(100)==25&&
                    energy==100&&before.SequenceEqual(foes.Select(f=>f.Hp)),"old V game rules changed");
                var fx=WorldFx();
                Need(fx.Length==(enabled?1:0),"new effect needs exactly one actual accepted V");
                if(enabled)Geometry(fx[0],feet);
                Original(palette,"before reveal threshold");
                player.AdvanceRelease(.42f);
                if(enabled)Frozen(palette);else Original(palette,"disabled A/B");
                Original(spectatorPalette,"other actor shared dye");
                Need(appearance.SequenceEqual(wardrobe.Forms[1].Pack()),"wardrobe changed");
                // Actual ordinary expiration (not simply disposing an actor)
                // must fold and restore without changing the release clock.
                TickRelease(ReleaseState.Duration+.1f);
                Need(!Released,"ordinary expiry missing");
                TickRelease(.55f);
                Original(palette,"real fold");
                TickRelease(.5f);
                Need(player.RegaliaFx==null,"old regalia lease did not retire");
                await Wait(1.05f);await Frames();
                Need(WorldFx().Length==0,"activation tail did not retire naturally");
            }
            // Real late visual replica: already transformed, no second world
            // burst; personal dye must reset immediately when cleared.
            var visual=new ReleaseVisual(1,school.Motif,school.Pattern,0,Index:index,Bankai:true);
            player.WearRelease(visual,6);
            Frozen(palette);
            Need(WorldFx().Length==0,"late replica spawned second V cinematic");
            player.ClearRelease();Original(palette,"replica clear");
            await Frames();
            Original(spectatorPalette,"control at teardown");
            Need(fileBefore==File.ReadAllText(file)&&appearance.SequenceEqual(wardrobe.Forms[1].Pack()),"visual branch mutated isolated progress or wardrobe");
            spectator.Root.QueueFree();await Frames();
            GD.Print("PASS actual Hakka V: legacy/new, no damage/timing/energy/wardrobe changes, 1596 native vertices, dual sky/floor mirror, caster-column, independently restored actor-local dyes and late-replica cleanup.");
            GetTree().Quit();
        }catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
        finally{ReleaseRegalia.HakkaRevealArtEnabled=previous;}
    }
}
