"""Builders for DeepCore Tycoon V3 'The Forge' Assets (#32-#40)."""

import math
from mathutils import Vector

from asset_utils import MeshPartBuilder


def _add_beam(b: MeshPartBuilder, p0, p1, bot=(0.12, 0.12), top=(0.10, 0.10), mat="Mat_Timber", bevel=0.0):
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


def _add_hex_crystal_prong(b: MeshPartBuilder, base_loc, rot_deg, radius, shaft_h, tip_h, mat):
    """Builds a 2-part hexagonal crystal shard (shaft + pointed hexagonal pyramid tip)."""
    # Compute tip offset along rotated local +Z
    from mathutils import Euler
    eul = Euler((math.radians(rot_deg[0]), math.radians(rot_deg[1]), math.radians(rot_deg[2])), "XYZ")
    up_dir = eul.to_matrix() @ Vector((0, 0, 1))
    shaft_center = Vector(base_loc) + up_dir * (shaft_h * 0.5)
    tip_center = Vector(base_loc) + up_dir * (shaft_h + tip_h * 0.5)
    b.add_cone(radius, radius * 0.88, shaft_h, segments=6, loc=tuple(shaft_center), rot_deg=rot_deg, mat=mat)
    b.add_cone(radius * 0.88, 0.01, tip_h, segments=6, loc=tuple(tip_center), rot_deg=rot_deg, mat=mat)


