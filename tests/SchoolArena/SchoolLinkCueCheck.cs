using Godot;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Adventure;

public partial class SchoolLinkCueCheck:Expedition
{
    public override void _Ready()
    {
        string sandbox=Path.GetFullPath(ProjectSettings.GlobalizePath("res://.godot/school-link-cue-test"));
        if(DisplayServer.GetName()!="headless"||!Path.GetFullPath(ProjectSettings.GlobalizePath("user://")).StartsWith(
            sandbox+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
        {GD.PrintErr("Use isolated school-link-cue-test profile.");GetTree().Quit(1);SetPhysicsProcess(false);return;}
        SetPhysicsProcess(false);Callable.From(()=>{_=CheckSchoolLinkCue();}).CallDeferred();
    }
    public override void _PhysicsProcess(double dt){}
}

public partial class Expedition
{
    protected async Task CheckSchoolLinkCue()
    {
        static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
        async Task Frames(int n=4){for(int i=0;i<n;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
        void KeyPress(Key k)=>_UnhandledInput(new InputEventKey{Keycode=k,Pressed=true});
        void Art(int id)
        {
            Need(int.TryParse(j.KeyForArt(id),out int key),"Actual learned key unbound");
            KeyPress((Key)((int)Key.Key0+key));
        }
        void Hint(bool ready,string text)
        {
            float sp=energy,charge=release.Gauge,cool=extraCooldowns[12];int hp=foes.Sum(f=>f.Hp);
            var was=schoolTarget;float mark=sequence.Left(time);
            UpdateHud();
            Need(hud.SchoolLinkReady==ready&&hud.IdentityLine.Contains(text,StringComparison.Ordinal),
                $"Expected {ready} / {text} but received {hud.SchoolLinkReady} / {hud.IdentityLine}");
            Need(hud.IdentityLine.StartsWith(ready?"◆ LINK ":"◇ LINK · ",StringComparison.Ordinal),"Wait vs ready distinction");
            Need(!ready||hud.IdentityLine.Contains("LINK "+j.KeyForArt(12)+" · +"),"Actual bound finale key only when ready");
            Need(sp==energy&&charge==release.Gauge&&cool==extraCooldowns[12]&&hp==foes.Sum(f=>f.Hp)&&
                was==schoolTarget&&mark==sequence.Left(time),"Read-only cue changed combat state");
            GD.Print("LINK CUE "+hud.IdentityLine);
        }
        try
        {
            AddChild(audio);AddChild(body);AddChild(camera);hud.Hide();AddChild(hud);AddChild(menus);
            body.AddChild(new CollisionShape3D{Shape=new CapsuleShape3D{Radius=.34f,Height=1.86f},Position=Vector3.Up*.93f});
            hud.Cooldowns=cooldown;SetupNetwork();
            string file=ProjectSettings.GlobalizePath("user://school-link-synthetic.json");
            File.WriteAllText(file,"""{"Route":1,"Awakened":true,"Level":43,"Training":3,"OriginStep":3,"Cleared":3,"SurveyRank":2,"Remembered":7,"BellflowerRank":3,"BladeQuestStarted":true,"BladeProofs":7,"BladePact":true}""");
            j=Journey.Load(file);j.StartTestRun();wardrobe=Wardrobe.Starter(1);Build();await Frames();
            var primary=foes[2];var other=foes[3];
            var origin=new Vector3(0,0,-10);
            var axis=new[]{Vector3.Forward,Vector3.Back,Vector3.Left,Vector3.Right}.FirstOrDefault(a=>
                ClearTownPath(origin,origin+a*7)&&ClearTownPath(origin,origin+a.Cross(Vector3.Up)*3.7f));
            Need(axis!=Vector3.Zero,"Actual clear terrain for range test");
            const int targetHp=100000;
            float start=0;
            async Task<School> Prepare(string name)
            {
                ResetAbilities();ResetFlow();EndRegalia();release=new();ResetReiatsu();
                guard=false;ward=dodge=dash=recovery=0;time+=20;life=MaxLife;energy=100;saveAt=0;
                Array.Clear(cooldown);Array.Clear(extraCooldowns);
                foreach(var f in foes){f.Recover();ClearWarning(f);f.ClearArt();f.Delay=50;f.Respawn=0;f.Hp=0;f.A.Root.Hide();}
                body.Position=origin;body.Velocity=Vector3.Zero;body.ResetPhysicsInterpolation();
                foreach(var f in new[]{primary,other}){f.Hp=f.Max=targetHp;f.A.Root.Show();f.CastUntil=0;}
                primary.A.Pos=origin+axis*3.7f;other.A.Pos=origin+axis.Cross(Vector3.Up)*3.7f;
                focus=primary;yaw=Facing(axis);player.Root.Rotation=Vector3.Up*yaw;
                var school=j.Schools.Single(s=>s.Name==name);
                Need(j.Study(Array.IndexOf(j.Schools,school))&&j.BankaiUnlocked&&j.LearnedSkill(12),"Real legal school");
                if(j.KeyForArt(11)!="9")Need(j.BindSkill(8,11),"Bind actual 9");
                if(j.KeyForArt(12)!="0")Need(j.BindSkill(9,12),"Bind actual 0");
                RefreshSkills();release.Land(true,false,false,false);
                KeyPress(Key.V);KeyPress(Key.V);Need(Released&&release.Bankai,"Actual Bankai V inputs");
                Need(!Friendly(primary)&&!Friendly(other)&&!Shielded(primary)&&!Shielded(other),"Actual ordinary live targets");
                await Frames();recovery=0;focus=primary;
                start=time;Art(11);
                Need(primary.Hp<targetHp&&sequence.Marked(primary,time)&&extraCooldowns[11]>0,"Actual opener hit/mark/key");
                return school;
            }
            // Set the actual controller clock to an exact selected frame,
            // with physics deliberately paused (no auto foe motion). Every
            // action goes through its real bound key and contact authority.
            void At(float elapsed){time=start+elapsed;recovery=dodge=0;focus=primary;}
            int Finale(School school,bool qualified)
            {
                int before=primary.Hp;float sp=energy;
                var priorCore=cooldown.ToArray();
                var art=j.TechniqueFor(12,release.Segunda);
                var hit=new SchoolCast(time,body.Position.DistanceTo(primary.A.Pos),InFlight,ward>0,
                    (life-art.LifeCost)/MaxLife,(float)primary.Hp/primary.Max,energy-art.Cost,j.Stats);
                int raw=SchoolSequence.Damage(school,12,j.Power,hit,qualified?school.Bonus:0);
                int expected=j.Stats.Damage(raw,j.AttackStat(school.Stat,true,release.Segunda));
                expected+=release.BankaiBonus(expected);
                Art(12);
                Need(before-primary.Hp==expected&&expected>0,"Exact existing finale damage and chosen bonus");
                Need(Mathf.Abs(energy-Mathf.Min(100,sp-art.Cost+art.Spirit+(qualified?school.Payoff.Spirit:0)))<.002f&&
                    Mathf.Abs(extraCooldowns[12]-art.Cooldown)<.002f&&
                    Mathf.Abs(recovery-.28f)<.002f,"Exact unchanged SP/cooldown/recovery");
                if(qualified&&school.Payoff.Slot>0)Need(Mathf.Abs(cooldown[school.Payoff.Slot-1]-
                    Mathf.Max(0,priorCore[school.Payoff.Slot-1]-school.Payoff.Seconds))<.002f,"Existing bonus only reduces core art cooldown");
                Need(!sequence.Marked(primary,time),"Actual cast consumes mark, including early input");
                if(qualified)Need(hud.TrainingHint.Contains($"+{school.Bonus}%"),"Actual accepted payoff text");
                UpdateHud();Need(!hud.SchoolLinkReady,"Ready ring not retained after cast");
                return expected;
            }
            var winter=await Prepare("Winter Veil");
            Need(winter.Pattern==Pattern.Trap&&winter.Finale.Range==6,"Real Hakka trap");
            At(.4f);Hint(false,"Wait 1.1s");
            int early=Finale(winter,false);
            winter=await Prepare("Winter Veil");
            At(1.25f);Hint(false,"Wait 0.3s");
            At(1.5f);focus=other;Hint(false,"Target marked foe");
            focus=primary;primary.A.Pos=origin+axis*7;Hint(false,"Aim within 6 m");
            primary.A.Pos=origin+axis*3.7f;guard=true;Hint(false,"Release guard");
            int guardedHp=primary.Hp;Art(12);Need(primary.Hp==guardedHp&&sequence.Marked(primary,time),"Actual guard refuses cast without changing mark");
            guard=false;Hint(true,"+30%");
            int late=Finale(winter,true);Need(late>early,"Qualified Hakka outdamages premature Hakka");
            var arc=await Prepare("Night Arc");Need(arc.Pattern==Pattern.Weave,"Actual Night Arc weave");
            At(.4f);Hint(false,"Land a damaging core art");
            int unlinked=Finale(arc,false);
            arc=await Prepare("Night Arc");At(.4f);Hint(false,"Land a damaging core art");
            int beforeCore=primary.Hp;Art(1);Need(primary.Hp<beforeCore&&recovery>0&&sequence.Marked(primary,time),"Actual bound core art lands between school moves");
            Hint(false,"Recover");At(.7f);Hint(true,"+25%");
            int linked=Finale(arc,true);Need(linked>unlinked,"Qualified Weave outdamages premature one");
            GD.Print($"SCHOOL LINK READ PASS actual Hakka {early}/{late}, Night Arc {unlinked}/{linked}; immutable preview and original key/spirit/time rules");
            GetTree().Quit();
        }
        catch(Exception e){GD.PrintErr(e.ToString());GetTree().Quit(1);}
    }
}
