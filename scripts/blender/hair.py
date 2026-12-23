"""Character hair library. Draw guide knots in millimetres on the local head.
Each part is a closed, editable Blender mesh. Separate back panels swing on the rig.
"""
from math import sin, cos, pi, tau, sqrt
from mathutils import Vector
from faces import sections

# Each fringe is a composition of individual locks in the front elevation.
# Crown part, nape length, flare, then (brow X, tip X, tip Y, width).
CUTS = (
    (82, 136, 254, [(-174,-224,-101,40),(-142,-177,6,46),(-85,-155,55,57),
        (-41,-109,16,58),(6,-55,-37,40),(64,9,56,56),(108,111,85,38),(169,190,-92,53)]),
    (12, 104, 150, [(-168,-146,-193,32),(-127,-165,44,47),(-61,-94,94,55),
        (11,-43,113,42),(53,100,63,55),(139,159,19,63),(172,212,-94,29)]),
    (-105, 252, 161, [(-179,-149,-247,43),(-122,-106,42,36),(-66,-43,62,48),
        (9,17,27,51),(86,71,57,50),(133,130,23,49),(180,151,-184,43)]),
    (-78, 690, 267, [(-184,-219,-347,38),(-151,-153,-94,29),(-108,-143,87,48),
        (-48,32,52,53),(41,115,77,68),(120,145,-12,55),(176,191,-408,41)]),
    (33, 174, 318, [(-178,-232,-41,63),(-116,-145,48,44),(-65,-98,-14,44),
        (4,-20,25,38),(54,111,46,51),(106,154,36,38),(167,201,-106,42)]),
    (-161, 178, 271, [(-169,-202,-103,39),(-113,-69,71,54),(-61,19,41,63),
        (14,132,-50,65),(83,176,-19,69),(135,248,39,56),(175,219,-129,32)]),
    (47, 490, 233, [(-175,-214,-359,37),(-138,-128,-48,45),(-77,-120,51,62),
        (-13,-89,101,56),(67,91,125,45),(133,149,30,48),(179,157,-311,37)]),
    (-112, 85, 158, [(-166,-168,-11,27),(-101,-121,83,42),(-53,1,108,41),
        (22,77,62,47),(92,159,75,60),(163,184,-54,35)]),
    (-58, 109, 139, [(-171,-165,-224,24),(-111,-151,18,52),(-62,-90,101,37),
        (-1,62,35,60),(80,147,45,59),(161,148,-99,37)]),
    (151, 168, 214, [(-184,-233,-52,43),(-117,-218,-96,67),(-55,-171,-138,73),
        (33,-84,-43,73),(86,17,63,54),(144,152,54,52),(183,207,-66,35)]),
    (9, 128, 154, [(-172,-174,-182,26),(-126,-137,53,47),(-68,-55,75,39),
        (-7,14,45,40),(56,71,82,46),(121,110,46,42),(172,156,-126,32)]),
    (93, 709, 331, [(-191,-243,-296,53),(-136,-149,-55,43),(-67,-123,41,65),
        (-17,-82,77,63),(49,13,-54,20),(112,149,44,49),(184,204,-383,44)]),
    # A swept high part with an isolated line of fringe across the brow.
    (-82, 151, 202, [(-178,-184,-111,36),(-130,-162,-38,36),(-89,-139,62,45),
        (-52,-86,95,39),(-23,24,-17,24),(34,122,42,52),(84,172,23,52),
        (135,211,-13,36),(175,170,-142,28)]),
    # Bell-shaped layers and long, separated cheek pieces.
    (-36, 825, 291, [(-185,-246,-311,35),(-146,-157,-163,34),(-101,-146,32,42),
        (-66,-122,75,41),(-30,-48,50,24),(4,67,59,41),(79,133,23,61),
        (137,183,-70,38),(184,202,-451,39)]),
)


