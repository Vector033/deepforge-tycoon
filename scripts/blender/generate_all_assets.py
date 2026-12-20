"""Headless Blender entry point: builds and exports all DeepCore Tycoon FBXs."""

import os
import sys

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

from asset_utils import clear_scene, ensure_palette_materials, export_fbx_unity, tri_count_of, bounds_of
from builders_tools_ores import (
    build_pickaxe_t1,
    build_pickaxe_t2,
    build_pickaxe_t3,
    build_dynamite_bundle,
    build_ore_scanner,
    build_ore_node_t1,
    build_ore_node_t2,
    build_ore_node_t3,
    build_ore_chunk_raw,
    build_ore_chunk_cleaned,
    build_ore_chunk_ingot,
)
from builders_machines_props import (
    build_refinery_hopper,
    build_conveyor_segment,
    build_ore_cleaner,
    build_smelter_furnace,
    build_splitter_multiplier,
    build_seller_terminal,
    build_auto_miner,
    build_depth_gate,
    build_cavern_elevator,
    build_purchase_pad,
    build_env_lowpoly_kit,
)
from builders_v2_openworld import (
    build_monster_crystal_crawler,
    build_monster_magma_golem,
    build_env_cliff_wall_modular,
    build_env_tunnel_arch,
    build_env_stalactite_cluster,
    build_env_magma_pool_vent,
    build_env_breakable_rock_block,
    build_prop_build_socket,
    build_prop_core_reactor_hall,
)

PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
OUT_DIR = os.path.join(PROJECT_ROOT, "MiningTycoon3D", "Assets", "Models")

ASSET_SPECS = [
    ("Tool_Pickaxe_T1_Iron.fbx", build_pickaxe_t1, 500, "Grip bottom Z=0"),
    ("Tool_Pickaxe_T2_Crystal.fbx", build_pickaxe_t2, 700, "Grip bottom Z=0"),
    ("Tool_Pickaxe_T3_Core.fbx", build_pickaxe_t3, 900, "Grip bottom Z=0"),
    ("Tool_DynamiteBundle.fbx", build_dynamite_bundle, 550, "Center (0,0,0)"),
    ("Tool_OreScanner.fbx", build_ore_scanner, 600, "Grip bottom Z=0"),
    ("OreNode_Tier1_TinIron.fbx", build_ore_node_t1, 650, "Floor base Y=0"),
    ("OreNode_Tier2_CrystalCobalt.fbx", build_ore_node_t2, 850, "Floor base Y=0"),
    ("OreNode_Tier3_Abyssal.fbx", build_ore_node_t3, 1000, "Floor base Y=0"),
    ("OreChunk_Raw.fbx", build_ore_chunk_raw, 150, "Center (0,0,0)"),
    ("OreChunk_Cleaned.fbx", build_ore_chunk_cleaned, 150, "Center (0,0,0)"),
    ("OreChunk_Ingot.fbx", build_ore_chunk_ingot, 150, "Center (0,0,0)"),
    ("Machine_RefineryHopper.fbx", build_refinery_hopper, 950, "Floor base Y=0"),
    ("Machine_ConveyorSegment.fbx", build_conveyor_segment, 450, "Floor base Y=0"),
    ("Machine_OreCleaner.fbx", build_ore_cleaner, 1250, "Floor base Y=0"),
    ("Machine_SmelterFurnace.fbx", build_smelter_furnace, 1450, "Floor base Y=0"),
    ("Machine_SplitterMultiplier.fbx", build_splitter_multiplier, 1150, "Floor base Y=0 + Prism wrapper"),
    ("Machine_SellerTerminal.fbx", build_seller_terminal, 1100, "Floor base Y=0"),
    ("Machine_AutoMiner.fbx", build_auto_miner, 1650, "Floor base Y=0 + Auger wrapper"),
    ("Prop_DepthGate.fbx", build_depth_gate, 1550, "Floor base Y=0 + Door wrapper"),
    ("Prop_CavernElevator.fbx", build_cavern_elevator, 1550, "Floor base Y=0 + Gate wrapper"),
    ("Prop_PurchasePad.fbx", build_purchase_pad, 300, "Floor base Y=0"),
    ("Env_LowPolyKit.fbx", build_env_lowpoly_kit, 2400, "5 modular props @ Y=0 (<800 ea)"),
    # V2 Open-World, Monster & Factory Assets (#23-#31)
    ("Monster_CrystalCrawler.fbx", build_monster_crystal_crawler, 900, "Floor Y=0, eyes -Y, Crawler_Body child"),
    ("Monster_MagmaGolem.fbx", build_monster_magma_golem, 1200, "Floor Y=0, chest/eyes -Y, Golem_Upper child"),
    ("Env_CliffWall_Modular.fbx", build_env_cliff_wall_modular, 600, "Floor Y=0, flat back +Y"),
    ("Env_TunnelArch.fbx", build_env_tunnel_arch, 500, "Floor Y=0, open pass-through"),
    ("Env_StalactiteCluster.fbx", build_env_stalactite_cluster, 350, "Ceiling anchor top Z=0"),
    ("Env_MagmaPoolVent.fbx", build_env_magma_pool_vent, 400, "Floor Y=0"),
    ("Env_BreakableRockBlock.fbx", build_env_breakable_rock_block, 350, "Floor Y=0"),
    ("Prop_BuildSocket.fbx", build_prop_build_socket, 320, "Floor Y=0"),
    ("Prop_CoreReactorHall.fbx", build_prop_core_reactor_hall, 1800, "Floor Y=0, Core_Crystal child"),
]


def main():
    clear_scene()
    mats = ensure_palette_materials()
    audit_rows = []

    env_details = []
    for filename, builder_fn, budget, pivot_rule in ASSET_SPECS:
        objs = builder_fn(mats)
        out_path = os.path.join(OUT_DIR, filename)
        row = export_fbx_unity(objs, out_path, budget, pivot_rule)
        audit_rows.append(row)
        if filename == "Env_LowPolyKit.fbx":
            for o in objs:
                t = tri_count_of(o)
                if t >= 800:
                    raise RuntimeError(f"Env prop {o.name} exceeds 800 tris: {t}")
                _, mz = bounds_of(o)
                env_details.append((o.name, t, round(mz, 3), [round(s, 3) for s in o.scale]))

    print("\n=== DEEPCORE TYCOON BLENDER FBX AUDIT ===")
    header = f"{'File':<34} | {'Tris':>5} / {'Max':<5} | {'KB':>6} | {'Scale(1,1,1)':<12} | {'MinZ':>6} | {'Pivot Rule'}"
    print(header)
    print("-" * len(header))
    for r in audit_rows:
        print(
            f"{r['file']:<34} | {r['tris']:>5} / {r['budget']:<5} | {r['size_kb']:>6.1f} | {str(r['scale_ok']):<12} | {r['min_z']:>6.3f} | {r['pivot_rule']}"
        )
    if env_details:
        print("\n=== Env_LowPolyKit.fbx MODULAR SUB-MESHES ===")
        for name, t, mz, sc in env_details:
            print(f"  - {name:<26} | {t:>3} / 800 tris | MinZ={mz:.3f} | Scale={tuple(sc)}")
    print(f"\nTOTAL EXPORTED FBX FILES: {len(audit_rows)} -> {OUT_DIR}")


if __name__ == "__main__":
    main()
