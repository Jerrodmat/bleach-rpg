using Godot;

namespace Adventure;

internal sealed partial class ReleaseRegalia
{
    // Cosmetic original silhouette of Sode no Shirayuki / Hakka no Togame.
    // Arm and head pieces are separate from the skin, follow existing live
    // visual joints, and are disposed with the manifestation (no body changes).
    void WinterVeilCanon(Forge blade)
    {
        var porcelain=new Color("f4f7f4");
        var frost=new Color("f8faff");
        var shadow=new Color("a4bbc9");
        var silk=new Color("dfedf1");
        // Entire hilt, little round guard and clean single edge are white.
        // Remove the unrelated fork branches, gold grip and generic shards.
        blade.Stroke(Vector3.Down*.26f,Vector3.Up*.13f,.042f,.043f,silk,frost,Vector3.Right);
        for(int i=0;i<5;i++)
            blade.Arc(Vector3.Up*(.09f-i*.056f),Vector3.Right*.043f,Vector3.Back*.043f,.007f,porcelain,count:12);
        blade.Arc(Vector3.Up*.139f,Vector3.Right*.103f,Vector3.Back*.118f,.025f,porcelain,count:32);
        blade.Arc(Vector3.Up*.144f,Vector3.Right*.071f,Vector3.Back*.078f,.013f,silk,count:24);
        var a=new Vector3(0,.145f,0);
        float width=.048f;
        for(int i=1;i<=16;i++)
        {
            float t=i/16f, len=Peak?1.37f:1.24f;
            var b=new Vector3(0,.145f+len*t,.075f*t*t);
            float tip=.048f*(1-.18f*t)*(1-Mathf.SmoothStep(.77f,1,t));
            blade.Stroke(a,b,width,tip,shadow,porcelain,Vector3.Right);
            var e=Vector3.Right.Cross(b-a).Normalized();
            blade.Stroke(a+e*width*.78f,b+e*tip*.78f,width*.17f,tip*.17f,frost,frost,Vector3.Right);
            a=b;width=tip;
        }

        // White pommel ribbon is its readable signature even through a fast
        // swing. The curved ribbon stays socket-local; no new motion solver.
        var ribbon=new Forge();
        Vector3 Ribbon(float t)=>new(.057f*Mathf.Sin(t*Mathf.Pi*1.18f),
            -.27f-t*(Peak?.75f:.85f),.03f+.22f*t+.09f*Mathf.Sin(t*2.7f));
        for(int i=0;i<24;i++)
        {
            float t=i/24f,u=(i+1)/24f;
            float w=.052f*(1-.68f*t),v=.052f*(1-.68f*u);
            ribbon.Stroke(Ribbon(t),Ribbon(u),w,v,silk,frost,Vector3.Right);
        }
        var pommel=ribbon.Mount(weapon);
        pommel.Name="Canon_Sode_PommelSilk";
        // The school-studio contract expects a nonempty root-owned visual in
        // both stages. Open frost crescent is only a low-key local ornament,
        // never an attack radius, a second hit, or a terrain collision marker.
        var trace=new Forge();
        trace.Arc(Vector3.Up*.06f,Vector3.Right*.60f,Vector3.Back*.60f,.013f,silk,.20f,Mathf.Pi*.78f,22);
        trace.Arc(Vector3.Up*.07f,Vector3.Right*.52f,Vector3.Back*.52f,.009f,porcelain,3.5f,Mathf.Pi*.45f,14);
        CanonMountedPart(trace,actor.Root,"Canon_Sode_FrostTrace");
        if(!Peak)return;

        // The white Bankai reads first as a regal frost silhouette on the
        // wielder, even between casts. Preserve their custom face/hair.
        // Head-local, set behind eyes and away from the face.
        var crown=new Forge();
        foreach(int s in new[]{-1,1})
        {
            Vector3 baseP=new(.12f*s,.196f,.115f);
            Vector3 middle=new(.19f*s,.285f,.13f);
            Vector3 tip=new(.215f*s,.365f,.15f);
            crown.Stroke(baseP,middle,.044f,.051f,shadow,silk,Vector3.Back);
            crown.Stroke(middle,tip,.051f,0,porcelain,frost,Vector3.Back);
            crown.Stroke(new(.08f*s,.235f,.17f),new(.23f*s,.273f,.18f),.023f,.008f,porcelain,frost,Vector3.Back);
            // Short pale back-of-head streamer, not a new hair mesh.
            crown.Stroke(new(.16f*s,.22f,.18f),new(.23f*s,.04f,.23f),.046f,.062f,silk,porcelain,Vector3.Back);
            crown.Stroke(new(.23f*s,.04f,.23f),new(.15f*s,-.17f,.27f),.062f,.012f,porcelain,frost,Vector3.Back);
        }
        crown.Arc(new(0,.245f,.071f),Vector3.Right*.19f,Vector3.Back*.158f,.023f,silk,0,Mathf.Pi,18);
        CanonMountedPart(crown,actor.Rig.UpperBodyPivot.GetNode<Node3D>("head_pivot"),"Canon_Hakka_FrostCrest");

        // Two faceted fabric masses down the back of the torso. Soft blue
        // gray pleat valleys and ivory crests, broad white silhouette rather
        // than glowing armor. Open front avoids hiding face/weapon/telegraph.
        var mantle=new Forge();
        for(int s=-1;s<=1;s+=2)
        {
            for(int k=0;k<4;k++)
            {
                float t=k/3f;
                Vector3 heel=new(s*(.12f+.125f*t),.61f-.045f*t,.18f+.04f*t);
                Vector3 hang=new(s*(.175f+.165f*t),.12f-.04f*t,.27f+.07f*t);
                Vector3 end=new(s*(.14f+.27f*t),-.52f-.10f*t,.32f+.055f*t);
                mantle.Stroke(heel,hang,.071f,.105f,shadow,porcelain,Vector3.Back);
                mantle.Stroke(hang,end,.105f,.067f,silk,frost,Vector3.Back);
                mantle.Stroke(hang+new Vector3(0,0,.025f),end+new Vector3(0,0,.014f),.017f,.004f,frost,frost,Vector3.Back);
            }
            // Overlapping pale lapel fronts meet around the existing sash;
            // no solid overlay across the animated face or hands.
            Vector3 neck=new(s*.105f,.69f,-.12f);
            Vector3 chest=new(s*.055f,.43f,-.245f);
            Vector3 waist=new(-s*.11f,.20f,-.21f);
            mantle.Stroke(neck,chest,.047f,.069f,shadow,porcelain,Vector3.Back);
            mantle.Stroke(chest,waist,.069f,.049f,silk,frost,Vector3.Back);
        }
        CanonMountedPart(mantle,actor.Rig.UpperBodyPivot,"Canon_Hakka_WhiteMantle");

        // Broad split sleeve drapes follow the actual arm pivots in any
        // stance. The lower wrist remains free and the inner arm is open.
        for(int s=-1;s<=1;s+=2)
        {
            var sleeve=new Forge();
            Vector3 shoulder=new(s*.06f,.015f,.133f);
            Vector3 middle=new(s*.085f,-.23f,.226f);
            Vector3 hem=new(s*.15f,-.52f,.28f);
            sleeve.Stroke(shoulder,middle,.112f,.145f,shadow,porcelain,Vector3.Back);
            sleeve.Stroke(middle,hem,.145f,.165f,silk,frost,Vector3.Back);
            sleeve.Stroke(new(s*.08f,-.49f,.28f),new(s*.24f,-.50f,.28f),.029f,.025f,shadow,frost,Vector3.Back);
            sleeve.Stroke(middle+Vector3.Back*.025f,hem+Vector3.Back*.02f,.023f,.004f,frost,frost,Vector3.Back);
            CanonMountedPart(sleeve,s<0?actor.Rig.LeftArmPivot:actor.Rig.RightArmPivot,
                s<0?"Canon_Hakka_SleeveLeft":"Canon_Hakka_SleeveRight");
        }
    }
}
