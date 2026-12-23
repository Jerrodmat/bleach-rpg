using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    MeshInstance3D? crownLocks,forelock;
    Node3D? ponytail,bowEnds;
    MeshInstance3D[]? tailLocks;
    ShaderMaterial? fringeReceiver;
    static readonly StringName BangOffset="bang_offset";
    static readonly Dictionary<(int,bool),ArrayMesh> LockShapes=[];
    ClothSpring skullFollow,browFollow,rootFollow,endFollow,bangFollow,accentFollow;
    Quaternion tipRotation=Quaternion.Identity;
    float hairPhase;

    // Each haircut is built once from the imported local-space sculpt. The
    // painted surface and its ink pass then use exactly the same silhouette.
    static ArrayMesh FittedLocks(int style,Mesh sculpt,bool accent){
        if(LockShapes.TryGetValue((style,accent),out var cached))return cached;
        using var basis=sculpt.SurfaceGetArrays(0);
        basis[(int)Mesh.ArrayType.Tangent]=default(Variant);
        var vertices=basis[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normals=basis[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var mesh=new ArrayMesh{BlendShapeMode=Mesh.BlendShapeMode.Normalized};
        mesh.AddBlendShape("SweepLeft");
        mesh.AddBlendShape("SweepRight");
        mesh.AddBlendShape("Lift");
        using var left=Bend(-1);
        using var right=Bend(1);
        using var up=Bend(0);
        var poses=new Godot.Collections.Array<Godot.Collections.Array>{left,right,up};
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,basis,poses);
        LockShapes[(style,accent)]=mesh;
        return mesh;

        Godot.Collections.Array Bend(int direction){
            var v=new Vector3[vertices.Length];
            var n=new Vector3[vertices.Length];
            const float step=.0005f;
            for(int i=0;i<v.Length;i++){
                var p=vertices[i];
                v[i]=BendPoint(p,direction);
                // Transport the original split normals through the bend.
                // Rebuilding averaged normals would lose the drawn ridges.
                var jacobian=new Basis(
                    (BendPoint(p+Vector3.Right*step,direction)-v[i])/step,
                    (BendPoint(p+Vector3.Up*step,direction)-v[i])/step,
                    (BendPoint(p+Vector3.Back*step,direction)-v[i])/step);
                n[i]=(jacobian.Inverse().Transposed()*normals[i]).Normalized();
            }
            var shape=new Godot.Collections.Array();
            shape.Resize((int)Mesh.ArrayType.Max);
            shape[(int)Mesh.ArrayType.Vertex]=v;
            shape[(int)Mesh.ArrayType.Normal]=n;
            return shape;
        }
    }

    static Vector3 BendPoint(Vector3 p,int direction){
        // Pin the scalp, separate the two longer cheek locks and give the
        // exposed ends of short, swept cuts a little spring of their own.
        float x=Mathf.Abs(p.X);
        float front=Ramp(-p.Z,.025f,.154f);
        float bang=front*(1-Ramp(p.Y,-.065f,.15f));
        float cheek=Ramp(x,.046f,.164f)*Ramp(-p.Y,.01f,.36f);
        float crest=Ramp(new Vector2(x,p.Y).Length(),.205f,.337f)*Ramp(p.Y,.015f,.112f);
        float side=Mathf.Clamp(p.X/.133f,-1,1);
        if(direction==0)
            return p+new Vector3(side*(.039f*cheek+.014f*crest),
                .021f*bang+.038f*cheek+.018f*crest,
                -.018f*bang+.086f*cheek+.061f*crest);
        float sweep=.034f*bang+.056f*cheek+.042f*crest;
        // Ease the windward lock away from the cheekbone.
        float across=Mathf.Max(0,-direction*p.X)*bang;
        return p+new Vector3(direction*sweep,-direction*p.X*(.047f*bang+.066f*crest),-.16f*across);
    }

    static Vector2 SetBend(MeshInstance3D locks,Vector3 flow){
        float sweep=Mathf.Clamp(flow.X,-.91f,.91f);
        float lift=Mathf.Clamp(flow.Y,0,.94f);
        float scale=1/Mathf.Max(1,Mathf.Abs(sweep)+lift);
        sweep*=scale;
        lift*=scale;
        locks.SetBlendShapeValue(0,Mathf.Max(0,-sweep));
        locks.SetBlendShapeValue(1,Mathf.Max(0,sweep));
        locks.SetBlendShapeValue(2,lift);
        // Project the mean brow displacement along the baked shadow ray.
        return new(.034f*sweep-.32f*.018f*lift,(.021f-.48f*.018f)*lift);
    }

    void FollowFringe(float dt){
        if(dt<=0)return;
        bool longCut=haircut is 3 or 6 or 11 or 13;
        float body=longCut?1:haircut is 1 or 7 or 8 or 10?.56f:.79f;
        var skull=Rig.UpperBodyPivot.Transform*head.Transform;
        // The brow and nape travel in opposite directions during a turn.
        // Both also pick up the chest translation from foot plants and cuts.
        var toHead=skull.Basis.Orthonormalized().Transposed();
        var anchor=skull*new Vector3(0,.055f,.16f);
        var delta=skullFollow.Follow(anchor,dt,16,18)-anchor;
        var lag=(toHead*delta).LimitLength(.33f);
        float drive=wind+.83f*rush;
        var draft=toHead*(-drive*travel);
        hairPhase=Mathf.PosMod(hairPhase+dt*(2.63f+drive*2.7f),4*Mathf.Tau);
        float phase=hairPhase+haircut*.89f+race*.7f;
        float breeze=.072f*Mathf.Sin(phase)+.039f*Mathf.Sin(phase*1.75f+.93f);
        float drop=air*Mathf.Clamp(-VerticalSpeed*.086f,-.63f,1);
        float landing=Mathf.Sin(Mathf.Pi*land);
        float twist=Mathf.AngleDifference(Rig.UpperBodyPivot.Rotation.Y,trailingYaw);
        float cross=2.92f*lag.X-.37f*turn+.39f*draft.X+.22f*twist;
        float lift=1.81f*lag.Y+1.08f*lag.Z+.32f*drop-.22f*landing;
        float sway=cross+breeze+.113f*wind*Mathf.Sin(stride+.44f);

        var target=new Vector3(
            Mathf.Clamp(-.126f*drive-.097f*draft.Z-.38f*lift-.036f*Mathf.Sin(phase),-.51f,.11f),
            Mathf.Clamp(.52f*sway,-.49f,.49f),
            Mathf.Clamp(.24f*sway,-.24f,.24f));
        var root=rootFollow.Follow(target,dt,13/body,16/body);
        var ends=endFollow.Follow(root,dt,8,12);
        fringe.Rotation=body*root;
        // A delayed second arc carries the rippling motion to the tips.
        // Limit the lift on long cuts so they stay below the shoulders.
        tipRotation=Quaternion.FromEuler(new(
            Mathf.Clamp(.91f*ends.X-.48f*root.X,-.23f,.13f),
            .85f*ends.Y-.38f*root.Y,.94f*ends.Z));
        if(ponytail!=null && tailLocks!=null){
            ponytail.Rotation=root*.73f+ends*(haircut==8?.68f:.32f);
            var lagAngle=ends-root;
            for(int i=-2;i<=2;i++){
                float delay=.29f*(2-Mathf.Abs(i));
                tailLocks[i+2].Rotation=new Vector3(0,Mathf.DegToRad(i*14),0)+delay*lagAngle;
            }
            if(bowEnds!=null)bowEnds.Rotation=ends*1.52f+new Vector3(.05f*Mathf.Sin(phase),breeze,0);
        }
        if(crownLocks==null||forelock==null)return;
        var brow=skull*new Vector3(0,.072f,-.168f);
        var drift=toHead*(browFollow.Follow(brow,dt,19,21)-brow);
        float sweep=2.91f*drift.X+.24f*turn+.38f*draft.X+breeze;
        float rise=.087f+.052f*Mathf.Cos(phase)+.41f*drive+.55f*lift+.32f*Mathf.Abs(cross);
        var gust=new Vector3(sweep,rise,0);
        var front=bangFollow.Follow(gust,dt,16,23);
        var accent=accentFollow.Follow(front+new Vector3(breeze,.042f*Mathf.Sin(phase),0),dt,11,18);
        var shadow=SetBend(crownLocks,front);
        SetBend(forelock,accent);
        fringeReceiver?.SetShaderParameter(BangOffset,shadow);
    }
}