def build_npc_foreman_moro(mats):
    """#32 NPC_ForemanMoro.fbx (<1100 tris, 0.9x1.85x0.7m, facing -Y, Moro_Head & Moro_RightArmHammer)."""
    root = MeshPartBuilder("NPC_ForemanMoro", mats)

    # Boots & legs planted at Z=0
    for sx in (-0.17, 0.17):
        root.add_box((0.20, 0.30, 0.14), loc=(sx, -0.04, 0.07), mat="Mat_Basalt", bevel=0.015)
        root.add_taper_box((0.18, 0.20), (0.20, 0.22), 0.52, loc=(sx, 0.0, 0.14), mat="Mat_DeepSlate")

    # Stocky blacksmith torso (Z=0.66..1.38)
    root.add_taper_box((0.54, 0.36), (0.64, 0.42), 0.72, loc=(0, 0.02, 0.66), mat="Mat_ReinforcedSteel", bevel=0.02)
    # Leather blacksmith apron (front -Y) + bronze belt/buckle
    root.add_box((0.46, 0.08, 0.82), loc=(0, -0.19, 0.76), mat="Mat_Timber", bevel=0.01)
    root.add_box((0.58, 0.42, 0.09), loc=(0, 0.01, 0.72), mat="Mat_Basalt")
    root.add_box((0.14, 0.05, 0.11), loc=(0, -0.22, 0.72), mat="Mat_BronzeGold")
    # Apron shoulder straps
    for sx in (-0.16, 0.16):
        root.add_box((0.08, 0.38, 0.06), loc=(sx, 0.01, 1.37), mat="Mat_Timber")

    # Left arm resting at side (+X Blender -> -X Unity Left)
    _add_beam(root, (0.36, 0.0, 1.24), (0.42, -0.03, 0.92), (0.16, 0.16), (0.14, 0.14), mat="Mat_ReinforcedSteel")
    _add_beam(root, (0.42, -0.03, 0.92), (0.38, -0.10, 0.66), (0.14, 0.14), (0.13, 0.13), mat="Mat_Steel")
    root.add_box((0.15, 0.15, 0.14), loc=(0.38, -0.11, 0.62), mat="Mat_Basalt", bevel=0.015)

    obj_root = root.build_object(snap_z_zero=True)

    # Child Moro_Head (neck pivot at Z=1.38)
    head = MeshPartBuilder("Moro_Head", mats)
    head.add_box((0.36, 0.36, 0.34), loc=(0, 0.0, 0.18), mat="Mat_Sandstone", bevel=0.02)
    # Thick blacksmith beard / chin guard (-Y)
    head.add_taper_box((0.28, 0.14), (0.36, 0.16), 0.22, loc=(0, -0.15, -0.04), mat="Mat_Basalt")
    # Glowing amber goggles facing -Y (Unity +Z)
    head.add_box((0.38, 0.08, 0.09), loc=(0, -0.16, 0.22), mat="Mat_BronzeGold")
    for gx in (-0.10, 0.10):
        head.add_box((0.11, 0.05, 0.08), loc=(gx, -0.20, 0.22), mat="Mat_AmberTrim")
    # Visored horned mining helm
    head.add_taper_box((0.42, 0.42), (0.32, 0.34), 0.18, loc=(0, 0.0, 0.29), mat="Mat_Steel", bevel=0.015)
    head.add_box((0.40, 0.14, 0.06), loc=(0, -0.18, 0.31), rot_deg=(12, 0, 0), mat="Mat_BronzeGold")
    for sx in (-1, 1):
        _add_beam(head, (sx * 0.19, 0.0, 0.34), (sx * 0.33, -0.06, 0.49), (0.08, 0.08), (0.02, 0.02), mat="Mat_AmberTrim")
    obj_head = head.build_object(location=(0, 0.0, 1.38), apply_location=False)
    obj_head.parent = obj_root

    # Child Moro_RightArmHammer (shoulder pivot at -0.36 X Blender -> +0.36 X Unity Right)
    arm = MeshPartBuilder("Moro_RightArmHammer", mats)
    arm.add_octahedron(0.11, loc=(0, 0, 0), mat="Mat_Steel")
    _add_beam(arm, (0.0, 0.0, 0.0), (-0.06, -0.10, -0.28), (0.16, 0.16), (0.14, 0.14), mat="Mat_ReinforcedSteel")
    _add_beam(arm, (-0.06, -0.10, -0.28), (-0.02, -0.34, -0.32), (0.14, 0.14), (0.13, 0.13), mat="Mat_Steel")
    arm.add_box((0.15, 0.15, 0.14), loc=(-0.02, -0.36, -0.32), mat="Mat_Basalt", bevel=0.015)
    # Blacksmith smithing hammer in hand
    _add_beam(arm, (-0.02, -0.36, -0.44), (-0.02, -0.42, -0.02), (0.045, 0.045), (0.045, 0.045), mat="Mat_Timber")
    arm.add_box((0.14, 0.28, 0.14), loc=(-0.02, -0.42, 0.01), mat="Mat_Titanium", bevel=0.015)
    arm.add_box((0.15, 0.06, 0.15), loc=(-0.02, -0.42, 0.01), mat="Mat_BronzeGold")
    obj_arm = arm.build_object(location=(-0.36, 0.0, 1.24), apply_location=False)
    obj_arm.parent = obj_root

    return [obj_root, obj_head, obj_arm]


def build_prop_forge_anvil(mats):
    """#33 Prop_ForgeAnvil.fbx (<400 tris, 1.1x0.95x0.6m, dark-iron anvil on timber stump)."""
    b = MeshPartBuilder("Prop_ForgeAnvil", mats)
    # Octagonal timber stump base (Z=0..0.48)
    b.add_cone(0.34, 0.31, 0.48, segments=8, loc=(0, 0, 0.24), mat="Mat_Timber")
    # Iron binding hoops
    b.add_cone(0.35, 0.35, 0.05, segments=8, loc=(0, 0, 0.09), mat="Mat_Steel")
    b.add_cone(0.325, 0.325, 0.05, segments=8, loc=(0, 0, 0.41), mat="Mat_Steel")
    # Stepped anvil foot & waist (Z=0.48..0.76)
    b.add_taper_box((0.54, 0.40), (0.42, 0.30), 0.10, loc=(0, 0, 0.48), mat="Mat_Basalt")
    b.add_taper_box((0.36, 0.24), (0.30, 0.22), 0.18, loc=(0, 0, 0.58), mat="Mat_Basalt")
    # Anvil main striking face & heel (Z=0.76..0.95)
    b.add_box((0.58, 0.28, 0.19), loc=(-0.06, 0, 0.855), mat="Mat_Steel", bevel=0.015)
    # Pointed anvil horn (+X)
    b.add_taper_box((0.20, 0.20), (0.04, 0.05), 0.36, loc=(0.22, 0, 0.85), rot_deg=(0, 90, 0), mat="Mat_Steel")
    # Small glowing hot iron bar resting on anvil face
    b.add_box((0.18, 0.09, 0.04), loc=(-0.04, 0, 0.96), rot_deg=(0, 0, 14), mat="Mat_MagmaEmissive")
    return [b.build_object(snap_z_zero=True)]


