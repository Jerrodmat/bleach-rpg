"""Original Frost Sweep sculpt: a deliberate off-centre fan of large flowing
hero locks. Preserve saved Hair05 style (short nape, left part/right sweep),
not the old procedural spikes. Asset solely authored guide geometry, no donor.
Run blender -b -t 2 --python hair_frost_v7.py -- <repo> <target.glb>.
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
# Sculpt in exact local head millimetres (game +Y up, -Z face). Side part
# is -161 from Hair05.CUTS; crown fan sweeps toward +X. Broad outer ridge
# and flatter back avoid tube-like pointed sticks and fragile flat wedges.
major=((-1,0),(-.94,.18),(-.76,.50),(-.45,.83),(-.10,1),(.22,.94),(.52,.67),(.79,.35),(.95,.10),(1,0),(.77,-.35),(.30,-.57),(-.28,-.61),(-.77,-.41),(-.94,-.15))
fine=((-1,0),(-.80,.27),(-.32,.74),(.23,.83),(.71,.39),(1,0),(.64,-.49),(-.02,-.63),(-.66,-.46))
class Layer(hair.Layer):
    def __init__(self):super().__init__();self.uv=[];self.guides=0
    def add(self,p):self.uv.append((.5,0));return super().add(p)
    def add_uv(self,p,uv):idx=self.add(p);self.uv[idx]=uv;return idx
    def lock(self,guide,across=(1,0,0),detail=True,wrap=True):
        self.guides+=1;self.wrap=wrap
        pts=list(sections(guide,5 if detail else 4));coords=[Vector(p[:3])for p in pts]
        ar=[0.]
        for i in range(1,len(coords)):ar.append(ar[-1]+(coords[i]-coords[i-1]).length)
        ar=[x/ar[-1] for x in ar];right=Vector(across)
        row=[self.add_uv(coords[0],(.5,0.))]
        for i in range(1,len(pts)-1):
            along=(coords[i+1]-coords[i-1]).normalized();up=along.cross(right).normalized();right=up.cross(along).normalized()
            w,d=pts[i][3:];cross=major if detail else fine;t=ar[i]
            ring=[self.add_uv(coords[i]+right*(x*max(.5,w))+up*(z*max(.5,d)),((x+1)*.5,t)) for x,z in cross]
            self.bridge(row,ring);row=ring
        self.bridge(row,[self.add_uv(coords[-1],(.5,1.))])
front,back,glint=Layer(),Layer(),Layer();front.crown()
# Six principal irregular fringe plates form a high part with a sweeping
# face accent. Every mass gains a gradual curved end and rounded closed root.
# Do not cover both eyes: three swept brow locks stay around y>0; one locks
# across the outside brow and side face, leaving the central pupil readable.
front_guides=[
 [(-110,218,-12,0,0),(-145,201,-86,39,30),(-177,129,-130,39,27),(-182,44,-141,25,17),(-176,-46,-130,11,8),(-163,-115,-115,0,0)],
 [(-115,240,-35,0,0),(-119,231,-105,44,29),(-134,171,-171,48,31),(-142,111,-206,33,19),(-137,47,-201,15,10),(-116,14,-187,0,0)],
 [(-113,246,-27,0,0),(-82,242,-98,51,32),(-57,190,-173,66,37),(-17,120,-223,51,25),(24,65,-233,29,16),(78,20,-213,0,0)],
 [(-62,246,6,0,0),(-26,250,-81,53,38),(42,212,-143,64,37),(109,143,-201,52,28),(163,66,-196,33,17),(233,20,-145,0,0)],
 [(-24,242,48,0,0),(21,248,-16,47,36),(106,207,-76,54,32),(171,132,-137,47,26),(196,49,-131,23,13),(218,-61,-96,0,0)],
 [(60,223,41,0,0),(132,206,-14,42,35),(183,141,-62,42,28),(197,64,-91,24,18),(207,-18,-88,13,10),(184,-125,-53,0,0)],
]
for i,g in enumerate(front_guides):
    (glint if i==3 else front).lock(g,(1,0,0))
# Recessed under-fringe tapered off the eye/ear contour. More spacing
# between the thin minor pieces, not a row of many sawteeth.
side_guides=[
 [(-131,168,-40,0,0),(-184,118,-52,28,19),(-198,44,-69,24,14),(-181,-25,-69,15,9),(-156,-98,-58,0,0)],
 [(-149,171,14,0,0),(-202,108,15,25,19),(-206,33,2,23,15),(-190,-34,15,13,10),(-174,-70,70,0,0)],
 [(138,182,14,0,0),(190,124,-31,35,25),(215,52,-31,30,18),(210,-18,-8,15,10),(195,-81,41,0,0)],
 [(167,157,43,0,0),(211,105,35,29,22),(229,45,38,21,15),(227,1,55,12,9),(249,-42,84,0,0)],
]
for g in side_guides:front.lock(g,(0,0,1))
# Distinct crown crest: one large high swept fan, then two offset lower
# companions, flowing rearward in depth rather than thin roof-like spikes.
# Lock width tangent points upward/down at the crest to compose a rounded
# copperplate silhouette; their tips avoid the old flat horizontal shelf.
crests=[
 [(-134,200,13,0,0),(-103,269,-12,42,38),(-25,320,-5,53,42),(66,331,30,48,29),(170,297,91,26,17),(240,255,151,0,0)],
 [(-106,214,48,0,0),(-47,278,63,48,38),(45,308,95,55,39),(133,293,122,44,29),(224,257,156,24,16),(284,205,206,0,0)],
 [(-79,203,79,0,0),(-8,252,132,43,37),(84,269,167,48,34),(175,244,188,40,25),(240,203,219,24,16),(283,144,239,0,0)],
 [(-160,184,12,0,0),(-172,240,43,33,30),(-132,275,91,39,30),(-65,271,131,32,22),(-2,251,186,16,12),(72,203,241,0,0)],
 [(44,212,41,0,0),(103,260,73,40,31),(168,266,108,38,29),(216,225,150,26,20),(251,179,185,15,10),(278,125,207,0,0)],
]
for i,g in enumerate(crests):front.lock(g,(0,0,1),True,False)
# A few slender contour lock ends connect the main fan without making
# every protrusion the same thickness/spacing.
for g in [
 [(-61,280,60,0,0),(2,328,94,15,13),(77,340,124,14,10),(163,317,166,10,7),(239,293,203,0,0)],
 [(80,302,8,0,0),(141,324,43,19,13),(210,311,79,16,9),(272,288,116,8,6),(312,238,136,0,0)],
 [(-120,243,53,0,0),(-117,284,89,13,10),(-80,306,135,12,9),(-14,299,171,7,5),(42,277,214,0,0)],
]:front.lock(g,(0,0,1),False,False)
# Curved broad lower layers follow the original short nape shape, but with
# uneven groups rather than a procedural 17x duplicated serrated shelf.
# Original Frost Sweep length=178, flare=271, short style backs sweep 16.
for j,angle in enumerate((-1.49,-1.20,-.94,-.65,-.32,0,.30,.58,.87,1.15,1.43)):
    s,c=sin(angle),cos(angle);sway=sin(j*2.29)*12
    # stagger length instead of symmetrical. Hair remains above shoulders.
    end=180+30*cos(j*.78)-47*abs(s)+10*sway/12
    def polar(y,r,shift,w,d):return (s*r+c*shift,y,c*r-s*shift,w,d)
    g=[polar(239,28,0,0,0),polar(218,119,sway,44,34),polar(139,200,sway*.4,52,33),polar(56,219,14+sway,48,28),polar(-25,214,27+sway,37,23),polar(-end*.61,172+14*sin(j),36+sway,23,15),polar(-end,153+23*cos(j*1.4),52+sway,0,0)]
    back.lock(g,(c,0,-s))
    if j in (1,3,5,6,8,9):
      # outer feather layers, shorter alternating tapered contour points
      tip=96+32*cos(j*1.65)
      back.lock([polar(188,128,0,0,0),polar(132,201,12,38,24),polar(58,233,27+sway,35,24),polar(-8,247,48+sway,25,16),polar(-tip,222,60+sway,0,0)],(c,0,-s),True)

stats={};all_mesh={}
for suffix,layer in (("Crown",front),("Back",back),("Glint",glint)):
    name="Hair05"+suffix;v=layer.vertices;f=layer.faces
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
# Joint-space no skeleton/material/animation: native game owns all binding.
bpy.ops.export_scene.gltf(filepath=str(target),export_format='GLB',export_yup=True,export_materials='NONE',export_animations=False,export_apply=True,export_vertex_color='ACTIVE',export_skins=False)
(target.parent/(target.stem+'-stats.json')).write_text(json.dumps(stats,indent=2))
(target.parent/(target.stem+'-geometry.json')).write_text(json.dumps(all_mesh,separators=(',',':')))
print('FROST SWEEP ORIGINAL',len(stats),'layers',sum(a['triangles']for a in stats.values()),'triangles')
