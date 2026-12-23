using Godot;

namespace Adventure;

public partial class WorldArt
{
    // The district's four primitive batches share the same finish palette. Their
    // dimensions and tints still come from the baked MultiMesh transforms.
    private readonly Dictionary<int, ShaderMaterial> societyFinishes = [];

    private Material SocietyFinish(int kind)
    {
        if (!societyFinishes.TryGetValue(kind, out var finish))
        {
            finish = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/society_finish.gdshader") };
            finish.SetShaderParameter("kind", kind);
            finish.SetShaderParameter("sokyoku_cliff_art", kind==0);
            if(kind==0) SocietyStoneDetailAssets.Apply(finish);
            societyFinishes.Add(kind, finish);
        }
        return finish;
    }

    private readonly Dictionary<(float Width, float Height, string Dye, bool Cloth, bool Sleeve), QuadMesh> plumPanels = [];
    private readonly List<(Transform3D Pose,Color Dye)> standards=[];

    // One five-petal design for silk, the lacquer tablet and the practice standards.
    // Its size follows the width of the panel, even on tall hanging scrolls.
    internal QuadMesh PlumPanel(float width, float height, string dye, bool cloth, bool sleeve=false)
    {
        var key = (width, height, dye, cloth, sleeve);
        if (plumPanels.TryGetValue(key, out var panel)) return panel;
        var finish = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/society_crest.gdshader") };
        finish.SetShaderParameter("dye", new Color(dye));
        finish.SetShaderParameter("ratio", height/width);
        finish.SetShaderParameter("cloth", cloth);
        finish.SetShaderParameter("sleeve", sleeve);
        panel = new QuadMesh {
            Size = new(width, height), SubdivideWidth = sleeve ? 14 : cloth ? 8 : 0,
            SubdivideDepth = cloth ? 10 : 0, Material = finish
        };
        plumPanels.Add(key, panel);
        return panel;
    }

    private void Standard(float x, float top, float z, float length, string dye)
    {
        B(x,top,z,2.38f,.18f,.24f,Brass);
        B(x,top-length,z,2.06f,.11f,.16f,Brass);
        for(int side=-1;side<=1;side+=2)
        {
            B(x+.91f*side,top,z,.11f,.22f,.27f,Wood);
            B(x+.91f*side,top-length,z,.09f,.19f,.19f,Wood);
        }
        var pose=new Transform3D(_district*Basis.FromScale(new(1.96f,length,1)),
            _district*new Vector3(lotX+x,top-length*.5f,lotZ+z));
        standards.Add((pose,new Color(dye).SrgbToLinear()));
    }

    // One draw for all the hanging scrolls in a streamed block, including
    // the ward markers, shrine banners and the Academy's tall gate standards.
    private void FinishStandards()
    {
        if(standards.Count==0)return;
        var batch=new MultiMesh{
            TransformFormat=MultiMesh.TransformFormatEnum.Transform3D, UseColors=true,
            Mesh=PlumPanel(1,1,"ffffff",true), InstanceCount=standards.Count
        };
        for(int i=0;i<standards.Count;i++)
        {
            batch.SetInstanceTransform(i,standards[i].Pose);
            batch.SetInstanceColor(i,standards[i].Dye);
        }
        _solid.AddChild(new MultiMeshInstance3D{Multimesh=batch,ExtraCullMargin=.2f});
        standards.Clear();
    }

