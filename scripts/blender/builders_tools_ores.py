"""Builders for Hero Tools (1-5), Ore Nodes (6-8), and Ore Chunks (9a-9c)."""

from asset_utils import MeshPartBuilder


def _add_arched_pickaxe_blades(b, head_z, front_mat, back_mat, scale=1.0):
    """Adds classic 2-segment downward-curving pickaxe blades (-Y front = Unity +Z forward, +Y back)."""
    # Front blade (-Y, Unity +Z forward): extends outward & hooks downward
    b.add_taper_box(
        (0.052 * scale, 0.050 * scale), (0.036 * scale, 0.038 * scale),
        0.135 * scale, loc=(0, -0.025 * scale, head_z), rot_deg=(98, 0, 0), mat=front_mat, bevel=0.004,
    )
    b.add_taper_box(
        (0.036 * scale, 0.038 * scale), (0.008 * scale, 0.010 * scale),
        0.130 * scale, loc=(0, -0.148 * scale, head_z - 0.017 * scale), rot_deg=(124, 0, 0), mat=front_mat, bevel=0.003,
    )
    # Back blade (+Y, Unity -Z back): slightly shorter downward-curved balance spike
    b.add_taper_box(
        (0.052 * scale, 0.050 * scale), (0.034 * scale, 0.036 * scale),
        0.115 * scale, loc=(0, 0.025 * scale, head_z), rot_deg=(-98, 0, 0), mat=back_mat, bevel=0.004,
    )
    b.add_taper_box(
        (0.034 * scale, 0.036 * scale), (0.010 * scale, 0.012 * scale),
        0.110 * scale, loc=(0, 0.130 * scale, head_z - 0.015 * scale), rot_deg=(-124, 0, 0), mat=back_mat, bevel=0.003,
    )


def build_pickaxe_t1(mats):
    b = MeshPartBuilder("Tool_Pickaxe_T1_Iron", mats)
    # Weathered timber handle (grip bottom at Z=0) + leather/steel grip collars
    b.add_cone(0.024, 0.020, 0.72, segments=8, loc=(0, 0, 0.36), mat="Mat_WeatheredTimber")
    for gz in (0.06, 0.14, 0.22):
        b.add_cone(0.027, 0.027, 0.032, segments=8, loc=(0, 0, gz), mat="Mat_Timber")
    b.add_box((0.055, 0.055, 0.03), loc=(0, 0, 0.015), mat="Mat_HammeredSteel", bevel=0.004)
    b.add_box((0.068, 0.082, 0.095), loc=(0, 0, 0.66), mat="Mat_HammeredSteel", bevel=0.008)
    _add_arched_pickaxe_blades(b, head_z=0.665, front_mat="Mat_TinOre", back_mat="Mat_HammeredSteel", scale=1.0)
    return [b.build_object(uv_scale=1.8)]


def build_pickaxe_t2(mats):
    b = MeshPartBuilder("Tool_Pickaxe_T2_Crystal", mats)
    b.add_cone(0.025, 0.022, 0.74, segments=6, loc=(0, 0, 0.37), mat="Mat_ReinforcedSteel")
    b.add_box((0.06, 0.06, 0.035), loc=(0, 0, 0.018), mat="Mat_CobaltEmissive", bevel=0.004)
    b.add_box((0.075, 0.09, 0.10), loc=(0, 0, 0.68), mat="Mat_ReinforcedSteel", bevel=0.008)
    _add_arched_pickaxe_blades(b, head_z=0.685, front_mat="Mat_CobaltEmissive", back_mat="Mat_CrystalEmissive", scale=1.10)
    b.add_octahedron(0.045, loc=(0, 0, 0.76), scale=(0.8, 0.8, 1.3), mat="Mat_CrystalEmissive")
    return [b.build_object()]


