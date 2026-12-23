"""Offline CPU geometry diagnostic for exported ChronicleVistaCheck payloads.

Usage:
  blender -b --threads 4 --python render_chronicle_vistas.py -- \
    /path/to/native-vista-geometry /path/to/output
  ... --sites all --samples 24

This is deliberately NOT a Godot screenshot. Native mesh vertices, normals,
vertex colors, indices, and world transforms are reproduced. Lighting, material
translation and neutral diagnostic ground are Blender approximations. Existing
Godot shaders, atmosphere, particles, MultiMesh props, and NPCs are absent.
"""
import argparse
import hashlib
import json
import math
import pathlib
import sys

import bpy
from mathutils import Vector, Matrix

DEFAULT_SITES = ("RelaySpire", "CrimsonBell", "Glasswood")
ALL_SITES = ("RelaySpire", "SteelwaterGantry", "EchoShrine",
             "CrimsonBell", "LanternBastion", "CloudPagoda",
             "Glasswood", "BrokenIvoryGate", "MoonOssuary")

# Approximate offline light only. Explicitly separate from the actual project's
# dynamic daytime, moon shaders, SSAO and exposure.
THEMES = {
    0: {"sky": (0.20, 0.32, 0.48), "ground": (0.40, 0.42, 0.45),
        "key": (1.0, 0.78, 0.55), "fill": (0.58, 0.77, 1.0), "energy": 2.65},
    1: {"sky": (0.39, 0.37, 0.42), "ground": (0.49, 0.43, 0.40),
        "key": (1.0, 0.72, 0.48), "fill": (0.65, 0.75, 1.0), "energy": 2.8},
    2: {"sky": (0.055, 0.095, 0.19), "ground": (0.53, 0.59, 0.71),
        "key": (0.67, 0.84, 1.0), "fill": (0.41, 0.60, 1.0), "energy": 2.3},
}


def linear(x):
    x = max(0.0, min(1.0, float(x)))
    return x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4


def rgb_linear(rgb):
    return tuple(linear(x) for x in rgb[:3])


def godot_axis(v):
    """Right-handed Godot Y-up -> right-handed Blender Z-up."""
    return Vector((v[0], -v[2], v[1]))


def read_payload(path):
    raw = path.read_bytes()
    data = json.loads(raw)
    if data.get("schema") != "bleach-chronicle-native-v1":
        raise ValueError(f"Unexpected native export schema: {path}")
    if data["id"] != path.stem:
        raise ValueError(f"Landmark export id mismatch: {path}")
    if not any(m["role"] == "landmark" for m in data["meshes"]):
        raise ValueError(f"Missing actual landmark geometry: {path}")
    return data, hashlib.sha256(raw).hexdigest()


def world_basis(columns):
    return Matrix(tuple(tuple(columns[col][row] for col in range(3))
                        for row in range(3)))


def material_for(name, desc, theme, terrain=False):
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    nodes.clear()
    output = nodes.new("ShaderNodeOutputMaterial")
    if terrain:
        shader = nodes.new("ShaderNodeBsdfPrincipled")
        shader.inputs["Base Color"].default_value = (*rgb_linear(theme["ground"]), 1)
        shader.inputs["Roughness"].default_value = 0.90
    else:
        colors = nodes.new("ShaderNodeVertexColor")
        colors.layer_name = "NativeColor"
        if desc.get("unshaded"):
            shader = nodes.new("ShaderNodeEmission")
            links.new(colors.outputs["Color"], shader.inputs["Color"])
            shader.inputs["Strength"].default_value = 1.32
        else:
            shader = nodes.new("ShaderNodeBsdfPrincipled")
            links.new(colors.outputs["Color"], shader.inputs["Base Color"])
            shader.inputs["Roughness"].default_value = desc.get("roughness", 0.88)
            if "Specular IOR Level" in shader.inputs:
                shader.inputs["Specular IOR Level"].default_value = 0.28
    links.new(shader.outputs[0], output.inputs["Surface"])
    return material


