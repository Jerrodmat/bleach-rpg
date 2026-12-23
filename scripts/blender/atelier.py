"""Build the editable joint-space library, or re-export after edits in Blender."""
import sys
from pathlib import Path
import bpy
import bmesh
from mathutils import Matrix, Vector
from math import radians

sys.dont_write_bytecode = True
here = Path(__file__).resolve().parent
sys.path.insert(0, str(here))
import body, faces, hair, rig

root = here.parents[1]
source = root / "art/atelier.blend"
target = root / "game/models/atelier.glb"
scene = bpy.context.scene


def collection(name, parent):
    result = bpy.data.collections.new(name)
    parent.children.link(result)
    return result


def mesh(name, vertices, faces):
    data = bpy.data.meshes.new(name)
    data.from_pydata([(x, -z, y) for x, y, z in vertices], [], faces)
    if data.validate():
        raise ValueError(f"Invalid mesh {name}")
    bm = bmesh.new()
    bm.from_mesh(data)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(data)
    bm.free()
    for poly in data.polygons:
        poly.use_smooth = True
    data.update()
    obj = bpy.data.objects.new(name, data)
    group.objects.link(obj)
    return obj


def mannequin(female):
    # Linked duplicates give artists an assembled rest-pose fit reference.
    prefix = "Female" if female else "Male"
    display = collection(prefix + " fitting", scene.collection)
    parts = []
    side = 0
    trans = Matrix.Translation
    def scale(x,y,z):
        return Matrix.Diagonal((x,y,z,1))
    def tilt(angle):
        return Matrix.Rotation(radians(angle),4,'X')
    def place(name, transform, color):
        data = bpy.data.meshes[name]
        # Blender stores group names on the mesh. Keep the right preview
        # separate so each limb responds only to bones on its own side.
        if side>0:
            right = bpy.data.meshes.get(name+" Right")
            if right is None:
                right = data.copy()
                right.name = name+" Right"
            data = right
        part = bpy.data.objects.new(prefix+" "+data.name, data)
        display.objects.link(part)
        part.matrix_world = transform
        part.color = (*color, 1)
        parts.append((part,side))
    ink = (.035,.043,.073)
    hair_color = (.95,.92,.87) if female else (.063,.056,.096)
    skin, trim = (.96,.64,.47), (.47,.045,.08)
    # Match the Athletic fitting dimensions in Actor.Proportions.
    stride = 1.218 if female else 1.232
    origin = trans((-.52 if female else .52,0,.954*stride/1.156+.079))
    torso = origin @ (scale(.584,.676,.785) if female else scale(.665,.723,.832))
    place(prefix+"Torso", torso, ink)
    place("Throat", torso, trim)
    size = .514 if female else .533
    head = trans(torso @ Vector((0,0,.907))) @ scale(size,size,size)
    place(prefix+"Head", head, skin)
    for suffix in ("Back","Crown","Glint"):
        place(("Hair13" if female else "Hair12")+suffix, head, hair_color)
    limbs = {}
    for side in (-1,1):
        arm = torso @ trans((side*(.281 if female else .291),0,.56 if female else .57))
        arm @= scale(.73,.80,1.36) if female else scale(.8,.87,1.32)
        place(prefix+"Sleeve", arm @ tilt(17), ink)
        place("Bracer", arm @ tilt(22), ink)
        leg = origin @ trans((side*(.094 if female else .093),0,-.079))
        leg @= scale(.608,.69,stride) if female else scale(.654,.748,stride)
        place(prefix+"Thigh", leg, ink)
        place("BootShin", leg @ trans((0,0,-.43)), ink)
        for shoe in ("BootFoot","BootSole"):
            place(shoe, leg @ trans((0,0,-.72)), ink)
        limbs[side]=(arm,leg)
    rig.bind(display,parts,origin,torso,head,limbs,female)


if "--export" not in sys.argv:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    library = collection("Joint meshes",scene.collection)
    for label, module in [("Anatomy and clothing",body),("Heads",faces),("Cuts",hair)]:
        group = collection(label,library)
        module.build(mesh)
    mannequin(False)
    mannequin(True)
    library.hide_viewport = True
    library.hide_render = True
    for area in bpy.context.screen.areas:
        if area.type == 'VIEW_3D':
            view = area.spaces.active
            view.shading.color_type='OBJECT'
            view.overlay.show_overlays=False
            view.region_3d.view_distance=3.45
            view.region_3d.view_location=(0,0,1)
            view.region_3d.view_rotation=(Matrix.Rotation(radians(180),3,'Z') @ Matrix.Rotation(radians(90),3,'X')).to_quaternion()
    source.parent.mkdir(parents=True,exist_ok=True)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(source),compress=True)

library=bpy.data.collections["Joint meshes"]
library.hide_viewport=False
rig.pack_weights(library)
bpy.ops.object.select_all(action='DESELECT')
for obj in library.all_objects:
    obj.select_set(True)
target.parent.mkdir(parents=True,exist_ok=True)
staging = target.with_suffix('.staging.glb')
bpy.ops.export_scene.gltf(filepath=str(staging),export_format='GLB',use_selection=True,
    export_yup=True,export_materials='NONE',export_animations=False,export_apply=True,
    export_vertex_color='ACTIVE',export_skins=False)
staging.replace(target)
print("Exported",len(library.all_objects),"joint meshes")
