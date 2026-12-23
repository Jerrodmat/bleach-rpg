namespace Adventure;

// Runtime presentation names. The two technique slots keep their existing data,
// unlocks and balance. Descriptive game-only variants are deliberately marked,
// and the unknown Kyoka Suigetsu Bankai is never presented as official lore.
internal static class SchoolSignatureTitles
{
    internal static string? Name(string? school,int id,bool bankai,bool legacy=false,bool trueTwin=false,bool demi=false,bool reforged=false)
    {
        if(id is not (11 or 12))return null;
        if(school=="Night Arc" && bankai && reforged)
            return id==11?"Reforged Getsuga (game)":"Reforged Getsuga: Surge (game)";
        if(school=="Night Arc" && !bankai && trueTwin && demi)
            return id==11?"Getsuga Tenshō":"Demi-Hollow: Cero Getsuga (game)";
        if(school=="Night Arc" && !bankai && trueTwin)
            return id==11?"Getsuga Tenshō":"Getsuga Jūjishō";
        if(school=="Spine Whip" && bankai && legacy)
            return id==11?"Hihiō: Coil (game)":"Hihiō: Serpent Sweep (game)";
        return (school,id,bankai) switch
        {
            ("Night Arc",11,false)=>"Getsuga Tensho",
            ("Night Arc",12,false)=>"Getsuga Tensho: Surge",
            ("Night Arc",11,true)=>"Black Getsuga Tensho",
            ("Night Arc",12,true)=>"Black Getsuga: Surge",
            ("Orchid Rain",11,false)=>"Senbonzakura: Petal Cloud",
            ("Orchid Rain",12,false)=>"Senbonzakura: Blade Torrent",
            ("Orchid Rain",11,true)=>"Kageyoshi: Petal Storm",
            ("Orchid Rain",12,true)=>"Kageyoshi: Blade Torrent",
            ("Winter Veil",11,false)=>"Tsugi no mai: Hakuren",
            ("Winter Veil",12,false)=>"Some no mai: Tsukishiro",
            ("Winter Veil",11,true)=>"Hakka no Togame: Frost Lance",
            ("Winter Veil",12,true)=>"Hakka no Togame: Frost Burst",
            ("Spine Whip",11,false)=>"Zabimaru: Lash",
            ("Spine Whip",12,false)=>"Zabimaru: Sweep",
            ("Spine Whip",11,true)=>"Soo Zabimaru: Fang",
            ("Spine Whip",12,true)=>"Zaga Teppo",
            ("Rime Crown",11,false)=>"Hyorinmaru: Ice Dragon",
            ("Rime Crown",12,false)=>"Hyorinmaru: Ice Wave",
            ("Rime Crown",11,true)=>"Daiguren: Ice Dragon",
            ("Rime Crown",12,true)=>"Sennen Hyoro",
            ("Viper Reed",11,false)=>"Shinso: Extend",
            ("Viper Reed",12,false)=>"Shinso: Flash Thrust",
            ("Viper Reed",11,true)=>"Kamishini no Yari: Thrust",
            ("Viper Reed",12,true)=>"Kamishini no Yari: Flash",
            ("Red Loom",11,false)=>"Chikasumi no Tate",
            ("Red Loom",12,false)=>"Nake, Benihime",
            ("Red Loom",11,true)=>"Benihime Aratame: Stitch",
            ("Red Loom",12,true)=>"Benihime Aratame: Restructure",
            ("Still Mirror",11,false)=>"Kyoka Suigetsu: Mirror Cut",
            ("Still Mirror",12,false)=>"Kyoka Suigetsu: Illusion Burst",
            ("Still Mirror",11,true)=>"Fan Bankai: Mirror Cut",
            ("Still Mirror",12,true)=>"Fan Bankai: Illusion Burst",
            ("Ember Compass",11,false)=>"Ryujin Jakka: Flame Sweep",
            ("Ember Compass",12,false)=>"Taimatsu",
            ("Ember Compass",11,true)=>"Zanka no Tachi: Heat Sweep",
            ("Ember Compass",12,true)=>"Zanka: East (game line)",
            _=>null
        };
    }
}
