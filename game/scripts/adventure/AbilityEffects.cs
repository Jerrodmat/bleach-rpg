using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    readonly Shader abilityShader = new(){Code=AbilityInk.ShaderCode};

    Motif BaseMotif(int id)
    {
        if(id is 0 or 12) return (Form, ReleaseStyle.Index(j,release.Segunda)) switch
        {
            (1,0)=>Motif.Petal, (1,1)=>Motif.Bell, (1,2)=>Motif.Thorn, (1,_)=>Motif.Needle,
            (2,0)=>Motif.Chain, (2,1)=>Motif.Star, (2,2)=>Motif.Glass, (2,_)=>Motif.Wing,
            (3,0)=>Motif.Fang, (3,1)=>Motif.Bone, (3,2)=>Motif.Storm, (3,_)=>Motif.Shadow,
            (4,0)=>Motif.Chain, (4,1)=>Motif.Rift, (4,_)=>Motif.Wing,
            (5,0)=>Motif.Wing, (5,1)=>Motif.Thorn, (5,2)=>Motif.Bone,
            (5,3)=>Motif.Flame, (5,4)=>Motif.Needle, _=>Motif.Fang
        };
        return id switch
        {
            5=>Motif.Wing, 6=>Motif.Tide, 7=>Motif.Needle, 8 or 13=>Motif.Bell,
            9=>Motif.Flame, 10=>Motif.Fang,
            _=>Form switch
            {
                1=>id switch { 2=>Motif.Bell, 3=>Motif.Glass, 4=>Motif.Flame, _=>Motif.Petal },
                2=>id switch { 2=>Motif.Frost, 3=>Motif.Wing, 4=>Motif.Storm, _=>Motif.Star },
                3=>id switch { 2=>Motif.Thorn, 3=>Motif.Shadow, 4=>Motif.Rift, _=>Motif.Fang },
                4=>id switch { 2=>Motif.Tide, 3=>Motif.Thorn, 4=>Motif.Glass, _=>Motif.Chain },
                5=>id switch { 1=>Motif.Storm, 2=>Motif.Shadow, 3=>Motif.Bone, _=>Motif.Rift },
                _=>Motif.Star
            }
        };
    }

    // Positions are feet. Waves radiate from the player, even if a primary is supplied.
    void AbilityEffect(int id,Vector3 from,Vector3 to,float radius,bool empowered=false,bool deferRimeHoldAudio=false,
        bool deferShinsoAcceptedAxis=false)
    {
        bool shot=radius<=0 && id is not (0 or 3 or 5 or 6 or 9) && from.DistanceSquaredTo(to)>.01f;
        bool release=id is 0 or 12;
        bool peak=empowered || id==4 && GranRey;
        // Cero with a target is drawn once from the authoritative full-range beam path.
        if(Form==5 && id==4 && shot)return;
        using var qa=QaPhaseTape.Measure(QaPhase.AbilityEffect);
        var discipline=id==14 ? j.ActiveDiscipline : null;
        var school=id is 0 or 11 or 12 ? j.ActiveSchool : null;
        if(Form==2 && id==0 && QuincyActivationInk.Has(school?.Name))
        {
            QuincyActivationInk.Draw(worldActors,school!.Name,player.RegaliaFx?.Stage??CurrentVisual.At(ReleaseAge),
                from,Forward,camera.GlobalTransform.Basis.Z);
            return;
        }
        if(AQSecondarySignatures.Has(Form,school?.Name) && id is 0 or 11 or 12)
        {
            AQSecondarySignatures.Draw(worldActors,Form,school!.Name,from,to,Forward,
                camera.GlobalTransform.Basis.Z,radius,id,
                empowered || Form==2 && Released && this.release.Vollstandig ||
                Form==5 && Released && this.release.Segunda);
            return;
        }
        if(Form==3 && HollowInkEffects.Has(school?.Name) && id is 0 or 11 or 12)
        {
            HollowInkEffects.Draw(worldActors,school!.Name,j.HollowEvolutionStage,from,to,Forward,camera.GlobalTransform.Basis.Z,radius,id,empowered,SpiritTone);
            return;
        }
        if(Form==4 && FullbringSignatureEffects.Has(school?.Name) && id is 0 or 11 or 12)
        {
            FullbringSignatureEffects.Draw(worldActors,school!.Name,from,to,Forward,camera.GlobalTransform.Basis.Z,radius,id,empowered,
                school.Name=="Pocket Room" && id is 11 or 12?j.TechniqueFor(id).Range:0);
            return;
        }
        if(Form==2 && QuincySignatureEffects.Has(school?.Name) && id is 11 or 12)
        {
            QuincySignatureEffects.Draw(worldActors,school!.Name,from,to,Forward,
                camera.GlobalTransform.Basis.Z,id,Released && this.release.Vollstandig,radius);
            return;
        }
        // Los Lobos field contacts are drawn synchronously in ApplyDamage
        // from confirmed local/host recipients, not predicted branches.
        // Keep the original guest / practice / dojo fallback.
        if(Form==5 && school?.Name=="Wolf Arsenal" && id is 11 or 12 && !Guest && !inDojo && practice==null)return;
        if(Form==5 && HasArrancarSignature(school?.Name) && id is 11 or 12 && (school!.Name!="Black Antlers" || this.release.Segunda))
        {
            ArrancarSignatureEffect(school.Name,id,from,to,radius);
            return;
        }
        if(Form==1 && ZanSecondarySignatures.Has(school?.Name) && id is 0 or 11 or 12)
        {
            bool bankai=Released && this.release.Bankai;
            ZanSecondarySignatures.Draw(worldActors,school!.Name,from,to,Forward,
                camera.GlobalTransform.Basis.Z,radius,id,bankai);
            return;
        }
        if(Form==1 && SchoolSignatures.Has(school?.Name))
        {
            // Each featured Zanpakuto owns its cast and release silhouette.
            // The existing authored damage/targeting remains the source of truth.
            bool bankai=Released && this.release.Bankai;
            if(Released && school!.Name=="Viper Reed" && id is 11 or 12)
                player.RegaliaFx?.CueShinso(id,from,to);
            // East and Kageyoshi blade torrent are drawn once by local/host
            // ApplyDamage after actual victims are known. Keep the existing
            // guest presentation without adding unconfirmed contact flashes.
            if(deferShinsoAcceptedAxis)
                ZanInkCinematics.Accent(worldActors,school!.Name,from,to,Forward,radius,false,bankai,id==12);
            else if(!RimeTargetBurstArtActive(id,school)&&
               (Guest || !bankai || id!=12 || school!.Name is not ("Ember Compass" or "Orchid Rain")))
                SchoolSignatures.Draw(worldActors,school!.Name,from,to,Forward,camera.GlobalTransform.Basis.Z,radius,id==0,bankai,id==12,
                    bankai && this.release.LegacyZabimaru && !Online && !OnlineBusy,
                    Released && this.release.TrueTwin && !Online && !OnlineBusy,
                    Released && this.release.DemiActive && !Online && !OnlineBusy,
                    Released && school.Name=="Viper Reed"?player.RegaliaFx:null);
            // The admitted Complete Daiguren finale can only know whether
            // its once-use freeze actually landed inside ApplyDamage. Defer
            // this existing cue to that same synchronous cast, not a timer.
            if(deferRimeHoldAudio && id==12 && school.Name=="Rime Crown")return;
            // Only the actual solo hybrid V reveal uses fused material. The
            // ordinary Twin/Shikai, classic Bankai and all attacks remain.
            if(id==0 && school.Name=="Night Arc" && Released && !Online && !OnlineBusy && !inDojo &&
                audio.PlayNightArcFusion(this.release.DemiActive,this.release.ReforgedBankai))return;
            // Real released Shinsō stroke only. CastTechnique has already
            // passed the existing target/resource/opening gates. The visual
            // extends AND retracts once; its one existing cue does the same.
            // An unreleased opener and the legacy segmented comparator keep
            // the original generic Needle family.
            if(Released && id is 11 or 12 && school.Name=="Viper Reed" &&
                ShinsoBladeArt.Enabled && from.DistanceSquaredTo(to)>.01f &&
                audio.PlayShinsoStroke(bankai,id==12))return;
            // The actual accepted second V already authored sixteen rising
            // swords becoming eighty petals. Same single protected owner;
            // all Shikai, other schools, and accepted Kageyoshi attacks stay.
            if(id==0 && bankai && school.Name=="Orchid Rain" &&
                audio.PlayOrchidBankaiReveal())return;
            // Zanka no Tachi's actual accepted second V has the quiet,
            // condensed charred blade, not the same expanding Shikai roar.
            if(id==0 && bankai && school.Name=="Ember Compass" && audio.PlayZankaActivation())return;
            // True Sōō's visibly converging jaws differ from Hihiō's long
            // serpent. Only the actual admitted true finale owns this one cue.
            if(bankai && id==12 && school.Name=="Spine Whip" && !this.release.LegacyZabimaru &&
                audio.PlaySooFinale())return;
            // This actual Bankai ring has the immediate white contact
            // fracture and subsequent glaze. Match the exact existing
            // frost-burst visual gate; other Rukia stages stay unchanged.
            if(bankai && id==12 && school.Name=="Winter Veil" && radius<=0 &&
                school.Play.AreaFor(12)==Area.Ring && from.DistanceTo(to)<=school.Finale.Range+.01f &&
                audio.PlayHakkaFrostFinale())return;
            // One accepted Kageyoshi cast owns its sustained blade rush.
            // The real ApplyDamage fork still alone decides visible branch
            // contacts; the sound does not imply another hit or target.
            if(bankai && id==12 && school.Name=="Orchid Rain" && audio.PlayOrchidTorrent())return;
            // Same actual solo stage gates as the traveling cross/crescent
            // above. Even an unqualified but accepted finale retains its
            // identity; the existing damage/reward path alone owns contact.
            if(Released && !bankai && this.release.TrueTwin && !Online && !OnlineBusy &&
                school.Name=="Night Arc" && id==12 && audio.PlayNightArcTwinFinale(this.release.DemiActive))return;
            if(Released && this.release.DemiActive && school.Name=="Night Arc" && id==12)
                audio.Play(AnimeSfxKind.BeamRoar,.94f,-8);
            else audio.PlaySchoolSignature(school.Name,bankai,id==0,id==12);
            return;
        }
        int rank=id is >=1 and <=4 ? j.ArtRank(id) : j.Level>=30 ? 2 : j.Level>=8 ? 1 : 0;
        int tier=peak ? 5 : release ? 4 : id is 4 or 13 ? 3 : id is 1 or 5 ? 0 : 1;
        if(discipline!=null) tier=Mathf.Clamp(discipline.Move.Cost/9,0,4);
        if(release && (school?.Gate>=2 || this.release.Segunda || this.release.Vollstandig))tier++;
        int strength=tier+rank;
        var motif=discipline?.Motif ?? school?.Motif ?? BaseMotif(id);
        var center=(shot ? to : from)+Vector3.Up*1.15f;
        var ink=new AbilityInk(motif,SpiritTone,camera.Basis,strength);

        if(shot) ink.Trace(from-to);
        if(radius>0 && id!=0) ink.Wave(radius);
        if(id is 0 or 3 or 6 or 9 || discipline?.Move.Ward>0) ink.Halo(id==0 ? 2.05f : 1.2f);
        if(id>=5 || release || rank==2)
            ink.Crest(id==0 ? 1.9f : .62f+.105f*strength,shot,school?.Pattern);
        // Activation has a dedicated particle field. Keep its school sigil
        // behind the model, leaving the weapon and wings unobstructed.
        if(id!=0)
        {
            if(peak || release || strength>=5)ink.Corona(peak);
            ink.Scatter(radius>0 ? radius : 1.1f+.15f*strength, peak, id==2 && Form==2);
        }
        var material=new ShaderMaterial { Shader=abilityShader };
        if(id==0)material.SetShaderParameter("opacity",.43f);
        material.SetShaderParameter("phase",0f);
        var fx=new MeshInstance3D {
            Position=center, Mesh=ink.Bake(), MaterialOverride=material,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin=4
        };
        worldActors.AddChild(fx);
        var tween=fx.CreateTween();
        tween.TweenProperty(material,"shader_parameter/phase",1f,.26f+.067f*strength+(id==0?.21f:0));
        tween.TweenCallback(Callable.From(fx.QueueFree));
    }
}

