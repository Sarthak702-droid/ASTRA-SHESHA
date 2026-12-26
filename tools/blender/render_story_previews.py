"""
Renders 4 real story-accurate showcase PNGs from the actual exported .glb assets
inside assets/models/ using headless Blender Cycles CPU.

Outputs:
  assets/renders/cast_lineup.png
  assets/renders/shakti_weapons.png
  assets/renders/prologue_glass_river.png
  assets/renders/ch5_sundial_finale.png
"""

import math
import os
import sys
import bpy
from mathutils import Vector


def reset_scene(bg_color=(0.06, 0.035, 0.03, 1.0), samples=24, width=1280, height=720):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = False
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "AgX" if "AgX" in [i.identifier for i in scene.view_settings.bl_rna.properties["view_transform"].enum_items] else "Filmic"

    world = bpy.data.worlds.new("World")
    scene.world = world
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = bg_color
        bg.inputs["Strength"].default_value = 0.85
    return scene


def import_glb(path: str, loc=(0, 0, 0), rot_z=0.0, scale=1.0):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new_objs = [o for o in bpy.data.objects if o not in before]
    root = bpy.data.objects.new(os.path.basename(path), None)
    bpy.context.collection.objects.link(root)
    for o in new_objs:
        if o.parent is None:
            o.parent = root
    root.location = loc
    root.rotation_euler = (0, 0, rot_z)
    root.scale = (scale, scale, scale)
    return root


def add_ground(color=(0.11, 0.09, 0.10, 1.0), size=36.0, roughness=0.72, metallic=0.12):
    bpy.ops.mesh.primitive_plane_add(size=size, location=(0, 0, 0))
    plane = bpy.context.active_object
    mat = bpy.data.materials.new("Ground")
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = color
        bsdf.inputs["Roughness"].default_value = roughness
        bsdf.inputs["Metallic"].default_value = metallic
    plane.data.materials.append(mat)
    return plane


def add_light(kind, loc, energy, color=(1, 1, 1), size=2.0, look_at=(0, 1.2, 0)):
    ld = bpy.data.lights.new(name=kind, type=kind)
    ld.energy = energy
    ld.color = color
    if kind == "AREA":
        ld.size = size
    obj = bpy.data.objects.new(name=kind, object_data=ld)
    bpy.context.collection.objects.link(obj)
    obj.location = loc
    direction = Vector(look_at) - Vector(loc)
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    return obj


def add_camera(loc, target, lens=38.0):
    cd = bpy.data.cameras.new("Cam")
    cd.lens = lens
    cam = bpy.data.objects.new("Cam", cd)
    bpy.context.collection.objects.link(cam)
    cam.location = loc
    direction = Vector(target) - Vector(loc)
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = cam
    return cam


def render_to(out_path: str):
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    bpy.context.scene.render.filepath = out_path
    bpy.ops.render.render(write_still=True)
    print(f"[render] Saved {out_path}")


def render_cast_lineup(models_dir: str, out_dir: str):
    reset_scene(bg_color=(0.08, 0.045, 0.035, 1.0), samples=20)
    add_ground(color=(0.12, 0.095, 0.09, 1.0), roughness=0.65, metallic=0.18)

    chars = [
        ("svaran.glb", -7.0, 0.25),
        ("maitreyi.glb", -5.0, 0.15),
        ("king_kalinga.glb", -3.0, 0.08),
        ("queen_vasuki.glb", -1.0, 0.0),
        ("senapati_rudra.glb", 1.1, 0.0),
        ("kala_varta.glb", 3.1, -0.08),
        ("bleeding_outcast.glb", 5.2, -0.15),
        ("acharya_dirghatamas.glb", 7.3, -0.25),
    ]
    for fname, x, rz in chars:
        import_glb(os.path.join(models_dir, "characters", fname), loc=(x, 0, 0), rot_z=math.pi + rz, scale=1.0)

    add_light("AREA", (0, -7.5, 6.2), 1800, color=(1.0, 0.86, 0.65), size=8.0, look_at=(0, 0, 1.2))
    add_light("AREA", (-8.5, 4.5, 4.5), 1100, color=(0.95, 0.45, 0.22), size=5.0, look_at=(0, 0, 1.3))
    add_light("AREA", (8.5, 4.5, 4.5), 1100, color=(0.45, 0.78, 0.90), size=5.0, look_at=(0, 0, 1.3))
    add_camera((0.1, -13.8, 3.0), (0.1, 0.0, 1.2), lens=36.0)
    render_to(os.path.join(out_dir, "cast_lineup.png"))


def render_shakti_weapons(models_dir: str, out_dir: str):
    reset_scene(bg_color=(0.05, 0.03, 0.05, 1.0), samples=22)
    add_ground(color=(0.09, 0.075, 0.09, 1.0), roughness=0.42, metallic=0.35)

    items = [
        ("trishula.glb", -5.2, 0.0, 0.0, 0.0, 1.0),
        ("sudarshana_chakra.glb", -3.1, 0.0, 1.2, 0.25, 1.2),
        ("ghanta.glb", -1.2, 0.0, 0.4, 0.0, 1.5),
        ("khadga_khetaka.glb", 0.7, 0.0, 0.4, -0.25, 1.15),
        ("pasha_noose.glb", 2.7, 0.0, 0.6, 0.4, 1.35),
        ("agni_shakti_spear.glb", 4.5, 0.0, 0.0, 0.0, 1.0),
        ("tamra_patra.glb", -0.8, -1.8, 0.25, 0.3, 1.8),
        ("broken_tablet.glb", 1.2, -1.8, 0.25, -0.25, 1.1),
    ]
    for fname, x, y, z, rz, sc in items:
        import_glb(os.path.join(models_dir, fname), loc=(x, y, z), rot_z=rz, scale=sc)

    add_light("AREA", (0, -6.5, 5.5), 1400, color=(1.0, 0.80, 0.45), size=7.0, look_at=(0, 0, 1.0))
    add_light("AREA", (5.5, 3.5, 3.8), 900, color=(0.98, 0.35, 0.18), size=4.0, look_at=(0, 0, 1.0))
    add_light("AREA", (-5.5, 3.5, 3.8), 800, color=(0.45, 0.82, 0.92), size=4.0, look_at=(0, 0, 1.0))
    add_camera((0.0, -9.8, 3.6), (0.0, -0.3, 0.95), lens=38.0)
    render_to(os.path.join(out_dir, "shakti_weapons.png"))


