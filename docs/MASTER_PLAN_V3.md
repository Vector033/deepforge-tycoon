# DeepCore Tycoon V3 — Master Blueprint (*The Forge* Visual, Tutorial, Combat & Zero-Z-Fighting Overhaul)

> **Status:** APPROVED by student author (2026-12-21) — supersedes V2 visuals, combat feel, tutorial, and scene overlap geometry while preserving 100% of the **204365 HCI 4-Scene Rubric** (`01_MainMenu_Hub`, `02_TrainingOutpost`, `03_DeepCore_OpenWorld`, `04_CoreSanctuary_Victory`) and all V2 Open-World systems (`[B]` Build Grid, `5:00` Mine Collapse + `[H]` Recall, Colorblind Mode, Grader Fast-Track, 3×3 Shop).
> **Hold Rule:** Do **NOT** regenerate the final 18 HCI report screenshots (`docs/screenshots/Shot_01..18`) or author Phase E (`docs/HCI_TERM_PROJECT_REPORT.md`) until the user playtests and approves `Builds/Windows/DeepCoreTycoon.exe` (V3).

---

## 1. Visual & UX Direction (*The Forge* Reference Synthesis)
Verified from live visual inspection of `https://youtu.be/B5tN-mR5Sc8` and `https://www.theforge.gg/` (`/database/ores`, `/database/rocks`, `/islands`):

1. **Obsidian + Warm Bronze-Gold UI System:**
   - **Colors (`Palette.cs` only — zero `Color.` literals elsewhere):**
     - `ObsidianBg = Hex("#0D0D10")` (90% alpha frames), `ObsidianCard = Hex("#15151A")`, `BronzeGold = Hex("#C99B4B")`, `BronzeBright = Hex("#F0C86E")`, `BracketWhite = Hex("#E5E7EB")`.
     - **6 Rarity Tiers (`OreRarity`):** `Common (#9CA3AF)`, `Uncommon (#22C55E)`, `Rare (#38BDF8)`, `Epic (#A855F7)`, `Legendary (#F59E0B)`, `Mythic (#EF4444)`.
   - **Signature Corner-Bracket Frames (`CornerBracketFrame.cs`):** Crisp 4-corner L-ticks (`┏ ┓ ┗ ┛`) drawn procedurally on every panel/card (Main Menu, 3×3 Upgrade Shop, Pause/Grader Drawer, NPC Dialog Box, Hotbar).
   - **Top-Center Compass Bar:** Scrolling `N / NE / E / SE / S / SW / W / NW` tape synced to camera yaw + glowing diamond waypoint marker + live distance (`42m — Crystal Cavern`) + compact Mine Collapse timer badge tucked neatly below.
   - **Atmospheric Zone-Entry Banner:** Centered fade-in/out banner (`♦ CRYSTAL CAVERN ♦` + subtitle) triggered automatically when crossing biome depths (`Surface Valley` / `Upper Shaft` / `Crystal Cavern` / `Abyssal Core`).
   - **Left-Edge Translucent Quest Checklist:** Active `✦ Chapter Title` in `BronzeGold` + `◇ Sub-step (x/y)` with auto-strikethrough (`<s>...</s>`) on completion.
   - **Right-Edge Rarity Loot Toast Feed:** Brief sliding pills (`+1 Mythril [LEGENDARY 5.5x]`) in rarity color (`2.2s` fade).
   - **Thin World-Space HP Bars:** Compact bar (`Rock 45 HP` / `[Lvl. 2] Magma Golem — 140 HP`) with downward `v` pointer, dark pill backdrop, and Colorblind glyph (`○`/`◆`/`★`).
   - **Bottom-Right Compact Keybind Strip + `[Q]` Dash Indicator:** `[LMB] Mine/Combo  [Q] Dash  [E] Interact  [B] Build  [H] Recall  [Tab] Shop` + subtle `[Q]` Dash cooldown ring/pill.

