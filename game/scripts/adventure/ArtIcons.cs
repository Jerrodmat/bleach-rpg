using System;
using Godot;

namespace Adventure;

/// <summary>Route-specific skill glyphs for dark surfaces. Uses the caller's current draw transform.</summary>
public static class ArtIcons
{
    public static void Draw(CanvasItem canvas, Vector2 center, float radius, int route, int slot, Color tint)
    {
        if (radius <= 0 || slot is < 0 or > 3) return;
        var brush = new Brush(canvas, center, radius / 32, tint);
        switch (route)
        {
            case 1: brush.Blade(slot); break;
            case 2: brush.Star(slot); break;
            case 3: brush.Fang(slot); break;
            case 4: brush.Chain(slot); break;
            case 5: brush.Fragment(slot); break;
            default: brush.Palm(slot); break;
        }
    }

    // Work in a unit disc of radius 32. The two basis vectors rotate or reflect an entire motif.
    private struct Brush
    {
        private readonly CanvasItem canvas;
        private readonly Vector2 origin;
        private readonly float scale;
        private Vector2 across, down;
        private readonly Color tint, shade;
        private static readonly Color Ink = new("0a1320"), Light = new("fffbed");

        public Brush(CanvasItem canvas, Vector2 center, float scale, Color color)
        {
            this.canvas = canvas;
            origin = center;
            this.scale = scale;
            across = Vector2.Right * scale;
            down = Vector2.Down * scale;
            tint = color.A == 0 ? new("8beddc") : new Color(color, 1);
            shade = Ink.Lerp(tint,.56f);
        }

        private void Basis(float angle = 0, int side = 1)
        {
            Vector2 axis = Vector2.FromAngle(angle) * scale;
            across = axis * side;
            down = new(-axis.Y,axis.X);
        }

        private readonly Vector2 At(float x, float y) => origin + x*across + y*down;

        private readonly void Stroke(Color c, params ReadOnlySpan<float> xy)
        {
            int n = xy.Length / 2;
            Span<Vector2> points = stackalloc Vector2[n+1];
            for (int j = 0; j < n; j++) points[j] = At(xy[2*j],xy[2*j+1]);
            points[n] = points[0];
            canvas.DrawColoredPolygon(points[..n],c,ReadOnlySpan<Vector2>.Empty,null);
            canvas.DrawPolyline(points,c,1f,true);
        }

        private readonly void Disc(float x, float y, float r, Color c)
            => canvas.DrawCircle(At(x,y),r*scale,c,true,-1,true);

        private readonly void Ring(float x, float y, float r, Color c, float w = 1.5f)
            => canvas.DrawCircle(At(x,y),r*scale,c,false,w*scale,true);

        private readonly void Spark(float x, float y, float w, float h, Color c)
            => Stroke(c,x,y-h, x+w*.2f,y-h*.2f, x+w,y, x+w*.2f,y+h*.2f,
                x,y+h, x-w*.2f,y+h*.2f, x-w,y, x-w*.2f,y-h*.2f);