def build_pickaxe_t3(mats):
    b = MeshPartBuilder("Tool_Pickaxe_T3_Core", mats)
    b.add_cone(0.027, 0.024, 0.78, segments=8, loc=(0, 0, 0.39), mat="Mat_Titanium")
    b.add_box((0.065, 0.065, 0.04), loc=(0, 0, 0.02), mat="Mat_MagmaEmissive", bevel=0.004)
    b.add_box((0.085, 0.10, 0.12), loc=(0, 0, 0.71), mat="Mat_Basalt", bevel=0.010)
    _add_arched_pickaxe_blades(b, head_z=0.715, front_mat="Mat_MagmaEmissive", back_mat="Mat_UnobtainiumEmissive", scale=1.20)
    b.add_box((0.095, 0.045, 0.045), loc=(0, 0, 0.79), mat="Mat_MagmaEmissive", bevel=0.005)
    return [b.build_object()]


def build_dynamite_bundle(mats):
    b = MeshPartBuilder("Tool_DynamiteBundle", mats)
    # 3 sticks centered around (0,0,0)
    offsets = [(-0.036, -0.022), (0.036, -0.022), (0.0, 0.036)]
    for ox, oy in offsets:
        b.add_cone(0.032, 0.032, 0.26, segments=8, loc=(ox, oy, 0.0), mat="Mat_CrimsonDynamite")
        b.add_cone(0.006, 0.004, 0.05, segments=5, loc=(ox * 0.6, oy * 0.6, 0.15), rot_deg=(0, 12, 0), mat="Mat_AmberTrim")
    # Dark straps + glowing fuse tip
    b.add_cone(0.076, 0.076, 0.024, segments=10, loc=(0, 0, 0.07), mat="Mat_Basalt")
    b.add_cone(0.076, 0.076, 0.024, segments=10, loc=(0, 0, -0.07), mat="Mat_Basalt")
    b.add_octahedron(0.022, loc=(0, 0, 0.18), mat="Mat_MagmaEmissive")
    return [b.build_object()]


def build_ore_scanner(mats):
    b = MeshPartBuilder("Tool_OreScanner", mats)
    # Grip at Z=0..0.11
    b.add_box((0.045, 0.055, 0.11), loc=(0, 0, 0.055), rot_deg=(12, 0, 0), mat="Mat_ReinforcedSteel", bevel=0.006)
    # Body + glowing cyan screen facing -Y
    b.add_box((0.18, 0.12, 0.10), loc=(0, 0.02, 0.15), mat="Mat_Titanium", bevel=0.010)
    b.add_box((0.14, 0.015, 0.07), loc=(0, -0.042, 0.15), mat="Mat_CobaltEmissive")
    # Top radar dish + beacon pin
    b.add_cone(0.025, 0.085, 0.05, segments=8, loc=(0, 0.04, 0.225), rot_deg=(-25, 0, 0), mat="Mat_Steel")
    b.add_cone(0.008, 0.004, 0.05, segments=6, loc=(0, 0.06, 0.245), rot_deg=(-25, 0, 0), mat="Mat_EmeraldScreen")
    return [b.build_object(snap_z_zero=True)]


def build_ore_node_t1(mats):
    b = MeshPartBuilder("OreNode_Tier1_TinIron", mats)
    # Boulder base sitting flat on Z=0
    b.add_icosphere(1, 0.78, loc=(0, 0, 0.42), scale=(1.0, 0.95, 0.72), mat="Mat_Sandstone", flatten_bottom_z=0.0)
    b.add_icosphere(1, 0.50, loc=(0.32, -0.22, 0.30), scale=(1.0, 0.9, 0.75), mat="Mat_DeepSlate", flatten_bottom_z=0.0)
    # Cubic metallic nuggets
    nuggets = [
        ((0.20, 0.15, 0.88), (22, 18, 35), 0.32, "Mat_TinOre"),
        ((-0.28, 0.12, 0.76), (-18, 30, 12), 0.28, "Mat_IronOre"),
        ((0.02, -0.34, 0.65), (30, -15, 50), 0.26, "Mat_TinOre"),
        ((-0.18, -0.22, 0.42), (10, -25, 20), 0.24, "Mat_IronOre"),
        ((0.36, -0.10, 0.52), (-25, 20, -15), 0.22, "Mat_TinOre"),
    ]
    for loc, rot, sz, mat in nuggets:
        b.add_box((sz, sz, sz), loc=loc, rot_deg=rot, mat=mat, bevel=0.03)
    return [b.build_object()]