2. **Interactive Tutorial & Dynamic Wayfinding:**
   - **Foreman Moro NPC (`NPC_ForemanMoro.fbx` + `Prop_ForgeAnvil.fbx`):** Low-poly blacksmith guide standing beside his anvil at Spawn (Scene 2 Outpost & Scene 3 Valley Base). Idles with periodic hammer-taps (`Moro_RightArmHammer`), turns head (`Moro_Head`) toward player within `7m`, and opens dark bottom dialogue box (`NPCDialogUI`) on `[E]` with chapter-aware guidance.
   - **Animated Floor Wayfinding Chevrons (`WayfindingChevronPath.cs`):** Pool of 5–7 `Prop_FloorChevron` meshes gliding along the ground (`Y + 0.04m`, zero Z-fighting) between the player and `QuestManager.CurrentWaypointTarget`, pulsing in a forward traveling wave (`< < <`).
   - **4-Chapter Progressive Questline (`QuestManager.cs`):**
     1. `✦ Ch.1: Basics of Mining` — Talk to Foreman Moro ➔ Mine 3 Rocks ➔ Deposit in Hopper.
     2. `✦ Ch.2: Forging the Refinery` — Press `[B]` to build Smelter on a Socket ➔ Earn `$300`.
     3. `✦ Ch.3: Depths of the Cavern` — Enter Crystal Cavern (`-30m`) ➔ Defeat a Crystal Crawler.
     4. `✦ Ch.4: Heart of the Abyss` — Mine Volcanic Magma Rock (`-56m`) ➔ Build `$10,000` Core Extractor.

3. **5 `theforge.gg` Rock Silhouettes & 6-Tier Rarity Loot Table (`OreCatalog`):**
   - `Pebble` (`20 HP`, Power `5`): `Stone` (Common `0.5×`), `Copper` (Common `1.0×`), `Tin` (Common `1.2×`), `Iron` (Uncommon `1.6×`).
   - `IronBoulder` (`45 HP`, Power `10`): `Iron` (Uncommon `1.6×`), `Silver` (Rare `2.4×`), `Gold` (Epic `3.2×`).
   - `BasaltColumn` (`85 HP`, Power `20`): `Cobalt` (Rare `2.8×`), `Quartz` (Rare `3.0×`), `Ruby` (Epic `4.0×`), `Mythril` (Legendary `5.5×`).
   - `CrystalSpire` (`120 HP`, Power `25`): `Crystal` (Epic `4.2×`), `Mythril` (Legendary `5.5×`), `Arcanite` (Legendary `6.8×`), `Voidstar` (Mythic `9.0×`).
   - `VolcanicMagma` (`190 HP`, Power `50`): `Obsidian` (Epic `5.0×`), `Uranium` (Legendary `7.5×`), `Magmaite` (Mythic `10.5×`), `Unobtainium` (Mythic `14.0×`).
   - All existing `OreItem` & Conveyor processing multipliers (`Cleaner ×1.5`, `Smelter ×2.0`, `Splitter ×2.0`) remain 100% compatible.

---

## 2. Combat, Hit Feel & Articulated Animations (Locked `/grill-me` Spec)

1. **Player Combat Controls (Low Cognitive Load — Pickaxe `[1]` Primary + `[Q]` Dash):**
   - **No slot `[4]` sword and no `[F]` Block** so new/casual players keep the simple 3-slot Hotbar (`[1] Pickaxe`, `[2] Dynamite`, `[3] Scanner`).
   - **3-Hit Pickaxe Combo (`MiningToolController.cs`):** Works on both Rocks and Monsters; resets cleanly to Hit 1 after `0.85s` idle:
     1. **Hit 1 — Right Diagonal Slash (`1.0×` dmg):** Wind-up (`0.05s`) ➔ diagonal right-to-left snap (`0.07s`) ➔ recovery (`0.12s`), white 4-point star impact sparks (`URP/Particles/Unlit`), white `-XX` popup.
     2. **Hit 2 — Left Cross Slash (`1.15×` dmg):** Snappy reverse left-to-right cross swing (`0.05s` wind-up ➔ `0.06s` snap), rising whoosh/impact pitch, white 4-point star sparks + `-XX` popup.
     3. **Hit 3 — Heavy Overhead Crit Chop (`1.6×` CRIT! dmg):** High overhead raise (`0.08s`) ➔ heavy downward slam (`0.07s`), stronger camera micro-punch, `55ms` hitstop, **gold 4-point star impact sparks**, and bold gold **`-XX CRIT!`** popup (`1.35×` scale punch).
   - **`[Q]` Combat Dash Dodge (`PlayerFPSController.cs`):** Short directional speed burst (`0.22s` along WASD input or camera forward), **`0.30s` invulnerability frames (i-frames)** to dodge Golem shockwaves & Crawler lunges, subtle FOV kick (`+5°`), whoosh SFX, and `1.8s` cooldown shown on HUD (`DashCooldownNormalized`).

