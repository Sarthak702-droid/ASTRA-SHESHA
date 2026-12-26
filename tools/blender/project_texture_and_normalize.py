"""
Normalizes a raw Hunyuan3D-2 GLB sculpt and projects a pre-padded painted
character texture onto its organic 3D surface for crisp, natural game-ready GLBs.

Usage:
  blender --background --python tools/blender/project_texture_and_normalize.py -- \
    <raw.glb> <padded_albedo.png> <out.glb> <target_height> [target_faces]
"""
import os
import sys
import bpy
import mathutils

argv = sys.argv
if "--" in argv:
    argv = argv[argv.index("--") + 1:]
if len(argv) < 4:
    raise SystemExit("Usage: -- <raw.glb> <padded_albedo.png> <out.glb> <target_height> [target_faces]")

raw_glb, tex_path, out_glb, target_h = argv[0], os.path.abspath(argv[1]), os.path.abspath(argv[2]), float(argv[3])
target_faces = int(argv[4]) if len(argv) > 4 else 22000

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.abspath(raw_glb))
meshes = [o for o in bpy.data.objects if o.type == "MESH"]
if not meshes:
    raise SystemExit(f"No mesh found in {raw_glb}")

bpy.ops.object.select_all(action="DESELECT")
for m in meshes:
    m.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
if len(meshes) > 1:
    bpy.ops.object.join()
obj = bpy.context.active_object
obj.name = os.path.splitext(os.path.basename(out_glb))[0]
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

cur_faces = len(obj.data.polygons)
if cur_faces > target_faces:
    mod = obj.modifiers.new("Decimate", "DECIMATE")
    mod.ratio = max(0.05, float(target_faces) / float(cur_faces))
    bpy.ops.object.modifier_apply(modifier=mod.name)

bpy.ops.object.shade_smooth()

pts = [obj.matrix_world @ mathutils.Vector(c) for c in obj.bound_box]
xs_m = [p.x for p in pts]
ys_m = [p.y for p in pts]
zs_m = [p.z for p in pts]
cx = 0.5 * (min(xs_m) + max(xs_m))
cy = 0.5 * (min(ys_m) + max(ys_m))
zmin, zmax = min(zs_m), max(zs_m)
cur_h = max(1e-4, zmax - zmin)
scale = target_h / cur_h

for v in obj.data.vertices:
    v.co.x = (v.co.x - cx) * scale
    v.co.y = (v.co.y - cy) * scale
    v.co.z = (v.co.z - zmin) * scale
obj.data.update()

pts2 = [v.co for v in obj.data.vertices]
x0_m = min(p.x for p in pts2)
x1_m = max(p.x for p in pts2)
z0_m = min(p.z for p in pts2)
z1_m = max(p.z for p in pts2)
span_x = max(1e-4, x1_m - x0_m)
span_z = max(1e-4, z1_m - z0_m)

mesh_data = obj.data
while mesh_data.uv_layers:
    mesh_data.uv_layers.remove(mesh_data.uv_layers[0])
uv_layer = mesh_data.uv_layers.new(name="UVMap")

for poly in mesh_data.polygons:
    for loop_idx in poly.loop_indices:
        v = mesh_data.vertices[mesh_data.loops[loop_idx].vertex_index].co
        u = (v.x - x0_m) / span_x
        v_coord = (v.z - z0_m) / span_z
        uv_layer.data[loop_idx].uv = (
            max(0.004, min(0.996, u)),
            max(0.004, min(0.996, v_coord)),
        )

mat = bpy.data.materials.new(name=f"{obj.name}_Mat")
nodes = mat.node_tree.nodes
links = mat.node_tree.links
nodes.clear()

out_node = nodes.new("ShaderNodeOutputMaterial")
bsdf = nodes.new("ShaderNodeBsdfPrincipled")
bsdf.inputs["Roughness"].default_value = 0.72
if "Specular IOR Level" in bsdf.inputs:
    bsdf.inputs["Specular IOR Level"].default_value = 0.25

tex_node = nodes.new("ShaderNodeTexImage")
tex_img = bpy.data.images.load(tex_path, check_existing=True)
tex_img.pack()
tex_node.image = tex_img
tex_node.extension = "EXTEND"

links.new(tex_node.outputs["Color"], bsdf.inputs["Base Color"])
links.new(bsdf.outputs["BSDF"], out_node.inputs["Surface"])

obj.data.materials.clear()
obj.data.materials.append(mat)

os.makedirs(os.path.dirname(out_glb), exist_ok=True)
bpy.ops.export_scene.gltf(
    filepath=out_glb,
    export_format="GLB",
    use_selection=True,
    export_apply=True,
    export_materials="EXPORT",
    export_texcoords=True,
    export_normals=True,
)
print(f"[ok] {out_glb}: verts={len(obj.data.vertices)} faces={len(obj.data.polygons)} h={target_h:.2f}m size={os.path.getsize(out_glb)} bytes")
