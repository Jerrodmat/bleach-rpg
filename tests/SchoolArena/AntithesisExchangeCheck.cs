using Godot;
using System.IO;

namespace Adventure;

public partial class AntithesisExchangeCheck : Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/antithesis-exchange-test"));
        if(DisplayServer.GetName()!="headless"||
            !Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
                sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated Antithesis exchange test.");GetTree().Quit(1);return;}
        SetPhysicsProcess(false);
        Callable.From(()=>{_=CheckAntithesisExchange();}).CallDeferred();
    }
    public override void _UnhandledInput(InputEvent e){}
}

public partial class Expedition
{
    protected async Task CheckAntithesisExchange()
    {
        const float dt=1f/60;
        const int hp=100000;
        bool baseline=OS.GetCmdlineUserArgs().Contains("baseline");
        bool visualOld=OS.GetCmdlineUserArgs().Contains("--exchange-art-old");int visibleExchanges=0;
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        Journey Profile()
        {
            string path=ProjectSettings.GlobalizePath("user://antithesis-exchange.json");
            File.WriteAllText(path,"""
                {"Route":2,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Realm":1,
                 "Cleared":3,"SurveyRank":2,"Remembered":7}
                """);
            var state=Journey.Load(path);state.StartTestRun();
            int index=Array.FindIndex(state.Schools,s=>s.Name=="Polar Shift");
            Need(index>=0&&state.Study(index)&&state.ReleaseUnlocked&&state.VollstandigUnlocked&&
                state.EquipTalent(Talent.None)&&state.PatrolIdentity.Side==Banner.None,"Actual earned Quincy profile");
            state.Travel(2);Need(state.DiscoverRoost(4),"Actual Blood Price acquisition");
            state.Travel(1);state.ChooseCompanion(0);
            Need(state.LearnedSkill(9),"Actual health-cost art");
            return state;
        }

        async Task Wait(float seconds)=>await ToSignal(GetTree().CreateTimer(seconds),SceneTreeTimer.SignalName.Timeout);
        static void ReadExchange(MeshInstance3D cue,Vector3 from,Vector3 to,int returned,float restored,bool peak)
        {
            var hit=to-from;var axis=hit.Normalized();var side=axis.Cross(Vector3.Up).Normalized();
            if(side.LengthSquared()<.001f)side=Vector3.Right;
            var up=side.Cross(axis).Normalized();
            var mat=cue.MaterialOverride as ShaderMaterial;
            Need(cue.Mesh!=null&&cue.Mesh.GetSurfaceCount()==1&&mat!=null&&cue.GetChildCount()==0&&
                cue.GlobalPosition.DistanceTo(from+Vector3.Up*1.1f)<.002f&&
                mat.GetShaderParameter("target_offset").AsVector3().DistanceTo(hit)<.002f&&
                Mathf.Abs(mat.GetShaderParameter("phase").AsSingle())<.002f&&
                Mathf.Abs(mat.GetShaderParameter("return_damage").AsSingle()-returned)<.002f&&
                Mathf.Abs(mat.GetShaderParameter("restored_hp").AsSingle()-restored)<.025f&&
                mat.GetShaderParameter("peak").AsBool()==peak,
                "Actual immediate exchange owner matches real two HP endpoints, stage and positive budget");
            using var d=cue.Mesh!.SurfaceGetArrays(0);
            var v=d[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var uv=d[(int)Mesh.ArrayType.TexUV].AsVector2Array();
            var ch=d[(int)Mesh.ArrayType.TexUV2].AsVector2Array();
            Need(v.Length==(peak?1512:1320)&&uv.Length==v.Length&&ch.Length==v.Length&&
                v.All(p=>float.IsFinite(p.X+p.Y+p.Z)),"Bounded actual dimensional single mesh");
            Vector3[] Group(int layer)=>v.Where((_,i)=>ch[i].X==layer).ToArray();
            var source=Group(0);var target=Group(1);var outTrace=Group(2);var inTrace=Group(3);
            var outGlyph=Group(4);var inGlyph=Group(5);
            Need(source.Length==(peak?384:288)&&target.Length==source.Length&&
                outTrace.Length==300&&inTrace.Length==300&&outGlyph.Length==72&&inGlyph.Length==72,
                "Two native articulated lens silhouettes and opposed transfer traces");
            float width=source.Max(p=>p.Dot(side))-source.Min(p=>p.Dot(side));
            float height=source.Max(p=>p.Dot(up))-source.Min(p=>p.Dot(up));
            Need(width>1.2f&&height>1.2f&&source.All(p=>p.Length()<1.12f&&p.Length()>.34f)&&
                target.All(p=>(p-hit).Length()<1.12f&&(p-hit).Length()>.34f)&&
                outTrace.Max(p=>p.Dot(side))>.51f&&inTrace.Min(p=>p.Dot(side))<-.51f,
                "Actual mirrored open frames and separate 3D flow, no center-covering card");
            Need(Enumerable.Range(0,v.Length).Where(i=>ch[i].X<1.5f).All(i=>
                uv[i].X<0&&-uv[i].X/(uv[i].Y-uv[i].X)>=.045f),
                "Both actual endpoint cues are already visibly born at real damage/heal tick");
            (Vector3,Vector3) Edge(Vector3 a,Vector3 b)
            {
                int n=a.X.CompareTo(b.X);if(n!=0)return n<0?(a,b):(b,a);
                n=a.Y.CompareTo(b.Y);if(n!=0)return n<0?(a,b):(b,a);
                return a.Z<=b.Z?(a,b):(b,a);
            }
            void Closed(Vector3[] g)
            {
                var edges=new Dictionary<(Vector3,Vector3),int>();
                for(int i=0;i<g.Length;i+=3)
                {
                    var a=g[i];var b=g[i+1];var c=g[i+2];
                    Need((b-a).Cross(c-a).LengthSquared()>1e-13f,"No degenerate native exchange face");
                    foreach(var e in new[]{Edge(a,b),Edge(b,c),Edge(c,a)})edges[e]=edges.GetValueOrDefault(e)+1;
                }
                Need(edges.Values.All(n=>n==2),"Actual solid closed reishi fragments / traces, not flat cards");
            }
            Closed(source);Closed(target);Closed(outTrace);Closed(inTrace);Closed(outGlyph);Closed(inGlyph);
            float[] outU=ch.Where(p=>p.X==4).Select(p=>p.Y).Distinct().ToArray();
            float[] inU=ch.Where(p=>p.X==5).Select(p=>p.Y).Distinct().ToArray();
            Need(outU.Length==3&&inU.Length==3&&outU[0]<outU[1]&&outU[1]<outU[2]&&
                inU[0]>inU[1]&&inU[1]>inU[2]&&Enumerable.Range(0,3).All(i=>
                    (outGlyph[24*i+3]-outGlyph[24*i]).Dot(axis)>.10f&&
                    (inGlyph[24*i+3]-inGlyph[24*i]).Dot(axis)<-.10f),
                "Real opposite directional dimensional packets, not two copies of same arrow");
            GD.Print($"ANTITHESIS EXCHANGE ART actual {returned}/{restored:F2}, peak={peak}, native vertices={v.Length}");
        }

        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},
                Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;
            j=Profile();wardrobe=Wardrobe.Starter(2);Build();SetupNetwork();await Frames(4);
            var marked=foes.Single(f=>f.WorldId==4);var other=foes.Single(f=>f.WorldId==1);
            var origin=new Vector3(0,0,-10);
            var axes=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right};
            Vector3 axis=axes.FirstOrDefault(a=>ClearTownPath(origin,origin+a*4)&&
                ClearTownPath(origin-a*3,origin+a*3+a.Cross(Vector3.Up)*3));
            Need(axis!=Vector3.Zero,"Real clear field route");
            string[] cases=["ordinary","full","mitigated","unrelated","other-target","same-hp-changed","lethal-base","peak"];
            for(int test=0;test<cases.Length;test++)
            {
                string mode=cases[test];
                j=Profile();Close();ResetFlow();ResetReiatsu();release=new();EndRegalia();Refit();
                time=30+test*20;life=MaxLife;energy=100;
                guard=false;ward=dodge=dash=recovery=0;Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes)
                {f.Recover();ClearWarning(f);f.ClearArt();f.Delay=40;f.Hp=0;f.A.Root.Hide();}
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                marked.A.Pos=origin+axis*3.5f;marked.Hp=marked.Max=hp;marked.A.Root.Show();
                Need(FieldCastActor(marked)&&!Friendly(marked)&&!marked.Heavyweight,"Actual ordinary marked target");
                focus=marked;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                await Frames(2);
                release.Land(true,false,false,false);ActivateRelease();
                if(mode=="peak"){ActivateRelease();ActivateRelease();Need(release.Vollstandig,"Actual advanced V");}
                Need(Released,"Actual first release");
                int healBudget=j.TechniqueFor(12,release.Segunda).Heal;
                // Existing missing health alone doesn't count. Full and
                // mitigated cases begin full to test effective-heal cap.
                if(mode!="full"&&mode!="mitigated")life=MaxLife-45;
                CastTechnique(11);
                Need(marked.Hp<hp&&sequence.Marked(marked,time)&&schoolTarget==marked,"Actual Mirror Arrow mark");
                int opener=hp-marked.Hp;
                void Clock()
                {
                    time+=dt;recovery=Mathf.Max(0,recovery-dt);ward=Mathf.Max(0,ward-dt);
                    for(int id=5;id<extraCooldowns.Length;id++)extraCooldowns[id]=Mathf.Max(0,extraCooldowns[id]-dt);
                }
                async Task Move(int frames)
                {
                    for(int i=0;i<frames;i++)
                    {
                        await Frames(1);Clock();var before=body.Position;
                        Vector3 move=Vector3.Zero;ApplySchoolMotion(ref move,dt);
                        body.Velocity=move;body.MoveAndSlide();AfterMovement(before,dt);
                        TickReaction(marked,dt);
                    }
                }
                await Move(24);

