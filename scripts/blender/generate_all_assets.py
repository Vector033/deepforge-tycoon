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
from builders_v3_forge import (
    build_npc_foreman_moro,
    build_prop_forge_anvil,
    build_rock_pebble_cluster,
    build_rock_iron_boulder,
    build_rock_basalt_column,
    build_rock_crystal_spire,
    build_rock_volcanic_magma,
    build_env_lantern_post,
    build_prop_floor_chevron,
)
from builders_v3_1_assets import (
    build_pickaxe_t2_stonewake,
    build_pickaxe_t3_cobalt_crystal,
    build_pickaxe_t4_frostspire,
    build_pickaxe_t5_abyssal_dragon,
    build_pickaxe_t6_heavenly_relic,
    build_ore_chunk_molten_ingot,
    build_ore_chunk_forged_blank,
    build_ore_chunk_rune_infused,
    build_rock_frost_star_cluster,
    build_rock_celestial_prismatic,
    build_machine_ore_washer,
    build_machine_blast_smelter,
    build_machine_forge_press,
    build_machine_cryo_rune_infuser,
    build_machine_quantum_duplicator,
    build_machine_turbo_roller,
    build_boss_ice_golem,
    build_boss_caldera_forge_queen,
    build_env_cave_rib_section,
    build_env_minecart_rail_segment,
    build_env_frozen_gate_arch,
    build_env_fallen_forge_altar,
    build_env_caldera_bridge,
    build_env_timber_forge_canopy,
    build_prop_recall_pad,
    build_machine_conveyor_corner,
    build_env_cave_wall_crag_slate,
    build_env_cave_wall_crag_ice,
    build_env_cave_wall_crag_volcanic,
    build_env_pine_tree_tall,
    build_env_pine_tree_broad,
    build_foliage_grass_clump_med,
    build_foliage_grass_clump_tall,
    build_foliage_wildflower_clump,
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
    ("Machine_SellerTerminal.fbx", build_seller_terminal, 1250, "Floor base Y=0"),
    ("Machine_AutoMiner.fbx", build_auto_miner, 1750, "Floor base Y=0 + Auger wrapper"),
    ("Prop_DepthGate.fbx", build_depth_gate, 1550, "Floor base Y=0 + Door wrapper"),
    ("Prop_CavernElevator.fbx", build_cavern_elevator, 1550, "Floor base Y=0 + Gate wrapper"),
    ("Prop_PurchasePad.fbx", build_purchase_pad, 300, "Floor base Y=0"),
    ("Env_LowPolyKit.fbx", build_env_lowpoly_kit, 2400, "5 modular props @ Y=0 (<800 ea)"),
    # V2 Open-World, Monster & Factory Assets (#23-#31)
    ("Monster_CrystalCrawler.fbx", build_monster_crystal_crawler, 1800, "Floor Y=0, eyes -Y, 5 articulated pivots"),
    ("Monster_MagmaGolem.fbx", build_monster_magma_golem, 2200, "Floor Y=0, chest/eyes -Y, 5 articulated pivots"),
    ("Env_CliffWall_Modular.fbx", build_env_cliff_wall_modular, 600, "Floor Y=0, flat back +Y"),
    ("Env_TunnelArch.fbx", build_env_tunnel_arch, 500, "Floor Y=0, open pass-through"),
    ("Env_StalactiteCluster.fbx", build_env_stalactite_cluster, 350, "Ceiling anchor top Z=0"),
    ("Env_MagmaPoolVent.fbx", build_env_magma_pool_vent, 400, "Floor Y=0"),
    ("Env_BreakableRockBlock.fbx", build_env_breakable_rock_block, 350, "Floor Y=0"),
    ("Prop_BuildSocket.fbx", build_prop_build_socket, 320, "Floor Y=0"),
    ("Prop_CoreReactorHall.fbx", build_prop_core_reactor_hall, 1800, "Floor Y=0, Core_Crystal child"),
    # V3 'The Forge' Assets (#32-#40)
    ("NPC_ForemanMoro.fbx", build_npc_foreman_moro, 1100, "Floor Y=0, facing -Y, Moro_Head & Moro_RightArmHammer"),
    ("Prop_ForgeAnvil.fbx", build_prop_forge_anvil, 400, "Floor Y=0"),
    ("Rock_PebbleCluster.fbx", build_rock_pebble_cluster, 300, "Floor Y=0"),
    ("Rock_IronBoulder.fbx", build_rock_iron_boulder, 420, "Floor Y=0"),
    ("Rock_BasaltColumn.fbx", build_rock_basalt_column, 520, "Floor Y=0"),
    ("Rock_CrystalSpire.fbx", build_rock_crystal_spire, 600, "Floor Y=0"),
    ("Rock_VolcanicMagma.fbx", build_rock_volcanic_magma, 650, "Floor Y=0"),
    ("Env_LanternPost.fbx", build_env_lantern_post, 340, "Floor Y=0, Lantern_Lamp child"),
    ("Prop_FloorChevron.fbx", build_prop_floor_chevron, 80, "Floor Y=0, pointing -Y (Unity +Z)"),
    # V3.1 PBR Pickaxes, Staged OreChunks, Ores, Machines, Bosses & Biome Kit
    ("Tool_Pickaxe_T2_Stonewake.fbx", build_pickaxe_t2_stonewake, 650, "Grip bottom Z=0, blade -Y"),
    ("Tool_Pickaxe_T3_CobaltCrystal.fbx", build_pickaxe_t3_cobalt_crystal, 750, "Grip bottom Z=0, blade -Y"),
    ("Tool_Pickaxe_T4_Frostspire.fbx", build_pickaxe_t4_frostspire, 850, "Grip bottom Z=0, blade -Y"),
    ("Tool_Pickaxe_T5_AbyssalDragon.fbx", build_pickaxe_t5_abyssal_dragon, 1100, "Grip bottom Z=0, blade -Y"),
    ("Tool_Pickaxe_T6_HeavenlyRelic.fbx", build_pickaxe_t6_heavenly_relic, 1200, "Grip bottom Z=0, blade -Y"),
    ("OreChunk_MoltenIngot.fbx", build_ore_chunk_molten_ingot, 150, "Center (0,0,0)"),
    ("OreChunk_ForgedBlank.fbx", build_ore_chunk_forged_blank, 150, "Center (0,0,0)"),
    ("OreChunk_RuneInfused.fbx", build_ore_chunk_rune_infused, 150, "Center (0,0,0)"),
    ("Rock_FrostStarCluster.fbx", build_rock_frost_star_cluster, 550, "Floor Y=0"),
    ("Rock_CelestialPrismatic.fbx", build_rock_celestial_prismatic, 650, "Floor Y=0"),
    ("Machine_OreWasher.fbx", build_machine_ore_washer, 1300, "Floor Y=0, Washer_DrumL & Washer_DrumR"),
    ("Machine_BlastSmelter.fbx", build_machine_blast_smelter, 1500, "Floor Y=0, Smelter_Bellows"),
    ("Machine_ForgePress.fbx", build_machine_forge_press, 1550, "Floor Y=0, Press_Ram"),
    ("Machine_CryoRuneInfuser.fbx", build_machine_cryo_rune_infuser, 1600, "Floor Y=0, Infuser_Emitter"),
    ("Machine_QuantumDuplicator.fbx", build_machine_quantum_duplicator, 1450, "Floor Y=0, Duplicator_Prism"),
    ("Machine_TurboRoller.fbx", build_machine_turbo_roller, 700, "Floor Y=0"),
    ("Boss_IceGolem.fbx", build_boss_ice_golem, 3500, "Floor Y=0, facing -Y, 6 articulated pivots"),
    ("Boss_CalderaForgeQueen.fbx", build_boss_caldera_forge_queen, 4500, "Floor Y=0, facing -Y, 6 articulated pivots"),
    ("Env_CaveRibSection.fbx", build_env_cave_rib_section, 550, "Floor Y=0, open pass-through"),
    ("Env_MinecartRailSegment.fbx", build_env_minecart_rail_segment, 260, "Floor Y=0"),
    ("Env_FrozenGateArch.fbx", build_env_frozen_gate_arch, 600, "Floor Y=0, FrozenGate_Seal child"),
    ("Env_FallenForgeAltar.fbx", build_env_fallen_forge_altar, 1800, "Floor Y=0, twin giant stone hands"),
    ("Env_CalderaBridge.fbx", build_env_caldera_bridge, 520, "Floor Y=0, 4.5m wide w/ iron rails"),
    ("Env_TimberForgeCanopy.fbx", build_env_timber_forge_canopy, 520, "Floor Y=0, A-frame gable roof"),
    ("Prop_RecallPad.fbx", build_prop_recall_pad, 260, "Floor Y=0"),
    ("Machine_ConveyorCorner.fbx", build_machine_conveyor_corner, 420, "Floor Y=0, 90-deg turn deck"),
    ("Env_CaveWallCrag_Slate.fbx", build_env_cave_wall_crag_slate, 650, "Floor Y=0, jagged slate crag"),
    ("Env_CaveWallCrag_Ice.fbx", build_env_cave_wall_crag_ice, 700, "Floor Y=0, jagged ice crag"),
    ("Env_CaveWallCrag_Volcanic.fbx", build_env_cave_wall_crag_volcanic, 700, "Floor Y=0, jagged volcanic crag"),
    ("Env_PineTree_Tall.fbx", build_env_pine_tree_tall, 240, "Floor Y=0, 6.2m tall stylized conifer"),
    ("Env_PineTree_Broad.fbx", build_env_pine_tree_broad, 220, "Floor Y=0, 4.6m broad stylized conifer"),
    ("Foliage_GrassClump_Med.fbx", build_foliage_grass_clump_med, 100, "Floor Y=0, 3D grass tuft"),
    ("Foliage_GrassClump_Tall.fbx", build_foliage_grass_clump_tall, 120, "Floor Y=0, 3D tall grass tuft"),
    ("Foliage_WildflowerClump.fbx", build_foliage_wildflower_clump, 140, "Floor Y=0, 3D wildflower clump"),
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
    header = f"{'File':<34} | {'Tris':>5} / {'Max':<5} | {'KB':>6} | {'Scale':<5} | {'UV':<5} | {'MinZ':>6} | {'Pivot Rule'}"
    print(header)
    print("-" * len(header))
    for r in audit_rows:
        print(
            f"{r['file']:<34} | {r['tris']:>5} / {r['budget']:<5} | {r['size_kb']:>6.1f} | {str(r['scale_ok']):<5} | {str(r['uv_ok']):<5} | {r['min_z']:>6.3f} | {r['pivot_rule']}"
        )
    if env_details:
        print("\n=== Env_LowPolyKit.fbx MODULAR SUB-MESHES ===")
        for name, t, mz, sc in env_details:
            print(f"  - {name:<26} | {t:>3} / 800 tris | MinZ={mz:.3f} | Scale={tuple(sc)}")
    print(f"\nTOTAL EXPORTED FBX FILES: {len(audit_rows)} -> {OUT_DIR}")


if __name__ == "__main__":
    main()
