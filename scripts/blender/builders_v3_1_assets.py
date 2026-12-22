"""Builders for DeepForge Tycoon V3.1 PBR-Textured, UV-Unwrapped FBX Kit.

Covers:
  - Pickaxes T2..T6 (Plate 06; curved downward blades facing -Y -> Unity +Z)
  - Staged OreChunks: MoltenIngot, ForgedBlank, RuneInfused (Plate 12)
  - V3.1 Rocks: FrostStarCluster, CelestialPrismatic (Plate 07)
  - 6 New Staged Forge Machines w/ 1-level child pivots (Plate 12)
  - 2 Articulated Bosses: Boss_IceGolem, Boss_CalderaForgeQueen (Plate 05)
  - 7 Organic Biome & Architectural Props (Plates 01, 02, 11)
"""

import math
from mathutils import Euler, Vector

from asset_utils import MeshPartBuilder


def _add_beam(b: MeshPartBuilder, p0, p1, bot=(0.12, 0.12), top=(0.10, 0.10), mat="Mat_HammeredSteel", bevel=0.0):
    v0, v1 = Vector(p0), Vector(p1)
    delta = v1 - v0
    length = delta.length
    if length < 1e-4:
        return
    rot = delta.normalized().to_track_quat("Z", "Y").to_euler("XYZ")
    b.add_taper_box(
        bottom_size=bot,
        top_size=top,
        height=length,
        loc=tuple(v0),
        rot_deg=(math.degrees(rot.x), math.degrees(rot.y), math.degrees(rot.z)),
        mat=mat,
        bevel=bevel,
    )


def _add_hex_shard(b: MeshPartBuilder, base_loc, rot_deg, radius, shaft_h, tip_h, mat):
    eul = Euler((math.radians(rot_deg[0]), math.radians(rot_deg[1]), math.radians(rot_deg[2])), "XYZ")
    up_dir = eul.to_matrix() @ Vector((0, 0, 1))
    shaft_center = Vector(base_loc) + up_dir * (shaft_h * 0.5)
    tip_center = Vector(base_loc) + up_dir * (shaft_h + tip_h * 0.5)
    b.add_cone(radius, radius * 0.88, shaft_h, segments=6, loc=tuple(shaft_center), rot_deg=rot_deg, mat=mat)
    b.add_cone(radius * 0.88, 0.008, tip_h, segments=6, loc=tuple(tip_center), rot_deg=rot_deg, mat=mat)


def _add_conveyor_deck(b: MeshPartBuilder, length=3.00, mat_frame="Mat_HammeredSteel"):
    """Standard 3.0m belt deck at Z=0.42m with side rails and clear support legs."""
    b.add_box((1.24, length, 0.14), loc=(0, 0, 0.42), mat="Mat_DarkBelt")
    b.add_box((0.18, length, 0.30), loc=(-0.71, 0, 0.45), mat=mat_frame, bevel=0.015)
    b.add_box((0.18, length, 0.30), loc=(0.71, 0, 0.45), mat=mat_frame, bevel=0.015)
    for py in (-1.05, 1.05):
        b.add_box((1.44, 0.18, 0.344), loc=(0, py, 0.172), mat="Mat_ReinforcedSteel")


# ===========================================================================
# 1. PICKAXES T2..T6 (Plate 06 — Front Blade Facing -Y -> Unity +Z)
# ===========================================================================

def build_pickaxe_t2_stonewake(mats):
    """Tool_Pickaxe_T2_Stonewake.fbx (<650 tris, grip bottom Z=0)."""
    b = MeshPartBuilder("Tool_Pickaxe_T2_Stonewake", mats)
    # Timber shaft + bronze ferrules + leather grip bands
    b.add_cone(0.025, 0.022, 0.74, segments=8, loc=(0, 0, 0.37), mat="Mat_WeatheredTimber")
    for gz in (0.04, 0.14, 0.24, 0.56):
        b.add_cone(0.029, 0.029, 0.032, segments=8, loc=(0, 0, gz), mat="Mat_BronzeGold")
    b.add_box((0.062, 0.062, 0.035), loc=(0, 0, 0.018), mat="Mat_HammeredSteel", bevel=0.004)
    # Heavy carved stone hammer head + bronze collar straps
    b.add_box((0.095, 0.11, 0.12), loc=(0, 0, 0.68), mat="Mat_BronzeGold", bevel=0.008)
    # Front (-Y) curved pick spike
    b.add_taper_box((0.056, 0.060), (0.038, 0.042), 0.13, loc=(0, -0.04, 0.68), rot_deg=(98, 0, 0), mat="Mat_HammeredSteel", bevel=0.004)
    b.add_taper_box((0.038, 0.042), (0.010, 0.012), 0.13, loc=(0, -0.16, 0.66), rot_deg=(124, 0, 0), mat="Mat_HammeredSteel", bevel=0.003)
    # Back (+Y) heavy flat stonewake hammer block + rune accent
    b.add_box((0.11, 0.13, 0.125), loc=(0, 0.09, 0.685), mat="Mat_DeepSlate", bevel=0.012)
    b.add_box((0.118, 0.04, 0.05), loc=(0, 0.09, 0.685), mat="Mat_AmberTrim")
    return [b.build_object(snap_z_zero=True, uv_scale=1.8)]


def build_pickaxe_t3_cobalt_crystal(mats):
    """Tool_Pickaxe_T3_CobaltCrystal.fbx (<750 tris, grip bottom Z=0)."""
    b = MeshPartBuilder("Tool_Pickaxe_T3_CobaltCrystal", mats)
    b.add_cone(0.024, 0.021, 0.76, segments=8, loc=(0, 0, 0.38), mat="Mat_HammeredSteel")
    b.add_cone(0.028, 0.028, 0.24, segments=8, loc=(0, 0, 0.16), mat="Mat_DeepSlate")
    b.add_octahedron(0.045, loc=(0, 0, 0.03), scale=(0.9, 0.9, 1.3), mat="Mat_BioCrystal")
    # Faceted cobalt crystal hub
    b.add_octahedron(0.068, loc=(0, 0, 0.70), scale=(0.9, 1.0, 1.25), mat="Mat_BioCrystal")
    # Front (-Y) & Back (+Y) arched crystal blades
    _add_hex_shard(b, (0, -0.02, 0.70), (104, 0, 0), 0.036, 0.13, 0.12, "Mat_BioCrystal")
    _add_hex_shard(b, (0, 0.02, 0.70), (-104, 0, 0), 0.034, 0.12, 0.11, "Mat_CrystalEmissive")
    # Top spear spire & winged crystal fins
    _add_hex_shard(b, (0, 0, 0.72), (0, 0, 0), 0.028, 0.08, 0.10, "Mat_CobaltEmissive")
    _add_hex_shard(b, (0, -0.03, 0.72), (48, 0, 0), 0.020, 0.07, 0.06, "Mat_CrystalEmissive")
    _add_hex_shard(b, (0, 0.03, 0.72), (-48, 0, 0), 0.020, 0.07, 0.06, "Mat_CobaltEmissive")
    return [b.build_object(snap_z_zero=True, uv_scale=1.8)]


def build_pickaxe_t4_frostspire(mats):
    """Tool_Pickaxe_T4_Frostspire.fbx (<850 tris, grip bottom Z=0)."""
    b = MeshPartBuilder("Tool_Pickaxe_T4_Frostspire", mats)
    b.add_cone(0.024, 0.022, 0.78, segments=8, loc=(0, 0, 0.39), mat="Mat_GlacialIce")
    # Icy crescent knuckle guard along lower grip
    b.add_box((0.032, 0.055, 0.22), loc=(0, -0.042, 0.17), mat="Mat_GlacialIce", bevel=0.005)
    _add_hex_shard(b, (0, 0, 0.03), (180, 0, 0), 0.030, 0.04, 0.07, "Mat_BioCrystal")
    # Frost Star core socket
    b.add_octahedron(0.072, loc=(0, 0, 0.71), scale=(0.85, 1.0, 1.2), mat="Mat_FrostStar")
    # Broad glacial axe-pick blade facing -Y
    b.add_taper_box((0.040, 0.065), (0.014, 0.145), 0.18, loc=(0, -0.03, 0.71), rot_deg=(102, 0, 0), mat="Mat_GlacialIce", bevel=0.004)
    _add_hex_shard(b, (0, -0.15, 0.67), (126, 0, 0), 0.024, 0.05, 0.08, "Mat_FrostStar")
    # Back (+Y) sharp glacial pick spike & top spire
    _add_hex_shard(b, (0, 0.03, 0.71), (-108, 0, 0), 0.032, 0.12, 0.10, "Mat_GlacialIce")
    _add_hex_shard(b, (0, 0, 0.73), (0, 0, 0), 0.028, 0.08, 0.11, "Mat_FrostStar")
    return [b.build_object(snap_z_zero=True, uv_scale=1.8)]


