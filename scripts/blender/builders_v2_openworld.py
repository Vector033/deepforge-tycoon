"""Builders for DeepCore Tycoon V2 Open-World, Monster & Factory Assets (#23-#31)."""

import math
from mathutils import Matrix, Vector
import bmesh

from asset_utils import MeshPartBuilder


def _add_oriented_beam(
    b: MeshPartBuilder,
    p0,
    p1,
    bottom_size=(0.12, 0.12),
    top_size=(0.10, 0.10),
    mat="Mat_DeepSlate",
    bevel=0.0,
):
    """Creates a tapered rectangular strut from p0 to p1 in world/local space."""
    v0 = Vector(p0)
    v1 = Vector(p1)
    delta = v1 - v0
    length = delta.length
    if length < 1e-4:
        return
    rot = delta.normalized().to_track_quat("Z", "Y").to_euler("XYZ")
    rot_deg = (math.degrees(rot.x), math.degrees(rot.y), math.degrees(rot.z))
    b.add_taper_box(
        bottom_size=bottom_size,
        top_size=top_size,
        height=length,
        loc=tuple(v0),
        rot_deg=rot_deg,
        mat=mat,
        bevel=bevel,
    )


def build_monster_crystal_crawler(mats):
    """#23 Monster_CrystalCrawler.fbx (<900 tris, 1.5x0.9x1.7m, eyes -Y, child Crawler_Body)."""
    root = MeshPartBuilder("Monster_CrystalCrawler", mats)

    # 6 articulated legs anchored at Z=0 and rising into Crawler_Body socket (Z=0.40)
    leg_specs = [
        # (side_sign, foot_xy, knee_xyz, socket_xyz)
        (-1, (-0.68, -0.44), (-0.52, -0.34, 0.56), (-0.26, -0.26, 0.42)),
        (1, (0.68, -0.44), (0.52, -0.34, 0.56), (0.26, -0.26, 0.42)),
        (-1, (-0.74, 0.04), (-0.56, 0.06, 0.60), (-0.28, 0.04, 0.44)),
        (1, (0.74, 0.04), (0.56, 0.06, 0.60), (0.28, 0.04, 0.44)),
        (-1, (-0.66, 0.52), (-0.50, 0.42, 0.56), (-0.24, 0.34, 0.42)),
        (1, (0.66, 0.52), (0.50, 0.42, 0.56), (0.24, 0.34, 0.42)),
    ]
    for _, (fx, fy), knee, sock in leg_specs:
        foot_pt = (fx, fy, 0.03)
        # Claw pad touching Z=0
        root.add_taper_box((0.11, 0.14), (0.07, 0.09), 0.07, loc=(fx, fy, 0.0), mat="Mat_Titanium")
        _add_oriented_beam(root, foot_pt, knee, (0.08, 0.08), (0.11, 0.11), mat="Mat_DeepSlate")
        _add_oriented_beam(root, knee, sock, (0.11, 0.11), (0.12, 0.12), mat="Mat_ReinforcedSteel")
        root.add_octahedron(0.065, loc=knee, scale=(0.9, 0.9, 1.1), mat="Mat_CobaltEmissive")

    obj_root = root.build_object()

    # Child Crawler_Body wrapper (pivot at body center Z=0.42 for bob/lunge)
    body = MeshPartBuilder("Crawler_Body", mats)
    # Main faceted slate carapace
    body.add_icosphere(1, 0.46, loc=(0, 0.08, 0.06), scale=(0.96, 1.32, 0.58), mat="Mat_DeepSlate")
    # Armored abdomen + dorsal spine ridge
    body.add_taper_box((0.52, 0.48), (0.30, 0.28), 0.24, loc=(0, 0.32, 0.18), rot_deg=(-12, 0, 0), mat="Mat_Basalt")
    body.add_taper_box((0.46, 0.40), (0.34, 0.32), 0.18, loc=(0, -0.14, 0.20), rot_deg=(10, 0, 0), mat="Mat_ReinforcedSteel")
    # Front head plate + 4 glowing cyan eyes facing -Y (Unity +Z forward)
    body.add_box((0.54, 0.32, 0.28), loc=(0, -0.50, 0.02), mat="Mat_Basalt", bevel=0.02)
    for ex, ey, ez, sz in [
        (-0.14, -0.66, 0.08, (0.10, 0.06, 0.08)),
        (0.14, -0.66, 0.08, (0.10, 0.06, 0.08)),
        (-0.24, -0.62, 0.01, (0.07, 0.05, 0.06)),
        (0.24, -0.62, 0.01, (0.07, 0.05, 0.06)),
    ]:
        body.add_box(sz, loc=(ex, ey, ez), mat="Mat_CobaltEmissive")
    # Forward crystal mandibles (-Y)
    for sx in (-1, 1):
        _add_oriented_beam(
            body,
            (sx * 0.20, -0.58, -0.06),
            (sx * 0.09, -0.86, -0.09),
            (0.09, 0.09),
            (0.02, 0.02),
            mat="Mat_CrystalEmissive",
        )
    # Dorsal glowing crystal back spikes
    spikes = [
        ((0.0, 0.02, 0.28), (12, 0, 0), 0.14, 0.02, 0.34, "Mat_CrystalEmissive"),
        ((-0.20, 0.20, 0.24), (18, -22, 0), 0.11, 0.02, 0.28, "Mat_CobaltEmissive"),
        ((0.20, 0.20, 0.24), (18, 22, 0), 0.11, 0.02, 0.28, "Mat_CobaltEmissive"),
        ((0.0, 0.38, 0.26), (26, 0, 0), 0.12, 0.02, 0.30, "Mat_CrystalEmissive"),
    ]
    for loc, rot, r1, r2, h, mat in spikes:
        body.add_taper_box((r1, r1), (r2, r2), h, loc=loc, rot_deg=rot, mat=mat)

    obj_body = body.build_object(location=(0, 0, 0.42), apply_location=False)
    obj_body.parent = obj_root
    return [obj_root, obj_body]