class Layer:
    def __init__(self):
        self.vertices = []
        self.faces = []
        self.wrap = True

    def add(self, point):
        x,y,z=point
        # Comb the upper lengths over an oval skull. Compress only the
        # excess at the corners, leaving a little air between ridges.
        if self.wrap and y>58:
            rise=min(1,(y-58)/104)
            radius=sqrt((x/218)**2+((y-58)/221)**2+((z-9)/244)**2)
            scale=1-.84*rise*rise*(3-2*rise)*max(0,1-1/radius)
            x,y,z=x*scale,58+(y-58)*scale,9+(z-9)*scale
        self.vertices.append((x*.001,y*.001,z*.001))
        return len(self.vertices)-1

    def bridge(self, a, b):
        n = max(len(a), len(b))
        for i in range(n):
            quad = (a[i % len(a)], a[(i+1) % len(a)], b[(i+1) % len(b)], b[i % len(b)])
            self.faces.append(tuple(dict.fromkeys(quad)))

    def crown(self):
        # Curve the occiput in towards the neck and let the outer locks
        # define the hairline. Keep a continuous surface behind the part.
        row = None
        for y,w,d,z in sections([(273,0,0,20),(260,68,84,18),(224,127,151,16),
                                 (174,166,185,15),(126,189,209,14),(87,196,205,26),
                                 (49,191,173,59),(-15,172,145,80),(-68,139,109,87),
                                 (-102,98,74,88),(-124,52,38,87),(-132,0,0,85)],2):
            nxt = [self.add((w*cos(tau*i/40),y,z+d*sin(tau*i/40))) for i in range(40 if w else 1)]
            if row is None:
                row=nxt
                continue
            self.bridge(row,nxt)
            row = nxt

    def lock(self, guide, across=(1,0,0), detail=True):
        # Interpolate the spine and width together. The asymmetric cross-section
        # carries a narrow ridge down one side and a broad ink plane on the other.
        cross = ((-1,0),(-.94,.38),(-.74,.7),(-.4,.94),(-.08,1),(.24,.93),
                 (.64,.68),(.91,.32),(1,0),(.78,-.52),(.28,-.84),(-.6,-.74))
        if not detail:
            cross=cross[::2]
        points = list(sections(guide,3))
        coords = [Vector(p[:3]) for p in points]
        row = [self.add(coords[0])]
        right = Vector(across)
        for i in range(1,len(points)-1):
            along = (coords[i+1]-coords[i-1]).normalized()
            up = along.cross(right).normalized()
            right = up.cross(along).normalized()
            w,d = points[i][3:]
            nxt = [self.add(coords[i]+right*(x*max(.5,w))+up*(z*max(.5,d))) for x,z in cross]
            self.bridge(row,nxt)
            row = nxt
        self.bridge(row,[self.add(coords[-1])])