def build_pickaxe_t5_abyssal_dragon(mats):
    """Tool_Pickaxe_T5_AbyssalDragon.fbx (<1,100 tris, grip bottom Z=0)."""
    b = MeshPartBuilder("Tool_Pickaxe_T5_AbyssalDragon", mats)
    # Twisted obsidian magma-veined spine shaft
    for i in range(5):
        z0 = 0.06 + i * 0.13
        ox = math.sin(i * 1.1) * 0.012
        b.add_taper_box((0.052, 0.052), (0.046, 0.046), 0.14, loc=(ox, 0, z0), rot_deg=(0, math.sin(i) * 6, i * 18), mat="Mat_VolcanicBasalt", bevel=0.005)
    _add_hex_shard(b, (0, 0, 0.05), (180, 0, 0), 0.028, 0.04, 0.07, "Mat_MagmaEmissive")

    # Dragon head cranium facing -Y (or roaring +Y while curved tail pick hooks -Y! Plate 06 shows dragon jaws forward-left, sweeping crimson pick tail right -> let's aim sharp dragon-tail pick blade -Y Unity forward!)
    b.add_box((0.095, 0.14, 0.11), loc=(0, 0.03, 0.72), mat="Mat_VolcanicBasalt", bevel=0.010)
    # Roaring upper snout & glowing magma lower jaw (+Y back counterweight)
    b.add_taper_box((0.075, 0.075), (0.040, 0.045), 0.12, loc=(0, 0.09, 0.74), rot_deg=(-82, 0, 0), mat="Mat_VolcanicBasalt", bevel=0.005)
    b.add_taper_box((0.060, 0.055), (0.030, 0.035), 0.10, loc=(0, 0.08, 0.67), rot_deg=(-112, 0, 0), mat="Mat_MagmaEmissive", bevel=0.004)
    # Glowing dragon eyes & swept horns
    for sx in (-0.048, 0.048):
        b.add_box((0.020, 0.030, 0.022), loc=(sx, 0.08, 0.745), mat="Mat_MagmaEmissive")
        _add_hex_shard(b, (sx * 0.9, 0.01, 0.76), (32, sx * -280, 0), 0.020, 0.08, 0.07, "Mat_CrimsonDynamite")

    # Sweeping hooked molten dragon-wing pick blade facing -Y (Unity +Z)
    b.add_taper_box((0.055, 0.072), (0.034, 0.050), 0.16, loc=(0, -0.04, 0.72), rot_deg=(96, 0, 0), mat="Mat_VolcanicBasalt", bevel=0.005)
    b.add_taper_box((0.034, 0.050), (0.008, 0.014), 0.16, loc=(0, -0.19, 0.69), rot_deg=(128, 0, 0), mat="Mat_MagmaEmissive", bevel=0.003)
    return [b.build_object(snap_z_zero=True, uv_scale=1.8)]


def build_pickaxe_t6_heavenly_relic(mats):
    """Tool_Pickaxe_T6_HeavenlyRelic.fbx (<1,200 tris, grip bottom Z=0)."""
    b = MeshPartBuilder("Tool_Pickaxe_T6_HeavenlyRelic", mats)
    # White-silver & bronze relic shaft
    b.add_cone(0.023, 0.020, 0.78, segments=8, loc=(0, 0, 0.39), mat="Mat_HammeredSteel")
    b.add_cone(0.028, 0.028, 0.06, segments=8, loc=(0, 0, 0.10), mat="Mat_BronzeGold")
    _add_hex_shard(b, (0, 0, 0.04), (180, 0, 0), 0.032, 0.04, 0.07, "Mat_CobaltEmissive")
    # Small winged pommel fins
    for sy in (-1, 1):
        b.add_taper_box((0.022, 0.045), (0.008, 0.018), 0.09, loc=(0, sy * 0.03, 0.08), rot_deg=(sy * -45, 0, 0), mat="Mat_BronzeGold")

    # Ornate golden crossguard + solar halo ring + prismatic gem core
    b.add_box((0.075, 0.095, 0.09), loc=(0, 0, 0.69), mat="Mat_BronzeGold", bevel=0.008)
    b.add_hollow_ring(outer_r=0.11, inner_r=0.084, height=0.024, segments=8, loc=(0, 0, 0.80), mat="Mat_BronzeGold")
    b.add_octahedron(0.055, loc=(0, 0, 0.81), scale=(0.65, 0.85, 1.35), mat="Mat_CelestialPrismatic")

    # Twin sweeping feathered golden-ivory wing blades (-Y front pick & +Y back wing)
    for sy, rot_base in ((-1, 95), (1, -95)):
        # Primary golden wing spine
        b.add_taper_box((0.048, 0.060), (0.022, 0.028), 0.16, loc=(0, sy * 0.04, 0.71), rot_deg=(rot_base, 0, 0), mat="Mat_BronzeGold", bevel=0.004)
        b.add_taper_box((0.024, 0.030), (0.006, 0.010), 0.14, loc=(0, sy * 0.18, 0.68), rot_deg=(rot_base - sy * 28, 0, 0), mat="Mat_ArcaneRuneMetal", bevel=0.003)
        # 2 layered feather fins fanning upward along wing
        for fz, lang in ((0.74, 68), (0.78, 48)):
            b.add_taper_box((0.024, 0.038), (0.008, 0.014), 0.14, loc=(0, sy * 0.07, fz), rot_deg=(sy * -lang, 0, 0), mat="Mat_TinOre", bevel=0.002)

    return [b.build_object(snap_z_zero=True, uv_scale=1.8)]


# ===========================================================================
# 2. STAGED ORE CHUNK FORMS (Plate 12 — <150 tris each, centered at (0,0,0))
# ===========================================================================

def build_ore_chunk_molten_ingot(mats):
    b = MeshPartBuilder("OreChunk_MoltenIngot", mats)
    b.add_taper_box((0.24, 0.36), (0.16, 0.28), 0.13, loc=(0, 0, -0.065), mat="Mat_MagmaEmissive", bevel=0.012)
    b.add_box((0.10, 0.20, 0.02), loc=(0, 0, 0.07), mat="Mat_AmberTrim")
    return [b.build_object(uv_scale=2.0)]


def build_ore_chunk_forged_blank(mats):
    """Stamped broadsword / forged weapon blank matching Plate 12 #3-#4."""
    b = MeshPartBuilder("OreChunk_ForgedBlank", mats)
    # Crossguard + tang + beveled broad blade pointing -Y
    b.add_box((0.20, 0.045, 0.045), loc=(0, 0.11, 0), mat="Mat_BronzeGold")
    b.add_box((0.045, 0.10, 0.032), loc=(0, 0.18, 0), mat="Mat_WeatheredTimber")
    b.add_box((0.11, 0.26, 0.036), loc=(0, -0.03, 0), mat="Mat_HammeredSteel")
    b.add_taper_box((0.11, 0.036), (0.015, 0.012), 0.14, loc=(0, -0.16, 0), rot_deg=(90, 0, 0), mat="Mat_HammeredSteel")
    return [b.build_object(uv_scale=2.0)]


def build_ore_chunk_rune_infused(mats):
    """Rune-etched masterwork blank matching Plate 12 #4-#5."""
    b = MeshPartBuilder("OreChunk_RuneInfused", mats)
    b.add_box((0.20, 0.048, 0.048), loc=(0, 0.11, 0), mat="Mat_ArcaneRuneMetal")
    b.add_box((0.046, 0.10, 0.034), loc=(0, 0.18, 0), mat="Mat_ArcaneRuneMetal")
    b.add_box((0.11, 0.26, 0.038), loc=(0, -0.03, 0), mat="Mat_ArcaneRuneMetal")
    b.add_box((0.04, 0.22, 0.046), loc=(0, -0.03, 0), mat="Mat_BioCrystal")
    b.add_taper_box((0.11, 0.038), (0.015, 0.012), 0.14, loc=(0, -0.16, 0), rot_deg=(90, 0, 0), mat="Mat_BioCrystal")
    return [b.build_object(uv_scale=2.0)]


# ===========================================================================
# 3. V3.1 ROCKS / ORES (Plate 07 — MinZ=0)
# ===========================================================================