def build_monster_magma_golem(mats):
    """#24 Monster_MagmaGolem.fbx (<1200 tris, 2.0x2.6x1.6m, chest/eyes -Y, child Golem_Upper)."""
    root = MeshPartBuilder("Monster_MagmaGolem", mats)

    # Heavy basalt legs & feet planted at Z=0
    for sx in (-0.42, 0.42):
        # Wide foot pad
        root.add_taper_box((0.52, 0.68), (0.44, 0.56), 0.26, loc=(sx, -0.04, 0.0), mat="Mat_Basalt")
        # Shin & thigh column
        root.add_taper_box((0.40, 0.44), (0.46, 0.48), 0.48, loc=(sx, 0.0, 0.24), mat="Mat_DeepSlate")
        root.add_box((0.48, 0.50, 0.42), loc=(sx, 0.02, 0.88), mat="Mat_Basalt")
        # Glowing knee crack facing -Y
        root.add_box((0.24, 0.08, 0.12), loc=(sx, -0.24, 0.54), mat="Mat_MagmaEmissive")
    # Armored waist pelvis bridge
    root.add_taper_box((1.02, 0.64), (0.90, 0.58), 0.26, loc=(0, 0.02, 0.90), mat="Mat_ReinforcedSteel")

    obj_root = root.build_object()

    # Child Golem_Upper wrapper (waist pivot Z=1.08 for stomp/slam)
    upper = MeshPartBuilder("Golem_Upper", mats)
    # Broad basalt torso
    upper.add_taper_box((0.88, 0.62), (1.36, 0.86), 0.98, loc=(0, 0.02, 0.0), mat="Mat_Basalt", bevel=0.03)
    # Dorsal volcanic spine plates (+Y back)
    for pz, pw in [(0.32, 0.56), (0.64, 0.68)]:
        upper.add_box((pw, 0.24, 0.22), loc=(0, 0.42, pz), rot_deg=(15, 0, 0), mat="Mat_DeepSlate")
    # Glowing magma chest core facing -Y (Unity +Z forward)
    upper.add_box((0.54, 0.14, 0.48), loc=(0, -0.38, 0.56), mat="Mat_MagmaEmissive")
    upper.add_octahedron(0.18, loc=(0, -0.45, 0.56), scale=(1.1, 0.6, 1.1), mat="Mat_AmberTrim")
    # Chest frame ribs around core
    for sx in (-0.34, 0.34):
        upper.add_box((0.18, 0.18, 0.58), loc=(sx, -0.36, 0.56), rot_deg=(0, sx * -25, 0), mat="Mat_DeepSlate")
    # Broad shoulder pauldrons
    for sx in (-0.82, 0.82):
        upper.add_taper_box((0.54, 0.62), (0.36, 0.44), 0.38, loc=(sx, 0.0, 0.78), rot_deg=(0, sx * -14, 0), mat="Mat_DeepSlate")
        upper.add_box((0.30, 0.12, 0.10), loc=(sx, -0.26, 0.88), mat="Mat_MagmaEmissive")

    # Head + brow + glowing magma eyes (-Y) + horns
    upper.add_box((0.54, 0.48, 0.44), loc=(0, -0.14, 1.14), mat="Mat_Basalt", bevel=0.02)
    upper.add_box((0.58, 0.16, 0.12), loc=(0, -0.34, 1.24), mat="Mat_DeepSlate")
    for ex in (-0.13, 0.13):
        upper.add_box((0.12, 0.08, 0.08), loc=(ex, -0.39, 1.16), mat="Mat_MagmaEmissive")
    # Swept basalt horns
    for sx in (-1, 1):
        _add_oriented_beam(
            upper,
            (sx * 0.24, -0.06, 1.30),
            (sx * 0.42, -0.18, 1.52),
            (0.14, 0.14),
            (0.04, 0.04),
            mat="Mat_AmberTrim",
        )

    # Heavy basalt arms & magma-knuckle fists (forward stance toward -Y)
    for sx in (-1, 1):
        shoulder_pt = (sx * 0.84, -0.02, 0.74)
        elbow_pt = (sx * 0.92, -0.10, 0.28)
        fist_pt = (sx * 0.82, -0.30, -0.18)
        _add_oriented_beam(upper, shoulder_pt, elbow_pt, (0.30, 0.30), (0.28, 0.28), mat="Mat_Basalt")
        _add_oriented_beam(upper, elbow_pt, fist_pt, (0.34, 0.34), (0.42, 0.42), mat="Mat_DeepSlate")
        # Heavy fist block & glowing knuckles facing -Y
        upper.add_box((0.44, 0.46, 0.42), loc=(sx * 0.82, -0.32, -0.22), mat="Mat_Basalt", bevel=0.025)
        upper.add_box((0.32, 0.10, 0.16), loc=(sx * 0.82, -0.54, -0.24), mat="Mat_MagmaEmissive")

    obj_upper = upper.build_object(location=(0, 0, 1.08), apply_location=False)
    obj_upper.parent = obj_root
    return [obj_root, obj_upper]


