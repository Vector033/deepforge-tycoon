# DeepForge Tycoon V3.1 — Unified Master Design Plan & Visual Bible

> **Target Repo:** `Vector033/deepforge-tycoon` (`MiningTycoon3D`, Unity `6000.7.1f1` URP + Headless Blender 5.x `bpy`)  
> **Branch:** `docs/v3-design-blueprint`  
> **Art Direction:** Stylized Faceted PBR + Hand-Painted Detail (60-30-10 color rule, zero flat untextured surfaces)  
> **Visual References:** `spiritvalers.com/maps/the-forge`, `beebom.com/all-the-forge-locations/`, `forge-roblox.fandom.com/wiki/Pickaxes`, `theforge.gg/database/ores`, `theforge.gg/map`  
> **Visual Plates Included:** 11 of 12 rendered in `./plates/` (Plate 10 prompt in Section 8 due to temporary HTTP 429 quota cap).

---

## 1. Multi-Layer World Map & Meter-by-Meter Architecture (`03_DeepCore_OpenWorld` V3)

100% seamless descent from Surface (`Y = 0m`) to Abyssal Magma Caldera (`Y = -56m`) with zero loading screens, every walkable ramp capped at `slope <= 18.5°`, organic rock walls replacing cube boxes, and bidirectional lighting/signage landmarks.

![Plate 01: Multi-Layer World Map Layout](./plates/01_MapLayout_MultiLayer_V3.jpg)
*(Minor raster label typo: `REGALL WAYPOINT` = `RECALL WAYPOINT`.)*

```mermaid
flowchart LR
    Z0["LAYER 0: Surface Valley Hub<br/>Y=0m | 68m x 56m | Center (0,0,-4)"]
    R1["RAMP 1: North Mine Shaft<br/>L=56m | W=10m | 17.8 deg"]
    Z1["LAYER 1: Ruined Quarry Shaft<br/>Y=-18m | 28m x 24m | Center (1,-18,88)"]
    R2["RAMP 2: East Slate Descent<br/>L=38m | W=10m | 17.5 deg"]
    Z2["LAYER 2: Crystal Cavern<br/>Y=-30m | 42m x 44m | Center (69,-30,87)"]
    R2B["RAMP 2B: East Frozen Gate<br/>L=22m | W=8m | 15.2 deg"]
    Z2B["LAYER 2B: Frostspire Vault<br/>Y=-36m | 36m x 40m + 16m Altar"]
    R3["RAMP 3: South Basalt Descent<br/>L=78m | W=11m | 18.4 deg"]
    Z3["LAYER 3: Abyssal Magma Caldera<br/>Y=-56m | 56m x 56m Ring | Center (68,-56,-41)"]

    Z0 --> R1 --> Z1 --> R2 --> Z2
    Z2 -->|"T3 Pickaxe / Dynamite"| R2B --> Z2B
    Z2 --> R3 --> Z3
    Z2B -.->|"Shrine Recall Beacon"| Z0
    Z3 -.->|"Caldera Recall Pad / [H]"| Z0
```

| Zone | Coordinates & Bounds | Ceiling & Lighting | Landmarks, Secrets & Bosses |
|---|---|---|---|
| **Layer 0: Surface Valley Hub** | `Y = 0m`, `68m × 56m` (`X: -34..34, Z: -34..22`) | Golden sun (`#FFF3D6`), fog `0.002` | `18m×24m` U-shaped 10-socket Factory Pad + 2 West Auto-Miner pads; East Timber Forge Plaza (Anvil/Shop/Enhancer); 6 `Tin` + 4 `Copper`; North Mine Arch at `Z=+22`. |
| **Layer 1: Ruined Quarry Shaft** | `Y = -18m`, `28m × 24m` + `56m` Ramp 1 `(0,0,22)->(0,-18,78)` | `7.5m` vaulted, warm amber lanterns (`#F59E0B`) every `12m` | Winding double-loop tunnel with timber braces & minecart rails; West **Breakable Rock Pocket** (`X: -13..-20`) with dense `Iron`/`Copper`; East cyan-rimmed portal to Depth 2. |
| **Layer 2: Crystal Cavern** | `Y = -30m`, `42m × 44m` + `38m` Ramp 2 `(13,-18,87)->(50,-30,87)` | `13m` stalactite dome, Cobalt (`#38BDF8`) & Crystal (`#C084FC`) bounce | 4 sightline-breaking crystal pillars; 5 `Cobalt` + 5 `Crystal`; 2 `Crystal Crawler` patrols; North **Secret Dynamite Seal** (`Z=109`); East **Frozen Gate** (`X=90`, needs T3/Dynamite); South **Basalt Descent** (`Z=65`). |
| **Layer 2B: Frostspire Vault & Shrine** *(NEW)* | `Y = -36m`, `36m × 40m` + `16m` north altar + `22m` Ramp 2B | `14m` icicle vault, cyan subsurface (`#7DD3FC`) + warm gold altar sconces | `22m`-diameter cracked frozen lake (**Ice Golem Boss Arena**); 4 `Frost Star` + 2 `Celestial Prismatic`; elevated symmetrical **Fallen Forge Altar** (twin carved stone hands holding T6 Relic Pickaxe) + `[E]` Shrine Recall Beacon. |
| **Layer 3: Abyssal Magma Caldera** | `Y = -56m`, `56m × 56m` concentric ring + `78m` Ramp 3 `(68,-30,65)->(68,-56,-13)` | `18m` obsidian dome, intense magma rim (`#F97316`) + lime/magenta glow | `6m`-wide outer basalt mining ring (5 `Uranium`, 4 `Magmaite`, 3 `Unobtainium`, 2 `Magma Golems`) surrounding `10m`-wide lava moat (`-3.5m` recessed, safe bounce-back); **4 basalt bridges** (`4.5m` wide) into `22m×22m` central octagonal forge fortress (**Caldera Forge Queen** core pit) + cyan Recall Waypoint Pad `(68,-56,-28)`. |