2. **Articulated Monster Rigs & Combat States (`CaveMonsterAI.cs`):**
   - **`Monster_CrystalCrawler.fbx` (`< 850 tris`):**
     - Child pivots: `Crawler_Body`, `Crawler_LegsLeft` (3 legs pivoted at hip), `Crawler_LegsRight` (3 legs pivoted at hip), `Crawler_MandibleLeft`, `Crawler_MandibleRight` (jaw hinges).
     - **Walk:** Alternating `Crawler_LegsLeft` / `Crawler_LegsRight` scuttle pitch/roll + torso bob.
     - **Attack:** Rears `Crawler_Body` back + **flares `Crawler_MandibleLeft/Right` wide** during `0.65s` red telegraph ring ➔ fast forward lunge bite (`Mandibles` snap shut).
   - **`Monster_MagmaGolem.fbx` (`< 1,100 tris`):**
     - Child pivots: `Golem_Torso`, `Golem_LeftArm`, `Golem_RightArm` (shoulder pivots), `Golem_LeftLeg`, `Golem_RightLeg` (hip pivots).
     - **Walk:** Alternating heavy `Golem_LeftLeg` / `Golem_RightLeg` stomp stride + shoulder roll.
     - **Attack:** **Raises both `Golem_LeftArm` + `Golem_RightArm` high overhead** during `0.85s` glowing orange/red telegraph ring ➔ slams both fists into the floor, spawning an **expanding glowing Orange Magma Shockwave Ring** (`URP/Particles/Unlit` ring mesh + AoE hit check dodgeable via `[Q]` Dash!).
   - **Hit Feedback & Death Shatter:**
     - On hit: `0.10s` white emissive hit-flash, knockback impulse away from player, torso recoil tilt, `FloatingDamagePopup` (`-18` / gold `-42 CRIT!`).
     - On `0 HP`: **Multi-Part Death Shatter** — spawns 5–7 tumbling stone/crystal/magma debris fragments (`0.9s` gravity pop + scale-down vanish) and drops **2–3 glowing `OreMagnetChunk`s** (rare biome ore) that burst out and magnetically pull straight into the player's backpack with a Rarity Loot Toast!

---

## 3. Blender `bpy` V3 Asset Spec (9 New Models + 2 Articulated Upgrades = 40 `.fbx` Total)
Verified Blender-to-Unity Axis Contract (`axis_forward="-Z"`, `axis_up="Y"`, `bake_space_transform=True`):
**Blender `-Y` ➔ Unity `+Z` (Forward)**, **Blender `+Y` ➔ Unity `-Z` (Back)**, **Blender `+Z` ➔ Unity `+Y` (Up)**. All assets strictly `< 2,500 tris`, scale `(1,1,1)`, named material slots.

### 3.1 Upgraded Articulated Monsters (`scripts/blender/builders_v2_openworld.py`)
| # | File (`MiningTycoon3D/Assets/Models/`) | Budget | Articulated Child Pivots |
|---|---|---|---|
| 23 | `Monster_CrystalCrawler.fbx` | `< 850` | `Crawler_Body`, `Crawler_LegsLeft`, `Crawler_LegsRight`, `Crawler_MandibleLeft`, `Crawler_MandibleRight` (facing `-Y` ➔ Unity `+Z`) |
| 24 | `Monster_MagmaGolem.fbx` | `< 1,100` | `Golem_Torso`, `Golem_LeftArm`, `Golem_RightArm`, `Golem_LeftLeg`, `Golem_RightLeg` (facing `-Y` ➔ Unity `+Z`) |

