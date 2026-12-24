using Godot;

namespace Adventure;

public partial class Expedition
{
    Node3D? kilnArt;
    Actor? kilnIla;
    KilnStage kilnShown;

    void ResetKilnArt()
    {
        if(IsInstanceValid(kilnArt)&&!kilnArt!.IsQueuedForDeletion())
        {kilnArt.Hide();kilnArt.QueueFree();}
        kilnArt=null;kilnIla=null;
    }

    void RefreshKilnArt(float dt)
    {
        if(!KilnLive||j.Kiln is KilnStage.Offered or KilnStage.Read)
        {
            if(kilnArt!=null)ResetKilnArt();
            return;
        }
        if(!IsInstanceValid(kilnArt)||kilnShown!=j.Kiln)
        {
            ResetKilnArt();
            kilnShown=j.Kiln;
            kilnArt=new Node3D{Name="Kiln"+kilnShown};
            worldActors.AddChild(kilnArt);
            BuildKilnSeal(kilnArt,kilnShown);
        }
        if(kilnShown is not (KilnStage.Workshop or KilnStage.Beacon))return;
        var location=KilnIla(kilnShown);
        var offset=body.Position-location;
        if(offset.LengthSquared()>42*42)
        {
            if(kilnIla!=null)kilnIla.Root.Hide();
            return;
        }
        if(kilnIla==null)
        {
            bool teaching=kilnShown==KilnStage.Workshop;
            kilnIla=new Actor(kilnArt!,5,teaching?"Ila · Potter":"Ila · Beacon keeper",
                look:new Look(8,7,1,Pigment:5,Fabric:teaching?3:7,Accent:9,Skin:4,Female:true,Build:Look.Lean)){Pos=location};
            kilnIla.Rig.WeaponSocket.Hide();
            kilnIla.Tag.Modulate=new Color("f6d69b");kilnIla.Tag.VisibilityRangeEnd=17;
            kilnIla.Root.Hide();
        }
        if(!kilnIla.Root.Visible){kilnIla.Root.Show();kilnIla.Root.ResetPhysicsInterpolation();}
        if(Flat(offset).LengthSquared()>.1f)
            kilnIla.Root.Rotation=Vector3.Up*Mathf.LerpAngle(kilnIla.Root.Rotation.Y,Facing(offset),1-Mathf.Exp(-dt*9));
        kilnIla.Pose(WorldTime+.36f,dt,false);
    }

    // One batched, noncolliding enamel relief per state. The long print curls
    // away from the two straight comb cuts on the airborne reverse.
    static void BuildKilnSeal(Node3D root,KilnStage stage)
    {
        var mesh=new ImmediateMesh();
        var paint=new StandardMaterial3D{VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled};
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,paint);
        Color clay=new("472744"),ink=new("161a30"),gold=new("ffce76"),ice=new("aaeee6"),ivory=new("f8e5d1");
        void Face(Vector3 a,Vector3 b,Vector3 c,Color tint)
        {
            mesh.SurfaceSetColor(tint);mesh.SurfaceAddVertex(a);mesh.SurfaceAddVertex(b);mesh.SurfaceAddVertex(c);
        }
        void Strip(Vector3 a,Vector3 b,float width,Color tint)
        {
            var n=(b-a).Cross(Vector3.Back).Normalized()*width*.5f;
            Face(a+n,a-n,b-n,tint);Face(a+n,b-n,b+n,tint);
        }
        void Stamp(float offset,float size,bool reverse)
        {
            Vector3 P(float x,float y,float z=0)=>new Vector3(offset,0,0)+new Vector3(x,y,z)*size;
            Vector3 Edge(int i,float r,float depth)
            {
                float a=i*Mathf.Tau/36;
                float d=r*(1+.052f*Mathf.Cos(6*a));
                return P(Mathf.Cos(a)*d,Mathf.Sin(a)*d,depth);
            }
            for(int i=0;i<36;i++)
            {
                Face(P(0,0),Edge(i,.84f,0),Edge(i+1,.84f,0),i%6<3?clay:clay.Lightened(.05f));
                var a=Edge(i,.84f,0);var b=Edge(i+1,.84f,0);
                var c=Edge(i+1,1,.055f);var d=Edge(i,1,.055f);
                Face(a,b,c,i%3==0?gold:ink);Face(a,c,d,i%3==0?ivory:gold);
            }
            foreach(int sign in new[]{-1,1})
                Strip(P(sign*.39f,-.19f,.04f),P(sign*.39f,.28f,.04f),size*.118f,ice);
            Strip(P(0,-.55f,.04f),P(0,.31f,.04f),size*.102f,gold);
            if(reverse)
                for(int i=0;i<13;i++)
                {
                    Vector3 Curl(int n)=>P(.15f-.15f*Mathf.Cos(n*.36f),.31f+.15f*Mathf.Sin(n*.36f),.05f);
                    Strip(Curl(i),Curl(i+1),size*.095f,gold);
                }
        }
        Vector3 at;Basis frame=new(Vector3.Up.Cross(KilnFront),Vector3.Up,KilnFront);
        if(stage==KilnStage.Workshop)
        {
            at=KilnShop+new Vector3(0,2.19f,.46f);frame=Basis.Identity;
            foreach(int sign in new[]{-1,1})
            {
                Strip(new(sign*.92f,.26f,0),new(sign*.92f,.68f,-.14f),.035f,gold);
                Stamp(sign*.92f,.35f,sign>0);
            }
        }
        else if(stage==KilnStage.Beacon)
        {
            at=KilnGate-KilnFront*4.6f+Vector3.Up*14;
            Strip(new(-1.1f,1.7f,0),new(-1.8f,10.8f,-.4f),.12f,gold);
            Strip(new(1.1f,1.7f,0),new(3.8f,5.6f,-.4f),.12f,gold);
            Stamp(0,2.35f,true);
            for(int s=-1;s<=1;s++)
            {
                float l=s*.87f;
                Face(new(l-.28f,-1.88f,0),new(l+.28f,-1.88f,0),new(l+.31f,s==0?-6.4f:-5,.1f),s==0?gold:ice);
            }
        }
        else
        {
            bool air=stage==KilnStage.Foot;
            at=air?KilnHigh+Vector3.Up-KilnFront*3.3f:KilnSlab+Vector3.Up*.025f;
            if(!air)frame=new Basis(Vector3.Right,Vector3.Forward,Vector3.Up);
            Stamp(0,air?1.15f:.74f,air);
            var tag=Actor.Label(root,air?"◇ Reverse seal · Fly to 13 m":"◇ Kiln tile · Land here",air?1.75f:1.45f,ivory);
            tag.Position+=at;tag.VisibilityRangeEnd=52;tag.VisibilityRangeBegin=2;tag.FontSize=30;tag.NoDepthTest=false;
        }
        mesh.SurfaceEnd();
        root.AddChild(new MeshInstance3D{Name="Enamel",Mesh=mesh,Transform=new(frame,at),
            VisibilityRangeEnd=stage==KilnStage.Beacon?145:72,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }
}