                // Real ordinary attack commits its full original warning.
                // Test marked and unrelated sources, post-defense actual HP.
                var attacker=mode=="unrelated"?other:marked;
                if(attacker==other)
                {
                    other.Hp=other.Max=hp;other.A.Root.Show();
                    marked.A.Pos=body.Position-axis*4;
                }
                attacker.A.Pos=body.Position+axis*1.5f;
                attacker.Delay=0;attacker.NextCast=time+8;
                guard=mode=="mitigated";ward=guard?2:0;
                Warn(attacker);Need(InsideAttack(attacker)&&Engaged(attacker),"Actual incoming committed warning");
                float beforeHit=life;int frames=0;
                while(attacker.Windup>0&&frames++<90)
                {
                    await Frames(1);Clock();AfterMovement(body.Position,dt);TickFoe(attacker,dt);
                }
                float loss=beforeHit-life;
                float expectedLoss=EnemyProgress.Strike(attacker.WorldId,j.Realm).Damage*
                    FieldAtPlayer().Incoming*(guard?.3f:1f)*(guard?.5f:1);
                Need(attacker.Windup<=0&&loss>0&&Mathf.Abs(loss-expectedLoss)<.02f,"Actual post-defense incoming loss");
                guard=false;ward=0;
                if(attacker==other){other.Hp=0;other.A.Root.Hide();}