def build_rock_pebble_cluster(mats):
    """#34 Rock_PebbleCluster.fbx (<300 tris, 1.3x0.85x1.3m, 3 angular stone pebbles w/ copper/tin glint)."""
    b = MeshPartBuilder("Rock_PebbleCluster", mats)
    # Match Ref_03 [1]: primary angular faceted pebble + 2 flanking low pebbles
    b.add_icosphere(1, 0.48, loc=(-0.04, 0.02, 0.34), rot_deg=(12, -16, 22), scale=(1.05, 0.92, 0.95), mat="Mat_Sandstone", flatten_bottom_z=0.0)
    b.add_icosphere(1, 0.34, loc=(0.38, -0.18, 0.20), rot_deg=(-14, 20, -10), scale=(1.0, 0.95, 0.72), mat="Mat_DeepSlate", flatten_bottom_z=0.0)
    b.add_icosphere(1, 0.28, loc=(-0.36, 0.22, 0.16), rot_deg=(8, 12, 35), scale=(1.05, 0.85, 0.68), mat="Mat_Sandstone", flatten_bottom_z=0.0)
    # Subtle copper/tin ore glint specks
    glints = [
        ((0.10, -0.26, 0.50), (20, 15, 30), 0.13, "Mat_IronOre"),
        ((-0.24, -0.18, 0.44), (-15, 28, 10), 0.11, "Mat_TinOre"),
        ((0.36, -0.30, 0.30), (12, -18, 40), 0.10, "Mat_TinOre"),
    ]
    for loc, rot, sz, mat in glints:
        b.add_box((sz, sz, sz), loc=loc, rot_deg=rot, mat=mat)
    return [b.build_object(snap_z_zero=True)]


def build_rock_iron_boulder(mats):
    """#35 Rock_IronBoulder.fbx (<420 tris, 1.7x1.45x1.7m, faceted monolith boulder w/ iron/silver veins)."""
    b = MeshPartBuilder("Rock_IronBoulder", mats)
    # Match Ref_03 [1] Boulder: tall faceted monolith + side anchor slabs
    b.add_icosphere(1, 0.72, loc=(0.0, 0.04, 0.74), rot_deg=(8, -14, 18), scale=(0.98, 0.92, 1.06), mat="Mat_DeepSlate", flatten_bottom_z=0.0)
    b.add_icosphere(1, 0.52, loc=(-0.44, -0.20, 0.36), rot_deg=(-10, 18, -22), scale=(0.95, 0.88, 0.82), mat="Mat_Sandstone", flatten_bottom_z=0.0)
    b.add_icosphere(1, 0.46, loc=(0.48, 0.14, 0.32), rot_deg=(15, -12, 30), scale=(0.92, 0.88, 0.78), mat="Mat_DeepSlate", flatten_bottom_z=0.0)
    # Metallic iron & silver/tin ore veins
    veins = [
        ((0.18, -0.52, 0.94), (24, 18, 35), (0.28, 0.24, 0.24), "Mat_IronOre"),
        ((-0.34, -0.44, 0.74), (-16, 26, 12), (0.24, 0.22, 0.22), "Mat_TinOre"),
        ((0.46, -0.18, 0.56), (12, -20, 48), (0.24, 0.20, 0.20), "Mat_IronOre"),
        ((-0.12, 0.44, 1.06), (-22, 12, -25), (0.22, 0.22, 0.20), "Mat_TinOre"),
        ((-0.54, -0.26, 0.42), (28, -14, 18), (0.20, 0.18, 0.18), "Mat_IronOre"),
    ]
    for loc, rot, sz, mat in veins:
        b.add_box(sz, loc=loc, rot_deg=rot, mat=mat, bevel=0.02)
    return [b.build_object(snap_z_zero=True)]


