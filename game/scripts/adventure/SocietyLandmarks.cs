using Godot;

namespace Adventure;

public partial class WorldArt
{
    // The leading edge curves upward at each corner, with a darker lip and
    // a bright ridge cap. A frustum hull matches the four walkable roof faces.
    private readonly Dictionary<(float W,float D,float H),ConvexPolygonShape3D> tiledRoofs=[];
    private void TileRoof(float x,float y,float z,float w,float d,float rise,bool formal,bool court=false)
    {
        B(x,y-.34f,z,w-.86f,.46f,d-.86f,Soot);
        B(x,y-.235f,z,w-.33f,.105f,d-.33f,Beam);
        B(x,y-.08f,z,w,.26f,d,"252e43");
        // Align the four-sided mesh to the eaves *before* stretching. Otherwise
        // rectangular roofs go askew and the ridge beams visibly float.
        var roof=_district*Basis.FromScale(new(w*1.4142f,rise,d*1.4142f))*new Basis(Vector3.Up,Mathf.Pi/4);
        var origin=_district*new Vector3(lotX+x,y+rise*.5f,lotZ+z);
        if(court&&CourtTiledRoofArt.Enabled)
        {
            var key=(w,d,rise);
            if(!courtRoofTiles.TryGetValue(key,out var group))courtRoofTiles[key]=group=[];
            group.Add(new Transform3D(_district,_district*new Vector3(lotX+x,y,lotZ+z)));
        }
        else _instances[3].Add((new Transform3D(roof,origin),new Color("40516c").SrgbToLinear()));
        B(x,y+rise,z,w*.44f,.22f,d*.44f,Jet);
        RoofCollider(x,y,z,w,d,rise);
        // Paired mortised beams pass through the hall. Each projecting end
        // exposes a square brass pin beneath the outer row of tiles.
        if(formal)
        {
            for(int i=-2;i<=2;i++)
            {
                float u=x+i*(w-2.5f)*.223f, v=z+i*(d-2.5f)*.223f;
                B(u,y-.51f,z,.32f,.24f,d-.36f,"af7440");
                B(x,y-.51f,v,w-.36f,.24f,.32f,"af7440");
                B(u,y-.75f,z,.45f,.29f,d-1.24f,"502829");
                B(x,y-.75f,v,w-1.24f,.29f,.45f,"502829");
                B(u,y-.52f,z,.171f,.15f,d-.28f,Brass);
                B(x,y-.52f,v,w-.28f,.15f,.171f,Brass);
            }
            B(x,y-.35f,z,w-.74f,.054f,d-.74f,"a26538");
        }
        for(int s=-1;s<=1;s+=2)
        for(int t=-1;t<=1;t+=2)
        {
            var tip=new Vector3(x+s*w*.5f,y+.12f,z+t*d*.5f);
            L(new(x+s*w*.21f,y+rise,z+t*d*.21f),tip,.25f,Jet);
            if(!formal) continue;
            L(new(x+s*w*.21f,y+rise+.14f,z+t*d*.21f),tip+Vector3.Up*.13f,.089f,"777680");
            var horn=tip+new Vector3(s*.34f,.31f,t*.34f);
            L(tip,horn,.41f,Jet);
            L(horn,horn+Vector3.Up*.28f,.27f,Brass);
            // A rising fascia fills the space below the flared corner. Use
            // the existing timber batch, even for the compound mitre cuts.
            RoundedCorner(tip,horn,new(s,0,0));
            RoundedCorner(tip,horn,new(0,0,t));
        }
    }

    // Only the explicit central hall call sites queue roof skins. The
    // queue never touches vanilla outskirts or the separately sculpted gate.
    private readonly Dictionary<(float W,float D,float Rise),List<Transform3D>> courtRoofTiles=[];
    private void FinishCourtRoofTiles()
    {
        CourtTiledRoofArt.Mount(_solid,courtRoofTiles);
        courtRoofTiles.Clear();
    }

    // Identical original convex roof hull, also used by the sculpted
    // perimeter gate. All ordinary halls retain the same geometry and order.
    private void RoofCollider(float x,float y,float z,float w,float d,float rise)
    {
        if(!tiledRoofs.TryGetValue((w,d,rise),out var shape))
        {
            Vector3[] points=new Vector3[8];
            for(int i=0;i<8;i++)
            {
                float half=i<4?.5f:.21f;
                points[i]=new((i%2==0?-w:w)*half,i<4?-.14f:rise,((i/2)%2==0?-d:d)*half);
            }
            tiledRoofs[(w,d,rise)]=shape=new ConvexPolygonShape3D{Points=points};
        }
        _solid.AddChild(new CollisionShape3D{Shape=shape,
            Transform=new(_district,_district*new Vector3(lotX+x,y,lotZ+z))});
    }

