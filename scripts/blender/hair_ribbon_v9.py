"""Original Ribbon Tail hero guide sculpt for saved Hair08. Atomic catalog:
3 joint-space cap/nape/glint + 5 closed tie-local tapered tail meshes.
All existing native knot, band, bow/tail parents/rotations remain unchanged.
No donor assets. Run Blender with -- <repo> <target.glb>.
"""
from pathlib import Path
import sys,math,bpy,bmesh,json
from mathutils import Vector
args=sys.argv[sys.argv.index('--')+1:];repo=Path(args[0]).resolve();target=Path(args[1]).resolve()
sys.dont_write_bytecode=True;sys.path.insert(0,str(repo/'scripts/blender'))
import hair,rig
from faces import sections
from math import sin,cos,pi
bpy.ops.wm.read_factory_settings(use_empty=True)
# Broad curved ink plane, soft raised side ridge, compact underside.
major=((-1,0),(-.92,.17),(-.72,.44),(-.42,.80),(-.08,1),(.23,.93),(.54,.64),(.80,.34),(.95,.10),(1,0),(.78,-.31),(.32,-.55),(-.26,-.60),(-.75,-.42),(-.94,-.15))
fine=((-1,0),(-.81,.28),(-.34,.75),(.24,.81),(.73,.35),(1,0),(.66,-.43),(-.01,-.60),(-.66,-.44))
class RibbonLayer(hair.Layer):
    def __init__(self):super().__init__();self.uv=[];self.guides=0
    def add(self,p):self.uv.append((.5,0.));return super().add(p)
    def add_uv(self,p,uv):idx=self.add(p);self.uv[idx]=uv;return idx
    def lock(self,guide,across=(1,0,0),detail=True,wrap=True):
        self.guides+=1;self.wrap=wrap
        pts=list(sections(guide,4 if detail else 3));coords=[Vector(p[:3])for p in pts]
        lengths=[0.]
        for i in range(1,len(coords)):lengths.append(lengths[-1]+(coords[i]-coords[i-1]).length)
        arc=[s/lengths[-1] for s in lengths];right=Vector(across);row=[self.add_uv(coords[0],(.5,0.))]
        for i in range(1,len(pts)-1):
            along=(coords[i+1]-coords[i-1]).normalized();up=along.cross(right).normalized();right=up.cross(along).normalized()
            w,d=pts[i][3:];cross=major if detail else fine
            ring=[self.add_uv(coords[i]+right*(x*max(.5,w))+up*(z*max(.5,d)),((x+1)*.5,arc[i]))for x,z in cross]
            self.bridge(row,ring);row=ring
        self.bridge(row,[self.add_uv(coords[-1],(.5,1.))])
front,back,glint=RibbonLayer(),RibbonLayer(),RibbonLayer();front.crown()
# Signature off-centre -58 part and swept brow, separate asymmetrical long
# cheek accent original style08 left tip=(-165,-224); far cheek short.
# The crown reads tied-back and not a generic bowl. Both eyes remain visible.
fringe=[
 [(-77,225,4,0,0),(-108,224,-86,42,33),(-141,160,-137,41,27),(-174,74,-153,28,13),(-184,-62,-151,18,8),(-165,-224,-116,0,0)],
 [(-68,231,-15,0,0),(-82,235,-87,50,32),(-103,183,-172,51,30),(-126,111,-210,35,21),(-146,47,-204,17,11),(-151,18,-186,0,0)],
 [(-47,239,7,0,0),(-29,238,-94,48,23),(-26,190,-176,47,25),(-40,137,-214,33,16),(-64,91,-214,15,8),(-102,63,-207,0,0)],
 [(-14,243,19,0,0),(19,241,-67,50,24),(53,190,-155,56,26),(83,120,-204,42,17),(123,67,-211,19,10),(145,31,-188,0,0)],
 [(35,242,51,0,0),(77,223,-18,45,32),(120,171,-103,54,33),(145,107,-157,35,22),(154,68,-165,19,12),(147,45,-146,0,0)],
 [(95,219,63,0,0),(144,185,6,45,29),(176,132,-84,38,26),(183,57,-122,26,18),(173,-32,-114,15,9),(148,-99,-85,0,0)],
]
for j,g in enumerate(fringe):
    # Drawn broad bangs rather than thick overlapping helmets. Keep roots
    # full enough to cover the scalp, thin the visible lower ridge.
    g=[(x,y,z,w,d*(.83 if k<3 else .65))for k,(x,y,z,w,d) in enumerate(g)]
    (glint if j==3 else front).lock(g)