def build_env_cliff_wall_modular(mats):
    """#25 Env_CliffWall_Modular.fbx (<600 tris, 10.0x8.0x4.5m, pivot Y=0, flat back +Y)."""
    b = MeshPartBuilder("Env_CliffWall_Modular", mats)
    # Flat back slab anchored at Z=0..7.5, +Y back face at y=+2.25
    b.add_box((10.00, 1.60, 7.50), loc=(0.0, 1.45, 3.75), mat="Mat_Sandstone", bevel=0.06)

    # Lower DeepSlate canyon strata buttresses (Z=0..2.35)
    b.add_taper_box((10.00, 3.80), (9.60, 3.00), 2.35, loc=(0.0, 0.35, 0.0), mat="Mat_DeepSlate", bevel=0.06)

    # Sculpted faceted Sandstone mid-cliff crags jutting toward -Y
    crags = [
        ((-3.30, -0.25, 1.80), (3.40, 3.40), (2.70, 2.30), 5.65),
        ((-0.40, -0.55, 1.90), (3.60, 3.60), (2.90, 2.50), 5.55),
        ((2.90, -0.30, 1.85), (4.10, 3.40), (3.30, 2.40), 5.60),
    ]
    for loc, bot, top, h in crags:
        b.add_taper_box(bot, top, h, loc=loc, mat="Mat_Sandstone", bevel=0.08)

    # Lower front boulder outcrops for silhouette break
    b.add_taper_box((3.10, 2.40), (2.10, 1.50), 3.40, loc=(-2.40, -0.95, 0.0), mat="Mat_DeepSlate", bevel=0.06)
    b.add_taper_box((3.40, 2.60), (2.30, 1.60), 3.80, loc=(1.80, -1.05, 0.0), mat="Mat_Sandstone", bevel=0.06)

    # Stepped Grass cap along top rim (Z=7.30..8.00)
    b.add_taper_box((10.00, 3.40), (9.40, 2.90), 0.70, loc=(0.0, 0.60, 7.30), mat="Mat_Grass", bevel=0.05)
    b.add_taper_box((4.40, 2.30), (3.80, 1.80), 0.45, loc=(-2.10, 0.15, 7.55), mat="Mat_Grass", bevel=0.04)
    return [b.build_object(snap_z_zero=True)]