def build_rock_frost_star_cluster(mats):
    """Rock_FrostStarCluster.fbx (<550 tris, Depth 2B icy frost star node)."""
    b = MeshPartBuilder("Rock_FrostStarCluster", mats)
    b.add_icosphere(1, 0.66, loc=(0, 0, 0.30), scale=(1.15, 1.10, 0.54), mat="Mat_DeepSlate", flatten_bottom_z=0.0)
    b.add_icosphere(1, 0.44, loc=(0.40, -0.22, 0.22), scale=(0.95, 0.90, 0.58), mat="Mat_GlacialIce", flatten_bottom_z=0.0)
    # Central 8-point radial Frost Star burst
    _add_hex_shard(b, (0, 0, 0.38), (0, 0, 0), 0.20, 0.95, 0.42, "Mat_FrostStar")
    for i in range(6):
        ang = math.radians(i * 60.0)
        rx = math.cos(ang) * 0.22
        ry = math.sin(ang) * 0.22
        tilt_x = math.sin(ang) * 34.0
        tilt_y = -math.cos(ang) * 34.0
        mat = "Mat_GlacialIce" if i % 2 == 0 else "Mat_FrostStar"
        _add_hex_shard(b, (rx, ry, 0.36), (tilt_x, tilt_y, i * 60.0), 0.14, 0.68, 0.30, mat)
    return [b.build_object(snap_z_zero=True, uv_scale=0.6)]


def build_rock_celestial_prismatic(mats):
    """Rock_CelestialPrismatic.fbx (<650 tris, ornate arcane pedestal + prismatic crystals)."""
    b = MeshPartBuilder("Rock_CelestialPrismatic", mats)
    # Ornate stepped rune pedestal base (Plate 07 bottom-right)
    b.add_taper_box((1.55, 1.55), (1.30, 1.30), 0.28, loc=(0, 0, 0.0), mat="Mat_ArcaneRuneMetal", bevel=0.03)
    b.add_taper_box((1.22, 1.22), (1.02, 1.02), 0.18, loc=(0, 0, 0.28), mat="Mat_BronzeGold", bevel=0.02)
    b.add_box((0.92, 0.92, 0.08), loc=(0, 0, 0.48), mat="Mat_DeepSlate")
    # 5 glowing prismatic hexagonal spires
    spires = [
        ((0.0, 0.0, 0.50), (0, 0, 0), 0.22, 1.05, 0.42, "Mat_CelestialPrismatic"),
        ((-0.24, -0.14, 0.48), (18, -20, 15), 0.15, 0.72, 0.30, "Mat_BioCrystal"),
        ((0.24, -0.12, 0.48), (16, 22, -12), 0.16, 0.76, 0.32, "Mat_UnobtainiumEmissive"),
        ((-0.16, 0.24, 0.48), (-22, -16, 25), 0.14, 0.66, 0.28, "Mat_CelestialPrismatic"),
        ((0.20, 0.22, 0.48), (-20, 18, -20), 0.14, 0.64, 0.26, "Mat_BioCrystal"),
    ]
    for loc, rot, r, sh, th, mat in spires:
        _add_hex_shard(b, loc, rot, r, sh, th, mat)
    return [b.build_object(snap_z_zero=True, uv_scale=0.6)]


# ===========================================================================
# 4. STAGED FORGE MACHINES (Plate 12 — 1-level child pivots, localRot=(0,0,0))
# ===========================================================================

def build_machine_ore_washer(mats):
    """Machine_OreWasher.fbx (<1,300 tris, children Washer_DrumL & Washer_DrumR)."""
    root = MeshPartBuilder("Machine_OreWasher", mats)
    _add_conveyor_deck(root, 3.00, "Mat_HammeredSteel")
    # Water basin tray & cyan mist strip
    root.add_box((1.16, 1.70, 0.05), loc=(0, 0, 0.50), mat="Mat_CobaltEmissive")
    # Side steel arch columns + pressure dial gauge on -X
    for sx in (-0.92, 0.92):
        root.add_box((0.34, 1.95, 1.80), loc=(sx, 0, 0.90), mat="Mat_HammeredSteel", bevel=0.025)
        root.add_box((0.38, 1.35, 0.14), loc=(sx, 0, 1.15), mat="Mat_CobaltEmissive")
    root.add_cone(0.22, 0.22, 0.10, segments=8, loc=(-1.12, -0.35, 0.95), rot_deg=(0, 90, 0), mat="Mat_BronzeGold")
    # Overhead wash arch + 4 spray nozzles
    root.add_box((2.18, 2.05, 0.42), loc=(0, 0, 1.98), mat="Mat_HammeredSteel", bevel=0.03)
    for nx in (-0.36, 0.36):
        for ny in (-0.42, 0.42):
            root.add_cone(0.06, 0.12, 0.20, segments=6, loc=(nx, ny, 1.66), mat="Mat_CobaltEmissive")
    obj_root = root.build_object(snap_z_zero=True, uv_scale=0.45)

    # Articulated counter-rotating toothed crusher drums straddling conveyor centerline
    drums = []
    for name, sx in (("Washer_DrumL", 1), ("Washer_DrumR", -1)):
        drum = MeshPartBuilder(name, mats)
        drum.add_cone(0.24, 0.24, 1.25, segments=8, loc=(0, 0, 0), rot_deg=(90, 0, 0), mat="Mat_ReinforcedSteel")
        for i in range(6):
            ang = math.radians(i * 60.0)
            drum.add_box((0.10, 1.12, 0.10), loc=(math.cos(ang) * 0.25, 0, math.sin(ang) * 0.25), rot_deg=(0, i * 60.0, 0), mat="Mat_HammeredSteel")
        obj_d = drum.build_object(location=(sx * 0.36, 0.0, 0.78), apply_location=False, uv_scale=0.6)
        obj_d.parent = obj_root
        drums.append(obj_d)
    return [obj_root] + drums


def build_machine_blast_smelter(mats):
    """Machine_BlastSmelter.fbx (<1,500 tris, child Smelter_Bellows)."""
    root = MeshPartBuilder("Machine_BlastSmelter", mats)
    _add_conveyor_deck(root, 3.00, "Mat_HammeredSteel")
    # Heavy stone/steel furnace arch walls
    for sx in (-0.96, 0.96):
        root.add_box((0.52, 2.40, 1.75), loc=(sx, 0, 0.875), mat="Mat_DeepSlate", bevel=0.03)
    root.add_box((2.44, 2.45, 0.80), loc=(0, 0, 1.92), mat="Mat_HammeredSteel", bevel=0.035)
    # Molten glowing hearth mouth front/back & inner glow
    for fy in (-1.24, 1.24):
        root.add_box((1.32, 0.12, 0.20), loc=(0, fy, 1.46), mat="Mat_MagmaEmissive", bevel=0.015)
    root.add_box((1.16, 2.10, 0.12), loc=(0, 0, 1.42), mat="Mat_MagmaEmissive")
    # Tapered brick/steel chimney stack
    root.add_taper_box((1.08, 1.08), (0.76, 0.76), 0.75, loc=(0, 0, 2.28), mat="Mat_DeepSlate", bevel=0.03)
    root.add_box((0.88, 0.88, 0.14), loc=(0, 0, 3.02), mat="Mat_HammeredSteel", bevel=0.02)
    obj_root = root.build_object(snap_z_zero=True, uv_scale=0.45)

    # Articulated side Smelter_Bellows on +X Blender (-X Unity) hinged at nozzle
    bel = MeshPartBuilder("Smelter_Bellows", mats)
    bel.add_box((0.18, 0.18, 0.18), loc=(0, 0, 0), mat="Mat_BronzeGold")
    bel.add_taper_box((0.26, 0.34), (0.72, 0.96), 0.85, loc=(0.45, 0, 0.12), rot_deg=(0, 90, 0), mat="Mat_WeatheredTimber")
    bel.add_box((0.14, 1.02, 0.78), loc=(0.88, 0, 0.12), mat="Mat_BronzeGold", bevel=0.015)
    obj_bel = bel.build_object(location=(1.12, 0.0, 0.78), apply_location=False, uv_scale=0.6)
    obj_bel.parent = obj_root
    return [obj_root, obj_bel]