        public void Palm(int slot)
        {
            switch (slot)
            {
                case 0: // Palm Bolt • a condensed pearl carried on a wave of force
                    Basis(.85f);
                    Stroke(shade,-14,-12,-8,-4,-4,28,-13,10);
                    Stroke(tint,14,-12,11,10,4,25,5,-6);
                    Stroke(tint,-9,-8,9,-8,0,31);
                    Stroke(Light,-5,-8,4,-8,0,19);
                    Disc(0,-11,13,Ink);
                    Ring(0,-11,13,tint,2);
                    Disc(0,-11,9,tint);
                    Spark(0,-11,18,20,Light);
                    Stroke(Light,-20,-8,-16,5,-15,15,-21,4);
                    Spark(19,2,4,7,Light);
                    break;
                case 1: // Pulse • three shock fronts from a single heartbeat
                    Ring(0,0,20,shade,2);
                    Ring(0,0,13,tint,2);
                    Disc(0,0,9,Ink);
                    for (int i = 0; i < 2; i++)
                    {
                        Basis(i*Mathf.Pi);
                        Stroke(tint,-22,-13,-13,-24,1,-28,14,-24,0,-24,-11,-21);
                    }
                    Basis();
                    Stroke(Ink,-31,2,-14,-4,-9,0,-2,-24,6,1,10,-7,31,-3,31,3,13,2,6,22,-2,0,-8,13,-17,4);
                    Stroke(Light,-31,2,-14,-2,-9,4,-2,-18,6,8,11,-4,31,-2,13,0,6,17,-2,-5,-8,10,-16,2);
                    break;
                case 2: // Focus • an open eye with a luminous iris
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Basis(0,s);
                        Stroke(tint,0,-13,11,-11,23,-5,30,-8,22,2,11,-5,0,-8);
                        Stroke(tint,0,14,10,12,23,5,14,14,0,19);
                        Stroke(shade,4,-17,13,-20,20,-16,14,-16);
                    }
                    Disc(0,0,11,Ink);
                    Ring(0,0,10,Light,2);
                    Spark(0,0,8,14,tint);
                    Spark(0,-22,5,8,Light);
                    Spark(0,24,3,5,tint);
                    break;
                case 3: // Surge • forked lightning
                    Ring(0,0,20,shade,2);
                    Stroke(shade,-7,-23,-27,6,-17,5,-20,17,-8,0,-19,1);
                    Stroke(tint,14,-21,-6,3,3,1,-12,28,19,-5,7,-3);
                    Stroke(Light,8,-29,-16,5,0,2,-10,28,12,-6,-3,-4);
                    Stroke(tint,15,19,22,-1,30,-4,25,8);
                    Spark(-14,-17,5,8,Light);
                    Spark(10,20,5,7,Light);
                    break;
            }
        }