def cut(index, mesh):
    part,length,flare,locks = CUTS[index]
    front, back, glint = Layer(), Layer(), Layer()
    front.crown()
    tied = index in (1,8,10)
    short = index in (0,4,5,7,9,12)
    # Lock apexes fan from an off-centre whorl. Lift the leading planes
    # above the hairline and separate their ends into finer points.
    for i,(b,x,y,w) in enumerate(locks):
        n=b/187
        root=part*.49+76*n
        z=-215+91*n*n+5*sin(i*4)
        ridge=-179+56*n*n
        rise=14*sin(i*2.3)+7*cos(i*4+index)-29*n*n
        bend=(b-part)*.13
        tip_z=z+8+max(-y-95,0)*.12
        # Long cheek locks wrap back under the ear. Keep a gap between
        # the face and the ends without making a solid curtain at the sides.
        if abs(b)>155 and y<0:
            x*=.91
            tip_z+=26
            w*=.83
        (glint if i==2 else front).lock([
            (root*.6,224,-3,0,0),(root,239+rise,-95+35*n*n,w*.84,35),
            (.63*b+.37*root+bend,175+rise,ridge,w*1.04,33),
            (b,117+.27*y,z,w*.69,19),(.48*b+.52*x+bend*.42,45+.69*y,z-2,w*.23,7),
            (x,y,tip_z,0,0)])
        if i%2==0 or y<0:
            dx=22 if n<0 else -21
            front.lock([(b,166,ridge+15,0,0),(b+dx,109+.26*y,z-7,13,10),
                        ((b+x)*.5+dx,40+.63*y,z-8,7,5),(x+dx*1.6,y+26,tip_z+1,0,0)],detail=False)
    # Side tufts break up the cheek outline and expose the ear below the part.
    for sign in (-1,1):
        if short:
            k=.28 if index in (7,12) else .62
            for j in range(2):
                front.lock([(115*sign,186,-32,0,0),(165*sign,112-47*j,-71,32,22),
                    ((183+k*22)*sign,62-52*j,-37,21,15),
                    ((188+k*(82-19*j))*sign,24-69*j,46+28*j,0,0)],(0,0,1))
            front.lock([(151*sign,161,-15,0,0),(177*sign,78,-62,35,24),
                        (172*sign,1,-71,22,13),(154*sign,-83,-61,0,0)])
        else:
            # Tapered flyaways pick up a thin contour light.
            reach=length*.54 if length>360 else 144
            front.lock([(145*sign,172,-32,0,0),(198*sign,105,-81,22,17),
                (213*sign,-11,-97,12,10),((238+sign*17)*sign,-reach,-85,0,0)])

    count=8
    for j in range(-count,count+1):
        n=j/count
        angle=n*(1.42 if short else 1.57 if tied else 1.89)
        s,c=sin(angle),cos(angle)
        end=length*(1+.118*cos(j*2.6)-.125*n*n)
        stagger=sin(j*2.14+index*.63)
        if short or tied:
            # A centre point at the nape, stepped up behind the ears.
            end=(length+26)*(1-.43*n*n)+15*stagger+8*cos(4.13*j)
        drift=-79 if index==0 else 52 if index==4 else 16
        # Pull side panels aft as they cross the shoulder.
        trail=length*.53 if length>360 else 0
        def polar(y,r,shift,w,d,follow=0):
            if short:
                # The outside edge sweeps in behind the jaw. Leave the
                # longest spikes at the centre of the nape for the profile.
                u=max(0, min(1,(115-y)/159))
                r=(1-u)*r*.92+u*(r*(1-n*n)+145*n*n)
                d*=.76
            return (s*r+c*shift,y,c*r-s*shift+trail*follow,w,d)
        knots=[polar(241,29,0,0,0),polar(229,108,4*stagger,49,30),
               polar(158,182,9*stagger,54,38),polar(55,212,12*stagger,49,29)]
        if short or tied:
            # Layers turn inward beneath the round of the skull. Vary the
            # radius at the tips to break up the flat shelf in profile.
            r=138 if tied else {7:136,12:150}.get(index,161+.40*(flare-214))
            knots.extend([polar(-25,200,drift*.23,40,26),
                          polar(-end*.58,175+10*stagger,drift*.56,29,20),
                          polar(-end,r+17*stagger,drift+25*stagger,0,0)])
        elif length>360:
            wave=39 if index==11 else -47 if index==13 else 9
            knots.extend([polar(-97,217+10*stagger,wave,48,30,.02),polar(-242,226,-wave,47,29,.42),
                          polar(-end*.79,flare*.94,wave,35,22,.84)])
        else:
            knots.append(polar(-end*.49,197+.28*(flare-190),drift*.46,42,27))
        if not (short or tied):
            knots.append(polar(-end,flare+13*cos(j*3),drift,0,0,1))
        back.lock(knots,(c,0,-s))
        if short:
            # Mid-length feathers arc over the crown and lift clear of the
            # longer nape. Alternate their pitch and leave the ears clear.
            sweep=27+21*stagger+drift*.42
            point={7:222,12:258}.get(index,flare+21)
            back.lock([polar(195,120,0,0,0),polar(122,211,0,42,29),
                       polar(59+18*stagger,238,sweep*.46,34,23),
                       polar(4+26*stagger,229,sweep,18,13),
                       polar(-67+48*stagger,point+17*stagger,sweep*1.52,0,0)],(c,0,-s),False)
        elif not tied and j%2:
            back.lock([polar(214,106,0,0,0),polar(128,196,0,42,30),
                       polar(21,224,18,31,23),polar(-end*.65,flare+28,drift+32,0,0,1)],(c,0,-s),False)

    # Swept and cropped crowns have individually placed leading spikes.
    crests={
        12:[(-182,101),(-212,156),(-139,193),(-152,241),(-33,269),(146,337),
            (184,278),(218,247),(246,186),(224,153),(226,80)],
        0:[(-219,132),(-262,210),(-116,217),(-232,322),(-83,302),(-110,382),
           (59,319),(73,347),(179,269),(230,240),(206,126)],
        4:[(-326,111),(-295,243),(-189,220),(-173,365),(-44,309),(3,406),
           (81,301),(162,380),(187,253),(318,234),(291,113)],
        5:[(-212,136),(-146,215),(-82,263),(48,307),(75,283),(238,288),
           (202,236),(264,229),(221,162),(257,94),(198,51)],
        7:[(-188,98),(-167,192),(-119,201),(-64,248),(13,256),(94,283),
           (128,240),(181,210),(199,168),(213,138),(190,86)]}
    if index in crests:
        front.wrap=False
        for j,(tx,ty) in enumerate(crests[index]):
            u=(j-5)/5
            x=u*156
            y=205-u*u*119
            z=-89+48*cos(j*4)
            # Sweep the points back in depth instead of stacking horizontal
            # teeth above the temple. Keep a taller central arc in profile.
            tx*=.93
            ty+=23-56*u*u+18*sin(2.1*j)
            trail=(86 if index==7 else 133)+71*sin(5*j)
            front.lock([(x*.64,y-65,8,0,0),(x,y,z*.79,43,37),
                (x*.7+tx*.30,y*.5+ty*.5+20,z*.64,32,24),
                (x*.4+tx*.6,y*.23+ty*.77+11,trail*.31,15,11),
                (tx,ty,trail,0,0)])
        # A few finer sections flow out of the main swept mass. Keep
        # the part on the opposite side for the windswept crop.
        side=-1 if index==0 else 1
        for j in range(3):
            h=(0,13,-12)[j]
            f=(.72 if index==7 else 1)*side
            front.lock([(-92*side,169,-60,0,0),(-43*side,244+h,-86+36*j,33,21),
                        (58*f,278+h,-64+77*j,28,19),(139*f,283+h,5+71*j,12,7),
                        ((216-27*j)*f,265+21*j,35+88*j,0,0)],(0,0,1))
    else:
        # The part flows over the high point and down the back of the skull.
        # Vary its height on each side of the parting.
        for sign in (-1,1):
            front.lock([(part*.42,188,-89,0,0),(part*.38+23*sign,245,-48,35,26),
                        (part*.23+41*sign,254+5*sign,53,52,24),
                        (sign*80,214,135,45,28),(sign*116,96,198,0,0)])

    if index==13:
        for sign in (-1,1):
            for j in range(3):
                s=sign
                back.lock([(116*s,190,0,0,0),(191*s,85,4,42,45),
                    ((213+j*14)*s,-74,-18+j*45,36,26),((186+j*26)*s,-231,45+j*35,25,23),
                    ((240+j*42)*s,-362,107+j*47,17,12),((301+j*39)*s,-410+j*22,185+j*54,0,0)])
        front.lock([(-88,215,0,0,0),(-64,278,-20,15,12),(61,287,-54,8,6),
                    (149,224,-118,0,0)])
    for layer,suffix in ((front,"Crown"),(back,"Back"),(glint,"Glint")):
        mesh(f"Hair{index:02d}{suffix}",layer.vertices,layer.faces)


def build(mesh):
    for index in range(len(CUTS)):
        cut(index,mesh)
