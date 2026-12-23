using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // The Shikai is recognizably a conventional katana. Complete Hypnosis
    // is illustrated by a transient shattering reflected image, NOT a blade
    // that physically breaks, a new attack, a Hogyoku form or a canon Bankai.
    const int KyokaShardCount=12;
    readonly List<(MeshInstance3D Piece,Vector3 Center)> kyokaVeil=[];
    StandardMaterial3D? kyokaPaint;

    void KyokaShikaiCanon(Forge sword)
    {
        var dark=new Color("242a2f");var green=new Color("44785d");
        var wrap=new Color("bdd1bb");var brass=new Color("bda46c");
        var gold=new Color("e0c78c");var steel=new Color("87949e");
        var pale=new Color("eaece3");
        // Gold hexagonal guard with a restrained green wrapped grip.
        // This is authored from scratch, not a model extracted from the show.
        sword.Stroke(new(0,-.31f,0),new(0,.145f,0),.046f,.047f,dark,green,Vector3.Right);
        for(int i=0;i<6;i++)
        {
            float y=.095f-i*.061f;
            sword.Arc(new(0,y,0),Vector3.Right*.05f,Vector3.Back*.049f,.008f,green,count:12);
            foreach(int s in new[]{-1,1})
                sword.Stroke(new(s*.049f,y-.025f,-.022f),new(s*.05f,y+.025f,.022f),.008f,.008f,wrap,green,Vector3.Back);
        }
        sword.Arc(new(0,-.307f,0),Vector3.Right*.046f,Vector3.Back*.046f,.014f,gold,count:12);
        Vector3 G(int i)=>new(.103f*Mathf.Cos(Mathf.Tau*i/6),.15f,.133f*Mathf.Sin(Mathf.Tau*i/6));
        for(int i=0;i<6;i++)
        {
            sword.Stroke(G(i),G(i+1),.028f,.028f,brass,gold,Vector3.Up);
            sword.Stroke(new(0,.15f,0),G(i),.024f,.024f,brass,gold,Vector3.Up);
        }
        var start=new Vector3(0,.178f,0);float w=.049f;
        for(int i=1;i<=16;i++)
        {
            float t=i/16f;
            var end=new Vector3(0,.178f+1.36f*t,.09f*t*t);
            float v=.049f*(1-.16f*t)*(1-Mathf.SmoothStep(.77f,1,t));
            sword.Stroke(start,end,w,v,steel,pale,Vector3.Right);
            var normal=Vector3.Right.Cross(end-start).Normalized();
            sword.Stroke(start+normal*w*.81f,end+normal*v*.81f,w*.17f,v*.17f,pale,pale,Vector3.Right);
            start=end;w=v;
        }

        // At rest only a faint low water-line remains around the wielder.
        // No permanent orbiting chunks, and no giant hoop through the blade.
        var water=new Forge();
        water.Arc(default,Vector3.Right*.57f,Vector3.Back*.57f,.007f,new("627f8d"),.35f,2.1f,30);
        water.Arc(Vector3.Up*.018f,Vector3.Right*.72f,Vector3.Back*.72f,.006f,new("a9ccd0"),3.30f,1.92f,30);
        CanonMountedPart(water,actor.Root,"Canon_Kyoka_WaterTrace");

        kyokaPaint=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled,
            VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,AlbedoColor=Colors.White};

        // Mirror is in the plane of the live sword, slightly offset from the
        // solid steel. An uneven set of closed wedges fractures outward once.
        var center=new Vector3(.12f,.82f,.015f);
        Vector3 Rim(int i)
        {
            float a=Mathf.Tau*(i%KyokaShardCount)/KyokaShardCount;
            float factor=1f+.095f*Mathf.Sin(i%KyokaShardCount*2.31f);
            return center+new Vector3(0,Mathf.Cos(a)*.69f*factor,Mathf.Sin(a)*.37f*factor);
        }
        for(int i=0;i<KyokaShardCount;i++)
        {
            Vector3 a=center,b=Rim(i),c=Rim(i+1);
            Vector3 origin=(a+b+c)/3f;
            Vector3 mid=b.Lerp(c,.54f);
            var points=new[]{a-origin,b-origin,mid-origin,a-origin,mid-origin,c-origin};
            Color shade=i%2==0?new("96c1d0"):new("4c7186");
            using var data=new Godot.Collections.Array();
            data.Resize((int)Mesh.ArrayType.Max);
            data[(int)Mesh.ArrayType.Vertex]=points;
            data[(int)Mesh.ArrayType.Color]=new[]{shade,shade,new Color("d7e8eb"),
                shade,new Color("d7e8eb"),shade};
            var mesh=new ArrayMesh();mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
            var part=new MeshInstance3D{Name=$"Canon_Kyoka_Veil_{i:D2}",Mesh=mesh,
                MaterialOverride=kyokaPaint,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
                VisibilityRangeEnd=34};
            root.AddChild(part);part.Hide();
            kyokaVeil.Add((part,origin));
        }
    }

    void ClearKyokaVeil()
    {
        foreach(var (piece,_) in kyokaVeil)
        {
            if(!GodotObject.IsInstanceValid(piece))continue;
            piece.Hide();piece.QueueFree();piece.GetParent()?.RemoveChild(piece);
        }
        kyokaVeil.Clear();kyokaPaint=null;
    }

    // Re-evaluated after actual skeleton pose, so shards never lag behind
    // the physical blade. Late party join never replays this reveal.
    internal void UpdateKyokaVeil()
    {
        if(kyokaPaint==null)return;
        bool live=!Ending&&weapon.Visible&&elapsed>=.17f&&elapsed<.76f;
        float fly=Mathf.SmoothStep(.25f,.67f,elapsed);
        float fade=Mathf.SmoothStep(.17f,.24f,elapsed)*(1-Mathf.SmoothStep(.53f,.76f,elapsed));
        kyokaPaint.AlbedoColor=new Color(1,1,1,fade*.62f);
        var origin=new Vector3(.12f,.82f,.015f);
        for(int i=0;i<kyokaVeil.Count;i++)
        {
            var (piece,center)=kyokaVeil[i];
            piece.Visible=live;
            if(!live)continue;
            Vector3 outward=(center-origin).Normalized();
            var pos=center+outward*(fly*(.48f+.05f*(i%3)))+
                Vector3.Right*(fly*(i%2==0?.19f:-.14f));
            var rot=new Basis(Vector3.Up,fly*(i%2==0?.95f:-1.1f))*
                new Basis(Vector3.Right,fly*(.75f+i*.07f));
            piece.GlobalTransform=weapon.GlobalTransform*new Transform3D(rot,pos);
        }
    }
}
