using Godot;

namespace Adventure;

public partial class Expedition
{
    sealed partial class Foe
    {
        public MeshInstance3D? RimeFreezeMesh;
        StandardMaterial3D? rimeFreezePaint;
        public float RimeFreezeUntil;
        float rimeFreezeBorn;

        // Called ONLY by the existing successful one-use Complete Daiguren
        // hold gate. Lifetime mirrors that awarded hold, never changes it.
        public void ShowRimeFreeze(float now,float duration)
        {
            if(duration<=0 || Stun<=0 || Hp<=0 || Heavyweight || ContractElite)return;
            ClearRimeFreeze();
            rimeFreezePaint=new StandardMaterial3D
            {
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
                VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true
            };
            RimeFreezeMesh=new MeshInstance3D
            {
                Name="Canon_CompleteDaiguren_FrozenHold",
                Mesh=FrozenHoldMesh(),MaterialOverride=rimeFreezePaint,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
            };
            A.Root.AddChild(RimeFreezeMesh);
            rimeFreezeBorn=now;RimeFreezeUntil=now+duration;
            UpdateRimeFreeze(now);
        }

        public void UpdateRimeFreeze(float now)
        {
            if(RimeFreezeMesh==null)return;
            float left=Mathf.Min(Stun,RimeFreezeUntil-now);
            if(!GodotObject.IsInstanceValid(RimeFreezeMesh) || Hp<=0 || left<=0 || Heavyweight || ContractElite)
            {
                ClearRimeFreeze();return;
            }
            // Fast crystallization at contact, then thaw only at the end of
            // the same actual lease. Other later stuns cannot extend this ice.
            float rise=Mathf.Clamp((now-rimeFreezeBorn)/.085f,0,1);
            RimeFreezeMesh.Scale=new Vector3(Mathf.Lerp(.82f,1,rise),Mathf.Lerp(.70f,1,rise),Mathf.Lerp(.82f,1,rise));
            rimeFreezePaint!.AlbedoColor=new Color(1,1,1,Mathf.Clamp(left/.14f,0,1));
        }

        public void ClearRimeFreeze()
        {
            if(GodotObject.IsInstanceValid(RimeFreezeMesh))
            {
                RimeFreezeMesh!.Hide();
                RimeFreezeMesh.GetParent()?.RemoveChild(RimeFreezeMesh);
                RimeFreezeMesh.QueueFree();
            }
            RimeFreezeMesh=null;rimeFreezePaint=null;RimeFreezeUntil=rimeFreezeBorn=0;
        }

        // Authored open jagged ice collar and raised faceted shards around
        // the ordinary foe's lower body. Clear gaps keep their actual pose
        // and next attack readable; no new body, hitbox or physics nodes.
        static ArrayMesh FrozenHoldMesh()
        {
            using var s=new SurfaceTool();
            s.Begin(Mesh.PrimitiveType.Triangles);
            Color deep=new(.19f,.58f,.86f,.66f),ice=new(.44f,.84f,.97f,.54f),pale=new(.88f,.98f,1f,.86f);
            void Tri(Vector3 a,Vector3 b,Vector3 c,Color ink)
            {
                s.SetColor(ink);s.AddVertex(a);s.SetColor(ink);s.AddVertex(b);s.SetColor(ink);s.AddVertex(c);
            }
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color ink)
            {Tri(a,b,c,ink);Tri(a,c,d,ink);}
            Vector3 At(float a,float r,float y)=>new(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r);
            for(int i=0;i<8;i++)
            {
                float a=Mathf.Tau*(i+.21f)/8;
                var left=At(a-.29f,.69f,.035f);
                var right=At(a+.29f,.69f,.035f);
                var outer=At(a,.87f,.36f);
                var midLeft=At(a-.21f,.68f,.51f);
                var midRight=At(a+.21f,.68f,.51f);
                float height=i%2==0?1.58f+.12f*(i%3):.99f+.08f*(i%3);
                var tip=At(a+.075f,.55f,height);
                var ridge=At(a,.80f,height*.61f);
                // Lower crystal mass and three separated shimmering faces.
                Tri(left,right,outer,deep);
                Quad(left,outer,ridge,midLeft,ice);
                Quad(outer,right,midRight,ridge,deep);
                Tri(midLeft,ridge,tip,ice);
                Tri(ridge,midRight,tip,pale);
                Tri(midRight,midLeft,tip,new Color(ice,.30f));
                // Narrow contrasting fracture runs up the physical facet.
                var low=outer.Lerp(ridge,.19f);
                var high=ridge.Lerp(tip,.73f);
                var tangent=new Vector3(-Mathf.Sin(a),0,Mathf.Cos(a))*.016f;
                Quad(low-tangent,low+tangent,high+tangent*.35f,high-tangent*.35f,pale);
                // Broken ankle band joins the base without a solid cylinder.
                Quad(At(a-.34f,.73f,.07f),At(a+.34f,.73f,.07f),
                    At(a+.25f,.67f,.26f),At(a-.25f,.67f,.33f),ice);
            }
            return s.Commit();
        }
    }
}