def build_machine_forge_press(mats):
    """Machine_ForgePress.fbx (<1,550 tris, child Press_Ram)."""
    root = MeshPartBuilder("Machine_ForgePress", mats)
    _add_conveyor_deck(root, 3.00, "Mat_HammeredSteel")
    # Heavy anvil die block integrated in belt middle
    root.add_box((1.16, 0.86, 0.24), loc=(0, 0, 0.48), mat="Mat_ReinforcedSteel", bevel=0.02)
    # 4 heavy hydraulic columns + top crown beam
    for sx in (-0.96, 0.96):
        for sy in (-0.65, 0.65):
            root.add_cone(0.14, 0.14, 2.35, segments=8, loc=(sx, sy, 1.175), mat="Mat_HammeredSteel")
        root.add_box((0.46, 1.75, 0.32), loc=(sx, 0, 0.16), mat="Mat_ReinforcedSteel", bevel=0.02)
    root.add_box((2.40, 1.75, 0.48), loc=(0, 0, 2.48), mat="Mat_HammeredSteel", bevel=0.03)
    # Upper hydraulic cylinder housing
    root.add_cone(0.42, 0.42, 0.62, segments=8, loc=(0, 0, 2.86), mat="Mat_BronzeGold")
    obj_root = root.build_object(snap_z_zero=True, uv_scale=0.45)

    # Articulated vertical Press_Ram (pivot at Z=1.55, slams down -0.45 in Z)
    ram = MeshPartBuilder("Press_Ram", mats)
    ram.add_cone(0.18, 0.18, 1.05, segments=8, loc=(0, 0, 0.45), mat="Mat_TinOre")
    ram.add_box((1.08, 0.78, 0.36), loc=(0, 0, -0.18), mat="Mat_HammeredSteel", bevel=0.025)
    ram.add_box((0.92, 0.62, 0.08), loc=(0, 0, -0.38), mat="Mat_BronzeGold")
    obj_ram = ram.build_object(location=(0.0, 0.0, 1.55), apply_location=False, uv_scale=0.5)
    obj_ram.parent = obj_root
    return [obj_root, obj_ram]


def build_machine_cryo_rune_infuser(mats):
    """Machine_CryoRuneInfuser.fbx (<1,600 tris, child Infuser_Emitter)."""
    root = MeshPartBuilder("Machine_CryoRuneInfuser", mats)
    _add_conveyor_deck(root, 3.00, "Mat_HammeredSteel")
    # Frosted icy base collars & twin cryo-coolant tanks
    for sx in (-1.04, 1.04):
        root.add_box((0.52, 1.40, 0.32), loc=(sx, 0, 0.16), mat="Mat_GlacialIce", bevel=0.02)
        root.add_box((0.36, 0.90, 1.85), loc=(sx * 0.88, 0, 1.08), mat="Mat_HammeredSteel", bevel=0.02)
        # External glass cryo-cylinder tank
        root.add_cone(0.24, 0.24, 1.15, segments=8, loc=(sx * 1.24, 0, 1.05), mat="Mat_GlacialIce")
        root.add_cone(0.27, 0.27, 0.14, segments=8, loc=(sx * 1.24, 0, 0.44), mat="Mat_HammeredSteel")
        root.add_cone(0.27, 0.27, 0.14, segments=8, loc=(sx * 1.24, 0, 1.64), mat="Mat_HammeredSteel")
    # Top arcane rune arch beam
    root.add_box((2.40, 0.96, 0.44), loc=(0, 0, 2.15), mat="Mat_ArcaneRuneMetal", bevel=0.03)
    obj_root = root.build_object(snap_z_zero=True, uv_scale=0.45)

    # Articulated Infuser_Emitter child rotating overhead (sharp crystal tip pointing DOWN -Z!)
    em = MeshPartBuilder("Infuser_Emitter", mats)
    em.add_hollow_ring(outer_r=0.46, inner_r=0.28, height=0.14, segments=8, loc=(0, 0, -0.07), mat="Mat_ArcaneRuneMetal")
    em.add_cone(0.06, 0.26, 0.32, segments=8, loc=(0, 0, -0.22), mat="Mat_BioCrystal")
    obj_em = em.build_object(location=(0.0, 0.0, 1.86), apply_location=False, uv_scale=0.6)
    obj_em.parent = obj_root
    return [obj_root, obj_em]


def build_machine_quantum_duplicator(mats):
    """Machine_QuantumDuplicator.fbx (<1,450 tris, child Duplicator_Prism)."""
    root = MeshPartBuilder("Machine_QuantumDuplicator", mats)
    _add_conveyor_deck(root, 3.00, "Mat_ArcaneRuneMetal")
    for sx in (-0.98, 0.98):
        root.add_box((0.44, 1.95, 2.00), loc=(sx, 0, 1.00), mat="Mat_ArcaneRuneMetal", bevel=0.025)
        root.add_box((0.48, 0.32, 0.90), loc=(sx, 0, 1.22), mat="Mat_BioCrystal", bevel=0.015)
    root.add_box((2.38, 0.72, 0.38), loc=(0, 0, 2.06), mat="Mat_HammeredSteel", bevel=0.03)
    obj_root = root.build_object(snap_z_zero=True, uv_scale=0.45)

    prism = MeshPartBuilder("Duplicator_Prism", mats)
    prism.add_octahedron(0.36, loc=(0, 0, 0), scale=(0.85, 0.85, 1.45), mat="Mat_UnobtainiumEmissive")
    prism.add_hollow_ring(outer_r=0.50, inner_r=0.40, height=0.07, segments=8, loc=(0, 0, -0.035), mat="Mat_BioCrystal")
    obj_prism = prism.build_object(location=(0.0, 0.0, 1.36), apply_location=False, uv_scale=0.8)
    obj_prism.parent = obj_root
    return [obj_root, obj_prism]


def build_machine_turbo_roller(mats):
    """Machine_TurboRoller.fbx (<700 tris, 3.0m boosted heat-sustaining conveyor)."""
    b = MeshPartBuilder("Machine_TurboRoller", mats)
    _add_conveyor_deck(b, 3.00, "Mat_HammeredSteel")
    # 7 steel rollers across deck
    for ry in (-1.20, -0.80, -0.40, 0.0, 0.40, 0.80, 1.20):
        b.add_cone(0.065, 0.065, 1.18, segments=6, loc=(0, ry, 0.48), rot_deg=(0, 90, 0), mat="Mat_TinOre")
    # Flanking glowing amber induction heating coils
    for sx in (-0.86, 0.86):
        for cy in (-0.90, -0.45, 0.0, 0.45, 0.90):
            b.add_cone(0.11, 0.11, 0.18, segments=8, loc=(sx, cy, 0.52), rot_deg=(90, 0, 0), mat="Mat_MagmaEmissive")
    return [b.build_object(snap_z_zero=True, uv_scale=0.45)]


# ===========================================================================
# 5. TWO ARTICULATED BOSSES (Plate 05 — Facing -Y -> Unity +Z, 1-level children)
# ===========================================================================

