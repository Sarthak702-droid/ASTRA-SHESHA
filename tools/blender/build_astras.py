"""
ASTRA-SHESHA — Procedural Low-Poly Weapon & Prop Builder for Blender 5.2 LTS.

Generates game-ready stylized .glb assets matching AGENTS.md color palette
and poly budgets (1k-4k tris per weapon/prop):
  - trishula.glb
  - sudarshana_chakra.glb
  - ghanta.glb
  - tamra_patra.glb
  - temple_pillar.glb

Usage (headless):
  blender --background --python tools/blender/build_astras.py -- --out assets/models
"""

import math
import os
import sys
import bpy
import bmesh
from mathutils import Vector, Matrix


PALETTE = {
    "CopperFlame": (0.784, 0.353, 0.169, 1.0),
    "MoltenGold": (0.957, 0.725, 0.259, 1.0),
    "VarunaDeep": (0.110, 0.365, 0.478, 1.0),
    "VayuMist": (0.561, 0.769, 0.788, 1.0),
    "ShaktiCrimson": (0.659, 0.118, 0.173, 1.0),
    "AshBone": (0.843, 0.808, 0.757, 1.0),
    "AbyssCharcoal": (0.086, 0.078, 0.098, 1.0),
    "LotusWhite": (1.0, 0.965, 0.898, 1.0),
}


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_material(name: str, color, metallic=0.7, roughness=0.35, emission_strength=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = color
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
        if emission_strength > 0.0 and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = color
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def export_glb(filepath: str):
    os.makedirs(os.path.dirname(filepath), exist_ok=True)
    bpy.ops.export_scene.gltf(
        filepath=filepath,
        export_format="GLB",
        use_selection=False,
        export_apply=True,
    )
    print(f"[build_astras] Exported {filepath}")


def build_trishula(out_dir: str):
    reset_scene()
    gold = make_material("MoltenGold", PALETTE["MoltenGold"], metallic=0.9, roughness=0.22, emission_strength=0.6)
    crimson = make_material("ShaktiCrimson", PALETTE["ShaktiCrimson"], metallic=0.3, roughness=0.5)

    # Shaft
    bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.032, depth=2.1, location=(0, 0, 1.05))
    shaft = bpy.context.active_object
    shaft.name = "TrishulaShaft"
    shaft.data.materials.append(gold)

    # Center prong
    bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.055, radius2=0.0, depth=0.65, location=(0, 0, 2.38))
    mid = bpy.context.active_object
    mid.data.materials.append(gold)

    # Side prongs (curved stylized arms)
    for sign in (-1, 1):
        bpy.ops.mesh.primitive_torus_add(
            major_radius=0.22,
            minor_radius=0.028,
            major_segments=16,
            minor_segments=8,
            location=(sign * 0.22, 0, 2.12),
            rotation=(math.radians(90), 0, 0),
        )
        arm = bpy.context.active_object
        arm.scale = (1.0, 0.45, 0.9)
        arm.data.materials.append(gold)

        bpy.ops.mesh.primitive_cone_add(vertices=8, radius1=0.04, radius2=0.0, depth=0.45, location=(sign * 0.34, 0, 2.32))
        tip = bpy.context.active_object
        tip.rotation_euler = (0, math.radians(sign * 14), 0)
        tip.data.materials.append(gold)

    # Crimson collar knot
    bpy.ops.mesh.primitive_cylinder_add(vertices=12, radius=0.068, depth=0.14, location=(0, 0, 1.92))
    collar = bpy.context.active_object
    collar.data.materials.append(crimson)

    export_glb(os.path.join(out_dir, "trishula.glb"))


