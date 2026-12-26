"""
ASTRA-SHESHA — Stylized Low-Poly Characters, Weapons & Environment Builder (Blender 5.2 LTS).

Exports story-accurate .glb assets matching AGENTS.md locked color palette:
  Characters (assets/models/characters/):
    - svaran.glb
    - maitreyi.glb
    - king_kalinga.glb
    - queen_vasuki.glb
    - senapati_rudra.glb
    - kala_varta.glb
    - bleeding_outcast.glb
    - acharya_dirghatamas.glb

  Weapons & Props (assets/models/):
    - khadga_khetaka.glb
    - pasha_noose.glb
    - agni_shakti_spear.glb
    - dhanush_bow.glb
    - arrow_golden.glb
    - sundial_altar.glb
    - stepwell_arch.glb
    - broken_tablet.glb

Usage:
  blender --background --python tools/blender/build_world_and_characters.py -- --out assets/models
"""

import math
import os
import sys
import bpy


PALETTE = {
    "CopperFlame": (0.784, 0.353, 0.169, 1.0),
    "MoltenGold": (0.957, 0.725, 0.259, 1.0),
    "VarunaDeep": (0.110, 0.365, 0.478, 1.0),
    "VayuMist": (0.561, 0.769, 0.788, 1.0),
    "ShaktiCrimson": (0.659, 0.118, 0.173, 1.0),
    "AshBone": (0.843, 0.808, 0.757, 1.0),
    "AbyssCharcoal": (0.086, 0.078, 0.098, 1.0),
    "LotusWhite": (1.0, 0.965, 0.898, 1.0),
    "SkinWarm": (0.62, 0.41, 0.29, 1.0),
    "SkinPale": (0.76, 0.72, 0.68, 1.0),
    "NagaEmerald": (0.12, 0.42, 0.28, 1.0),
    "SaffronAsh": (0.72, 0.45, 0.22, 1.0),
    "SteelIron": (0.28, 0.30, 0.34, 1.0),
    "DarkTeak": (0.24, 0.14, 0.09, 1.0),
}


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name: str, color, metallic=0.1, roughness=0.65, emission=0.0):
    mat = bpy.data.materials.new(name=name)
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = color
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
        if emission > 0.0 and "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = color
            bsdf.inputs["Emission Strength"].default_value = emission
    return mat