def build_boss_ice_golem(mats):
    """Boss_IceGolem.fbx (2.8x3.6x2.2m, <3,500 tris, Frostspire Warden)."""
    root = MeshPartBuilder("Boss_IceGolem", mats)
    root.add_taper_box((1.15, 0.72), (1.02, 0.64), 0.34, loc=(0, 0.0, 1.10), mat="Mat_DeepSlate", bevel=0.02)
    root.add_box((0.46, 0.68, 0.42), loc=(0, -0.10, 1.12), mat="Mat_GlacialIce", bevel=0.02)
    obj_root = root.build_object(uv_scale=0.45)

    # Legs (Left=+X Blender -> -X Unity, Right=-X Blender -> +X Unity)
    legs = []
    hip_z = 1.22
    for name, sx in (("IceGolem_LeftLeg", 1), ("IceGolem_RightLeg", -1)):
        leg = MeshPartBuilder(name, mats)
        leg.add_box((0.54, 0.56, 0.44), loc=(0, 0, -0.12), mat="Mat_DeepSlate", bevel=0.02)
        leg.add_taper_box((0.46, 0.50), (0.56, 0.56), 0.62, loc=(0, 0, -0.94), mat="Mat_GlacialIce", bevel=0.02)
        leg.add_taper_box((0.62, 0.80), (0.50, 0.64), 0.30, loc=(0, -0.06, -hip_z), mat="Mat_DeepSlate", bevel=0.02)
        obj_l = leg.build_object(location=(sx * 0.54, 0.0, hip_z), apply_location=False, uv_scale=0.45)
        obj_l.parent = obj_root
        legs.append(obj_l)

    # Torso + Spiked Ice Pauldrons + Helm + Frost Star Chest Weakpoint
    torso = MeshPartBuilder("IceGolem_Torso", mats)
    torso.add_taper_box((1.05, 0.70), (1.68, 1.00), 1.22, loc=(0, 0, 0.0), mat="Mat_DeepSlate", bevel=0.03)
    # Armored chest plates flanking Frost Star weakpoint
    for sx in (-0.48, 0.48):
        torso.add_box((0.54, 0.24, 0.62), loc=(sx, -0.44, 0.72), rot_deg=(0, sx * -12, 0), mat="Mat_GlacialIce", bevel=0.02)
    # Glowing Frost Star chest weakpoint (-Y facing player!)
    torso.add_octahedron(0.28, loc=(0, -0.52, 0.74), scale=(1.1, 0.55, 1.1), mat="Mat_FrostStar")
    for i in range(6):
        ang = math.radians(i * 60.0)
        torso.add_taper_box((0.10, 0.10), (0.02, 0.02), 0.30, loc=(math.cos(ang) * 0.14, -0.54, 0.74 + math.sin(ang) * 0.14), rot_deg=(0, math.degrees(ang) - 90, 0), mat="Mat_BioCrystal")
    # Spiked ice shoulder pauldrons
    for sx in (-1, 1):
        torso.add_taper_box((0.62, 0.68), (0.42, 0.50), 0.44, loc=(sx * 0.98, 0, 0.92), rot_deg=(0, sx * -16, 0), mat="Mat_GlacialIce", bevel=0.02)
        _add_hex_shard(torso, (sx * 1.02, 0, 1.32), (0, sx * 22, 0), 0.15, 0.48, 0.24, "Mat_FrostStar")
    # Dorsal spine ice ridge (+Y)
    for pz in (0.35, 0.68, 1.00):
        _add_hex_shard(torso, (0, 0.46, pz), (-55, 0, 0), 0.14, 0.32, 0.18, "Mat_GlacialIce")
    # Visored ice helm + glowing cyan eyes (-Y)
    torso.add_box((0.58, 0.54, 0.52), loc=(0, -0.14, 1.44), mat="Mat_GlacialIce", bevel=0.025)
    torso.add_box((0.62, 0.18, 0.16), loc=(0, -0.36, 1.52), mat="Mat_DeepSlate")
    for ex in (-0.14, 0.14):
        torso.add_box((0.12, 0.08, 0.08), loc=(ex, -0.43, 1.46), mat="Mat_FrostStar")
    _add_hex_shard(torso, (0, -0.10, 1.70), (10, 0, 0), 0.14, 0.28, 0.18, "Mat_FrostStar")
    obj_torso = torso.build_object(location=(0.0, 0.0, 1.36), apply_location=False, uv_scale=0.45)
    obj_torso.parent = obj_root

    # Floating Glacial Shard Halo behind shoulders (1-level child)
    halo = MeshPartBuilder("IceGolem_Halo", mats)
    for i in range(7):
        ang = math.radians(-75.0 + i * 25.0)
        hx = math.sin(ang) * 1.15
        hz = math.cos(ang) * 0.72
        _add_hex_shard(halo, (hx, 0.0, hz), (0, -math.degrees(ang), 0), 0.10, 0.26, 0.16, "Mat_FrostStar")
    obj_halo = halo.build_object(location=(0.0, 0.28, 2.85), apply_location=False, uv_scale=0.6)
    obj_halo.parent = obj_root

    # Twin Ice Hammer Arms (1-level children at shoulder joints)
    arms = []
    for name, sx in (("IceGolem_LeftArmHammer", 1), ("IceGolem_RightArmHammer", -1)):
        arm = MeshPartBuilder(name, mats)
        arm.add_octahedron(0.28, loc=(0, 0, 0), mat="Mat_DeepSlate")
        _add_beam(arm, (0, 0, 0), (sx * 0.08, -0.10, -0.58), (0.32, 0.32), (0.30, 0.30), mat="Mat_DeepSlate")
        _add_beam(arm, (sx * 0.08, -0.10, -0.58), (0.0, -0.32, -1.16), (0.36, 0.36), (0.44, 0.44), mat="Mat_GlacialIce")
        # Massive faceted glacial warhammer fist at end
        arm.add_box((0.64, 0.72, 0.60), loc=(0.0, -0.38, -1.32), mat="Mat_GlacialIce", bevel=0.04)
        arm.add_octahedron(0.24, loc=(0.0, -0.74, -1.32), scale=(0.8, 0.5, 0.8), mat="Mat_FrostStar")
        obj_a = arm.build_object(location=(sx * 1.06, 0.0, 2.34), apply_location=False, uv_scale=0.45)
        obj_a.parent = obj_root
        arms.append(obj_a)

    return [obj_root] + legs + [obj_torso, obj_halo] + arms


def build_boss_caldera_forge_queen(mats):
    """Boss_CalderaForgeQueen.fbx (4.2x3.2x4.2m, <4,500 tris, Depth 3 Boss)."""
    root = MeshPartBuilder("Boss_CalderaForgeQueen", mats)
    root.add_taper_box((1.50, 1.80), (1.30, 1.60), 0.38, loc=(0, 0.10, 0.72), mat="Mat_VolcanicBasalt", bevel=0.03)
    root.add_box((0.90, 1.10, 0.14), loc=(0, 0.10, 0.68), mat="Mat_MagmaEmissive")
    obj_root = root.build_object(uv_scale=0.35)

    # Queen_Thorax (anterior head/thorax facing -Y Unity +Z)
    thorax = MeshPartBuilder("Queen_Thorax", mats)
    thorax.add_taper_box((1.28, 1.10), (1.00, 0.90), 0.82, loc=(0, -0.25, -0.25), mat="Mat_HammeredSteel", bevel=0.03)
    thorax.add_box((0.98, 0.68, 0.58), loc=(0, -0.72, 0.02), mat="Mat_VolcanicBasalt", bevel=0.025)
    # Glowing cyan/amber multi-eyes facing -Y + fierce lower fangs
    for ex, ez, sz in ((-0.26, 0.12, 0.16), (0.26, 0.12, 0.16), (-0.14, 0.02, 0.09), (0.14, 0.02, 0.09)):
        thorax.add_box((sz, 0.08, sz * 0.75), loc=(ex, -1.07, ez), mat="Mat_CobaltEmissive")
    for fx in (-0.22, 0.22):
        _add_beam(thorax, (fx, -1.00, -0.18), (fx * 0.6, -1.24, -0.34), (0.10, 0.10), (0.02, 0.02), mat="Mat_MagmaEmissive")
    obj_thorax = thorax.build_object(location=(0.0, -0.58, 1.16), apply_location=False, uv_scale=0.45)
    obj_thorax.parent = obj_root

    # Queen_CrucibleCore (massive rotating cauldron abdomen weakpoint!)
    core = MeshPartBuilder("Queen_CrucibleCore", mats)
    core.add_cone(1.08, 1.24, 1.25, segments=10, loc=(0, 0, 0.0), mat="Mat_VolcanicBasalt")
    core.add_hollow_ring(outer_r=1.32, inner_r=0.96, height=0.22, segments=10, loc=(0, 0, 0.58), mat="Mat_HammeredSteel")
    # Glowing open molten furnace mouth on top + rear brass forge gears
    core.add_cone(0.95, 0.95, 0.12, segments=10, loc=(0, 0, 0.60), mat="Mat_MagmaEmissive")
    core.add_cone(0.55, 0.55, 0.08, segments=8, loc=(0, 0, 0.66), mat="Mat_AmberTrim")
    # Rear glowing gear core weakpoint face (+Y & sides)
    for gx, gy, gz, rx in ((0, 1.16, 0.0, 90), (-0.75, 0.85, -0.1, 45), (0.75, 0.85, -0.1, -45)):
        core.add_cone(0.38, 0.38, 0.16, segments=8, loc=(gx, gy, gz), rot_deg=(rx, 0, 0), mat="Mat_ArcaneRuneMetal")
        core.add_cone(0.22, 0.22, 0.18, segments=8, loc=(gx, gy, gz), rot_deg=(rx, 0, 0), mat="Mat_MagmaEmissive")
    # 4 vertical exhaust chimneys around cauldron rim
    for deg in (45, 135, 225, 315):
        rad = math.radians(deg)
        core.add_cone(0.14, 0.10, 0.65, segments=6, loc=(math.cos(rad) * 1.12, math.sin(rad) * 1.12, 0.82), mat="Mat_HammeredSteel")
    obj_core = core.build_object(location=(0.0, 0.72, 1.68), apply_location=False, uv_scale=0.45)
    obj_core.parent = obj_root

    # Queen_PincerLeft & Queen_PincerRight
    pincers = []
    for name, sx in (("Queen_PincerLeft", 1), ("Queen_PincerRight", -1)):
        pin = MeshPartBuilder(name, mats)
        pin.add_octahedron(0.22, loc=(0, 0, 0), mat="Mat_HammeredSteel")
        _add_beam(pin, (0, 0, 0), (sx * 0.28, -0.45, -0.18), (0.26, 0.26), (0.24, 0.24), mat="Mat_HammeredSteel")
        _add_beam(pin, (sx * 0.28, -0.45, -0.18), (sx * 0.05, -0.95, -0.30), (0.30, 0.30), (0.22, 0.22), mat="Mat_VolcanicBasalt")
        # Dual heated claw blades
        _add_beam(pin, (sx * 0.05, -0.95, -0.30), (sx * -0.18, -1.42, -0.26), (0.16, 0.22), (0.04, 0.08), mat="Mat_MagmaEmissive")
        _add_beam(pin, (sx * 0.18, -0.92, -0.30), (sx * 0.04, -1.38, -0.34), (0.14, 0.18), (0.04, 0.06), mat="Mat_HammeredSteel")
        obj_p = pin.build_object(location=(sx * 0.86, -1.02, 0.96), apply_location=False, uv_scale=0.5)
        obj_p.parent = obj_root
        pincers.append(obj_p)

    # Queen_LegsLeft & Queen_LegsRight (3 hydraulic legs per side planted at Z=0)
    legs = []
    hip_z = 1.05
    for name, sx in (("Queen_LegsLeft", 1), ("Queen_LegsRight", -1)):
        lg = MeshPartBuilder(name, mats)
        leg_specs = [
            ((1.35, -0.82), (1.05, -0.62, 0.42), (0.0, -0.45, 0.0)),
            ((1.55, 0.08), (1.18, 0.06, 0.48), (0.0, 0.06, 0.02)),
            ((1.32, 0.95), (1.02, 0.72, 0.40), (0.0, 0.55, 0.0)),
        ]
        for (fx, fy), (kx, ky, kz), (hx, hy, hz) in leg_specs:
            foot_pt = (sx * fx, fy, -hip_z + 0.04)
            knee_pt = (sx * kx, ky, kz)
            hip_pt = (hx, hy, hz)
            _add_beam(lg, hip_pt, knee_pt, (0.24, 0.24), (0.20, 0.20), mat="Mat_HammeredSteel")
            _add_beam(lg, knee_pt, foot_pt, (0.20, 0.20), (0.08, 0.08), mat="Mat_VolcanicBasalt")
            lg.add_octahedron(0.14, loc=knee_pt, mat="Mat_MagmaEmissive")
            lg.add_taper_box((0.14, 0.14), (0.04, 0.04), 0.16, loc=(sx * fx, fy, -hip_z), mat="Mat_MagmaEmissive")
        obj_lg = lg.build_object(location=(sx * 0.82, 0.15, hip_z), apply_location=False, uv_scale=0.45)
        obj_lg.parent = obj_root
        legs.append(obj_lg)

    return [obj_root, obj_thorax, obj_core] + pincers + legs