    // Overlap the two courses at the ridge. A drainage ledge above the
    // footings and a shadow line under the tiles keep white walls legible.
    private void WallCap(float x,float y,float z,float length,bool alongZ)
    {
        void Strip(float height,float span,float h,float depth,string color)
        {
            if(alongZ) B(x,height,z,depth,h,span,color);
            else B(x,height,z,span,h,depth,color);
        }
        Strip(alongZ?1.06f:.94f,length+.025f,.12f,1.4f,"535363");
        Strip(y-.19f,length+.27f,.18f,1.69f,Soot);
        Strip(y,length+.55f,.25f,2.08f,Jet);
        Strip(y+.47f,length+.9f,.17f,.38f,Jet);
        for(int s=-1;s<=1;s+=2)
        {
            Vector3 outward=alongZ?Vector3.Right:Vector3.Back;
            var roll=new Basis(alongZ?Vector3.Back:Vector3.Right,(alongZ?-.31f:.31f)*s);
            var at=new Vector3(lotX+x,y+.21f,lotZ+z)+outward*(s*.55f);
            var pitch=alongZ?new Vector3(1.26f,.16f,length+.77f):new Vector3(length+.77f,.16f,1.26f);
            Piece(0,at,pitch,"414c64",roll);
        }
    }

    // Keep the level crossing beams as the actual walking surface. Scarf joints,
    // flared tips and gilt strapwork are small silhouette details outside the hull.
    private void GateCoping()
    {
        B(0,16.7f,-31,27.6f,.58f,2.63f,"283042");
        B(0,16.37f,-31,27.6f,.11f,2.69f,Jet);
        B(0,16.29f,-31,27.6f,.09f,2.21f,Brass);
        B(0,15.46f,-31,27.6f,.21f,2.05f,"731f21");
        B(0,11.965f,-31,27.57f,.1f,.91f,"7f2021");
        for (int side=-1;side<=1;side+=2)
        {
            // Each successive section turns further up at the corners.
            for(int i=0;i<4;i++)
            {
                float a=i*i*.052f, b=(i+1)*(i+1)*.052f;
                var frame=new Basis(Vector3.Back,Mathf.Atan2((b-a)*side,1.1f));
                void Slab(float y,float h,float depth,string tone)
                {
                    var center=new Vector3(lotX+side*(14.35f+1.1f*i),y+(a+b)*.5f,lotZ-31);
                    Piece(0,center,new(Mathf.Sqrt(1.21f+(b-a)*(b-a))+.04f,h,depth),tone,frame);
                }
                Slab(16.7f,.58f,2.63f,"283042");
                Slab(16.37f,.11f,2.69f,Jet);
                Slab(16.29f,.09f,2.21f,Brass);
                Slab(15.93f,.64f,1.91f,Vermilion);
                Slab(15.53f,.17f,1.96f,"731f21");
            }
            Piece(0,new(lotX+side*18.18f,17.5f,lotZ-31),new(.16f,.67f,2.75f),Brass,
                new Basis(Vector3.Back,side*.32f));
            float x=11.35f*side;
            B(x,15.23f,-31,2.57f,.38f,2.46f,Soot);
            B(x,15.13f,-31,1.2f,.4f,2.51f,"9e5d2d");
            for(int face=-1;face<=1;face+=2)
            {
                for(int k=-1;k<=1;k++)
                    L(new(x+k*1.37f,15.87f,-31+face*1.28f),new(x+k*1.37f,15.87f,-31+face*1.39f),.145f,Brass);
                Piece(0,new(lotX+x,15.15f,lotZ-31+1.29f*face),new(.29f,.29f,.12f),Brass,
                    new Basis(Vector3.Back,Mathf.Pi/4));
            }
            // Both approaches see the same inset tablet.
            float z=-31+side*1.03f;
            B(0,13.91f,z,3.63f,4.61f,.27f,"95522b");
            B(0,13.91f,z+side*.15f,3.51f,4.51f,.09f,Brass);
            _solid.AddChild(new MeshInstance3D {
                Mesh=PlumPanel(3.32f,4.34f,"141728",false),
                Transform=new(_district,_district*new Vector3(lotX,13.91f,lotZ+z+side*.21f))
            });
        }
        Piece(0,new(lotX,16.98f,lotZ-31),new(.33f,.33f,2.68f),Brass,new Basis(Vector3.Back,Mathf.Pi/4));
    }
}