def build_rock_basalt_column(mats):
    """#36 Rock_BasaltColumn.fbx (<520 tris, 1.8x1.85x1.8m, 6 staggered hex basalt columns + glowing seams)."""
    b = MeshPartBuilder("Rock_BasaltColumn", mats)
    # Match Ref_03 [2] Hex Basalt Columns: staggered hexagonal columns
    cols = [
        # (x, y, radius, height, tilt_deg, mat)
        ((0.00, 0.06, 0.40, 1.85, (2, -3, 15), "Mat_Basalt")),
        ((-0.48, -0.16, 0.34, 1.38, (-4, 5, 0), "Mat_Titanium")),
        ((0.48, -0.12, 0.36, 1.48, (3, 4, 28), "Mat_Basalt")),
        ((-0.18, -0.48, 0.31, 0.96, (-6, -3, 10), "Mat_Basalt")),
        ((0.36, 0.42, 0.32, 1.12, (5, 3, 22), "Mat_Titanium")),
        ((-0.44, 0.38, 0.28, 0.78, (-3, -6, 5), "Mat_Basalt")),
    ]
    for x, y, r, h, rot, mat in cols:
        b.add_cone(r, r * 0.95, h, segments=6, loc=(x, y, h * 0.5), rot_deg=rot, mat=mat)
        # Beveled/stepped top hex cap ring for crisp silhouette highlight
        b.add_cone(r * 0.95, r * 0.84, 0.07, segments=6, loc=(x, y, h + 0.02), rot_deg=rot, mat="Mat_DeepSlate")

    # Glowing cyan/amber seams peeking between column joints
    seams = [
        ((0.0, -0.24, 0.72), (0, 0, 15), (0.34, 0.10, 0.58), "Mat_CobaltEmissive"),
        ((0.28, -0.22, 0.56), (0, 0, -28), (0.28, 0.09, 0.46), "Mat_AmberTrim"),
        ((-0.26, 0.14, 0.64), (0, 0, 42), (0.28, 0.09, 0.52), "Mat_CobaltEmissive"),
    ]
    for loc, rot, sz, mat in seams:
        b.add_box(sz, loc=loc, rot_deg=rot, mat=mat)
    return [b.build_object(snap_z_zero=True)]


def build_rock_crystal_spire(mats):
    """#37 Rock_CrystalSpire.fbx (<600 tris, 1.8x2.1x1.8m, dark slate base + 7 radiating hex crystals)."""
    b = MeshPartBuilder("Rock_CrystalSpire", mats)
    # Dark slate rock cluster base sitting flat on Z=0
    b.add_icosphere(1, 0.68, loc=(0, 0, 0.34), scale=(1.15, 1.10, 0.58), mat="Mat_DeepSlate", flatten_bottom_z=0.0)
    b.add_icosphere(1, 0.44, loc=(-0.42, -0.26, 0.24), scale=(1.0, 0.95, 0.62), mat="Mat_Basalt", flatten_bottom_z=0.0)

    # 7 radiating multi-prong hexagonal crystal shards (Ref_03 [3])
    prongs = [
        ((0.00, 0.00, 0.38), (4, -3, 0), 0.24, 1.25, 0.46, "Mat_CobaltEmissive"),
        ((-0.24, -0.18, 0.34), (24, -22, 12), 0.18, 0.92, 0.36, "Mat_CrystalEmissive"),
        ((0.26, -0.16, 0.34), (22, 24, -10), 0.19, 0.98, 0.38, "Mat_CobaltEmissive"),
        ((-0.28, 0.22, 0.32), (-26, -20, 15), 0.16, 0.80, 0.32, "Mat_CrystalEmissive"),
        ((0.24, 0.24, 0.32), (-24, 22, -18), 0.17, 0.84, 0.34, "Mat_CobaltEmissive"),
        ((0.02, -0.36, 0.26), (38, 4, 0), 0.14, 0.66, 0.26, "Mat_CrystalEmissive"),
        ((-0.44, 0.00, 0.22), (8, -36, 10), 0.13, 0.58, 0.24, "Mat_CobaltEmissive"),
    ]
    for base_loc, rot_deg, r, sh, th, mat in prongs:
        _add_hex_crystal_prong(b, base_loc, rot_deg, r, sh, th, mat)
    return [b.build_object(snap_z_zero=True)]


