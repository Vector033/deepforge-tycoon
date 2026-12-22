"""Builders for Refinery Machines (10-16), Gates & Pads (17-18), and Env_LowPolyKit (19)."""

from asset_utils import MeshPartBuilder


def build_refinery_hopper(mats):
    b = MeshPartBuilder("Machine_RefineryHopper", mats)
    # 4 corner legs (Z=0..0.95)
    for sx in (-0.68, 0.68):
        for sy in (-0.68, 0.68):
            b.add_box((0.20, 0.20, 0.95), loc=(sx, sy, 0.475), mat="Mat_ReinforcedSteel", bevel=0.02)
    # Lower chute box (Z=0.25..1.05) + side LED fill gauge
    b.add_box((1.24, 1.24, 0.80), loc=(0, 0, 0.65), mat="Mat_HammeredSteel", bevel=0.03)
    b.add_box((0.12, 0.12, 0.62), loc=(-0.66, 0, 0.68), mat="Mat_EmeraldScreen")
    b.add_box((0.12, 0.12, 0.62), loc=(0.66, 0, 0.68), mat="Mat_EmeraldScreen")
    # Clean inverted-pyramid funnel body (tapers smoothly from 1.24m chute to 2.32m rim)
    b.add_taper_box((1.24, 1.24), (2.32, 2.32), 1.02, loc=(0, 0, 1.00), mat="Mat_HammeredSteel", bevel=0.03)
    # Recessed dark intake basin on top so funnel reads hollow
    b.add_box((1.96, 1.96, 0.08), loc=(0, 0, 2.01), mat="Mat_DarkBelt")
    b.add_box((1.10, 1.10, 0.06), loc=(0, 0, 2.04), mat="Mat_AmberTrim")
    # Amber top rim frame around the funnel mouth
    for loc, sz in [
        ((0, 1.14, 2.08), (2.44, 0.16, 0.14)),
        ((0, -1.14, 2.08), (2.44, 0.16, 0.14)),
        ((1.14, 0, 2.08), (0.16, 2.12, 0.14)),
        ((-1.14, 0, 2.08), (0.16, 2.12, 0.14)),
    ]:
        b.add_box(sz, loc=loc, mat="Mat_AmberTrim", bevel=0.02)
    return [b.build_object(uv_scale=0.45)]


def build_conveyor_segment(mats):
    b = MeshPartBuilder("Machine_ConveyorSegment", mats)
    # Belt deck at Z=0.42 (clean scrolling chevron texture in ConveyorSpine drives forward direction)
    b.add_box((1.24, 3.00, 0.14), loc=(0, 0, 0.42), mat="Mat_DarkBelt")
    # Side rails
    b.add_box((0.18, 3.00, 0.30), loc=(-0.71, 0, 0.45), mat="Mat_HammeredSteel", bevel=0.02)
    b.add_box((0.18, 3.00, 0.30), loc=(0.71, 0, 0.45), mat="Mat_HammeredSteel", bevel=0.02)
    # 2 cross support legs cleanly clear of belt deck underside (Z=0.00..0.344)
    for py in (-1.05, 1.05):
        b.add_box((1.44, 0.18, 0.344), loc=(0, py, 0.172), mat="Mat_ReinforcedSteel")
    return [b.build_object(uv_scale=0.5)]


def build_ore_cleaner(mats):
    b = MeshPartBuilder("Machine_OreCleaner", mats)
    # Side pillars (open center for conveyor)
    for sx in (-0.92, 0.92):
        b.add_box((0.36, 2.40, 2.00), loc=(sx, 0, 1.00), mat="Mat_ReinforcedSteel", bevel=0.03)
        b.add_box((0.40, 1.80, 0.14), loc=(sx, 0, 1.25), mat="Mat_CobaltEmissive", bevel=0.015)
    # Overhead wash hood
    b.add_box((2.20, 2.55, 0.48), loc=(0, 0, 2.16), mat="Mat_Steel", bevel=0.04)
    b.add_box((1.70, 2.60, 0.16), loc=(0, 0, 1.86), mat="Mat_CobaltEmissive", bevel=0.02)
    # 4 spray nozzles under hood
    for nx in (-0.42, 0.42):
        for ny in (-0.55, 0.55):
            b.add_cone(0.08, 0.14, 0.22, segments=6, loc=(nx, ny, 1.70), mat="Mat_CobaltEmissive")
    return [b.build_object()]