                // No opt-in is an unchanged ordinary finale even when the
                // marked opponent hurt the player. Recast costs nothing and
                // performs only its pre-existing Recall.
                bool opt=mode!="ordinary";
                if(opt)
                {
                    float oldLife=life,oldSp=energy,oldCd=extraCooldowns[11];
                    Need(CurrentPlay is {Trick:Adventure.Trick.Recall}&&recovery<=0,"Actual live Recall window");
                    if(!baseline&&mode!="unrelated")Need(SchoolRecastName()=="Return Wound",
                        "Actual received wound creates explicit opt-in cue");
                    CastTechnique(11);
                    Need(life==oldLife&&energy==oldSp&&extraCooldowns[11]==oldCd&&
                        Mathf.IsEqualApprox(recovery,.18f)&&CurrentPlay==null,"Recall cannot heal, damage or change its existing cost");
                    await Move(13);
                }
                if(mode=="same-hp-changed")
                {
                    // Actual heal perk and learned health-cost art produce
                    // equal final HP, but an intervening revision. Neither
                    // creates injury provenance; do not restore stale claim.
                    var price=j.TechniqueFor(9);
                    float same=life;
                    Need(MaxLife-life>=price.LifeCost&&price.LifeCost>0&&energy<100,"Actual health-cost control budget");
                    GrantPerk(new Journey.ArtPerk(Heal:price.LifeCost));
                    CastTechnique(9);Need(Mathf.IsEqualApprox(life,same),"Actual heal and cost round trip to identical HP");
                    await Move(24);
                }
                if(mode=="other-target")
                {
                    marked.A.Pos=body.Position+axis*3+axis.Cross(Vector3.Up)*3;
                    other.Hp=other.Max=hp;other.A.Root.Show();other.A.Pos=body.Position+axis*3;
                    focus=other;
                }
                else
                {
                    marked.A.Pos=body.Position+axis*3;
                    focus=marked;
                }
                var target=focus!;
                Need(ClearTownPath(body.Position,target.A.Pos)&&sequence.Marked(marked,time)&&recovery<=0,
                    "Actual finale available in original school window");
                var art=j.TechniqueFor(12,release.Segunda);
                int raw=j.Stats.Damage(art.Damage(j.Power),j.AttackStat(j.ActiveSchool!.Stat,Released,release.Segunda));
                if(release.FinalForm)raw+=raw/5;
                if(release.Vollstandig)raw+=raw*3/10;
                int normalDamage=j.FactionStrike((int)art.Shape,raw,false);
                if(mode=="lethal-base")target.Hp=Math.Max(1,normalDamage-1);
                float startLife=life,oldSpFinal=energy;int startHp=target.Hp;
                float effectiveHeal=Mathf.Min(healBudget,MaxLife-startLife);
                bool eligible=!baseline&&opt&&mode is not ("unrelated" or "other-target" or "same-hp-changed" or "lethal-base");
                int transfer=eligible?Mathf.FloorToInt(Mathf.Min(loss,Mathf.Min(effectiveHeal*.5f,Mathf.Max(0,startHp-normalDamage)))):0;
                Need(!eligible||transfer>0,"Fixture must demonstrate positive returned wound");
                var from=body.Position;var to=target.A.Pos;
                var beforeCues=worldActors.GetChildren().OfType<MeshInstance3D>().Select(m=>m.GetInstanceId()).ToHashSet();
                CastTechnique(12);
                int actualDamage=startHp-target.Hp;float actualHeal=life-startLife;
                Need(actualDamage==normalDamage+transfer&&
                    Mathf.Abs(actualHeal-(effectiveHeal-transfer))<.025f&&
                    Mathf.Abs(energy-(oldSpFinal-art.Cost))<.002f&&
                    Mathf.Abs(extraCooldowns[12]-art.Cooldown)<.002f&&Mathf.Abs(recovery-.28f)<.002f,
                    $"Actual authoritative finale {mode} expected damage/heal {normalDamage+transfer}/{effectiveHeal-transfer:F3}, "+
                    $"got {actualDamage}/{actualHeal:F3}");
                Need(Mathf.Abs(actualDamage+actualHeal-(normalDamage+effectiveHeal))<.025f&&
                    !sequence.Marked(marked,time),"Same full effective HP swing; no duplicate setup spend");
                if(transfer>0)Need(hud.TrainingHint.Contains($"{transfer} HP returned"),"Readable accepted reversal cue");
                var exchanges=worldActors.GetChildren().OfType<MeshInstance3D>().Where(m=>
                    !beforeCues.Contains(m.GetInstanceId())&&m.Name.ToString().StartsWith("AntithesisExchange",StringComparison.Ordinal)).ToArray();
                Need(exchanges.Length==(transfer>0&&!visualOld?1:0),
                    $"Only real applied budget owns distinct exchange art: {mode}, observed={exchanges.Length}");
                var exchangeCue=exchanges.SingleOrDefault();
                if(exchangeCue!=null)
                {ReadExchange(exchangeCue,from,to,transfer,actualHeal,release.Vollstandig);visibleExchanges++;}
                GD.Print($"ANTITHESIS {(baseline?"BASELINE":"PASS")} {mode} opener={opener} loss={loss:F3} "+
                    $"oldHeal={effectiveHeal:F3} return={transfer} damage={actualDamage} heal={actualHeal:F3} cd={extraCooldowns[12]:F2}");
                // Lived mark cleanup and repeated blocked input cannot spend.
                int afterHp=target.Hp;float afterLife=life;
                CastTechnique(12);Need(target.Hp==afterHp&&life==afterLife,"No second heal or hit during recovery");
                Need(worldActors.GetChildren().OfType<MeshInstance3D>().Count(m=>m.Name.ToString().StartsWith("AntithesisExchange",StringComparison.Ordinal))==exchanges.Length,
                    "Blocked input cannot duplicate an exchange visual");
                if(exchangeCue!=null)
                {
                    await Wait(.22f);
                    Need(GodotObject.IsInstanceValid(exchangeCue)&&((ShaderMaterial)exchangeCue.MaterialOverride!).GetShaderParameter("phase").AsSingle()>.08f,
                        "Real exchange feedback advances its original finale lifetime");
                    await Wait(.61f);await Frames(2);
                    Need(!GodotObject.IsInstanceValid(exchangeCue)&&life==afterLife&&target.Hp==afterHp,
                        "Actual exchange cue retired, no extra late heal or hit");
                }
                await Frames(3);
            }
            Need(visibleExchanges==(visualOld||baseline?0:3),"Exactly 3 positive exchange visuals and 5 unchanged failed/unopted cases");
            foreach(var voice in audio.GetChildren().OfType<AudioStreamPlayer>()){voice.Stop();voice.Stream=null;}
            ulong began=Time.GetTicksMsec();int drainFrames=0;
            do{await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);drainFrames++;}
            while(drainFrames<4||Time.GetTicksMsec()-began<250);
            audio.QueueFree();await Frames(6);
            GD.Print($"ANTITHESIS EXCHANGE COMPLETE 8 actual stage/source/effective capacity/transaction cases, exchange visuals={visibleExchanges}, visualOld={visualOld}");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