# Two finer asymmetric face-framing ends, kept meaningful at portrait scale.
front.lock([(-139,178,-48,0,0),(-180,114,-96,25,17),(-199,42,-115,22,13),(-184,-60,-102,17,11),(-151,-156,-80,0,0)],(1,0,0),False)
front.lock([(143,173,-21,0,0),(187,107,-41,27,20),(204,41,-61,20,13),(189,-39,-43,13,8),(174,-74,-5,0,0)],(0,0,1),True)
# Pulled-back drawn tracks converge at the real knot centre (0,227,167),
# buried under the existing unchanged gathered root and torus band. Curved
# broad ribbons are visible from profile and rear before the tail begins.
for side in (-1,1):
 for j in range(3):
  # Different trajectories from side temple to high back, no parallel row
  # of outward feathers. Endpoint remains within original gathered knot.
  x=(154-12*j)*side;y=116+34*j;z=-84+38*j
  g=[(x*.9,y+25,z,0,0),(x,y+10,z+35,35,21),((178-9*j)*side,160+25*j,57+17*j,38,24),((137-10*j)*side,200+13*j,125+10*j,31,20),((62-10*j)*side,229+3*j,160+3*j,21,15),((12+7*j)*side,230,166,0,0)]
  front.lock([(x,y,z,w*.84,d*.55)for x,y,z,w,d in g],(0,0,1))
# Gathered short nape: differentiated broad tapered ends curve inward,
# retaining original tied no long curtain shoulder clearance.
for j,a in enumerate((-1.48,-1.12,-.78,-.40,0,.37,.73,1.08,1.44)):
 s,c=sin(a),cos(a);wiggle=sin(j*2.4)*10;end=106+20*cos(j*.83)-33*abs(s)
 def polar(y,r,dx,w,d):return(s*r+c*dx,y,c*r-s*dx,w,d)
 back.lock([polar(233,30,0,0,0),polar(211,116,wiggle,40,24),polar(128,188,wiggle*.4,47,26),polar(50,207,8,42,20),polar(-22,183,15+wiggle,30,16),polar(-end*.6,153,18+wiggle,20,9),polar(-end,139+12*cos(j*2.1),22+wiggle,0,0)],(c,0,-s))
# Actual high-tail five separate tie-local geometry owners. Root and terminal
# positions, lengths, depth offsets, i*14 transforms retained across all.
# Build a curated S-shaped wide flowing asymmetric ribbon on each owner.
# Bind nothing new: native existing parent and delayed angle own every lock.
tails=[]
for i in range(-2,3):
 offset={-2:.142,-1:-.053,0:0,1:.067,2:.106}[i];length=(.129+.595*(1-.056*i*i))*1000.;o=offset*1000
 # Exactly old source root and tip. The established primary lengths and
 # depth offsets are unchanged, interior wave amplitude staggered.
 drift={-2:-39,-1:-25,0:7,1:32,2:45}[i];wave={-2:26,-1:-23,0:10,1:-17,2:22}[i]
 g=[(0,73,23,0,0),(0,21,80,63,63),(-drift*.46,-99,158,65 if i==0 else 59,44),
    (drift*.78,-length*.43,185+o*.30+wave,63 if i==0 else 52,35),
    (-drift*.37+35,-length*.70,224+o*.73-wave,41 if i==0 else 35,25),
    (42+drift*.25,-length*.88,263+o*.91,17,10),(58,-length,290+o,0,0)]
 layer=RibbonLayer();layer.lock(g,(1,0,0),True,False);tails.append(layer)

stats={};all_mesh={}
for suffix,layer in [("Crown",front),("Back",back),("Glint",glint)]+[("Tail"+str(i),l)for i,l in enumerate(tails)]:
    name="Hair08"+suffix;v=layer.vertices;f=layer.faces
    data=bpy.data.meshes.new(name);data.from_pydata([(x,-z,y)for x,y,z in v],[],f)
    if data.validate():raise ValueError("Invalid mesh "+name)
    bm=bmesh.new();bm.from_mesh(data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(data);bm.free()
    for face in data.polygons:face.use_smooth=True
    uv=data.uv_layers.new(name='StrandArc')
    for loop in data.loops:
        x,t=layer.uv[loop.vertex_index];uv.data[loop.index].uv=(x,1-t)
    col=data.color_attributes.new(name='Deform',type='FLOAT_COLOR',domain='POINT');data.color_attributes.active_color=col
    for vertex in data.vertices:
        if suffix=="Back":a=1-rig.ramp(-vertex.co.z,-.165,.10);c=rig.ramp(-vertex.co.z,.10,.50)
        else:a,c=1.,0.
        col.data[vertex.index].color=(a,1-a-c,c,1.)
    data.update();obj=bpy.data.objects.new(name,data);bpy.context.scene.collection.objects.link(obj);data.calc_loop_triangles()
    stats[name]={'vertices':len(v),'triangles':len(data.loop_triangles),'guides':layer.guides}
    all_mesh[name]={'vertices':v,'faces':[tuple(t.vertices)for t in data.loop_triangles],'uv':layer.uv}
bpy.ops.export_scene.gltf(filepath=str(target),export_format='GLB',export_yup=True,export_materials='NONE',export_animations=False,export_apply=True,export_vertex_color='ACTIVE',export_skins=False)
(target.parent/(target.stem+'-stats.json')).write_text(json.dumps(stats,indent=2))
(target.parent/(target.stem+'-geometry.json')).write_text(json.dumps(all_mesh,separators=(',',':')))
print('RIBBON TAIL ORIGINAL',len(stats),'layers',sum(a['triangles']for a in stats.values()),'triangles')