def build_ore_node_t2(mats):
    b = MeshPartBuilder("OreNode_Tier2_CrystalCobalt", mats)
    b.add_icosphere(1, 0.76, loc=(0, 0, 0.36), scale=(1.0, 1.0, 0.62), mat="Mat_DeepSlate", flatten_bottom_z=0.0)
    spires = [
        ((0.0, 0.0, 0.45), (4, -6, 0), 0.24, 0.05, 1.35, "Mat_CrystalEmissive"),
        ((0.32, 0.18, 0.40), (-18, 22, 15), 0.18, 0.04, 1.05, "Mat_CobaltEmissive"),
        ((-0.30, 0.14, 0.38), (15, -24, 30), 0.17, 0.04, 0.95, "Mat_CrystalEmissive"),
        ((0.10, -0.34, 0.35), (26, 12, -10), 0.16, 0.03, 0.85, "Mat_CobaltEmissive"),
        ((-0.24, -0.26, 0.30), (-20, -18, 45), 0.14, 0.03, 0.72, "Mat_CrystalEmissive"),
    ]
    for loc, rot, r1, r2, h, mat in spires:
        b.add_taper_box((r1 * 1.6, r1 * 1.6), (r2 * 1.6, r2 * 1.6), h, loc=loc, rot_deg=rot, mat=mat, bevel=0.015)
    return [b.build_object()]


def build_ore_node_t3(mats):
    b = MeshPartBuilder("OreNode_Tier3_Abyssal", mats)
    b.add_icosphere(1, 0.86, loc=(0, 0, 0.42), scale=(1.05, 0.95, 0.70), mat="Mat_Basalt", flatten_bottom_z=0.0)
    shards = [
        ((0.0, 0.05, 0.50), (6, -8, 12), 0.28, 0.04, 1.25, "Mat_UnobtainiumEmissive"),
        ((0.36, -0.18, 0.42), (-22, 26, 20), 0.22, 0.03, 0.98, "Mat_UraniumEmissive"),
        ((-0.35, 0.15, 0.40), (18, -28, -15), 0.20, 0.03, 0.92, "Mat_MagmaEmissive"),
        ((0.15, 0.35, 0.38), (-25, -14, 40), 0.18, 0.03, 0.80, "Mat_UraniumEmissive"),
        ((-0.18, -0.36, 0.34), (28, 18, 5), 0.18, 0.03, 0.75, "Mat_UnobtainiumEmissive"),
    ]
    for loc, rot, r1, r2, h, mat in shards:
        b.add_taper_box((r1 * 1.5, r1 * 1.5), (r2 * 1.5, r2 * 1.5), h, loc=loc, rot_deg=rot, mat=mat, bevel=0.015)
    return [b.build_object()]


def build_ore_chunk_raw(mats):
    b = MeshPartBuilder("OreChunk_Raw", mats)
    b.add_icosphere(1, 0.165, loc=(0, 0, 0), scale=(1.05, 0.92, 0.85), mat="Mat_SandstoneGrass")
    b.add_box((0.11, 0.11, 0.11), loc=(0.06, -0.05, 0.04), rot_deg=(20, 15, 25), mat="Mat_IronOre")
    return [b.build_object(uv_scale=2.0)]


def build_ore_chunk_cleaned(mats):
    b = MeshPartBuilder("OreChunk_Cleaned", mats)
    b.add_octahedron(0.165, loc=(0, 0, 0), scale=(0.95, 0.95, 1.10), mat="Mat_BioCrystal")
    b.add_octahedron(0.095, loc=(0.08, -0.05, 0.02), scale=(0.9, 0.9, 1.2), mat="Mat_CobaltEmissive")
    return [b.build_object(uv_scale=2.0)]


def build_ore_chunk_ingot(mats):
    b = MeshPartBuilder("OreChunk_Ingot", mats)
    b.add_taper_box((0.22, 0.34), (0.15, 0.26), 0.14, loc=(0, 0, -0.07), mat="Mat_AmberTrim", bevel=0.015)
    return [b.build_object()]
