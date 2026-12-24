using Godot;
namespace Adventure;

internal static class SteelwaterGalleryArt
{
    // Audition only until a rendered playthrough has been reviewed.
    internal static bool Enabled=OS.GetCmdlineUserArgs().Contains("steelwater-gallery");
}

public partial class WorldArt
{
    // One continuous local path in the reserved Steelwater quadrant. All old
    // source geometry, RNG, roads, collision and original quest remain intact.
    // These are separate streamed batches and solids, removed with the owner.
    static void SteelwaterGallery(StaticBody3D owner,Vector3 center,Basis orientation)
    {
        using var p=new VistaPainter(owner,"SteelwaterMaintenanceGallery",center,orientation);
        const float W=2.4f;
        var up=Vector3.Up;
        void B(Vector3 at,Vector3 size,string c,bool glow=false)=>p.Box(at,size,c,glow:glow);
        void Beam(Vector3 a,Vector3 b,float width,string c,bool glow=false)
            =>p.Bar(a,b,width,c,glow:glow);
        void Rail(Vector3 a,Vector3 b,bool marker=false)
        {
            // Continuous physical side protection follows the height of the
            // real deck. Rails remain visible and the open corners stay open.
            p.GalleryRail(a,b,.10f,1.15f);
            Beam(a+up*1.12f,b+up*1.12f,.075f,"d6a044");
            Beam(a+up*.56f,b+up*.56f,.055f,"51606a");
            Beam(a+up*.115f,b+up*.115f,.09f,"283b48");
            int n=Mathf.CeilToInt(a.DistanceTo(b)/1.8f);
            for(int k=0;k<=n;k++)
            {
                var q=a.Lerp(b,k/(float)n);
                Beam(q,q+up*1.14f,.085f,"51606a");
                B(q+up*1.145f,new(.12f,.06f,.12f),"79533c");
            }
            if(marker)
            {
                var q=a.Lerp(b,.5f);
                B(q+up*.79f,new(.19f,.32f,.19f),"283b48");
                B(q+up*.94f,new(.12f,.10f,.12f),"ffb35d",true);
            }
        }
        void Span(Vector3 a,Vector3 b,bool toe=false,bool fromOldBase=false)
        {
            var d=b-a;
            var side=new Vector3(-d.Z,0,d.X).Normalized();
            float length=new Vector2(d.X,d.Z).Length();
            p.GalleryDeck(a,b,W,toe ? .22f : .29f,toe ? 0 : fromOldBase ? .13f : float.NegativeInfinity);
            if(toe)
            {
                foreach(int s in new[]{-1,1})
                    Beam(a+side*s*1.08f+up*.016f,b+side*s*1.08f+up*.016f,.035f,"d6a044");
                return;
            }
            foreach(int s in new[]{-1,1})
            {
                // Stringers and diagonal web bracing below the deck; the
                // original plinth below the front span stays unobstructed.
                var ta=a+side*s*1.16f-up*.29f;
                var tb=b+side*s*1.16f-up*.29f;
                var la=ta-up*.65f;var lb=tb-up*.65f;
                Beam(ta,tb,.19f,"283b48");Beam(la,lb,.18f,"4d626b");
                int n=Mathf.CeilToInt(length/2.35f);
                for(int k=0;k<n;k++)
                {
                    float q=k/(float)n,r=(k+1f)/n;
                    var t=ta.Lerp(tb,q);var t2=ta.Lerp(tb,r);var l=la.Lerp(lb,q);var l2=la.Lerp(lb,r);
                    Beam(t,l,.105f,"4d626b");Beam(k%2==0?t:l,k%2==0?l2:t2,.105f,"ac7838");
                }
                Rail(a+side*s*1.15f,b+side*s*1.15f);
                Beam(a+side*s*.96f+up*.012f,b+side*s*.96f+up*.012f,.03f,"ac7838");
            }
            int ticks=Mathf.CeilToInt(length/.48f);
            for(int k=1;k<ticks;k++)
            {
                var q=a.Lerp(b,k/(float)ticks)+up*.016f;
                Beam(q-side*1.045f,q+side*1.045f,.027f,"697b81");
            }
            int joints=Mathf.CeilToInt(length/2.15f);
            for(int k=1;k<joints;k++)
            {
                var q=a.Lerp(b,k/(float)joints)-up*.42f;
                Beam(q-side*1.16f,q+side*1.16f,.16f,"4d626b");
                if(k%3==0)
                {
                    B(q+side*1.25f-up*.05f,new(.22f,.22f,.30f),"283b48");
                    B(q+side*1.30f-up*.05f,new(.09f,.12f,.19f),"ffb35d",true);
                }
            }
        }
        void Landing(Vector3 c,Vector3 openA,Vector3 openB)
        {
            p.Box(c-up*.145f,new(W,.29f,W),"42515b",true);
            for(int q=-2;q<=2;q++)
                Beam(c+new Vector3(-1.03f,.017f,.36f*q),c+new Vector3(1.03f,.017f,.36f*q),.028f,"697b81");
            foreach(var dir in new[]{Vector3.Left,Vector3.Right,Vector3.Back,Vector3.Forward})
            {
                if(dir==openA||dir==openB)continue;
                var side=new Vector3(-dir.Z,0,dir.X);var a=c+dir*1.15f-side*1.15f;
                var b=c+dir*1.15f+side*1.15f;
                Rail(a,b,Mathf.Abs(dir.X)>.5f);
                Beam(a-up*.19f,b-up*.19f,.18f,"283b48");
            }
        }
        Span(new(13.6f,0,16.5f),new(13.6f,.13f,14.5f),toe:true);
        Span(new(13.6f,.13f,13.5f),new(13.6f,6,1.2f),fromOldBase:true);
        Landing(new(13.6f,6,0),Vector3.Back,Vector3.Left);
        Span(new(12.4f,6,0),new(-12.4f,6,0));
        Landing(new(-13.6f,6,0),Vector3.Right,Vector3.Forward);
        Span(new(-13.6f,6,-1.2f),new(-13.6f,10.4f,-11.3f));
        Landing(new(-13.6f,10.4f,-12.5f),Vector3.Back,Vector3.Right);
        Span(new(-12.4f,10.4f,-12.5f),new(12.2f,10.4f,-12.5f));
        Rail(new(12.15f,10.4f,-13.65f),new(12.15f,10.4f,-11.35f),true);
        // Structural brackets attach to the original pylon faces, and new
        // slender support posts stay outside the original ground aisle.
        foreach(int sign in new[]{-1,1})
        {
            float x=sign*10;
            foreach(float dx in new[]{-.7f,.7f})
            {
                Beam(new(x+dx,4.4f,-2.42f),new(x+dx,5.60f,-.95f),.19f,"4d626b");
                Beam(new(x+dx,5.58f,-2.42f),new(x+dx,5.58f,-.82f),.21f,"283b48");
                B(new(x+dx,4.52f,-2.40f),new(.25f,.48f,.14f),"79533c");
                Beam(new(x+dx,8.1f,-9.60f),new(x+dx,9.95f,-11.31f),.18f,"4d626b");
                Beam(new(x+dx,9.98f,-9.62f),new(x+dx,9.98f,-11.40f),.20f,"283b48");
            }
            x=14.62f*sign;float z=sign>0?4.9f:-7.1f;
            float y=sign>0 ? .13f+(6-.13f)*(13.5f-z)/12.3f:6+(10.4f-6)*(-1.2f-z)/10.1f;
            B(new(x,(y-.8f+.13f)*.5f,z),new(.19f,y-.93f,.19f),"283b48");
            B(new(x,.27f,z),new(.65f,.27f,.65f),"79533c");
            Beam(new(x,y-.85f,z),new(x-.65f*sign,y-.22f,z),.18f,"4d626b");
        }
        B(new(-.7f,10.98f,-13.75f),new(.72f,.52f,.24f),"283b48");
        B(new(-.7f,11.06f,-13.89f),new(.63f,.32f,.05f),"6e844f");
        foreach(float x in new[]{-.9f,-.65f,-.4f})
            B(new(x,11.12f,-13.92f),new(.085f,.08f,.04f),"ffb35d",true);
        B(new(11.6f,10.78f,-13.76f),new(.28f,.52f,.24f),"283b48");
        B(new(11.6f,10.92f,-13.91f),new(.19f,.15f,.06f),"d3422d",true);
        // Surface-attached seams, rivets, tank bands and cap edge details
        // give the old coarse industrial forms visual hierarchy. No extra
        // collision, change to old meshes, or false new walkable roofs.
        foreach(int sign in new[]{-1,1})
        {
            float x=sign*10;
            foreach(float z in new[]{-2.39f,-9.61f})
            {
                foreach(float y in new[]{2.1f,4.1f,6.2f,8.3f,10.4f,12.4f,14.5f})
                    B(new(x,y,z),new(2.36f,.055f,.036f),"283b48");
                foreach(float q in new[]{-1.01f,1.01f})
                {
                    B(new(x+q,8,z),new(.115f,15.70f,.045f),"4d626b");
                    foreach(float y in new[]{1.3f,3.4f,5.4f,7.4f,9.4f,11.4f,13.4f,15.1f})
                        B(new(x+q,y,z),new(.17f,.13f,.077f),"79533c");
                }
                B(new(x,14.86f,z),new(1.84f,.30f,.055f),"d6a044");
                for(int i=-3;i<=3;i++)
                    Beam(new(x+i*.25f-.10f,14.73f,z),new(x+i*.25f+.10f,14.99f,z),.038f,"283b48");
            }
            foreach(int sx in new[]{-1,1})
            {
                float side=x+sx*1.21f;
                foreach(float z in new[]{-8.9f,-6,-3.1f})
                {
                    B(new(side,8,z),new(.036f,15.75f,.09f),"4d626b");
                    foreach(float y in new[]{2.1f,5.1f,8.2f,11.3f,14.5f})
                        B(new(side,y,z),new(.061f,.16f,.16f),"79533c");
                }
                foreach(float y in new[]{3.3f,6.5f,9.7f,12.9f})
                    B(new(side,y,-6),new(.028f,.055f,7.16f),"283b48");
            }
            var a=new Vector3(x,15.8f,-5.39f);var b=new Vector3(sign*5.1f,31.4f,-5.39f);
            Beam(a,b,.055f,"4d626b");
            for(int i=0;i<9;i++)B(a.Lerp(b,(i+.5f)/9),new(.34f,.11f,.055f),"79533c");
            Beam(new(x,15.7f,-9.39f),new(sign*5.1f,31.4f,-9.39f),.055f,"283b48");
            foreach(float z in new[]{-1.95f,-10.05f})B(new(x,15.72f,z),new(3.14f,.10f,.035f),"283b48");
            foreach(float y in new[]{15.51f,16.28f})B(new(x,y,-1.943f),new(3.14f,.06f,.033f),"ac7838");
        }
        foreach(float z in new[]{-4.74f,-10.26f})
        {
            B(new(0,31.22f,z),new(14.84f,.075f,.044f),"283b48");
            B(new(0,32.05f,z),new(14.84f,.075f,.044f),"4d626b");
            for(int i=-6;i<=6;i++)
            {
                B(new(i*1.08f,31.61f,z),new(.075f,.66f,.045f),"ac7838");
                foreach(float y in new[]{31.34f,31.88f})B(new(i*1.08f,y,z),new(.135f,.095f,.073f),"79533c");
            }
        }
        foreach(float x in new[]{-5.7f,0,5.7f})
        {
            // The source vertical taper has X/Z winding offset; ten equal
            // angles preserve its decagonal shape, not a broad proxy cylinder.
            Vector3 Ring(float i,float r,float y)=>new(x+r*Mathf.Cos(Mathf.Tau*i/10),y,-6+r*Mathf.Sin(Mathf.Tau*i/10));
            foreach(float y in new[]{1.55f,4.92f,8.12f})
                for(int i=0;i<10;i++)Beam(Ring(i,2.365f,y),Ring(i+1,2.365f,y),.085f,"4d626b");
            for(int i=0;i<10;i++)Beam(Ring(i,2.365f,1.02f),Ring(i,2.365f,8.24f),.035f,"283b48");
            var q=Ring(2.5f,2.22f,3.4f);
            B(q+Vector3.Back*.05f,new(.58f,.42f,.075f),"6e844f");
            B(q+new Vector3(0,.11f,.096f),new(.26f,.11f,.045f),"ffb35d",true);
        }
        p.Finish();
    }

