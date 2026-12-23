using Godot;
using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace Adventure;

// Native parameter/fallback and scene identity test. Headless does not execute
// the sky shader as a real graphical framebuffer; PC screenshot A/B is separate.
public partial class InkAtmosphereCheck : Node3D
{
    static void Check(bool good,string text){if(!good)throw new InvalidOperationException(text);}
    static bool Near(float a,float b)=>Mathf.Abs(a-b)<.0002f;
    async Task Frames(int n=3)
    {
        for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
    }
    readonly record struct Lights(float SunEnergy,Color SunColor,Vector3 Rotation,float Fog,Color FogColor,
        float AmbientEnergy,Color AmbientColor,float Glow,float FogHeight,float ShadowDistance,bool FogEnabled,int Particles);
    static Lights Snapshot(WorldArt world,DirectionalLight3D sun,Godot.Environment env)=>new(
        sun.LightEnergy,sun.LightColor,sun.Rotation,env.FogDensity,env.FogLightColor,env.AmbientLightEnergy,
        env.AmbientLightColor,env.GlowIntensity,env.FogHeightDensity,sun.DirectionalShadowMaxDistance,
        env.FogEnabled,world.GetChildren().OfType<CpuParticles3D>().First().Amount);
    static ulong TextureId(ShaderMaterial sky,string key)
    {
        using var v=sky.GetShaderParameter(key);
        return v.VariantType==Variant.Type.Object?(v.AsGodotObject() as Texture2D)?.GetInstanceId()??0:0;
    }
    static ulong[] SceneNodes(WorldArt world)=>world.FindChildren("*","Node",true,false)
        .Where(n=>!n.IsQueuedForDeletion()).Select(n=>n.GetInstanceId()).OrderBy(n=>n).ToArray();