def build_sudarshana_chakra(out_dir: str):
    reset_scene()
    gold = make_material("MoltenGold", PALETTE["MoltenGold"], metallic=0.95, roughness=0.18, emission_strength=1.4)
    core_white = make_material("LotusWhite", PALETTE["LotusWhite"], metallic=0.1, roughness=0.2, emission_strength=2.5)

    # Outer ring
    bpy.ops.mesh.primitive_torus_add(major_radius=0.45, minor_radius=0.06, major_segments=24, minor_segments=8)
    ring = bpy.context.active_object
    ring.scale = (1.0, 1.0, 0.42)
    ring.data.materials.append(gold)

    # Inner glowing core
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.16, depth=0.09)
    core = bpy.context.active_object
    core.data.materials.append(core_white)

    # 12 serrated solar blades
    for i in range(12):
        angle = i * (2.0 * math.pi / 12.0)
        x = math.cos(angle) * 0.56
        y = math.sin(angle) * 0.56
        bpy.ops.mesh.primitive_cone_add(
            vertices=4,
            radius1=0.065,
            radius2=0.0,
            depth=0.22,
            location=(x, y, 0.0),
            rotation=(0, math.radians(90), angle + math.radians(15)),
        )
        blade = bpy.context.active_object
        blade.scale = (1.0, 0.35, 1.0)
        blade.data.materials.append(gold)

    export_glb(os.path.join(out_dir, "sudarshana_chakra.glb"))


def build_ghanta(out_dir: str):
    reset_scene()
    bronze = make_material("CopperFlame", PALETTE["CopperFlame"], metallic=0.88, roughness=0.3, emission_strength=0.2)
    gold = make_material("MoltenGold", PALETTE["MoltenGold"], metallic=0.92, roughness=0.2)

    # Bell body
    bpy.ops.mesh.primitive_cone_add(vertices=18, radius1=0.26, radius2=0.10, depth=0.36, location=(0, 0, 0.22))
    bell = bpy.context.active_object
    bell.data.materials.append(bronze)

    # Bell lip
    bpy.ops.mesh.primitive_torus_add(major_radius=0.26, minor_radius=0.025, major_segments=18, minor_segments=8, location=(0, 0, 0.04))
    lip = bpy.context.active_object
    lip.data.materials.append(gold)

    # Handle
    bpy.ops.mesh.primitive_cylinder_add(vertices=10, radius=0.032, depth=0.26, location=(0, 0, 0.52))
    handle = bpy.context.active_object
    handle.data.materials.append(gold)

    # Crown finial
    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=0.055, location=(0, 0, 0.67))
    finial = bpy.context.active_object
    finial.data.materials.append(gold)

    export_glb(os.path.join(out_dir, "ghanta.glb"))


def build_tamra_patra(out_dir: str):
    reset_scene()
    copper = make_material("CopperFlame", PALETTE["CopperFlame"], metallic=0.9, roughness=0.28)
    glyph = make_material("MoltenGold", PALETTE["MoltenGold"], metallic=0.4, roughness=0.2, emission_strength=2.2)

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0.03))
    plate = bpy.context.active_object
    plate.scale = (0.34, 0.54, 0.025)
    plate.data.materials.append(copper)

    # Glowing engraved glyph strips
    for i in range(4):
        y = -0.17 + i * 0.11
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, y, 0.052))
        line = bpy.context.active_object
        line.scale = (0.22 if i < 3 else 0.14, 0.015, 0.008)
        line.data.materials.append(glyph)

    export_glb(os.path.join(out_dir, "tamra_patra.glb"))


def build_temple_pillar(out_dir: str):
    reset_scene()
    stone = make_material("AshBone", PALETTE["AshBone"], metallic=0.0, roughness=0.88)
    accent = make_material("CopperFlame", PALETTE["CopperFlame"], metallic=0.35, roughness=0.55)

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 0.25))
    base = bpy.context.active_object
    base.scale = (0.95, 0.95, 0.25)
    base.data.materials.append(stone)

    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.42, depth=3.6, location=(0, 0, 2.3))
    col = bpy.context.active_object
    col.data.materials.append(stone)

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0, 0, 4.25))
    cap = bpy.context.active_object
    cap.scale = (1.05, 1.05, 0.28)
    cap.data.materials.append(accent)

    export_glb(os.path.join(out_dir, "temple_pillar.glb"))


def parse_out_dir() -> str:
    argv = sys.argv
    if "--" in argv:
        args = argv[argv.index("--") + 1 :]
        if "--out" in args:
            idx = args.index("--out")
            if idx + 1 < len(args):
                return os.path.abspath(args[idx + 1])
    return os.path.abspath("assets/models")


if __name__ == "__main__":
    out_dir = parse_out_dir()
    os.makedirs(out_dir, exist_ok=True)
    build_trishula(out_dir)
    build_sudarshana_chakra(out_dir)
    build_ghanta(out_dir)
    build_tamra_patra(out_dir)
    build_temple_pillar(out_dir)
    print(f"[build_astras] Complete -> {out_dir}")
