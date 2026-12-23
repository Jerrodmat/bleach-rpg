using Godot;
using Adventure;

// Disposable native Mono fixture; add to game QA stage only.
public partial class SocietyStoneDetailCheck : Node
{
    public override void _Ready()
    {
        try { Run(); GetTree().Quit(); }
        catch(Exception e) { GD.PushError(e.ToString()); GetTree().Quit(1); }
    }
    static void Need(bool ok,string label) {if(!ok)throw new Exception(label);}
    static void Inspect(Texture2D? texture,bool normal)
    {
        Need(texture!=null,"optional texture missing");
        using var pixels=texture!.GetImage();
        Need(pixels!=null && !pixels.IsEmpty(),"decoded texture missing");
        if(pixels!.IsCompressed())Need(pixels.Decompress()==Error.Ok,"decompress");
        Need(pixels.GetSize()==new Vector2I(1024,1024) && pixels.HasMipmaps() && pixels.GetMipmapCount()==10,"actual size/mips");
        Vector3 total=Vector3.Zero; int count=0;float low=1,high=0;
        for(int y=7;y<1024;y+=23)for(int x=9;x<1024;x+=19)
        {
            Color c=pixels.GetPixel(x,y); total+=new Vector3(c.R,c.G,c.B); count++;
            low=Mathf.Min(low,c.R); high=Mathf.Max(high,c.R);
        }
        var mean=total/count;
        Need(high-low>.15f,"real varying pixels");
        Need(normal?mean.X>.4f&&mean.X<.6f&&mean.Y>.4f&&mean.Y<.6f&&mean.Z>.75f:
            mean.X>.7f&&mean.Y>.65f&&mean.Y<.9f&&mean.Z<.001f,"expected noncolor channel encoding");
    }
    static void Run()
    {
        using var mat=new ShaderMaterial{Shader=GD.Load<Shader>("res://shaders/society_finish.gdshader")};
        var none=SocietyStoneDetailAssets.Load("res://missing-stone-arm.png",SocietyStoneDetailAssets.NormalPath);
        Need(!none.Ready,"missing first texture must disable pair");
        SocietyStoneDetailAssets.Bind(mat,none);
        Need(!mat.GetShaderParameter("stone_detail_enabled").AsBool(),"fallback flag");
        var half=SocietyStoneDetailAssets.Load(SocietyStoneDetailAssets.ArmPath,"res://missing-stone-normal.png");
        Need(!half.Ready,"missing normal must disable pair");
        foreach(bool preferImported in new[]{false,true})
        {
            var pair=SocietyStoneDetailAssets.Load(SocietyStoneDetailAssets.ArmPath,SocietyStoneDetailAssets.NormalPath,preferImported);
            Need(pair.Ready,"real authored texture pair");Inspect(pair.Arm,false);Inspect(pair.Normal,true);
            SocietyStoneDetailAssets.Bind(mat,pair);
            Need(mat.GetShaderParameter("stone_detail_enabled").AsBool(),"active flag");
            Need(mat.GetShaderParameter("stone_detail_arm").AsGodotObject()==pair.Arm &&
                mat.GetShaderParameter("stone_detail_normal").AsGodotObject()==pair.Normal,"actual bound resources");
        }
        var first=SocietyStoneDetailAssets.Get();var next=SocietyStoneDetailAssets.Get();
        Need(first.Ready && first.Arm==next.Arm && first.Normal==next.Normal,"cached identity");
        SocietyStoneDetailAssets.Bind(mat,none);
        Need(!mat.GetShaderParameter("stone_detail_enabled").AsBool(),"fallback after bound");
        GD.Print("PASS Society stone detail: native raw/imported 1024^2 data &10 mips, missing individual maps, mapped pair and cache identity");
    }
}
