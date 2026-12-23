"""Poseable fitting figures. Shared mesh data carries side-independent group indices."""
import bpy
from mathutils import Vector


def ramp(x, start, end):
    t = min(1, max(0, (x-start)/(end-start)))
    return t*t*(3-2*t)


def paint(part, armature, side):
    key = part.data.name.removesuffix(" Right")
    prefix = "Left" if side < 0 else "Right"
    if key.endswith("Torso") or key == "Throat":
        names = ("Pelvis","Spine","Chest")
        def profile(y):
            return 1-ramp(y,.04,.25), ramp(y,.25,.50)
    elif key.endswith("Back"):
        names = ("Head","HairRoot","HairEnds")
        def profile(y):
            return 1-ramp(-y,-.165,.10), ramp(-y,.10,.50)
    elif key.endswith("Sleeve") or key == "Bracer":
        names = tuple(prefix+x for x in ("Clavicle","Arm","Forearm"))
        def profile(y):
            return .45*(1-ramp(-y,-.05,.12)), ramp(-y,.211,.347)
    elif side:
        names = tuple(prefix+x for x in ("Thigh","Shin","Foot"))
        offset = 0 if key.endswith("Thigh") else .43 if key=="BootShin" else .722
        def profile(y):
            return 1-ramp(offset-y,.366,.495), ramp(offset-y,.654,.732)
    else:
        names = ("Head",)
        def profile(y):
            return 1,0

    groups = [part.vertex_groups.get(name) or part.vertex_groups.new(name=name) for name in names]
    for v in part.data.vertices:
        a,c = profile(v.co.z)
        for g,w in zip(groups,(a,1-a-c,c)):
            g.add([v.index],max(0,w),'REPLACE')
    if len(part.vertex_groups)!=len(names) or any(
            abs(sum(g.weight for g in v.groups)-1)>.0001 for v in part.data.vertices):
        raise ValueError("Invalid fitting weights on "+part.name)
    part.modifiers.new("Fitting rig",'ARMATURE').object = armature


def bind(display,parts,origin,torso,head,limbs,female):
    name = 'Dawn' if female else 'Dusk'
    data = bpy.data.armatures.new(name)
    rig = bpy.data.objects.new(name,data)
    display.objects.link(rig)
    data.display_type='STICK'
    rig.show_in_front=True
    bpy.context.view_layer.objects.active=rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    def bone(label,parent,start,end):
        b = data.edit_bones.new(label)
        b.head,b.tail = start,end
        if parent:
            b.parent = data.edit_bones[parent]
    waist = origin.translation
    low = waist + Vector((0,0,.2))
    high = torso @ Vector((0,0,.46))
    neck = torso @ Vector((0,0,.72))
    skull = head.translation
    bone('Root',None,(waist.x,0,0),(waist.x,0,.18))
    bone('Pelvis','Root',waist,low)
    bone('Spine','Pelvis',low,high)
    bone('Chest','Spine',high,neck)
    bone('Neck','Chest',neck,skull)
    bone('Head','Neck',skull,head @ Vector((0,0,.24)))
    knot = head @ Vector((0,0,-.16))
    bone('HairRoot','Head',skull,knot)
    bone('HairEnds','HairRoot',knot,head @ Vector((0,-.25,-.57)))
    for s,(arm,leg) in limbs.items():
        p = 'Left' if s < 0 else 'Right'
        shoulder = arm.translation
        elbow = arm @ Vector((0,.1,-.263))
        wrist = arm @ Vector((0,.205,-.502))
        bone(p+'Clavicle','Chest',high,shoulder)
        bone(p+'Arm',p+'Clavicle',shoulder,elbow)
        bone(p+'Forearm',p+'Arm',elbow,wrist)
        bone(p+'Hand',p+'Forearm',wrist,arm @ Vector((0,.205,-.55)))
        lengths = (.104,.112,.103,.084,.082)
        for f,digit in enumerate(('Index','Middle','Ring','Little','Thumb')):
            base = Vector((-.023*s,.047,.033) if f==4 else (.035*s,.052-.035*f,-.021+.004*abs(f-1)))
            parent = p+'Hand'
            start = wrist+arm.to_3x3() @ base
            for j,t in enumerate((.42,.75,1)):
                end = wrist+arm.to_3x3() @ (base-Vector((0,0,t*lengths[f])))
                label = p+digit+str(j+1)
                bone(label,parent,start,end)
                parent,start = label,end
        knee = leg @ Vector((0,0,-.43))
        ankle = leg @ Vector((0,0,-.722))
        bone(p+'Thigh','Root',leg.translation,knee)
        bone(p+'Shin',p+'Thigh',knee,ankle)
        bone(p+'Foot',p+'Shin',ankle,leg @ Vector((0,.19,-.79)))
    bpy.ops.object.mode_set(mode='OBJECT')
    rig.select_set(False)
    for part,side in parts:
        paint(part,rig,side)


def pack_weights(library):
    # Keep the GLB modular. RGB transports each mesh's three local weights,
    # allowing Godot to bind either side of a custom-sized character.
    for obj in library.all_objects:
        mesh = obj.data
        if not mesh.vertices[0].groups:
            continue
        color = mesh.color_attributes.get("Deform") or mesh.color_attributes.new(
            name="Deform",type='FLOAT_COLOR',domain='POINT')
        mesh.color_attributes.active_color=color
        for v in mesh.vertices:
            weights = [0.,0.,0.]
            for g in v.groups:
                if g.group < 3:
                    weights[g.group]=g.weight
            total = sum(weights)
            if total < .0001:
                raise ValueError(f"Unweighted vertex in {obj.name} at {v.index}")
            color.data[v.index].color = (*(w/total for w in weights),1.)