# ===========================================================================
# 6. ORGANIC BIOME & ARCHITECTURAL PROPS (Plates 01, 02, 11)
# ===========================================================================

def build_env_cave_rib_section(mats):
    """Env_CaveRibSection.fbx (<550 tris, 11m wide x 7m high x 4m deep open cave arch curving INWARD)."""
    b = MeshPartBuilder("Env_CaveRibSection", mats)
    for sx in (-1, 1):
        # Angled faceted cave walls curving INWARD toward crown (-sx around +Y tilts +Z toward center X=0!)
        b.add_taper_box((2.40, 4.00), (1.80, 3.80), 3.80, loc=(sx * 4.70, 0, 0), rot_deg=(0, -sx * 12, 0), mat="Mat_DeepSlate", bevel=0.06)
        b.add_taper_box((2.20, 3.80), (1.60, 3.60), 3.20, loc=(sx * 3.95, 0, 3.45), rot_deg=(0, -sx * 34, 0), mat="Mat_DeepSlate", bevel=0.05)
        # Timber mine rib post + angled knee brace
        b.add_box((0.36, 0.36, 5.20), loc=(sx * 3.55, 0, 2.60), mat="Mat_WeatheredTimber")
        _add_beam(b, (sx * 3.50, 0, 4.20), (sx * 1.90, 0, 5.85), (0.28, 0.28), (0.28, 0.28), mat="Mat_WeatheredTimber")
    # Overhead cave rock crown + timber collar beam
    b.add_taper_box((6.20, 3.90), (4.60, 3.60), 1.35, loc=(0, 0, 5.85), mat="Mat_DeepSlate", bevel=0.06)
    b.add_box((5.20, 0.38, 0.38), loc=(0, 0, 5.85), mat="Mat_WeatheredTimber")
    return [b.build_object(snap_z_zero=True, uv_scale=0.25)]


def build_env_minecart_rail_segment(mats):
    """Env_MinecartRailSegment.fbx (<260 tris, 4.0m long track along Y, MinZ=0)."""
    b = MeshPartBuilder("Env_MinecartRailSegment", mats)
    for ty in (-1.60, -0.80, 0.0, 0.80, 1.60):
        b.add_box((1.55, 0.22, 0.10), loc=(0, ty, 0.05), mat="Mat_WeatheredTimber")
    for sx in (-0.54, 0.54):
        b.add_box((0.10, 4.00, 0.12), loc=(sx, 0, 0.16), mat="Mat_HammeredSteel")
    return [b.build_object(snap_z_zero=True, uv_scale=0.5)]


def build_env_frozen_gate_arch(mats):
    """Env_FrozenGateArch.fbx (<600 tris, 8m wide x 5.8m high + child FrozenGate_Seal)."""
    arch = MeshPartBuilder("Env_FrozenGateArch", mats)
    for sx in (-1, 1):
        arch.add_taper_box((1.65, 2.40), (1.35, 2.10), 4.60, loc=(sx * 3.15, 0, 0), mat="Mat_DeepSlate", bevel=0.04)
        arch.add_taper_box((1.10, 2.20), (0.85, 1.90), 2.80, loc=(sx * 2.95, 0, 2.20), mat="Mat_GlacialIce", bevel=0.03)
    arch.add_taper_box((8.00, 2.40), (6.40, 2.10), 1.25, loc=(0, 0, 4.55), mat="Mat_DeepSlate", bevel=0.05)
    # Hanging icicle fangs across lintel (r1=0.02 tip at bottom, r2=0.24 wide base at top!)
    for ix, h in ((-1.9, 1.15), (-0.8, 0.85), (0.8, 0.90), (1.9, 1.20)):
        arch.add_cone(0.02, 0.24, h, segments=6, loc=(ix, -0.85, 4.55 - h * 0.5), mat="Mat_GlacialIce")
    obj_arch = arch.build_object(snap_z_zero=True, uv_scale=0.3)

    # Child FrozenGate_Seal (dissolved/lowered when player breaches with T3 or Dynamite)
    seal = MeshPartBuilder("FrozenGate_Seal", mats)
    seal.add_box((4.50, 0.46, 4.35), loc=(0, 0, 2.175), mat="Mat_GlacialIce", bevel=0.03)
    seal.add_octahedron(0.55, loc=(0, 0, 2.25), scale=(0.9, 0.6, 1.2), mat="Mat_BioCrystal")
    obj_seal = seal.build_object(location=(0, 0, 0), apply_location=True, uv_scale=0.45)
    obj_seal.parent = obj_arch
    return [obj_arch, obj_seal]