### 3.2 New V3 Models (`scripts/blender/builders_v3_forge.py`)
| # | Output FBX (`MiningTycoon3D/Assets/Models/`) | Budget (Tris) | Dimensions (m) | Silhouette, Material Slots & Child Pivots |
|---|---|---|---|---|
| 32 | `NPC_ForemanMoro.fbx` | `<1,100` | `0.9×1.85×0.7` | Stocky blacksmith NPC facing `-Y` (Unity `+Z`): horned/visored mining helm, apron (`Mat_Timber`), glowing amber goggles (`Mat_AmberTrim`), child `Moro_RightArmHammer` (shoulder pivot holding smithing hammer) + `Moro_Head` (neck pivot) |
| 33 | `Prop_ForgeAnvil.fbx` | `<400` | `1.1×0.95×0.6` | Classic stepped dark-iron blacksmith anvil (`Mat_Basalt`/`Mat_Steel`) on timber stump (`Mat_Timber`) |
| 34 | `Rock_PebbleCluster.fbx` | `<300` | `1.3×0.85×1.3` | 3 low angular layered stone pebbles (`Mat_Sandstone`/`Mat_DeepSlate`) with subtle copper/tin glint specks |
| 35 | `Rock_IronBoulder.fbx` | `<420` | `1.7×1.45×1.7` | Tall faceted monolith boulder (`Mat_DeepSlate`/`Mat_Sandstone`) embedded with metallic iron/silver ore veins (`Mat_IronOre`/`Mat_TinOre`) |
| 36 | `Rock_BasaltColumn.fbx` | `<520` | `1.8×1.85×1.8` | Signature `theforge.gg` 5–7 stacked hexagonal basalt columns (`Mat_Basalt`/`Mat_Titanium`) of staggered heights with glowing cyan/gold seams (`Mat_CobaltEmissive`/`Mat_AmberTrim`) |
| 37 | `Rock_CrystalSpire.fbx` | `<600` | `1.8×2.1×1.8` | Dark slate base bursting with 7 radiating multi-prong hexagonal crystal shards (`Mat_CobaltEmissive`/`Mat_CrystalEmissive`) |
| 38 | `Rock_VolcanicMagma.fbx` | `<650` | `2.0×1.9×2.0` | Cracked obsidian dome (`Mat_Basalt`) split by glowing molten lava veins (`Mat_MagmaEmissive`) + rare gold/magenta core shards (`Mat_UnobtainiumEmissive`) |
| 39 | `Env_LanternPost.fbx` | `<340` | `0.8×3.4×0.8` | Timber mine signpost (`Mat_Timber`) with iron arm (`Mat_Steel`) and hanging glowing amber lantern cage (`Lantern_Lamp` child pivot for gentle sway) |
| 40 | `Prop_FloorChevron.fbx` | `<80` | `1.1×0.06×0.9` | Sleek thin V-chevron (`<`) pointing `-Y` (Unity `+Z`) in `Mat_FloorChevronGlow` for dynamic floor wayfinding paths |

---

## 4. All 7 Mathematical Zero-Z-Fighting Rules (`DeepCoreSceneBuilder.cs`)

Every coplanar overlap discovered in V2 MUST be eliminated and verified by an automated coplanar bounding-box scanner (`ZFightingCandidates == 0` across all 4 scenes):