def build_rock_volcanic_magma(mats):
    """#38 Rock_VolcanicMagma.fbx (<650 tris, 2.0x1.9x2.0m, cracked obsidian dome + lava veins + rare shards)."""
    b = MeshPartBuilder("Rock_VolcanicMagma", mats)
    # Glowing molten inner core dome
    b.add_icosphere(1, 0.64, loc=(0, 0, 0.56), scale=(1.05, 1.05, 0.92), mat="Mat_MagmaEmissive", flatten_bottom_z=0.0)
    # 5 cracked obsidian crust slabs leaving glowing lava fissures between them
    crusts = [
        ((-0.42, -0.38, 0.44), (14, -18, 20), (0.64, 0.58, 0.78), 0.62),
        ((0.44, -0.34, 0.46), (12, 20, -18), (0.62, 0.58, 0.80), 0.62),
        ((0.00, 0.48, 0.52), (-18, 6, 12), (0.72, 0.58, 0.86), 0.64),
        ((-0.50, 0.28, 0.36), (-10, -24, 35), (0.52, 0.48, 0.66), 0.52),
        ((0.48, 0.32, 0.38), (-12, 22, -30), (0.54, 0.48, 0.68), 0.54),
    ]
    for loc, rot, sc, rad in crusts:
        b.add_icosphere(1, rad, loc=loc, rot_deg=rot, scale=sc, mat="Mat_Basalt", flatten_bottom_z=0.0)

    # Erupting gold/magenta core shards on top
    shards = [
        ((0.00, 0.00, 0.90), (6, -6, 15), 0.19, 0.66, 0.34, "Mat_UnobtainiumEmissive"),
        ((-0.18, -0.14, 0.84), (24, -18, 0), 0.14, 0.52, 0.26, "Mat_AmberTrim"),
        ((0.20, 0.12, 0.86), (-20, 22, 10), 0.14, 0.50, 0.26, "Mat_UnobtainiumEmissive"),
    ]
    for base_loc, rot_deg, r, sh, th, mat in shards:
        _add_hex_crystal_prong(b, base_loc, rot_deg, r, sh, th, mat)
    return [b.build_object(snap_z_zero=True)]