// A single transient surface per cast. Each strip has its own motion and timing,
// so even the largest bursts need no per-particle nodes or CPU animation loop.
internal sealed class AbilityInk
{
    readonly List<Vector3> points = [];
    readonly List<Color> colors = [];
    readonly List<Vector2> motion = [], timing = [];
    readonly List<int> indices = [];
    readonly Vector3 right,up,front;
    readonly Color rim,white;
    readonly int strength;
    readonly Motif motif;

    internal AbilityInk(Motif motif,Color aura,Basis camera,int strength)
    {
        this.strength=strength;
        this.motif=motif;
        (right,up,front)=(camera.X,camera.Y,camera.Z);
        var tint=Pigment(motif,aura);
        rim=tint.SrgbToLinear();
        white=tint.Lightened(.8f).SrgbToLinear();
    }

    internal static Color Pigment(Motif motif, Color aura)
    {
        string hex=motif switch
        {
            Motif.Needle=>"ffbf35", Motif.Petal=>"ff70bf", Motif.Frost=>"72eaff",
            Motif.Flame=>"ff6324", Motif.Tide=>"27aaff", Motif.Storm=>"b385ff",
            Motif.Shadow=>"8369ed", Motif.Fang=>"ff4757", Motif.Star=>"45ceff",
            Motif.Chain=>"49efd6", Motif.Glass=>"a4fff1", Motif.Bell=>"ffb04c",
            Motif.Bone=>"ffdeaa", Motif.Wing=>"b5ccff", Motif.Thorn=>"87eb75", _=>"fa3c96"
        };
        return new Color(hex).Lerp(aura,.21f);
    }