def add_prim(kind: str, loc, scale=(1, 1, 1), rot=(0, 0, 0), mat=None, name="Part", **kwargs):
    if kind == "cube":
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    elif kind == "cylinder":
        bpy.ops.mesh.primitive_cylinder_add(vertices=kwargs.get("v", 12), radius=kwargs.get("r", 0.5), depth=kwargs.get("d", 1.0), location=loc, rotation=rot)
    elif kind == "cone":
        bpy.ops.mesh.primitive_cone_add(vertices=kwargs.get("v", 12), radius1=kwargs.get("r1", 0.5), radius2=kwargs.get("r2", 0.0), depth=kwargs.get("d", 1.0), location=loc, rotation=rot)
    elif kind == "sphere":
        bpy.ops.mesh.primitive_uv_sphere_add(segments=kwargs.get("seg", 12), ring_count=kwargs.get("ring", 8), radius=kwargs.get("r", 0.5), location=loc, rotation=rot)
    elif kind == "torus":
        bpy.ops.mesh.primitive_torus_add(major_radius=kwargs.get("R", 0.5), minor_radius=kwargs.get("r", 0.08), major_segments=kwargs.get("mseg", 18), minor_segments=kwargs.get("nseg", 8), location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    if mat:
        obj.data.materials.append(mat)
    return obj


def export_glb(filepath: str):
    os.makedirs(os.path.dirname(filepath), exist_ok=True)
    bpy.ops.export_scene.gltf(
        filepath=filepath,
        export_format="GLB",
        use_selection=False,
        export_apply=True,
    )
    print(f"[build_world] Exported {filepath}")


def build_humanoid_base(skin_mat, robe_mat, trim_mat, hair_mat, scale_h=1.0, broad=1.0):
    # Legs / lower dhoti or saree skirt
    add_prim("cone", (0, 0, 0.48 * scale_h), (broad * 1.0, 0.85, 1.0), mat=robe_mat, r1=0.34, r2=0.22, d=0.96 * scale_h, v=10, name="LowerRobe")
    # Waist sash
    add_prim("torus", (0, 0, 0.94 * scale_h), (broad * 1.0, 0.82, 0.7), mat=trim_mat, R=0.23, r=0.055, name="WaistSash")
    # Torso
    add_prim("cylinder", (0, 0, 1.24 * scale_h), (broad * 1.0, 0.76, 1.0), mat=robe_mat, r=0.24, d=0.58 * scale_h, v=10, name="Torso")
    # Shoulders
    add_prim("sphere", (-0.28 * broad, 0, 1.44 * scale_h), (0.85, 0.85, 0.75), mat=skin_mat, r=0.11, name="ShoulderL")
    add_prim("sphere", (0.28 * broad, 0, 1.44 * scale_h), (0.85, 0.85, 0.75), mat=skin_mat, r=0.11, name="ShoulderR")
    # Arms
    add_prim("cylinder", (-0.33 * broad, 0.04, 1.18 * scale_h), mat=skin_mat, r=0.068, d=0.50 * scale_h, rot=(0.1, -0.14, 0), v=8, name="ArmL")
    add_prim("cylinder", (0.33 * broad, 0.06, 1.18 * scale_h), mat=skin_mat, r=0.068, d=0.50 * scale_h, rot=(0.12, 0.14, 0), v=8, name="ArmR")
    # Neck & Head
    add_prim("cylinder", (0, 0, 1.56 * scale_h), mat=skin_mat, r=0.085, d=0.12 * scale_h, v=8, name="Neck")
    add_prim("sphere", (0, 0, 1.72 * scale_h), (0.95, 1.0, 1.08), mat=skin_mat, r=0.18, seg=12, ring=10, name="Head")
    # Hair cap
    add_prim("sphere", (0, 0.03, 1.77 * scale_h), (1.02, 1.05, 0.86), mat=hair_mat, r=0.18, seg=12, ring=8, name="Hair")


def build_svaran(out_dir: str):
    reset_scene()
    skin = make_mat("SkinWarm", PALETTE["SkinWarm"], roughness=0.6)
    dhoti = make_mat("AshBone", PALETTE["AshBone"], roughness=0.78)
    copper = make_mat("CopperFlame", PALETTE["CopperFlame"], metallic=0.85, roughness=0.28, emission=0.35)
    gold = make_mat("MoltenGold", PALETTE["MoltenGold"], metallic=0.9, roughness=0.2, emission=1.8)
    hair = make_mat("AbyssCharcoal", PALETTE["AbyssCharcoal"], roughness=0.8)

    build_humanoid_base(skin, dhoti, copper, hair, scale_h=1.0, broad=0.95)
    # Flowing Uttariya scarf across shoulder & back
    add_prim("cube", (0.04, 0.18, 1.30), (0.52, 0.07, 0.72), rot=(0.28, 0.18, -0.35), mat=copper, name="Uttariya")
    # Glowing Tamra-Patra copper armguard bound to left forearm
    add_prim("cylinder", (-0.36, 0.07, 1.08), mat=copper, r=0.095, d=0.24, rot=(0.1, -0.14, 0), v=10, name="TamraPatra")
    add_prim("torus", (-0.36, 0.07, 1.08), mat=gold, R=0.098, r=0.015, rot=(math.radians(90), 0, 0), name="GlyphRing")
    # Topknot & headband
    add_prim("torus", (0, 0, 1.77), mat=copper, R=0.175, r=0.02, rot=(math.radians(82), 0, 0), name="Headband")
    add_prim("sphere", (0, 0.13, 1.92), mat=hair, r=0.075, name="Topknot")
    export_glb(os.path.join(out_dir, "characters", "svaran.glb"))


def build_maitreyi(out_dir: str):
    reset_scene()
    skin = make_mat("SkinWarm", PALETTE["SkinWarm"], roughness=0.6)
    crimson = make_mat("ShaktiCrimson", PALETTE["ShaktiCrimson"], roughness=0.68)
    gold = make_mat("MoltenGold", PALETTE["MoltenGold"], metallic=0.88, roughness=0.24, emission=0.6)
    hair = make_mat("AbyssCharcoal", PALETTE["AbyssCharcoal"], roughness=0.8)

    build_humanoid_base(skin, crimson, gold, hair, scale_h=0.94, broad=0.84)
    # Temple pallu drape
    add_prim("cube", (-0.06, 0.16, 1.24), (0.46, 0.06, 0.80), rot=(0.24, -0.15, 0.30), mat=gold, name="Drape")
    # Braid
    add_prim("cylinder", (0, 0.17, 1.38), mat=hair, r=0.045, d=0.52, rot=(0.15, 0, 0), v=8, name="Braid")
    # Floating cracked bronze bell emblem at her side
    add_prim("cone", (0.48, -0.14, 1.22), mat=gold, r1=0.15, r2=0.06, d=0.22, v=12, name="TempleBell")
    export_glb(os.path.join(out_dir, "characters", "maitreyi.glb"))


def build_king_kalinga(out_dir: str):
    reset_scene()
    skin = make_mat("SkinWarm", PALETTE["SkinWarm"], roughness=0.65)
    charred = make_mat("AbyssCharcoal", PALETTE["AbyssCharcoal"], roughness=0.75)
    copper = make_mat("CopperFlame", PALETTE["CopperFlame"], metallic=0.82, roughness=0.35, emission=1.1)
    hair = make_mat("DarkTeak", PALETTE["DarkTeak"], roughness=0.8)

    build_humanoid_base(skin, charred, copper, hair, scale_h=1.12, broad=1.12)
    # Jagged drought-scorched bronze crown
    add_prim("cylinder", (0, 0, 2.02), mat=copper, r=0.20, d=0.16, v=8, name="CrownBand")
    for i in range(6):
        ang = i * (2 * math.pi / 6)
        add_prim("cone", (math.cos(ang) * 0.17, math.sin(ang) * 0.17, 2.16), mat=copper, r1=0.045, d=0.18, v=4, name=f"Spike{i}")
    # Mantle
    add_prim("cone", (0, 0.24, 1.15), (1.3, 0.35, 1.0), mat=copper, r1=0.52, r2=0.24, d=1.45, v=8, name="Mantle")
    export_glb(os.path.join(out_dir, "characters", "king_kalinga.glb"))


def build_queen_vasuki(out_dir: str):
    reset_scene()
    skin = make_mat("SkinPale", PALETTE["SkinPale"], roughness=0.55)
    emerald = make_mat("NagaEmerald", PALETTE["NagaEmerald"], metallic=0.45, roughness=0.38, emission=0.4)
    varuna = make_mat("VarunaDeep", PALETTE["VarunaDeep"], metallic=0.5, roughness=0.32, emission=0.8)
    gold = make_mat("MoltenGold", PALETTE["MoltenGold"], metallic=0.9, roughness=0.22)

    build_humanoid_base(skin, emerald, gold, varuna, scale_h=1.16, broad=1.0)
    # Iconic Cobra Hood halo behind head
    add_prim("sphere", (0, 0.18, 2.02), (1.45, 0.28, 1.55), mat=emerald, r=0.34, name="NagaHood")
    for i in range(3):
        ang = math.radians(-30 + i * 30)
        add_prim("cone", (math.sin(ang) * 0.22, 0.12, 2.38), mat=gold, r1=0.04, d=0.24, rot=(0, -ang, 0), v=6, name=f"Crest{i}")
    # Swirling serpent coil ring around base
    add_prim("torus", (0, 0, 0.28), mat=varuna, R=0.72, r=0.11, name="SerpentCoil")
    export_glb(os.path.join(out_dir, "characters", "queen_vasuki.glb"))


def build_senapati_rudra(out_dir: str):
    reset_scene()
    skin = make_mat("SkinWarm", PALETTE["SkinWarm"], roughness=0.6)
    iron = make_mat("SteelIron", PALETTE["SteelIron"], metallic=0.88, roughness=0.32)
    gold = make_mat("MoltenGold", PALETTE["MoltenGold"], metallic=0.92, roughness=0.18, emission=1.4)
    crimson = make_mat("ShaktiCrimson", PALETTE["ShaktiCrimson"], roughness=0.7)

    build_humanoid_base(skin, iron, gold, iron, scale_h=1.22, broad=1.28)
    # Heavy pauldrons
    add_prim("sphere", (-0.42, 0, 1.78), (1.2, 1.1, 0.8), mat=iron, r=0.19, name="PauldronL")
    add_prim("sphere", (0.42, 0, 1.78), (1.2, 1.1, 0.8), mat=iron, r=0.19, name="PauldronR")
    # Helmet crest plume
    add_prim("cone", (0, 0.04, 2.38), (0.38, 1.1, 1.0), mat=gold, r1=0.14, d=0.38, rot=(-0.22, 0, 0), v=6, name="HelmetPlume")
    # Back war-banner cape
    add_prim("cube", (0, 0.28, 1.12), (0.86, 0.08, 1.65), rot=(0.12, 0, 0), mat=crimson, name="Cape")
    # Floating golden feather halo (Narayanastra)
    add_prim("torus", (0, 0.14, 2.02), mat=gold, R=0.58, r=0.025, rot=(math.radians(90), 0, 0), name="FeatherHalo")
    export_glb(os.path.join(out_dir, "characters", "senapati_rudra.glb"))


def build_kala_varta(out_dir: str):
    reset_scene()
    skin = make_mat("SkinPale", PALETTE["SkinPale"], roughness=0.55)
    crimson = make_mat("ShaktiCrimson", PALETTE["ShaktiCrimson"], metallic=0.35, roughness=0.36, emission=1.1)
    white = make_mat("LotusWhite", PALETTE["LotusWhite"], metallic=0.2, roughness=0.3, emission=1.4)
    gold = make_mat("MoltenGold", PALETTE["MoltenGold"], metallic=0.92, roughness=0.2)

    build_humanoid_base(skin, crimson, white, crimson, scale_h=1.15, broad=1.05)
    # False Kalki solar mirror halo
    add_prim("torus", (0, 0.18, 1.98), mat=gold, R=0.62, r=0.032, rot=(math.radians(90), 0, 0), name="MirrorHalo")
    for i in range(4):
        ang = i * (math.pi / 2)
        add_prim("cone", (math.cos(ang) * 0.72, 0.18, 1.98 + math.sin(ang) * 0.72), mat=white, r1=0.055, d=0.28, rot=(0, -ang + math.pi / 2, 0), v=4, name=f"Ray{i}")
    export_glb(os.path.join(out_dir, "characters", "kala_varta.glb"))


def build_bleeding_outcast(out_dir: str):
    reset_scene()
    ash = make_mat("AshBone", PALETTE["AshBone"], roughness=0.88)
    charcoal = make_mat("AbyssCharcoal", PALETTE["AbyssCharcoal"], roughness=0.82)
    wound = make_mat("ShaktiCrimson", PALETTE["ShaktiCrimson"], roughness=0.2, emission=3.5)

    build_humanoid_base(ash, charcoal, ash, charcoal, scale_h=1.30, broad=1.08)
    # Glowing cursed forehead wound / gem (Ashwatthama echo)
    add_prim("sphere", (0, -0.18, 2.26), mat=wound, r=0.075, name="ForeheadWound")
    # Floating fractured war-ring around torso
    add_prim("torus", (0, 0, 1.48), mat=wound, R=0.85, r=0.025, rot=(0.45, 0.35, 0), name="CurseRing")
    export_glb(os.path.join(out_dir, "characters", "bleeding_outcast.glb"))


def build_acharya_dirghatamas(out_dir: str):
    reset_scene()
    skin = make_mat("SkinPale", PALETTE["SkinPale"], roughness=0.65)
    saffron = make_mat("SaffronAsh", PALETTE["SaffronAsh"], roughness=0.78)
    cloth = make_mat("LotusWhite", PALETTE["LotusWhite"], roughness=0.6, emission=0.3)
    gold = make_mat("MoltenGold", PALETTE["MoltenGold"], metallic=0.92, roughness=0.18, emission=1.6)
    crimson = make_mat("ShaktiCrimson", PALETTE["ShaktiCrimson"], metallic=0.4, roughness=0.25, emission=2.6)

    build_humanoid_base(skin, saffron, cloth, cloth, scale_h=1.24, broad=1.06)
    # Blindfold across eyes
    add_prim("cube", (0, -0.15, 2.15), (0.34, 0.08, 0.07), mat=cloth, name="Blindfold")
    # Sage beard
    add_prim("cone", (0, -0.12, 1.88), (0.7, 0.65, 1.0), mat=cloth, r1=0.16, r2=0.02, d=0.42, rot=(math.radians(180), 0, 0), v=8, name="Beard")
    # Cedar-ash staff
    add_prim("cylinder", (0.58, -0.05, 1.25), mat=make_mat("DarkTeak", PALETTE["DarkTeak"]), r=0.04, d=2.5, v=8, name="Staff")
    # Orbiting Pashupatastra dying-star core
    add_prim("sphere", (-0.65, -0.25, 1.85), mat=crimson, r=0.18, name="PashupataCore")
    add_prim("torus", (0, 0.22, 2.10), mat=gold, R=0.76, r=0.03, rot=(math.radians(90), 0, 0), name="MandalaHalo")
    export_glb(os.path.join(out_dir, "characters", "acharya_dirghatamas.glb"))


def build_extra_weapons_and_props(out_dir: str):
    # Khadga & Khetaka
    reset_scene()
    gold = make_mat("MoltenGold", PALETTE["MoltenGold"], metallic=0.92, roughness=0.2, emission=1.2)
    copper = make_mat("CopperFlame", PALETTE["CopperFlame"], metallic=0.88, roughness=0.28, emission=0.8)
    steel = make_mat("SteelIron", PALETTE["SteelIron"], metallic=0.92, roughness=0.22)
    add_prim("cube", (0, 0, 0.65), (0.09, 0.025, 1.15), mat=steel, name="Blade")
    add_prim("cube", (0, 0, 0.06), (0.28, 0.06, 0.06), mat=gold, name="Guard")
    add_prim("cylinder", (0, 0, -0.14), mat=copper, r=0.035, d=0.34, v=8, name="Hilt")
    add_prim("cylinder", (0.48, 0, 0.25), (1, 1, 0.12), mat=gold, r=0.38, d=0.1, rot=(math.radians(90), 0, 0), v=16, name="Khetaka")
    export_glb(os.path.join(out_dir, "khadga_khetaka.glb"))

    # Pasha noose
    reset_scene()
    varuna = make_mat("VarunaDeep", PALETTE["VarunaDeep"], metallic=0.5, roughness=0.32, emission=0.9)
    gold = make_mat("MoltenGold", PALETTE["MoltenGold"], metallic=0.92, roughness=0.2, emission=1.2)
    add_prim("torus", (0, 0, 0.35), mat=varuna, R=0.34, r=0.045, name="NooseMain")
    add_prim("torus", (0, 0.08, 0.35), mat=gold, R=0.18, r=0.025, name="Knot")
    export_glb(os.path.join(out_dir, "pasha_noose.glb"))

    # Agni Shakti spear
    reset_scene()
    copper = make_mat("CopperFlame", PALETTE["CopperFlame"], metallic=0.88, roughness=0.28, emission=0.8)
    crimson = make_mat("ShaktiCrimson", PALETTE["ShaktiCrimson"], metallic=0.3, roughness=0.4, emission=1.5)
    add_prim("cylinder", (0, 0, 0.9), mat=copper, r=0.03, d=1.8, v=8, name="Shaft")
    add_prim("cone", (0, 0, 2.02), (0.85, 0.35, 1.0), mat=crimson, r1=0.13, d=0.68, v=6, name="SpearHead")
    export_glb(os.path.join(out_dir, "agni_shakti_spear.glb"))

    # Dhanush bow
    reset_scene()
    gold = make_mat("MoltenGold", PALETTE["MoltenGold"], metallic=0.92, roughness=0.2, emission=1.2)
    add_prim("torus", (0, 0, 0), (0.55, 1.0, 1.0), mat=gold, R=0.72, r=0.035, name="BowArc")
    export_glb(os.path.join(out_dir, "dhanush_bow.glb"))

    # Golden Narayanastra Arrow
    reset_scene()
    gold = make_mat("MoltenGold", PALETTE["MoltenGold"], metallic=0.92, roughness=0.2, emission=1.2)
    white = make_mat("LotusWhite", PALETTE["LotusWhite"], emission=2.2)
    add_prim("cylinder", (0, 0, 0), mat=gold, r=0.022, d=1.15, rot=(math.radians(90), 0, 0), v=6, name="ArrowShaft")
    add_prim("cone", (0, 0.65, 0), mat=white, r1=0.06, d=0.22, rot=(math.radians(-90), 0, 0), v=4, name="ArrowTip")
    export_glb(os.path.join(out_dir, "arrow_golden.glb"))

    # Sundial Altar (Chapter 5 dais)
    reset_scene()
    stone = make_mat("AshBone", PALETTE["AshBone"], roughness=0.9)
    gold = make_mat("MoltenGold", PALETTE["MoltenGold"], metallic=0.92, roughness=0.2, emission=1.2)
    copper = make_mat("CopperFlame", PALETTE["CopperFlame"], metallic=0.88, roughness=0.28, emission=0.8)
    charcoal = make_mat("AbyssCharcoal", PALETTE["AbyssCharcoal"], roughness=0.85)
    add_prim("cylinder", (0, 0, 0.25), mat=stone, r=4.2, d=0.5, v=24, name="DaisBase")
    add_prim("torus", (0, 0, 0.52), mat=gold, R=3.8, r=0.08, name="SundialRim")
    for i in range(12):
        ang = i * (2 * math.pi / 12)
        add_prim("cube", (math.cos(ang) * 3.2, math.sin(ang) * 3.2, 0.55), (0.55, 0.09, 0.08), rot=(0, 0, ang), mat=copper, name=f"Tick{i}")
    add_prim("cone", (0, 0.8, 1.65), (0.35, 1.2, 1.0), mat=charcoal, r1=0.55, d=2.6, rot=(0.35, 0, 0), v=6, name="Gnomon")
    export_glb(os.path.join(out_dir, "sundial_altar.glb"))

    # Stepwell Arch (Chapter 1)
    reset_scene()
    stone = make_mat("AshBone", PALETTE["AshBone"], roughness=0.9)
    copper = make_mat("CopperFlame", PALETTE["CopperFlame"], metallic=0.88, roughness=0.28, emission=0.8)
    add_prim("cube", (-1.8, 0, 2.0), (0.7, 0.8, 4.0), mat=stone, name="ArchL")
    add_prim("cube", (1.8, 0, 2.0), (0.7, 0.8, 4.0), mat=stone, name="ArchR")
    add_prim("cube", (0, 0, 4.1), (4.6, 0.95, 0.65), mat=copper, name="Lintel")
    export_glb(os.path.join(out_dir, "stepwell_arch.glb"))

    # Broken Copper Tablet (Prologue)
    reset_scene()
    copper = make_mat("CopperFlame", PALETTE["CopperFlame"], metallic=0.88, roughness=0.28, emission=0.8)
    gold = make_mat("MoltenGold", PALETTE["MoltenGold"], metallic=0.92, roughness=0.2, emission=1.2)
    add_prim("cube", (0, 0, 0.08), (0.9, 1.25, 0.14), mat=copper, name="Tablet")
    add_prim("cube", (0, 0.15, 0.16), (0.62, 0.06, 0.03), mat=gold, name="Line1")
    add_prim("cube", (0, -0.05, 0.16), (0.62, 0.06, 0.03), mat=gold, name="Line2")
    add_prim("cube", (-0.1, -0.25, 0.16), (0.42, 0.06, 0.03), mat=gold, name="Line3")
    export_glb(os.path.join(out_dir, "broken_tablet.glb"))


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
    os.makedirs(os.path.join(out_dir, "characters"), exist_ok=True)
    build_svaran(out_dir)
    build_maitreyi(out_dir)
    build_king_kalinga(out_dir)
    build_queen_vasuki(out_dir)
    build_senapati_rudra(out_dir)
    build_kala_varta(out_dir)
    build_bleeding_outcast(out_dir)
    build_acharya_dirghatamas(out_dir)
    build_extra_weapons_and_props(out_dir)
    print(f"[build_world] Complete -> {out_dir}")