        public void Blade(int slot)
        {
            switch (slot)
            {
                case 0: // Wind Cut • a single curved edge and its wake
                    Stroke(shade,-24,9,-12,-5,4,-18,18,-23,2,-14);
                    Stroke(tint,-12,24,9,14,23,-6,26,-15,24,1,12,16);
                    Basis(.8f);
                    Stroke(tint,-5,9,-6,-12,-3,-25,2,-31,3,9);
                    Stroke(Light,-5,8,-6,-11,-3,-25,1,-29,-2,-14,-1,9);
                    Stroke(tint,-13,8,13,8,8,12,-8,12);
                    Stroke(Light,-3,13,3,13,3,29,0,31,-3,29);
                    for (int y = 16; y <= 26; y += 5)
                        Stroke(Ink,-2,y,0,y-2,2,y,0,y+2);
                    Spark(5,-14,7,10,Light);
                    break;
                case 1: // Bell Sweep • a hanging bell struck by a passing blade
                    Ring(0,-20,5,Light,3);
                    Disc(0,18,5,tint);
                    Stroke(tint,-19,15,-13,6,-12,-8,-7,-15,6,-15,12,-8,13,6,19,15);
                    Stroke(Light,-16,13,-11,3,-10,-8,-5,-13,-7,3,-12,13);
                    Stroke(Ink,3,-10,9,-6,10,4,4,2);
                    Stroke(Ink,-27,14,-17,3,3,-1,27,-12,11,1,-13,11);
                    Stroke(Light,-30,10,-16,3,8,-4,27,-14,16,-4,-7,4);
                    Stroke(shade,-29,-5,-18,-11,-22,-3,-17,0,-25,1);
                    Stroke(tint,17,8,28,-5,26,4,14,19,6,23);
                    break;
                case 2: // Spirit Ward • folded paper crest
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Basis(0,s);
                        Stroke(shade,0,29,17,14,26,-6,22,10);
                        Stroke(tint,1,-21,22,-14,14,7,1,23,6,7,15,-10);
                        Stroke(Light,2,-19,25,-19,18,-14);
                        Stroke(tint,4,0,12,-7,8,3,2,10);
                    }
                    Spark(0,-4,8,20,Light);
                    Spark(0,0,3,6,tint);
                    break;
                case 3: // Dawnfall • a blade falling into the morning sun
                    Disc(0,3,18,shade);
                    Disc(0,3,14,tint);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Basis(0,s);
                        Stroke(Light,4,16,19,3,30,0,18,8,11,15);
                        Stroke(tint,5,20,23,12,15,21,0,26);
                        Stroke(tint,14,-13,21,-22,18,-11);
                    }
                    Stroke(Ink,-6,-19,6,-19,6,8,0,20,-6,8);
                    Stroke(Light,-3,-28,3,-28,3,4,0,15,-3,4);
                    Stroke(Light,-14,-20,14,-20,6,-16,-6,-16);
                    Spark(0,18,13,12,Light);
                    break;
            }
        }

        public void Star(int slot)
        {
            switch (slot)
            {
                case 0: // Star Arrow • crystal arrowhead with split flights
                    Basis(.8f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Basis(.8f,s);
                        Stroke(tint,0,-31,13,-6,12,1,0,-11);
                        Stroke(shade,8,-26,19,-8,15,-7);
                        Stroke(tint,3,12,10,6,8,18,2,26);
                    }
                    Stroke(Light,0,-31,5,-10,2,-8,1,30,-2,21,-2,-9);
                    Spark(0,-10,12,7,Light);
                    Spark(16,4,4,7,Light);
                    break;
                case 1: // Arrow Rain • three falling shafts
                    Basis(.52f);
                    for (int i = -1; i <= 1; i++)
                    {
                        int x = 15*i, y = i == 0 ? 30 : 17;
                        Color c = i == 0 ? Light : tint;
                        Stroke(c,x,-25,x+2,y-13,x+7,y-19,x,y,x-7,y-19,x-2,y-13);
                        Stroke(shade,x-5,y-21,x,y-17,x+5,y-21,x,y-14);
                    }
                    Spark(7,-16,4,9,Light);
                    Spark(-8,-6,4,7,Light);
                    break;
                case 2: // Silver Veil • layered wings
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Basis(0,s);
                        Stroke(Light,4,-7,18,-11,26,-18,24,-7,16,-1,6,1);
                        Stroke(tint,6,4,20,0,26,-5,22,6,9,12);
                        Stroke(shade,9,15,21,11,14,20,1,27);
                        Stroke(tint,4,-14,14,-22,11,-14);
                    }
                    Stroke(Light,0,-13,6,4,0,20,-6,4);
                    Stroke(Ink,0,-4,3,3,0,11,-3,3);
                    Spark(0,-21,7,10,tint);
                    break;
                case 3: // Nova • a cut gem shattering radially
                    Ring(0,0,21,shade,1.5f);
                    for (int i = 0; i < 8; i++)
                    {
                        Basis(i*Mathf.Tau/8);
                        Stroke(i%2 == 0 ? Light : tint,0,-31,4,-15,0,-9,-4,-15);
                        Stroke(tint,8,-26,11,-22,7,-18);
                    }
                    Basis();
                    Spark(0,0,18,18,Light);
                    Stroke(Ink,0,-6,5,0,0,6,-5,0);
                    break;
            }
        }

        public void Chain(int slot)
        {
            switch(slot)
            {
                case 0: // Chain Snare
                    Basis(.78f);
                    for(int i=0;i<4;i++)
                        Ring(0,24-10*i,7,i%2==0?Light:tint,3);
                    Stroke(tint,-3,-8,-3,-21,-13,-19,0,-31,13,-19,3,-21,3,-8);
                    Spark(0,-17,5,10,Light);
                    break;
                case 1: // Pulse Reel
                    Ring(0,0,20,shade,3);
                    for(int i=0;i<3;i++){
                        Basis(i*Mathf.Tau/3);
                        Stroke(tint,-27,-11,-9,-13,-14,-22,0,-16,-10,0,-11,-8);
                        Ring(-24,-10,5,Light,2);
                    }
                    Spark(0,0,9,12,Light);
                    break;
                case 2: // Iron Promise
                    Ring(0,-10,14,Light,5);
                    Stroke(tint,-21,-4,21,-4,17,16,0,29,-17,16);
                    Stroke(shade,0,-4,21,-4,17,16,0,29);
                    Disc(0,6,5,Ink);
                    Stroke(Ink,0,5,5,19,-5,19);
                    Spark(-14,-9,11,12,Light);
                    break;
                case 3: // Chain Break
                    for(int i=0;i<2;i++){
                        Basis(.75f+Mathf.Pi*i);
                        Ring(0,23,7,tint,4);
                        Stroke(Light,-9,7,-5,12,5,12,9,6,10,11,6,17,-6,17,-10,11);
                        Stroke(tint,-28,-4,-12,-9,-17,-2,-9,3);
                    }
                    Spark(0,0,9,15,Light);
                    break;
            }
        }

        public void Fragment(int slot)
        {
            switch(slot)
            {
                case 0: // Bala
                    Basis(.73f);
                    for(int i=-1;i<=1;i++){
                        int x=16*i,y=i==0?-20:-5;
                        Stroke(tint,x-6,y,x+6,y,x,24);
                        Disc(x,y,7,tint);
                        Disc(x,y,4,Light);
                    }
                    break;
                case 1: // Crescent
                    Basis(-.6f);
                    Stroke(tint,-10,-29,10,-21,20,-7,20,8,9,23,-10,29,3,17,8,0,2,-17);
                    Stroke(Light,-10,-29,2,-20,12,-6,12,6,3,20,-10,29,0,14,4,0,-1,-16);
                    Spark(-11,0,12,18,Light);
                    break;
                case 2: // Hierro
                    for(int s=-1;s<=1;s+=2){
                        Basis(0,s);
                        Stroke(Light,0,-27,23,-16,19,0,0,-13);
                        for(int k=0;k<2;k++){
                            int y=k*15;
                            Stroke(tint,1,y-9,19-3*k,y+4,13-4*k,y+10,1,y+1);
                        }
                    }
                    Spark(0,15,8,15,Light);
                    break;
                case 3: // Cero
                    Basis(.78f);
                    Stroke(tint,-17,-24,17,-24,5,13,-5,13);
                    Stroke(Light,-9,-29,9,-29,1,13,-1,13);
                    Ring(0,12,16,tint,3);
                    Disc(0,12,10,Ink);
                    Spark(0,12,15,16,Light);
                    break;
            }
        }

        public void Fang(int slot)
        {
            switch (slot)
            {
                case 0: // Fang Shot • a barbed projectile
                    Basis(.72f);
                    Stroke(tint,4,-30,14,-14,12,10,7,1,-3,26,-2,9,-14,17,-9,-5,-15,1,-10,-15);
                    Stroke(Ink,2,-21,6,-13,2,-4,-5,-8);
                    Stroke(Light,4,-30,10,-15,7,-5,5,-13,-4,-18);
                    Stroke(Light,4,-2,-6,1,-10,12,-4,6,-7,27);
                    Stroke(Light,-17,-13,-23,1,-20,16);
                    Stroke(tint,17,-14,19,1,13,19,23,1);
                    Disc(1,-12,3,Light);
                    break;
                case 1: // Rend • staggered claw marks
                    Basis(.71f);
                    for (int i = -1; i <= 1; i++)
                    {
                        int x = i*13, h = i == 0 ? 31 : 24;
                        Stroke(tint,x-3,-h,x+4,-h+8,x+6,3,x-4,h,x-1,5,x-5,11,x,0);
                        Stroke(Light,x-3,-h,x+1,-h+6,x+3,-3,x-1,7,x,0);
                    }
                    Stroke(tint,-22,-6,-26,7,-20,13);
                    Stroke(Light,22,6,26,-7,20,-13);
                    break;
                case 2: // Devour • jaws closing around an ember
                    for (int i = 0; i < 2; i++)
                    {
                        Basis(i*Mathf.Pi+.2f);
                        Stroke(tint,-23,10,-19,-11,-9,-22,7,-26,22,-16,11,-17,-6,-15,-17,-5);
                        Stroke(Light,-19,-12,-11,-18,-14,-2,-20,3);
                        Stroke(Light,-9,-18,0,-20,-6,-9);
                        Stroke(tint,3,-20,12,-19,6,-12);
                        Stroke(shade,20,-12,28,-7,26,3);
                    }
                    Ring(0,0,8,tint,2);
                    Spark(0,0,6,12,Light);
                    break;
                case 3: // Rupture • wild rift between two horns
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Basis(0,s);
                        Stroke(tint,4,15,16,-2,21,-21,25,1,15,8,12,16);
                        Stroke(Light,11,4,14,-14,5,-6);
                        Stroke(shade,2,22,13,18,23,10,15,23,0,28);
                        Stroke(tint,8,-15,12,-28,16,-20);
                        Stroke(Light,24,9,30,-6,30,3);
                    }
                    Stroke(Light,4,-31,-7,0,0,-3,-4,19,7,-10,1,-8);
                    Spark(0,16,11,12,tint);
                    Disc(0,16,3,Light);
                    break;
            }
        }
    }
}