def build_env_fallen_forge_altar(mats):
    """Env_FallenForgeAltar.fbx (<1,800 tris, symmetrical twin giant stone hands + steps + pedestal)."""
    b = MeshPartBuilder("Env_FallenForgeAltar", mats)
    # 3 stepped stone dais tiers
    b.add_taper_box((8.20, 6.20), (7.60, 5.60), 0.36, loc=(0, 0, 0.0), mat="Mat_DeepSlate", bevel=0.03)
    b.add_taper_box((6.40, 4.80), (5.80, 4.20), 0.36, loc=(0, 0.25, 0.36), mat="Mat_DeepSlate", bevel=0.03)
    b.add_taper_box((4.60, 3.60), (4.10, 3.10), 0.36, loc=(0, 0.45, 0.72), mat="Mat_GlacialIce", bevel=0.03)
    # Central glowing arcane forge pedestal (Z=1.08..2.25)
    b.add_taper_box((1.95, 1.95), (1.45, 1.45), 0.95, loc=(0, 0.55, 1.08), mat="Mat_ArcaneRuneMetal", bevel=0.03)
    b.add_box((1.60, 1.60, 0.16), loc=(0, 0.55, 2.11), mat="Mat_BronzeGold", bevel=0.02)
    b.add_box((1.10, 1.10, 0.06), loc=(0, 0.55, 2.22), mat="Mat_MagmaEmissive")

    # Twin giant carved stone hands (Plate 02 & 11 Shot 05) cradling the altar at X = +-2.45m
    for sx in (-1, 1):
        # Wrist cuff + broad carved palm
        b.add_taper_box((1.25, 1.35), (1.05, 1.15), 0.95, loc=(sx * 2.55, 0.55, 0.95), rot_deg=(0, sx * -14, 0), mat="Mat_DeepSlate", bevel=0.03)
        b.add_box((0.72, 1.45, 1.45), loc=(sx * 2.45, 0.55, 2.38), rot_deg=(0, sx * -12, 0), mat="Mat_DeepSlate", bevel=0.03)
        # 4 sculpted curled stone fingers + 1 forward thumb
        for fi, fy in enumerate((-0.44, -0.14, 0.16, 0.46)):
            fh = 0.92 if fi in (1, 2) else 0.76
            _add_beam(b, (sx * 2.42, 0.55 + fy, 3.05), (sx * 2.02, 0.55 + fy, 3.05 + fh), (0.28, 0.28), (0.22, 0.22), mat="Mat_DeepSlate")
            _add_beam(b, (sx * 2.02, 0.55 + fy, 3.05 + fh), (sx * 1.62, 0.55 + fy, 2.88 + fh), (0.22, 0.22), (0.16, 0.16), mat="Mat_GlacialIce")
        # Thumb pointing forward -Y
        _add_beam(b, (sx * 2.22, -0.10, 2.15), (sx * 1.78, -0.58, 2.55), (0.30, 0.30), (0.20, 0.20), mat="Mat_DeepSlate")
        # Flanking warm brazier torch pillar in front of each hand
        b.add_taper_box((0.68, 0.68), (0.50, 0.50), 1.65, loc=(sx * 2.75, -1.65, 0.36), mat="Mat_DeepSlate")
        b.add_cone(0.36, 0.18, 0.28, segments=6, loc=(sx * 2.75, -1.65, 2.10), mat="Mat_MagmaEmissive")

    return [b.build_object(snap_z_zero=True, uv_scale=0.28)]


def build_env_caldera_bridge(mats):
    """Env_CalderaBridge.fbx (<520 tris, 4.5m wide x 10.0m long basalt bridge w/ iron railings)."""
    b = MeshPartBuilder("Env_CalderaBridge", mats)
    # Main basalt stone deck (4.5m wide in X, 10.0m long in Y)
    b.add_box((4.50, 10.00, 0.42), loc=(0, 0, 0.21), mat="Mat_VolcanicBasalt", bevel=0.03)
    # Curbed stone parapet borders
    for sx in (-2.10, 2.10):
        b.add_box((0.30, 10.00, 0.58), loc=(sx, 0, 0.29), mat="Mat_DeepSlate", bevel=0.02)
        # Iron railing top bar + 5 vertical stanchions
        b.add_box((0.12, 9.80, 0.10), loc=(sx, 0, 1.32), mat="Mat_HammeredSteel")
        for py in (-4.4, -2.2, 0.0, 2.2, 4.4):
            b.add_box((0.14, 0.14, 0.78), loc=(sx, py, 0.94), mat="Mat_HammeredSteel")
            if py in (-4.4, 4.4):
                b.add_box((0.24, 0.24, 0.22), loc=(sx, py, 1.46), mat="Mat_MagmaEmissive")
    return [b.build_object(snap_z_zero=True, uv_scale=0.3)]


def build_env_timber_forge_canopy(mats):
    """Env_TimberForgeCanopy.fbx (<450 tris, 6.0x4.5x4.0m open blacksmith pavilion)."""
    b = MeshPartBuilder("Env_TimberForgeCanopy", mats)
    # 4 corner timber posts + stone footings
    for sx in (-2.75, 2.75):
        for sy in (-2.00, 2.00):
            b.add_box((0.46, 0.46, 0.34), loc=(sx, sy, 0.17), mat="Mat_DeepSlate")
            b.add_box((0.28, 0.28, 2.90), loc=(sx, sy, 1.75), mat="Mat_WeatheredTimber")
    # Eave beams & end A-frame tie beams
    for sy in (-2.00, 2.00):
        b.add_box((5.90, 0.26, 0.28), loc=(0, sy, 3.16), mat="Mat_WeatheredTimber")
    for sx in (-2.75, 2.75):
        b.add_box((0.26, 4.30, 0.26), loc=(sx, 0, 3.16), mat="Mat_WeatheredTimber")
    # Pitched A-frame gabled plank roof (^ shape: +24 deg on -Y front, -24 deg on +Y back!)
    b.add_box((6.50, 2.65, 0.16), loc=(0, -1.16, 3.68), rot_deg=(24, 0, 0), mat="Mat_WeatheredTimber", bevel=0.02)
    b.add_box((6.50, 2.65, 0.16), loc=(0, 1.16, 3.68), rot_deg=(-24, 0, 0), mat="Mat_WeatheredTimber", bevel=0.02)
    b.add_box((6.60, 0.28, 0.22), loc=(0, 0, 4.24), mat="Mat_HammeredSteel")
    # Gable end ridge rafters for sturdy blacksmith shed silhouette
    for sx in (-2.75, 2.75):
        _add_beam(b, (sx, -2.00, 3.22), (sx, 0.0, 4.14), (0.20, 0.20), (0.20, 0.20), mat="Mat_WeatheredTimber")
        _add_beam(b, (sx, 2.00, 3.22), (sx, 0.0, 4.14), (0.20, 0.20), (0.20, 0.20), mat="Mat_WeatheredTimber")
    return [b.build_object(snap_z_zero=True, uv_scale=0.3)]


def build_prop_recall_pad(mats):
    """Prop_RecallPad.fbx (<260 tris, 2.8m octagonal cyan/gold teleport recall pad)."""
    b = MeshPartBuilder("Prop_RecallPad", mats)
    b.add_hollow_ring(outer_r=1.40, inner_r=1.02, height=0.14, segments=8, loc=(0, 0, 0.0), mat="Mat_HammeredSteel")
    b.add_hollow_ring(outer_r=1.02, inner_r=0.72, height=0.10, segments=8, loc=(0, 0, 0.02), mat="Mat_ArcaneRuneMetal")
    b.add_cone(0.72, 0.68, 0.08, segments=8, loc=(0, 0, 0.06), mat="Mat_BioCrystal")
    return [b.build_object(snap_z_zero=True, uv_scale=0.5)]


def build_machine_conveyor_corner(mats):
    """Machine_ConveyorCorner.fbx (<360 tris, 1.60x1.60m 90-deg right-turn belt junction).
    Entry from +Y (Unity -Z South), Exit toward -X (Unity +X East); closed outer guard rails on -Y (North) and +X (West).
    """
    b = MeshPartBuilder("Machine_ConveyorCorner", mats)
    # Corner turntable deck matching conveyor height Z=0.42 (top Z=0.49)
    b.add_box((1.56, 1.56, 0.14), loc=(0, 0, 0.42), mat="Mat_ReinforcedSteel")
    # Recessed dark circular turntable pad (does not use scrolling chevron mat so no direction clash!)
    b.add_cone(0.64, 0.64, 0.025, segments=12, loc=(0, 0, 0.502), mat="Mat_Basalt")
    # Curved amber directional guide segments arcing smoothly from +Y (South) -> -X (East)
    for deg in (25, 45, 65):
        rad = math.radians(deg)
        # Arc centered around inner corner (-0.68, +0.68) in Blender XY
        px = -0.68 + math.cos(rad) * 0.72
        py = 0.68 - math.sin(rad) * 0.72
        b.add_box((0.28, 0.09, 0.022), loc=(px, py, 0.520), rot_deg=(0, 0, -(90 - deg)), mat="Mat_AmberTrim")
    # Outer guard rails: North (-Y) and West (+X) in Blender -> North (+Z) and West (-X) in Unity!
    b.add_box((1.62, 0.18, 0.30), loc=(0, -0.71, 0.45), mat="Mat_HammeredSteel", bevel=0.02)
    b.add_box((0.18, 1.62, 0.30), loc=(0.71, 0, 0.45), mat="Mat_HammeredSteel", bevel=0.02)
    # Inner corner bumper post at (-0.71, +0.71) Blender -> (+0.71, -0.71) Unity
    b.add_box((0.22, 0.22, 0.32), loc=(-0.70, 0.70, 0.46), mat="Mat_BronzeGold", bevel=0.02)
    # 4 sturdy support legs grounded at Z=0..0.35
    for sx in (-0.62, 0.62):
        for sy in (-0.62, 0.62):
            b.add_box((0.18, 0.18, 0.35), loc=(sx, sy, 0.175), mat="Mat_ReinforcedSteel")
    return [b.build_object(snap_z_zero=True, uv_scale=0.5)]