def build_smelter_furnace(mats):
    b = MeshPartBuilder("Machine_SmelterFurnace", mats)
    # Side walls (open center tunnel for belt)
    for sx in (-0.95, 0.95):
        b.add_box((0.50, 2.60, 1.80), loc=(sx, 0, 0.90), mat="Mat_DeepSlate", bevel=0.03)
    # Upper furnace body
    b.add_box((2.40, 2.65, 0.85), loc=(0, 0, 1.95), mat="Mat_Steel", bevel=0.04)
    # Glowing fire mouth trim front/back
    for fy in (-1.34, 1.34):
        b.add_box((1.35, 0.12, 0.22), loc=(0, fy, 1.48), mat="Mat_MagmaEmissive", bevel=0.02)
    b.add_box((1.20, 2.30, 0.10), loc=(0, 0, 1.45), mat="Mat_MagmaEmissive")
    # Tapered chimney stack to Z=2.8
    b.add_taper_box((1.10, 1.10), (0.76, 0.76), 0.55, loc=(0, 0, 2.25), mat="Mat_ReinforcedSteel", bevel=0.03)
    b.add_box((0.86, 0.86, 0.12), loc=(0, 0, 2.74), mat="Mat_AmberTrim", bevel=0.02)
    return [b.build_object()]


def build_splitter_multiplier(mats):
    # Body with open pass-through
    body = MeshPartBuilder("Splitter_Body", mats)
    for sx in (-0.96, 0.96):
        body.add_box((0.44, 2.40, 2.00), loc=(sx, 0, 1.00), mat="Mat_Titanium", bevel=0.03)
        body.add_box((0.48, 0.30, 0.90), loc=(sx, 0, 1.25), mat="Mat_CrystalEmissive", bevel=0.02)
    body.add_box((2.36, 0.65, 0.35), loc=(0, 0, 2.02), mat="Mat_Steel", bevel=0.03)
    obj_body = body.build_object()

    # Rotating prism child (local pivot at center (0, 0, 1.38))
    prism = MeshPartBuilder("Splitter_Prism", mats)
    prism.add_octahedron(0.38, loc=(0, 0, 0), scale=(0.85, 0.85, 1.45), mat="Mat_CrystalEmissive")
    obj_prism = prism.build_object(location=(0, 0, 1.38), apply_location=False)
    obj_prism.parent = obj_body
    return [obj_body, obj_prism]


def build_seller_terminal(mats):
    b = MeshPartBuilder("Machine_SellerTerminal", mats)
    # Vault base (+Y in Blender exports to -Z in Unity, facing the incoming conveyor belt!)
    b.add_box((2.32, 2.12, 1.65), loc=(0, 0, 0.825), mat="Mat_HammeredSteel", bevel=0.04)
    b.add_box((2.40, 2.20, 0.22), loc=(0, 0, 0.11), mat="Mat_ArcaneRuneMetal", bevel=0.02)
    # Laser assay scanner arch mouth facing +Y (Unity -Z toward conveyor)
    b.add_box((1.32, 0.26, 0.78), loc=(0, 1.00, 0.62), mat="Mat_DarkBelt", bevel=0.02)
    b.add_box((1.44, 0.14, 0.12), loc=(0, 1.06, 1.05), mat="Mat_CobaltEmissive", bevel=0.015)
    b.add_box((1.54, 0.12, 0.10), loc=(0, 1.04, 1.18), mat="Mat_BronzeGold")
    # Top monitor housing + green assay cash screen facing +Y (Unity -Z toward conveyor & player)
    b.add_box((1.84, 1.18, 0.86), loc=(0, -0.15, 2.05), mat="Mat_HammeredSteel", bevel=0.03)
    b.add_box((1.48, 0.08, 0.60), loc=(0, 0.45, 2.08), mat="Mat_EmeraldScreen")
    b.add_cone(0.05, 0.03, 0.35, segments=6, loc=(0.65, -0.35, 2.45), mat="Mat_BronzeGold")
    return [b.build_object(uv_scale=0.45)]


