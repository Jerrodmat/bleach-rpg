"""Head sculpts in millimetres, converted to the game's local head units.

Each section specifies height, half-width, forward reach and rear reach.
The angular spacing clusters edges at the centre of the face for the bridge,
lip line and tip. Keep the first sections common for interchangeable hair.
"""
from math import cos, sin, pi, exp

CROWN = [
    (227, 0, 0, 0), (214, 69, 86, 94), (183, 124, 151, 160),
    (142, 156, 181, 190), (95, 174, 194, 204), (48, 177, 197, 203),
]
# Keep the temple and ear seats common. The longer jaw turns just below
# the mouth, then cuts back to a small, forward chin plane.
MALE = [
    (15, 174, 195, 194), (-17, 172, 195, 184), (-45, 169, 197, 169),
    (-65, 161, 196, 154), (-83, 151, 194, 136), (-103, 141, 191, 112),
    (-124, 133, 188, 76), (-138, 127, 186, 50), (-152, 114, 184, 21),
    (-174, 88, 180, -30), (-198, 62, 179, -78), (-218, 41, 175, -107),
    (-231, 25, 166, -126), (-235, 12, 155, -138), (-236, 0, 146, -146),
]
# The shorter face carries its volume higher, curving in under the cheek
# and sweeping to a narrow point without a second corner at the jaw hinge.
FEMALE = [
    (15, 170, 195, 192), (-20, 167, 196, 181), (-44, 161, 197, 166),
    (-60, 155, 196, 152), (-74, 147, 194, 139), (-91, 134, 192, 116),
    (-107, 120, 189, 87), (-121, 106, 186, 60), (-140, 86, 182, 15),
    (-161, 64, 176, -41), (-182, 40, 171, -94), (-197, 21, 164, -124),
    (-202, 10, 154, -136), (-203, 0, 144, -144),
]

# Height, projection above the muzzle and half-width at the base.
# A continuous descending bridge ends in a short, steeper underside.
# The tips coincide with a skull section and the projected nose ink.
LONG_BRIDGE = [
    (18, 0, 28), (-7, 2, 25), (-32, 9, 22), (-60, 22, 24),
    (-83, 36, 25), (-88, 29, 24), (-96, 8, 24), (-105, 0, 20),
]
SHORT_BRIDGE = [
    (8, 0, 22), (-19, 1, 19), (-43, 6, 18), (-59, 13, 19),
    (-74, 24, 21), (-78, 19, 21), (-85, 4, 20), (-92, 0, 18),
]


def sections(keys, steps=4):
    for i, (b, c) in enumerate(zip(keys, keys[1:])):
        a, d = keys[max(0, i-1)], keys[min(i+2, len(keys)-1)]
        for j in range(steps):
            t = j/steps
            yield tuple(q + .5*t*(r-p+t*(2*p-5*q+4*r-s+t*(3*q-3*r+s-p)))
                        for p, q, r, s in zip(a, b, c, d))
    yield keys[-1]


def surface(mesh, name, loops):
    vertices, faces, prev = [], [], []
    for loop in loops:
        curr = list(range(len(vertices), len(vertices)+len(loop)))
        vertices.extend((x*.001, y*.001, z*.001) for x, y, z in loop)
        if prev:
            n = max(len(prev), len(curr))
            for i in range(n):
                faces.append(tuple(dict.fromkeys((
                    prev[i % len(prev)], curr[i % len(curr)],
                    curr[(i+1) % len(curr)], prev[(i+1) % len(prev)]))))
        prev = curr
    mesh(name, vertices, faces)


def nose_section(y, female):
    profile = SHORT_BRIDGE if female else LONG_BRIDGE
    for (y0, d0, w0), (y1, d1, w1) in zip(profile, profile[1:]):
        if y1 <= y <= y0:
            t = (y0-y)/(y0-y1)
            return d0+(d1-d0)*t, w0+(w1-w0)*t
    return 0, 1


def face(x, y, female, depth, width):
    def volume(u, v, w, h):
        return exp(-((abs(x)-u)/w)**2-((y-v)/h)**2)
    # The ridge is narrow in elevation even where the profile projects
    # strongly. Give the base a small wing to connect it to the cheek.
    bridge = depth*max(0, 1-abs(x)/width)**1.32
    if female:
        bridge += 2*volume(12, -81, 8, 6)
        cheeks = 12*volume(92, -53, 54, 44) - 3*volume(70, 4, 41, 18)
        brow = 3*volume(73, 32, 56, 18)
        lips = 5*volume(0, -121, 35, 12) - 2*volume(0, -141, 34, 10)
    else:
        bridge += 3*volume(15, -92, 9, 7)
        cheeks = 11*volume(106, -41, 48, 33) - 5*volume(70, 3, 42, 19)
        cheeks -= 6*volume(101, -95, 35, 28)
        brow = 8*volume(66, 28, 54, 16)
        lips = 4*volume(0, -133, 44, 13) - 4*volume(0, -155, 36, 11)
    cheeks += 7*volume(117, 6, 46, 33)
    return cheeks + brow + bridge + lips


def skull(female):
    for y, width, front, back in sections(CROWN + (FEMALE if female else MALE)):
        if width == 0:
            yield [(0, y, -front)]
            continue
        # End in a single fan at each pole. Extra loops in the final
        # millimetre of the chin collapse when Godot snaps face triangles.
        if width < 9:
            continue
        ring = []
        bridge = nose_section(y, female)
        sweep = (.23 if female else .15)*exp(-((y+110)/72)**2)
        for j in range(100):
            a = -j*pi/50
            a -= .58*sin(a)
            x = width*sin(a)
            # The angle of the mandible sits behind the cheek, then sweeps
            # towards the chin. Move the widest point forward lower down.
            z = (back-front)*.5 - (front+back)*.5*(cos(a)+sweep*sin(a)**2)
            if cos(a) > 0:
                z -= face(x, y, female, *bridge)*cos(a)**2
            ring.append((x, y, z))
        yield ring


def pinna():
    # Local to the earring anchor. Fold the outer helix around the ear bowl.
    for radius, depth in [(0, -18), (.63, -12), (.94, -2), (1, 9),
                          (.91, 19), (.75, 22), (.61, 15), (.44, 9), (0, 8)]:
        ring = []
        for j in range(32 if radius else 1):
            a = j*pi/16
            x = 31*radius*cos(a)*(1+.16*sin(a))
            y = 51*radius*sin(a)
            ring.append((x, y, -depth))
        yield ring


def build(mesh):
    surface(mesh, "MaleHead", skull(False))
    surface(mesh, "FemaleHead", skull(True))
    surface(mesh, "Ear", pinna())