    private void RoundedCorner(Vector3 tip,Vector3 horn,Vector3 axis)
    {
        var start=tip-axis*3.12f-Vector3.Up*.23f;
        var a=start;
        for(int i=1;i<=3;i++)
        {
            float f=i/3f;
            var b=start+axis*(f*3.12f)+(horn-tip+Vector3.Up*.23f)*(f*f);
            var edge=(b-a).Normalized();
            var inward=edge.Cross(Vector3.Up).Normalized();
            var frame=new Basis(edge,inward.Cross(edge),inward);
            Piece(0,(a+b)*.5f+new Vector3(lotX,0,lotZ),new((a-b).Length()+.04f,.29f,.54f),"242c3c",frame);
            a=b;
        }
    }

    private void Hall(float x,float z,float w,float d,int stories,bool formal,bool court=false)
    {
        string trim=formal?"943d2b":Beam;
        for(int floor=0;floor<stories;floor++)
        {
            float y=floor*6;
            float width=w-floor*1.85f, depth=d-floor*1.67f;
            B(x,y+2.51f,z,width,5.02f,depth,formal?Chalk:Rice,true);
            B(x,y+.48f,z,width+.29f,.96f,depth+.29f,Shale);
            B(x,y+2.93f,z,width+.14f,2.04f,depth-1.5f,Soot);
            B(x,y+2.93f,z,width-1.5f,2.04f,depth+.14f,Soot);
            for(int j=-2;j<=2;j++)
            {
                LitPanel(x+width*.17f*j,y+2.94f,z,width*.14f,1.69f,depth+.21f,"ffdc9e");
                LitPanel(x,y+2.94f,z+depth*.17f*j,width+.21f,1.69f,depth*.14f,"f3cd98");
            }
            B(x,y+3.22f,z,width+.31f,.11f,depth+.31f,Beam);
            B(x,y+1.04f,z,width+.36f,.11f,depth+.36f,"56413b");
            B(x,y+1.9f,z,width+.39f,.16f,depth+.39f,Beam);
            B(x,y+3.91f,z,width+.48f,.19f,depth+.48f,Soot);
            B(x,y+4.43f,z,width+1.74f,.29f,depth+1.74f,Beam);
            for(int s=-1;s<=1;s+=2)
            {
                B(x+s*(width*.5f-.4f),y+2.58f,z,.59f,5,depth+.62f,trim);
                B(x,y+2.58f,z+s*(depth*.5f-.4f),width+.62f,5,.59f,trim);
                B(x+s*width*.3f,y+2.54f,z,.28f,5.08f,depth+.47f,Beam);
                B(x+s*width*.3f,y+4.38f,z,1.51f,.43f,depth+1.79f,trim);
                B(x,y+2.54f,z+s*depth*.3f,width+.47f,5.08f,.28f,Beam);
                B(x,y+4.38f,z+s*depth*.3f,width+1.79f,.43f,1.51f,trim);
                B(x+s*(width*.5f-.4f),y+4.01f,z,.85f,.22f,depth+.99f,Beam);
                B(x,y+4.01f,z+s*(depth*.5f-.4f),width+.99f,.22f,.85f,Beam);
                B(x+s*(width*.5f-.4f),y+1.01f,z,.64f,.12f,depth+.69f,"aa7040");
                B(x,y+1.01f,z+s*(depth*.5f-.4f),width+.69f,.12f,.64f,"aa7040");
            }
            TileRoof(x,y+5.16f,z,width+3.33f,depth+3.33f,2.26f,formal,court);
        }
        float front=z+d*.5f;
        B(x,1.86f,front+.31f,4.76f,3.72f,.44f,Beam);
        for(int j=-4;j<=4;j++) B(x+j*.47f,1.85f,front+.57f,.428f,3.45f,.15f,j%2==0?"64332a":"6e382c");
        B(x,2.05f,front+.7f,4.7f,.19f,.14f,Soot);
        B(x,.44f,front+.68f,4.7f,.22f,.12f,Soot);
        B(x,3.49f,front+.68f,4.7f,.22f,.12f,Soot);
        B(x,4.18f,front+.96f,6.73f,.31f,2.64f,Shale,false,.18f);
        for(int s=-1;s<=1;s+=2)
        {
            B(x+s*2.28f,1.93f,front+.54f,.38f,3.86f,.49f,trim);
            B(x+s*2.28f,.33f,front+.54f,.45f,.66f,.54f,Jet);
            B(x+s*2.28f,3.7f,front+.83f,.58f,.29f,1.25f,Beam);
            B(x+s*.30f,2.05f,front+.77f,.27f,.47f,.077f,"976135");
            L(new(x+s*.30f,1.86f,front+.85f),new(x+s*.30f,2.24f,front+.85f),.13f,Brass);
            L(new(x+s*2.89f,2.64f,front+1),new(x+s*2.89f,3.79f,front+1),.63f,Red);
            LitPanel(x+s*2.89f,3.22f,front+1,.65f,.51f,.65f,"ffe0a0");
            if(formal && stories>=3)
            {
                float anchor=x+s*4.91f;
                B(anchor,4.27f,front+.63f,.2f,.21f,1.32f,Beam);
                Standard(anchor,4.13f,front+1.12f,3.01f,stories%2==0?"703440":"243d57");
            }
        }
        if(stories<3)return;
        float top=stories*6+1.72f;
        L(new(x,top,z),new(x,top+7,z),.34f,Brass);
        for(int i=0;i<6;i++)
            L(new(x,top+i*.78f,z),new(x,top+.32f+i*.78f,z),2.82f-i*.33f,Brass);
    }