---

## 2. Seamless 6-Shot First-Person Walk-Through & Biome Moods

![Plate 11: Seamless 6-Shot FPS Zone-by-Zone Walk-Through](./plates/11_FPS_ZoneWalkthrough_6Shots.jpg)

![Plate 02: 3D Biome & Cave Architecture Style Board](./plates/02_Biome_CaveStyle_3DMood.jpg)

| Shot | Transition | Camera Pos → Look Target | Framing & Signifier |
|---|---|---|---|
| **01** | Surface Hub → North Mine Arch (`0m`) | `(0, 1.7, 6)` → `(0, 3.2, 22)` | Factory edge left, sandstone path leading to lantern-lit timber Mine Arch + depth sign |
| **02** | Entry Ramp → Depth 1 Quarry (`-18m`) | `(0, -11.5, 58)` → `(-4, -16.5, 86)` | `17.8°` timber-ribbed ramp, minecart rails, Iron/Copper veins, glowing fissured Breakable Rock left |
| **03** | Depth 1 Arch → Depth 2 Crystal Cavern (`-30m`) | `(44, -27.5, 87)` → `(69, -27.5, 87)` | Warm slate rim framing towering cyan/violet crystal spires, stalactites, patrolling Crawler |
| **04** | Crystal Cavern → East Frozen Gate (`-32m`) | `(82, -28.3, 87)` → `(104, -32.0, 87)` | Frost crust creeping onto dark slate, icicle arch, padlock signifier (`Requires T3 or Dynamite`) |
| **05** | Frostspire Lake → Fallen Forge Altar (`-36m`) | `(130, -34.3, 92)` → `(130, -31.5, 118)` | Cracked ice arena → stone steps → twin giant stone hands framing golden T6 Winged Pickaxe |
| **06** | South Descent → Abyssal Caldera Bridge (`-56m`) | `(68, -54.0, -15)` → `(68, -53.5, -41)` | Basalt arch + cyan Recall pad at feet → narrow bridge over lava river → octagonal Boss Fortress |

---

## 3. 3D PBR Texture Atlas (`1024px`, Unity 6 URP Lit, 60-30-10)

Replaces flat untextured `PALETTE_SPECS` with 8 Stylized Faceted PBR + Hand-Painted material sets (`Albedo + Normal + Metallic/Roughness + Emission`).

![Plate 03: 3D PBR Texture & Material Swatch Atlas](./plates/03_TextureAtlas_3D_PBR_Swatches.jpg)