def render_prologue_glass_river(models_dir: str, out_dir: str):
    reset_scene(bg_color=(0.20, 0.07, 0.04, 1.0), samples=22)
    add_ground(color=(0.06, 0.045, 0.05, 1.0), roughness=0.16, metallic=0.65)

    for i in range(6):
        ang = math.radians(25 + i * 26)
        import_glb(
            os.path.join(models_dir, "temple_pillar.glb"),
            loc=(math.cos(ang) * 9.5, math.sin(ang) * 9.5, 0),
            rot_z=ang,
            scale=1.15,
        )

    import_glb(os.path.join(models_dir, "characters", "svaran.glb"), loc=(-1.4, -3.2, 0), rot_z=math.radians(-22), scale=1.05)
    import_glb(os.path.join(models_dir, "characters", "maitreyi.glb"), loc=(-3.2, -2.5, 0), rot_z=math.radians(-30), scale=1.0)
    import_glb(os.path.join(models_dir, "characters", "king_kalinga.glb"), loc=(1.6, 2.8, 0), rot_z=math.radians(150), scale=1.25)
    import_glb(os.path.join(models_dir, "broken_tablet.glb"), loc=(0.0, -0.2, 0.2), rot_z=0.4, scale=1.2)

    # Glowing Agneyastra fire orb between them
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.55, location=(1.1, 0.9, 1.65))
    orb = bpy.context.active_object
    mat = bpy.data.materials.new("AgniOrb")
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (1.0, 0.55, 0.2, 1.0)
    bsdf.inputs["Emission Color"].default_value = (1.0, 0.42, 0.12, 1.0)
    bsdf.inputs["Emission Strength"].default_value = 9.0
    orb.data.materials.append(mat)

    add_light("POINT", (1.1, 0.9, 1.8), 650, color=(1.0, 0.45, 0.16), look_at=(0, 0, 1.0))
    add_light("AREA", (-4.5, -6.5, 5.5), 1100, color=(1.0, 0.78, 0.42), size=5.0, look_at=(0, 0, 1.2))
    add_light("AREA", (5.5, 6.0, 4.5), 900, color=(0.95, 0.30, 0.12), size=5.0, look_at=(0, 1.5, 1.4))
    add_camera((-5.6, -7.8, 3.0), (0.3, 0.4, 1.3), lens=34.0)
    render_to(os.path.join(out_dir, "prologue_glass_river.png"))


def render_ch5_sundial_finale(models_dir: str, out_dir: str):
    reset_scene(bg_color=(0.09, 0.03, 0.05, 1.0), samples=22)
    add_ground(color=(0.07, 0.055, 0.065, 1.0), roughness=0.7, metallic=0.2)

    import_glb(os.path.join(models_dir, "sundial_altar.glb"), loc=(0.0, 1.8, 0.0), rot_z=0.35, scale=1.35)
    import_glb(os.path.join(models_dir, "characters", "svaran.glb"), loc=(-1.6, -3.8, 0.0), rot_z=math.radians(-18), scale=1.05)
    import_glb(os.path.join(models_dir, "trishula.glb"), loc=(-0.7, -3.5, 0.0), rot_z=0.2, scale=0.85)
    import_glb(os.path.join(models_dir, "characters", "acharya_dirghatamas.glb"), loc=(0.0, 2.2, 0.6), rot_z=math.radians(176), scale=1.35)

    # Pashupatastra dying star overhead
    bpy.ops.mesh.primitive_uv_sphere_add(radius=0.82, location=(0.0, 2.0, 4.35))
    star = bpy.context.active_object
    mat = bpy.data.materials.new("PashupataStar")
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (1.0, 0.25, 0.22, 1.0)
    bsdf.inputs["Emission Color"].default_value = (1.0, 0.22, 0.18, 1.0)
    bsdf.inputs["Emission Strength"].default_value = 11.0
    star.data.materials.append(mat)

    add_light("POINT", (0.0, 2.0, 4.3), 1200, color=(1.0, 0.25, 0.22), look_at=(0, 2.0, 1.2))
    add_light("AREA", (-6.0, -7.0, 5.2), 1100, color=(1.0, 0.80, 0.45), size=6.0, look_at=(0, 0.5, 1.8))
    add_light("AREA", (6.5, 4.0, 5.5), 950, color=(0.95, 0.35, 0.22), size=5.0, look_at=(0, 1.5, 2.0))
    add_camera((-4.8, -8.5, 2.8), (0.0, 1.2, 2.0), lens=32.0)
    render_to(os.path.join(out_dir, "ch5_sundial_finale.png"))


if __name__ == "__main__":
    root = "/home/sarthaktripathy/Documents/ASTRA-SHESHA"
    models = os.path.join(root, "assets", "models")
    out = os.path.join(root, "assets", "renders")
    render_cast_lineup(models, out)
    render_shakti_weapons(models, out)
    render_prologue_glass_river(models, out)
    render_ch5_sundial_finale(models, out)
    print(f"[render] All 4 story previews saved to {out}")
