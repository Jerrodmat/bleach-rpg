using Godot;
using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Adventure;

// The creator, field actors and network peers share these stable palette indices.
public sealed record Look(int Hair=0,int Outfit=0,int Detail=0,int PressureStyle=0,
    int Pigment=0,int Skin=1,int Iris=4,int Fabric=0,int Accent=3,int Aura=6,int Mark=0,bool Female=false,int Build=0)
{
    public const int Athletic=0, Lean=1, Broad=2;
    public const int School=10, Academy=11;
    public static readonly string[] Haircuts=["Windswept","High knot","Crescent bob","Long veil","Wild crest","Frost sweep","Silk part","Razor crop","Ribbon tail","Side fringe","Twin buns","Midnight waves","Gale","Moon cascade"];
    public static readonly string[] Layers=["Wayfarer","Night mantle","High marshal","Fang armor","River haori","Ivory haori","Signal jacket","Dusk kosode","Glacier coat","Bone carapace","Karakura High","Shin’ō Academy"];
    public static readonly string[] Effects=["Waves","Lightning","Flame","Flowing orbs","Concealed"];
    public static readonly string[][] Details=[
        ["Sun pin","Chain","Headset","Orbit pendant"],["Reed","Moon","Thorn","Lotus"],["Crescent","Star","Seraph","Twin arc"],["Jackal","Crown","Oni","Mantis"],
        ["Compass","Hourglass","Sunburst","Padlock"],["Split tusk","Spire","Rake","Twin fins"]];
    public static readonly string[] Dyes=["191a28","46435d","f8f2e5","b82d40","ee8044","e8bc63","38dfcc","3476da","9958e0","ee7ca2","3d694f","98b8cc"];
    public static readonly string[] Tones=["ffe2c9","efbc98","da936c","c17956","935336","683a2d","442625","c4c4db"];
    public static readonly string[] Bone=["fffdf1","d6d5cb","cab286","9f8b83","8896ac","62516a","373348","b3d5d9"];
    public static readonly string[] Marks=["Clear","Brow scar","Twin strokes","Star seal","Tear lines"];
    public Color HairColor=>new(Dyes[Pigment]);
    public Color SkinColor=>new(Tones[Skin]);
    public Color EyeColor=>new(Dyes[Iris]);
    public static readonly string[] SchoolDyes=Dyes.Select((hex,i)=>i==1?"9297a5":hex).ToArray();
    public Color ClothColor=>new((Outfit==School?SchoolDyes:Dyes)[Fabric]);
    public Color TrimColor=>new(Dyes[Accent]);
    public Color AuraColor=>new(Dyes[Aura]);
    public static Look Dusk=>new(12,7,3,3,0,1,5,0,2,6,1);
    public static Look Dawn=>new(13,7,1,0,2,0,7,0,3,7,0,true);
    public static (string Name,Look Style) Portrait(int form,bool female)=>(form,female) switch{
        (0,false)=>("Ash",new(7,6,3,3,0,2,5,0,3,5)),
        (0,true)=>("Tide",new(2,6,0,0,1,1,6,0,6,6,0,true)),
        (1,false)=>("Dusk",Dusk),
        (1,true)=>("Dawn",Dawn),
        (2,false)=>("Cobalt",new(5,8,1,1,1,1,7,2,7,7)),
        (2,true)=>("Opal",new(11,8,3,1,11,0,7,2,7,11,0,true)),
        (3,false)=>("Flint",new(4,9,3,2,2,0,3,0,3,3)),
        (4,false)=>("Atlas",new(12,6,0,1,1,3,5,1,4,5,2)),
        (4,true)=>("Nova",new(10,0,2,0,3,4,4,0,5,4,3,true)),
        (5,false)=>("Flintglass",new(5,8,1,3,2,2,8,2,0,8,4)),
        (5,true)=>("Vela",new(13,5,3,2,0,1,6,2,1,6,0,true)),
        _=>("Thorn",new(3,9,2,3,0,1,8,0,8,8,0,true))
    };
    public static Look River=>new(5,4,1,0,2,0,6,0,6,6);
    public static Look Ivory=>new(6,5,0,0,0,0,11,0,2,6);
    public static Look Default(int route)=>route switch{
        1=>new(8,7,3,0,0,1,6,0,2,6),
        2=>new(11,8,3,1,11,1,7,2,7,7),
        3=>new(4,9,3,2,2,0,3,0,3,3),
        4 or 5=>Portrait(route,false).Style,
        _=>new(7,6,3,Accent:3)
    };
    public byte[] Pack(){
        // Retain the original packet for default builds. Custom builds append
        // one optional byte so existing 11- and 12-byte appearances still load.
        byte[] appearance=[(byte)Hair,(byte)Outfit,(byte)Detail,(byte)PressureStyle,(byte)Pigment,(byte)Skin,(byte)Iris,(byte)Fabric,(byte)Accent,(byte)Aura,(byte)Mark,(byte)(Female?1:0)];
        return Build==Athletic?appearance:[..appearance,(byte)Build];
    }
    public bool Valid()=>Hair>=0 && Hair<Haircuts.Length && Outfit>=0 && Outfit<Layers.Length && Detail>=0 && Detail<Details[0].Length && PressureStyle is >=0 and <5
        && Build is Athletic or Lean or Broad && Skin is >=0 and <8 && Mark is >=0 and <5 && Array.TrueForAll(new[]{Pigment,Iris,Fabric,Accent,Aura},n=>n>=0&&n<Dyes.Length);
    public static Look Unpack(byte[] b,int route){
        // Original saves and 11-byte duel packets predate the model selector.
        if(b is {Length:11} || (b is {Length:12 or 13} && b[11]<=1)){
            var l=new Look(b[0],b[1],b[2],b[3],b[4],b[5],b[6],b[7],b[8],b[9],b[10],b.Length>=12 && b[11]==1,b.Length==13?b[12]:Athletic);
            if(l.Valid())return l;
        }
        return Default(route);
    }
}