    // UV carries the animation channel and an optional parameter. UV2 stores
    // the start and end of this stroke as fractions of the whole cast.
    enum Motion { Seal, Sweep, Trail, Spark, Rain, Bite, Orbit }
    void Strip(Vector3 a,Vector3 b,Vector3 widthA,Vector3 widthB,Motion kind,float seed=0,
        float birth=0,float end=1,float opacity=1)
    {
        int n=points.Count;
        points.Add(a-widthA); points.Add(a+widthA); points.Add(b-widthB); points.Add(b+widthB);
        for(int i=0;i<4;i++)
        {
            colors.Add(new(i%2==0 ? rim : white,opacity));
            motion.Add(new((int)kind,seed));
            timing.Add(new(birth,end));
        }
        indices.Add(n); indices.Add(n+1); indices.Add(n+2);
        indices.Add(n+2); indices.Add(n+1); indices.Add(n+3);
    }

    internal void Crest(float size,bool shot,Pattern? pattern)
    {
        // Draw in the camera plane, immediately in front of the foe or behind
        // the caster. Lines leave the silhouette and the floor warnings visible.
        var center=front*(shot ? .64f : -.65f)+up*(shot ? .46f : .74f);
        Vector3 Project(Vector2 p)=>center+(right*p.X-up*p.Y)*size;
        foreach(var path in SchoolGlyph.Paths(motif))
            for(int i=1;i<path.Length;i++)
            {
                var a=Project(path[i-1]);
                var b=Project(path[i]);
                var w=front.Cross(b-a).Normalized()*size*.041f;
                Strip(a,b,w,w,Motion.Seal,birth:shot?.09f:0,opacity:.91f);
            }
        if(pattern==null)return;
        // Secondary strokes express the setup. Aerial finishers lift, traps
        // converge, long-range casts fan outward and counters sweep sideways.
        for(int side=-1;side<=1;side+=2)
        {
            void Blade(float x,float y,float dx,float dy,float delay)
            {
                var a=Project(new(x*side,y));
                var b=Project(new((x+dx)*side,y+dy));
                var w=front.Cross(b-a).Normalized()*size*.072f;
                Strip(a,b,w,Vector3.Zero,Motion.Seal,birth:delay,end:.86f);
            }
            switch(pattern)
            {
                case Pattern.Pursuit: Blade(.94f,.38f,.28f,-1.32f,.11f); break;
                case Pattern.Barrage:
                    for(int k=0;k<3;k++)Blade(.96f+.13f*k,-.6f+.24f*k,.66f,.19f,.06f*k);
                    break;
                case Pattern.Trap:
                    Blade(1.22f,-.64f,0,1.28f,.07f);
                    Blade(1.22f,-.64f,-.46f,0,.07f);
                    Blade(1.22f,.64f,-.46f,0,.07f);
                    break;
                case Pattern.Rampart: Blade(.98f,-.7f,0,1.19f,.06f); Blade(.98f,.49f,-.85f,.69f,.13f); break;
                case Pattern.Rescue: Blade(.9f,0,.68f,0,.1f); Blade(1.24f,.34f,0,-.68f,.1f); break;
                case Pattern.Duel: Blade(1.2f,-.9f,-.56f,1.98f,.07f); break;
                case Pattern.Riposte: Blade(.99f,.2f,.85f,-.54f,.1f); Blade(1.7f,.25f,-.73f,.24f,.19f); break;
                case Pattern.Echo: Blade(.97f,-.52f,0,1.04f,.05f); Blade(1.23f,.52f,0,-1.04f,.24f); break;
                case Pattern.Devour: Blade(1.07f,-.84f,-.34f,.62f,.1f); Blade(1.07f,.84f,-.34f,-.62f,.1f); break;
                case Pattern.Weave: Blade(.89f,-.6f,.52f,1.2f,.06f); Blade(1.41f,-.6f,-.52f,1.2f,.18f); break;
                case Pattern.Blitz: Blade(.77f,-.55f,.95f,-.46f,.04f); Blade(1,.1f,.98f,-.44f,.11f); break;
                case Pattern.Reap: Blade(.88f,-1.07f,.42f,1.6f,.09f); break;
                case Pattern.Siphon: Blade(1.55f,-.72f,-.68f,.72f,.08f); break;
                case Pattern.Ambush: Blade(1.75f,.52f,-.82f,-.46f,.15f); break;
                case Pattern.Siege: Blade(.95f,0,1.21f,0,.08f); break;
                case Pattern.Sting: Blade(1.56f,0,-.95f,0,.07f); Blade(0,side*1.55f,0,-side*.87f,.14f); break;
            }
        }
    }

