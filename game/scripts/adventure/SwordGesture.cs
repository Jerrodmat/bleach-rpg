using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // The front heel touches down before the blade arrives. Push from the
    // rear toes and pull that leg in only after the cutting edge has passed.
    void SwordStep(int index,float blend,float split,float stance,ref Vector3 foot,out float pivot,out float roll){
        float contact=attackBeat.Contact;
        float u=attackAge<=contact?.5f*attackAge/contact:
            .5f+.5f*(attackAge-contact)/(attackBeat.Recovery-contact);
        bool front=index==(activeStyle>=3?0:1);
        float land=Ramp(u,.13f,.435f);
        float follow=Ramp(u,.6f,.88f);
        float extend=land*(1-Ramp(u,.73f,1));
        float gathering=Ramp(u,.06f,.26f)*(1-Ramp(u,.26f,.44f));
        float pressure=Ramp(u,.26f,.48f)*(1-follow);
        float start=Mathf.Abs(split);
        float stride=activeStyle==2?.43f:StrikeStep==3?.39f:.32f;
        if(female)stride*=.93f;
        float z=front?-Mathf.Lerp(start,stride,extend):Mathf.Lerp(start,.217f,pressure);
        // Retain a little of the clip's style-specific reach.
        float keyed=(2*index-1)*stance;
        foot.Z+=blend*(z-keyed)*.68f;
        pivot=blend*(front?.02f:.35f)*pressure;
        roll=blend*(front?.16f*gathering:-.31f*pressure);
        foot.Y+=blend*(front?.072f*gathering:.061f*pressure);
    }

    // A quick recover on the first beat, an open counter-balance on the
    // reverse cut and a long suspended stop for a finisher. At the chain
    // boundaries and contact the original keys remain exact.
    Key ShapeCut(Key key,float t){
        float coil=Ramp(t,.04f,.275f)*(1-Ramp(t,.32f,.5f));
        float brake=Ramp(t,.5f,.62f)*(1-Ramp(t,.75f,.98f));
        float side=StrikeStep==2?-1:1;
        float weight=StrikeStep==3?1.3f:1;
        float counter=activeStyle is 1 or 2?1:0;
        float mass=activeStyle switch{1=>.68f,2=>.48f,3=>1.25f,_=>1};
        float twist=side*(brake-coil)*mass*weight;
        return key with {
            Spine=key.Spine+new Vector3(-weight*(3*coil+6*brake),11*twist,(female?-8:-5)*twist),
            Hips=key.Hips+new Vector3(-4*coil*mass,weight*(4*brake-3*coil),0),
            Left=key.Left+new Vector3(-11*brake,5*twist,-19*brake)*counter,
            Grip=key.Grip+new Vector3((StrikeStep==2?7:-5)*brake,9*twist,10*twist)
        };
    }

    // Draw the streak from actual blade samples. Angular interpolation keeps
    // the tip on the sword's arc at low frame rates. A broken interior line,
    // an ink lip and a sliver of white make the direction of travel legible.
    void PaintEdge(List<Edge> samples,bool companion=false){
        var mesh=ribbonMesh!;
        float span=samples[^1].Stamp-samples[0].Stamp;
        if(span<=.00001f)return;
        bool thrust=(race==5?StrikeStep==2:activeStyle==2)&&!AirStrike&&!countering;
        float power=StrikeStep==3?1:.79f;
        var shadow=new Color("101526");
        var light=spiritColor.Lightened(.74f);
        void Stroke(float inner,float outer,Color start,Color finish,float opacity,bool wash=false){
            mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip,trailPaint);
            for(int i=1;i<samples.Count;i++){
                var a=samples[i-1];var b=samples[i];
                for(int k=i==1?0:1;k<=4;k++){
                    float t=.25f*k;
                    var root=a.Hilt.Lerp(b.Hilt,t);
                    var axis=(a.Tip-a.Hilt).Slerp(b.Tip-b.Hilt,t);
                    float stamp=Mathf.Lerp(a.Stamp,b.Stamp,t);
                    float phase=(stamp-samples[0].Stamp)/span;
                    float life=Mathf.Max(0,1-(trailTime-stamp)/.098f);
                    float strength=life*power*opacity*Ramp(phase,0,.25f);
                    float thickness=(outer-inner)*Ramp(phase,0,.81f);
                    mesh.SurfaceSetColor(new Color(start,wash?0:strength));
                    mesh.SurfaceAddVertex(root+axis*(outer-thickness));
                    mesh.SurfaceSetColor(new Color(finish,strength));
                    mesh.SurfaceAddVertex(root+axis*outer);
                }
            }
            mesh.SurfaceEnd();
        }
        if(companion){
            // Only the independently moving cutting edge receives a
            // restrained narrow streak. No duplicate full-width wash,
            // and the primary's original six alpha layers stay ordered.
            float motion=0;
            for(int i=1;i<samples.Count;i++)motion+=samples[i].Tip.DistanceTo(samples[i-1].Tip);
            if(motion<.055f)return;
            Stroke(.64f,.963f,shadow,spiritColor,.42f,true);
            Stroke(.963f,.982f,shadow,shadow,.66f);
            Stroke(.982f,1.010f,light,Colors.White,.80f);
            return;
        }
        Stroke(thrust?.62f:.19f,.963f,shadow,spiritColor,.72f,true);
        if(!thrust){
            Stroke(.788f,.799f,spiritColor,light,.83f);
            Stroke(.86f,.892f,spiritColor,light,.44f,true);
        }
        Stroke(.963f,.982f,shadow,shadow,.92f);
        Stroke(.982f,1.01f,light,Colors.White,1);
        Stroke(1.01f,1.025f,spiritColor,light,.78f);
    }
}
