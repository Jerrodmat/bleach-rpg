using Godot;
using System.Buffers.Binary;

namespace Adventure;

/// <summary>One optional original horizon matte. Never part of terrain, physics,
/// or actor state. Source launches and exported remaps share a procedural fallback.</summary>
internal static class HuecoVista
{
    internal const string AssetPath="res://art/hueco/distant-dunes.png";
    internal const int Width=1920,Height=640;
    internal enum Source { None, Imported, Raw }
    internal readonly record struct Result(Texture2D? Texture,Source LoadedFrom);
    static bool attempted;
    static Result cached;

    internal static Result Get()
    {
        if(!attempted)
        {
            attempted=true;
            cached=Load(AssetPath);
        }
        return cached;
    }

    // preferImported=false is used by a native QA fixture to exercise the
    // actual raw source route even after the editor has imported the asset.
    internal static Result Load(string path,bool preferImported=true)
    {
        if(preferImported && ResourceLoader.Exists(path,"Texture2D"))
        {
            var imported=GD.Load<Texture2D>(path);
            if(imported!=null && imported.GetWidth()==Width && imported.GetHeight()==Height)
            {
                // Godot 4.8 CompressedTexture2D.has_alpha() returns false
                // unconditionally. Validate actual decoded resource pixels
                // once, not the misleading convenience flag. This is also
                // essential for exports where the raw PNG is absent.
                using var pixels=imported.GetImage();
                if(ValidPixels(pixels))
                {
                    if(pixels!.HasMipmaps())return new(imported,Source.Imported);
                    var repaired=WithMipmaps(pixels);
                    if(repaired!=null)return new(repaired,Source.Imported);
                }
            }
        }
        if(!Godot.FileAccess.FileExists(path))return default;
        byte[] bytes=Godot.FileAccess.GetFileAsBytes(path);
        // Reject missing/wrong layout before entering the image decoder. The
        // reviewed asset is an 8-bit straight-alpha RGBA PNG, 1920x640.
        if(!PngHeaderMatches(bytes))return default;
        using var image=new Image();
        if(image.LoadPngFromBuffer(bytes)!=Error.Ok)return default;
        var texture=WithMipmaps(image);
        return texture==null?default:new(texture,Source.Raw);
    }

    static bool PngHeaderMatches(byte[] data)
    {
        if(data.Length<33 || data.Length>8*1024*1024)return false;
        ReadOnlySpan<byte> bytes=data;
        return bytes[..8].SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}) &&
            BinaryPrimitives.ReadUInt32BigEndian(bytes.Slice(8,4))==13 &&
            bytes.Slice(12,4).SequenceEqual("IHDR"u8) &&
            BinaryPrimitives.ReadUInt32BigEndian(bytes.Slice(16,4))==Width &&
            BinaryPrimitives.ReadUInt32BigEndian(bytes.Slice(20,4))==Height &&
            bytes[24]==8 && bytes[25]==6;
    }

    static bool ValidPixels(Image? pixels)
    {
        if(pixels==null || pixels.IsEmpty() || pixels.GetWidth()!=Width || pixels.GetHeight()!=Height)
            return false;
        if(pixels.IsCompressed() && pixels.Decompress()!=Error.Ok)return false;
        return pixels.DetectAlpha()!=Image.AlphaMode.None && !pixels.IsInvisible();
    }

    static Texture2D? WithMipmaps(Image? pixels)
    {
        if(!ValidPixels(pixels))return null;
        pixels!.FixAlphaEdges();
        if(pixels.GenerateMipmaps()!=Error.Ok || !pixels.HasMipmaps())return null;
        return ImageTexture.CreateFromImage(pixels);
    }
}
