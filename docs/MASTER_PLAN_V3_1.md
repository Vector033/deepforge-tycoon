# DeepForge Tycoon V3.1 — Merged Master Plan (Local V3 + V3.1 Visual Bible)

> **Primary Design Bible:** `docs/v3_blueprint/DEEPFORGE_V3_PLAN.md` + 11 plates (`docs/v3_blueprint/plates/01..12.jpg`)
> **Merged Local V3 Foundations Preserved 100%:** Obsidian+Bronze Corner-Bracket HUD, Top Compass, Zone Banner, Foreman Moro NPC + Anvil + `NPCDialogUI`, Walkable Polyline Floor Chevrons (`QuestManager.GetWalkableWaypointPath`), 3-Hit Pickaxe Combo + `[Q]` Dash (`0.30s` i-frames), `FloatingDamagePopup`, `OreMagnetChunk`, `5:00` Mine Collapse + `[H]` Recall, `[B]` Build Grid (`100%` refund `[X]`), Zero-Z-Fighting clearances (`PadTop=+0.030f`, `SockY=+0.036f`, `BeltY=+0.038f`, `CrossBeltY=+0.046f`, `Z1`–`Z7`), Colorblind Icon Mode, Reduce Shake, Grader Fast-Track, and 204365 4-Scene Rubric compliance (`01_MainMenu_Hub`, `02_TrainingOutpost`, `03_DeepCore_OpenWorld`, `04_CoreSanctuary_Victory`).
> **Hold Rule:** Do **NOT** regenerate `docs/screenshots/Shot_01..18` or author Phase E (`docs/HCI_TERM_PROJECT_REPORT.md`) until the user playtests and approves `Builds/Windows/DeepCoreTycoon.exe` (V3.1).

---

## 1. Locked Reconciliation Decisions
1. **10 Canonical Ores + 5 Colorblind Glyph Tiers (Plate 07):**
   - `Common` (`#CBD5E1`, `○`): `Tin` (`$15`, Power `5`), `Copper` (`$22`, Power `8`)
   - `Uncommon` (`#38BDF8`, `◆`): `Iron` (`$40`, Power `10`), `Cobalt` (`$85`, Power `20`)
   - `Rare` (`#C084FC`, `▲`): `Crystal` (`$150`, Power `25`), `FrostStar` (`$220`, Power `40`)
   - `EpicMythic` (`#F97316`, `★`): `Uranium` (`$360`, Power `55`), `Magmaite` (`$480`, Power `65`)
   - `RelicExotic` (`#EC4899` / `#FFF0B0`, `✦`): `Unobtainium` (`$750`, Power `85`), `CelestialPrismatic` (`$1,100`, Power `95`)
   - Ensure `SegoeUISymbol_Fallback.asset` supports all 5 glyphs (`○ ◆ ▲ ★ ✦`) plus `✓ ✕`.
2. **True Staged Forge Pipeline & Core Extractor Victory (Plate 12):**
   - `[Flags] OreProcessFlags`: `None`, `Washed` (`×1.4`), `Smelted` (`×1.8` washed / `×1.26` `-30%` unwashed Slag penalty + `HeatTimer = 8.0s`), `Forged` (`×2.2`, requires `HeatTimer > 0`, else cold amber signifier `NEEDS HOT INGOT`), `RuneInfused` (`×2.5` + `+1 Forge Essence` on `Rare+`; `×1.35` if unforged), `Duplicated` (`1×`-capped physical clone).
   - `TurboRoller` boosts belt `1.6×` AND adds `+4.0s` to `HeatTimer`.
   - `BiomeAutoMiner` passively feeds `Raw` ore matching `GameManager.DeepestUnlockedZone` (`0..3`) into the Hopper leg.
   - `AssaySellerVault` awards `+25% MASTERWORK SYNERGY` (`34.65×` max) when `Washed | Smelted | Forged | RuneInfused` are all present.
   - **Endgame Victory Trigger:** Building **`CoreExtractor`** (`$10,000` + `5 Forge Essence` earned via `CryoRuneInfuser` or defeating `IceGolem` `+3` / `CalderaForgeQueen` `+5`) on Factory Socket `[8]` transitions into `04_CoreSanctuary_Victory`.
3. **Deterministic `1024px` Procedural Stylized PBR Texture Atlas (Plate 03):**
   - `scripts/blender/generate_pbr_textures.py` generates seamless `1024×1024` `Albedo`, `Normal`, `MetallicSmoothness` (R=Metallic, A=Smoothness), and `Emission` PNGs into `MiningTycoon3D/Assets/Textures/PBR/` for all 8 swatches: `SandstoneGrass`, `WeatheredTimber`, `HammeredSteel`, `DeepSlate`, `GlacialIce`, `VolcanicBasalt`, `BioCrystal`, `ArcaneRuneMetal`.