def build_env_tunnel_arch(mats):
    """#26 Env_TunnelArch.fbx (<500 tris, 6.5x5.2x4.0m, open pass-through + hanging lantern)."""
    b = MeshPartBuilder("Env_TunnelArch", mats)

    # Outer rock rib pillars (X=+-2.75, open center X=-2.0..+2.0)
    for sx in (-1, 1):
        b.add_taper_box((1.50, 4.00), (1.15, 3.70), 4.65, loc=(sx * 2.50, 0.0, 0.0), mat="Mat_DeepSlate")
        # Front & rear timber frame posts (X=+-2.05)
        for sy in (-1.65, 1.65):
            b.add_box((0.30, 0.30, 4.30), loc=(sx * 2.02, sy, 2.15), mat="Mat_Timber")
            # Steel base footing plate
            b.add_box((0.42, 0.42, 0.22), loc=(sx * 2.02, sy, 0.11), mat="Mat_ReinforcedSteel")
            # Diagonal timber knee brace
            _add_oriented_beam(
                b,
                (sx * 1.98, sy, 3.35),
                (sx * 1.20, sy, 4.28),
                (0.20, 0.20),
                (0.20, 0.20),
                mat="Mat_Timber",
            )

    # Top rock arch crown (Z=4.35..5.20)
    b.add_taper_box((6.40, 4.00), (5.20, 3.60), 0.85, loc=(0.0, 0.0, 4.35), mat="Mat_DeepSlate")

    # Front & rear timber crossbeams + steel gusset collars
    for sy in (-1.65, 0.0, 1.65):
        b.add_box((4.50, 0.34, 0.34), loc=(0.0, sy, 4.22), mat="Mat_Timber")
    for sx in (-1.95, 1.95):
        for sy in (-1.65, 1.65):
            b.add_box((0.40, 0.40, 0.40), loc=(sx, sy, 4.22), mat="Mat_Steel")

    # Hanging amber lantern centered on front -Y beam (Z=3.58..4.15, clear above 2m player)
    b.add_cone(0.03, 0.03, 0.32, segments=6, loc=(0.0, -1.65, 3.94), mat="Mat_Steel")
    b.add_cone(0.22, 0.06, 0.12, segments=6, loc=(0.0, -1.65, 3.78), mat="Mat_ReinforcedSteel")
    b.add_cone(0.16, 0.16, 0.24, segments=6, loc=(0.0, -1.65, 3.62), mat="Mat_AmberTrim")
    b.add_cone(0.14, 0.20, 0.08, segments=6, loc=(0.0, -1.65, 3.48), mat="Mat_ReinforcedSteel")
    return [b.build_object(snap_z_zero=True)]


