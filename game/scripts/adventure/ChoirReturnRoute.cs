using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        // 1 first warning; 2 first exit earned; 3 second placed;
        // 4 second return earned; 5 third placed at first memory.
        public int ChoirReturnStage;
        public Vector3 ChoirFirstMemory;
        public float ChoirBreathUntil;
        public Node3D? ChoirMemoryMark;

        public void ClearChoirRoute()
        {
            ChoirMemoryMark?.QueueFree();
            ChoirMemoryMark=null;
            ChoirReturnStage=0;
            ChoirFirstMemory=Vector3.Zero;
            ChoirBreathUntil=0;
        }
    }

    bool ChoirReturnOwner(Foe f)=>j.Realm==2&&!Online&&!OnlineBusy&&!PartyJoined&&PartyMembers.Count<=1&&
        !duel&&!inDojo&&!j.OpeningActive&&!ContractActive&&!RaidActive&&!WarActive&&
        f.Boss&&f.Hp>0&&f.SignatureUntil==0&&life>0&&foes.Contains(f)&&Engaged(f);

    bool ChoirReturnGround(Foe f)=>ChoirReturnOwner(f)&&!Participating&&!InFlight&&
        !f.A.InAir&&!f.A.Flying&&body.Position.Y<.8f&&f.A.Pos.Y<.8f&&ClearTownPath(f.A.Pos,body.Position);

    void BeginChoirReturnNote(Foe f,int note,Vector3 center)
    {
        if(!ChoirReturnGround(f)){f.ClearChoirRoute();return;}
        if(note==1)
        {
            f.ClearChoirRoute();
            f.ChoirFirstMemory=center;
            f.ChoirReturnStage=1;
            return;
        }
        float gap=Flat(center-f.ChoirFirstMemory).Length();
        if(note==2&&f.ChoirReturnStage==2&&gap is >=2.6f and <=4.8f)
        {
            f.ChoirReturnStage=3;
            return;
        }
        if(note==3&&f.ChoirReturnStage==4&&gap<=.8f)
        {
            f.ChoirReturnStage=5;
            // Never label a live third danger circle as safe.
            f.ChoirMemoryMark?.QueueFree();
            f.ChoirMemoryMark=null;
            return;
        }
        f.ClearChoirRoute();
    }

    void ResolveChoirReturnNote(Foe f,Vector3 center,bool inside,float before)
    {
        if(f.ChoirReturnStage==0)return;
        // Only a real ground exit from the actual committed circle. A
        // guard, iframe, jump or unrelated reaction inside cannot count.
        if(!ChoirReturnGround(f)||inside||life<before)
        {
            f.ClearChoirRoute();
            return;
        }
        if(f.ChoirReturnStage==1&&Flat(body.Position-center).Length()>=2.6f)
        {
            f.ChoirReturnStage=2;
            var root=new Node3D{Name="ChoirSpentFirstMemory",Position=f.ChoirFirstMemory+Vector3.Up*.095f};
            worldActors.AddChild(root);f.ChoirMemoryMark=root;
            root.AddChild(new MeshInstance3D{
                Mesh=new TorusMesh{InnerRadius=.62f,OuterRadius=.72f,Rings=24,RingSegments=6},
                MaterialOverride=Glow(new Color("9bdac7")),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
            var text=Actor.Label(root,"FIRST ECHO · RETURN",.42f,new Color("b3e7d7"));
            text.FontSize=30;text.VisibilityRangeEnd=18;
            return;
        }
        if(f.ChoirReturnStage==3&&Flat(body.Position-f.ChoirFirstMemory).Length()<=.8f)
        {
            f.ChoirReturnStage=4;
            return;
        }
        if(f.ChoirReturnStage==5)
        {
            f.ClearChoirRoute();
            float rest=GuardianAttack.For(GuardianMove.Pounce).Recovery;
            f.ChoirBreathUntil=time+rest;
            f.Delay=Mathf.Max(f.Delay,rest);
            BossMotion(f,Vector3.Zero);
            f.A.Tag.Text="CHORUS BROKEN";
            Notify("Chorus broken · Attack during its breath");
            return;
        }
        f.ClearChoirRoute();
    }

    string? ChoirReturnHint(Foe f)
    {
        if(!ChoirReturnOwner(f)||f.Echo is not {} mark)return null;
        var center=mark.Position-Vector3.Up*.085f;
        string? cue=f.ChoirReturnStage switch
        {
            1=>Flat(body.Position-center).Length()>=2.6f?"Hold outside for the return route":"Step about 3 m out",
            3=>Flat(body.Position-f.ChoirFirstMemory).Length()<=.8f?"Hold at first echo":"Return to mint echo",
            5=>InsideBlast(body.Position,center,f.EchoRadius,false)?"Leave the third ring":"Hold outside to break chorus",
            _=>null
        };
        if(cue==null)return null;
        int note=f.ChoirReturnStage==1?1:f.ChoirReturnStage==3?2:3;
        return $"Bone Choir · {note}/3 · {cue} · {Mathf.Max(0,f.EchoEnd-time):0.0}s";
    }
}