    internal void Trace(Vector3 start)
    {
        // The axis points back to the player. Use a second up axis for plunging shots.
        var axis=start.Normalized();
        var x=axis.Cross(Mathf.Abs(axis.Y)>.98f ? Vector3.Right : Vector3.Up).Normalized();
        var y=axis.Cross(x);
        int strands=strength>=4 ? 4 : 2;
        int steps=Mathf.Clamp(Mathf.CeilToInt(start.Length()*1.75f),10,42);
        for(int i=0;i<strands;i++)
        {
            float angle=i*Mathf.Tau/strands;
            var a=start;
            var w=Vector3.Zero;
            for(int k=1;k<=steps;k++)
            {
                float t=(float)k/steps;
                float profile=Mathf.Sin(t*Mathf.Pi);
                float spin=angle+(motif switch
                {
                    Motif.Needle or Motif.Star or Motif.Glass => 0,
                    Motif.Storm or Motif.Rift => 2.4f*k,
                    Motif.Chain => Mathf.Pi*k,
                    _=>t*Mathf.Tau
                });
                var lateral=x*Mathf.Cos(spin)+y*Mathf.Sin(spin);
                var b=start*(1-t)+lateral*(.22f+.085f*strength)*profile;
                var next=lateral*(.035f+.006f*strength)*profile;
                Strip(a,b,w,next,Motion.Trail,t,end:.64f);
                a=b; w=next;
            }
        }
    }