def build_env_stalactite_cluster(mats):
    """#27 Env_StalactiteCluster.fbx (<350 tris, 2.4x3.2x2.4m, pivot TOP Z=0 ceiling anchor)."""
    b = MeshPartBuilder("Env_StalactiteCluster", mats)

    # Ceiling anchor slab flush at Z=0.0 (extends downward to Z=-0.26)
    b.add_taper_box((1.70, 1.70), (2.35, 2.35), 0.26, loc=(0.0, 0.0, -0.26), mat="Mat_DeepSlate")

    # 3 sharp inverted spikes hanging downward (-Z)
    spikes = [
        ((0.0, 0.0, -1.55), 0.04, 0.52, 2.90, "Mat_DeepSlate"),
        ((0.68, -0.40, -1.15), 0.03, 0.38, 2.10, "Mat_Basalt"),
        ((-0.65, 0.44, -0.92), 0.03, 0.34, 1.68, "Mat_DeepSlate"),
    ]
    for loc, r_bot, r_top, depth, mat in spikes:
        b.add_cone(r_bot, r_top, depth, segments=6, loc=loc, mat=mat)

    # Glowing crystal tips at lower tips (extending down to Z=-3.20)
    b.add_taper_box((0.02, 0.02), (0.14, 0.14), 0.48, loc=(0.0, 0.0, -3.20), mat="Mat_CrystalEmissive")
    b.add_taper_box((0.02, 0.02), (0.11, 0.11), 0.36, loc=(0.68, -0.40, -2.32), mat="Mat_CobaltEmissive")
    b.add_taper_box((0.02, 0.02), (0.10, 0.10), 0.30, loc=(-0.65, 0.44, -1.86), mat="Mat_CrystalEmissive")
    # Side crystal outgrowth
    b.add_taper_box((0.02, 0.02), (0.12, 0.12), 0.42, loc=(-0.36, -0.25, -1.35), rot_deg=(28, -24, 0), mat="Mat_CobaltEmissive")

    obj = b.build_object()
    # Snap max Z strictly to 0.0 so ceiling anchor is exact
    max_z = max(v.co.z for v in obj.data.vertices)
    if abs(max_z) > 1e-5:
        for v in obj.data.vertices:
            v.co.z -= max_z
    return [obj]


def build_env_magma_pool_vent(mats):
    """#28 Env_MagmaPoolVent.fbx (<400 tris, 4.0x0.9x4.0m, basalt crater rim + magma center)."""
    b = MeshPartBuilder("Env_MagmaPoolVent", mats)

    # Recessed glowing magma floor disc (Z=0.0..0.14)
    b.add_cone(1.62, 1.56, 0.14, segments=8, loc=(0.0, 0.0, 0.07), mat="Mat_MagmaEmissive")
    # Inner bright amber thermal vent core spots
    b.add_cone(0.68, 0.62, 0.06, segments=6, loc=(0.0, 0.0, 0.15), mat="Mat_AmberTrim")
    b.add_cone(0.28, 0.22, 0.10, segments=6, loc=(0.45, -0.35, 0.15), mat="Mat_Basalt")

    # 8 cracked basalt crater rim wedges around r=1.55 (leaving slight magma fissure gaps)
    heights = [0.68, 0.88, 0.56, 0.82, 0.72, 0.90, 0.62, 0.78]
    for i in range(8):
        ang = math.radians(i * 45.0)
        rx = math.cos(ang) * 1.56
        ry = math.sin(ang) * 1.56
        h = heights[i]
        mat = "Mat_Basalt" if i % 2 == 0 else "Mat_DeepSlate"
        b.add_taper_box(
            (1.16, 0.92),
            (0.76, 0.54),
            h,
            loc=(rx, ry, 0.0),
            rot_deg=(0, 0, i * 45.0 + 90.0),
            mat=mat,
        )
        # Small magma fissure wedge glowing in every second gap
        if i % 2 == 0:
            ang_gap = math.radians(i * 45.0 + 22.5)
            b.add_box(
                (0.18, 0.55, 0.18),
                loc=(math.cos(ang_gap) * 1.58, math.sin(ang_gap) * 1.58, 0.12),
                rot_deg=(0, 0, i * 45.0 + 22.5 + 90.0),
                mat="Mat_MagmaEmissive",
            )
    return [b.build_object(snap_z_zero=True)]