| Material ID | Role (60-30-10) | Base Hex | Rough / Metal / Emit | Surface Detail |
|---|---|---|---|---|
| `Mat_SandstoneGrass` | 60% Surface | `#C29B6B` / `#6E8B5A` | `0.85 / 0.00 / 0.0` | Layered sandstone strata, chipped bevels, stylized grass tufts |
| `Mat_WeatheredTimber` | 30% Arches/Hub | `#8B5A2B` | `0.78 / 0.00 / 0.0` | Carved wood planks, painted grain, iron rivets |
| `Mat_HammeredSteel` | 30% Machines | `#475569` | `0.38 / 0.85 / 0.0` | Hammered dings, brass rivets, edge wear, amber hazard stripe |
| `Mat_DeepSlate` | 60% Depth 1–2 | `#1E293B` | `0.82 / 0.08 / 0.0` | Diagonal cool navy strata, chisel marks, faint cyan dust |
| `Mat_GlacialIce` | 60%/10% Depth 2B | `#7DD3FC` / `#F0F9FF` | `0.18 / 0.05 / 0.6` | Faceted translucent ice, painted inner cracks, snowy rim |
| `Mat_VolcanicBasalt` | 60%/10% Depth 3 | `#18181B` / `#F97316` | `0.88 / 0.05 / 2.8*` | Matte hexagonal basalt split by HDR molten orange fissures |
| `Mat_BioCrystal` | 10% Accent | `#38BDF8` / `#C084FC` | `0.15 / 0.15 / 2.4` | Inner-glow gradient crystal prisms |
| `Mat_ArcaneRuneMetal` | 30%/10% Endgame | `#3F3F46` / `#F59E0B` / `#EC4899` | `0.28 / 0.90 / 2.6*` | Forged dark titanium with glowing engraved amber/magenta runes |

---

## 4. Redesigned Tycoon Factory — True Staged Forge Pipeline

Replaces V2 blind multiplier stacking (`ProcessingMultiplier *= 2.0f`) with an **ordered stateful pipeline** tracked via `OreProcessFlags` + `HeatTimer` on every `OreChunk` along the deterministic 10-socket U-spine.

![Plate 12: Staged Forge Pipeline & 3D Tycoon Machines](./plates/12_TycoonMachines_3D_Mechanics_Sheet.jpg)
*(Minor raster banner glyphs: `41.8` = `x1.8` under Smelter; `HOTI` = `HOT!` under Forge Press.)*

```csharp
[Flags]
public enum OreProcessFlags
{
    None        = 0,
    Washed      = 1 << 0, // Stage 1: Ore Washer & Jaw Crusher (x1.4 purity; prevents -30% Slag penalty)
    Smelted     = 1 << 1, // Stage 2: Blast Smelter Furnace (x1.8; sets HeatTimer = 8.0s)
    Forged      = 1 << 2, // Stage 3: Hydraulic Forge Press (REQUIRES HeatTimer > 0; x2.2)
    RuneInfused = 1 << 3, // Stage 4: Cryo-Rune Infuser (quenches Forged -> x2.5 + Forge Essence on Rare+)
    Duplicated  = 1 << 4  // Stage 5: Quantum Duplicator (clones 1->2 physical chunks ONCE; anti-loop cap)
}
```

| # | Machine | Cost | Poly | Role, Anti-Stacking Rule & Visual Motion |
|---|---|---|---|---|
| **0** | **Refinery Hopper** *(Fixed)* | Free | `<950` | Queues backpack (`[E]`) + Auto-Miner feeds onto belt every `0.16s`; side LED fill gauge. |
| **1** | **Ore Washer & Jaw Crusher** | `$250` | `<1,300` | Sets `Washed` (`×1.4`). Smelting unwashed ore causes **`-30% Slag Penalty`** (gray puff). Spinning toothed drums + cyan mist swap `Raw` → `Cleaned`. |
| **2** | **Blast Smelter Furnace** | `$400` | `<1,500` | Sets `Smelted` (`×1.8`, or `×1.26` unwashed) & **`HeatTimer = 8.0s`**. Extra Smelters refresh heat only (no stacking). Pumping bellows + embers → glowing `MoltenIngot`. |
| **3** | **Hydraulic Forge Press** | `$650` | `<1,550` | **Heat-Gated:** Requires `HeatTimer > 0`! Stamps hot ingot (`0.12s` hammer slam + `50ms` spark burst) → `Forged` (`×2.2` blade/bar blank). Cold chunks pass untouched with amber beacon `NEEDS HOT INGOT`. |
| **4** | **Cryo-Rune Infuser** | `$1,100` | `<1,600` | Quenches `Forged` blank in frosty cyan mist + violet laser-etches glowing runes → `RuneInfused` (`×2.5` + `+1 Forge Essence` on Rare+). Unforged gets `×1.35` only. |
| **5** | **Quantum Duplicator** | `$1,800` | `<1,450` | **Hard-Capped 1×:** Physically clones 1 chunk into 2 parallel chunks (`Duplicated` set on both — 2nd Duplicator skips). Spinning magenta-cyan prism + split flash. |
| **6** | **Turbo Roller Booster** | `$350` | `<700` | Accelerates belt segment `1.6×` AND **adds `+4.0s` to `HeatTimer`** via amber induction rails so molten ingots survive U-turns before the Forge Press. |
| **7** | **Biome Auto-Miner Drill** | `$2,200` | `<1,750` | Placed on 2 West side sockets; drills passive `Raw` ore matching **deepest unlocked zone** and drops it into the Hopper leg to ride the full pipeline. |
| **8** | **Assay Seller Vault** *(Fixed)* | Free | `<1,250` | Laser-scans chunk flags; awards **`+25% MASTERWORK SYNERGY`** when `Washed + Smelted + Forged + RuneInfused` all present (`34.65×` full ordered chain vs `1.26×` Smelter spam). |

