using Godot;
using BleachRpg.GodotGame.Audio;

namespace Adventure;

public partial class Expedition
{
    Actor keeper=null!,worker=null!;
    Actor? recruit;
    Node3D rescueLight=null!;
    ShaderMaterial dangerInk=null!;
    bool lastCalm;
    int lastField=-1;

    void BuildFieldArt()
    {
        lastCalm=false;
        lastField=-1;
        var ink=new Shader { Code="""
            shader_type spatial;
            render_mode unshaded,cull_disabled,depth_draw_never;
            uniform bool alarm=false;
            void fragment(){
                vec2 v=UV*2.0-1.0;
                float r=length(v);
                if(r>1.0)discard;
                float a=atan(v.y,v.x);
                float t=TIME*(alarm?2.3:1.25);
                float rim=smoothstep(.84,.995,r);
                float strokes=step(.988,r)+step(abs(.939-r),.004);
                float notch=abs(fract(a*3.819719+t*.06)-.5);
                float marks=step(abs(.964-r),.013)*step(notch,.06);
                float wave=.5+.5*cos(36.0*r-t*2.0+sin(a*6.0));
                float plume=smoothstep(.62,.98,r)*pow(.5+.5*cos(a*18.0-t),4.0);
                vec3 tint=alarm?vec3(1.,.072,.026):vec3(.02,.87,.68);
                ALBEDO=mix(tint,vec3(1.),.48*marks+.14*strokes);
                EMISSION=tint*(strokes+marks+plume*.35);
                ALPHA=clamp(.022+rim*(.35+.12*sin(t))+strokes*.87+marks+plume*.21+wave*.052,0.,1.);
            }
            """ };
        ShaderMaterial GroundMark(FieldSite site,bool hostile)
        {
            var mark=new ShaderMaterial{Shader=ink};
            mark.SetShaderParameter("alarm",hostile);
            worldActors.AddChild(new MeshInstance3D{
                Position=Center(site)+Vector3.Up*.105f,
                Mesh=new PlaneMesh{Size=Vector2.One*site.Radius*2,Material=mark},
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=76});
            return mark;
        }
        dangerInk=GroundMark(District.Danger,true);
        GroundMark(District.Haven,false);
        Actor Resident(FieldSite place,string name,Look look)
        {
            var a=new Actor(worldActors,j.Realm switch{1=>1,2=>5,_=>0},name,look:look){Pos=Center(place)};
            a.Tag.Modulate=new("bfffea");
            a.Tag.VisibilityRangeEnd=19;
            a.Rig.WeaponSocket.Hide();
            a.Root.Hide();
            return a;
        }
        keeper=Resident(District.Haven,District.Keeper,new Look(2,6,0,Pigment:j.Realm+1,Fabric:2,Accent:10,Female:true));
        worker=Resident(District.Station,District.Worker,new Look(6,6,1,Pigment:4,Fabric:7,Accent:2,Female:j.Realm>0));
        recruit=j.Realm==1?Resident(District.Haven,"",new Look(7,7,2,Pigment:0,Fabric:0,Accent:7)):null;
        rescueLight=new Node3D{Position=Center(District.Danger),Visible=false};
        worldActors.AddChild(rescueLight);
        var tint=new Color("9afff2");
        var flame=new MeshInstance3D{Position=Vector3.Up*1.15f,Mesh=new SphereMesh{Radius=.15f,Height=.5f,Material=Glow(tint)}};
        rescueLight.AddChild(flame);
        BuildTransmissionCache();
        BuildMawChoice();
        BuildWatchLantern();
        rescueLight.AddChild(new CpuParticles3D{Position=Vector3.Up*.85f,Amount=36,Lifetime=2.1f,
            EmissionShape=CpuParticles3D.EmissionShapeEnum.Sphere,EmissionSphereRadius=.36f,
            Direction=Vector3.Up,Gravity=Vector3.Up*.16f,Spread=35,InitialVelocityMin=.2f,InitialVelocityMax=.8f,
            Mesh=new BoxMesh{Size=new(.035f,.068f,.035f),Material=Glow(tint)}});
        Actor.Label(rescueLight,"◇   "+District.Recovery,2.45f,tint).VisibilityRangeEnd=20;
    }

    void TickDistrictLife(float dt)
    {
        TickTravelers(dt);
        TickOrreryCalibration(dt);
        TickTransmission(dt);
        RefreshMawRemembrance();
        RefreshWatchLantern();
        void Tend(Actor person,FieldSite place,float phase,float aisle=0)
        {
            var home=Center(place)+Vector3.Back*aisle;
            if(body.Position.DistanceSquaredTo(home)>55*55){
                if(person.Root.Visible)person.Root.Hide();
                return;
            }
            bool first=!person.Root.Visible;
            float t=WorldTime+phase;
            var from=body.Position-person.Pos;
            var walk=home+Vector3.Right*(2.2f*Mathf.Clamp(1.5f*Mathf.Sin(t*.34f),-1,1));
            var delta=walk-person.Pos;
            bool greeting=from.LengthSquared()<12;
            bool moving=!greeting&&delta.Length()>.04f;
            if(moving)person.Pos=person.Pos.MoveToward(walk,dt*1.2f);
            var dir=greeting?Flat(from):moving?delta:j.Realm==2?Vector3.Forward:Vector3.Back;
            if(dir.LengthSquared()>.0001f)
                person.Root.Rotation=Vector3.Up*Mathf.LerpAngle(person.Root.Rotation.Y,Facing(dir),first?1:dt*7);
            person.LocalMotion=moving?Vector3.Forward*1.2f:Vector3.Zero;
            if(first){person.Root.Show();person.Root.ResetPhysicsInterpolation();}
            person.Pose(t,dt,moving);
        }
        Tend(keeper,District.Haven,0);
        Tend(worker,District.Station,6);
        if(recruit!=null&&j.HasDeed(1))Tend(recruit,District.Haven,10,-3.85f);
        bool calm=Calm;
        if(calm!=lastCalm){
            lastCalm=calm;
            dangerInk.SetShaderParameter("alarm",!calm);
            if(body.Position.DistanceSquaredTo(Center(District.Danger))<26*26){
                Pulse(Center(District.Danger)+Vector3.Up*.2f,11,calm?cyan:ember,.85f);
                Notify(!calm?"Guards have returned":j.HasDeed(1)?"Guards down   ·   Rest in the circle":"Guards down   ·   Approach the center");
            }
        }
        TickMawBasinArt();
        bool show=calm&&!j.HasDeed(1)&&body.Position.DistanceSquaredTo(Center(District.Danger))<54*54;
        if(rescueLight.Visible!=show)rescueLight.Visible=show;
        if(show)rescueLight.Position=Center(District.Danger)+Vector3.Up*(.18f*Mathf.Sin(WorldTime*2));
        int current=InDanger(body.Position)?(calm?1:2):Within(body.Position,District.Haven)?1:0;
        if(current!=lastField){
            lastField=current;
            if(current!=0){
                audio.Play(current==1?AnimeSfxKind.KidoChime:AnimeSfxKind.BeamRoar,current==1?1.21f:.68f,-10);
                Pulse(body.Position,.96f,current==1?cyan:ember,.5f);
            }
        }
    }
}