def native_mesh(entry, site, theme):
    pose = entry["world"]
    basis = world_basis(pose["basis"])
    normal_basis = basis.inverted().transposed()
    origin = Vector(pose["origin"]) - site
    material_desc = entry["material"]
    vertices, normals, colors, faces = [], [], [], []
    has_normals = True
    terrain = entry["role"] == "contextTerrain"
    tint = material_desc.get("tint", [1, 1, 1, 1])

    for surface in entry["surfaces"]:
        start = len(vertices)
        src = surface["vertices"]
        ns = surface["normals"]
        cs = surface["colors"]
        if ns and len(ns) != len(src):
            raise ValueError(f"Invalid native normal count for {entry['name']}")
        if cs and len(cs) != len(src):
            raise ValueError(f"Invalid native color count for {entry['name']}")
        if not ns:
            has_normals = False
        for i, v in enumerate(src):
            vertices.append(godot_axis(basis @ Vector(v) + origin))
            normal = godot_axis(normal_basis @ Vector(ns[i])).normalized() if ns else Vector((0, 0, 1))
            normals.append(normal)
            if cs and material_desc.get("vertexColorAlbedo", False):
                c = cs[i]
                values = rgb_linear(c) if material_desc.get("vertexColorSrgb") else tuple(c[:3])
                colors.append(tuple(values[j] * linear(tint[j]) for j in range(3)) +
                              (float(c[3]) * float(tint[3]),))
            else:
                colors.append((*rgb_linear(tint), float(tint[3])))
        index = surface["indices"] or list(range(len(src)))
        if len(index) % 3 or any(i < 0 or i >= len(src) for i in index):
            raise ValueError(f"Invalid actual native triangle stream {entry['name']}")
        for a, b, c in zip(index[::3], index[1::3], index[2::3]):
            ia, ib, ic = start+a, start+b, start+c
            # Align the diagnostic Blender winding to the actual exported
            # normals. This does NOT move any vertex or add geometry.
            if ns:
                cross = (vertices[ib] - vertices[ia]).cross(vertices[ic] - vertices[ia])
                if cross.dot(normals[ia] + normals[ib] + normals[ic]) < 0:
                    ib, ic = ic, ib
            faces.append((ia, ib, ic))
    mesh = bpy.data.meshes.new(entry["name"])
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    if has_normals and vertices:
        for polygon in mesh.polygons:
            polygon.use_smooth = True
        mesh.normals_split_custom_set_from_vertices(normals)
    attribute = mesh.color_attributes.new(name="NativeColor", type="FLOAT_COLOR", domain="CORNER")
    for loop in mesh.loops:
        attribute.data[loop.index].color = colors[loop.vertex_index]
    obj = bpy.data.objects.new(entry["name"], mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(material_for(entry["name"] + "_diagnostic", material_desc, theme, terrain))
    return obj, vertices, len(faces)


def aim(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()


def ground(theme):
    # Diagnostic ground only, not fabricated surrounding in-game buildings.
    bpy.ops.mesh.primitive_plane_add(size=320, location=(0, 0, -0.025))
    plane = bpy.context.object
    plane.name = "Diagnostic neutral ground (not game shader)"
    plane.data.materials.append(material_for("Diagnostic terrain approximation", {}, theme, terrain=True))


def lighting(scene, theme, anchor, height):
    if scene.world is None:
        scene.world = bpy.data.worlds.new("Diagnostic realm atmosphere")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs["Color"].default_value = (*theme["sky"], 1)
    scene.world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.42
    sun = bpy.data.lights.new("Diagnostic warm key or cold moon", "SUN")
    sun.energy = theme["energy"]
    sun.color = theme["key"]
    sun.angle = math.radians(7)
    key = bpy.data.objects.new(sun.name, sun)
    bpy.context.collection.objects.link(key)
    key.location = anchor + Vector((-36, -22, 45))
    aim(key, anchor + Vector((0, 0, height*0.35)))
    fill_data = bpy.data.lights.new("Diagnostic soft edge fill", "AREA")
    fill_data.energy = 1800
    fill_data.color = theme["fill"]
    fill_data.size = 30
    fill = bpy.data.objects.new(fill_data.name, fill_data)
    bpy.context.collection.objects.link(fill)
    fill.location = anchor + Vector((29, 31, 22))
    aim(fill, anchor + Vector((0, 0, height*0.4)))


def render_one(data, digest, output, args):
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    scene = bpy.context.scene
    theme = THEMES[data["realm"]]
    site = Vector(data["site"])
    # Retain native geometry including actual optional Windward terrain, but
    # re-center coordinates for clean Blender precision.
    ground(theme)
    landmark_vertices = []
    actual_meshes = []
    anchor = None
    for entry in data["meshes"]:
        obj, verts, triangles = native_mesh(entry, site, theme)
        if entry["role"] == "landmark":
            landmark_vertices.extend(verts)
            anchor = godot_axis(Vector(entry["world"]["origin"]) - site)
        actual_meshes.append({"name": entry["name"], "role": entry["role"],
                              "vertices": len(verts), "triangles": triangles})
    if anchor is None or not landmark_vertices:
        raise ValueError(f"No actual geometry in {data['id']}")
    height = max(v.z for v in landmark_vertices)
    forward = Vector((anchor.x, anchor.y, 0)).normalized()
    side = Vector((-forward.y, forward.x, 0))
    # Human-eye-height scenic approach from the real empty chronicle crossing,
    # offset slightly to expose the depth/negative spaces on the great forms.
    camera_data = bpy.data.cameras.new("Diagnostic approach camera")
    camera_data.lens = 28
    camera_data.clip_start = 0.1
    camera_data.clip_end = 450
    camera = bpy.data.objects.new(camera_data.name, camera_data)
    bpy.context.collection.objects.link(camera)
    camera.location = -forward*7.5 + side*5.5 + Vector((0, 0, 1.75))
    look = anchor + Vector((0, 0, height*0.43))
    aim(camera, look)
    scene.camera = camera
    lighting(scene, theme, anchor, height)

    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = args.samples
    # The free Linux Blender build may not ship OpenImageDenoise.
    scene.cycles.use_denoising = False
    scene.render.threads_mode = "FIXED"
    scene.render.threads = args.threads
    scene.render.resolution_x = args.width
    scene.render.resolution_y = args.height
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    try:
        scene.view_settings.view_transform = "AgX"
    except TypeError:
        scene.view_settings.view_transform = "Filmic"
    scene.render.film_transparent = False
    target = output / f"OFFLINE-GEOMETRY-{data['id']}.png"
    scene.render.filepath = str(target)
    bpy.ops.render.render(write_still=True)
    return {"id": data["id"], "realm": data["realm"], "native_payload_sha256": digest,
            "native_site": list(data["site"]), "height_m": height,
            "camera_recentered_blender": list(camera.location), "look_at": list(look),
            "actual_meshes": actual_meshes, "diagnostic_png": target.name,
            "camera_height": 1.75, "blender_cpu_samples": args.samples}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("input", type=pathlib.Path)
    parser.add_argument("output", type=pathlib.Path)
    parser.add_argument("--sites", default=",".join(DEFAULT_SITES))
    parser.add_argument("--samples", type=int, default=24)
    parser.add_argument("--threads", type=int, default=4)
    parser.add_argument("--width", type=int, default=1152)
    parser.add_argument("--height", type=int, default=768)
    args = parser.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else [])
    if min(args.samples, args.threads, args.width, args.height) <= 0:
        parser.error("Positive render sizes and samples required")
    ids = ALL_SITES if args.sites == "all" else tuple(args.sites.split(","))
    if any(i not in ALL_SITES for i in ids):
        parser.error("Unknown vista name: " + ", ".join(ids))
    out = args.output.resolve()
    out.mkdir(parents=True, exist_ok=True)
    results = []
    for name in ids:
        data, digest = read_payload(args.input / f"{name}.json")
        results.append(render_one(data, digest, out, args))
    manifest = {
        "kind": "offline Blender CPU geometry diagnostic; NOT an in-game screenshot",
        "blender": bpy.app.version_string,
        "what_is_actual": "Native exported mesh vertices, normals, color, indices and world transforms; actual Windward context terrain where exported.",
        "what_is_approximate": "Blender material and lights, neutral diagnostic ground; no Godot shader/framebuffer, environment instances, game camera or player.",
        "renders": results,
    }
    (out / "OFFLINE-GEOMETRY-manifest.json").write_text(json.dumps(manifest, indent=2))
    print("OFFLINE CHRONICLE GEOMETRY COMPLETE:", len(results), "rendered diagnostic scenes")


if __name__ == "__main__":
    main()