---

## 5. Monsters & Bosses (4 Articulated Entities)

![Plate 04: Monster Character Design Sheet](./plates/04_Monsters_Crawler_MagmaGolem.jpg)

![Plate 05: Boss Character Design Sheet](./plates/05_Bosses_IceGolem_ForgeQueen.jpg)

| # | Entity | Zone | Scale (W×H×D) | HP / DMG | Poly | Weakpoint & Loot | Rig Joints |
|---|---|---|---|---|---|---|---|
| **1** | **Crystal Crawler** | Depth 2 | `1.6×1.0×1.8m` | `60 / 20` | `<1,800` | Dorsal crystal spines · `Crystal` | `Thorax, Abdomen, Mandibles_L/R, 6x 3-Seg Legs` |
| **2** | **Magma Golem** | Depth 3 | `2.2×2.8×1.7m` | `150 / 30` | `<2,200` | Furnace chest core · `Magmaite` | `Pelvis, Torso, Head, Arms_L/R, Legs_L/R` |
| **3** | **Ice Golem (Frostspire Warden)** *(Boss)* | Depth 2B | `2.8×3.6×2.2m` | `420 / 35` | `<3,500` | Chest **Frost Star Core** · Unlocks Altar + `Frost Star` | `Pelvis, Torso, FloatingShardHalo, TwinHammerArms, Legs` |
| **4** | **Caldera Forge Queen** *(Boss)* | Depth 3 Pit | `4.2×3.2×4.2m` | `650 / 40` | `<4,500` | **Rotating Forge Core** (`1.5×` DMG on recoil) · `Unobtainium` | `RotatingCrucibleAbdomen, Thorax/Visor, Pincers_L/R, 6x 3-Seg Legs` |

---

## 6. 6-Tier Pickaxes & 10-Ore Collectible Catalog

![Plate 06: 6-Tier Pickaxe Progression Lineup](./plates/06_Pickaxes_6Tier_Lineup.jpg)

| Tier | Pickaxe | Unlock | Power | Bonus |
|---|---|---|---|---|
| **T1** | **Iron Pickaxe** | Starter | `10` | `1.0×` speed |
| **T2** | **Stonewake Hammer-Pick** | Depth 1 Shop (`$300`) | `22` | `+20%` Breakable Rock DMG |
| **T3** | **Cobalt Crystal Pickaxe** | Depth 2 Shop (`$950`) | `40` | `1.10×` speed; breaches Frozen Gate |
| **T4** | **Frostspire Prismatic Pickaxe** | Depth 2B Craft (`$2,400`) | `65` | `1.15×` speed; `+25%` Rare Luck |
| **T5** | **Abyssal Dragon-Head Pickaxe** | Depth 3 Craft (`$5,500`) | `95` | `1.20×` speed; `+35%` Boss DMG |
| **T6** | **Heavenly Core Relic Pickaxe** | Fallen Forge Altar (Ice Golem) | `140` | `1.30×` speed; `+50%` Luck + AoE Spark |

![Plate 07: 10-Ore Collectible & Rarity Catalog](./plates/07_Ores_10Types_RaritySheet.jpg)

| Rarity (Border) | Glyph | Ores | Zone | Base Value | Min Power |
|---|---|---|---|---|---|
| **Common** (`#CBD5E1`) | `○` | **Tin** / **Copper** | Surface / D1 | `$15` / `$22` | `5` / `8` |
| **Uncommon** (`#38BDF8`) | `◆` | **Iron** / **Cobalt** | Depth 1 / D2 | `$40` / `$85` | `10` / `20` |
| **Rare** (`#C084FC`) | `▲` | **Crystal** / **Frost Star** | Depth 2 / D2B | `$150` / `$220` | `25` / `40` |
| **Epic / Mythic** (`#F97316`) | `★` | **Uranium** / **Magmaite** | Depth 3 | `$360` / `$480` | `55` / `65` |
| **Relic / Exotic** (`#EC4899`/`#FFF0B0`) | `✦` | **Unobtainium** / **Celestial Prismatic** | D3 Center / D2B Shrine | `$750` / `$1,100` | `85` / `95` |

