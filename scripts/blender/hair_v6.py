"""Original hair-only study. No network assets. Existing atelier CUTS are authoritative.
Run blender -b -t 2 --python scripts/blender/hair_v6.py -- <repo> <target.glb> [dawn]
Exact guides remain in hair.py. New bounded smoother cross-sections and arc UV only.
"""
import bpy,bmesh,sys,math,json
from pathlib import Path
from mathutils import Vector
args=sys.argv[sys.argv.index('--')+1:]
repo=Path(args[0]).resolve();target=Path(args[1]).resolve()
sys.dont_write_bytecode=True;sys.path.insert(0,str(repo/'scripts/blender'))
import hair,rig
from faces import sections
from math import sin,cos,pi
bpy.ops.wm.read_factory_settings(use_empty=True)
base=hair.Layer
# Broad elliptical ridge with continuous asymmetric gradient; shallow back
# avoids the bulky cylinder/plastic effect, while retaining a pointed contour.
major=((-1,0),(-.90,.15),(-.67,.40),(-.33,.72),(.04,1),(.32,.74),(.61,.39),(.84,.15),(1,0),(.76,-.43),(.30,-.60),(-.27,-.61),(-.66,-.48),(-.89,-.24))
fine=((-1,0),(-.72,.44),(-.12,.86),(.60,.48),(1,0),(.58,-.48),(-.1,-.65),(-.72,-.42))
layer_instances=[];style=0;stats={};all_meshes={}
class HeroLayer(base):
    def __init__(self):
        super().__init__();self.uv=[];self.counter=0;self.index=len(layer_instances);layer_instances.append(self)
    def add(self,point):
        self.uv.append((.5,0.));return super().add(point)
    def add_uv(self,point,uv):
        k=self.add(point);self.uv[k]=uv;return k
    def lock(self,guide,across=(1,0,0),detail=True):
        serial=self.counter;self.counter+=1
        # Preserve exact centre-line knots/endpoints and the original scalp wrap.
        # Wider layered masses at the roots, narrower taper below the cheek.
        # Depth flattened to avoid extruded tubes; varied by deterministic guide index.
        isback=self.index%3==1
        long=style in (3,6,11,13)
        cross=major if detail else fine
        steps=4 if detail else 3
        points=list(sections(guide,steps));coords=[Vector(p[:3]) for p in points]
        span=[0.]
        for i in range(1,len(coords)):span.append(span[-1]+(coords[i]-coords[i-1]).length)
        arc=[s/span[-1] for s in span]
        variation=1.00+.04*sin(serial*2.399+style*.38)
        # Root and tip remain exact. Individual cheek pieces are finer, with
        # a long taper rather than a thick, sculpted point near the mouth.
        cheek=not isback and max(abs(guide[-1][0]),abs(guide[0][0]))>145 and guide[-1][1]<-90
        row=[self.add_uv(coords[0],(.5,0.))];right=Vector(across)
        for i in range(1,len(points)-1):
            along=(coords[i+1]-coords[i-1]).normalized()
            up=along.cross(right).normalized();right=up.cross(along).normalized()
            w,d=points[i][3:];t=arc[i]
            # Existing scalp and broad primary masses remain filled. Thin the
            # tips more gently, keeping long panel coverage around the shoulders.
            wscale=variation*(1.03 if cheek else (1.055 if isback else 1.10))
            # Cover the scalp/root seams; flow into a narrower asymmetric
            # tip. The original ends and upper skull mass remain unchanged.
            tip=rig.ramp(t,.43,.88)
            if cheek:wscale*=1-.19*tip
            elif not isback:wscale*=1-.14*tip
            if isback and long:wscale*=1+.035*sin(pi*t)
            dscale=(.88 if cheek else .83 if isback else .95) * (1-.15*rig.ramp(t,.40,.92))
            p=coords[i].copy()
            if style==13:
                # Dawn: slight S-curve (zero at original endpoints) makes
                # adjacent cheek lengths read as separate flowing ribbons.
                # No added geometry or added owners. Root/terminal fit unchanged.
                ease=sin(pi*t)**2;sign=1 if guide[-1][0]>0 else -1
                if cheek:
                    phase=serial*1.6
                    # Long side-locks sweep in towards the cheek, then turn
                    # out into a true tapered ribbon below the jaw. Do not
                    # move the established terminal silhouette.
                    p.x+=sign*((25+6*sin(phase))*ease-18*sin(2*pi*t)*ease)
                    p.z-=11*sin(2*pi*t)*ease
                    if detail:
                        wscale*=1+.24*rig.ramp(t,.28,.60)*(1-rig.ramp(t,.88,1.))
                        dscale*=.83
                elif not isback and detail and len(guide)==6:
                    # Deliberately comb major fringe toward their own side of
                    # the off-centre whorl; the narrow secondary pieces retain
                    # their old guide trajectories under the broad surface.
                    dx=(18+11*cos(serial*1.618))*sign*ease
                    p.x+=dx
                    p.z-=7*ease
                elif isback and long:
                    p.x+=16*sin(serial*2.399)*ease
                    p.z+=20*sin(serial*1.618+2*pi*t)*ease

            ring=[]
            for x,z in cross:
                ring.append(self.add_uv(p+right*(x*max(.5,w*wscale))+up*(z*max(.5,d*dscale)),((x+1)*.5,t)))
            self.bridge(row,ring);row=ring
        self.bridge(row,[self.add_uv(coords[-1],(.5,1.))])