    private void Enclosure(bool gate,int direction)
    {
        // One block owns the entire thickness of the wall at the inner seam.
        // Narrow posterns leave the secondary road grid open at ground level.
        const float edge=-61;
        string silk=direction switch {0=>"355e70",1=>"914549",2=>"845b37",_=>"677246"};
        for(int s=-1;s<=1;s+=2)
        {
            float mid=s*38;
            B(mid,10,edge,52,20,5.8f,Chalk,true);
            B(mid,2,edge,52,4,6.26f,Shale);
            B(mid,4.28f,edge,52,.54f,6.06f,Mortar);
            B(mid,18.95f,edge,52,.51f,6.37f,Beam);
            B(mid,20.14f,edge,52,.94f,7.41f,Jet);
            B(mid,20.91f,edge,52,.77f,5.91f,Shale);
            for(int j=0;j<6;j++)
            {
                float u=s*(15+j*8);
                B(u,10,edge,.25f,20,5.98f,Mortar);
                B(u,20.44f,edge,.76f,1.57f,7.6f,Jet);
                B(u,2.06f,edge,.12f,4.11f,6.35f,Jet);
            }
            if(!gate)continue;
            float x=14.45f*s;
            if(SeireiteiGateArt.Enabled)
            {
                // Retain the exact original tower box and roof hull, in
                // the same order, before the unchanged standards/lantern.
                Collider(new(lotX+x,14,lotZ+edge),new(8,28,10.5f));
                RoofCollider(x,28,edge,11,13,2.8f);
            }
            else
            {
                B(x,14,edge,8,28,10.5f,Chalk,true);
                B(x,2.55f,edge,8.55f,5.1f,10.89f,Jet);
                B(x,26,edge,8.42f,2.78f,10.98f,Vermilion);
                TileRoof(x,28,edge,11,13,2.8f,true);
            }
            Standard(x,23,edge+5.61f,13.3f,silk);
            Standard(x,23,edge-5.61f,13.3f,silk);
            StoneLamp(x,-52);
        }
        if(!gate)return;
        if(SeireiteiGateArt.Enabled)
        {
            Collider(new(lotX,21.72f,lotZ+edge),new(23,6.71f,7.1f));
            RoofCollider(0,25.44f,edge,24,10,2.87f);
            SeireiteiGateArt.Mount(_solid,new Transform3D(_district,_district*new Vector3(lotX,0,lotZ+edge)),silk);
            return;
        }
        B(0,21.72f,edge,23,6.71f,7.1f,Shale,true);
        B(0,19.13f,edge,23,.66f,8.28f,Vermilion);
        B(0,23.51f,edge,23,.42f,8.51f,Brass);
        TileRoof(0,25.44f,edge,24,10,2.87f,true);
        for(int j=-3;j<=3;j++) B(j*3.07f,21.58f,edge,.44f,3.74f,7.54f,Beam);
        for(int s=-1;s<=1;s+=2)
        {
            B(0,21.59f,edge+s*4,4.28f,4.4f,.49f,Brass);
            B(0,21.59f,edge+s*4.28f,4.01f,4.17f,.21f,Jet);
            Crest(0,21.59f,edge+s*4.51f,1.83f,Brass);
        }
    }