def build_env_breakable_rock_block(mats):
    """#29 Env_BreakableRockBlock.fbx (<350 tris, 3.2x2.8x1.4m, diggable rock barrier + glowing seams)."""
    b = MeshPartBuilder("Env_BreakableRockBlock", mats)

    # Stacked faceted rock barrier blocks (total ~3.2 x 1.4 x 2.8m)
    boulders = [
        ((-0.78, 0.0, 0.70), (0, 0, 12), (1.05, 0.75, 0.85), 0.85, "Mat_DeepSlate"),
        ((0.76, -0.04, 0.72), (0, 0, -18), (1.02, 0.72, 0.88), 0.85, "Mat_Sandstone"),
        ((0.0, 0.05, 1.35), (10, 14, 0), (1.15, 0.68, 0.92), 0.90, "Mat_Basalt"),
        ((-0.72, 0.04, 1.98), (14, -12, 8), (0.92, 0.66, 0.82), 0.82, "Mat_Sandstone"),
        ((0.68, -0.05, 2.02), (-12, 16, -10), (0.96, 0.64, 0.84), 0.82, "Mat_DeepSlate"),
    ]
    for loc, rot, sc, rad, mat in boulders:
        b.add_icosphere(1, rad, loc=loc, rot_deg=rot, scale=sc, mat=mat, flatten_bottom_z=0.0)

    # Glowing fissure seams visible on both front (-Y) and back (+Y) faces
    for sy in (-0.56, 0.56):
        b.add_box((1.95, 0.14, 0.14), loc=(-0.15, sy, 1.48), rot_deg=(0, 26, 0), mat="Mat_MagmaEmissive")
        b.add_box((1.55, 0.14, 0.12), loc=(0.35, sy, 1.12), rot_deg=(0, -32, 0), mat="Mat_AmberTrim")
        b.add_box((1.10, 0.14, 0.10), loc=(-0.55, sy, 2.05), rot_deg=(0, -18, 0), mat="Mat_MagmaEmissive")
    return [b.build_object(snap_z_zero=True)]


def build_prop_build_socket(mats):
    """#30 Prop_BuildSocket.fbx (<320 tris, 2.6x0.14x2.6m, modular factory socket)."""
    b = MeshPartBuilder("Prop_BuildSocket", mats)

    # Low-profile recessed dark base plate (2.40 x 2.40 x 0.05)
    b.add_box((2.40, 2.40, 0.05), loc=(0.0, 0.0, 0.025), mat="Mat_DarkBelt")

    # Recessed cyan hologram grid crossbars + center diamond ring (segments=4 -> 32 tris)
    for pos in (-0.55, 0.55):
        b.add_box((2.05, 0.06, 0.02), loc=(0.0, pos, 0.055), mat="Mat_CobaltEmissive")
        b.add_box((0.06, 2.05, 0.02), loc=(pos, 0.0, 0.055), mat="Mat_CobaltEmissive")
    b.add_hollow_ring(outer_r=0.46, inner_r=0.34, height=0.02, segments=4, loc=(0.0, 0.0, 0.05), mat="Mat_CobaltEmissive")

    # 4 heavy corner brackets rising to Z=0.14m + amber corner indicator studs
    for sx in (-1, 1):
        for sy in (-1, 1):
            b.add_box((0.52, 0.52, 0.14), loc=(sx * 1.04, sy * 1.04, 0.07), mat="Mat_ReinforcedSteel")
            b.add_box((0.16, 0.16, 0.04), loc=(sx * 0.90, sy * 0.90, 0.08), mat="Mat_AmberTrim")

    # 4 perimeter industrial side rails connecting corner brackets (2.6m total span)
    for sy in (-1.22, 1.22):
        b.add_box((1.56, 0.16, 0.10), loc=(0.0, sy, 0.05), mat="Mat_Titanium")
    for sx in (-1.22, 1.22):
        b.add_box((0.16, 1.56, 0.10), loc=(sx, 0.0, 0.05), mat="Mat_Titanium")
    return [b.build_object(snap_z_zero=True)]


