using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    sealed record Outpost(Settlement Site, Actor Keeper, Node3D Lamps, Label3D Sign);
    readonly List<Outpost> outposts=new();
    Settlement? trackedPost;

    static Vector3 PostPosition(Settlement site)=>new(site.X,0,site.Z);

    void BuildSettlements()
    {
        trackedPost=null;
        outposts.Clear();
        ResetKilnArt();
        foreach(var site in Settlement.All)
        {
            if(site.Realm!=j.Realm)continue;
            var position=PostPosition(site);
            var front=site.Road switch { "West"=>Vector3.Forward, "East"=>Vector3.Back, _=>Vector3.Right };
            var look=site.Origin switch {
                1=>new Look(1,4,3,Pigment:0,Fabric:1,Accent:3,Female:true),
                2=>new Look(2,8,1,Pigment:7,Skin:3,Fabric:2,Accent:7,Female:true),
                3=>new Look(4,9,1,Pigment:2,Fabric:10,Accent:5,Build:Look.Lean),
                4=>new Look(7,6,3,Pigment:3,Skin:2,Fabric:1,Accent:4),
                _=>new Look(12,5,0,Pigment:11,Skin:4,Fabric:2,Accent:8,Build:Look.Broad)
            };
            var keeper=new Actor(worldActors,site.Origin,site.Keeper,look:look){Pos=position};
            keeper.Root.Rotation=Vector3.Up*Facing(front);
            keeper.Tag.VisibilityRangeEnd=12;
            keeper.Rig.WeaponSocket.Hide();
            var booth=new Node3D {Position=position,Rotation=Vector3.Up*Facing(-front)};
            worldActors.AddChild(booth);
            var sign=Actor.Label(booth,site.Name,4.15f,new Color(site.Tint));
            sign.VisibilityRangeBegin=3;
            var post=new Outpost(site,keeper,FurnishPost(booth,site),sign);
            outposts.Add(post);
            UpdatePost(post);
        }
    }

    void UpdatePost(Outpost post)
    {
        bool restored=j.Settled(post.Site.Origin);
        post.Lamps.Visible=restored;
        post.Sign.Text=(restored?"◆   ":"◇   ")+post.Site.Name;
    }

    void TickSettlements(float dt)
    {
        if(KilnRequested)RefreshKilnArt(dt);
        foreach(var post in outposts)
        {
            var keeper=post.Keeper;
            float distance=keeper.Pos.DistanceSquaredTo(body.Position);
            keeper.Root.Visible=distance<40*40;
            if(!keeper.Root.Visible)continue;
            if(distance is >.1f and <20)
                keeper.Root.Rotation=Vector3.Up*Mathf.LerpAngle(keeper.Root.Rotation.Y,
                    Facing(body.Position-keeper.Pos),1-Mathf.Exp(-dt*9));
            keeper.Pose(WorldTime,dt,false);
        }
        if(duel||practice!=null||combatUntil<=time)return;
        // Capture the exact packed recipe before use empties the one slot.
        var supply=j.PackedSupply;
        if(!j.UseSupply(life))return;
        life=Mathf.Min(MaxLife,life+supply.Heal);
        energy=Mathf.Min(100,energy+supply.Spirit);
        if(supply.Ward>0)ward=Mathf.Max(ward,supply.Ward);
        if(supply.RefreshArts)cooldown[0]=cooldown[1]=0;
        if(supply.RefreshStep)dash=0;
        Pulse(body.Position,1.2f,SpiritTone);
        audio.Play(AnimeSfxKind.KidoChime);
        SaveJourney();
        Notify(supply.Description);
    }

    Outpost? NearbyPost()
    {
        if(!duel&&practice==null)
            foreach(var post in outposts)
                if(Near(post.Keeper.Pos))return post;
        return null;
    }

    string SettlementPrompt()=>NearbyPost() is {} post?"E Speak with "+post.Site.Keeper:KilnPrompt();

    string SettlementHint()
    {
        if(trackedPost is not {} site||practice!=null)return "";
        var destination=PostPosition(site);
        string direction=Near(destination)?$"E   Speak with {site.Keeper}":BearingTo(destination);
        return $"{site.Name}   ·   {site.Road} road\n{direction}";
    }

    void OpenSettlements()
    {
        if(duel)return;
        string pack=j.Awakened ? (j.SupplyPacked?"Packed":"Empty")+"   /   "+j.PackedSupply.Description :
            "Awaken to help the residents and carry supplies.";
        var list=Menu($"Settlements   /   {j.SettlementCount} of 5",
            "Every road welcomes every origin. Help a keeper to reopen their outpost. Any open post can refill your single supply for free. Restored posts unlock their own recipes; choose one at a keeper. It activates in combat at half HP.\n\n"+
            pack+"\n\n"+string.Join("\n",Settlement.All.Select(s=>
                $"{(j.Settled(s.Origin)?"◆":"◇")}   {s.Name}   ·   {Journey.RouteName(s.Origin)}   /   {Journey.RealmLabel(s.Realm)}   ·   {s.Road}")));
        ReedDistrictLead(list);
        foreach(var post in outposts)
        {
            var site=post.Site;
            bool tracked=site==trackedPost;
            string label=tracked?"Stop tracking":"Track";
            int meters=Mathf.CeilToInt(body.Position.DistanceTo(post.Keeper.Pos));
            Button(list,$"{label}   ·   {site.Name}   /   {site.Road} road   ·   {meters} m",()=>{
                trackedPost=tracked?null:site;
                Close();
            });
        }
        OfferKilnPin(list);
        Button(list,"Back to district",OpenDistrict);
        Button(list,"Return to the field",Close);
    }

    void TalkSettlement()
    {
        if(NearbyPost() is not {} post){ReadKilnGate();return;}
        if(trackedPost==post.Site)trackedPost=null;
        ShowKeeper(post,false);
    }

    string SupplyChoiceLock()=>ContractActive||Participating||Flying||OnlineBusy?
        "Land and finish the current activity first.":TownActivityLock();

    void ShowKeeper(Outpost post,bool hint)
    {
        var site=post.Site;
        bool open=j.Settled(site.Origin);
        string note=!j.Awakened?"Come back when you’ve awakened. I could use another pair of hands.":
            open?site.After:site.Puzzle+(hint?"\n\n"+site.Hint:"");
        if(j.Awakened)note+="\n\n"+(j.SupplyPacked?"Packed":open?"Free refill":"Repair reward")+"   /   "+j.PackedSupply.Description+
            "\nOne supply activates at half HP in combat. Restored keepers offer their recipes. Choosing another replaces, never stacks, your packed item.";
        var list=Menu(site.Name+"   /   "+site.Keeper,
            Journey.RouteName(site.Origin)+" settlement   ·   "+site.Road+" road\n\n"+note);
        if(open&&site.Origin==1)OfferReedDrum(list,post);
        if(j.Awakened&&!open)
        {
            for(int i=0;i<site.Answers.Length;i++)
            {
                int answer=i;
                Button(list,site.Answers[i],()=>{
                    if(NearbyPost()!=post){Close();return;}
                    if(!j.RestorePost(site,answer)){ShowKeeper(post,true);return;}
                    UpdatePost(post);
                    Pulse(post.Keeper.Pos,2,new Color(site.Tint));
                    audio.Play(AnimeSfxKind.KidoChime);
                    Progress(site.Name+" reopened   ·   Supply packed");
                    ShowKeeper(post,false);
                });
            }
        }
        else if(open)
        {
            OfferKiln(list,post);
            if(!j.SupplyPacked)
                Button(list,"Pack a supply",()=>{
                    Close();
                    if(NearbyPost()!=post)return;
                    if(combatUntil>time){Notify("Finish combat before refilling.");return;}
                    if(j.PackSupply(site))Progress("Packed   ·   "+j.PackedSupply.Name);
                });
            foreach(int origin in Enumerable.Range(1,5))
            {
                // The original quick refill remains the native choice when
                // empty. All other choices are explicit learned alternatives.
                if(!j.SupplyRecipe(origin)||(j.SupplyPacked?j.SupplyOrigin==origin:origin==j.Route))continue;
                var recipe=FieldSupply.For(origin);
                Button(list,(j.SupplyPacked?"Replace with ":"Pack ")+recipe.Description,()=>{
                    Close();
                    if(NearbyPost()!=post)return;
                    if(SupplyChoiceLock() is {Length:>0} reason){Notify(reason);return;}
                    if(!j.ChooseSupply(site,origin))return;
                    Progress("Packed   ·   "+j.PackedSupply.Description);
                    ShowKeeper(post,false);
                });
                var option=list.GetChild<Button>(-1);
                option.Name="SupplyChoice"+origin;
                string blocked=SupplyChoiceLock();option.Disabled=blocked.Length>0;
                option.TooltipText=blocked.Length>0?blocked:"One charge · "+recipe.Description;
            }
        }
        Button(list,"Return to the field",Close);
    }
}