    private void ExecutionHill()
    {
        Lot(-35,-104);
        B(0,8.74f,0,23.8f,17.48f,23.8f,"808895",true);
        B(0,17.66f,0,24.91f,.68f,24.91f,"d7b18a",true);
        B(0,17.14f,0,24.76f,.39f,24.76f,Shale);
        B(0,16.73f,0,24.38f,.46f,24.38f,"8c8175");
        B(0,16.41f,0,24.21f,.17f,24.21f,"605a58");
        B(0,1.05f,.3f,24.89f,2.1f,24.89f,Shale);
        B(0,2.16f,.3f,24.87f,.15f,24.88f,"8c8175");
        // A battered ashlar revetment. The projecting courses stay within
        // the old buttress footprint and clear of the western ascent.
        for(int i=-5;i<=5;i++)
        {
            float d=11.66f+townRoll.NextSingle()*.056f;
            Piece(0,new(lotX+i*2.1f,8.26f,lotZ+d),new(2.08f,16.48f,1.05f),
                Tone("888a97","848995","8a8e9b"),new Basis(Vector3.Right,-.045f));
            Piece(0,new(lotX+d,8.26f,lotZ+i*2.1f),new(1.05f,16.48f,2.08f),
                Tone("868998","848795","8b8d9b"),new Basis(Vector3.Back,.045f));
            if(i%2!=0) continue;
            B(i*2.1f,16.35f,12,.83f,1.05f,.83f,Shale);
            B(12,16.35f,i*2.1f,.83f,1.05f,.83f,Shale);
            B(i*2.1f,16.58f,12,.98f,.31f,.97f,"a57043");
            B(12,16.58f,i*2.1f,.97f,.31f,.98f,"a57043");
        }
        // Broad covered ascent on the west slope, beginning at (-49,-76).
        const float run=28, rise=18;
        var slope=new Basis(Vector3.Right,Mathf.Atan2(rise,run));
        _solid.AddChild(new CollisionShape3D{
            Shape=new BoxShape3D{Size=new(4.44f,.24f,Mathf.Sqrt(run*run+rise*rise))},
            Transform=new(slope,new Vector3(lotX-14.2f,9,lotZ+14)-slope.Y*.12f)});
        for(int i=0;i<80;i++)
        {
            float h=(i+.5f)*rise/80;
            B(-14.2f,h/2,(79.5f-i)*run/80,4.4f,h,.353f,i%4==0?"ccae91":"efd5ae");
        }
        B(-14.2f,9,-2.04f,4.61f,18,4.12f,"ba9c7d",true);
        L(new(-16.29f,1,28),new(-16.29f,19,0),.14f,Beam);
        for(int i=0;i<11;i++) B(-16.29f,i*1.8f+.5f,28-i*2.8f,.17f,1,.17f,Beam);
        bool sculpt=SokyokuSummitArt.Enabled;
        for(int s=-1;s<=1;s+=2)
        {
            StoneLamp(5*s,15.7f);
            if(sculpt)Collider(new(lotX+6*s,31,lotZ-5),new(1.92f,26,2.21f));
            else
            {
                B(6*s,31,-5,1.92f,26,2.21f,"776251",true);
                B(6*s,19,-5,2.55f,2,2.74f,Jet);
                B(6*s,42.13f,-5,2.01f,1.01f,2.32f,Jet);
                B(6*s,44,-5,2.07f,.33f,2.36f,Brass);
                B(6*s,20.19f,-5,2.39f,.41f,2.62f,"ae7847");
                B(6*s,37.64f,-5,2.49f,.89f,2.74f,Soot);
                B(6*s,39,-5,2.78f,2.02f,2.61f,Jet);
                B(6*s,39,-5,2.01f,2.16f,2.76f,"8e4a31");
                L(new(6*s,39,-6.51f),new(6*s,39,-3.49f),.72f,Brass);
            }
            L(new(6*s,34,-5),new(8.92f*s,18.2f,-10),.17f,Jet);
            L(new(6*s,34,-5),new(8.92f*s,18.2f,9),.17f,Jet);
        }
        if(sculpt)
        {
            Collider(new(lotX,39,lotZ-5),new(18,1.7f,2.3f));
            SokyokuSummitArt.Mount(_solid,new Transform3D(_district,_district*new Vector3(lotX,0,lotZ)));
        }
        else
        {
            B(0,39,-5,18,1.7f,2.3f,"685144",true);
            B(0,39,-3.8f,15,.21f,.14f,Jet);
            L(new(0,18,5),new(0,47,5),.49f,Jet);
            L(new(0,44,5),new(0,47,5),.82f,Brass);
            Piece(4,new(lotX,49.8f,lotZ+5),new(2.81f,6,1.32f),Chalk,new Basis(Vector3.Right,Mathf.Pi));
            for(int i=-4;i<=4;i++)
                B(i*1.6f,38.03f,-3.63f,.41f,1.97f,.078f,Chalk,false,.2f);
        }
    }
}