---

## 7. Frame-by-Frame Animation Timing Bible (24 FPS)

![Plate 08: Monster & Boss Frame-by-Frame Animation Sheet](./plates/08_Animation_Monsters_FrameByFrame.jpg)

![Plate 09: FPS Pickaxe, Ore Fracture & Dynamite Frame-by-Frame](./plates/09_Animation_FPSTools_OreShatter_FrameByFrame.jpg)
*(Minor raster label typo: `CRITIC6L` = `CRITICAL`.)*

- **Crystal Crawler (8-Key):** `F01–F02` Tripod Skitter → `F03–F04` `0.75s` Red Ring Crouch Telegraph → `F05` Lunge Smear (hitbox active) → `F06` Claw Impact → `F07` Recovery → `F08` Death Shatter + `Crystal` drop.
- **Magma / Ice Golem (6-Key):** `F01` Heavy Walk → `F02` Overhead Raise → `F03` `0.75s` Peak Red AoE Ring → `F04` Blazing Downward Smear → `F05` Ground Slam Squash + Radial Shockwave (`50ms` hitstop) → `F06` Pull-Up Recovery.
- **Caldera Forge Queen (6-Key):** `F01` Stalk → `F02` Crucible Core Charge (red front sector) → `F03` Pincer Spread → `F04` Wide Molten Pincer Sweep → `F05` Recoil (**Rotating Core Weakpoint Exposed `2.2s`, `1.5×` DMG**) → `F06` Overload Collapse.
- **FPS Pickaxe 3-Hit Combo (`0.24s`):** `F01` Idle Ready → `F02` Up-Right Anticipation → `F03` Tier-Colored Smear Arc → `F04` **Impact + `50ms` Hitstop + Starburst Spark** → `F05` Low-Left Follow-Through → `F06` Backhand Combo #2 → `F07` Return Arc → `F08` Settle.
- **Ore Fracture (4 Stages):** `100%` Intact → `60%` Surface Cracks + Chips → `25%` Deep Glowing Fissures + Wobble → `0%` Explosive Shatter + `+1 ORE`.
- **Dynamite (4 Stages):** Fuse Ignite Sparks → Spinning Parabolic Arc → `1.5s` Pulsing Red Floor Ring → Multi-Ring Stylized Blast + Wall Breach.

---

## 8. Optional Plate 10 Fallback Prompt (Blocked by HTTP 429 Quota)

If you want the extra engineering-grid top-down map (`plates/10_MapBlueprint_Detailed_V3_1.jpg`) on your next machine after quota resets, run this prompt with `image-generator`:

```text
Generate a high-resolution 16:9 game level-design architectural blueprint sheet titled "DEEPFORGE TYCOON V3.1 — DETAILED ARCHITECTURAL MAP BLUEPRINT (METERS & SLOPES)" on a dark blueprint slate background (#0B1220) with crisp faint 10m engineering grid lines, north compass rose, and clean readable English technical callouts. Show 5 interconnected top-down orthographic low-poly zones with meter dimensions, ramp slopes, choke points, secret walls, and boss radii: (1) LAYER 0: SURFACE VALLEY FORGE HUB (Y=0m | 68m x 56m) with 18m x 24m 10-socket U-factory + East Forge/Shop/Enhancer + RAMP 1: L=56m | W=10m | 17.8 deg; (2) LAYER 1: RUINED QUARRY SHAFT (Y=-18m | 28m x 24m) with West Breakable Pocket + RAMP 2: L=38m | W=10m | 17.5 deg; (3) LAYER 2: CRYSTAL CAVERN (Y=-30m | 42m x 44m) with 4 pillars, North Secret Dynamite Seal, East FROZEN GATE: L=22m | W=8m | 15.2 deg, South RAMP 3: L=78m | W=11m | 18.4 deg; (4) LAYER 2B: FROSTSPIRE VAULT & SHRINE (Y=-36m | 36m x 40m) with 22m-diameter ICE GOLEM BOSS ARENA, Fallen Forge Altar (T6 Relic), cyan SHRINE RECALL BEACON; (5) LAYER 3: ABYSSAL MAGMA CALDERA (Y=-56m | 56m x 56m) concentric SpiritValers volcanic ring: 6m outer basalt mining ring, 10m lava moat, 4 basalt bridges (4.5m wide), 22m x 22m octagonal central forge fortress with CALDERA FORGE QUEEN BOSS ARENA core pit and cyan RECALL WAYPOINT pad. Clean legend box bottom-right, zero watermarks.
```