    private sealed partial class VistaPainter
    {
        // Same four top vertices supplied to the native hull and drawn deck.
        // The entry wedge starts on the existing grade; its underside clips
        // at y0 or the old base y.13 so it cannot overlap the old base volume.
        internal void GalleryDeck(Vector3 a,Vector3 b,float width,float thickness,float bottomFloor)
        {
            var d=b-a;var side=new Vector3(-d.Z,0,d.X).Normalized()*width*.5f;
            var t=new[]{a-side,a+side,b+side,b-side};
            Vector3 Lower(Vector3 q)=>new(q.X,Mathf.Max(q.Y-thickness,bottomFloor),q.Z);
            var l=t.Select(Lower).ToArray();
            var c=new Color("42515b");
            Quad(t[0],t[1],t[2],t[3],c);
            Quad(l[3],l[2],l[1],l[0],c.Darkened(.22f));
            for(int i=0;i<4;i++)
            {
                int k=(i+1)%4;
                Quad(l[i],l[k],t[k],t[i],c.Darkened(.10f));
            }
            Shape(new ConvexPolygonShape3D{Points=t.Concat(l).Distinct().ToArray()},Vector3.Zero,Basis.Identity);
        }
        internal void GalleryRail(Vector3 a,Vector3 b,float width,float height)
        {
            var d=b-a;var side=new Vector3(-d.Z,0,d.X).Normalized()*width*.5f;
            var feet=new[]{a-side,a+side,b+side,b-side};
            Shape(new ConvexPolygonShape3D{Points=feet.Concat(feet.Select(q=>q+Vector3.Up*height)).ToArray()},Vector3.Zero,Basis.Identity);
        }
    }
}