| Z-Bug ID | V2 Root Cause | Exact Mathematical Fix in V3 |
|---|---|---|
| **Z1 — Conveyor Seams** | `3.0m` segments placed `2.8m`/`2.2m` apart (`Y=0.42` overlap) & U-turn corners colliding | Space straight `3.0m` segments strictly at **`3.02m`** pitch (tiny `2cm` joint bridged by `0.004m`-raised steel coupler strip) + raise cross-U connector segments by `+0.006m` or trim exact span so ZERO belt faces share `Y`. |
| **Z2 — Depth 3 Magma Trenches** | `MagmaChannelWest/East` & `MagmaChannelSouth` intersected at `Y = -55.98` | Trim `MagmaChannelWest/East` Z-span strictly to `Z = [-52.1 .. -15.0]` so they terminate cleanly at the north edge of `MagmaChannelSouth` (`Z = -52.1`) with ZERO overlap. |
| **Z3 — Scene 2 Monster Pen Rails** | All 4 `PenRail*` timbers shared `Y = 0.45, H = 0.90` overlapping at corners | Trim `PenRailLeft/Right` Z-length by `-0.50m` (`5.5m`) so they butt cleanly *between* Front/Back rails + add taller `0.36m` corner posts (`H = 1.15m`). |
| **Z4 — Cave Chambers, Secret Alcove & Perimeter Walls** | N/S and E/W walls shared identical `Y` & `Height`, overlapping at corners; `SecretAlcove_Lintels` coplanar with `Depth2_WallNorth` | Refactor `BuildPerimeterWalls` & all Depth 1/2/3 wall spans so East/West walls sit strictly **between** North/South inner faces (zero corner intersection), recess `SecretAlcove_Lintels` by `+0.08m` in Z, and sink/trim floor slabs `0.02m` clear of wall inner faces. |
| **Z5 — Tunnel Ramp Seams** | `RampFloor/Ceiling/Wall` extended `length + 0.6f / + 0.8f` into chamber floors/walls | Set `RampFloor` exact length `length - 0.04f` with chamfered threshold lip (`+0.02m` step), narrow `RampWallLeft/Right` inward by `0.08m` vs chamber walls (`width - 0.16m`) so tunnel walls NEVER share a plane with chamber walls. |
| **Z6 — Cliff Ring Overlap** | 18 identical `Env_CliffWall_Modular` cliffs overlapped `~4m` at `Y = 0.00` | Stagger even/odd cliff radius by `±0.75m`, stagger `Y` base by `-0.04m * (i % 3)` (sunk cleanly below ground), and vary yaw `±8°` + unique height scale `(0.95..1.35)` so ZERO coplanar cliff faces exist. |
| **Z7 — Scene 4 Walkway vs Dais** | `WalkwayCarpet` (`Z=[-13..+3]`) penetrated `CentralDaisBase` (`Z=[-2..+9]`) at `Y=0` | End `WalkwayCarpet` cleanly at `Z = -2.05f` (just meeting the outer rim of `CentralDaisBase`) and raise `WalkwayCarpet` `Y = 0.03f` (`H = 0.04f`, bottom `+0.01f` cleanly above `SanctuaryFloor` `Y = 0.00f`). |

---

## 5. Phased Execution Roadmap (3 Fresh Hydrogen Sessions, `< 50%` Context Cap)
- **V3-1 (Blender + URP Materials):** Upgrade `Monster_CrystalCrawler.fbx` & `Monster_MagmaGolem.fbx` to articulated child pivots + generate 9 new V3 `.fbx` models (`40 .fbx` total) + add *The Forge* Obsidian/Bronze/Rarity/Chevron URP materials in `DeepCoreSetupEditor.cs` and remap all 40 `.fbx` (`0` `Default-Material`, `0` non-URP shaders).
- **V3-2 (Core V3 C#, Combat, Animations & *The Forge* UI):** Implement rarity loot pools, `QuestManager`, `WayfindingChevronPath`, `NPCGuideForeman`, `OreMagnetChunk`, `FloatingDamagePopup`, `[Q]` Dash dodge, 3-hit Pickaxe combo + 4-point star sparks, articulated Crawler/Golem animations + Golem Magma Shockwave Ring + Death Shatter ore drops, `CornerBracketFrame`, `NPCDialogUI`, and restyled `HUDController` + `DeepCoreUIBuilder` (`0` compile errors/warnings).
- **V3-3 (Zero-Z-Fighting 4 Scenes + V3 Playable `.exe`):** Refactor `DeepCoreSceneBuilder.cs` applying all 7 Zero-Z-Fighting fixes + organic *Stonewake's Cross* dressing across all 4 scenes, run automated `ZFightingCandidates == 0` scanner + Play-Mode combat/quest/dash/collapse smoke checks, capture 4 quick QA previews to `Temp/v3_qa/`, and build **`Builds/Windows/DeepCoreTycoon.exe`** for user playtest!