def build_auto_miner(mats):
    rig = MeshPartBuilder("AutoMiner_Rig", mats)
    # Borehole rock collar ring at Z=0
    rig.add_hollow_ring(outer_r=0.92, inner_r=0.52, height=0.22, segments=8, loc=(0, 0, 0.0), mat="Mat_DeepSlate")
    # 3 angled A-frame timber+steel tripod legs: feet wide on Z=0, tops leaning INWARD into motor crown
    leg_angles = [0, 120, 240]
    import math
    for deg in leg_angles:
        rad = math.radians(deg)
        lx, ly = math.cos(rad) * 1.10, math.sin(rad) * 1.10
        rig.add_box((0.40, 0.40, 0.18), loc=(lx, ly, 0.09), mat="Mat_DeepSlate", bevel=0.02)
        rig.add_box(
            (0.20, 0.20, 2.85),
            loc=(lx * 0.70, ly * 0.70, 1.42),
            rot_deg=(math.sin(rad) * 15, math.cos(rad) * -15, 0),
            mat="Mat_WeatheredTimber",
            bevel=0.02,
        )
    # Side ore chute trough pointing toward +Y (or -Y)
    rig.add_taper_box((0.55, 0.45), (0.45, 0.35), 1.05, loc=(0, -0.78, 0.62), rot_deg=(65, 0, 0), mat="Mat_HammeredSteel", bevel=0.015)
    # Upper drill motor crown
    rig.add_cone(0.78, 0.62, 0.72, segments=8, loc=(0, 0, 2.95), mat="Mat_HammeredSteel")
    rig.add_cone(0.82, 0.82, 0.16, segments=8, loc=(0, 0, 2.65), mat="Mat_BronzeGold")
    obj_rig = rig.build_object(uv_scale=0.45)

    # Spinning auger child
    auger = MeshPartBuilder("AutoMiner_Auger", mats)
    auger.add_cone(0.04, 0.36, 2.40, segments=8, loc=(0, 0, 0), mat="Mat_HammeredSteel")
    for z_step, r_step in [(-0.70, 0.18), (-0.15, 0.28), (0.40, 0.38), (0.95, 0.46)]:
        auger.add_cone(r_step, r_step * 0.85, 0.14, segments=6, loc=(0, 0, z_step), mat="Mat_BronzeGold")
    obj_auger = auger.build_object(location=(0, 0, 1.35), apply_location=False, uv_scale=0.6)
    obj_auger.parent = obj_rig
    return [obj_rig, obj_auger]


def build_depth_gate(mats):
    arch = MeshPartBuilder("DepthGate_Arch", mats)
    for sx in (-1.65, 1.65):
        arch.add_box((0.70, 2.00, 3.60), loc=(sx, 0, 1.80), mat="Mat_ReinforcedSteel", bevel=0.04)
    arch.add_box((4.00, 2.15, 0.70), loc=(0, 0, 3.85), mat="Mat_Steel", bevel=0.04)
    arch.add_box((2.40, 2.22, 0.20), loc=(0, 0, 3.85), mat="Mat_AmberTrim", bevel=0.02)
    obj_arch = arch.build_object()

    door = MeshPartBuilder("DepthGate_Door", mats)
    door.add_box((2.65, 0.38, 3.45), loc=(0, 0, 1.725), mat="Mat_Titanium", bevel=0.03)
    door.add_box((2.35, 0.44, 0.28), loc=(0, 0, 1.80), mat="Mat_MagmaEmissive", bevel=0.02)
    obj_door = door.build_object(location=(0, 0, 0), apply_location=True)
    obj_door.parent = obj_arch
    return [obj_arch, obj_door]


def build_cavern_elevator(mats):
    frame = MeshPartBuilder("Elevator_Frame", mats)
    frame.add_box((3.90, 2.20, 0.20), loc=(0, 0, 0.10), mat="Mat_ReinforcedSteel", bevel=0.03)
    for sx in (-1.75, 1.75):
        for sy in (-0.90, 0.90):
            frame.add_box((0.26, 0.26, 3.80), loc=(sx, sy, 2.00), mat="Mat_Titanium", bevel=0.02)
    frame.add_box((3.90, 2.20, 0.35), loc=(0, 0, 4.02), mat="Mat_Steel", bevel=0.03)
    # Front beacon & gate at +Y (exports to Unity -Z facing player at Z=+18, and +Z on 180-deg Return Lift)
    frame.add_box((1.80, 0.40, 0.16), loc=(0, 0.98, 4.02), mat="Mat_CobaltEmissive")
    obj_frame = frame.build_object()

    gate = MeshPartBuilder("Elevator_Gate", mats)
    for gx in (-1.0, -0.35, 0.35, 1.0):
        gate.add_box((0.12, 0.12, 2.50), loc=(gx, 0.92, 1.45), mat="Mat_AmberTrim")
    gate.add_box((3.10, 0.16, 0.18), loc=(0, 0.92, 2.65), mat="Mat_Steel", bevel=0.02)
    obj_gate = gate.build_object(location=(0, 0, 0), apply_location=True)
    obj_gate.parent = obj_frame
    return [obj_frame, obj_gate]


