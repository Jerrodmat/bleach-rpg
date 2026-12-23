using Godot;

namespace Adventure;

public partial class Expedition
{
    Node3D? aftermathPassageSeals;
    Destination? paintedPassageStop;

    void RefreshAftermathPassageArt()
    {
        var stop=AftermathPassageStop();
        if(IsInstanceValid(aftermathPassageSeals)&&
            (aftermathPassageSeals!.GetParent()!=worldActors||paintedPassageStop!=stop))
        {
            aftermathPassageSeals.Hide();aftermathPassageSeals.QueueFree();aftermathPassageSeals=null;
        }
        if(stop is not {} destination)
        {
            paintedPassageStop=null;return;
        }
        if(IsInstanceValid(aftermathPassageSeals))return;
        paintedPassageStop=stop;
        var root=new Node3D{Name="EarnedPassageSeals"};worldActors.AddChild(root);aftermathPassageSeals=root;
        var ink=new Color("85f3cd");var glow=Glow(ink);
        var stone=new StandardMaterial3D{AlbedoColor=new Color("183637"),Roughness=.9f};
        void Seal(string name,Vector3 site,string label)
        {
            // A small paired ally seal beside the existing interaction. No
            // collision or extra entrance, and no extra map teleport route.
            var station=new Node3D{Name=name,Position=site+Vector3.Right*1.8f};root.AddChild(station);
            void Part(Mesh mesh,Material coat,Vector3 point,Vector3 turn)
            {
                station.AddChild(new MeshInstance3D{Mesh=mesh,MaterialOverride=coat,Position=point,
                    RotationDegrees=turn,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
            }
            Part(new CylinderMesh{TopRadius=.57f,BottomRadius=.65f,Height=.11f},stone,new(0,.06f,0),Vector3.Zero);
            foreach(int side in new[]{-1,1})
            {
                Part(new TorusMesh{InnerRadius=.23f,OuterRadius=.285f},glow,new(side*.22f,.17f,0),Vector3.Zero);
                Part(new BoxMesh{Size=new(.09f,.24f,.09f)},glow,new(side*.22f,.42f,0),new(0,45,0));
            }
            var text=Actor.Label(station,label,1.95f,ink);text.Name="PassageSealCaption";
            text.FontSize=30;text.PixelSize=.004f;text.VisibilityRangeBegin=0;text.VisibilityRangeEnd=22;
        }
        Seal("PassageGateSeal",gatePos,"FREE RIDE  ·  ALLIED ROUTE");
        Seal("PassageStopSeal",destination.Point,"FREE RIDE  ·  REALM GATE");
    }
}