public sealed class Wardrobe
{
    public string Name {get;set;}="Wanderer";
    public Look[] Forms {get;set;}=Enumerable.Range(0,Look.Details.Length).Select(Look.Default).ToArray();
    public Look?[] Slots {get;set;}=new Look?[3];
    public Wardrobe Draft()=>new(){Name=Name,Forms=(Look[])Forms.Clone(),Slots=(Look?[])Slots.Clone()};
    public static Wardrobe Starter(int route){
        var result=new Wardrobe();
        result.Forms[0]=Look.Default(0) with{Outfit=Look.School,Fabric=1,Accent=3,PressureStyle=4};
        result.Forms[1]=Look.Default(1) with{Outfit=Look.Academy,Fabric=2,Accent=7,PressureStyle=4};
        if(route is 2 or 4)result.SetStudent(route,result.Forms[0]);
        return result;
    }
    // Carry the student's identity into the awakened form, keeping its own gear and spirit effects.
    internal void SetStudent(int route,Look body){
        Forms[0]=body;
        Forms[route]=Forms[route] with{
            Female=body.Female,Build=body.Build,Hair=body.Hair,Pigment=body.Pigment,
            Skin=body.Skin,Iris=body.Iris,Mark=body.Mark
        };
    }
    static readonly JsonSerializerOptions Settings=new(){IgnoreReadOnlyProperties=true,WriteIndented=true};
    public static string Clean(string value){
        var s=new System.Text.StringBuilder();
        foreach(var c in value??""){
            if(s.Length==16)break;
            if(char.IsLetterOrDigit(c)||c is ' ' or '-' or '\'')s.Append(c);
        }
        return s.ToString().Trim();
    }
    public static Wardrobe? Read(string path){
        try{
            return ValidateSave(JsonSerializer.Deserialize<Wardrobe>(File.ReadAllText(path),Settings));
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){return null;}
    }
    internal static Wardrobe? ValidateSave(Wardrobe? file){
        if(file?.Forms is not {Length:4 or 6}||file.Slots is not {Length:3}||Clean(file.Name).Length==0)return null;
        file.Name=Clean(file.Name);
        // Append the two new looks in memory. Save only when the player accepts the draft.
        if(file.Forms.Length==4)file.Forms=[..file.Forms,Look.Default(4),Look.Default(5)];
        for(int i=0;i<file.Forms.Length;i++)if(file.Forms[i]?.Valid()!=true)file.Forms[i]=Look.Default(i);
        for(int i=0;i<3;i++)if(file.Slots[i]?.Valid()!=true)file.Slots[i]=null;
        return file;
    }
    public bool Write(string path){
        try{
            File.WriteAllText(path+".tmp",JsonSerializer.Serialize(this,Settings));
            File.Move(path+".tmp",path,true);return true;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){return false;}
    }
}