def build_purchase_pad(mats):
    b = MeshPartBuilder("Prop_PurchasePad", mats)
    b.add_hollow_ring(outer_r=1.10, inner_r=0.84, height=0.14, segments=8, loc=(0, 0, 0), mat="Mat_ReinforcedSteel")
    b.add_cone(0.84, 0.84, 0.08, segments=8, loc=(0, 0, 0.04), mat="Mat_EmeraldScreen")
    return [b.build_object()]


def build_env_lowpoly_kit(mats):
    """Creates 5 modular biome props inside Env_LowPolyKit.fbx (each pivot Y=0)."""
    props = []

    # 1. Stylized Pine Tree
    pine = MeshPartBuilder("Env_PineTree", mats)
    pine.add_cone(0.24, 0.16, 1.40, segments=6, loc=(0, 0, 0.70), mat="Mat_Timber")
    pine.add_cone(1.15, 0.12, 1.40, segments=7, loc=(0, 0, 1.75), mat="Mat_PineNeedles")
    pine.add_cone(0.90, 0.10, 1.25, segments=7, loc=(0, 0, 2.65), mat="Mat_PineNeedles")
    pine.add_cone(0.62, 0.04, 1.10, segments=7, loc=(0, 0, 3.45), mat="Mat_PineNeedles")
    props.append(pine.build_object(location=(-8.0, 0, 0), apply_location=False, snap_z_zero=True))

    # 2. Quarry Boulder
    boulder = MeshPartBuilder("Env_QuarryBoulder", mats)
    boulder.add_icosphere(1, 1.05, loc=(0, 0, 0.55), scale=(1.2, 1.0, 0.75), mat="Mat_Sandstone", flatten_bottom_z=0.0)
    boulder.add_icosphere(1, 0.65, loc=(0.55, -0.35, 0.35), scale=(1.0, 0.9, 0.7), mat="Mat_DeepSlate", flatten_bottom_z=0.0)
    props.append(boulder.build_object(location=(-4.0, 0, 0), apply_location=False, snap_z_zero=True))

    # 3. Cavern Stalactite / Pillar
    pillar = MeshPartBuilder("Env_CavernPillar", mats)
    pillar.add_cone(0.75, 0.42, 2.20, segments=7, loc=(0, 0, 1.10), mat="Mat_DeepSlate")
    pillar.add_cone(0.42, 0.68, 2.00, segments=7, loc=(0, 0, 3.20), mat="Mat_DeepSlate")
    pillar.add_taper_box((0.22, 0.22), (0.04, 0.04), 0.75, loc=(0.42, -0.22, 1.10), rot_deg=(-20, 25, 0), mat="Mat_CrystalEmissive")
    props.append(pillar.build_object(location=(0.0, 0, 0), apply_location=False, snap_z_zero=True))

    # 4. Cracked Dynamite Wall (Scene 3)
    wall = MeshPartBuilder("Env_CrackedDynamiteWall", mats)
    wall.add_box((3.60, 0.95, 3.00), loc=(0, 0, 1.50), mat="Mat_DeepSlate", bevel=0.05)
    # Glowing blast fissures on both faces
    for sy in (-0.49, 0.49):
        wall.add_box((2.10, 0.08, 0.14), loc=(-0.15, sy, 1.55), rot_deg=(0, 28, 0), mat="Mat_MagmaEmissive")
        wall.add_box((1.50, 0.08, 0.14), loc=(0.35, sy, 1.25), rot_deg=(0, -35, 0), mat="Mat_AmberTrim")
    props.append(wall.build_object(location=(4.0, 0, 0), apply_location=False, snap_z_zero=True))

    # 5. Basalt Spire (Scene 4)
    spire = MeshPartBuilder("Env_BasaltSpire", mats)
    spire.add_cone(0.65, 0.35, 3.40, segments=6, loc=(0, 0, 1.70), mat="Mat_Basalt")
    spire.add_cone(0.42, 0.22, 2.20, segments=6, loc=(0.55, -0.25, 1.10), mat="Mat_Basalt")
    spire.add_cone(0.36, 0.18, 1.65, segments=6, loc=(-0.48, 0.30, 0.82), mat="Mat_Basalt")
    spire.add_cone(0.70, 0.62, 0.25, segments=6, loc=(0, 0, 0.125), mat="Mat_MagmaEmissive")
    props.append(spire.build_object(location=(8.0, 0, 0), apply_location=False, snap_z_zero=True))

    return props
