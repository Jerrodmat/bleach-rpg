using Godot;

namespace Adventure;

internal sealed partial class Actor
{
    void SchoolUniform(Material blazer, Material ribbon, Material gold)
    {
        var chest = Rig.UpperBodyPivot;
        var grey = ((ShaderMaterial)blazer).GetShaderParameter("pigment").AsColor();
        var shirt = Dye(new("e4e4e6"));
        var collar = Dye(new("fffaf0"));
        var lapel = Dye(grey.Darkened(.15f));
        var wool = Dye(grey.Darkened(.43f));
        var stockings = Dye(new("37374a"));

        // Taper the placket under the blazer and tuck the hem over the waist.
        Part(chest,blazer,Shape(new(.15f,.233f,.175f),new(.065f,.258f,.196f),
            new(-.058f,.305f,.212f),new(-.138f,.324f,.207f),new(-.14f,0,0)),default);
        Part(chest,collar,Shape(new(.734f,.113f,.119f),new(.688f,.138f,.15f),
            new(.589f,.177f,.19f)),default);
        float Depth(float t) => -.131f-.088f*Mathf.SmoothStep(0,.30f,t)+.059f*t*t;
        Part(chest,shirt,ClothGrid(10,24,(u,t) =>
            new((2*u-1)*.127f*(1-t),.725f-.482f*t,Depth(t))),default);

        for(int i=0;i<2;i++)
        {
            int s=i*2-1;
            tails[i].Hide();
            ribbons[i].Hide();
            var leg=Rig.VisualRoot.GetChild<MeshInstance3D>(i);
            leg.MaterialOverride=female?stockings:wool;
            ((MeshInstance3D)knees[i]).MaterialOverride=leg.MaterialOverride;
            knees[i].GetChild<MeshInstance3D>(0).Hide();

            // Folded white shirt points over notched lapels.
            Part(chest,lapel,ClothGrid(8,32,(u,t)=>{
                float notch = t<.25f ? .093f*t*4 : .12f*(1-t);
                return new(s*(.112f*(1-t)+notch*u),.722f-.505f*t,
                    Depth(t)-.009f+.055f*u*t);
            }),default);
            Part(chest,collar,ClothGrid(6,16,(u,t)=>
                new(s*((.017f+.116f*u)*(1-t)+.082f*t),.722f-.155f*t,
                    -.156f-.094f*Mathf.SmoothStep(0,1,t)+.036f*u*(1-t))),default);
            Link(chest,lapel,new(.112f*s,.089f,-.188f),new(.227f*s,.131f,-.098f),.013f);

            if(!female)continue;
            Part(chest,ribbon,Shape(new(.047f,0,0),new(.038f,.05f,.019f),
                new(-.024f,.057f,.022f),new(-.045f,0,0)),new(s*.061f,.581f,-.249f),new(0,0,s*16));
            Part(chest,ribbon,ClothGrid(6,14,(u,t)=>
                new(s*(.016f+t*.05f+u*.034f),.58f-.161f*t-.034f*u*t,
                    -.248f+.015f*Mathf.Sin(t*Mathf.Pi))),default);
        }

        if(female)
        {
            Part(chest,ribbon,new SphereMesh{Radius=.031f,Height=.057f},new(0,.58f,-.258f));
            // One continuous pleated skirt. The waistband follows the pelvis,
            // with the wider hem shaped over both knees by the cloth shader.
            var skirt = ClothGrid(96,16,(u,t)=>{
                float a = Mathf.Tau*u;
                float fold = Mathf.Pow(.5f+.5f*Mathf.Cos(16*a),2)*(.01f+.037f*t);
                float flare = Mathf.Pow(t,.87f);
                return new((.277f+.19f*flare-fold)*Mathf.Sin(a),-.047f-.54f*t,
                    -(.183f+.22f*flare-fold)*Mathf.Cos(a));
            });
            Part(chest,Silk(grey.Darkened(.43f),14),skirt,default);
        }
        else
        {
            Part(chest,ribbon,Shape(new(.117f,.033f,.02f),new(.063f,.021f,.018f),
                new(-.134f,.041f,.014f),new(-.169f,0,0)),new(0,.529f,-.228f),new(-6,0,-5));
        }
        for(int i=0;i<3;i++)
            Part(chest,gold,new SphereMesh{Radius=.014f,Height=.028f},
                new(.012f,.239f-.124f*i,-.169f-.022f*i));
    }
}