    internal void Wave(float radius)
    {
        // Broken arcs, with all outer edges ending at the gameplay radius.
        // Avoid a solid patch of colour over danger zones.
        int arcs=motif switch { Motif.Shadow=>2, Motif.Thorn=>3, Motif.Frost=>6, _=>5 };
        for(int i=0;i<arcs;i++)
        {
            Vector3 Point(float t)
            {
                float a=(i+.93f*t)*Mathf.Tau/arcs;
                return new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            }
            Vector3 Height(float t)=>Vector3.Up*(-.73f+(i%2==0?t:1-t)*.43f);
            for(int k=0;k<16;k++)
            {
                float t=k/16f, u=(k+1)/16f;
                var a=Point(t); var b=Point(u);
                var w=a*(.032f+.09f*Mathf.Sin(t*Mathf.Pi));
                var v=b*(.032f+.09f*Mathf.Sin(u*Mathf.Pi));
                Strip(a*radius+Height(t)-w,b*radius+Height(u)-v,w,v,Motion.Sweep,end:.82f);
            }
        }
    }

    internal void Halo(float radius)
    {
        for(int side=-1;side<=1;side+=2)
        {
            var tilt=front*.68f+up*(side*.73f);
            Vector3 Ring(float t)=>right*Mathf.Cos(t)+tilt*Mathf.Sin(t);
            for(int i=0;i<48;i++)
            {
                float a=i*Mathf.Tau/48, b=(i+1)*Mathf.Tau/48;
                var p=Ring(a); var q=Ring(b);
                Strip(p*radius,q*radius,p*(.04f+.03f*Mathf.Cos(a*3)),
                    q*(.04f+.03f*Mathf.Cos(b*3)),Motion.Orbit,side,opacity:.82f);
            }
        }
    }

