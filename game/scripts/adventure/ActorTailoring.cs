using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // All layers use one pattern in torso space. The shoulders meet the arm
    // pivots at the original seam. Below the hip, leave the coat free to flare.
    static Vector3 GarmentScale(float y)
    {
        float hip=Mathf.SmoothStep(0,.35f,.23f-y);
        float shoulder=Mathf.SmoothStep(.23f,.57f,y);
        float chest=Mathf.SmoothStep(.25f,.46f,y)*(1-Mathf.SmoothStep(.46f,.63f,y));
        float hem=Mathf.SmoothStep(0,.48f,-.12f-y);
        return new(.90f+.10f*shoulder+.26f*hip-.09f*hem,1,
            .94f+.06f*shoulder+.10f*chest+.15f*hip-.09f*hem);
    }

    // The jacket rides up over one hip. Raise the hem in a shallow arc
    // from the tucked side, keeping the side seam and rear join continuous.
    static Vector3 Tuck(Vector3 p){
        float t=Mathf.SmoothStep(0,.133f,.076f-p.Y);
        float bias=Mathf.Clamp((p.X+.249f)*2,0,1);
        float sweep=.017f+.051f*bias+.009f*Mathf.Sin(12*p.X+7*p.Z);
        return new(p.X*(1-.056f*t),p.Y+t*sweep,p.Z*(1-.041f*t));
    }

    void FitClothing(int outfit)
    {
        bool cropped=outfit is 6 or 8 or 9;
        if(!female&&!cropped)return;
        // Bake the cut once, before binding motion. Only direct torso pieces
        // participate. Sleeves, footwear and weapons follow their own joints.
        foreach(var child in Rig.UpperBodyPivot.GetChildren()){
            if(child is not MeshInstance3D part || !part.Visible)continue;
            bool tuck=cropped && part.Name=="Tunic";
            if(!female&&!tuck)continue;
            if(part.Mesh is TorusMesh || part==tails[0] || part==tails[1] ||
                part==ribbons[0] || part==ribbons[1]){
                // Keep chain links rigid and animated streamers free to rotate.
                part.Position*=GarmentScale(part.Position.Y);
                continue;
            }
            // Long piping needs intermediate vertices to track the cloth.
            if(part.Mesh is CylinderMesh seam)seam.Rings=8;
            var transform=part.Transform;
            var inverse=transform.AffineInverse();
            var toLocal=transform.Basis.Transposed();
            var toTorso=inverse.Basis.Transposed();
            using var arrays=part.Mesh.SurfaceGetArrays(0);
            var points=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var normals=arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
            for(int i=0;i<points.Length;i++){
                var p=transform*points[i];
                var scale=female?GarmentScale(p.Y):Vector3.One;
                var fittedPoint=p*scale;
                points[i]=inverse*(tuck?Tuck(fittedPoint):fittedPoint);
                // Inverse transpose of the varying width and depth preserves
                // the cel highlights across sloping lapels and pleats.
                var slope=female?(GarmentScale(p.Y+.001f)-GarmentScale(p.Y-.001f))*500:Vector3.Zero;
                var normal=(toTorso*normals[i])/scale;
                normal.Y-=normal.Dot(p*slope);
                if(tuck&&p.Y<.077f){
                    Vector3 Partial(Vector3 delta)=>(Tuck(fittedPoint+delta)-Tuck(fittedPoint-delta))*500;
                    var bend=new Basis(Partial(.001f*Vector3.Right),Partial(.001f*Vector3.Up),Partial(.001f*Vector3.Back));
                    normal=bend.Inverse().Transposed()*normal;
                }
                normals[i]=(toLocal*normal).Normalized();
            }
            arrays[(int)Mesh.ArrayType.Vertex]=points;
            arrays[(int)Mesh.ArrayType.Normal]=normals;
            var fitted=new ArrayMesh();
            fitted.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
            part.Mesh=fitted;
        }
    }
}