def _build_cave_wall_crag(name, mats, main_mat, accent_mat, glow_mat=None):
    """Multi-angle sculpted faceted cave crag cluster (~6.8m wide x 7.5m tall x 3.2m deep, facing -Y Unity +Z)."""
    b = MeshPartBuilder(name, mats)
    # 5 interlocking jagged rock columns of varying angles, widths & overhangs
    crags = [
        ((-2.45, 0.30, 0.0), (2.30, 2.50), (1.75, 1.85), 6.20, (6, -8, 10), main_mat),
        ((-0.85, -0.15, 0.0), (2.45, 2.75), (1.90, 2.10), 7.10, (-7, 6, -8), accent_mat),
        ((0.95, 0.25, 0.0), (2.35, 2.60), (1.80, 1.95), 6.50, (8, 9, 12), main_mat),
        ((2.50, -0.10, 0.0), (2.25, 2.55), (1.65, 1.80), 5.90, (-5, -10, -14), accent_mat),
        ((0.0, 0.45, 5.20), (6.60, 2.80), (5.40, 2.10), 2.30, (14, 0, 0), main_mat),
    ]
    for loc, bot, top, h, rot, m in crags:
        b.add_taper_box(bot, top, h, loc=loc, rot_deg=rot, mat=m, bevel=0.08)
    # Jutting lower boulder ledges for organic silhouette
    b.add_icosphere(1, 1.15, loc=(-1.75, -0.85, 0.85), rot_deg=(12, 20, 15), scale=(1.2, 0.9, 0.95), mat=accent_mat, flatten_bottom_z=0.0)
    b.add_icosphere(1, 1.05, loc=(1.60, -0.90, 0.78), rot_deg=(-10, -18, 22), scale=(1.15, 0.85, 0.90), mat=main_mat, flatten_bottom_z=0.0)
    if glow_mat:
        b.add_box((0.28, 0.40, 2.40), loc=(-0.55, -1.05, 2.60), rot_deg=(8, 18, 0), mat=glow_mat)
        b.add_box((0.24, 0.36, 1.90), loc=(1.35, -0.95, 3.40), rot_deg=(-6, -22, 0), mat=glow_mat)
    return [b.build_object(snap_z_zero=True, uv_scale=0.24)]


def build_env_cave_wall_crag_slate(mats):
    return _build_cave_wall_crag("Env_CaveWallCrag_Slate", mats, "Mat_DeepSlate", "Mat_Basalt", None)


def build_env_cave_wall_crag_ice(mats):
    return _build_cave_wall_crag("Env_CaveWallCrag_Ice", mats, "Mat_DeepSlate", "Mat_GlacialIce", "Mat_FrostStar")


def build_env_cave_wall_crag_volcanic(mats):
    return _build_cave_wall_crag("Env_CaveWallCrag_Volcanic", mats, "Mat_VolcanicBasalt", "Mat_Basalt", "Mat_MagmaEmissive")


# ===========================================================================
# 7. TERRAIN FOLIAGE & CONIFER TREE KIT (UGuruz Unity Terrain Paint Trees/Details)
# ===========================================================================

def build_env_pine_tree_tall(mats):
    """Env_PineTree_Tall.fbx (<220 tris, 6.2m stylized conifer for Terrain Paint Trees)."""
    b = MeshPartBuilder("Env_PineTree_Tall", mats)
    # Tapered bark trunk grounded at Z=0
    b.add_cone(0.32, 0.14, 2.20, segments=7, loc=(0, 0, 1.10), mat="Mat_WeatheredTimber")
    # 4 tiered irregular conifer canopy cones with slight organic yaw twists
    tiers = [
        (1.75, 0.25, 1.85, 2.35, 0),
        (1.42, 0.20, 1.70, 3.45, 26),
        (1.06, 0.14, 1.50, 4.50, 52),
        (0.68, 0.02, 1.25, 5.45, 18),
    ]
    for r1, r2, h, cz, rz in tiers:
        b.add_cone(r1, r2, h, segments=7, loc=(0, 0, cz), rot_deg=(0, 0, rz), mat="Mat_Grass")
    return [b.build_object(snap_z_zero=True, uv_scale=0.35)]


def build_env_pine_tree_broad(mats):
    """Env_PineTree_Broad.fbx (<200 tris, 4.6m fuller low-poly pine for forest silhouette variety)."""
    b = MeshPartBuilder("Env_PineTree_Broad", mats)
    b.add_cone(0.36, 0.18, 1.65, segments=7, loc=(0, 0, 0.825), mat="Mat_WeatheredTimber")
    tiers = [
        (2.05, 0.36, 1.65, 1.85, 12),
        (1.58, 0.24, 1.50, 2.85, 42),
        (1.05, 0.02, 1.35, 3.85, 70),
    ]
    for r1, r2, h, cz, rz in tiers:
        b.add_cone(r1, r2, h, segments=7, loc=(0, 0, cz), rot_deg=(0, 0, rz), mat="Mat_Grass")
    return [b.build_object(snap_z_zero=True, uv_scale=0.35)]


def _build_grass_clump(name, mats, blade_specs, add_flowers=False):
    """Low-poly 3D fanning grass blades for Unity Terrain Paint Details (1 material, GPU Instanced!)."""
    b = MeshPartBuilder(name, mats)
    for ox, oy, rx, ry, rz, w, h in blade_specs:
        b.add_taper_box((w, 0.032), (0.012, 0.012), h, loc=(ox, oy, 0.0), rot_deg=(rx, ry, rz), mat="Mat_Grass")
    if add_flowers:
        # Single material slot required by Unity DetailPrototype.Validate(); height-based UV paints top petals gold!
        flower_locs = [
            (0.12, -0.06, 0.50),
            (-0.14, 0.09, 0.47),
            (0.02, 0.13, 0.54),
        ]
        for loc in flower_locs:
            b.add_octahedron(0.085, loc=loc, scale=(1.15, 1.15, 0.65), mat="Mat_Grass")
    obj = b.build_object(snap_z_zero=True, uv_scale=1.2)
    if add_flowers and obj.data.uv_layers:
        uv_layer = obj.data.uv_layers.active.data
        verts = obj.data.vertices
        for poly in obj.data.polygons:
            for li in poly.loop_indices:
                vz = verts[obj.data.loops[li].vertex_index].co.z
                uv_layer[li].uv = (0.5, max(0.0, min(1.0, vz / 0.52)))
    return [obj]


def build_foliage_grass_clump_med(mats):
    """Foliage_GrassClump_Med.fbx (<80 tris, 0.64m 5-blade stylized 3D grass tuft)."""
    specs = [
        (0.00, 0.00, 10, -8, 0, 0.15, 0.64),
        (0.11, -0.06, 24, 18, 45, 0.14, 0.58),
        (-0.12, -0.05, 20, -24, 120, 0.14, 0.55),
        (0.08, 0.11, -24, 14, 210, 0.13, 0.52),
        (-0.09, 0.10, -20, -20, 300, 0.13, 0.58),
    ]
    return _build_grass_clump("Foliage_GrassClump_Med", mats, specs, add_flowers=False)


def build_foliage_grass_clump_tall(mats):
    """Foliage_GrassClump_Tall.fbx (<100 tris, 0.96m 6-blade tall meadow grass)."""
    specs = [
        (0.00, 0.00, 12, 6, 15, 0.16, 0.96),
        (0.14, -0.09, 26, 20, 60, 0.15, 0.86),
        (-0.15, -0.07, 22, -26, 130, 0.15, 0.84),
        (0.12, 0.12, -24, 18, 205, 0.14, 0.78),
        (-0.12, 0.12, -22, -22, 285, 0.14, 0.88),
        (0.03, -0.14, 28, -10, 340, 0.13, 0.74),
    ]
    return _build_grass_clump("Foliage_GrassClump_Tall", mats, specs, add_flowers=False)


def build_foliage_wildflower_clump(mats):
    """Foliage_WildflowerClump.fbx (<110 tris, 0.60m single-material 3D meadow grass + golden wildflowers)."""
    specs = [
        (0.00, 0.00, 8, -10, 20, 0.12, 0.48),
        (0.12, -0.06, 14, 12, 95, 0.11, 0.46),
        (-0.14, 0.09, -12, -16, 190, 0.11, 0.44),
        (0.02, 0.13, -10, 8, 275, 0.11, 0.50),
    ]
    return _build_grass_clump("Foliage_WildflowerClump", mats, specs, add_flowers=True)
