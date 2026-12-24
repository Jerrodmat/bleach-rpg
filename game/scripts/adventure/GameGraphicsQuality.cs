using Godot;
namespace Adventure;

// Optional session-local 3D viewport settings. No persistence, global project
// changes or renderer switching. A/B benchmark modes own their own settings.
internal sealed class GameGraphicsQuality
{
    internal const string Switch="--graphics-quality-menu";
    internal const string RainSwitch="--graphics-rain-budget";
    internal static bool RainRequested(IEnumerable<string> args)
    {
        var tokens=args.ToArray();
        var rain=tokens.Where(a=>a.StartsWith(RainSwitch,StringComparison.Ordinal)).ToArray();
        return rain.Length==1&&rain[0]==RainSwitch&&Requested(tokens);
    }
    // Session opt-in. No per-tick argument parsing or quality auto-tuning.
    internal static readonly bool RainBudgetEnabled=RainRequested(OS.GetCmdlineUserArgs());
    internal enum Tier { Quality,Balanced,Low }
    internal readonly record struct State(float Scale,Viewport.Scaling3DModeEnum Mode,Viewport.Msaa Msaa,int PositionalAtlas)
    {
        internal static State Read(Viewport v)=>new(v.Scaling3DScale,v.Scaling3DMode,v.Msaa3D,v.PositionalShadowAtlasSize);
        internal void Write(Viewport v)
        {
            if(v.Scaling3DMode!=Mode)v.Scaling3DMode=Mode;
            if(v.Scaling3DScale!=Scale)v.Scaling3DScale=Scale;
            if(v.Msaa3D!=Msaa)v.Msaa3D=Msaa;
            if(v.PositionalShadowAtlasSize!=PositionalAtlas)v.PositionalShadowAtlasSize=PositionalAtlas;
        }
    }
    internal static bool Requested(IEnumerable<string> args)
    {
        var tokens=args.ToArray();
        var requests=tokens.Where(a=>a.StartsWith(Switch,StringComparison.Ordinal)).ToArray();
        return requests.Length==1&&requests[0]==Switch&&
            !tokens.Any(a=>a.StartsWith("--qa-dojo-msaa",StringComparison.Ordinal)||
                a.StartsWith("--qa-release-warmup",StringComparison.Ordinal));
    }
    readonly Viewport root;
    readonly State baseline;
    internal Tier Selection {get;private set;}
    internal GameGraphicsQuality(Viewport v)
    {
        root=v;baseline=State.Read(v);
    }
    internal static State Profile(State original,Tier tier)=>tier switch{
        Tier.Balanced=>new(Mathf.Min(original.Scale,.8f),Viewport.Scaling3DModeEnum.Bilinear,
            (Viewport.Msaa)Math.Min((int)original.Msaa,(int)Viewport.Msaa.Msaa2X),Math.Min(original.PositionalAtlas,2048)),
        Tier.Low=>new(Mathf.Min(original.Scale,.65f),Viewport.Scaling3DModeEnum.Bilinear,
            Viewport.Msaa.Disabled,Math.Min(original.PositionalAtlas,1024)),
        _=>original
    };
    internal State Target(Tier tier)=>Profile(baseline,tier);
    internal State Current=>State.Read(root);
    internal void Apply(Tier tier)
    {
        if(!GodotObject.IsInstanceValid(root)||!root.IsInsideTree()||root.UseXR)return;
        Target(tier).Write(root);
        Selection=tier;
    }
    internal void ConfigureRehearsal(SubViewport room)
    {
        // Only called for the exact newly constructed, detached Mirror Lake
        // owned world, never enumerate or affect portrait/studio viewports.
        // Quality uses the room's literal original settings, not the root's.
        if(Selection==Tier.Quality||room.IsInsideTree()||room.GetParent()!=null||!room.OwnWorld3D||room.UseXR)return;
        Profile(State.Read(room),Selection).Write(room);
    }
    internal void Restore()
    {
        if(Selection==Tier.Quality)return;
        if(GodotObject.IsInstanceValid(root)&&root.IsInsideTree()&&!root.UseXR)baseline.Write(root);
        Selection=Tier.Quality;
    }
    internal static string Description(State state)
    {
        string aa=state.Msaa switch{
            Viewport.Msaa.Msaa2X=>"2× MSAA",Viewport.Msaa.Msaa4X=>"4× MSAA",Viewport.Msaa.Msaa8X=>"8× MSAA",_=>"MSAA off"
        };
        return $"{Mathf.RoundToInt(state.Scale*100)}% 3D · {aa}";
    }
}

public partial class Expedition
{
    GameGraphicsQuality? graphicsQuality;

    bool GraphicsQualityMenuAvailable()=>!inDojo&&IsInsideTree()&&GetViewport()==GetTree().Root&&
        !GetTree().Root.UseXR&&GameGraphicsQuality.Requested(OS.GetCmdlineUserArgs());

    void ApplyRainGraphicsQuality()
    {
        if(!GameGraphicsQuality.RainBudgetEnabled||graphicsQuality==null||!GodotObject.IsInstanceValid(world))return;
        world.ApplyRainParticleQuality(graphicsQuality.Selection);
    }

    void OpenGraphicsQuality()
    {
        if(!GraphicsQualityMenuAvailable())return;
        graphicsQuality??=new GameGraphicsQuality(GetTree().Root);
        var choice=graphicsQuality;
        var list=Menu("Graphics quality  /  Preview",
            "Current: "+choice.Selection+" · "+GameGraphicsQuality.Description(choice.Current)+
            "\n\nBalanced and Low reduce 3D rendering work. UI text stays full resolution. Combat, movement, camera and attack effects are unchanged."+
            (GameGraphicsQuality.RainBudgetEnabled?" Background rain also becomes lighter at lower quality; changing tiers briefly refreshes the rain.":"")+
            "\n\nChanges are for this session only and also apply when entering Mirror Lake.");
        void Option(GameGraphicsQuality.Tier tier)
        {
            var title=tier==GameGraphicsQuality.Tier.Quality?"Quality (original settings)":tier.ToString();
            var selected=choice.Selection==tier?" · Selected":"";
            Button(list,title+"   /   "+GameGraphicsQuality.Description(choice.Target(tier))+selected,
                ()=>{choice.Apply(tier);ApplyRainGraphicsQuality();OpenGraphicsQuality();});
        }
        Option(GameGraphicsQuality.Tier.Quality);
        Option(GameGraphicsQuality.Tier.Balanced);
        Option(GameGraphicsQuality.Tier.Low);
        Button(list,"Back",MainMenu);
    }
}