    // A delayed crown opens behind the impact. The lower arc stays empty
    // so that the floor under an enemy's windup remains visible.
    internal void Corona(bool peak)
    {
        int count=motif switch { Motif.Needle=>12, Motif.Petal=>10, Motif.Frost=>6, _=>8 };
        float span=(peak?3.4f:2.35f)+.18f*(strength-4);
        Vector3 Radial(float angle)=>right*Mathf.Cos(angle)+up*Mathf.Sin(angle);
        for(int i=0;i<=count;i++)
        {
            float angle=Mathf.Pi*i/count;
            var direction=Radial(angle);
            var tangent=Radial(angle+Mathf.Pi*.5f);
            var origin=-front*.94f+up*.24f;
            float delay=.08f+.2f*Mathf.Abs(Mathf.Cos(angle));
            float length=span*(i%2==0?1.18f:.84f);
            var bend=motif is Motif.Flame or Motif.Tide or Motif.Petal ? tangent*.5f : Vector3.Zero;
            var foot=origin+direction*1.25f;
            var shoulder=origin+direction*(length*.72f)+bend;
            var tip=origin+direction*length;
            var width=tangent*(motif==Motif.Needle?.075f:.14f);
            Strip(foot,shoulder,Vector3.Zero,width,Motion.Seal,birth:delay,opacity:.82f);
            Strip(shoulder,tip,width,Vector3.Zero,Motion.Seal,birth:delay,opacity:.82f);
            if(i==count)continue;
            for(int n=0;n<6;n++)
            {
                var a=Radial(angle+Mathf.Pi*(n+.55f)/(7*count));
                var b=Radial(angle+Mathf.Pi*(n+1.55f)/(7*count));
                Strip(origin+a*span*.7f,origin+b*span*.7f,a*.026f,b*.026f,Motion.Seal,birth:.2f,opacity:.76f);
            }
        }
    }