def mesh(name,vertices,faces):
    l=next(a for a in layer_instances if a.vertices is vertices)
    data=bpy.data.meshes.new(name);data.from_pydata([(x,-z,y) for x,y,z in vertices],[],faces)
    if data.validate():raise ValueError('Invalid output topology '+name)
    bm=bmesh.new();bm.from_mesh(data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(data);bm.free()
    for f in data.polygons:f.use_smooth=True
    uv=data.uv_layers.new(name='StrandArc')
    for loop in data.loops:uv.data[loop.index].uv=(l.uv[loop.vertex_index][0],1-l.uv[loop.vertex_index][1])
    color=data.color_attributes.new(name='Deform',type='FLOAT_COLOR',domain='POINT')
    data.color_attributes.active_color=color
    for v in data.vertices:
        if name.endswith('Back'):
            a=1-rig.ramp(-v.co.z,-.165,.10);c=rig.ramp(-v.co.z,.10,.50)
        else:a,c=1.,0.
        color.data[v.index].color=(a,1-a-c,c,1.)
    data.update();obj=bpy.data.objects.new(name,data);bpy.context.scene.collection.objects.link(obj)
    data.calc_loop_triangles()
    stats[name]={'vertices':len(data.vertices),'triangles':len(data.loop_triangles),'guides':l.counter,'arc_minmax':[min(u[1] for u in l.uv),max(u[1] for u in l.uv)]}
    all_meshes[name]={'vertices':vertices,'faces':[tuple(t.vertices) for t in data.loop_triangles],'uv':l.uv}

hair.Layer=HeroLayer
for style in ([13] if len(args)>2 and args[2]=='dawn' else range(len(hair.CUTS))):
    layer_instances.clear();hair.cut(style,mesh)
target.parent.mkdir(parents=True,exist_ok=True)
# No armature or materials stored: existing native skeleton and active dye own this modular art.
bpy.ops.export_scene.gltf(filepath=str(target),export_format='GLB',export_yup=True,export_materials='NONE',export_animations=False,export_apply=True,export_vertex_color='ACTIVE',export_skins=False)
(target.parent/(target.stem+'-stats.json')).write_text(json.dumps(stats,indent=2))
(target.parent/(target.stem+'-geometry.json')).write_text(json.dumps(all_meshes,separators=(',',':')))
print('HAIR V6 ORIGINAL GUIDES',len(stats),'layers',sum(a['triangles'] for a in stats.values()),'triangles',target)