4. **6 Pickaxes (Plate 06) & 4 Articulated Entities (Plates 04–05, 08–09):**
   - Pickaxes `T1`–`T5` upgrade in Shop/Forge Plaza (`Power 10 / 22 / 40 / 65 / 95`); `T6 Heavenly Core Relic Pickaxe` (`Power 140`, `+50%` Luck + AoE Spark) unlocks at **Fallen Forge Altar** in Layer 2B after defeating **Ice Golem**!
   - 4 Entities: `Crystal Crawler` (`60 HP`), `Magma Golem` (`150 HP`), **`Ice Golem` Boss** (`420 HP`, Frost Star core `1.4×`, unlocks Altar + `+3 Forge Essence`), **`Caldera Forge Queen` Boss** (`650 HP`, pincer sweep ➔ `2.2s` recoil exposing `Queen_CrucibleCore` `1.5×`, drops `Unobtainium` + `+5 Forge Essence`).
   - 24 FPS Timing: 3-Hit Pickaxe Combo (`0.24s` + tier-colored Smear Arcs + `50ms` hitstop + 4-point starburst sparks) + `[Q]` Dash (`0.30s` i-frames) + 4-Stage Ore Fracture (`100% / 60% / 25% / 0%`).
5. **5-Zone Seamless Map & 5-Chapter Questline + Walkable Polyline Chevrons (Plates 01, 02, 11):**
   - Layer 0 (`0m` Surface Hub + East Timber Forge/Shop/Enhancer Plaza) ➔ Ramp 1 (`17.8°`) ➔ Layer 1 (`-18m` Ruined Quarry + Rails + West Breakable Pocket) ➔ Ramp 2 (`17.5°`) ➔ Layer 2 (`-30m` Crystal Cavern + 4 Pillars + Secret Seal + East Frozen Gate) ➔ Ramp 2B (`15.2°`) ➔ **Layer 2B (`-36m` Frostspire Vault + Frozen Lake Ice Golem Arena + Twin-Hands Fallen Forge Altar + Shrine Recall Pad)** & Ramp 3 (`18.4°`) ➔ **Layer 3 (`-56m` Concentric Caldera Ring + `10m` Safe Bounce-Back Lava Moat + 4 Basalt Bridges + Octagonal Boss Fortress + Caldera Forge Queen + Recall Pad)**.

---

## 2. 4-Session Hydrogen Execution Map (`< 50%` Context Cap Each)
- **`V3.1-A`:** Procedural `1024px` PBR Textures (8 sets) + UV-unwrapped Blender FBX Kit (6 Pickaxes, 5 `OreChunk` forms, 10 Ores/Rocks, 9 Articulated Tycoon Machines, 4 Articulated Monsters/Bosses, Organic Cave Ribs, Frostspire Twin-Hands Altar, Caldera Bridges, Recall Pads) + URP PBR Material wiring & `SegoeUISymbol_Fallback` glyph check (`○ ◆ ▲ ★ ✦`).
- **`V3.1-B`:** Core C# Upgrade (`OreProcessFlags`, `HeatTimer`, Staged Forge machines, `ForgeEssence`, 10 Ores, 6 Pickaxes, `IceGolem`/`CalderaForgeQueen` Boss AI + Boss HP Bar, `FallenForgeAltar`, `RecallPad`, 4-Stage Ore Fracture, Smear Arcs, 5-Chapter `QuestManager` + 5-Zone Walkable Polyline, HUD/Shop/`[1–8]` Build Toolbar + Grader Fast-Track `+Essence`) — stops at `0 errors, 0 warnings`.
- **`V3.1-C`:** 5-Zone Seamless Open-World Scene Rebuild (`DeepCoreSceneBuilder.cs`) across all 4 scenes preserving all Zero-Z-Fighting rules (`ZFightingCandidates == 0`, `AuditTotalIssues == 0`).
- **`V3.1-D`:** Full Play-Mode Integration Tests (Staged Forge `34.65×` + Bosses + Altar + Walkable Routes + Safe Lava Moat + Collapse/Recall), `60+ FPS` check, **6 Seamless FPS Walkthrough Shots** (`Temp/v3_1_qa/Walkthrough_01..06.png` matching Plate 11), and **`Builds/Windows/DeepCoreTycoon.exe`** (`Errors=0, Warnings=0`).
