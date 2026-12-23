using Godot;
using System.Buffers.Binary;

namespace Adventure;

/// <summary>Optional CC0 surface detail. Cached pair, never part of geometry or save state.</summary>
internal static class SocietyStoneDetailAssets
{
    internal const string ArmPath="res://art/society/stone-detail/japanese_stone_wall_arm_1k.png";
    internal const string NormalPath="res://art/society/stone-detail/japanese_stone_wall_nor_gl_1k.png";
    internal const int Resolution=1024;
    internal readonly record struct Result(Texture2D? Arm,Texture2D? Normal)
    {
        internal bool Ready=>Arm!=null && Normal!=null;
    }
    static bool attempted;
    static Result cached;

    internal static Result Get()
    {
        if(!attempted)
        {
            attempted=true;
            cached=Load(ArmPath,NormalPath);
        }
        return cached;
    }

    internal static void Apply(ShaderMaterial finish)
    {
        var pair=Get();
        Bind(finish,pair);
    }

    internal static void Bind(ShaderMaterial finish,Result pair)
    {
        finish.SetShaderParameter("stone_detail_enabled",pair.Ready);
        if(!pair.Ready)return;
        finish.SetShaderParameter("stone_detail_arm",pair.Arm!);
        finish.SetShaderParameter("stone_detail_normal",pair.Normal!);
    }

    // Explicit raw path exists for fresh source checkouts and native tests.
    // Exported PCKs may carry imported textures but not original PNG bytes.
    internal static Result Load(string armPath,string normalPath,bool preferImported=true)
    {
        var arm=LoadOne(armPath,false,preferImported);
        if(arm==null)return default;
        var normal=LoadOne(normalPath,true,preferImported);
        return normal==null?default:new(arm,normal);
    }

    static Texture2D? LoadOne(string path,bool normal,bool preferImported)
    {
        if(preferImported && ResourceLoader.Exists(path,"Texture2D"))
        {
            var imported=GD.Load<Texture2D>(path);
            if(imported!=null && imported.GetWidth()==Resolution && imported.GetHeight()==Resolution)
            {
                using var pixels=imported.GetImage();
                if(ValidPixels(pixels))
                {
                    if(pixels!.HasMipmaps())return imported;
                    var repaired=WithMipmaps(pixels,normal);
                    if(repaired!=null)return repaired;
                }
            }
        }
        if(!Godot.FileAccess.FileExists(path))return null;
        byte[] bytes=Godot.FileAccess.GetFileAsBytes(path);
        if(!PngHeaderMatches(bytes))return null;
        using var image=new Image();
        if(image.LoadPngFromBuffer(bytes)!=Error.Ok)return null;
        return WithMipmaps(image,normal);
    }

    static bool PngHeaderMatches(byte[] data)
    {
        if(data.Length<33 || data.Length>8*1024*1024)return false;
        ReadOnlySpan<byte> bytes=data;
        return bytes[..8].SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}) &&
            BinaryPrimitives.ReadUInt32BigEndian(bytes.Slice(8,4))==13 &&
            bytes.Slice(12,4).SequenceEqual("IHDR"u8) &&
            BinaryPrimitives.ReadUInt32BigEndian(bytes.Slice(16,4))==Resolution &&
            BinaryPrimitives.ReadUInt32BigEndian(bytes.Slice(20,4))==Resolution &&
            (bytes[24]==8 || bytes[24]==16) && bytes[25]==6;
    }

    static bool ValidPixels(Image? pixels)
    {
        if(pixels==null || pixels.IsEmpty() || pixels.GetWidth()!=Resolution || pixels.GetHeight()!=Resolution)
            return false;
        if(pixels.IsCompressed() && pixels.Decompress()!=Error.Ok)return false;
        return true;
    }

    static Texture2D? WithMipmaps(Image? pixels,bool normal)
    {
        if(!ValidPixels(pixels))return null;
        if(pixels!.GenerateMipmaps(normal)!=Error.Ok || !pixels.HasMipmaps())return null;
        return ImageTexture.CreateFromImage(pixels);
    }
}
