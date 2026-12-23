using Godot;
namespace Adventure;

internal sealed partial class Actor
{
    // Each key is a complete drawing projected onto the Blender sculpt.
    // Keep the eye whites, irises and lashes on the same lid arc at every key.
    enum StrokePart { Fixed, Brow, Fold, Eye, Iris, Lash, Lip, LowerLip, Bite }
    sealed class FacialDrawing(bool female,int race,Func<Vector2,float,Vector3> project,int socketSide=0,bool mangaEyes=false,bool portraitV3=false,bool faceV7=false,bool faceV7B=false,bool faceV7C=false)
    {
        readonly List<Vector3> rest=[],focus=[],blink=[],voice=[],hurt=[],smile=[];
        readonly List<Vector3> left=[],right=[];
        readonly List<Color> tint=[];
        readonly List<int> indices=[];
        readonly Dictionary<(Vector2,float,Color,StrokePart),int> vertices=[];

        public void Add(Vector2 p,float lift,Color color,StrokePart part)
        {
            // Tessellated edges share the same projection in all seven poses.
            // Keep the stroke and pigment in the key so ink layers stay distinct.
            var key=(p,lift,color,part);
            if(vertices.TryGetValue(key,out var index)){
                indices.Add(index);
                return;
            }
            vertices.Add(key,rest.Count);
            indices.Add(rest.Count);
            float x=Mathf.Abs(p.X),side=Mathf.Sign(p.X);
            float inner=1-Mathf.SmoothStep(.018f,.107f,x);
            Vector2 neutral=p, intent=p, closed=p, open=p, wince=p, amused=p;
            if(socketSide!=0){
                // The carved shell stays rigid. Project the light separately
                // for each key so it never bulges past the socket in profile.
                Vector2 Slit(float width,float height,float tilt,float scan=0)=>
                    new(p.X*width+scan,.003f+p.Y*height+socketSide*(p.X*tilt-.19f*scan));
                neutral=Slit(1,1,0);
                intent=Slit(.9f,female?.61f:.54f,.063f);
                closed=Slit(.75f,.047f,0);
                open=Slit(1.09f,1.25f,0);
                wince=Slit(.78f,socketSide<0?.07f:.58f,-.047f);
                amused=Slit(.9f,socketSide<0?.39f:1.03f,.068f);
                left.Add(project(Slit(.95f,.95f,0,-.013f),lift));
                right.Add(project(Slit(.95f,.95f,0,.013f),lift));
            }else if(part is StrokePart.Brow or StrokePart.Fold){
                float weight=part==StrokePart.Fold?.48f:1;
                if(part==StrokePart.Brow){
                    // A level, short brow over the Fullbringer's rounder eye.
                    // The Arrancar's brow sweeps sharply past the outer lash.
                    if(race==4){
                        p.X*=.95f;
                        p.Y=.037f+1.14f*(p.Y-.037f)-.013f*(1-inner);
                    }else if(race==5){
                        p.X+=side*.006f*(1-inner);
                        p.Y+=.009f*(1-inner)-.003f*inner;
                    }else if(race==2)p.Y=.036f+.87f*(p.Y-.036f);
                    // These cuts previously adjusted a temporary point only.
                    // Commit the distinct brow geometry to all of its keys.
                    if(mangaEyes)neutral=intent=closed=open=wince=amused=p;
                }
                float root=race switch{0=>female?.014f:.009f,1=>.004f,2=>.009f,4=>.012f,_=>.006f};
                float arch=race switch{0=>.002f,2=>-.008f,4=>-.002f,5=>.002f,_=>-.004f};
                if(faceV7){
                    // Expressive intent without dragging the medial brow
                    // into a permanently hostile V. Preserve explicit
                    // wince, blink and asymmetric smirk independently.
                    neutral.Y+=weight*(.001f+.003f*inner);
                    intent.Y+=weight*(.003f-.008f*inner);
                    intent.X-=side*inner*.0025f*weight;
                    open=intent+Vector2.Up*(.007f*weight*inner);
                    closed=neutral;closed.Y-=part==StrokePart.Fold?.006f:.002f;
                    wince.Y+=weight*((side<0?-.013f:-.010f)+.017f*inner);
                    wince.X-=side*inner*.003f;
                    amused=neutral;amused.Y+=weight*(side<0?.011f-.005f*inner:-.004f);
                }else{
                    neutral.Y+=weight*(Mathf.Lerp(arch,root,inner)+(side<0?(female?.003f:.0015f):0));
                    intent.Y+=weight*(.005f-.017f*inner);
                    intent.X-=side*inner*.005f*weight;
                    open=intent+Vector2.Up*(.003f*weight*inner);
                    closed=neutral;
                    closed.Y-=part==StrokePart.Fold?.009f:.002f;
                    wince.Y+=weight*((side<0?-.017f:-.012f)+.023f*inner);
                    wince.X-=side*inner*.004f;
                    amused=neutral;
                    amused.Y+=weight*(side<0?.013f-.008f*inner:-.006f);
                }
            }else if(part is StrokePart.Eye or StrokePart.Iris or StrokePart.Lash){
                if(faceV7){
                    bool iris=part==StrokePart.Iris;
                    float slant=x-.073f;
                    var metrics=EyeMetrics.For(female,race,portraitV3,true,faceV7B);
                    float rawY=iris?Mathf.Clamp(p.Y,-.029f,.029f):p.Y;
                    p.X+=side*slant*(metrics.Width-1);
                    Vector2 Key(EyeKey k)=>new(p.X,WhiteY(female,metrics,x,rawY,side,k,true,faceV7B));
                    neutral=Key(EyeKey.Rest);intent=Key(EyeKey.Focus);open=Key(EyeKey.Exert);
                    closed=Key(EyeKey.Blink);wince=Key(EyeKey.Wince);amused=Key(EyeKey.Smirk);
                    if(iris)open.X-=slant*side*.10f;
                    if(part==StrokePart.Lash){
                        float v=(rawY+.004f)*metrics.Height-.004f+metrics.Rise*slant;
                        float ink=.37f*Mathf.Max(-.003f,v-.003f-.12f*slant);
                        closed.Y+=ink;if(side<0)wince.Y+=ink;
                    }
                }else{
                    bool iris=part==StrokePart.Iris;
                    float slant=x-.073f;
                    // Five apertures share the same blink and gaze keys. The
                    // inside corner stays close to the nose even at full focus.
                    var metrics=EyeMetrics.For(female,race,portraitV3);
                    float rise=metrics.Rise,height=metrics.Height,width=metrics.Width,taper=metrics.Taper;
                    float corner=Mathf.SmoothStep(.085f,.135f,x);
                    p.X+=side*slant*(width-1);
                    if(iris){
                        // The iris disappears behind the upper lash. Avoid letting
                        // the dark limbal ring draw over the crease above the eye.
                        p.Y=Mathf.Clamp(p.Y,portraitV3?-.022f:female?-.022f:-.0175f,(portraitV3?.009f:female?.010f:.006f)+.24f*slant);
                    }
                    p.Y=(p.Y+.004f)*height-.004f+rise*slant+taper*corner;
                    neutral=new(p.X,p.Y+.001f+.06f*(p.Y+.005f)-.04f*slant);
                    intent=new(p.X,(female?.75f:.71f)*p.Y-.004f+.10f*slant);
                    open=new(p.X,1.16f*p.Y+.002f+.125f*slant);
                    if(iris){
                        // A smaller iris in the wide-eyed contact pose.
                        open.X-=slant*side*.18f;
                        open.Y=.91f*p.Y+.08f*slant;
                    }
                    float arc=-.013f+1.47f*slant*slant+.051f*slant;
                    // Fold the lower strokes into the eye seam without dragging
                    // a second lash line down the cheek on a blink.
                    float lash=part==StrokePart.Lash?.52f*Mathf.Max(-.004f,p.Y-.003f-.14f*slant):0;
                    closed=new(p.X,arc+lash);
                    var pinch=new Vector2(p.X,-.004f-1.45f*slant*slant+.039f*slant+lash);
                    wince=side<0?pinch:pinch.Lerp(intent,.49f);
                    amused=neutral.Lerp(intent,side>0?.64f:.23f);
                }
            }else if(part is StrokePart.Lip or StrokePart.LowerLip or StrokePart.Bite){
                float center=faceV7?HeroFaceLipY(female):portraitV3?-.123f:female?-.121f:-.133f;
                float corner=Mathf.SmoothStep(.009f,female?.042f:.051f,x);
                if(part==StrokePart.Bite){
                    // The coloured mouth interior collapses under the resting lip.
                    neutral.Y=intent.Y=closed.Y=amused.Y=center;
                    wince.Y=center+.46f*(p.Y-center)-corner*.007f;
                    wince.X*=1.04f;
                }else{
                    float ease=faceV7?.001f:race switch{0=>.004f,1=>-.002f,2=>-.001f,4=>.006f,_=>.002f};
                    neutral.Y+=corner*(ease+(side>0?.003f:0));
                    closed=neutral;
                    intent.Y-=corner*(faceV7?.004f:.008f);
                    amused.Y+=corner*(side<0?.018f:.008f);
                    amused.X*=1.08f;
                    if(part==StrokePart.LowerLip){
                        open.Y-=faceV7?(female?.026f:.030f):female?.033f:.038f;
                        wince.Y-=.016f;
                    }else{
                        open.Y+=.005f-.010f*corner;
                        wince.Y+=.002f-.011f*corner;
                    }
                }
            }
            // Project the actual iris into the aperture painted for this
            // exact facial key, including the old gaze offset and the
            // smaller/shifted iris of the exert frame. Hollow mask slits
            // use their own closed shell and never enter this branch.
            bool crop=mangaEyes&&socketSide==0&&part==StrokePart.Iris;
            if(crop)
            {
                neutral=ClipEye(female,race,side,neutral,EyeKey.Rest,portraitV3,faceV7,faceV7B,faceV7C);
                intent=ClipEye(female,race,side,intent,EyeKey.Focus,portraitV3,faceV7,faceV7B,faceV7C);
                closed=ClipEye(female,race,side,closed,EyeKey.Blink,portraitV3,faceV7,faceV7B,faceV7C);
                open=ClipEye(female,race,side,open,EyeKey.Exert,portraitV3,faceV7,faceV7B,faceV7C);
                wince=ClipEye(female,race,side,wince,EyeKey.Wince,portraitV3,faceV7,faceV7B,faceV7C);
                amused=ClipEye(female,race,side,amused,EyeKey.Smirk,portraitV3,faceV7,faceV7B,faceV7C);
            }
            var basePoint=project(neutral,lift);
            Vector3 Draw(Vector2 pos)=>pos==neutral?basePoint:project(pos,lift);
            rest.Add(basePoint);
            focus.Add(Draw(intent));
            blink.Add(Draw(closed));
            voice.Add(Draw(open));
            hurt.Add(Draw(wince));
            smile.Add(Draw(amused));
            if(socketSide!=0){tint.Add(color);return;}
            if(part==StrokePart.Iris){
                var step=new Vector2(.0105f,side*.0018f);
                Vector2 towardLeft=neutral-step,towardRight=neutral+step;
                if(crop)
                {
                    towardLeft=ClipEye(female,race,side,towardLeft,EyeKey.Rest,portraitV3,faceV7,faceV7B,faceV7C);
                    towardRight=ClipEye(female,race,side,towardRight,EyeKey.Rest,portraitV3,faceV7,faceV7B,faceV7C);
                }
                left.Add(project(towardLeft,lift));
                right.Add(project(towardRight,lift));
            }else{
                left.Add(basePoint);
                right.Add(basePoint);
            }
            tint.Add(color);
        }