    public override async void _Ready()
    {
        try
        {
            bool defaultOff=OS.GetCmdlineUserArgs().Contains("sky-ink-off");
            for(int realm=0;realm<3;realm++)
            {
                var world=new WorldArt();AddChild(world);world.Build(realm);
                await Frames();
                var env=world.GetChildren().OfType<WorldEnvironment>().Single().Environment!;
                var sun=world.GetChildren().OfType<DirectionalLight3D>().Single();
                var sky=(ShaderMaterial)env.Sky!.SkyMaterial!;
                var shader=sky.Shader;
                var code=shader.Code;
                Check(Near(sky.GetShaderParameter("ink_atmosphere").AsSingle(),defaultOff?0:1)&&
                    code.Contains("if(ink_atmosphere > 0.0)"),"native overworld sky switch default "+realm);
                ulong sampler;
                if(realm==1)
                {
                    sampler=TextureId(sky,"valley");
                    Check(sampler!=0&&Regex.Matches(code,@"\btextureLod\(valley").Count==1&&
                        code.Contains("indigo depth")&&
                        sky.GetShaderParameter("sun_dir").AsVector3().IsEqualApprox(sun.Transform.Basis.Z),
                        "actual Society valley/sun unchanged");
                }
                else
                {
                    sampler=TextureId(sky,"hueco_vista");
                    Check(Regex.Matches(code,@"\bcloud\(").Count==14&&Regex.Matches(code,@"\btexture\(hueco_vista").Count==1&&
                        code.Contains("Karakura ink")&&code.Contains("Hueco ink")&&
                        sky.GetShaderParameter("realm").AsInt32()==realm&&sky.GetShaderParameter("town").AsBool()==(realm==0),
                        "existing procedural cloud samples and single skyline texture");
                    if(realm==2)Check(sky.GetShaderParameter("hueco_vista_enabled").AsBool()==(HuecoVista.Get().Texture!=null)&&
                        sampler==(HuecoVista.Get().Texture?.GetInstanceId()??0)&&
                        code.Contains("float coverage=smoothstep(-.055,-.01,h)*(1.-smoothstep(.135,.215,h));"),
                        "actual existing Hueco asset or missing fallback changed");
                }
                var nodes=SceneNodes(world);var baseline=Snapshot(world,sun,env);
                world.SetInkAtmosphere(.37f);
                Check(Near(sky.GetShaderParameter("ink_atmosphere").AsSingle(),.37f),"live native ink strength");
                world.SetInkAtmosphere(-5);
                Check(Near(sky.GetShaderParameter("ink_atmosphere").AsSingle(),0),"native exact old style fallback");
                world.SetInkAtmosphere(float.NaN);
                Check(Near(sky.GetShaderParameter("ink_atmosphere").AsSingle(),0),"invalid strength changed fallback");
                Check(baseline==Snapshot(world,sun,env)&&SceneNodes(world).SequenceEqual(nodes)&&
                    env.Sky.SkyMaterial==sky&&sky.Shader==shader&&
                    TextureId(sky,realm==1?"valley":"hueco_vista")==sampler,
                    "art-only fallback changed geometry, light, particles or native sampler");
                world.SetInkAtmosphere(5);
                Check(Near(sky.GetShaderParameter("ink_atmosphere").AsSingle(),1)&&
                    baseline==Snapshot(world,sun,env)&&SceneNodes(world).SequenceEqual(nodes),
                    "restore added scene nodes or changed native world lighting");

                if(realm==0)
                {
                    // Real town light update for a normal day, exact rain,
                    // sunset, midnight and morning. Compare two actual days
                    // in enabled and fallback modes, not a test-set shader.
                    foreach(float seconds in new[]{0f,168f,240f,600f,960f})
                    {
                        world.SetInkAtmosphere(1);
                        world.TickTown(seconds,new Vector3(0,0,8),false);
                        var first=Snapshot(world,sun,env);
                        var phase=TownPlan.Sky(seconds);
                        float morning=Mathf.SmoothStep(4,6,TownPlan.Hour(seconds))*(1-Mathf.SmoothStep(8,13,TownPlan.Hour(seconds)));
                        Check(Near(sky.GetShaderParameter("evening").AsSingle(),phase.Dusk)&&
                            Near(sky.GetShaderParameter("night").AsSingle(),phase.Night)&&
                            Near(sky.GetShaderParameter("rain").AsSingle(),phase.Rain)&&
                            Near(sky.GetShaderParameter("morning").AsSingle(),morning)&&
                            Near(sun.LightEnergy,(1.64f-phase.Dusk*.45f)*(1-.76f*phase.Night)*(1-.65f*phase.Rain)),
                            "actual existing town weather/day lighting clock changed");
                        world.SetInkAtmosphere(0);
                        world.TickTown(seconds+1440,new Vector3(0,0,8),false);
                        Check(first==Snapshot(world,sun,env)&&Near(sky.GetShaderParameter("ink_atmosphere").AsSingle(),0)&&
                            Near(sky.GetShaderParameter("night").AsSingle(),phase.Night)&&
                            Near(sky.GetShaderParameter("rain").AsSingle(),phase.Rain)&&
                            Near(sky.GetShaderParameter("evening").AsSingle(),phase.Dusk)&&
                            Near(sky.GetShaderParameter("morning").AsSingle(),morning),
                            "fallback altered actual town clock lighting");
                        GD.Print($"INK SKY KARA phase hour={TownPlan.Hour(seconds):F1} dusk={phase.Dusk:F2} night={phase.Night:F2} rain={phase.Rain:F2} lights equal");
                    }
                }
                else
                {
                    world.TickSpiritRealm(new Vector3(0,0,8));
                    Check(Near(sky.GetShaderParameter("ink_atmosphere").AsSingle(),1)&&
                        Snapshot(world,sun,env)==baseline,"static spirit realm lighting or style lost during real ticks");
                }
                GD.Print($"INK SKY realm={realm} native shader and sampler retained, on/off scene+light identity unchanged");
                world.QueueFree();await Frames(4);
            }

            var duel=new WorldArt();AddChild(duel);duel.Build(0,true);await Frames(2);
            var duelSky=(ShaderMaterial)duel.GetChildren().OfType<WorldEnvironment>().Single().Environment!.Sky!.SkyMaterial!;
            Check(Near(duelSky.GetShaderParameter("ink_atmosphere").AsSingle(),0),"duel must retain original sky");
            duel.QueueFree();
            GD.Print("INK ATMOSPHERE COMPLETE: all 3 actual worlds, 5 actual town times, native fallback and sky sampler, no scene/light change; duel original");
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
