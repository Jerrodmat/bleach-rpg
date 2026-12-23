"""Original Wild Crest (Hair04) source sculpt, design review only.
Large upward flame-shaped points, distinct from Frost Sweep horizontal fan.
No donor geometry, preserve original local skull/short nape anchors.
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
# Higher asymmetric ridge and broad flattened light plane, pointed tips.
# Different from Frost's rounder side-swept crest; not faceted shards.
major=((-1,0),(-.92,.16),(-.72,.37),(-.43,.66),(-.16,.90),(.08,1),(.32,.79),(.60,.46),(.83,.21),(1,0),(.76,-.33),(.30,-.53),(-.28,-.56),(-.73,-.40),(-.94,-.16))
fine=((-1,0),(-.78,.24),(-.35,.69),(.17,.91),(.70,.40),(1,0),(.65,-.44),(0,-.60),(-.68,-.46))
class CrestLayer(hair.Layer):
    def __init__(self):super().__init__();self.uv=[];self.guides=0
    def add(self,p):self.uv.append((.5,0.));return super().add(p)
    def add_uv(self,p,uv):i=self.add(p);self.uv[i]=uv;return i
    def lock(self,guide,across=(1,0,0),detail=True,wrap=True):
        self.guides+=1;self.wrap=wrap
        pts=list(sections(guide,4 if detail else 3));coords=[Vector(p[:3])for p in pts];ar=[0.]
        for i in range(1,len(coords)):ar.append(ar[-1]+(coords[i]-coords[i-1]).length)
        ar=[x/ar[-1]for x in ar];right=Vector(across);row=[self.add_uv(coords[0],(.5,0.))]
        for i in range(1,len(pts)-1):
            along=(coords[i+1]-coords[i-1]).normalized();up=along.cross(right).normalized();right=up.cross(along).normalized();w,d=pts[i][3:]
            ring=[self.add_uv(coords[i]+right*(x*max(.5,w))+up*(z*max(.5,d)),((x+1)*.5,ar[i]))for x,z in (major if detail else fine)]
            self.bridge(row,ring);row=ring
        self.bridge(row,[self.add_uv(coords[-1],(.5,1.))])
front,back,glint=CrestLayer(),CrestLayer(),CrestLayer();front.crown()
# Signature short wild frontal pieces from high +33 part; no large side
# obstruction, medium cheek accent and separated pointed fringe.
for j,g in enumerate([
 [(-82,218,-3,0,0),(-125,232,-65,46,32),(-176,158,-116,52,33),(-211,81,-140,35,20),(-228,4,-122,14,8),(-232,-41,-94,0,0)],
 [(-64,244,-8,0,0),(-86,244,-98,51,31),(-119,179,-169,43,28),(-134,111,-215,30,17),(-142,69,-205,13,8),(-145,48,-192,0,0)],
 [(-21,252,-7,0,0),(-29,249,-95,43,30),(-53,193,-171,49,28),(-76,106,-213,33,17),(-93,21,-204,15,9),(-98,-14,-190,0,0)],
 [(18,256,4,0,0),(14,251,-78,49,30),(4,200,-157,45,30),(-8,127,-213,33,19),(-20,55,-215,15,8),(-20,25,-201,0,0)],
 [(49,250,13,0,0),(70,246,-87,45,29),(82,185,-160,52,30),(102,118,-202,38,20),(110,68,-194,17,9),(111,46,-176,0,0)],
 [(83,239,23,0,0),(112,232,-55,45,27),(138,178,-119,43,26),(152,105,-164,29,17),(155,53,-151,13,8),(154,36,-127,0,0)],
 [(125,219,34,0,0),(167,192,-14,40,29),(184,114,-85,39,25),(200,39,-110,25,16),(213,-44,-107,14,8),(201,-106,-66,0,0)]
]):
 if j in (2,3,4):continue # main forehead-to-crest flames are continuous below
 # Taper visible forehead ends: keep their roots filled but flatten the
 # broad ink plane and let each one finish as an oblique drawn point.
 g=[(x,y,z,w*(1 if k<3 else .88),d*(.82 if k<3 else .72))for k,(x,y,z,w,d) in enumerate(g)]
 (glint if j==3 else front).lock(g)
# Distinct upright flame crown. Central weighted hero point reaches old tall
# .40m local crown; lean left, right, forward/back in distinct depth planes.
# No repeated horizontal roof or uniform sawtooth fringe. Five primary
# crisp tips, two supporting raised coils, and two small side breaks.
crests=[
 [(-39,192,-84,0,0),(-49,268,-100,49,35),(-71,327,-70,61,38),(-98,366,-16,44,27),(-96,402,47,24,13),(-80,425,112,0,0)],
 [(12,193,-88,0,0),(21,274,-99,51,36),(40,342,-52,63,42),(62,383,12,47,27),(60,425,85,24,15),(36,443,151,0,0)],
 [(82,197,-55,0,0),(108,265,-67,49,34),(133,319,-18,56,38),(151,355,33,38,27),(167,383,93,18,13),(154,408,136,0,0)],
 [(-122,180,28,0,0),(-160,238,24,44,33),(-203,278,41,50,35),(-238,299,72,32,23),(-267,322,103,17,10),(-292,348,153,0,0)],
 [(143,181,18,0,0),(186,225,12,42,34),(234,265,37,55,35),(263,282,73,36,22),(289,302,97,17,12),(314,319,153,0,0)],
 [(-94,188,78,0,0),(-116,242,101,49,36),(-127,296,125,47,33),(-123,331,155,32,24),(-112,354,193,15,10),(-88,364,226,0,0)],
 [(88,184,88,0,0),(117,235,125,43,34),(129,284,153,49,36),(126,316,184,31,21),(112,338,223,15,11),(106,346,264,0,0)]
]
# Three long primary flame shapes deliberately traverse the forehead
# into the high crest as *one* surface, eliminating a horizontal cap seam
# and the appearance of a separate crown ornament. The underside/scalp
# remains continuous behind these individually swept broad blades.
primary=[
 [(-98,-14,-190,0,0),(-93,24,-204,13,8),(-76,106,-213,29,15),(-53,183,-169,43,24),(-49,239,-103,51,30),(-71,310,-74,43,29),(-98,366,-16,27,17),(-96,402,47,12,7),(-80,425,112,0,0)],
 [(-20,25,-201,0,0),(-20,55,-215,13,8),(-8,127,-213,29,16),(5,197,-157,43,25),(21,249,-99,53,34),(40,326,-56,46,28),(62,383,12,29,17),(60,425,85,13,8),(36,443,151,0,0)],
 [(111,46,-176,0,0),(110,69,-194,16,8),(102,118,-202,31,18),(91,185,-160,47,25),(108,242,-67,50,30),(133,302,-18,43,28),(151,355,33,26,17),(167,383,93,12,8),(154,408,136,0,0)]
]
for j,g in enumerate(primary):(glint if j==1 else front).lock(g,(1,0,0),True,False)
for j,g in enumerate(crests):
 if j<3:continue
 # Root the solid part below the scalp's top: a crest emerges from
 # continuous hair, not an attached petal. Width tapers continuously into
 # a distinct spear-flame rather than sitting broad at the outer point.
 adjusted=[]
 for k,(x,y,z,w,d) in enumerate(g):
  if k==1:y-=30;w*=1.04
  elif k==2:y-=17;w*=.82;d*=.85
  elif k==3:w*=.66;d*=.68
  elif k==4:w*=.55;d*=.62
  adjusted.append((x,y,z,w,d))
 front.lock(adjusted,(1,0,0),True,False)
# Short side flare breaks, individually placed and tied into primary silhouette.
for j,g in enumerate([
 [(-137,188,-21,0,0),(-199,209,9,31,25),(-245,204,45,29,20),(-274,190,72,15,10),(-313,171,105,0,0)],
 [(151,184,-18,0,0),(214,212,13,31,23),(255,205,54,32,20),(291,183,86,17,11),(321,156,118,0,0)],
 [(-50,318,-17,0,0),(-36,371,12,16,10),(-13,406,33,14,8),(3,434,62,8,6),(21,452,96,0,0)],
]):front.lock(g,(0,0,1) if j<2 else (1,0,0),False,False)
# Wild short animated rear. Curved thick roots below flame tips, stepped
# outward shorter feathers, narrower tapered terminal contour on nape.
for j,a in enumerate((-1.47,-1.15,-.88,-.57,-.28,0,.30,.59,.90,1.18,1.46)):
 s,c=sin(a),cos(a);wig=9*sin(j*2.17);end=188+20*cos(j*.83)-45*abs(s)
 def polar(y,r,dx,w,d):return(s*r+c*dx,y,c*r-s*dx,w,d)
 back.lock([polar(236,30,0,0,0),polar(217,116,wig,42,32),polar(142,199,10+wig,50,33),polar(51,221,21+wig,47,27),polar(-22,207,28+wig,34,22),polar(-end*.57,177,39+wig,24,15),polar(-end,159+15*cos(j*1.4),48+wig,0,0)],(c,0,-s))
 if j in (1,4,7,9):
  # Recessed side feathers draw continuously down/back into nape.
  # Avoid small upward plugged tubes in the rear silhouette.
  back.lock([polar(168,150,0,0,0),polar(128,197,8,33,22),polar(58,230,20+wig,28,18),polar(-9,242,39+wig,17,10),polar(-63+15*cos(j),260,54+wig,0,0)],(c,0,-s),True,False)

stats={};all_mesh={}
for suffix,layer in [("Crown",front),("Back",back),("Glint",glint)]:
 name="Hair04"+suffix;v=layer.vertices;f=layer.faces;data=bpy.data.meshes.new(name);data.from_pydata([(x,-z,y)for x,y,z in v],[],f)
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
 stats[name]={'vertices':len(v),'triangles':len(data.loop_triangles),'guides':layer.guides};all_mesh[name]={'vertices':v,'faces':[tuple(t.vertices)for t in data.loop_triangles],'uv':layer.uv}
bpy.ops.export_scene.gltf(filepath=str(target),export_format='GLB',export_yup=True,export_materials='NONE',export_animations=False,export_apply=True,export_vertex_color='ACTIVE',export_skins=False)
(target.parent/(target.stem+'-stats.json')).write_text(json.dumps(stats,indent=2));(target.parent/(target.stem+'-geometry.json')).write_text(json.dumps(all_mesh,separators=(',',':')))
print('WILD CREST original study',len(stats),'layers',sum(a['triangles']for a in stats.values()),'triangles')