def build_env_lantern_post(mats):
    """#39 Env_LanternPost.fbx (<340 tris, 0.8x3.4x0.8m, timber post + iron arm + child Lantern_Lamp)."""
    root = MeshPartBuilder("Env_LanternPost", mats)
    # Stone/iron base footing
    root.add_taper_box((0.46, 0.46), (0.34, 0.34), 0.32, loc=(0, 0, 0.0), mat="Mat_Basalt")
    # Main vertical timber post (Z=0.28..3.40)
    root.add_box((0.22, 0.22, 3.12), loc=(0, 0, 1.84), mat="Mat_Timber", bevel=0.01)
    # Iron strap collars along post
    for cz in (0.95, 2.05, 3.06):
        root.add_box((0.25, 0.25, 0.08), loc=(0, 0, cz), mat="Mat_Steel")
    # Horizontal iron/timber cross-arm extending -Y + diagonal brace
    root.add_box((0.12, 0.72, 0.12), loc=(0, -0.32, 3.12), mat="Mat_Steel")
    _add_beam(root, (0, -0.11, 2.52), (0, -0.50, 3.08), (0.10, 0.10), (0.10, 0.10), mat="Mat_Timber")
    # Top hook ring
    root.add_box((0.06, 0.06, 0.10), loc=(0, -0.58, 3.02), mat="Mat_ReinforcedSteel")
    obj_root = root.build_object(snap_z_zero=True)

    # Child Lantern_Lamp pivoted at suspension ring (0, -0.58, 2.96) for gentle sway
    lamp = MeshPartBuilder("Lantern_Lamp", mats)
    # Chain link down from (0,0,0)
    lamp.add_box((0.04, 0.04, 0.18), loc=(0, 0, -0.09), mat="Mat_Steel")
    # Iron lantern roof cap
    lamp.add_cone(0.20, 0.05, 0.12, segments=6, loc=(0, 0, -0.22), mat="Mat_ReinforcedSteel")
    # Glowing amber lantern glass core
    lamp.add_cone(0.14, 0.14, 0.26, segments=6, loc=(0, 0, -0.40), mat="Mat_AmberTrim")
    # Iron bottom base
    lamp.add_cone(0.12, 0.18, 0.07, segments=6, loc=(0, 0, -0.56), mat="Mat_ReinforcedSteel")
    obj_lamp = lamp.build_object(location=(0, -0.58, 2.96), apply_location=False)
    obj_lamp.parent = obj_root

    return [obj_root, obj_lamp]


def build_prop_floor_chevron(mats):
    """#40 Prop_FloorChevron.fbx (<80 tris, 1.1x0.06x0.9m, sleek V-chevron pointing -Y -> Unity +Z)."""
    b = MeshPartBuilder("Prop_FloorChevron", mats)
    # 6-point V-chevron prism cleanly split along X=0 so all faces are convex quads (0 self-overlap)
    # Outer apex points -Y (Unity +Z forward); wings sweep toward +Y, +-X
    pts_2d = [
        (0.00, -0.45),   # 0: apex outer (-Y)
        (-0.55, 0.30),   # 1: left outer wing tip
        (-0.41, 0.45),   # 2: left inner wing end
        (0.00, -0.18),   # 3: apex inner
        (0.41, 0.45),    # 4: right inner wing end
        (0.55, 0.30),    # 5: right outer wing tip
    ]
    z0, z1 = 0.00, 0.05
    bot = [b.bm.verts.new((x, y, z0)) for x, y in pts_2d]
    top = [b.bm.verts.new((x, y, z1)) for x, y in pts_2d]
    faces = [
        # Top surface (2 convex quads)
        b.bm.faces.new([top[0], top[3], top[2], top[1]]),
        b.bm.faces.new([top[0], top[5], top[4], top[3]]),
        # Bottom surface (2 convex quads, reversed winding)
        b.bm.faces.new([bot[0], bot[1], bot[2], bot[3]]),
        b.bm.faces.new([bot[0], bot[3], bot[4], bot[5]]),
        # Perimeter side walls (6 quads)
        b.bm.faces.new([bot[0], top[0], top[1], bot[1]]),
        b.bm.faces.new([bot[1], top[1], top[2], bot[2]]),
        b.bm.faces.new([bot[2], top[2], top[3], bot[3]]),
        b.bm.faces.new([bot[3], top[3], top[4], bot[4]]),
        b.bm.faces.new([bot[4], top[4], top[5], bot[5]]),
        b.bm.faces.new([bot[5], top[5], top[0], bot[0]]),
    ]
    b._assign_faces(faces, "Mat_FloorChevronGlow")
    return [b.build_object(snap_z_zero=True)]
