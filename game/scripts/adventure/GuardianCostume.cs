using Godot;

namespace Adventure;

// Motifs follow the same realm and world clock on the host and replicas.
internal sealed partial class Actor
{
    Node3D[] ornaments=[];

    public void DressGuardian(int realm)
    {
        var bronze=Dye(new("df923d"),kind:3);
        var bone=Dye(new("ead9bb"),kind:4);
        var jet=Dye(new("20162f"));
        var light=Dye(new Color(realm switch {0=>"ffbb43",1=>"e191ff",_=>"46fff1"}),true);
        ornaments=new Node3D[realm==1 ? 8 : 3];
        for(int i=0;i<ornaments.Length;i++)
        {
            var piece=ornaments[i]=new Node3D();
            Root.AddChild(piece);
            if(realm==0)
            {
                // Three weighted bells, each with two bands and a pendant.
                Part(piece,bronze,Shape(new(.02f,.01f,.01f),new(-.08f,.12f,.12f),new(-.3f,.15f,.15f),
                    new(-.4f,.23f,.23f),new(-.42f,.19f,.19f)),default);
                Part(piece,jet,new CylinderMesh{TopRadius=.195f,BottomRadius=.195f,Height=.02f},new(0,-.42f,0));
                foreach(float y in new[]{-.24f,-.36f}){
                    float r=y<-.3f?.197f:.15f;
                    Part(piece,light,new TorusMesh{InnerRadius=r-.02f,OuterRadius=r+.01f},new(0,y,0));
                }
                Part(piece,light,new SphereMesh{Radius=.065f,Height=.16f},new(0,-.455f,0));
                Part(piece,bronze,new TorusMesh{InnerRadius=.036f,OuterRadius=.08f},new(0,.06f,0),new(90,0,0));
            }
            else if(realm==1)
            {
                // Eight seal blades alternate between the cross and diagonal lanes.
                Part(piece,jet,Profile(4,new(.72f,0,0),new(.46f,.118f,.06f),
                    new(-.1f,.088f,.052f),new(-.22f,0,0)),default);
                Part(piece,light,Profile(4,new(.62f,0,0),new(.45f,.038f,.02f),
                    new(-.12f,0,0)),new(0,0,-.057f));
                Part(piece,bronze,new BoxMesh{Size=new(.31f,.043f,.13f)},new(0,-.06f,0));
            }
            else
            {
                // Three disembodied singers herald the three refuges.
                Part(piece,bone,Shape(new(.29f,0,0),new(.16f,.214f,.15f),new(-.04f,.195f,.145f),
                    new(-.24f,.065f,.08f,-.05f),new(-.34f,0,0,-.09f)),default);
                Part(piece,jet,new SphereMesh{Radius=.06f,Height=.185f},new(0,-.108f,-.14f));
                foreach(int side in new[]{-1,1}){
                    var at=new Vector3(.092f*side,.036f,-.133f);
                    Part(piece,jet,new SphereMesh{Radius=.084f,Height=.116f},at);
                    Part(piece,light,new SphereMesh{Radius=.065f,Height=.036f},at+new Vector3(0,0,-.059f),new(0,0,22*side));
                }
                Part(piece,light,new TorusMesh{InnerRadius=.192f,OuterRadius=.211f},new(0,.27f,0),new(12,0,0));
            }
        }
        AnimateGuardian(realm,0,false);
    }

    public void AnimateGuardian(int realm,float clock,bool shielded)
    {
        for(int i=0;i<ornaments.Length;i++)
        {
            var piece=ornaments[i];
            float pulse=Mathf.Sin(3*clock+2*i);
            if(realm==1)
            {
                float angle=i*Mathf.Pi/4;
                piece.Position=new Vector3(0,1.46f,.46f)+Vector3.Up.Rotated(Vector3.Back,angle)*(shielded?1.17f:.98f);
                piece.Rotation=Vector3.Back*angle;
            }
            else
            {
                float x=(i-1)*(shielded?1.28f:1);
                piece.Position=new Vector3(x,(i==1?2.48f:1.79f)+.065f*pulse,.26f);
                piece.Rotation=realm==0?Vector3.Back*pulse*(shielded?.55f:.14f):Vector3.Up*(-x*.26f);
            }
        }
    }
}