        static Godot.Collections.Array Vertices(List<Vector3> v)
        {
            var a=new Godot.Collections.Array();
            a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex]=v.ToArray();
            return a;
        }

        public ArrayMesh Bake()
        {
            var mesh=new ArrayMesh{BlendShapeMode=Mesh.BlendShapeMode.Normalized};
            mesh.AddBlendShape("Focus");
            mesh.AddBlendShape("Blink");
            mesh.AddBlendShape("Exert");
            mesh.AddBlendShape("GazeLeft");
            mesh.AddBlendShape("GazeRight");
            mesh.AddBlendShape("Wince");
            mesh.AddBlendShape("Smirk");
            using var basePose=Vertices(rest);
            basePose[(int)Mesh.ArrayType.Color]=tint.ToArray();
            basePose[(int)Mesh.ArrayType.Index]=indices.ToArray();
            using var f=Vertices(focus);
            using var b=Vertices(blink);
            using var v=Vertices(voice);
            using var l=Vertices(left);
            using var r=Vertices(right);
            using var w=Vertices(hurt);
            using var s=Vertices(smile);
            var shapes=new Godot.Collections.Array<Godot.Collections.Array>{f,b,v,l,r,w,s};
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,basePose,shapes);
            return mesh;
        }
    }

    static readonly FaceSurface?[] Sockets=new FaceSurface?[2];
    MeshInstance3D? secondEye;
    void MaskEye(MeshInstance3D socket,int side,Material glow){
        var surface=Sockets[female?1:0]??=new FaceSurface(socket.Mesh).Index();
        var drawing=new FacialDrawing(female,race,surface.Project,side);
        var color=(glow as StandardMaterial3D)?.AlbedoColor??spiritColor;
        // Taper the light into the two canthi, with a pale lower crescent
        // and a blade-shaped pupil. Coordinates are millimetres on the mask.
        void Band(Color tint,float lift,float x,float y,float width,float height,float slope,float curve){
            Vector2 Point(int i,int j){
                float u=i/8f-1,v=j*.5f-1;
                return new Vector2(x+u*width,(y+u*slope)+v*height*(1-Mathf.Pow(Mathf.Abs(u),curve)))*.001f;
            }
            void Dot(Vector2 p)=>drawing.Add(p,lift,tint,StrokePart.Fixed);
            for(int i=0;i<16;i++){
                for(int j=0;j<4;j++){
                    var a=Point(i,j);var b=Point(i+1,j);var c=Point(i,j+1);var d=Point(i+1,j+1);
                    if(i>0){Dot(a);Dot(b);Dot(c);}
                    if(i<15){Dot(b);Dot(d);Dot(c);}
                }
            }
        }
        // A low, straight slit under a heavy brow or a lifted crescent
        // around a larger iris. Keep the catchlight on the lit side.
        Band(color,.006f,0,0,female?81:84,female?22:16,side*(female?5:1),female?1.7f:1.25f);
        Band(color.Lerp(Colors.White,.4f),.01f,0,female?-9:-6,48,5,side*2,1.55f);
        Band(color.Lerp(Colors.White,.73f),.014f,0,0,female?23:17,female?19:13,0,1.65f);
        Band(new Color("100c22"),.018f,0,0,female?11:6,female?18:14,side*4,female?1.85f:1.08f);
        Band(new Color("fff8ec"),.022f,11,female?8:5,female?7:5,5,0,2.4f);
        var ink=Ink(Colors.White);
        ink.VertexColorUseAsAlbedo=true;
        ink.VertexColorIsSrgb=true;
        var eye=Part(socket,ink,drawing.Bake(),default);
        if(side<0)expression=eye;
        else secondEye=eye;
    }
    MeshInstance3D? expression;
    float focusAmount,voiceAmount,gaze,painAmount,smileAmount,blinkAmount;
    internal int ExpressionPreview;

    void UpdateExpression(float time,float dt,float intensity,bool guard,ReleaseCharacterFrame acting)
    {
        if(expression==null)return;
        // Let the eyes lead the corresponding idle head turn in Bearing().
        float period=race switch{1=>6.1f,2=>5.2f,3=>3.78f,_=>4.66f};
        float t=Mathf.PosMod(time,period)/period;
        float look=Ramp(t,.13f,.176f)*(1-Ramp(t,.54f,.59f));
        float glance=(race is 1 or 2 or 4?.91f:-.86f)*look;
        float aim=Mathf.Clamp(glance*(1-wind)-.96f*turn,-1,1);
        float strain=Mathf.Clamp(Mathf.Max(guard?.78f:wind*.36f,intensity),0,1);
        float effort=0;
        if(!guard && (StrikeStep>0 || Skill>0 && Swing>0)){
            float offset=attackAge-(Skill>0?.112f:attackBeat.Contact);
            // Archers stay composed through the release. Heavy strikes get a
            // longer open mouth hold while a short jab only parts the lips.
            bool heavy=countering||StrikeStep==3||Skill==4;
            float weight=heavy?1:Skill>0?.66f:StrikeStep==2?.51f:.32f;
            if(race==2)weight*=heavy?.69f:.13f;
            effort=weight*Ramp(offset,-.079f,-.009f)*(1-Ramp(offset,.034f,heavy?.16f:.097f));
        }
        float pain=Mathf.Max(crumple,Mathf.Clamp(flinch.Length()*3.86f,0,1));
        float ease=race switch{0=>.61f,1=>.25f,2=>.34f,4=>.78f,_=>.68f};
        float smile=ease*Ramp(t,.26f,.39f)*(1-Ramp(t,.52f,.72f));
        // An occasional double blink, offset by haircut to avoid a crowd of
        // characters blinking together. No idle blink during a fight.
        float phase=Mathf.PosMod(time+1.23f+.17f*race+.036f*haircut,10.89f);
        static float Blink(float u)=>Ramp(u,0,.048f)*(1-Ramp(u,.089f,.188f));
        float shut=Blink(phase-3.79f)+Blink(phase-7.48f)+.84f*Blink(phase-7.76f);
        if(ExpressionPreview!=0){
            strain=ExpressionPreview==1?1:0;
            effort=ExpressionPreview==2?1:0;
            pain=ExpressionPreview==3?1:0;
            smile=ExpressionPreview==4?1:0;
            shut=aim=0;
        }
        static float Follow(float value,float goal,float dt,float attack,float release)=>
            Mathf.Lerp(value,goal,Ease(dt,goal>value?attack:release));
        focusAmount=Follow(focusAmount,strain,dt,40,9);
        voiceAmount=Follow(voiceAmount,effort,dt,52,23);
        painAmount=Follow(painAmount,pain,dt,67,16);
        smileAmount=Follow(smileAmount,smile,dt,14,17);
        blinkAmount=Follow(blinkAmount,shut,dt,105,74);
        gaze=Follow(gaze,aim,dt,38,38);

        // Prioritise the recoil over the outgoing attack. Every pose includes
        // its own brows and lids, so mixing the key weights twice distorts them.
        float shout=voiceAmount*(1-painAmount);
        float focus=focusAmount*(1-painAmount-shout);
        float rest=Mathf.Max(0,1-painAmount-shout-focus);
        float blink=blinkAmount*rest*(1-Ramp(strain,.09f,.45f));
        float grin=smileAmount*(rest-blink);
        float offsetX=gaze*(rest-blink-grin);
        if(acting.Active&&ExpressionPreview==0)
        {
            // Convex mix of the final authored facial keys only. Keep the
            // actual pain channel and all ordinary smoothing state intact;
            // a new attack, recoil or defense immediately owns the face.
            float available=1-painAmount;
            float keep=1-acting.Weight;
            focus=focus*keep+available*acting.Focus*acting.Weight;
            shout=shout*keep+available*acting.Exert*acting.Weight;
            grin=grin*keep+available*acting.Resolve*acting.Weight;
            blink*=keep;offsetX*=keep;
        }
        void Apply(MeshInstance3D drawing){
            drawing.SetBlendShapeValue(0,focus);
            drawing.SetBlendShapeValue(1,blink);
            drawing.SetBlendShapeValue(2,shout);
            drawing.SetBlendShapeValue(3,Mathf.Max(0,-offsetX));
            drawing.SetBlendShapeValue(4,Mathf.Max(0,offsetX));
            drawing.SetBlendShapeValue(5,painAmount);
            drawing.SetBlendShapeValue(6,grin);
        }
        Apply(expression);
        if(secondEye!=null)Apply(secondEye);
        if(RegaliaFx?.AlmightyEyes is {} iris&&GodotObject.IsInstanceValid(iris))Apply(iris);
    }
}