def build_prop_core_reactor_hall(mats):
    """#31 Prop_CoreReactorHall.fbx (<1800 tris, 5.5x6.5x5.5m, pedestal + 3 pylons + Core_Crystal child)."""
    root = MeshPartBuilder("Prop_CoreReactorHall", mats)

    # Stepped octagonal containment pedestal (diameter 5.5m, Z=0..1.35)
    root.add_cone(2.75, 2.55, 0.45, segments=8, loc=(0.0, 0.0, 0.225), mat="Mat_Basalt")
    root.add_cone(2.25, 2.05, 0.55, segments=8, loc=(0.0, 0.0, 0.725), mat="Mat_ReinforcedSteel")
    root.add_hollow_ring(outer_r=1.82, inner_r=1.32, height=0.35, segments=8, loc=(0.0, 0.0, 1.00), mat="Mat_Titanium")
    # Glowing lower reactor emitter well
    root.add_cone(1.30, 1.15, 0.18, segments=8, loc=(0.0, 0.0, 1.09), mat="Mat_CobaltEmissive")
    root.add_cone(0.65, 0.45, 0.25, segments=8, loc=(0.0, 0.0, 1.24), mat="Mat_AmberTrim")

    # 3 monumental angled energy pylons (back +Y and front-left / front-right)
    for deg in (90, 210, 330):
        rad = math.radians(deg)
        ca, sa = math.cos(rad), math.sin(rad)
        # Pylon footing
        root.add_taper_box(
            (0.90, 0.90), (0.68, 0.68), 1.15,
            loc=(ca * 2.15, sa * 2.15, 0.35), rot_deg=(0, 0, deg), mat="Mat_Basalt", bevel=0.03,
        )
        # Lower outward-angled strut -> elbow at r=2.45, Z=3.30
        p_base = (ca * 2.10, sa * 2.10, 1.45)
        p_elbow = (ca * 2.42, sa * 2.42, 3.30)
        p_crown = (ca * 1.45, sa * 1.45, 5.70)
        _add_oriented_beam(root, p_base, p_elbow, (0.58, 0.58), (0.48, 0.48), mat="Mat_Titanium", bevel=0.025)
        _add_oriented_beam(root, p_elbow, p_crown, (0.46, 0.46), (0.34, 0.34), mat="Mat_Steel", bevel=0.02)
        # Glowing emitter spike pointing inward toward Core_Crystal (Z=3.85)
        p_emit = (ca * 1.60, sa * 1.60, 3.80)
        _add_oriented_beam(root, p_elbow, p_emit, (0.24, 0.24), (0.08, 0.08), mat="Mat_CobaltEmissive", bevel=0.01)
        # Amber power collar at elbow
        root.add_box((0.56, 0.56, 0.20), loc=p_elbow, rot_deg=(0, 0, deg), mat="Mat_AmberTrim", bevel=0.015)

    # Upper octagonal halo containment ring connecting the 3 pylons (Z=5.60..6.00)
    root.add_hollow_ring(outer_r=1.78, inner_r=1.32, height=0.38, segments=8, loc=(0.0, 0.0, 5.60), mat="Mat_ReinforcedSteel")
    root.add_hollow_ring(outer_r=1.84, inner_r=1.70, height=0.14, segments=8, loc=(0.0, 0.0, 5.72), mat="Mat_AmberTrim")
    # Top spire finial up to Z=6.50
    for deg in (90, 210, 330):
        rad = math.radians(deg)
        root.add_cone(0.20, 0.04, 0.55, segments=6, loc=(math.cos(rad) * 1.54, math.sin(rad) * 1.54, 6.225), mat="Mat_UnobtainiumEmissive")

    obj_root = root.build_object(snap_z_zero=True)

    # Child Core_Crystal wrapper (centered at Z=3.85 for continuous Unity rotation)
    crystal = MeshPartBuilder("Core_Crystal", mats)
    crystal.add_octahedron(0.72, loc=(0.0, 0.0, 0.0), scale=(0.82, 0.82, 1.85), mat="Mat_UnobtainiumEmissive")
    # 4 orbiting crystal shards
    for i in range(4):
        ang = math.radians(i * 90.0 + 45.0)
        sx, sy = math.cos(ang) * 0.92, math.sin(ang) * 0.92
        crystal.add_octahedron(0.22, loc=(sx, sy, (i % 2 - 0.5) * 0.35), scale=(0.75, 0.75, 1.55), mat="Mat_CrystalEmissive")
    # Equatorial energy ring around crystal
    crystal.add_hollow_ring(outer_r=1.18, inner_r=1.06, height=0.10, segments=8, loc=(0.0, 0.0, -0.05), mat="Mat_CobaltEmissive")

    obj_crystal = crystal.build_object(location=(0.0, 0.0, 3.85), apply_location=False)
    obj_crystal.parent = obj_root
    return [obj_root, obj_crystal]