    internal void Scatter(float radius,bool peak,bool rain)
    {
        int count=6+strength*4;
        for(int i=0;i<count;i++)
        {
            float angle=i*2.39996f;
            float seed=(i*17%29)/29f;
            var ray=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
            var drift=Vector3.Up.Cross(ray);
            var foot=ray*(radius*(.42f+.53f*seed))-Vector3.Up*.62f;
            float delay=.05f+seed*.28f;
            float h=(.52f+.24f*strength)*(1.3f-.83f*seed);
            Vector3 width=right*(.04f+.018f*strength);
            if(rain || motif is Motif.Star or Motif.Frost)
            {
                Strip(foot,foot+Vector3.Up*h*1.64f,width,Vector3.Zero,Motion.Rain,seed,delay);
            }
            else if(motif is Motif.Fang or Motif.Bone)
            {
                float side=i%2==0?1:-1;
                var tooth=ray*radius*.8f+Vector3.Up*(side*h*.69f);
                Strip(tooth,tooth*.69f-Vector3.Up*(side*h*.31f),width*1.6f,Vector3.Zero,Motion.Bite,side,delay);
            }
            else
            {
                var tip=motif switch
                {
                    Motif.Thorn or Motif.Flame => foot+Vector3.Up*h*1.7f,
                    Motif.Tide or Motif.Shadow => foot+drift*h+Vector3.Up*.4f,
                    Motif.Wing or Motif.Petal => foot+drift*.28f+Vector3.Up*h*.5f,
                    _=>foot+ray*.36f+Vector3.Up*h
                };
                var mid=foot.Lerp(tip,.33f);
                if(motif is Motif.Wing or Motif.Petal) width*=1.7f;
                Strip(foot,mid,Vector3.Zero,width,Motion.Spark,seed,delay);
                Strip(mid,tip,width,Vector3.Zero,Motion.Spark,seed,delay);
            }
        }
        if(!peak) return;
        // The second strike breaks the seal in a distinct crossing flash.
        for(int k=0;k<8;k++)
        {
            var line=right*Mathf.Cos(k*Mathf.Pi/4)+up*Mathf.Sin(k*Mathf.Pi/4);
            var start=front*.81f;
            Strip(start,start+line*(k%2==0?1.34f:2.5f),line.Cross(front)*.12f,Vector3.Zero,
                Motion.Seal,birth:.24f,end:.73f);
        }
    }

    internal ArrayMesh Bake()
    {
        using var data=new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex]=points.ToArray();
        data[(int)Mesh.ArrayType.Color]=colors.ToArray();
        data[(int)Mesh.ArrayType.TexUV]=motion.ToArray();
        data[(int)Mesh.ArrayType.TexUV2]=timing.ToArray();
        data[(int)Mesh.ArrayType.Index]=indices.ToArray();
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
        return mesh;
    }

    internal const string ShaderCode="""
        shader_type spatial;
        render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
        uniform float phase = 0.;
        uniform float opacity = 1.;
        varying float brightness;
        vec2 turn(vec2 p,float a) {
            float c=cos(a), s=sin(a);
            return vec2(c*p.x-s*p.y,s*p.x+c*p.y);
        }
        void vertex() {
            float t=clamp((phase-UV2.x)/(UV2.y-UV2.x),0.,1.);
            float ease=1.-pow(1.-t,3.);
            float seed=UV.y;
            brightness=smoothstep(0.,.11,t)*(1.-smoothstep(.45,1.,t));
            if(UV.x<.5) { // Seal
                VERTEX*=.54+.46*ease;
                VERTEX.y+=t*.25;
            } else if(UV.x<1.5) { // Sweep
                VERTEX.xz=turn(VERTEX.xz,1.4*ease)*(.1+.9*smoothstep(0.,.56,t));
            } else if(UV.x<2.5) { // Trail
                brightness*=smoothstep(seed-.25,seed,t*2.)*(1.-smoothstep(seed+.3,seed+.95,t*2.));
            } else if(UV.x<3.5) { // Spark
                VERTEX.xz=turn(VERTEX.xz,(seed-.5)*ease)*(.22+.78*ease);
                VERTEX.y+=1.8*t*(1.-t)+t*seed;
            } else if(UV.x<4.5) { // Rain
                VERTEX.y+=3.8*(1.-ease)-.42*t;
            } else if(UV.x<5.5) { // Bite
                VERTEX.y+=seed*(1.-ease)*1.25;
                VERTEX.xz*=1.25-.51*ease;
            } else { // Orbit
                VERTEX.xz=turn(VERTEX.xz,seed*2.4*ease);
                VERTEX*=.68+.32*ease;
            }
        }
        void fragment() {
            ALBEDO=COLOR.rgb*1.32;
            EMISSION=COLOR.rgb*1.12;
            ALPHA=COLOR.a*brightness*opacity;
        }
        """;
}
